using MediaBrowser.Model.Plugins;

namespace Jellyfin.Plugin.ReleaseCheck.Configuration;

/// <summary>Service utilisé pour traduire les nouveautés.</summary>
public enum TranslationProvider
{
    /// <summary>Pas de traduction : les nouveautés restent en anglais.</summary>
    None,

    /// <summary>Google Traduction, sans clé (service gratuit non officiel).</summary>
    Google,

    /// <summary>Serveur LibreTranslate (auto-hébergé ou public).</summary>
    LibreTranslate,

    /// <summary>API DeepL (clé gratuite ou payante).</summary>
    DeepL
}

/// <summary>Service qui reçoit la notification d'une nouvelle version.</summary>
public enum NotificationTarget
{
    /// <summary>Aucun envoi externe.</summary>
    None,

    /// <summary>ntfy (ntfy.sh ou serveur auto-hébergé).</summary>
    Ntfy,

    /// <summary>Webhook Discord.</summary>
    Discord,

    /// <summary>Bot Telegram.</summary>
    Telegram,

    /// <summary>Webhook générique en JSON (Home Assistant, n8n, Apprise…).</summary>
    Webhook
}

/// <summary>Réglages du plugin.</summary>
public class PluginConfiguration : BasePluginConfiguration
{
    /// <summary>Dépôt GitHub surveillé, sous la forme propriétaire/dépôt.</summary>
    public string Repository { get; set; } = "jellyfin/jellyfin";

    /// <summary>Signaler aussi les versions de test (beta, rc).</summary>
    public bool IncludePrereleases { get; set; }

    /// <summary>Jeton GitHub facultatif, pour ne pas être limité à 60 requêtes par heure.</summary>
    public string GitHubToken { get; set; } = string.Empty;

    /// <summary>Afficher le bandeau sur le tableau de bord.</summary>
    public bool ShowDashboardBanner { get; set; } = true;

    /// <summary>Ajouter une entrée dans le journal d'activité à chaque nouvelle version.</summary>
    public bool AddActivityLogEntry { get; set; } = true;

    /// <summary>Dernière version déjà signalée dans le journal d'activité.</summary>
    public string LastNotifiedVersion { get; set; } = string.Empty;

    public TranslationProvider TranslationProvider { get; set; } = TranslationProvider.Google;

    /// <summary>Langue imposée (ex. fr). Vide : langue de l'interface de chaque utilisateur.</summary>
    public string TargetLanguage { get; set; } = string.Empty;

    public string LibreTranslateUrl { get; set; } = "https://libretranslate.com";

    public string LibreTranslateApiKey { get; set; } = string.Empty;

    public string DeepLApiKey { get; set; } = string.Empty;

    /// <summary>Afficher un message dans les sessions Jellyfin des administrateurs.</summary>
    public bool SendSessionMessages { get; set; } = true;

    /// <summary>Version déjà signalée par message, et administrateurs qui l'ont reçu.</summary>
    public string SessionNotifiedVersion { get; set; } = string.Empty;

    public List<string> SessionNotifiedUsers { get; set; } = [];

    public NotificationTarget NotificationTarget { get; set; } = NotificationTarget.None;

    public string NtfyUrl { get; set; } = "https://ntfy.sh";

    public string NtfyTopic { get; set; } = string.Empty;

    /// <summary>Jeton ntfy facultatif (sujets protégés).</summary>
    public string NtfyToken { get; set; } = string.Empty;

    public string DiscordWebhookUrl { get; set; } = string.Empty;

    public string TelegramBotToken { get; set; } = string.Empty;

    public string TelegramChatId { get; set; } = string.Empty;

    public string WebhookUrl { get; set; } = string.Empty;

    /// <summary>Dernière version déjà envoyée au service externe.</summary>
    public string ExternalNotifiedVersion { get; set; } = string.Empty;
}
