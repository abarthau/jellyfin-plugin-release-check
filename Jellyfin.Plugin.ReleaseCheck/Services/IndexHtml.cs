namespace Jellyfin.Plugin.ReleaseCheck.Services;

/// <summary>Ajout de la balise du script dans la page index.html de l'interface web.</summary>
public static class IndexHtml
{
    public const string Marker = "<!-- ReleaseCheck -->";

    // Chemin relatif à /web/ : fonctionne aussi quand Jellyfin est servi sous un sous-chemin (ex. /jellyfin/web/).
    public const string ScriptTag = Marker + "<script defer src=\"../ReleaseCheck/ClientScript\"></script>";

    /// <summary>Ajoute la balise avant &lt;/body&gt; si elle n'y est pas déjà.</summary>
    public static string Inject(string html)
    {
        if (html.Contains(Marker, StringComparison.Ordinal))
        {
            return html;
        }

        var index = html.LastIndexOf("</body>", StringComparison.OrdinalIgnoreCase);
        return index < 0 ? html + ScriptTag : html.Insert(index, ScriptTag);
    }
}
