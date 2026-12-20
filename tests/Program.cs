using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using Jellyfin.Plugin.ReleaseCheck.Services;

var failures = 0;

void Check(bool condition, string name)
{
    Console.WriteLine($"{(condition ? "OK   " : "ÉCHEC")} {name}");
    if (!condition)
    {
        failures++;
    }
}

void Equal(string expected, string actual, string name)
{
    Check(expected == actual, name);
    if (expected != actual)
    {
        Console.WriteLine($"      attendu : {expected}\n      obtenu  : {actual}");
    }
}

// ---- Numéros de version -------------------------------------------------------

ReleaseVersion V(string tag) => ReleaseVersion.TryParse(tag) ?? throw new InvalidOperationException(tag);

Check(V("v12.4.1").CompareTo(V("12.4.0")) > 0, "12.4.1 > 12.4.0");
Check(V("v12.5.0-rc1").CompareTo(V("v12.4.9")) > 0, "12.5.0-rc1 > 12.4.9");
Check(V("v12.5.0-rc1").CompareTo(V("v12.5.0")) < 0, "12.5.0-rc1 < 12.5.0");
Check(V("v12.5.0-rc10").CompareTo(V("v12.5.0-rc2")) > 0, "rc10 > rc2");
Check(V("v12.5.0-rc1").CompareTo(V("v12.5.0-beta3")) > 0, "rc1 > beta3");
Check(V("12.4").CompareTo(V("12.4.0")) == 0, "12.4 == 12.4.0");
Check(ReleaseVersion.FromServer(new Version(12, 4, 0, 0)).CompareTo(V("v12.4.0")) == 0, "version serveur à 4 nombres");
Check(V("v12.5.0-rc1").IsPreRelease && !V("v12.5.0").IsPreRelease, "détection des versions de test");
Check(ReleaseVersion.TryParse("nightly") is null, "étiquette sans numéro ignorée");
Equal("12.5.0-rc1", V("v12.5.0-RC1").ToString(), "affichage d'une version de test");

// ---- Injection dans index.html -----------------------------------------------

var html = "<html><body><div></div></body></html>";
var injected = IndexHtml.Inject(html);
Check(injected.Contains(IndexHtml.ScriptTag + "</body>", StringComparison.Ordinal), "balise ajoutée avant </body>");
Equal(injected, IndexHtml.Inject(injected), "balise ajoutée une seule fois");

// ---- Traduction du Markdown --------------------------------------------------

// Faux traducteur : met en majuscules ce qui est hors repères, comme le ferait un vrai service.
static Task<IReadOnlyList<string>> Upper(IReadOnlyList<string> texts, CancellationToken ct)
    => Task.FromResult<IReadOnlyList<string>>(texts.Select(t => System.Text.RegularExpressions.Regex.Replace(t, @"[a-z]+", m => m.Value.ToUpperInvariant())).ToList());

// Traducteur qui perd les repères : le plugin doit retraduire morceau par morceau.
static Task<IReadOnlyList<string>> Lossy(IReadOnlyList<string> texts, CancellationToken ct)
    => Task.FromResult<IReadOnlyList<string>>(texts.Select(t => t.Replace("⟦", "[", StringComparison.Ordinal).ToUpperInvariant()).ToList());

async Task<string> Translate(string md, MarkdownTranslator.BatchTranslator tr) => await MarkdownTranslator.TranslateAsync(md, tr, CancellationToken.None);

Equal(
    "* FIX CRASH WHEN `playbackInfo` IS NULL by @someone in https://github.com/jellyfin/jellyfin/pull/1234",
    await Translate("* Fix crash when `playbackInfo` is null by @someone in https://github.com/jellyfin/jellyfin/pull/1234", Upper),
    "ligne de changelog GitHub");
Equal("## WHAT'S CHANGED", await Translate("## What's Changed", Upper), "titre");
Equal(
    "**FULL CHANGELOG**: https://github.com/jellyfin/jellyfin/compare/v12.4.0...v12.4.1",
    await Translate("**Full Changelog**: https://github.com/jellyfin/jellyfin/compare/v12.4.0...v12.4.1", Upper),
    "lien de comparaison");
