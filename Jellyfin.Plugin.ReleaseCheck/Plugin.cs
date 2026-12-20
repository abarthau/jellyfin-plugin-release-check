using Jellyfin.Plugin.ReleaseCheck.Configuration;
using MediaBrowser.Common.Configuration;
using MediaBrowser.Common.Plugins;
using MediaBrowser.Model.Plugins;
using MediaBrowser.Model.Serialization;

namespace Jellyfin.Plugin.ReleaseCheck;

/// <summary>Point d'entrée du plugin.</summary>
public class Plugin : BasePlugin<PluginConfiguration>, IHasWebPages
{
    public Plugin(IApplicationPaths applicationPaths, IXmlSerializer xmlSerializer)
        : base(applicationPaths, xmlSerializer)
    {
        Instance = this;
    }

    public static Plugin? Instance { get; private set; }

    public override string Name => "Release Check";

    public override string Description =>
        "Signale sur le tableau de bord qu'une nouvelle version de Jellyfin est disponible et affiche ses nouveautés traduites.";

    // Ne jamais changer : Jellyfin identifie le plugin et sa configuration par ce GUID.
    public override Guid Id => Guid.Parse("514746b0-a95a-4aee-90cb-8c56ad432a31");

    public IEnumerable<PluginPageInfo> GetPages()
    {
        yield return new PluginPageInfo
        {
            Name = "ReleaseCheck",
            DisplayName = Name,
            EmbeddedResourcePath = GetType().Namespace + ".Configuration.configPage.html",
            EnableInMainMenu = true,
            MenuIcon = "system_update"
        };
    }
}
