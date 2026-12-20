using MediaBrowser.Model.Tasks;

namespace Jellyfin.Plugin.ReleaseCheck.Services;

/// <summary>Tâche planifiée qui interroge GitHub au démarrage puis toutes les 6 heures.</summary>
public class CheckReleasesTask(ReleaseService service) : IScheduledTask
{
    public string Name => "Rechercher une nouvelle version de Jellyfin";

    public string Key => "ReleaseCheckCheck";

    public string Description => "Vérifie sur GitHub si une version plus récente de Jellyfin est disponible.";

    public string Category => "Release Check";

    public async Task ExecuteAsync(IProgress<double> progress, CancellationToken cancellationToken)
    {
        await service.CheckAsync(force: true, cancellationToken).ConfigureAwait(false);
        progress.Report(100);
    }

    public IEnumerable<TaskTriggerInfo> GetDefaultTriggers() =>
    [
        new TaskTriggerInfo { Type = TaskTriggerInfoType.StartupTrigger },
        new TaskTriggerInfo { Type = TaskTriggerInfoType.IntervalTrigger, IntervalTicks = TimeSpan.FromHours(6).Ticks }
    ];
}
