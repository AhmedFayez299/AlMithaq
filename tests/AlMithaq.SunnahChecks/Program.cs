using AlMithaq.Features.Sunnah;
using AlMithaq.Features.Home;
using AlMithaq.Features.Hadith;
using AlMithaq.Features.Quran.Services;
using AlMithaq.Core.Logic;
using AlMithaq.Features.Azkar.Services;
using System.Text.Json;
int passed=0;
void Check(bool ok,string name){if(!ok)throw new Exception(name);passed++;Console.WriteLine("PASS: "+name);}
var corpus=await HadithRepository.LoadAsync();var today=DateOnly.FromDateTime(DateTime.Today);
Check(SunnahCatalog.Tracks.Length==8 && SunnahCatalog.Tracks.Sum(t=>t.Lessons.Length)==672,"Eight stored paths with six levels and 672 units");
foreach(var track in SunnahCatalog.Tracks)
{
    var state=new SunnahJourney([],[],track.Id);
    Check(track.Lessons.Length==84 && state.UnlockedLevel==1,"Only first level starts open: "+track.Id);
    Check(state.Learn(15,track.Lessons[14].Correct)==state,"Second level cannot bypass first: "+track.Id);
    Check(state.Learn(29,track.Lessons[28].Correct)==state,"Third level cannot bypass prerequisites: "+track.Id);
    foreach(var lesson in track.Lessons)
    {
        Check(corpus.Entries.Single(h=>h.Id==lesson.HadithId).Grade=="صحيح","Authentic source "+track.Id+" "+lesson.Number);
        Check(lesson.Level is >=1 and <=6&&lesson.Step is >=1 and <=14,"Level and step bounds");
        Check(lesson.Answers.Length==3&&lesson.Correct>=0&&lesson.Correct<3&&!string.IsNullOrWhiteSpace(lesson.Action)&&!string.IsNullOrWhiteSpace(lesson.Question),"Complete content");
        Check(state.Complete(lesson.Number,today)==state,"Cannot finish without understanding");
        Check(state.Learn(lesson.Number,(lesson.Correct+1)%3)==state,"Wrong answer does not earn credit");
        state=state.Learn(lesson.Number,lesson.Correct);state=state.Complete(lesson.Number,today);
        Check(state.Completed.Length==lesson.Number,"No arbitrary daily cap or skipped steps");
        Check(state.Complete(lesson.Number,today)==state,"Idempotent completion");
        SunnahStore.Save(state);Check(SunnahStore.Load(track.Id).Completed.Length==lesson.Number,"Persistence per path");
        if(lesson.Number==14)Check(state.UnlockedLevel==2,"Level two opens after fourteen completed steps");
        if(lesson.Number%14==0)Check(state.UnlockedLevel==Math.Min(6,lesson.Level+1),"Sequential level unlock "+track.Id+" "+lesson.Level);
    }
    Check(state.Finished&&state.Next==0&&state.Completed.Length==84,"All six levels complete");
    Check(state.Learn(0,0)==state&&state.Complete(0,today)==state,"No step zero after finishing");
}
Check(SunnahStore.AllFinished,"All eight paths can finish");
Preferences.Clear();
Preferences.Set("sunnah.journey.v1",JsonSerializer.Serialize(new{Completed=Enumerable.Range(1,14).Select(n=>new SunnahCompletion(n,today.AddDays(-1))).ToArray(),Learned=Enumerable.Range(1,14).ToArray()}));
Check(SunnahStore.Load().Next==15&&SunnahStore.Load().UnlockedLevel==2,"Legacy fourteen-step completion preserved and opens level two");
SunnahStore.SelectedTrack="giving";Check(SunnahStore.Load().Next==1,"Switching does not copy another path's progress");
Check(SunnahStore.Load("character").Completed.Length==14,"Selection preserves legacy state");
Preferences.Clear();var repo=new AzkarRepository();
var baseline=(await AchievementStore.WeekAsync(repo)).Single();
Check(baseline.Tasks.Length==3&&!baseline.Tasks.Any(t=>t.Route=="sunnah"),"Browsing does not impose eight tasks");
var yesterday=today.AddDays(-1);
foreach(var id in new[]{"character","family","adhkar"})Check(SunnahStore.Assign(id,yesterday),"User selects only three paths");
Check(SunnahStore.Tasks.Length==3&&!SunnahStore.Assign("character",today),"Pending assignment is unique");
Check(!SunnahStore.CompleteAssigned("character",1,today),"Task requires quiz understanding");
foreach(var id in new[]{"daily","people"})Check(SunnahStore.Assign(id,today),"Different paths can be chosen next day");
var current=(await AchievementStore.WeekAsync(repo)).First(d=>d.Day==today);
Check(current.Tasks.Count(t=>t.Route=="sunnah")==5,"Previous three stay pending alongside two new tasks");
Check(SunnahStore.ForDay(today.AddDays(30)).Count(a=>a.CompletedOn is null)==5,"Thirty absent days preserve all pending tasks");
SunnahStore.Save(SunnahStore.Load("character").Learn(1,SunnahCatalog.For("character")[0].Correct));
current=(await AchievementStore.WeekAsync(repo)).First(d=>d.Day==today);
Check(current.Tasks.Single(t=>t.Id=="sunnah2/character/1").Done==1,"Only chosen task gains partial understanding");
Check(current.Tasks.Single(t=>t.Id=="sunnah2/family/1").Done==0,"Another path remains unchanged");
Check(SunnahStore.CompleteAssigned("character",1,today),"Carried assignment completes on actual completion date");
Check(!SunnahStore.CompleteAssigned("character",1,today),"No duplicate award");
Check(SunnahStore.Tasks.Count(a=>a.CompletedOn is null)==4,"Exactly one pending task removed");
Check(!SunnahStore.Tasks.Any(a=>a.Track=="character"&&a.Lesson==2),"Next step is not imposed automatically");
Check(SunnahStore.Assign("character",today),"User may voluntarily add next step on same day");
Check(SunnahStore.Tasks.Any(a=>a.Track=="character"&&a.Lesson==2),"New assignment has stable distinct identity");
SunnahStore.SelectedTrack="giving";
Check(SunnahStore.OpenTask("sunnah2/family/1")&&SunnahStore.SelectedTrack=="family"&&Preferences.Get("sunnah.lesson.request",0)==1,"Task opens exact path and step");
Check(!SunnahStore.OpenTask("sunnah2/missing/99"),"Invalid task route is harmless");
var week=await AchievementStore.WeekAsync(repo);
var previous=week.Single(d=>d.Day==yesterday);
Check(previous.Tasks.Single(t=>t.Id=="sunnah2/character/1").Done==0,"Late completion never backdates yesterday");
Check(AchievementMath.Tasks(week).Count(t=>t.Id=="sunnah2/family/1")==1,"Weekly total counts a carried assignment only once");
Check(AchievementMath.Tasks(week).Single(t=>t.Id=="sunnah2/character/1").Complete,"Weekly total uses current completion");
Check(Math.Abs(AchievementMath.Progress(week)-AchievementMath.Tasks(week).Average(t=>t.Progress))<.00001,"Weekly percentage matches displayed tasks");
Check(!Preferences.Get("sunnah.tasks.v2","").Contains("Content"),"Assignments do not duplicate lesson data in settings");
Check(SunnahStore.ForDay(today.AddDays(1)).All(a=>a.CompletedOn is null),"Finished assignments leave tomorrow's pending list");
Preferences.Set("sunnah.note.family.1","ملاحظتي");SunnahStore.SelectedTrack="daily";Check(Preferences.Get("sunnah.note.family.1","")=="ملاحظتي","Private training note survives path switching");
Preferences.Clear();SunnahStore.Assign("hearts",today.AddDays(-2));
var heart=SunnahStore.Load("hearts");SunnahStore.Save(heart.Learn(1,SunnahCatalog.For("hearts")[0].Correct));
Check(SunnahStore.CompleteAssigned("hearts",1,yesterday),"Task can complete before reopening Home");
week=await AchievementStore.WeekAsync(repo);Check(week.Single(d=>d.Day==yesterday).Tasks.Single().Complete,"Weekly history recovers completion after process exit");
Check(week.Single(d=>d.Day==today.AddDays(-2)).Tasks.Single().Done==0,"Recovered original day remains incomplete");
Check(AchievementMath.Tasks(week).Count(t=>t.Id=="sunnah2/hearts/1")==1,"Recovered task not duplicated");
Preferences.Set("sunnah.journey.v1","{bad");Check(SunnahStore.Load("character").Next==1,"Malformed legacy state safely handled");
Check(AchievementMath.Progress([])==0,"Empty week has finite progress");
var uniqueCases=new HashSet<string>();var distinctSources=new HashSet<int>();
foreach(var t in SunnahCatalog.Tracks)foreach(var l in t.Lessons)
{
    Check(uniqueCases.Add(ArabicSearch.Normalize(l.Situation)),"Unique real situation: "+t.Id+" "+l.Number);
    Check(!new[]{l.Title,l.Situation,l.Meaning,l.Action,l.Question,l.Feedback}.Any(v=>v.Contains('\uFFFD')),"No damaged text characters");
    if(l.Number>14)Check(l.Answers[l.Correct]==l.Action,"Quiz agrees with the scenario action");
    distinctSources.Add(l.HadithId);
}
Check(distinctSources.Count==226,"226 authenticated hadith sources linked to situations");
using(var resource=typeof(SunnahCatalog).Assembly.GetManifestResourceStream("AlMithaq.Data.sunnah-catalog.json.gz")!)
{
    using var packedBuffer=new MemoryStream();resource.CopyTo(packedBuffer);var packed=packedBuffer.ToArray();
    using var gz=new System.IO.Compression.GZipStream(new MemoryStream(packed),System.IO.Compression.CompressionMode.Decompress);
    using var rawBuffer=new MemoryStream();gz.CopyTo(rawBuffer);var raw=rawBuffer.ToArray();
    Check(Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(raw))==SunnahCatalog.ContentSha256,"Exact UTF-8 content fingerprint after decompression");
    Check(packed.Length<raw.Length*.15,"Compressed resource stays below fifteen percent of original text");
    var strict=new System.Text.UTF8Encoding(false,true);Check(strict.GetBytes(strict.GetString(raw)).SequenceEqual(raw),"Lossless strict UTF-8 round trip including Arabic diacritics");
    var corrupt=(byte[])packed.Clone();corrupt[corrupt.Length/2]^=0x55;var accepted=false;
    try{using var bad=new System.IO.Compression.GZipStream(new MemoryStream(corrupt),System.IO.Compression.CompressionMode.Decompress);using var b=new MemoryStream();bad.CopyTo(b);accepted=Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(b.ToArray()))==SunnahCatalog.ContentSha256;}catch(InvalidDataException){}
    Check(!accepted,"A damaged compressed resource can never pass integrity validation");
}
Preferences.Clear();
var legacy=new SunnahJourney(Enumerable.Range(1,42).Select(n=>new SunnahCompletion(n,today.AddDays(-1))).ToArray(),Enumerable.Range(1,42).ToArray(),"character");
var legacyRaw=JsonSerializer.Serialize(legacy);Preferences.Set("sunnah.journey.v1",legacyRaw);Preferences.Set("sunnah.note.character.18","ملاحظة تدريب سابقة");
Check(SunnahStore.Load("character").Completed.Length==14&&SunnahStore.Load("character").Next==15,"New situations do not inherit completion for replaced generic exercises");
Check(SunnahStore.LegacyCompleted("character").Length==28,"All replaced completed exercises remain archived");
Check(Preferences.Get("sunnah.journey.v1","")==legacyRaw,"Original progress stored byte-for-byte without overwriting");
Check(SunnahStore.LegacyNotes("character").Single().Text=="ملاحظة تدريب سابقة","Previous private notes remain accessible");
Check(!SunnahStore.Load("character").Learned.Contains(15),"New quiz does not inherit a different quiz answer");
Check(SunnahStore.OpenTask("sunnah/character/18")&&Preferences.Get("sunnah.archive.request",false),"Old replaced-task link opens legacy archive, not an unrelated new case");
Check(SunnahStore.OpenTask("sunnah/character/1")&&Preferences.Get("sunnah.lesson.request",0)==1,"Old unchanged-foundation link remains valid");
var weekdayRange=Enumerable.Range(0,146097).Select(n=>new DateOnly(2000,1,1).AddDays(n));
Check(weekdayRange.All(d=>AchievementMath.WeekStart(d).DayOfWeek==DayOfWeek.Saturday&&(d.DayNumber-AchievementMath.WeekStart(d).DayNumber) is >=0 and <=6),"Calendar week stays Saturday-Friday over full 400-year cycle, including year boundaries");

