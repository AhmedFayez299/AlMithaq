using AlMithaq.Core.Logic;
using AlMithaq.Features.Salawat.Services;
using AlMithaq.Shared.Controls;

namespace AlMithaq.Features.PrayerTimes.Services;

public static class ReminderAccess
{
    private static bool _reviewing;
#if IOS
    private static bool _iosNotificationsAllowed, _iosSoundAllowed;
#endif
    public static async Task RefreshAsync()
    {
#if IOS
        try {
            var settings = await UserNotifications.UNUserNotificationCenter.Current.GetNotificationSettingsAsync();
            _iosNotificationsAllowed = settings.AuthorizationStatus == UserNotifications.UNAuthorizationStatus.Authorized;
            _iosSoundAllowed = settings.SoundSetting == UserNotifications.UNNotificationSetting.Enabled;
        } catch (Exception ex) { System.Diagnostics.Debug.WriteLine(ex); }
#else
        await Task.CompletedTask;
#endif
    }
    public static string Requirements =>
#if IOS
        "يحتاج الأذان وتذكير الصلاة على النبي إلى السماح بالإشعارات والأصوات من إعدادات iPhone. مواعيدك محفوظة؛ أكمل الأذونات لتعمل التنبيهات.";
#else
        "يحتاج الأذان وتذكير الصلاة على النبي إلى السماح بالإشعارات والمنبّهات الدقيقة. مواعيدك محفوظة؛ أكمل الأذونات لتعمل التنبيهات الصوتية في موعدها.";
#endif
    public static string SettingsCaption =>
#if IOS
        "راجع السماح بالإشعارات والأصوات";
#else
        "راجع صلاحيات الإشعارات والمنبّهات الدقيقة";
#endif
    public static ReminderPermissionState State => new(NotificationsAllowed, ExactAlarmsAllowed, AdhanSettings.Enabled, SalawatSettings.Enabled);
    public static bool NotificationsAllowed
    {
        get {
#if ANDROID
            return global::AndroidX.Core.App.NotificationManagerCompat.From(global::Android.App.Application.Context)!.AreNotificationsEnabled();
#elif IOS
            return _iosNotificationsAllowed && _iosSoundAllowed;
#else
            return true;
#endif
        }
    }
    public static bool ExactAlarmsAllowed
    {
        get {
#if ANDROID
            return Platforms.Android.AdhanScheduler.CanSchedule;
#else
            return true;
#endif
        }
    }
    public static string Status =>
#if IOS
        (_iosNotificationsAllowed ? "✓ الإشعارات مسموحة" : "الإشعارات تحتاج إلى السماح") + "\n" +
        (_iosSoundAllowed ? "✓ أصوات الإشعارات مسموحة" : "أصوات الإشعارات تحتاج إلى السماح");
#else
        (NotificationsAllowed ? "✓ الإشعارات مسموحة" : "الإشعارات تحتاج إلى السماح") + "\n" +
        (ExactAlarmsAllowed ? "✓ المنبّهات الدقيقة مسموحة" : "المنبّهات والتذكيرات الدقيقة تحتاج إلى السماح");
#endif
    public static string Notice => !NotificationsAllowed
        ? "مواعيدك محفوظة، لكن الإشعارات غير مسموحة. أكمل تفعيل الأذونات لتصلك تنبيهات الأذان والصلاة على النبي."
        : "مواعيدك محفوظة، لكن إذن المنبّهات الدقيقة يحتاج إلى السماح لعمل التنبيهات الصوتية في موعدها.";
    public static async Task<bool> ReviewAsync()
    {
        if (_reviewing) return State.Ready;
        _reviewing = true;
        try {
            await RefreshAsync();
#if ANDROID
            if (!NotificationsAllowed)
            {
                if (OperatingSystem.IsAndroidVersionAtLeast(33)) await Permissions.RequestAsync<AdhanNotificationPermission>();
                if (!NotificationsAllowed)
                {
                    var owner = Owner();
                    if (owner is not null && await PopupSheet.AlertAsync(owner, "اسمح بتنبيهات الميثاق", "إعدادات مواعيدك محفوظة. اسمح بإشعارات الميثاق من إعدادات الهاتف، ثم عُد إلى التطبيق لإعادة جدولة تنبيهاتك.", "فتح إعدادات الإشعارات", "لاحقًا"))
                    {
                        using var intent = new global::Android.Content.Intent(global::Android.Provider.Settings.ActionAppNotificationSettings);
                        intent.PutExtra(global::Android.Provider.Settings.ExtraAppPackage, global::Android.App.Application.Context.PackageName);
                        Platform.CurrentActivity?.StartActivity(intent);
                    }
                    return false;
                }
            }
            if (OperatingSystem.IsAndroidVersionAtLeast(31) && !ExactAlarmsAllowed)
            {
                using var intent = new global::Android.Content.Intent(global::Android.Provider.Settings.ActionRequestScheduleExactAlarm,
                    global::Android.Net.Uri.Parse("package:" + global::Android.App.Application.Context.PackageName));
                Platform.CurrentActivity?.StartActivity(intent);
            }
#elif IOS
            if (!NotificationsAllowed)
            {
                var center = UserNotifications.UNUserNotificationCenter.Current;
                var settings = await center.GetNotificationSettingsAsync();
                if (settings.AuthorizationStatus == UserNotifications.UNAuthorizationStatus.NotDetermined)
                    await Platforms.iOS.LocalReminders.RequestPermissionAsync();
                await RefreshAsync();
                if (!NotificationsAllowed && Owner() is { } owner &&
                    await PopupSheet.AlertAsync(owner, "اسمح بتنبيهات الميثاق", "اسمح بإشعارات الميثاق والأصوات من إعدادات iPhone، ثم عُد إلى التطبيق لإعادة جدولة مواعيدك المحفوظة.", "فتح إعدادات الإشعارات", "لاحقًا"))
                    AppInfo.Current.ShowSettingsUI();
            }
#endif
            return State.Ready;
        }
        finally { _reviewing = false; AdhanCoordinator.Refresh(); SalawatCoordinator.Refresh(); }
    }
    public static bool IsReviewing => _reviewing;
    private static ContentPage? Owner()
    {
        Page? page = Application.Current?.Windows.FirstOrDefault()?.Page;
        while (page is not null)
        {
            if (page is NavigationPage navigation) page = navigation.CurrentPage;
            else if (page is FlyoutPage flyout) page = flyout.Detail;
            else if (page is Shell shell) page = shell.CurrentPage;
            else return page as ContentPage;
        }
        return null;
    }
}
