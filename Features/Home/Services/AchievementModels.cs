namespace AlMithaq.Features.Home;
public sealed record AchievementTask(string Id, string Title, string Route, int Done, int Target)
{
    public bool Complete => Target > 0 && Done >= Target;
    public double Progress => Target <= 0 ? 0 : Math.Clamp((double)Done / Target, 0, 1);
}
public sealed record AchievementDay(DateOnly Day, AchievementTask[] Tasks)
{
    public int Complete => Tasks.Count(t => t.Complete);
    public double Progress => Tasks.Length == 0 ? 0 : Tasks.Average(t => t.Progress);
}
public static class AchievementMath
{
    public static DateOnly WeekStart(DateOnly day)=>day.AddDays(-(((int)day.DayOfWeek+1)%7));

    public static int WeekWindowStart(DateOnly day)=>Math.Clamp(day.DayNumber-WeekStart(day).DayNumber-1,0,4);

    // A carried task is one assignment, even if it appears in several daily snapshots.
    public static AchievementTask[] Tasks(IEnumerable<AchievementDay> days)
    {
        var rows=days.OrderBy(d=>d.Day).SelectMany(d=>d.Tasks).ToArray();
        return rows.Where(t=>!(t.Route=="sunnah"&&t.Id!="sunnah")).Concat(rows.Where(t=>(t.Route=="sunnah"&&t.Id!="sunnah")).GroupBy(t=>t.Id).Select(g=>g.Last())).ToArray();
    }
    public static double Progress(IEnumerable<AchievementDay> days)
    {
        var tasks = Tasks(days);
        return tasks.Length == 0 ? 0 : tasks.Average(t => t.Progress);
    }
    public static string Encouragement(double progress) => progress >= 1 ? "أتممت مهامك المسجّلة، أحسنت!" : progress >= .5 ? "تقدّم جميل، بقيت خطوات يسيرة" : progress > 0 ? "بداية طيبة، واصل بخطوة صغيرة" : "ابدأ بخطوة يسيرة تناسبك";
}

