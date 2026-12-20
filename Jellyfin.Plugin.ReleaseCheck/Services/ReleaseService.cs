using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json.Serialization;
using Jellyfin.Database.Implementations.Entities;
using Jellyfin.Plugin.ReleaseCheck.Configuration;
using MediaBrowser.Controller;
using MediaBrowser.Controller.Configuration;
using MediaBrowser.Model.Activity;
using Microsoft.Extensions.Logging;

namespace Jellyfin.Plugin.ReleaseCheck.Services;

/// <summary>Une version publiée sur GitHub, telle que renvoyée par l'API.</summary>
public sealed class GitHubRelease
{
    [JsonPropertyName("tag_name")]
    public string TagName { get; set; } = string.Empty;

    [JsonPropertyName("name")]
    public string? Name { get; set; }

    [JsonPropertyName("body")]
    public string? Body { get; set; }

    [JsonPropertyName("html_url")]
    public string? HtmlUrl { get; set; }

    [JsonPropertyName("published_at")]
    public DateTimeOffset? PublishedAt { get; set; }

    [JsonPropertyName("prerelease")]
    public bool PreRelease { get; set; }

    [JsonPropertyName("draft")]
    public bool Draft { get; set; }
}

/// <summary>Une version plus récente que celle du serveur.</summary>
public sealed record ReleaseInfo(string Tag, string Version, string Name, DateTimeOffset? PublishedAt, string? Url, bool PreRelease);

/// <summary>État de la dernière vérification.</summary>
public sealed record ReleaseStatus(
    string CurrentVersion,
    string? LatestVersion,
    bool UpdateAvailable,
    IReadOnlyList<ReleaseInfo> NewReleases,
    DateTimeOffset? LastChecked,
    string? Error,
    bool ShowBanner,
    ReleaseInfo? LatestRelease);

