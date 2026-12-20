namespace Jellyfin.Plugin.ReleaseCheck.Services;

/// <summary>
/// Textes affichés par le serveur (tâche planifiée, journal d'activité), dans la langue du serveur.
/// Mêmes langues que le bandeau ; l'anglais sert par défaut.
/// </summary>
public static class ServerText
{
    public sealed record Texts(string TaskName, string TaskDescription, string Available, string Installed);

    private static readonly Dictionary<string, Texts> _texts = new(StringComparer.OrdinalIgnoreCase)
    {
        ["en"] = new(
            "Check for a new Jellyfin release",
            "Checks GitHub for a newer version of Jellyfin.",
            "Jellyfin {0} is available",
            "Installed version: {0}"),
        ["fr"] = new(
            "Rechercher une nouvelle version de Jellyfin",
            "Vérifie sur GitHub si une version plus récente de Jellyfin est disponible.",
            "Jellyfin {0} est disponible",
            "Version installée : {0}"),
        ["de"] = new(
            "Nach einer neuen Jellyfin-Version suchen",
            "Prüft auf GitHub, ob eine neuere Jellyfin-Version verfügbar ist.",
            "Jellyfin {0} ist verfügbar",
            "Installierte Version: {0}"),
        ["es"] = new(
            "Buscar una nueva versión de Jellyfin",
            "Comprueba en GitHub si hay una versión más reciente de Jellyfin.",
            "Jellyfin {0} está disponible",
            "Versión instalada: {0}"),
        ["it"] = new(
            "Cerca una nuova versione di Jellyfin",
            "Verifica su GitHub se è disponibile una versione più recente di Jellyfin.",
            "Jellyfin {0} è disponibile",
            "Versione installata: {0}"),
        ["pt"] = new(
            "Procurar uma nova versão do Jellyfin",
            "Verifica no GitHub se há uma versão mais recente do Jellyfin.",
            "Jellyfin {0} está disponível",
            "Versão instalada: {0}"),
        ["nl"] = new(
            "Zoeken naar een nieuwe Jellyfin-versie",
            "Controleert op GitHub of er een nieuwere versie van Jellyfin beschikbaar is.",
            "Jellyfin {0} is beschikbaar",
            "Geïnstalleerde versie: {0}")
    };

    /// <summary>Textes pour une culture Jellyfin (fr, pt-BR, en-US…).</summary>
    public static Texts For(string? culture)
    {
        var code = (culture ?? string.Empty).Split('-', '_')[0];
        return _texts.TryGetValue(code, out var texts) ? texts : _texts["en"];
    }
}
