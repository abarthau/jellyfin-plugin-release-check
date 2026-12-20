using System.Collections.Concurrent;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Jellyfin.Plugin.ReleaseCheck.Configuration;
using MediaBrowser.Controller.Configuration;
using Microsoft.Extensions.Logging;

namespace Jellyfin.Plugin.ReleaseCheck.Services;

/// <summary>Résultat d'une traduction de notes de version.</summary>
public sealed record TranslationResult(string Text, string Language, bool Translated, string? Error);

/// <summary>Traduit les notes de version (rédigées en anglais) avec le service choisi dans les réglages.</summary>
public sealed class TranslationService(
    IHttpClientFactory httpClientFactory,
    IServerConfigurationManager serverConfiguration,
    ILogger<TranslationService> logger)
{
    private const string SourceLanguage = "en";

    // Taille maximale d'une requête : les services refusent les textes trop longs.
    private const int MaxChunkLength = 4000;

    private readonly ConcurrentDictionary<string, string> _cache = new();

    private static PluginConfiguration Config => Plugin.Instance!.Configuration;

    /// <summary>
    /// Langue cible : celle imposée dans les réglages, sinon celle de l'interface de l'utilisateur,
    /// sinon celle du serveur.
    /// </summary>
    public string ResolveLanguage(string? requested)
    {
        foreach (var candidate in new[] { Config.TargetLanguage, requested, serverConfiguration.Configuration.UICulture })
        {
            if (!string.IsNullOrWhiteSpace(candidate))
            {
                return candidate.Trim().Replace('_', '-');
            }
        }

        return SourceLanguage;
    }

    public void ClearCache() => _cache.Clear();

    public async Task<TranslationResult> TranslateAsync(string markdown, string? requestedLanguage, CancellationToken cancellationToken)
    {
        var language = ResolveLanguage(requestedLanguage);
        var provider = Config.TranslationProvider;
        if (provider == TranslationProvider.None || BaseLanguage(language) == SourceLanguage || string.IsNullOrWhiteSpace(markdown))
        {
            return new TranslationResult(markdown, language, false, null);
        }

        var key = $"{provider}|{language}|{markdown}";
        if (_cache.TryGetValue(key, out var cached))
        {
            return new TranslationResult(cached, language, true, null);
        }

        try
        {
            var text = await MarkdownTranslator.TranslateAsync(
                markdown,
                (texts, ct) => TranslateBatchAsync(provider, texts, language, ct),
                cancellationToken).ConfigureAwait(false);
            _cache[key] = text;
            return new TranslationResult(text, language, true, null);
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or JsonException or InvalidOperationException)
        {
            logger.LogWarning(ex, "Traduction impossible avec {Provider} vers {Language}", provider, language);
            return new TranslationResult(markdown, language, false, ex.Message);
        }
    }

    private async Task<IReadOnlyList<string>> TranslateBatchAsync(TranslationProvider provider, IReadOnlyList<string> texts, string language, CancellationToken cancellationToken)
    {
        var result = new List<string>(texts.Count);
        foreach (var chunk in Chunk(texts))
        {
            var translated = provider switch
            {
                TranslationProvider.Google => await GoogleAsync(chunk, language, cancellationToken).ConfigureAwait(false),
                TranslationProvider.LibreTranslate => await LibreTranslateAsync(chunk, language, cancellationToken).ConfigureAwait(false),
                TranslationProvider.DeepL => await DeepLAsync(chunk, language, cancellationToken).ConfigureAwait(false),
                _ => chunk
            };
            result.AddRange(translated);
        }

        return result;
    }

    // Regroupe les lignes en paquets d'au plus MaxChunkLength caractères.
    private static IEnumerable<List<string>> Chunk(IReadOnlyList<string> texts)
    {
        var chunk = new List<string>();
        var length = 0;
        foreach (var text in texts)
        {
            if (chunk.Count > 0 && length + text.Length + 1 > MaxChunkLength)
            {
                yield return chunk;
                chunk = [];
                length = 0;
            }

            chunk.Add(text);
            length += text.Length + 1;
        }

        if (chunk.Count > 0)
        {
            yield return chunk;
        }
    }

    // Google : point d'accès « dict-chrome-ex » (un texte par paramètre q), puis « gtx » s'il est refusé.
    private async Task<IReadOnlyList<string>> GoogleAsync(List<string> texts, string language, CancellationToken cancellationToken)
    {
        try
        {
            return await GoogleDictAsync(texts, language, cancellationToken).ConfigureAwait(false);
        }
        catch (Exception ex) when (ex is HttpRequestException or JsonException or InvalidOperationException)
        {
            logger.LogDebug(ex, "Google (dict-chrome-ex) indisponible, essai avec gtx");
        }

        return await GoogleGtxAsync(texts, language, cancellationToken).ConfigureAwait(false);
    }

    private async Task<IReadOnlyList<string>> GoogleDictAsync(List<string> texts, string language, CancellationToken cancellationToken)
    {
        var url = $"https://clients5.google.com/translate_a/t?client=dict-chrome-ex&sl={SourceLanguage}&tl={Uri.EscapeDataString(GoogleLanguage(language))}";
        using var content = new FormUrlEncodedContent(texts.Select(t => new KeyValuePair<string, string>("q", t)));
        using var response = await httpClientFactory.CreateClient().PostAsync(url, content, cancellationToken).ConfigureAwait(false);
        await EnsureSuccessAsync(response, "Google", cancellationToken).ConfigureAwait(false);

        using var json = await JsonDocument.ParseAsync(await response.Content.ReadAsStreamAsync(cancellationToken).ConfigureAwait(false), cancellationToken: cancellationToken).ConfigureAwait(false);
        // Chaque élément est soit le texte traduit, soit [texte, langue détectée].
        var result = json.RootElement.EnumerateArray()
            .Select(e => (e.ValueKind == JsonValueKind.Array ? e[0].GetString() : e.GetString()) ?? string.Empty)
            .ToList();
        if (result.Count != texts.Count)
        {
            throw new InvalidOperationException($"Google a renvoyé {result.Count} textes au lieu de {texts.Count}.");
        }

        return result;
    }

    // Ancien point d'accès « gtx » : lignes séparées par des retours à la ligne.
    private async Task<IReadOnlyList<string>> GoogleGtxAsync(List<string> texts, string language, CancellationToken cancellationToken)
    {
        var joined = await GoogleRequestAsync(string.Join('\n', texts), language, cancellationToken).ConfigureAwait(false);
        var lines = joined.Replace("\r\n", "\n", StringComparison.Ordinal).TrimEnd('\n').Split('\n');
        if (lines.Length == texts.Count)
        {
            return lines;
        }

        // Le découpage n'a pas été respecté : on traduit ligne par ligne.
        var result = new List<string>(texts.Count);
        foreach (var text in texts)
        {
            result.Add(await GoogleRequestAsync(text, language, cancellationToken).ConfigureAwait(false));
        }

        return result;
    }

    private async Task<string> GoogleRequestAsync(string text, string language, CancellationToken cancellationToken)
    {
        var url = $"https://translate.googleapis.com/translate_a/single?client=gtx&sl={SourceLanguage}&tl={Uri.EscapeDataString(GoogleLanguage(language))}&dt=t";
        using var content = new FormUrlEncodedContent([new KeyValuePair<string, string>("q", text)]);
        using var response = await httpClientFactory.CreateClient().PostAsync(url, content, cancellationToken).ConfigureAwait(false);
        await EnsureSuccessAsync(response, "Google", cancellationToken).ConfigureAwait(false);

        using var json = await JsonDocument.ParseAsync(await response.Content.ReadAsStreamAsync(cancellationToken).ConfigureAwait(false), cancellationToken: cancellationToken).ConfigureAwait(false);
        var sb = new StringBuilder();
        foreach (var sentence in json.RootElement[0].EnumerateArray())
        {
            if (sentence[0].ValueKind == JsonValueKind.String)
            {
                sb.Append(sentence[0].GetString());
            }
        }

        return sb.ToString();
    }

    private async Task<IReadOnlyList<string>> LibreTranslateAsync(List<string> texts, string language, CancellationToken cancellationToken)
    {
        var baseUrl = Config.LibreTranslateUrl.Trim().TrimEnd('/');
        if (baseUrl.Length == 0)
        {
            throw new InvalidOperationException("Adresse LibreTranslate non renseignée.");
        }

        var body = new Dictionary<string, object>
        {
            ["q"] = texts,
            ["source"] = SourceLanguage,
            ["target"] = LibreLanguage(language),
            ["format"] = "text"
        };
        if (!string.IsNullOrWhiteSpace(Config.LibreTranslateApiKey))
        {
            body["api_key"] = Config.LibreTranslateApiKey.Trim();
        }

        using var response = await httpClientFactory.CreateClient().PostAsJsonAsync(baseUrl + "/translate", body, cancellationToken).ConfigureAwait(false);
        await EnsureSuccessAsync(response, "LibreTranslate", cancellationToken).ConfigureAwait(false);

        using var json = await JsonDocument.ParseAsync(await response.Content.ReadAsStreamAsync(cancellationToken).ConfigureAwait(false), cancellationToken: cancellationToken).ConfigureAwait(false);
        var translated = json.RootElement.GetProperty("translatedText");
        return translated.ValueKind == JsonValueKind.Array
            ? translated.EnumerateArray().Select(e => e.GetString() ?? string.Empty).ToList()
            : [translated.GetString() ?? string.Empty];
    }

    private async Task<IReadOnlyList<string>> DeepLAsync(List<string> texts, string language, CancellationToken cancellationToken)
    {
        var key = Config.DeepLApiKey.Trim();
        if (key.Length == 0)
        {
            throw new InvalidOperationException("Clé DeepL non renseignée.");
        }

        // Les clés gratuites se terminent par « :fx » et utilisent une autre adresse.
        var host = key.EndsWith(":fx", StringComparison.Ordinal) ? "https://api-free.deepl.com" : "https://api.deepl.com";
        using var request = new HttpRequestMessage(HttpMethod.Post, host + "/v2/translate")
        {
            Content = JsonContent.Create(new { text = texts, source_lang = "EN", target_lang = DeepLLanguage(language) })
        };
        request.Headers.Authorization = new AuthenticationHeaderValue("DeepL-Auth-Key", key);

        using var response = await httpClientFactory.CreateClient().SendAsync(request, cancellationToken).ConfigureAwait(false);
        await EnsureSuccessAsync(response, "DeepL", cancellationToken).ConfigureAwait(false);

        using var json = await JsonDocument.ParseAsync(await response.Content.ReadAsStreamAsync(cancellationToken).ConfigureAwait(false), cancellationToken: cancellationToken).ConfigureAwait(false);
        return json.RootElement.GetProperty("translations").EnumerateArray()
            .Select(t => t.GetProperty("text").GetString() ?? string.Empty)
            .ToList();
    }

    private static async Task EnsureSuccessAsync(HttpResponseMessage response, string service, CancellationToken cancellationToken)
    {
        if (response.IsSuccessStatusCode)
        {
            return;
        }

        var detail = await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
        if (detail.Length > 200)
        {
            detail = detail[..200];
        }

        throw new HttpRequestException($"{service} a répondu {(int)response.StatusCode} {response.ReasonPhrase} {detail}".Trim());
    }

    internal static string BaseLanguage(string language) => language.Split('-')[0].ToLowerInvariant();

    // Codes de langue attendus par chaque service, à partir des codes de Jellyfin (fr, pt-BR, zh-CN…).
    internal static string GoogleLanguage(string language)
    {
        var lower = language.ToLowerInvariant();
        return lower switch
        {
            "zh-cn" or "zh-hans" or "zh" => "zh-CN",
            "zh-tw" or "zh-hk" or "zh-hant" => "zh-TW",
            "he" => "iw",
            "pt-br" or "pt-pt" => "pt",
            _ => BaseLanguage(language)
        };
    }

    internal static string LibreLanguage(string language)
    {
        var lower = language.ToLowerInvariant();
        return lower switch
        {
            "zh-tw" or "zh-hk" or "zh-hant" => "zt",
            "pt-br" => "pb",
            _ => BaseLanguage(language)
        };
    }

    internal static string DeepLLanguage(string language)
    {
        var lower = language.ToLowerInvariant();
        return lower switch
        {
            "pt-br" => "PT-BR",
            "pt" or "pt-pt" => "PT-PT",
            "zh-tw" or "zh-hk" or "zh-hant" => "ZH-HANT",
            "zh" or "zh-cn" or "zh-hans" => "ZH-HANS",
            "en-gb" => "EN-GB",
            _ => BaseLanguage(language).ToUpperInvariant()
        };
    }
}
