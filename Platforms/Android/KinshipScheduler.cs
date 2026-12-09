using global::Android.App;
using global::Android.Content;
using global::AndroidX.Core.App;
using AlMithaq.Features.Kinship;
namespace AlMithaq.Platforms.Android;

public static class KinshipScheduler
{
    private static Context Context=>global::Android.App.Application.Context;
    private static readonly object Gate=new();
    public static void Refresh(){lock(Gate)RefreshCore();}
    private static void RefreshCore()
    {
        var manager=(AlarmManager)Context.GetSystemService(Context.AlarmService)!;
        for(var slot=0;slot<Math.Clamp(Preferences.Get("kinship.alarm-count",0),0,64);slot++)
        {
            using var oldIntent=new Intent(Context,typeof(KinshipReceiver));
            using var old=PendingIntent.GetBroadcast(Context,9800+slot,oldIntent,PendingIntentFlags.UpdateCurrent|PendingIntentFlags.Immutable)!;manager.Cancel(old);
        }
        var generation=Guid.NewGuid().ToString("N");Preferences.Set("kinship.generation",generation);Preferences.Remove("kinship.next");Preferences.Remove("kinship.error");
        var alarms=KinshipPlan.Build(KinshipStore.Load(),DateTime.Now);
        if(alarms.Length==0){Preferences.Set("kinship.alarm-count",0);NotificationManagerCompat.From(Context)!.Cancel(9800);return;}
        if(!NotificationManagerCompat.From(Context)!.AreNotificationsEnabled())return;
        Preferences.Set("kinship.alarm-count",Math.Min(64,alarms.Length));
        var index=0;
        foreach(var alarm in alarms.Take(64))
        {
            var at=new DateTimeOffset(DateTime.SpecifyKind(alarm.At,DateTimeKind.Unspecified)).ToUnixTimeMilliseconds();
            using var intent=new Intent(Context,typeof(KinshipReceiver));intent.PutExtra("at",at);intent.PutExtra("generation",generation);intent.PutExtra("id",alarm.Id);intent.PutExtra("category",alarm.Category);
            using var pending=PendingIntent.GetBroadcast(Context,9800+index++,intent,PendingIntentFlags.UpdateCurrent|PendingIntentFlags.Immutable)!;
            if(!OperatingSystem.IsAndroidVersionAtLeast(31)||manager.CanScheduleExactAlarms())manager.SetExactAndAllowWhileIdle(AlarmType.RtcWakeup,at,pending);
            else manager.SetAndAllowWhileIdle(AlarmType.RtcWakeup,at,pending);
            if(index==1)Preferences.Set("kinship.next",at);
        }
    }
}
[BroadcastReceiver(Enabled=true,Exported=false)]
public sealed class KinshipReceiver:BroadcastReceiver
{
    public override void OnReceive(Context? context,Intent? intent){try{HandleReminder(context,intent);}catch(Exception ex){System.Diagnostics.Debug.WriteLine(ex);Preferences.Set("kinship.error","تعذّر إظهار التنبيه؛ افتح صلة الرحم وأعد جدولة التذكير.");}}
    private static void HandleReminder(Context? context,Intent? intent)
    {
        if(context is null||intent is null||intent.GetStringExtra("generation")!=Preferences.Get("kinship.generation",""))return;
        var at=intent.GetLongExtra("at",0);var now=DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        if(now<at||now-at>6*60*60_000)return;
        var id=intent.GetStringExtra("id")??"";var category=intent.GetStringExtra("category")??"general";
        var state=KinshipStore.Load();
        if(id=="friday"&&!state.Friday||id=="fitr"&&!state.Fitr||id=="adha"&&!state.Adha||id.StartsWith("r-")&&!state.Relatives.Any(p=>p.Id==id&&p.Enabled))return;
        if(now-Preferences.Get("kinship.last."+id,0L)<6*60*60_000)return;
        if(!NotificationManagerCompat.From(context)!.AreNotificationsEnabled())return;
        var manager=(NotificationManager)context.GetSystemService(Context.NotificationService)!;
        using var channel=new NotificationChannel("kinship","صلة الرحم",NotificationImportance.Default);manager.CreateNotificationChannel(channel);
        using var open=new Intent(context,typeof(MainActivity));open.PutExtra("open_kinship",true);open.PutExtra("kinship_category",category);open.PutExtra("kinship_relative",category=="relatives"?id:"");open.SetData(global::Android.Net.Uri.Parse("almithaq://kinship/"+Uri.EscapeDataString(id)));open.AddFlags(ActivityFlags.SingleTop|ActivityFlags.ClearTop);
        using var pending=PendingIntent.GetActivity(context,9800,open,PendingIntentFlags.UpdateCurrent|PendingIntentFlags.Immutable)!;
        using var builder=new NotificationCompat.Builder(context,"kinship");builder.SetSmallIcon(context.Resources!.GetIdentifier("notification_wird","drawable",context.PackageName));
        builder.SetContentTitle(category=="relatives"?"تذكّر قريبًا":"كلمة طيبة تصل بها أهلك");
        builder.SetContentText(category=="relatives"?"لديك موعد تواصل. افتح القسم واختر مكالمة أو رسالة أو زيارة.":"رسائل المناسبة جاهزة. افتح القسم واختر ما يناسب أهلك.");builder.SetAutoCancel(true);builder.SetContentIntent(pending);
        using var notification=builder.Build();manager.Notify(id,9800,notification);Preferences.Set("kinship.last."+id,now);
        KinshipCoordinator.Refresh();
    }
}