/// <summary>Interroge GitHub et garde en mémoire les versions plus récentes que le serveur.</summary>
public sealed class ReleaseService(
    IHttpClientFactory httpClientFactory,
    IServerApplicationHost applicationHost,
    IActivityManager activityManager,
    IServerConfigurationManager serverConfiguration,
    NotificationService notifications,
    ILogger<ReleaseService> logger)
{
    // Évite de solliciter GitHub à chaque affichage du tableau de bord.
    private static readonly TimeSpan _minInterval = TimeSpan.FromMinutes(5);

    private readonly SemaphoreSlim _lock = new(1, 1);
    // Toutes les versions retenues (de la plus récente à la plus ancienne), et celles plus récentes que le serveur.
    private List<GitHubRelease> _all = [];
    private List<GitHubRelease> _newer = [];
    private DateTimeOffset? _lastChecked;
    private string? _error;
    private string? _checkedRepository;

    private static PluginConfiguration Config => Plugin.Instance!.Configuration;

    public ReleaseVersion CurrentVersion => ReleaseVersion.FromServer(applicationHost.ApplicationVersion);

    /// <summary>Renvoie l'état connu, après une première vérification si besoin.</summary>
    public async Task<ReleaseStatus> GetStatusAsync(CancellationToken cancellationToken)
    {
        if (_lastChecked is null || _checkedRepository != Config.Repository)
        {
            await CheckAsync(force: false, cancellationToken).ConfigureAwait(false);
        }

        return BuildStatus();
    }

    /// <summary>Dernière version publiée (même si elle est déjà installée).</summary>
    public GitHubRelease? LatestRelease => _all.FirstOrDefault();

    /// <summary>Retrouve une version (et ses notes) parmi celles déjà téléchargées.</summary>
    public GitHubRelease? FindRelease(string tag)
        => _all.FirstOrDefault(r => string.Equals(r.TagName, tag, StringComparison.OrdinalIgnoreCase));

    /// <summary>Interroge GitHub. Sans <paramref name="force"/>, ne le fait pas plus d'une fois toutes les 5 minutes.</summary>
    public async Task<ReleaseStatus> CheckAsync(bool force, CancellationToken cancellationToken)
    {
        await _lock.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            var repository = Config.Repository.Trim();
            if (!force && _checkedRepository == repository && _lastChecked > DateTimeOffset.UtcNow - _minInterval)
            {
                return BuildStatus();
            }

            try
            {
                var releases = await FetchReleasesAsync(repository, cancellationToken).ConfigureAwait(false);
                var current = CurrentVersion;
                var sorted = releases
                    .Where(r => !r.Draft && (Config.IncludePrereleases || !r.PreRelease))
                    .Select(r => (Release: r, Version: ReleaseVersion.TryParse(r.TagName)))
                    .Where(x => x.Version is not null && (Config.IncludePrereleases || !x.Version.IsPreRelease))
                    .OrderByDescending(x => x.Version)
                    .ToList();
                _all = sorted.Select(x => x.Release).ToList();
                _newer = sorted.Where(x => x.Version!.CompareTo(current) > 0).Select(x => x.Release).ToList();
                _error = null;
            }
            catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or System.Text.Json.JsonException)
            {
                logger.LogWarning(ex, "Impossible de lire les versions de {Repository} sur GitHub", repository);
                _error = ex.Message;
            }

            _lastChecked = DateTimeOffset.UtcNow;
            _checkedRepository = repository;
        }
        finally
        {
            _lock.Release();
        }

        await NotifyAsync().ConfigureAwait(false);
        try
        {
            await notifications.NotifyAsync(_newer.FirstOrDefault(), CurrentVersion, cancellationToken).ConfigureAwait(false);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogWarning(ex, "Impossible d'envoyer les notifications de nouvelle version");
        }

        return BuildStatus();
    }

    private async Task<List<GitHubRelease>> FetchReleasesAsync(string repository, CancellationToken cancellationToken)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, $"https://api.github.com/repos/{repository}/releases?per_page=50");
        request.Headers.UserAgent.Add(new ProductInfoHeaderValue("Jellyfin-ReleaseCheck", Plugin.Instance!.Version.ToString()));
        request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/vnd.github+json"));
        if (!string.IsNullOrWhiteSpace(Config.GitHubToken))
        {
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", Config.GitHubToken.Trim());
        }

        using var response = await httpClientFactory.CreateClient().SendAsync(request, cancellationToken).ConfigureAwait(false);
        if (!response.IsSuccessStatusCode)
        {
            throw new HttpRequestException($"GitHub a répondu {(int)response.StatusCode} {response.ReasonPhrase}");
        }

        return await response.Content.ReadFromJsonAsync<List<GitHubRelease>>(cancellationToken).ConfigureAwait(false) ?? [];
    }

    // Ajoute une seule entrée au journal d'activité par nouvelle version.
    private async Task NotifyAsync()
    {
        var latest = _newer.FirstOrDefault();
        var config = Config;
        if (latest is null || !config.AddActivityLogEntry || config.LastNotifiedVersion == latest.TagName)
        {
            return;
        }

        try
        {
            var version = ReleaseVersion.TryParse(latest.TagName)!;
            var texts = ServerText.For(serverConfiguration.Configuration.UICulture);
            var entry = new ActivityLog(
                ServerText.Format(texts.Available, version),
                "ReleaseCheckUpdateAvailable",
                Guid.Empty)
            {
                ShortOverview = ServerText.Format(texts.Installed, CurrentVersion),
                Overview = latest.HtmlUrl,
                LogSeverity = LogLevel.Information
            };
            await activityManager.CreateAsync(entry).ConfigureAwait(false);
            config.LastNotifiedVersion = latest.TagName;
            Plugin.Instance!.SaveConfiguration();
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Impossible d'écrire dans le journal d'activité");
        }
    }

    private ReleaseStatus BuildStatus()
    {
        var releases = _newer.Select(ToInfo).ToList();
        var latest = _all.FirstOrDefault();

        return new ReleaseStatus(
            CurrentVersion.ToString(),
            releases.FirstOrDefault()?.Version,
            releases.Count > 0,
            releases,
            _lastChecked,
            _error,
            Config.ShowDashboardBanner,
            latest is null ? null : ToInfo(latest));
    }

    private static ReleaseInfo ToInfo(GitHubRelease r) => new(
        r.TagName,
        ReleaseVersion.TryParse(r.TagName)!.ToString(),
        string.IsNullOrWhiteSpace(r.Name) ? r.TagName : r.Name,
        r.PublishedAt,
        r.HtmlUrl,
        r.PreRelease);
}
