namespace AlMithaq.Features.Sunnah;
public static class SunnahStore
{
    private const string Key = "sunnah.journey.v2";
    private const string LegacyKey="sunnah.journey.v1";
    public static string SelectedTrack
    {
        get { var id=Preferences.Get("sunnah.selected-track", "character"); return SunnahCatalog.Tracks.Any(t=>t.Id==id)?id:"character"; }
        set { if(SunnahCatalog.Tracks.Any(t=>t.Id==value)) Preferences.Set("sunnah.selected-track",value); }
    }
    public static SunnahJourney Load(string? track = null)
    {
        track ??= SelectedTrack;
        if(!SunnahCatalog.Tracks.Any(t=>t.Id==track)) track="character";
        var empty = new SunnahJourney([],[],track);
        try
        {
            var storageKey=track=="character"?Key:Key+"."+track;
            if(!Preferences.ContainsKey(storageKey))
            {
                var previous=ReadLegacy(track);
                if(previous is not null)
                {
                    // Foundation content is unchanged. Replaced exercises remain in the legacy archive,
                    // rather than awarding completion for a new situation the user has never seen.
                    var migrated=new SunnahJourney(previous.Completed.Where(c=>c.Lesson<=14).ToArray(),previous.Learned.Where(n=>n<=14).ToArray(),track);
                    Save(migrated);
                }
            }
            var state = JsonSerializer.Deserialize<SunnahJourney>(Preferences.Get(storageKey,"null"));
            if (state is null || state.Completed is null || state.Learned is null) return empty;
            var count=SunnahCatalog.For(track).Length;
            var completed = state.Completed.Where(c => c is not null && c.Lesson >= 1 && c.Lesson <= count)
                .DistinctBy(c => c.Lesson).OrderBy(c => c.Lesson).ToArray();
            if (!completed.Select(c => c.Lesson).SequenceEqual(Enumerable.Range(1, completed.Length))) return empty;
            return new(completed, state.Learned.Where(n => n >= 1 && n <= count).Distinct().ToArray(), track);
        }
        catch (JsonException) { return empty; }
    }
    public static void Save(SunnahJourney state) => Preferences.Set(state.Track=="character"?Key:Key+"."+state.Track, JsonSerializer.Serialize(state));
    public static bool CompletedOn(DateOnly day) => SunnahCatalog.Tracks.Any(t=>Load(t.Id).CompletedOn(day));
    public static bool AllFinished => SunnahCatalog.Tracks.All(t=>Load(t.Id).Finished);
    public static bool HasLearnedStep => SunnahCatalog.Tracks.Any(t=>{var s=Load(t.Id);return s.Next>0&&s.Learned.Contains(s.Next);});

