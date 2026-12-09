using System.Globalization;
namespace AlMithaq.Features.Kinship;
public sealed record KinshipAlarm(string Id,string Category,DateTime At);
public static class KinshipPlan
{
    public static DateTime NextEid(DateTime now,int month,int day)
    {
        var calendar=new UmAlQuraCalendar();
        for(var offset=0;offset<800;offset++)
        {
            var date=now.Date.AddDays(offset);
            if(date<calendar.MinSupportedDateTime||date>calendar.MaxSupportedDateTime)continue;
            if(calendar.GetMonth(date)==month&&calendar.GetDayOfMonth(date)==day)return date;
        }
        throw new InvalidOperationException("التاريخ خارج نطاق تقويم أم القرى");
    }
    public static KinshipAlarm[] Build(KinshipState state,DateTime now)
    {
        var alarms=new List<KinshipAlarm>();
        if(state.Friday)
        {
            var target=state.FridayEve?DayOfWeek.Thursday:DayOfWeek.Friday;
            var date=now.Date.AddDays(((int)target-(int)now.DayOfWeek+7)%7).AddMinutes(state.FridayMinute);
            if(date<=now)date=date.AddDays(7);alarms.Add(new("friday","friday",date));
        }
        void Eid(bool enabled,DateTime? custom,int month,int day,string id)
        {
            if(!enabled)return;
            var date=custom is {} selected&&selected.Date>=now.Date?selected.Date:NextEid(now,month,day);
            var at=date.AddMinutes(state.EidMinute);
            if(at<=now)at=NextEid(now.Date.AddDays(1),month,day).AddMinutes(state.EidMinute);
            alarms.Add(new(id,id,at));
        }
        Eid(state.Fitr,state.FitrDate,10,1,"fitr");Eid(state.Adha,state.AdhaDate,12,10,"adha");
        foreach(var person in state.Relatives.Where(p=>p.Enabled))
        {
            var at=person.DueLocal;
            if(at<=now){at=now.Date+at.TimeOfDay;if(at<=now)at=at.AddDays(1);}
            alarms.Add(new(person.Id,"relatives",at));
        }
        return alarms.OrderBy(a=>a.At).ThenBy(a=>a.Id,StringComparer.Ordinal).ToArray();
    }
}
public static class KinshipCoordinator
{
    public static void Refresh()
    {
        try
        {
#if ANDROID
            Platforms.Android.KinshipScheduler.Refresh();
#elif IOS
            _ = Platforms.iOS.LocalReminders.RefreshAsync();
#endif
        }
        catch(Exception ex){System.Diagnostics.Debug.WriteLine(ex);Preferences.Set("kinship.error","تعذّرت جدولة التذكيرات. راجع الأذونات وأعد المحاولة.");}
    }
    public static async Task<bool> PermissionAsync()
    {
        if(!await Quran.Services.WirdReminders.RequestPermissionAsync())return false;
#if ANDROID
        var context=global::Android.App.Application.Context;
        if(!global::AndroidX.Core.App.NotificationManagerCompat.From(context)!.AreNotificationsEnabled())return false;
        if(OperatingSystem.IsAndroidVersionAtLeast(26))
        {
            var manager=(global::Android.App.NotificationManager)context.GetSystemService(global::Android.Content.Context.NotificationService)!;
            using var channel=manager.GetNotificationChannel("kinship");
            if(channel?.Importance==global::Android.App.NotificationImportance.None)return false;
        }
#endif
        return true;
    }
    public static string Status
    {
        get
        {
#if ANDROID
            if(!global::AndroidX.Core.App.NotificationManagerCompat.From(global::Android.App.Application.Context)!.AreNotificationsEnabled())return "إشعارات الميثاق غير مسموحة؛ فعّلها من إعدادات الهاتف.";
#endif
            var error=Preferences.Get("kinship.error","");if(error.Length>0)return error;
            var next=Preferences.Get("kinship.next",0L);
            return next>0?$"أقرب تنبيه مجدول: {DateTimeOffset.FromUnixTimeMilliseconds(next).LocalDateTime:dd/MM HH:mm}":"لم يُجدول تنبيه قادم بعد. فعّل التذكيرات التي تناسبك.";
        }
    }
}
