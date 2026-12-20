using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using Jellyfin.Data;
using Jellyfin.Database.Implementations.Enums;
using Jellyfin.Plugin.ReleaseCheck.Configuration;
using MediaBrowser.Controller.Configuration;
using MediaBrowser.Controller.Library;
using MediaBrowser.Controller.Session;
using MediaBrowser.Model.Session;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Jellyfin.Plugin.ReleaseCheck.Services;

/// <summary>Contenu d'une notification de nouvelle version.</summary>
public sealed record ReleaseNotice(string Title, string Summary, string Installed, string Latest, string Tag, string? Url, string Notes, string Language);

/// <summary>
/// Prévient les administrateurs d'une nouvelle version : message dans leurs sessions Jellyfin
/// (à la connexion s'ils ne l'ont pas encore vu) et envoi à un service externe (ntfy, Discord, Telegram, webhook).
/// Chaque version n'est signalée qu'une fois.
/// </summary>
public sealed class NotificationService(
    ISessionManager sessionManager,
    IUserManager userManager,
    IHttpClientFactory httpClientFactory,
    IServerConfigurationManager serverConfiguration,
    TranslationService translator,
    ILogger<NotificationService> logger) : IHostedService
{
    private readonly SemaphoreSlim _lock = new(1, 1);
    // Version à signaler aux administrateurs qui se connectent plus tard.
    private ReleaseNotice? _pending;

    private static PluginConfiguration Config => Plugin.Instance!.Configuration;

    private ServerText.Texts Texts => ServerText.For(serverConfiguration.Configuration.UICulture);

    public Task StartAsync(CancellationToken cancellationToken)
    {
        sessionManager.SessionControllerConnected += OnSessionConnected;
        return Task.CompletedTask;
    }

    public Task StopAsync(CancellationToken cancellationToken)
    {
        sessionManager.SessionControllerConnected -= OnSessionConnected;
        return Task.CompletedTask;
    }

    /// <summary>Signale la dernière version disponible (rien si elle l'a déjà été). Sans nouvelle version, ne fait rien.</summary>
    public async Task NotifyAsync(GitHubRelease? latest, ReleaseVersion current, CancellationToken cancellationToken)
    {
        if (latest is null)
        {
            _pending = null;
            return;
        }

        var config = Config;
        var wantsExternal = config.NotificationTarget != NotificationTarget.None && config.ExternalNotifiedVersion != latest.TagName;
        if (!config.SendSessionMessages && !wantsExternal)
        {
            return;
        }

        await _lock.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            if (config.SessionNotifiedVersion != latest.TagName)
            {
                config.SessionNotifiedVersion = latest.TagName;
                config.SessionNotifiedUsers = [];
                Plugin.Instance!.SaveConfiguration();
            }

            var notice = await BuildNoticeAsync(latest, current, translateNotes: wantsExternal, cancellationToken).ConfigureAwait(false);
            _pending = notice;

            if (config.SendSessionMessages)
            {
                await MessageSessionsAsync(notice, sessionManager.Sessions, onlyNew: true, cancellationToken).ConfigureAwait(false);
            }

            if (wantsExternal)
            {
                var error = await SendExternalAsync(notice, cancellationToken).ConfigureAwait(false);
                if (error is null)
                {
                    config.ExternalNotifiedVersion = latest.TagName;
                    Plugin.Instance!.SaveConfiguration();
                }
                else
                {
                    logger.LogWarning("Notification {Target} non envoyée : {Error}", config.NotificationTarget, error);
                }
            }
        }
        finally
        {
            _lock.Release();
        }
    }

    /// <summary>Envoie une notification de test à l'administrateur qui la demande et au service externe. Renvoie les erreurs.</summary>
    public async Task<IReadOnlyList<string>> SendTestAsync(Guid userId, GitHubRelease? sample, ReleaseVersion current, CancellationToken cancellationToken)
    {
        var errors = new List<string>();
        var texts = Texts;
        ReleaseNotice notice;
        if (sample is null)
        {
            notice = new ReleaseNotice(texts.Test, texts.Test, current.ToString(), current.ToString(), string.Empty, null, string.Empty, string.Empty);
        }
        else
        {
            var real = await BuildNoticeAsync(sample, current, translateNotes: true, cancellationToken).ConfigureAwait(false);
            notice = real with { Title = texts.Test + " · " + real.Title };
        }

        if (Config.SendSessionMessages)
        {
            var sessions = sessionManager.Sessions.Where(s => s.UserId == userId);
            await MessageSessionsAsync(notice, sessions, onlyNew: false, cancellationToken).ConfigureAwait(false);
        }

        if (Config.NotificationTarget != NotificationTarget.None)
        {
            var error = await SendExternalAsync(notice, cancellationToken).ConfigureAwait(false);
            if (error is not null)
            {
                errors.Add($"{Config.NotificationTarget} : {error}");
            }
        }

        return errors;
    }

    private async void OnSessionConnected(object? sender, SessionEventArgs e)
    {
        var notice = _pending;
        if (notice is null || !Config.SendSessionMessages || e.SessionInfo is null)
        {
            return;
        }

        try
        {
            await _lock.WaitAsync().ConfigureAwait(false);
            try
            {
                await MessageSessionsAsync(notice, [e.SessionInfo], onlyNew: true, CancellationToken.None).ConfigureAwait(false);
            }
            finally
            {
                _lock.Release();
            }
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Impossible d'envoyer le message de nouvelle version à la session {Session}", e.SessionInfo.Id);
        }
    }

    // Affiche le message dans les sessions connectées des administrateurs ; onlyNew : une fois par administrateur et par version.
    private async Task MessageSessionsAsync(ReleaseNotice notice, IEnumerable<SessionInfo> sessions, bool onlyNew, CancellationToken cancellationToken)
    {
        var config = Config;
        var reached = new HashSet<string>();
        foreach (var session in sessions.ToList())
        {
            if (session.UserId == Guid.Empty || session.SessionControllers.Count == 0)
            {
                continue;
            }

            var userKey = session.UserId.ToString("N");
            if (onlyNew && config.SessionNotifiedUsers.Contains(userKey))
            {
                continue;
            }

            var user = userManager.GetUserById(session.UserId);
            if (user is null || !user.HasPermission(PermissionKind.IsAdministrator))
            {
                continue;
            }

            try
            {
                var command = new MessageCommand { Header = notice.Title, Text = notice.Summary };
                await sessionManager.SendMessageCommand(null, session.Id, command, cancellationToken).ConfigureAwait(false);
                reached.Add(userKey);
            }
            catch (Exception ex)
            {
                logger.LogDebug(ex, "Message non affiché dans la session {Session}", session.Id);
            }
        }

        if (onlyNew && reached.Count > 0)
        {
            config.SessionNotifiedUsers = [.. config.SessionNotifiedUsers.Union(reached)];
            Plugin.Instance!.SaveConfiguration();
        }
    }

    private async Task<ReleaseNotice> BuildNoticeAsync(GitHubRelease release, ReleaseVersion current, bool translateNotes, CancellationToken cancellationToken)
    {
        var texts = Texts;
        var version = ReleaseVersion.TryParse(release.TagName)?.ToString() ?? release.TagName;
        var notes = release.Body ?? string.Empty;
        var language = "en";
        if (translateNotes && notes.Length > 0)
        {
            // Langue imposée dans les réglages, sinon celle du serveur.
            var lang = string.IsNullOrWhiteSpace(Config.TargetLanguage) ? serverConfiguration.Configuration.UICulture : Config.TargetLanguage;
            var result = await translator.TranslateAsync(notes, lang, cancellationToken).ConfigureAwait(false);
            notes = result.Text;
            language = result.Language;
        }

        return new ReleaseNotice(
            ServerText.Format(texts.Available, version),
            ServerText.Format(texts.Message, version, current),
            current.ToString(),
            version,
            release.TagName,
            release.HtmlUrl,
            notes,
            language);
    }

    // ---- Services externes --------------------------------------------------

    /// <summary>Envoie la notification au service choisi. Renvoie null si tout s'est bien passé, sinon l'erreur.</summary>
    private async Task<string?> SendExternalAsync(ReleaseNotice notice, CancellationToken cancellationToken)
    {
        var config = Config;
        try
        {
            using var request = config.NotificationTarget switch
            {
                NotificationTarget.Ntfy => NtfyRequest(notice, config),
                NotificationTarget.Discord => DiscordRequest(notice, config),
                NotificationTarget.Telegram => TelegramRequest(notice, config),
                NotificationTarget.Webhook => WebhookRequest(notice, config),
                _ => null
            };
            if (request is null)
            {
                return null;
            }

            using var response = await httpClientFactory.CreateClient().SendAsync(request, cancellationToken).ConfigureAwait(false);
            if (response.IsSuccessStatusCode)
            {
                return null;
            }

            var body = await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
            return $"{(int)response.StatusCode} {response.ReasonPhrase} {Shorten(body, 200)}".Trim();
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or InvalidOperationException or UriFormatException or ArgumentException)
        {
            return ex.Message;
        }
    }

    private HttpRequestMessage NtfyRequest(ReleaseNotice notice, PluginConfiguration config)
    {
        Require(config.NtfyTopic, "ntfy topic");
        // Publication en JSON : titre et texte en UTF-8, contrairement aux en-têtes HTTP.
        var request = new HttpRequestMessage(HttpMethod.Post, Required(config.NtfyUrl, "ntfy URL").TrimEnd('/'))
        {
            Content = JsonContent.Create(new Dictionary<string, object?>
            {
                ["topic"] = config.NtfyTopic.Trim(),
                ["title"] = notice.Title,
                ["message"] = Body(notice, markdown: true),
                ["markdown"] = true,
                ["tags"] = new[] { "jellyfin" },
                ["click"] = notice.Url
            })
        };
        if (!string.IsNullOrWhiteSpace(config.NtfyToken))
        {
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", config.NtfyToken.Trim());
        }

        return request;
    }

    private HttpRequestMessage DiscordRequest(ReleaseNotice notice, PluginConfiguration config)
        => new(HttpMethod.Post, Required(config.DiscordWebhookUrl, "Discord webhook URL"))
        {
            Content = JsonContent.Create(new
            {
                username = "Release Check",
                embeds = new[]
                {
                    new { title = notice.Title, description = Body(notice, markdown: true), url = notice.Url, color = 0x00A4DC }
                }
            })
        };

    private HttpRequestMessage TelegramRequest(ReleaseNotice notice, PluginConfiguration config)
    {
        var token = Required(config.TelegramBotToken, "Telegram bot token");
        Require(config.TelegramChatId, "Telegram chat ID");
        return new HttpRequestMessage(HttpMethod.Post, $"https://api.telegram.org/bot{token}/sendMessage")
        {
            Content = JsonContent.Create(new
            {
                chat_id = config.TelegramChatId.Trim(),
                text = notice.Title + "\n\n" + Body(notice, markdown: false),
                disable_web_page_preview = true
            })
        };
    }

    private static HttpRequestMessage WebhookRequest(ReleaseNotice notice, PluginConfiguration config)
        => new(HttpMethod.Post, Required(config.WebhookUrl, "webhook URL"))
        {
            Content = JsonContent.Create(new
            {
                @event = "jellyfin.update_available",
                title = notice.Title,
                message = notice.Summary,
                installedVersion = notice.Installed,
                latestVersion = notice.Latest,
                tag = notice.Tag,
                url = notice.Url,
                language = notice.Language,
                releaseNotes = notice.Notes
            })
        };

    // Texte d'une notification : résumé, extrait des nouveautés, lien.
    private string Body(ReleaseNotice notice, bool markdown)
    {
        var text = new StringBuilder(notice.Summary);
        var excerpt = NotesExcerpt.Make(notice.Notes, markdown);
        if (excerpt.Length > 0)
        {
            text.Append("\n\n").Append(markdown ? "**" + Texts.WhatsNew + "**" : Texts.WhatsNew).Append('\n').Append(excerpt);
        }

        if (!string.IsNullOrEmpty(notice.Url))
        {
            text.Append("\n\n").Append(notice.Url);
        }

        return text.ToString();
    }

    private static string Required(string value, string name)
    {
        Require(value, name);
        return value.Trim();
    }

    private static void Require(string value, string name)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new InvalidOperationException($"missing {name}");
        }
    }

    private static string Shorten(string text, int max) => text.Length <= max ? text : text[..max] + "…";
}