    private static SunnahJourney? ReadLegacy(string track)
    {
        try
        {
            var state=JsonSerializer.Deserialize<SunnahJourney>(Preferences.Get(track=="character"?LegacyKey:LegacyKey+"."+track,"null"));
            if(state is null||state.Completed is null||state.Learned is null)return null;
            return new(state.Completed.Where(c=>c is not null&&c.Lesson>=1&&c.Lesson<=42).DistinctBy(c=>c.Lesson).OrderBy(c=>c.Lesson).ToArray(),state.Learned.Where(n=>n>=1&&n<=42).Distinct().ToArray(),track);
        }catch(JsonException){return null;}
    }
    public static SunnahCompletion[] LegacyCompleted(string track)=>ReadLegacy(track)?.Completed.Where(c=>c.Lesson>14).ToArray()??[];
    public static (int Step,string Text)[] LegacyNotes(string track)=>Enumerable.Range(15,28).Select(n=>(n,Preferences.Get($"sunnah.note.{track}.{n}",""))).Where(n=>!string.IsNullOrWhiteSpace(n.Item2)).ToArray();
    private const string TasksKey="sunnah.tasks.v2";
    public static SunnahAssignment[] Tasks
    {
        get
        {
            SunnahAssignment[] records;
            var states=SunnahCatalog.Tracks.ToDictionary(t=>t.Id,t=>Load(t.Id));
            try
            {
                if(!Preferences.ContainsKey(TasksKey))
                {
                    var initial=new List<SunnahAssignment>();
                    foreach(var track in SunnahCatalog.Tracks)
                    {
                        var state=states[track.Id];
                        initial.AddRange(state.Completed.Select(c=>new SunnahAssignment(track.Id,c.Lesson,c.Day,c.Day)));
                        if(state.Next>0&&state.Learned.Contains(state.Next)) initial.Add(new(track.Id,state.Next,DateOnly.FromDateTime(DateTime.Today)));
                    }
                    try
                    {
                        var oldTasks=JsonSerializer.Deserialize<SunnahAssignment[]>(Preferences.Get("sunnah.tasks.v1","[]"))??[];
                        foreach(var old in oldTasks.Where(a=>a.CompletedOn is null&&states.ContainsKey(a.Track)))
                        {
                            var next=states[old.Track].Next;
                            if(next>0)initial.Add(new(old.Track,next,old.AddedOn));
                        }
                    }catch(JsonException){}
                    records=initial.DistinctBy(a=>a.Id).ToArray(); SaveTasks(records);
                }
                else records=JsonSerializer.Deserialize<SunnahAssignment[]>(Preferences.Get(TasksKey,"[]"))??[];
            }
            catch(JsonException){records=[];}
            return records.Where(a=>a is not null&&SunnahCatalog.Tracks.Any(t=>t.Id==a.Track)&&a.Lesson>=1&&a.Lesson<=SunnahCatalog.For(a.Track).Length)
                .DistinctBy(a=>a.Id).Select(a=>a with{CompletedOn=states[a.Track].Completed.FirstOrDefault(c=>c.Lesson==a.Lesson)?.Day??a.CompletedOn}).ToArray();
        }
    }
    private static void SaveTasks(IEnumerable<SunnahAssignment> tasks)=>Preferences.Set(TasksKey,JsonSerializer.Serialize(tasks.ToArray()));
    public static bool Assign(string track,DateOnly day)
    {
        if(!SunnahCatalog.Tracks.Any(t=>t.Id==track))return false;
        var state=Load(track); if(state.Next==0)return false;
        var tasks=Tasks;var item=new SunnahAssignment(track,state.Next,day);
        if(tasks.Any(t=>t.Id==item.Id))return false;
        SaveTasks(tasks.Append(item));return true;
    }
    public static bool CompleteAssigned(string track,int lesson,DateOnly day)
    {
        if(!Tasks.Any(a=>a.Track==track&&a.Lesson==lesson&&a.CompletedOn is null&&a.AddedOn<=day))return false;
        var before=Load(track);var after=before.Complete(lesson,day);if(after==before)return false;
        Save(after);SaveTasks(Tasks);return true;
    }
    public static SunnahAssignment[] ForDay(DateOnly day)=>Tasks.Where(a=>a.AddedOn<=day&&(a.CompletedOn is null||a.CompletedOn==day)).ToArray();
    public static bool OpenTask(string id)
    {
        if(id.StartsWith("sunnah/"))
        {
            var parts=id.Split('/');
            if(parts.Length!=3||!SunnahCatalog.Tracks.Any(t=>t.Id==parts[1])||!int.TryParse(parts[2],out var oldStep)||oldStep<1||oldStep>42)return false;
            SelectedTrack=parts[1];
            if(oldStep>14){Preferences.Set("sunnah.archive.request",true);return true;}
            Preferences.Set("sunnah.lesson.request",oldStep);return true;
        }
        var task=Tasks.FirstOrDefault(a=>a.Id==id);if(task is null)return false;
        SelectedTrack=task.Track;Preferences.Set("sunnah.lesson.request",task.Lesson);return true;
    }
}
public sealed record SunnahAssignment(string Track,int Lesson,DateOnly AddedOn,DateOnly? CompletedOn=null)
{
    [System.Text.Json.Serialization.JsonIgnore] public string Id=>$"sunnah2/{Track}/{Lesson}";
    [System.Text.Json.Serialization.JsonIgnore] public SunnahLesson Content=>SunnahCatalog.For(Track)[Lesson-1];
    [System.Text.Json.Serialization.JsonIgnore] public string Title=>SunnahCatalog.Tracks.Single(t=>t.Id==Track).Title+$" · المستوى {Content.Level} · الخطوة {Content.Step}";
}
