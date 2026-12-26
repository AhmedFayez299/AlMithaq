using Android.App;
using Android.App.Job;
using Android.Content;
using AlMithaq.Features.PrayerTimes.Services;

namespace AlMithaq.Platforms.Android;

[Service(Name = "com.companyname.almithaq.PrayerRefreshJob", Permission = "android.permission.BIND_JOB_SERVICE", Exported = true)]
public sealed class PrayerRefreshJob : JobService
{
    private const int Id = 8471;
    private CancellationTokenSource? _cancel;
    public static void Schedule()
    {
        var context = global::Android.App.Application.Context;
        if (context.GetSystemService(Context.JobSchedulerService) is not JobScheduler jobs || jobs.GetPendingJob(Id) is not null) return;
        using var component = new ComponentName(context, Java.Lang.Class.FromType(typeof(PrayerRefreshJob)));
        using var builder = new JobInfo.Builder(Id, component);
        using var job = builder.SetRequiredNetworkType(NetworkType.Any)!.SetPersisted(true)!
            .SetPeriodic((long)TimeSpan.FromHours(6).TotalMilliseconds)!.Build();
        jobs.Schedule(job!);
    }
    public override bool OnStartJob(JobParameters? parameters)
    {
        _cancel = new CancellationTokenSource(TimeSpan.FromSeconds(25));
        _ = RunAsync(parameters, _cancel.Token);
        return true;
    }
    private async Task RunAsync(JobParameters? parameters, CancellationToken token)
    {
        try { await PrayerRefreshCoordinator.RunAsync(token); }
        catch (Exception ex) { System.Diagnostics.Debug.WriteLine(ex); }
        finally { JobFinished(parameters, false); }
    }
    public override bool OnStopJob(JobParameters? parameters) { _cancel?.Cancel(); return false; }
}
