using System.Reflection;
using System.Runtime.Loader;
using System.Text.Json;
using MediaBrowser.Controller;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Jellyfin.Plugin.ReleaseCheck.Services;

/// <summary>Contenu transmis par le plugin File Transformation.</summary>
public sealed class TransformationPayload
{
    public string? Contents { get; set; }
}

/// <summary>
/// Ajoute le script du bandeau à l'interface web de Jellyfin.
/// Si le plugin « File Transformation » est installé, la page est modifiée à la volée sans toucher au disque ;
/// sinon la balise est écrite dans index.html (elle est remise à chaque démarrage, après une mise à jour de Jellyfin).
/// </summary>
public sealed class ScriptInjector(IServerApplicationPaths paths, ILogger<ScriptInjector> logger) : IHostedService
{
    private static readonly Guid _transformationId = Guid.Parse("8e1f1a2c-4d3b-4f7e-9a6c-2b5d0e7f3c91");

    public Task StartAsync(CancellationToken cancellationToken)
    {
        try
        {
            if (!TryRegisterFileTransformation())
            {
                InjectIntoIndexFile();
            }
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Le bandeau du tableau de bord n'a pas pu être installé");
        }

        return Task.CompletedTask;
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    /// <summary>Appelée par File Transformation à chaque envoi de index.html.</summary>
    public static string TransformIndex(TransformationPayload payload) => IndexHtml.Inject(payload.Contents ?? string.Empty);

    private bool TryRegisterFileTransformation()
    {
        var assembly = AssemblyLoadContext.All
            .SelectMany(c => c.Assemblies)
            .FirstOrDefault(a => a.FullName?.Contains(".FileTransformation", StringComparison.Ordinal) == true);
        var register = assembly?.GetType("Jellyfin.Plugin.FileTransformation.PluginInterface")
            ?.GetMethod("RegisterTransformation", BindingFlags.Public | BindingFlags.Static);
        if (register is null)
        {
            return false;
        }

        // File Transformation attend un JObject (Newtonsoft) : on le crée avec la bibliothèque qu'il a chargée.
        var newtonsoft = (AssemblyLoadContext.GetLoadContext(assembly!)?.Assemblies ?? [])
            .Concat(AssemblyLoadContext.All.SelectMany(c => c.Assemblies))
            .FirstOrDefault(a => a.GetName().Name == "Newtonsoft.Json");
        var parse = newtonsoft?.GetType("Newtonsoft.Json.Linq.JObject")?.GetMethod("Parse", [typeof(string)]);
        if (parse is null)
        {
            return false;
        }

        var json = JsonSerializer.Serialize(new Dictionary<string, string>
        {
            ["id"] = _transformationId.ToString(),
            ["fileNamePattern"] = "index.html",
            ["callbackAssembly"] = GetType().Assembly.FullName!,
            ["callbackClass"] = typeof(ScriptInjector).FullName!,
            ["callbackMethod"] = nameof(TransformIndex)
        });
        register.Invoke(null, [parse.Invoke(null, [json])]);
        logger.LogInformation("Bandeau installé via le plugin File Transformation");
        return true;
    }

    private void InjectIntoIndexFile()
    {
        var file = Path.Combine(paths.WebPath, "index.html");
        if (!File.Exists(file))
        {
            logger.LogWarning("Fichier introuvable : {File}. Le bandeau ne sera pas affiché", file);
            return;
        }

        var html = File.ReadAllText(file);
        var updated = IndexHtml.Inject(html);
        if (updated == html)
        {
            return;
        }

        try
        {
            File.WriteAllText(file, updated);
            logger.LogInformation("Bandeau ajouté à {File}", file);
        }
        catch (Exception ex) when (ex is UnauthorizedAccessException or IOException)
        {
            logger.LogWarning(
                "Impossible de modifier {File} ({Message}). Installez le plugin « File Transformation » pour afficher le bandeau",
                file,
                ex.Message);
        }
    }
}
