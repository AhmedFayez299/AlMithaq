using AlMithaq.Core.Logic;
using AlMithaq.Features.PrayerTimes.Services;
using AlMithaq.Features.Qiyam.Services;
using AlMithaq.Features.Quran.Services;
using AlMithaq.Features.Salawat.Services;
using UserNotifications;

namespace AlMithaq.Platforms.iOS;

internal static class LocalReminders
{
    private const string Prefix = "almithaq.reminder.";
    private static readonly SemaphoreSlim Gate = new(1, 1);
    private static UNUserNotificationCenter Center => UNUserNotificationCenter.Current;

    internal static string AdhanStatus
    {
        get
        {
            if (!AdhanSettings.Enabled) return "الأذان غير مفعّل";
            var permission = Preferences.Get("adhan.ios.notification-permission", "unknown");
            if (permission == "denied") return "اسمح بإشعارات الميثاق من إعدادات iPhone لتفعيل تنبيه الصلاة";
            var status = "تنبيه الصلاة بمقطع قصير؛ اضغط على الإشعار لسماع الأذان الكامل.";
            var last = Preferences.Get("adhan.coverage-end", 0L);
            if (last > DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() && new LocationService().Saved() is { } location && LocationTimeZones.TryZone(location.Location) is not null)
            {
                var end = PrayerService.Zone(location.Location).Convert(DateTimeOffset.FromUnixTimeMilliseconds(last));
                status += $"\nآخر موعد مجدول: {end:dd/MM/yyyy HH:mm}";
            }
            else if (permission == "allowed") status += "\nلا يوجد تنبيه صلاة قادم مؤكّد في التطبيق.";
            return status;
        }
    }

    internal static async Task<bool> RequestPermissionAsync()
    {
        var result = await Center.RequestAuthorizationAsync(UNAuthorizationOptions.Alert | UNAuthorizationOptions.Sound);
        return result.Item1;
    }

    internal static async Task RefreshAsync()
    {
        await Gate.WaitAsync();
        try
        {
            // Network preparation is owned by the lifecycle/background coordinator; scheduling reads local data only.
            var pending = await Center.GetPendingNotificationRequestsAsync();
            var settings = await Center.GetNotificationSettingsAsync();
            Preferences.Set("adhan.ios.notification-permission", settings.AuthorizationStatus == UNAuthorizationStatus.Authorized ? "allowed" : "denied");
#if DEBUG
            // Keep only non-personal system permission state for device diagnostics.
            File.WriteAllText(Path.Combine(FileSystem.CacheDirectory, "notification-sound-status.json"),
                System.Text.Json.JsonSerializer.Serialize(new
                {
                    Authorization = settings.AuthorizationStatus.ToString(),
                    Sound = settings.SoundSetting.ToString(),
                    Alert = settings.AlertSetting.ToString()
                }));
#endif
            var existing = pending.Select(request => request.Identifier)
                .Where(id => id.StartsWith(Prefix, StringComparison.Ordinal) && !id.StartsWith(Prefix + "test.", StringComparison.Ordinal)).ToArray();
            var reminders = settings.AuthorizationStatus == UNAuthorizationStatus.Authorized
                ? Build(DateTimeOffset.Now).Take(Math.Max(0, 63 - (pending.Length - existing.Length))).ToArray()
                : [];
            var desired = reminders.Select(Id).ToHashSet(StringComparer.Ordinal);
            Center.RemovePendingNotificationRequests(existing.Where(id => !desired.Contains(id)).ToArray());
            Preferences.Remove("adhan.coverage-end");
            Preferences.Remove("kinship.next");
            foreach (var reminder in reminders)
            {
                if(await ScheduleAsync(Id(reminder),reminder))
                {
                    if(reminder.Kind=="adhan")Preferences.Set("adhan.coverage-end",reminder.At.ToUnixTimeMilliseconds());
                    if(reminder.Kind.StartsWith("kinship_")&&(Preferences.Get("kinship.next",0L)==0||Preferences.Get("kinship.next",0L)>reminder.At.ToUnixTimeMilliseconds()))Preferences.Set("kinship.next",reminder.At.ToUnixTimeMilliseconds());
                }
            }
        }
        catch (Exception ex) { System.Diagnostics.Debug.WriteLine(ex); }
        finally { Gate.Release(); }
    }

    private static string Id(Reminder reminder) => reminder.Kind=="kinship_friday_friday"?$"{Prefix}{reminder.Kind}":$"{Prefix}{reminder.Kind}.{reminder.At.ToUnixTimeSeconds()}";

