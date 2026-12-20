using System.Text;
using System.Text.RegularExpressions;

namespace Jellyfin.Plugin.ReleaseCheck.Services;

/// <summary>
/// Traduit un texte Markdown ligne par ligne sans abîmer sa mise en forme :
/// les puces, titres, blocs de code, liens, mentions @auteur et numéros #1234 restent intacts.
/// </summary>
public static partial class MarkdownTranslator
{
    /// <summary>Traduit une liste de textes ; le résultat doit avoir le même nombre d'éléments.</summary>
    public delegate Task<IReadOnlyList<string>> BatchTranslator(IReadOnlyList<string> texts, CancellationToken cancellationToken);

    public static async Task<string> TranslateAsync(string markdown, BatchTranslator translate, CancellationToken cancellationToken)
    {
        var lines = markdown.Replace("\r\n", "\n", StringComparison.Ordinal).Split('\n');
        var parsed = Parse(lines);
        var todo = parsed.Where(l => l.Masked is not null).ToList();
        if (todo.Count == 0)
        {
            return string.Join('\n', lines);
        }

        var translated = await translate(todo.Select(l => l.Masked!).ToList(), cancellationToken).ConfigureAwait(false);

        // Lignes où le traducteur a perdu un repère : on retraduit les morceaux de texte un par un.
        var broken = new List<ParsedLine>();
        for (var i = 0; i < todo.Count; i++)
        {
            var restored = i < translated.Count ? Unmask(translated[i], todo[i].Tokens) : null;
            if (restored is null)
            {
                broken.Add(todo[i]);
            }
            else
            {
                todo[i].Result = todo[i].Prefix + restored + todo[i].Suffix;
            }
        }

        if (broken.Count > 0)
        {
            await TranslatePiecewiseAsync(broken, translate, cancellationToken).ConfigureAwait(false);
        }

        return string.Join('\n', parsed.Select(l => l.Result));
    }

    /// <summary>Découpe le texte en lignes ; seules celles qui contiennent du texte à traduire reçoivent <see cref="ParsedLine.Masked"/>.</summary>
    internal static List<ParsedLine> Parse(IEnumerable<string> lines)
    {
        var result = new List<ParsedLine>();
        var inFence = false;
        foreach (var line in lines)
        {
            var item = new ParsedLine(line);
            result.Add(item);

            if (FenceRegex().IsMatch(line))
            {
                inFence = !inFence;
                continue;
            }

            if (inFence || line.StartsWith("    ", StringComparison.Ordinal) || line.StartsWith('\t'))
            {
                continue;
            }

            var prefix = PrefixRegex().Match(line).Value;
            var rest = line[prefix.Length..];
            var suffix = SuffixRegex().Match(rest).Value;
            var text = rest[..(rest.Length - suffix.Length)];

            if (!LetterRegex().IsMatch(StripProtected(text)))
            {
                continue;
            }

            var tokens = new List<string>();
            var masked = ProtectRegex().Replace(text, m =>
            {
                // Lien [texte](adresse) : on garde l'adresse, le texte reste traduisible.
                if (m.Groups["label"].Success)
                {
                    tokens.Add("[");
                    var open = tokens.Count - 1;
                    tokens.Add("](" + m.Groups["target"].Value + ")");
                    return Token(open) + m.Groups["label"].Value + Token(open + 1);
                }

                tokens.Add(m.Value);
                return Token(tokens.Count - 1);
            });

            item.Prefix = prefix;
            item.Suffix = suffix;
            item.Text = text;
            item.Masked = masked;
            item.Tokens = tokens;
        }

        return result;
    }

    /// <summary>Remet les éléments protégés ; renvoie null si un repère manque ou est en double.</summary>
    internal static string? Unmask(string translated, IReadOnlyList<string> tokens)
    {
        // Certains traducteurs ajoutent des espaces dans les repères : ⟦ 1 ⟧.
        var normalized = LooseTokenRegex().Replace(translated, m => Token(int.Parse(m.Groups[1].Value, System.Globalization.CultureInfo.InvariantCulture)));
        var seen = new int[tokens.Count];
        var unknown = false;
        var restored = TokenRegex().Replace(normalized, m =>
        {
            var index = int.Parse(m.Groups[1].Value, System.Globalization.CultureInfo.InvariantCulture);
            if (index >= tokens.Count)
            {
                unknown = true;
                return m.Value;
            }

            seen[index]++;
            return tokens[index];
        });

        return unknown || seen.Any(c => c != 1) ? null : restored.Trim();
    }

