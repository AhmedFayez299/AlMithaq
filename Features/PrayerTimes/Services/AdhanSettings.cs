namespace AlMithaq.Features.PrayerTimes.Services;

public static class AdhanSettings
{
    public static readonly string[] Prayers = ["الفجر", "الظهر", "العصر", "المغرب", "العشاء"];
    public static readonly string[] Voices = ["اذان الحرم المكي", "اذان الشيخ أحمد الحداد", "اذان الشيخ ناصر القطامي"];
    // Saved indices 0 and 1 retain their original voices; the new voice is appended.
    public static string AudioName(int voice) => voice switch { 0 => "adhan_ali_mulla", 2 => "adhan_naser", _ => "adhan_haddad" };
    public static string AudioExtension(int voice) => voice == 0 ? "mp3" : "m4a";
    public static string NotificationName(int voice) => voice switch { 0 => "adhan_ali_notice.caf", 2 => "adhan_naser_notice.caf", _ => "adhan_haddad_notice.caf" };
    public static bool Enabled { get => Preferences.Get("adhan.enabled", false); set => Preferences.Set("adhan.enabled", value); }
    public static int Voice { get => Math.Clamp(Preferences.Get("adhan.voice", 2), 0, Voices.Length - 1); set => Preferences.Set("adhan.voice", Math.Clamp(value, 0, Voices.Length - 1)); }
    public static double Volume { get => Math.Clamp(Preferences.Get("adhan.volume", .85), 0, 1); set => Preferences.Set("adhan.volume", Math.Clamp(value, 0, 1)); }
    public static bool ForPrayer(int index) => Preferences.Get($"adhan.prayer.{index}", true);
    public static void SetPrayer(int index, bool enabled) => Preferences.Set($"adhan.prayer.{index}", enabled);
}

public static class AdhanCoordinator
{
    private static readonly SemaphoreSlim PreparationGate = new(1,1);
    private static long _refreshVersion;
    public static void Refresh()
    {
        var version = Interlocked.Increment(ref _refreshVersion);
        var location = new LocationService().Saved();
        if (location is null || PrayerSettings.OfficialCity(location.Location) is null) { RefreshLocal(); return; }
        // Restore verified cached alarms immediately on boot/offline; a network refresh must never delay them.
        RefreshLocal();
        _ = PrepareAndRefreshAsync(version, location.Location);
    }
    private static async Task PrepareAndRefreshAsync(long version, Location location)
    {
        await PreparationGate.WaitAsync();
        try
        {
            if (version != Interlocked.Read(ref _refreshVersion)) return;
            await PrayerService.PrepareAsync(location, DateTime.Today.AddDays(-1), 9);
            if (version == Interlocked.Read(ref _refreshVersion)) RefreshLocal();
        }
        catch (Exception ex) { System.Diagnostics.Debug.WriteLine(ex); Preferences.Set("adhan.error", "تعذر تجهيز جدول المدينة الرسمي؛ حدّثه من الإعدادات."); }
        finally { PreparationGate.Release(); }
    }
    private static void RefreshLocal()
    {
#if ANDROID
        try { Platforms.Android.AdhanScheduler.Refresh(); }
        catch (Exception ex) { System.Diagnostics.Debug.WriteLine(ex); Preferences.Set("adhan.error", "تعذر جدولة الأذان؛ راجع الأذونات والموقع."); }
#elif IOS
        _ = Platforms.iOS.LocalReminders.RefreshAsync();
#endif
#if !IOS
        AlMithaq.Features.Qiyam.Services.QiyamCoordinator.Refresh();
        AlMithaq.Features.Salawat.Services.SalawatCoordinator.Refresh();
#endif
    }
    public static string Status
    {
        get
        {
#if ANDROID
            return Platforms.Android.AdhanScheduler.Status;
#elif IOS
            return Platforms.iOS.LocalReminders.AdhanStatus;
#else
            return "تنبيه الصلاة غير متاح على هذا النظام";
#endif
        }
    }
    public static async Task EnableAsync()
    {
#if ANDROID || IOS
        AdhanSettings.Enabled = true;
        await ReminderAccess.ReviewAsync();

#else
        await Task.CompletedTask;
#endif
        Refresh();
    }
    public static void Preview()
    {
#if ANDROID
        Platforms.Android.AdhanPlaybackService.PlayPreview();
#elif IOS
        Platforms.iOS.ReminderAudio.Play(AdhanSettings.AudioName(AdhanSettings.Voice), AdhanSettings.AudioExtension(AdhanSettings.Voice), AdhanSettings.Volume);
#endif
    }
    public static void StopPreview()
    {
#if ANDROID
        Platforms.Android.AdhanPlaybackService.StopPreview();
#elif IOS
        Platforms.iOS.ReminderAudio.Stop();
#endif
    }
    public static void Stop()
    {
#if ANDROID
        Platforms.Android.AdhanPlaybackService.Stop();
#elif IOS
        Platforms.iOS.ReminderAudio.Stop();
#endif
    }
    public static void TestAlarm()
    {
#if ANDROID
        Platforms.Android.AdhanScheduler.TestAlarm();
#elif IOS
        _ = Platforms.iOS.LocalReminders.TestAsync("adhan", "اختبار تنبيه الصلاة");
#endif
    }
    public static void UpdateVolume()
    {
#if ANDROID
        Platforms.Android.AdhanPlaybackService.UpdateVolume();
#elif IOS
        Platforms.iOS.ReminderAudio.SetVolume(AdhanSettings.Volume);
#endif
    }
}
#if ANDROID
public sealed class AdhanNotificationPermission : Permissions.BasePlatformPermission
{
    public override (string androidPermission, bool isRuntime)[] RequiredPermissions => [("android.permission.POST_NOTIFICATIONS", true)];
}
#endif