    private static IEnumerable<Reminder> Build(DateTimeOffset now)
    {
        var zone = TimeZoneInfo.Local;
        var local = now.LocalDateTime;
        if (new LocationService().Saved() is { } location && LocationTimeZones.TryZone(location.Location) is not null)
        {
            if (AdhanSettings.Enabled)
            {
                var prayer = new PrayerService();
                var selected = Enumerable.Range(0, 5).Where(AdhanSettings.ForPrayer).Select(i => AdhanSettings.Prayers[i]).ToHashSet();
                foreach (var alarm in AdhanPlan.Build(PrayerService.Now(location.Location), PrayerService.Zone(location.Location), date => prayer.GetDay(location.Location, date), selected).Take(30))
                    yield return new("adhan", DateTimeOffset.FromUnixTimeMilliseconds(alarm.At), "حان وقت الصلاة", $"حان الآن موعد صلاة {alarm.Name}. اضغط لاستكمال الأذان داخل التطبيق.");
            }
            if (QiyamSettings.Enabled)
            {
                var evening = QiyamService.CurrentEvening(location.Location);
                for (var day = 0; day < 7; day++)
                {
                    var date = evening.AddDays(day);
                    if (QiyamSettings.Load(date).Completed) continue;
                    DateTimeOffset at;
                    try { at = QiyamService.Calculate(location.Location, date).ReminderAt(QiyamSettings.LeadMinutes); }
                    catch (InvalidOperationException) { continue; }
                    if (at > now) yield return new("qiyam", at, "قيام الليل", "حان موعد تذكيرك بقيام الليل.");
                }
            }
        }
        if (WirdReminders.Enabled && DailyWirdStore.ForReminders() is { IsValid: true } plan)
            foreach (var at in WirdReminderPlan.Build(local).Where(at => !plan.IsComplete(DateOnly.FromDateTime(at))).Take(10))
                yield return new("wird", new DateTimeOffset(at), "لحظات مع وردك اليومي", "بقي وردك لهذا اليوم. افتح المصحف وأكمل القراءة.");

        foreach(var alarm in Features.Kinship.KinshipPlan.Build(Features.Kinship.KinshipStore.Load(),DateTime.Now).Take(6))
            yield return new("kinship_"+alarm.Id+"_"+alarm.Category,new DateTimeOffset(alarm.At),alarm.Category=="relatives"?"تذكّر قريبًا":"كلمة طيبة تصل بها أهلك","افتح قسم صلة الرحم لمراجعة موعدك أو اختيار رسالة لأهلك.");

        if (SalawatSettings.Enabled && SalawatSettings.Valid)
        {
            var at = now;
            for (var i = 0; i < 16; i++)
            {
                at = LocalReminderPlan.Next(at, zone, SalawatSettings.Start, SalawatSettings.End, SalawatSettings.Intervals[SalawatSettings.IntervalIndex]);
                yield return new("salawat", at, "تذكير بالصلاة على النبي", "صلِّ على النبي ﷺ", SalawatSettings.Sound);
            }
        }
    }

    internal static async Task<bool> TestAsync(string kind, string title, bool sound = true)
    {
        if (!await RequestPermissionAsync()) return false;
        if (sound && (await Center.GetNotificationSettingsAsync()).SoundSetting != UNNotificationSetting.Enabled)
        {
            await MainThread.InvokeOnMainThreadAsync(async () =>
            {
                if (Application.Current?.Windows.FirstOrDefault()?.Page is not { } page) return;
                if (await page.DisplayAlertAsync("صوت الإشعارات غير مفعّل",
                    "فعّل Sounds من إعدادات إشعارات الميثاق على الآيفون، ثم أعد الاختبار.", "فتح الإعدادات", "إلغاء"))
                    AppInfo.ShowSettingsUI();
            });
            return false;
        }
        await ScheduleAsync(Prefix + "test." + kind, new(kind, DateTimeOffset.Now.AddSeconds(10), title, kind == "adhan" ? "تنبيه تجريبي. اضغط لاستكمال الأذان داخل التطبيق." : "هذا تنبيه تجريبي من الميثاق.", sound));
        return true;
    }

    private static async Task<bool> ScheduleAsync(string id, Reminder reminder)
    {
        var seconds = (reminder.At - DateTimeOffset.Now).TotalSeconds;
        if (seconds <= 0) return false;
        using var content = new UNMutableNotificationContent { Title = reminder.Title, Body = reminder.Body };
        if (reminder.Kind == "adhan")
        {
            content.UserInfo = Foundation.NSDictionary.FromObjectsAndKeys(
                new Foundation.NSObject[] { new Foundation.NSNumber(AdhanSettings.Voice), new Foundation.NSNumber(29.8) },
                new Foundation.NSObject[] { new Foundation.NSString("adhan.voice"), new Foundation.NSString("adhan.clip-seconds") });
        }
        if (reminder.Sound)
        {
            content.Sound = reminder.Kind switch
            {
                "adhan" => UNNotificationSound.GetSound(AdhanSettings.NotificationName(AdhanSettings.Voice)),
                "salawat" => UNNotificationSound.GetSound("salawat_notice.caf"),
                _ => UNNotificationSound.Default
            };
        }
        using var weekly=new Foundation.NSDateComponents{Weekday=(nint)((int)reminder.At.LocalDateTime.DayOfWeek+1),Hour=(nint)reminder.At.LocalDateTime.Hour,Minute=(nint)reminder.At.LocalDateTime.Minute};
        using UNNotificationTrigger trigger=reminder.Kind=="kinship_friday_friday"
            ?UNCalendarNotificationTrigger.CreateTrigger(weekly,true)
            :UNTimeIntervalNotificationTrigger.CreateTrigger(Math.Max(1,seconds),false);
        using var request = UNNotificationRequest.FromIdentifier(id, content, trigger);
        await Center.AddNotificationRequestAsync(request);
        return true;
    }

    private sealed record Reminder(string Kind, DateTimeOffset At, string Title, string Body, bool Sound = true);
}
