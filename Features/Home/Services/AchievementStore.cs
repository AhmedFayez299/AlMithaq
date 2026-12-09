using AlMithaq.Features.Azkar.Services;
using AlMithaq.Features.Quran.Services;
using AlMithaq.Features.Sunnah;
namespace AlMithaq.Features.Home;
public static class AchievementStore
{
    private const string Prefix = "achievements.day.v1.";
    private static AchievementDay? Read(DateOnly day)
    {
        try { return JsonSerializer.Deserialize<AchievementDay>(Preferences.Get(Prefix + day.ToString("yyyyMMdd"), "null")); }
        catch (JsonException) { return null; }
    }
    public static async Task<AchievementDay[]> WeekAsync(AzkarRepository repository)
    {
        var data = await repository.LoadAsync();
        var today = DateOnly.FromDateTime(DateTime.Today);
        var current = Capture(today, data);
        var recorded=SunnahStore.Tasks;
        return Enumerable.Range(0,7).Select(i=>today.AddDays(-i)).Select(day=>
        {
            if(day==today)return current;
            var saved=Read(day);
            var assignments=recorded.Where(t=>t.AddedOn<=day&&(t.CompletedOn is null||t.CompletedOn>=day)).ToArray();
            // Recover real task events if the app was closed before returning to Home.
            if(saved is null && !recorded.Any(t=>t.AddedOn==day||t.CompletedOn==day))return null;
            var tasks=(saved?.Tasks??[]).Where(t=>t.Id!="sunnah"||assignments.Length==0).Select(t=>
            {
                var parts=t.Id.Split('/');
                return parts.Length==3&&parts[0]=="sunnah"&&int.TryParse(parts[2],out var step)&&step<=14?t with{Id="sunnah2/"+parts[1]+"/"+step}:t;
            }).ToList();
            foreach(var item in assignments)if(!tasks.Any(t=>t.Id==item.Id))tasks.Add(new(item.Id,item.Title,"sunnah",item.CompletedOn==day?2:0,2));
            return new AchievementDay(day,tasks.ToArray());
        }).Where(d=>d is not null).Cast<AchievementDay>().Select(d=>Refresh(d,data)).ToArray();
    }
    private static AchievementDay Capture(DateOnly day, List<Dhikr> data)
    {
        var old = Read(day);
        var tasks = new List<AchievementTask>();
        foreach(var assignment in SunnahStore.ForDay(day)) tasks.Add(new(assignment.Id,assignment.Title,"sunnah",0,2));
        foreach (var (chapter, title) in new[] { (27, "أذكار الصباح"), (28, "أذكار المساء") })
            tasks.Add(new("azkar" + chapter, title, "azkar", 0, data.Count(d => d.Chapter == chapter)));
        // Freeze today's goal, so a later settings change does not rewrite previous days.
        tasks.Add(new("tasbeeh", "هدف التسبيح", "tasbeeh", 0, old?.Tasks.FirstOrDefault(t => t.Id == "tasbeeh")?.Target ?? Math.Max(1, Preferences.Get("tasbeeh.goal", 33))));
        if (DailyWirdStore.Load() is not null || Preferences.ContainsKey($"quran.wird-completed.{day:yyyyMMdd}")) tasks.Add(new("wird", "الورد القرآني", "quran", 0, 1));
        var plans = MemorizationStore.Load();
        var reviewed = plans.Where(p => p.LastReviewedOn == day).Select(p => p.Id);
        var reviewKey = $"achievements.reviews.{day:yyyyMMdd}";
        var history = Preferences.Get(reviewKey, "").Split('|', StringSplitOptions.RemoveEmptyEntries).Concat(reviewed).Distinct();
        Preferences.Set(reviewKey, string.Join('|', history));
        var due = plans.Where(p => p.IsDue(day) || p.LastReviewedOn == day).Select(p => p.Id);
        var key = $"achievements.review-targets.{day:yyyyMMdd}";
        var ids = Preferences.Get(key, "").Split('|', StringSplitOptions.RemoveEmptyEntries).Concat(due).Distinct().ToArray();
        if (ids.Length > 0) { Preferences.Set(key, string.Join('|', ids)); tasks.Add(new("review", "مراجعة الحفظ", "hifz", 0, ids.Length)); }
        // Retain an assignment already recorded today even if the user later edits its plan.
        foreach (var task in old?.Tasks ?? []) if (task.Route!="sunnah" && !tasks.Any(t => t.Id == task.Id)) tasks.Add(task);
        var result = Refresh(new(day, tasks.ToArray()), data);
        Preferences.Set(Prefix + day.ToString("yyyyMMdd"), JsonSerializer.Serialize(result));
        return result;
    }
    private static AchievementDay Refresh(AchievementDay day, List<Dhikr> data)
    {
        var assignments=SunnahStore.Tasks.ToDictionary(a=>a.Id);
        var states=SunnahCatalog.Tracks.ToDictionary(t=>t.Id,t=>SunnahStore.Load(t.Id));
        var today = DateOnly.FromDateTime(DateTime.Today);
        return day with { Tasks = day.Tasks.Select(t =>
        {
            var assignment = assignments.GetValueOrDefault(t.Id);
            var done = assignment is not null ? (assignment.CompletedOn is {} completed && completed<=day.Day ? 2 : day.Day==today && states[assignment.Track].Learned.Contains(assignment.Lesson) ? 1 : t.Done) : t.Id switch
            {
                "sunnah" => SunnahStore.CompletedOn(day.Day) ? 2 : day.Day == today && SunnahStore.HasLearnedStep ? 1 : 0,
                "azkar27" or "azkar28" => data.Where(d => d.Chapter == (t.Id == "azkar27" ? 27 : 28)).Count(d => Preferences.Get($"azkar.progress.{day.Day:yyyyMMdd}.hisn.{d.Id}", 0) >= Math.Max(1, d.Repeat)),
                "tasbeeh" => Preferences.Get($"tasbeeh.day.{day.Day:yyyyMMdd}", 0),
                "wird" => Preferences.ContainsKey($"quran.wird-completed.{day.Day:yyyyMMdd}") ? 1 : 0,
                "review" => ReviewCount(day.Day),
                _ => t.Done
            };
            return t with { Done = Math.Clamp(day.Day < today ? Math.Max(t.Done, done) : done, 0, t.Target) };
        }).ToArray() };
    }
    private static int ReviewCount(DateOnly day) => Preferences.Get($"achievements.reviews.{day:yyyyMMdd}", "")
        .Split('|', StringSplitOptions.RemoveEmptyEntries).Distinct().Count();
}
