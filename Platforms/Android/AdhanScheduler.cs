using global::Android.App;
using global::Android.Content;
using global::Android.OS;
using global::AndroidX.Core.App;
using AlMithaq.Core.Logic;
using AlMithaq.Features.PrayerTimes.Services;

namespace AlMithaq.Platforms.Android;

public static class AdhanScheduler
{
    private static Context AppContext => global::Android.App.Application.Context;
    private static AlarmManager Manager => (AlarmManager)AppContext.GetSystemService(Context.AlarmService)!;
    public static bool CanSchedule => !OperatingSystem.IsAndroidVersionAtLeast(31) || Manager.CanScheduleExactAlarms();
    public const string PermissionChanged = "android.app.action.SCHEDULE_EXACT_ALARM_PERMISSION_STATE_CHANGED";
    public static string Status
    {
        get
        {
            if (!AdhanSettings.Enabled) return "الأذان غير مفعّل";
            if (!NotificationManagerCompat.From(AppContext)!.AreNotificationsEnabled()) return "اسمح بإشعارات التطبيق لتفعيل تنبيه الأذان";
            if (!CanSchedule) return "يلزم السماح بالمنبهات والتذكيرات الدقيقة";
            if (new LocationService().Saved() is null) return "حدد موقعك أولًا من مواقيت الصلاة";
            if (!Enumerable.Range(0, 5).Any(AdhanSettings.ForPrayer)) return "اختر صلاة واحدة على الأقل";
            var error = Preferences.Get("adhan.error", "");
            if (error.Length > 0) return error;
            var last = Preferences.Get("adhan.coverage-end", 0L);
            if (last <= DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() || new LocationService().Saved() is not { } location)
                return "الإشعارات والمنبهات الدقيقة مسموحة · لا توجد تنبيهات قادمة مجدولة";
            if (LocationTimeZones.TryZone(location.Location) is not { } zone) return "أعد تحديد المنطقة الزمنية للموقع من الإعدادات.";
            var end = zone.Convert(DateTimeOffset.FromUnixTimeMilliseconds(last));
            var status = $"الإشعارات والمنبهات الدقيقة مسموحة\nآخر موعد مجدول: {end:dd/MM/yyyy HH:mm}";
            var now = PrayerService.Now(location.Location);
            status += "\n" + PrayerService.SourceDescription(location.Location,now.Date);
            if (PrayerSettings.OfficialCity(location.Location) is not null && end.Date < now.Date.AddDays(6))
                status += "\nجدول الأيام القادمة غير مكتمل؛ حدّث جدول المدينة من الإعدادات.";
            return status;
        }
    }
    internal static PendingIntentFlags PendingFlags => PendingIntentFlags.UpdateCurrent | (OperatingSystem.IsAndroidVersionAtLeast(23) ? PendingIntentFlags.Immutable : 0);
    private static PendingIntent Pending(int slot, Intent intent) => PendingIntent.GetBroadcast(AppContext, 8100 + slot, intent, PendingFlags)!;
    private static void Schedule(long at, PendingIntent pending)
    {
        // Prayer alarms are user-facing alarm-clock events; Android does not batch these in Doze.
        using var launch = AppContext.PackageManager!.GetLaunchIntentForPackage(AppContext.PackageName!)!;
        using var show = PendingIntent.GetActivity(AppContext, 8098, launch, PendingFlags)!;
        using var clock = new AlarmManager.AlarmClockInfo(at, show);
        Manager.SetAlarmClock(clock, pending);
    }
    private static readonly object SchedulingGate=new();
    public static void Refresh()
    {
        lock(SchedulingGate) RefreshCore();
    }
    private static void RefreshCore()
    {
        // Stable request IDs let settings changes cancel every previously scheduled event.
        for (var i = 0; i < 36; i++)
        {
            using var old = Pending(i, new Intent(AppContext, typeof(AdhanAlarmReceiver)));
            Manager.Cancel(old);
        }
        var generation = Guid.NewGuid().ToString("N"); Preferences.Set("adhan.generation", generation);
        Preferences.Set("adhan.error", "");
        Preferences.Remove("adhan.coverage-end");
        if (!AdhanSettings.Enabled || !CanSchedule || !NotificationManagerCompat.From(AppContext)!.AreNotificationsEnabled()) return;
        var location = new LocationService().Saved(); if (location is null || LocationTimeZones.TryZone(location.Location) is null) return;
        var selected = Enumerable.Range(0, 5).Where(AdhanSettings.ForPrayer).Select(i => AdhanSettings.Prayers[i]).ToHashSet();
        var service = new PrayerService();
        var alarms = AdhanPlan.Build(PrayerService.Now(location.Location), PrayerService.Zone(location.Location), d => service.GetDay(location.Location, d), selected);
        if (alarms.Count == 0 && selected.Count > 0 && PrayerSettings.OfficialCity(location.Location) is { } city)
            Preferences.Set("adhan.error", "لا تتوفر مواعيد رسمية قادمة محفوظة؛ اتصل بالإنترنت وحدّث جدول المدينة.");
        foreach (var alarm in alarms)
        {
            using var intent = new Intent(AppContext, typeof(AdhanAlarmReceiver));
            intent.PutExtra("generation", generation); intent.PutExtra("name", alarm.Name); intent.PutExtra("at", alarm.At);
            using var pending = Pending(alarm.Slot, intent);
            Schedule(alarm.At, pending);
            Preferences.Set("adhan.coverage-end", alarm.At);
        }
        global::Android.Util.Log.Info("AlMithaq.Adhan", $"Scheduled {alarms.Count} alarms; voice={AdhanSettings.Voice}");
    }
    public static void TestAlarm()
    {
        if (!AdhanSettings.Enabled || !CanSchedule || !NotificationManagerCompat.From(AppContext)!.AreNotificationsEnabled()) throw new InvalidOperationException("فعّل الأذان واسمح بالتنبيهات الدقيقة أولًا");
        var at = DateTimeOffset.UtcNow.AddSeconds(10).ToUnixTimeMilliseconds();
        using var intent = new Intent(AppContext, typeof(AdhanAlarmReceiver)); intent.PutExtra("name", "اختبار الأذان"); intent.PutExtra("at", at); intent.PutExtra("generation", Preferences.Get("adhan.generation", ""));
        using var pending = Pending(35, intent); Schedule(at, pending);
    }
}

