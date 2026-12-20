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
}
