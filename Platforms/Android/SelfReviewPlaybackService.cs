using global::Android.App;
using global::Android.Content;
using global::Android.Content.PM;
using global::Android.OS;
using global::AndroidX.Core.App;

namespace AlMithaq.Platforms.Android;

// Holds only the active, session-owned media playback. Never records the microphone.
[Service(Enabled = true, Exported = false, ForegroundServiceType = ForegroundService.TypeMediaPlayback)]
public sealed class SelfReviewPlaybackService : Service
{
    private static Action? _stop;
    private static TaskCompletionSource? _ready;
    private static string? _lease;
    private string? _runningLease;
    public static async Task StartAsync(Action stop)
    {
        Stop();
        var lease = _lease = Guid.NewGuid().ToString("N"); _stop = stop;
        var ready = _ready = new(TaskCreationOptions.RunContinuationsAsynchronously);
        using var intent = new Intent(global::Android.App.Application.Context, typeof(SelfReviewPlaybackService));
        intent.PutExtra("lease", lease);
        global::AndroidX.Core.Content.ContextCompat.StartForegroundService(global::Android.App.Application.Context, intent);
        try { await ready.Task.WaitAsync(TimeSpan.FromSeconds(8)); }
        catch { if (_lease == lease) Stop(); throw; }
    }
    public static void Stop()
    {
        _lease = null; _stop = null; _ready?.TrySetCanceled(); _ready = null;
        using var intent = new Intent(global::Android.App.Application.Context, typeof(SelfReviewPlaybackService));
        global::Android.App.Application.Context.StopService(intent);
    }
    public override IBinder? OnBind(Intent? intent) => null;
    public override StartCommandResult OnStartCommand(Intent? intent, StartCommandFlags flags, int startId)
    {
        if (intent?.Action == "stop") { var action = _stop; Stop(); action?.Invoke(); return StartCommandResult.NotSticky; }
        using var channel = new NotificationChannel("self_review_audio", "تلاوة المراجعة الصوتية", NotificationImportance.Low);
        channel.SetSound(null, null);
        ((NotificationManager)GetSystemService(NotificationService)!).CreateNotificationChannel(channel);
        using var stop = new Intent(this, typeof(SelfReviewPlaybackService)).SetAction("stop");
        using var stopPending = PendingIntent.GetService(this, 9531, stop, AdhanScheduler.PendingFlags);
        using var open = PackageManager!.GetLaunchIntentForPackage(PackageName!);
        using var openPending = PendingIntent.GetActivity(this, 9532, open, AdhanScheduler.PendingFlags);
        using var builder = new NotificationCompat.Builder(this, "self_review_audio");
        builder.SetSmallIcon(Resource.Drawable.notification_wird).SetContentTitle("المراجعة الصوتية")
            .SetContentText("استماع المقطع · يمكنك إغلاق الشاشة").SetContentIntent(openPending)
            .SetOngoing(true).SetOnlyAlertOnce(true).AddAction(Resource.Drawable.notification_wird, "إيقاف", stopPending);
        StartForeground(9530, builder.Build());
        _runningLease = intent?.GetStringExtra("lease");
        if (_runningLease is null || _runningLease != _lease) StopSelf(startId);
        else _ready?.TrySetResult();
        return StartCommandResult.NotSticky;
    }
    public override void OnDestroy()
    {
        if (_runningLease is not null && _runningLease == _lease)
        {
            var stop = _stop; _lease = null; _stop = null; _ready?.TrySetCanceled(); _ready = null; stop?.Invoke();
        }
        StopForeground(StopForegroundFlags.Remove); base.OnDestroy();
    }
}

