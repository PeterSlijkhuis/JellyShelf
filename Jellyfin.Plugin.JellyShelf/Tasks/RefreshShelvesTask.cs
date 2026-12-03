using Jellyfin.Plugin.JellyShelf.Engine;
using MediaBrowser.Model.Tasks;

namespace Jellyfin.Plugin.JellyShelf.Tasks;

public class RefreshShelvesTask : IScheduledTask
{
    private readonly ShelfEngine _engine;

    public RefreshShelvesTask(ShelfEngine engine)
    {
        _engine = engine;
    }

    public string Name => "Refresh JellyShelf shelves";

    public string Key => "JellyShelfRefresh";

    public string Description => "Re-evaluates every enabled shelf and updates its collection in place.";

    public string Category => "JellyShelf";

    public async Task ExecuteAsync(IProgress<double> progress, CancellationToken cancellationToken)
    {
        progress.Report(0);
        await _engine.RefreshAllAsync(null, cancellationToken).ConfigureAwait(false);
        progress.Report(100);
    }

    public IEnumerable<TaskTriggerInfo> GetDefaultTriggers()
    {
        yield return new TaskTriggerInfo
        {
            Type = TaskTriggerInfoType.DailyTrigger,
            TimeOfDayTicks = TimeSpan.FromHours(4).Ticks
        };
    }
}
