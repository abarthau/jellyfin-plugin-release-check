using MediaBrowser.Controller.Configuration;
using MediaBrowser.Model.Tasks;

namespace Jellyfin.Plugin.ReleaseCheck.Services;

/// <summary>Tâche planifiée qui interroge GitHub au démarrage puis toutes les 6 heures.</summary>
public class CheckReleasesTask(ReleaseService service, IServerConfigurationManager serverConfiguration) : IScheduledTask
{
    private ServerText.Texts Texts => ServerText.For(serverConfiguration.Configuration.UICulture);

    public string Name => Texts.TaskName;

    public string Key => "ReleaseCheckCheck";

    public string Description => Texts.TaskDescription;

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