Check(weekdayRange.All(d=>{var index=d.DayNumber-AchievementMath.WeekStart(d).DayNumber;var first=AchievementMath.WeekWindowStart(d);return first>=0&&first<=4&&first<=index&&index<=first+2;}),"Weekly three-day window always contains today across a full 400-year cycle");
var menuGroups=AlMithaq.Shared.Controls.AppMenuCatalog.Items.Select(x=>x.Group).ToArray();
var transitions=menuGroups.Where((g,i)=>i==0||menuGroups[i-1]!=g).ToArray();
Check(transitions.Distinct().Count()==transitions.Length,"Each menu group is contiguous and its heading appears once");
var kinshipMessages=AlMithaq.Features.Kinship.KinshipCatalog.Messages;
Check(kinshipMessages.Count>=260,"Expanded kinship library loaded from compressed resource");
Check(kinshipMessages.Select(m=>m.Id).Distinct().Count()==kinshipMessages.Count&&kinshipMessages.Select(m=>m.Text).Distinct().Count()==kinshipMessages.Count,"Stable unique message IDs and no duplicate texts");
Check(AlMithaq.Features.Kinship.KinshipCatalog.Categories.All(c=>kinshipMessages.Count(m=>m.Category==c.Id)>=8),"Ten categories each contain at least eight messages");
foreach(var id in new[]{5372,3854,5367,58181,3718,3493,66375,4182})Check(corpus.Entries.Any(h=>h.Id==id&&h.Grade.Trim()=="صحيح"&&!string.IsNullOrWhiteSpace(h.Attribution)),"Kinship virtue source exists and is sahih: "+id);
Check(kinshipMessages.GroupBy(m=>(m.Category,m.Tag)).All(g=>g.Count()>=3),"Every kinship sub-filter has at least three messages");
Preferences.Clear();var kin=new AlMithaq.Features.Kinship.KinshipState();
Check(AlMithaq.Features.Kinship.KinshipPlan.Build(kin,new DateTime(2026,12,3,12,0,0)).Length==0,"All kinship reminders are opt-in");
var personal=new AlMithaq.Features.Kinship.KinshipMessage("u-check","general","رسالة شخصية","سَلامٌ لأهلي 🌿\nلنلتقِ قريبًا");kin.Messages.Add(personal);AlMithaq.Features.Kinship.KinshipStore.Save(kin);
Check(AlMithaq.Features.Kinship.KinshipStore.Load().Messages.Single().Text==personal.Text,"Personal text preserves Unicode, tashkeel and newlines");
AlMithaq.Features.Kinship.KinshipStore.ToggleFavorite(personal.Id);Check(AlMithaq.Features.Kinship.KinshipStore.Load().Favorites.Contains(personal.Id),"Personal messages can be favorited");
AlMithaq.Features.Kinship.KinshipStore.DeleteMessage(personal.Id);Check(!AlMithaq.Features.Kinship.KinshipStore.Load().Favorites.Contains(personal.Id)&&!AlMithaq.Features.Kinship.KinshipStore.Load().Messages.Any(),"Deleting a personal message also removes its favorite, leaving built-in library intact");
var phone=AlMithaq.Features.Kinship.KinshipStore.NormalizePhone("+٢٠ (١٠) ١٢٣٤-٥٦٧٨");Check(phone=="+201012345678","International phone preserves country code and accepts Arabic digits");
Check(AlMithaq.Features.Kinship.KinshipStore.NormalizePhone("")=="","Phone is optional; adding a relative needs no contacts access");
foreach(var bad in new[]{"01112345678","+20wrong123456","++20123456789","+12"})try{AlMithaq.Features.Kinship.KinshipStore.NormalizePhone(bad);throw new Exception("Invalid phone accepted");}catch(ArgumentException){Check(true,"Invalid phone rejected: "+bad);}
var date=new DateTime(2026,12,3,12,0,0);kin=new(){Friday=true,FridayMinute=600};
Check(AlMithaq.Features.Kinship.KinshipPlan.Build(kin,date).Single().At==new DateTime(2026,12,4,10,0,0),"Friday reminder falls on the next Friday at selected local time");
Check(AlMithaq.Features.Kinship.KinshipPlan.Build(kin,new DateTime(2026,12,4,10,0,0)).Single().At==new DateTime(2026,12,11,10,0,0),"A delivered Friday reminder advances one week without a duplicate");
kin.FridayEve=true;kin.FridayMinute=1230;
Check(AlMithaq.Features.Kinship.KinshipPlan.Build(kin,date).Single().At==new DateTime(2026,12,3,20,30,0),"Friday-eve reminder uses Thursday, not Friday evening");
var cal=new System.Globalization.UmAlQuraCalendar();
for(var year=2026;year<=2040;year++)foreach(var month in new[]{10,12})
{
 var next=AlMithaq.Features.Kinship.KinshipPlan.NextEid(new DateTime(year,12,31),month,month==10?1:10);
 Check(next>=new DateTime(year,12,31)&&cal.GetMonth(next)==month&&cal.GetDayOfMonth(next)==(month==10?1:10),"Eid rolls over across Gregorian/Hijri years: "+year+"/"+month);
}
kin=new(){Fitr=true,FitrDate=new DateTime(2027,3,10),EidMinute=540};
Check(AlMithaq.Features.Kinship.KinshipPlan.Build(kin,date).Single().At==new DateTime(2027,3,10,9,0,0),"User's locally announced Eid date overrides calendar estimate");
var relative=new AlMithaq.Features.Kinship.RelativeReminder("r-test","خالتي","خالتي","مكالمة","",date.Date.AddDays(-10).AddHours(18),14,null,true);
var finished=AlMithaq.Features.Kinship.KinshipStore.Complete(relative,date);
Check(finished.LastContact==date&&finished.DueLocal==date.Date.AddDays(14).AddHours(18),"Actual contact completion restarts recurrence from completion day, not overdue date");
kin=new();kin.Relatives.Add(relative);
Check(AlMithaq.Features.Kinship.KinshipPlan.Build(kin,date).Single().At==date.Date.AddHours(18),"Overdue contact reminder resumes at selected time without an immediate notification flood");
Check(AlMithaq.Features.Kinship.KinshipPlan.Build(kin,date.AddHours(7)).Single().At==date.Date.AddDays(1).AddHours(18),"Overdue evening reminder moves to next day if the time passed");
kin.Relatives[0]=relative with{Enabled=false};Check(!AlMithaq.Features.Kinship.KinshipPlan.Build(kin,date).Any(),"Disabling a relative removes its planned alarm");
kin.FavoriteReminders=true;Check(AlMithaq.Features.Kinship.KinshipStore.Suggested(kin,"friday",date)?.Category=="friday","Empty favorites fall back to appropriate category, not an unrelated message");
var selected=kinshipMessages.First(m=>m.Category=="friday");kin.Favorites.Add(selected.Id);
Check(AlMithaq.Features.Kinship.KinshipStore.Suggested(kin,"friday",date)?.Id==selected.Id,"Favorite mode chooses the saved message for the matching occasion");
Preferences.Set("kinship.state.v1","broken-json");try{AlMithaq.Features.Kinship.KinshipStore.Load();throw new Exception("Corruption silently ignored");}catch(InvalidDataException){Check(Preferences.Get("kinship.state.v1","")=="broken-json","Corrupt personal state is not silently overwritten");}
Check(AlMithaq.Features.Kinship.GreetingCatalog.Occasions.Length==10,"Ten greeting occasions");
Check(AlMithaq.Features.Kinship.GreetingCatalog.Presets.Length==12,"Twelve greeting presets");
Check(AlMithaq.Features.Kinship.GreetingCatalog.ArtNames.Length==16&&AlMithaq.Features.Kinship.GreetingCatalog.FrameNames.Length==12,"Sixteen artwork and twelve frame options");
foreach(var occasion in AlMithaq.Features.Kinship.GreetingCatalog.Occasions){
 Check(occasion.Titles.Length==8&&occasion.Titles.Distinct().Count()==8,"Eight distinct titles: "+occasion.Id);
 Check(AlMithaq.Features.Kinship.GreetingCatalog.Messages(occasion).Length>=8,"At least eight messages: "+occasion.Id);
 Check(occasion.Art>=0&&occasion.Art<8,"Valid occasion artwork: "+occasion.Id);
}
foreach(var preset in AlMithaq.Features.Kinship.GreetingCatalog.Presets)Check(preset.Palette>=0&&preset.Palette<8&&preset.Frame>=0&&preset.Frame<8&&preset.Art>=-1&&preset.Art<8,"Valid preset indices: "+preset.Name);
var relativeState=new AlMithaq.Features.Kinship.KinshipState();
relativeState.Relatives.Add(new("r-first","First","أمي","رسالة","",new DateTime(2026,12,5,18,0,0),7,null,false){Message="رسالة أمي 🌿\nاللَّهُمَّ احفظها"});
relativeState.Relatives.Add(new("r-second","Second","أخي","رسالة","",new DateTime(2026,12,8,20,0,0),14,null,false){Message="رسالة مختلفة لأخي"});
AlMithaq.Features.Kinship.KinshipStore.Save(relativeState);var restored=AlMithaq.Features.Kinship.KinshipStore.Load();
Check(restored.Relatives[0].Message==relativeState.Relatives[0].Message&&restored.Relatives[1].Message==relativeState.Relatives[1].Message,"Independent relative messages retain Arabic, tashkeel, emoji and newlines");
Check(restored.Relatives[0].DueLocal!=restored.Relatives[1].DueLocal&&restored.Relatives[0].IntervalDays==7&&restored.Relatives[1].IntervalDays==14,"Relatives keep independent dates and recurrence");
Check(AlMithaq.Features.Kinship.KinshipStore.Complete(restored.Relatives[0],new DateTime(2026,12,9)).Message==restored.Relatives[0].Message,"Completing contact preserves personal message");
Preferences.Set("kinship.state.v1","{\"Messages\":[],\"Relatives\":[{\"Id\":\"r-old\",\"Name\":\"Old\",\"Relation\":\"أمي\",\"Method\":\"رسالة\",\"Phone\":\"\",\"DueLocal\":\"2026-12-05T18:00:00\",\"IntervalDays\":7,\"Enabled\":false}],\"Favorites\":[]}");
Check(AlMithaq.Features.Kinship.KinshipStore.Load().Relatives.Single().Message=="","Old relative data without Message remains readable");
Preferences.Clear();
var oldReview = new MemorizationPlan(Guid.NewGuid().ToString(),1,1,5,today.AddDays(-9),today.AddDays(3),2,4,today.AddDays(-1),ReviewRating.Good);
var otherReview = new MemorizationPlan(Guid.NewGuid().ToString(),2,1,3,today,today);
MemorizationStore.Save(oldReview); MemorizationStore.Save(otherReview);
MemorizationStore.SetDifficultAyahs(oldReview.Id,new[]{5,2,5,500});
var restoredReview = MemorizationStore.Load().Single(p=>p.Id==oldReview.Id);
Check(restoredReview.DifficultAyahs.SequenceEqual(new[]{2,5})&&restoredReview.Sessions==4&&restoredReview.Level==2&&restoredReview.NextReviewOn==oldReview.NextReviewOn,"Marking verses preserves stored review progress and normalizes duplicates and bounds");
Check(!Preferences.ContainsKey($"achievements.reviews.{today:yyyyMMdd}")&&MemorizationStore.Load().Count==2,"Difficulty markers neither complete achievements nor remove another plan");
var ratedReview=restoredReview.Review(today,ReviewRating.Easy); MemorizationStore.Save(ratedReview);
MemorizationStore.SetDifficultAyahs(oldReview.Id,new[]{5});
restoredReview=MemorizationStore.Load().Single(p=>p.Id==oldReview.Id);
Check(restoredReview.Memorized&&restoredReview.Sessions==ratedReview.Sessions&&restoredReview.NextReviewOn==ratedReview.NextReviewOn&&restoredReview.DifficultAyahs.SequenceEqual(new[]{5}),"Editing markers after rating preserves mastery, new schedule and session count");
var once=Preferences.Get($"achievements.reviews.{today:yyyyMMdd}","");MemorizationStore.SetDifficultAyahs(oldReview.Id,Array.Empty<int>());
Check(MemorizationStore.Load().Single(p=>p.Id==oldReview.Id).DifficultAyahs.Length==0&&Preferences.Get($"achievements.reviews.{today:yyyyMMdd}","")==once,"Clearing markers preserves recorded achievement IDs");
Preferences.Set("quran.memorization.v1",JsonSerializer.Serialize(new[]{oldReview}).Replace("\"DifficultAyahs\":[],",""));
Check(MemorizationStore.Load().Single().Sessions==4&&MemorizationStore.Load().Single().DifficultAyahs.Length==0,"Legacy plans without difficulty metadata retain progress");
Preferences.Clear();

Console.WriteLine($"ALL {passed} LEVEL AND FLEXIBLE TASK CHECKS PASSED");
public static class Preferences
{
 private static readonly Dictionary<string,object> Data=[];
 public static T Get<T>(string key,T fallback)=>Data.TryGetValue(key,out var v)&&v is T t?t:fallback;
 public static void Set<T>(string key,T value) where T:notnull=>Data[key]=value;
 public static bool ContainsKey(string key)=>Data.ContainsKey(key);
 public static void Remove(string key)=>Data.Remove(key);
 public static void Clear()=>Data.Clear();
}

