namespace Jellyfin.Plugin.ReleaseCheck.Services;

/// <summary>
/// Textes affichés par le serveur (tâche planifiée, journal d'activité, notifications), dans la langue du serveur.
/// Mêmes langues que le bandeau ; l'anglais sert par défaut.
/// </summary>
public static class ServerText
{
    /// <param name="Message">Texte du message aux administrateurs : {0} version disponible, {1} version installée.</param>
    /// <param name="Test">Titre d'une notification de test.</param>
    public sealed record Texts(
        string TaskName,
        string TaskDescription,
        string Available,
        string Installed,
        string Message,
        string WhatsNew,
        string Test);

    private static readonly Dictionary<string, Texts> _texts = new(StringComparer.OrdinalIgnoreCase)
    {
        ["en"] = new(
            "Check for a new Jellyfin release",
            "Checks GitHub for a newer version of Jellyfin.",
            "Jellyfin {0} is available",
            "Installed version: {0}",
            "Jellyfin {0} is available (installed version: {1}). See what's new in Dashboard → Release Check.",
            "What's new",
            "Release Check test notification"),
        ["fr"] = new(
            "Rechercher une nouvelle version de Jellyfin",
            "Vérifie sur GitHub si une version plus récente de Jellyfin est disponible.",
            "Jellyfin {0} est disponible",
            "Version installée : {0}",
            "Jellyfin {0} est disponible (version installée : {1}). Les nouveautés sont dans Tableau de bord → Release Check.",
            "Nouveautés",
            "Notification de test de Release Check"),
        ["de"] = new(
            "Nach einer neuen Jellyfin-Version suchen",
            "Prüft auf GitHub, ob eine neuere Jellyfin-Version verfügbar ist.",
            "Jellyfin {0} ist verfügbar",
            "Installierte Version: {0}",
            "Jellyfin {0} ist verfügbar (installierte Version: {1}). Die Neuigkeiten finden Sie unter Dashboard → Release Check.",
            "Neuigkeiten",
            "Testbenachrichtigung von Release Check"),
        ["es"] = new(
            "Buscar una nueva versión de Jellyfin",
            "Comprueba en GitHub si hay una versión más reciente de Jellyfin.",
            "Jellyfin {0} está disponible",
            "Versión instalada: {0}",
            "Jellyfin {0} está disponible (versión instalada: {1}). Las novedades están en Panel → Release Check.",
            "Novedades",
            "Notificación de prueba de Release Check"),
        ["it"] = new(
            "Cerca una nuova versione di Jellyfin",
            "Verifica su GitHub se è disponibile una versione più recente di Jellyfin.",
            "Jellyfin {0} è disponibile",
            "Versione installata: {0}",
            "Jellyfin {0} è disponibile (versione installata: {1}). Le novità sono in Pannello di controllo → Release Check.",
            "Novità",
            "Notifica di prova di Release Check"),
        ["pt"] = new(
            "Procurar uma nova versão do Jellyfin",
            "Verifica no GitHub se há uma versão mais recente do Jellyfin.",
            "Jellyfin {0} está disponível",
            "Versão instalada: {0}",
            "Jellyfin {0} está disponível (versão instalada: {1}). As novidades estão em Painel → Release Check.",
            "Novidades",
            "Notificação de teste do Release Check"),
        ["nl"] = new(
            "Zoeken naar een nieuwe Jellyfin-versie",
            "Controleert op GitHub of er een nieuwere versie van Jellyfin beschikbaar is.",
            "Jellyfin {0} is beschikbaar",
            "Geïnstalleerde versie: {0}",
            "Jellyfin {0} is beschikbaar (geïnstalleerde versie: {1}). De release-opmerkingen staan in Dashboard → Release Check.",
            "Nieuw",
            "Testmelding van Release Check")
    };

    /// <summary>Textes pour une culture Jellyfin (fr, pt-BR, en-US…).</summary>
    public static Texts For(string? culture)
    {
        var code = (culture ?? string.Empty).Split('-', '_')[0];
        return _texts.TryGetValue(code, out var texts) ? texts : _texts["en"];
    }

    /// <summary>Remplace {0}, {1}… sans dépendre de la culture.</summary>
    public static string Format(string text, params object[] args)
        => string.Format(System.Globalization.CultureInfo.InvariantCulture, text, args);
}