[BroadcastReceiver(Enabled = true, Exported = false)]
public sealed class AdhanAlarmReceiver : BroadcastReceiver
{
    public override void OnReceive(Context? context, Intent? intent)
    {
        if (context is null || intent is null || !AdhanSettings.Enabled) return;
        var generation = intent.GetStringExtra("generation");
        if (generation != Preferences.Get("adhan.generation", "") || !AdhanPlan.CanPlay(intent.GetLongExtra("at", 0), DateTimeOffset.UtcNow.ToUnixTimeMilliseconds())) return;
        var scheduled = intent.GetLongExtra("at", 0);
        var received = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        Preferences.Set("adhan.last.scheduled", scheduled); Preferences.Set("adhan.last.received", received);
        global::Android.Util.Log.Info("AlMithaq.Adhan", $"Alarm received; deliveryDelayMs={received-scheduled}");
        try
        {
            using var playback = new Intent(context, typeof(AdhanPlaybackService));
            playback.PutExtra("name", intent.GetStringExtra("name") ?? "الصلاة");
            playback.PutExtra("scheduledAt", scheduled);
            global::AndroidX.Core.Content.ContextCompat.StartForegroundService(context, playback);
        }
        catch (Exception ex) { Preferences.Set("adhan.error", "تعذر تشغيل الأذان؛ افتح إعداداته للتحقق."); global::Android.Util.Log.Error("AlMithaq.Adhan", ex.ToString()); }
        // Keep calculations and the other reminder schedulers off the audio startup path.
        var work = GoAsync();
        _ = Task.Run(() => { try { AdhanCoordinator.Refresh(); } finally { work?.Finish(); } });
    }
}

[BroadcastReceiver(Enabled = true, Exported = true)]
[IntentFilter([Intent.ActionBootCompleted, Intent.ActionTimeChanged, Intent.ActionTimezoneChanged, Intent.ActionMyPackageReplaced, AdhanScheduler.PermissionChanged])]
public sealed class AdhanRestoreReceiver : BroadcastReceiver
{
    public override void OnReceive(Context? context, Intent? intent)
    {
        if (intent?.Action is not (Intent.ActionBootCompleted or Intent.ActionTimeChanged or Intent.ActionTimezoneChanged or Intent.ActionMyPackageReplaced or AdhanScheduler.PermissionChanged)) return;
        TimeZoneInfo.ClearCachedData(); AdhanCoordinator.Refresh(); AlMithaq.Features.Quran.Services.WirdReminders.Refresh(); AlMithaq.Features.Kinship.KinshipCoordinator.Refresh();
    }
}
