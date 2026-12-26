using BackgroundTasks;
using Foundation;
using AlMithaq.Features.PrayerTimes.Services;

namespace AlMithaq.Platforms.iOS;
public static class PrayerRefreshTask
{
    public const string Identifier = "com.companyname.almithaq.prayer-refresh";
    public static void Register()
    {
        BGTaskScheduler.Shared.Register(Identifier, null, task => _ = RunAsync(task));
        Schedule();
    }
    public static void Schedule()
    {
        BGTaskScheduler.Shared.Cancel(Identifier);
        using var request = new BGAppRefreshTaskRequest(Identifier) { EarliestBeginDate = NSDate.FromTimeIntervalSinceNow(6 * 3600) };
        BGTaskScheduler.Shared.Submit(request, out var error);
        if (error is not null) System.Diagnostics.Debug.WriteLine(error.LocalizedDescription);
    }
    private static async Task RunAsync(BGTask task)
    {
        Schedule();
        using var cancel = new CancellationTokenSource(TimeSpan.FromSeconds(24));
        task.ExpirationHandler = cancel.Cancel;
        var success = false;
        try
        {
            if (Connectivity.Current.NetworkAccess == NetworkAccess.Internet)
            { await PrayerRefreshCoordinator.RunAsync(cancel.Token); success = !cancel.IsCancellationRequested; }
        }
        catch (Exception ex) { System.Diagnostics.Debug.WriteLine(ex); }
        finally { task.SetTaskCompleted(success); }
    }
}