Equal("SEE [THE DOCS](https://jellyfin.org/docs) FOR #5678", await Translate("See [the docs](https://jellyfin.org/docs) for #5678", Upper), "lien Markdown et numéro");
Equal("```\nkeep this\n```\nDONE", await Translate("```\nkeep this\n```\nDone", Upper), "bloc de code intact");
Equal("UPDATE TO 12.4.1 NOW", await Translate("Update to 12.4.1 now", Upper), "numéro de version intact");
Equal("- [ ] TODO ITEM", await Translate("- [ ] todo item", Upper), "case à cocher");
Equal("", await Translate("", Upper), "texte vide");
Equal(
    "* FIX `foo` CRASH in #12",
    await Translate("* Fix `foo` crash in #12", Lossy),
    "repère perdu : traduction morceau par morceau");

// ---- Extrait des nouveautés (notifications) ----------------------------------

var notes = "<!-- modèle -->\n# 🚀 Jellyfin 12.5\n\n![logo](https://x/y.png)\n\n## **Changements**\n\n* Correction A\n* Correction B\n";
Equal("# 🚀 Jellyfin 12.5\n\n## **Changements**\n\n* Correction A\n* Correction B", NotesExcerpt.Make(notes, markdown: true), "extrait Markdown sans image ni commentaire");
Equal("🚀 Jellyfin 12.5\n\nChangements\n\n* Correction A\n* Correction B", NotesExcerpt.Make(notes, markdown: false), "extrait en texte brut");
Equal("# 🚀 Jellyfin 12.5\n\n## **Changements**\n…", NotesExcerpt.Make(notes, markdown: true, maxLength: 40), "extrait coupé à une fin de ligne");

// ---- Essai réel (facultatif) -------------------------------------------------

if (args.Length > 0 && args[0] == "--live")
{
    var lang = args.Length > 1 ? args[1] : "fr";
    using var http = new HttpClient();
    http.DefaultRequestHeaders.UserAgent.Add(new ProductInfoHeaderValue("Jellyfin-ReleaseCheck-Tests", "1.0"));
    var json = await http.GetStringAsync("https://api.github.com/repos/jellyfin/jellyfin/releases?per_page=1");
    using var doc = JsonDocument.Parse(json);
    var release = doc.RootElement[0];
    var body = release.GetProperty("body").GetString() ?? string.Empty;
    Console.WriteLine($"\n==== {release.GetProperty("tag_name").GetString()} → {lang} ====\n");

    async Task<IReadOnlyList<string>> Google(IReadOnlyList<string> texts, CancellationToken ct)
    {
        // Même point d'accès que le plugin (TranslationService.GoogleDictAsync).
        using var content = new FormUrlEncodedContent(texts.Select(t => new KeyValuePair<string, string>("q", t)));
        using var response = await http.PostAsync($"https://clients5.google.com/translate_a/t?client=dict-chrome-ex&sl=en&tl={lang}", content, ct);
        response.EnsureSuccessStatusCode();
        using var result = JsonDocument.Parse(await response.Content.ReadAsStringAsync(ct));
        var lines = result.RootElement.EnumerateArray()
            .Select(e => (e.ValueKind == JsonValueKind.Array ? e[0].GetString() : e.GetString()) ?? string.Empty)
            .ToList();
        Check(lines.Count == texts.Count, $"Google renvoie autant de textes que demandé ({texts.Count})");
        return lines;
    }

    // Les premières lignes suffisent pour juger du résultat.
    var sample = string.Join('\n', body.Replace("\r\n", "\n", StringComparison.Ordinal).Split('\n').Take(40));
    Console.WriteLine(await Translate(sample, Google));
}

Console.WriteLine(failures == 0 ? "\nTous les tests sont passés." : $"\n{failures} test(s) en échec.");
return failures == 0 ? 0 : 1;
