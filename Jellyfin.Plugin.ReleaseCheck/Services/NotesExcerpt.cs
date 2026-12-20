using System.Text.RegularExpressions;

namespace Jellyfin.Plugin.ReleaseCheck.Services;

/// <summary>Extrait des nouveautés envoyé dans les notifications externes.</summary>
public static partial class NotesExcerpt
{
    /// <summary>Premières lignes des nouveautés, sans images ni commentaires HTML, coupées à une fin de ligne.</summary>
    public static string Make(string notes, bool markdown, int maxLength = 1500)
    {
        var lines = new List<string>();
        var length = 0;
        var cut = false;
        foreach (var raw in HtmlComment().Replace(notes, string.Empty).Split('\n'))
        {
            var line = Image().Replace(raw.TrimEnd(), string.Empty);
            if (!markdown)
            {
                line = Heading().Replace(line, string.Empty).Replace("**", string.Empty, StringComparison.Ordinal);
            }

            if (line.Trim().Length == 0 && (lines.Count == 0 || lines[^1].Length == 0))
            {
                continue;
            }

            if (length + line.Length > maxLength)
            {
                cut = true;
                break;
            }

            lines.Add(line);
            length += line.Length + 1;
        }

        var result = string.Join('\n', lines).Trim();
        return cut && result.Length > 0 ? result + "\n…" : result;
    }

    [GeneratedRegex(@"<!--.*?-->", RegexOptions.Singleline)]
    private static partial Regex HtmlComment();

    [GeneratedRegex(@"!\[[^\]]*\]\([^)]*\)")]
    private static partial Regex Image();

    [GeneratedRegex(@"^\s*#+\s*")]
    private static partial Regex Heading();
}
