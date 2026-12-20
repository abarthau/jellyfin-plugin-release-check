using Jellyfin.Plugin.ReleaseCheck.Services;
using MediaBrowser.Common.Api;
using MediaBrowser.Controller.Net;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Jellyfin.Plugin.ReleaseCheck.Api;

/// <summary>Notes d'une version, en version originale et traduite.</summary>
public sealed record ChangelogResponse(
    string Tag,
    string Version,
    string Name,
    DateTimeOffset? PublishedAt,
    string? Url,
    string Original,
    string Text,
    string Language,
    bool Translated,
    string? Error);

/// <summary>API utilisée par le bandeau et la page de réglages. Réservée aux administrateurs, sauf le script.</summary>
[ApiController]
[Authorize(Policy = Policies.RequiresElevation)]
[Route("ReleaseCheck")]
[Produces("application/json")]
public class ReleaseCheckController(
    ReleaseService releases,
    TranslationService translator,
    NotificationService notifications,
    IAuthorizationContext authorization) : ControllerBase
{
    /// <summary>Indique si une mise à jour est disponible.</summary>
    [HttpGet("Status")]
    public Task<ReleaseStatus> Status(CancellationToken cancellationToken)
        => releases.GetStatusAsync(cancellationToken);

    /// <summary>Interroge GitHub immédiatement.</summary>
    [HttpPost("Check")]
    public Task<ReleaseStatus> Check(CancellationToken cancellationToken)
    {
        translator.ClearCache();
        return releases.CheckAsync(force: true, cancellationToken);
    }

    /// <summary>Notes d'une version plus récente que le serveur, traduites dans <paramref name="lang"/>.</summary>
    [HttpGet("Changelog")]
    public async Task<ActionResult<ChangelogResponse>> Changelog([FromQuery] string tag, [FromQuery] string? lang, CancellationToken cancellationToken)
    {
        await releases.GetStatusAsync(cancellationToken).ConfigureAwait(false);
        var release = releases.FindRelease(tag);
        if (release is null)
        {
            return NotFound();
        }

        var original = release.Body ?? string.Empty;
        var result = await translator.TranslateAsync(original, lang, cancellationToken).ConfigureAwait(false);
        return new ChangelogResponse(
            release.TagName,
            ReleaseVersion.TryParse(release.TagName)!.ToString(),
            string.IsNullOrWhiteSpace(release.Name) ? release.TagName : release.Name,
            release.PublishedAt,
            release.HtmlUrl,
            original,
            result.Text,
            result.Language,
            result.Translated,
            result.Error);
    }

    /// <summary>Envoie une notification de test (message dans vos sessions et service externe), avec la dernière version publiée.</summary>
    [HttpPost("TestNotification")]
    public async Task<IReadOnlyList<string>> TestNotification(CancellationToken cancellationToken)
    {
        await releases.GetStatusAsync(cancellationToken).ConfigureAwait(false);
        var auth = await authorization.GetAuthorizationInfo(HttpContext).ConfigureAwait(false);
        return await notifications.SendTestAsync(auth.UserId, releases.LatestRelease, releases.CurrentVersion, cancellationToken).ConfigureAwait(false);
    }

    /// <summary>Script du bandeau, chargé par toutes les pages de l'interface web (avant connexion compris).</summary>
    [HttpGet("ClientScript")]
    [AllowAnonymous]
    [Produces("application/javascript")]
    public ActionResult ClientScript()
    {
        var stream = typeof(Plugin).Assembly.GetManifestResourceStream(typeof(Plugin).Namespace + ".Web.releasecheck.js");
        if (stream is null)
        {
            return NotFound();
        }

        Response.Headers.CacheControl = "no-cache";
        return File(stream, "application/javascript; charset=utf-8");
    }
}