    private static async Task TranslatePiecewiseAsync(List<ParsedLine> lines, BatchTranslator translate, CancellationToken cancellationToken)
    {
        var pieces = new List<string>();
        var plans = new List<List<(bool Translate, string Value)>>();
        foreach (var line in lines)
        {
            var plan = new List<(bool, string)>();
            var last = 0;
            foreach (Match m in ProtectRegex().Matches(line.Text))
            {
                AddText(plan, pieces, line.Text[last..m.Index]);
                if (m.Groups["label"].Success)
                {
                    plan.Add((false, "["));
                    AddText(plan, pieces, m.Groups["label"].Value);
                    plan.Add((false, "](" + m.Groups["target"].Value + ")"));
                }
                else
                {
                    plan.Add((false, m.Value));
                }

                last = m.Index + m.Length;
            }

            AddText(plan, pieces, line.Text[last..]);
            plans.Add(plan);
        }

        var translated = pieces.Count == 0 ? [] : await translate(pieces, cancellationToken).ConfigureAwait(false);
        var next = 0;
        for (var i = 0; i < lines.Count; i++)
        {
            var sb = new StringBuilder(lines[i].Prefix);
            foreach (var (isText, value) in plans[i])
            {
                if (!isText)
                {
                    sb.Append(value);
                    continue;
                }

                var piece = next < translated.Count ? translated[next] : value;
                next++;
                // Conserve les espaces autour du morceau, que les traducteurs suppriment souvent.
                var lead = value.Length - value.TrimStart().Length;
                var trail = value.Length - value.TrimEnd().Length;
                sb.Append(value[..lead]).Append(piece.Trim()).Append(value[(value.Length - trail)..]);
            }

            lines[i].Result = sb.Append(lines[i].Suffix).ToString();
        }
    }

    private static void AddText(List<(bool, string)> plan, List<string> pieces, string text)
    {
        if (text.Length == 0)
        {
            return;
        }

        if (LetterRegex().IsMatch(text))
        {
            plan.Add((true, text));
            pieces.Add(text);
        }
        else
        {
            plan.Add((false, text));
        }
    }

    private static string StripProtected(string text) => ProtectRegex().Replace(text, m => m.Groups["label"].Success ? m.Groups["label"].Value : string.Empty);

    private static string Token(int index) => $"⟦{index}⟧";

    internal sealed class ParsedLine(string original)
    {
        public string Original { get; } = original;

        public string Prefix { get; set; } = string.Empty;

        public string Suffix { get; set; } = string.Empty;

        public string Text { get; set; } = string.Empty;

        public string? Masked { get; set; }

        public List<string> Tokens { get; set; } = [];

        public string Result { get; set; } = original;
    }

    [GeneratedRegex(@"^\s*(```|~~~)")]
    private static partial Regex FenceRegex();

    // Titres, citations, puces, listes numérotées, cases à cocher, emphase en début de ligne.
    [GeneratedRegex(@"^\s*(?:#{1,6}\s+|>\s*)*(?:(?:[-*+]|\d+[.)])\s+(?:\[[ xX]\]\s+)?)?")]
    private static partial Regex PrefixRegex();

    // Fin de ligne du style GitHub « by @auteur in https://… » et liens « Full Changelog ».
    [GeneratedRegex(@"(?:\s+(?:by|par)\s+@[\w\-\[\]]+(?:\s*,\s*@[\w\-\[\]]+)*(?:\s+in\s+\S+)?|\s+in\s+(?:https?://\S+|#\d+))\s*$", RegexOptions.IgnoreCase)]
    private static partial Regex SuffixRegex();

    // Éléments à ne jamais traduire.
    [GeneratedRegex(@"(?<code>`+[^`]+`+)|!\[[^\]]*\]\([^)]*\)|\[(?<label>[^\]]+)\]\((?<target>[^)\s]+)\)|<[^>\s]+>|https?://[^\s)>\]]+|@[\w\-\[\]]+|(?<![\w&])#\d+\b|\b[\w.\-]+/[\w.\-]+#\d+\b|\b[0-9a-f]{7,40}\b|\bv?\d+\.\d+(?:\.\d+)*(?:-[\w.]+)?\b|\*\*")]
    private static partial Regex ProtectRegex();

    [GeneratedRegex(@"\p{L}{2,}")]
    private static partial Regex LetterRegex();

    [GeneratedRegex(@"⟦(\d+)⟧")]
    private static partial Regex TokenRegex();

    [GeneratedRegex(@"⟦\s*(\d+)\s*⟧")]
    private static partial Regex LooseTokenRegex();
}
