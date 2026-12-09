using System.Text.Json;
using AlMithaq.Features.Hadith;
using AlMithaq.Core.Logic;
var checks=0;
void Check(bool ok,string name){if(!ok)throw new Exception(name);checks++;Console.WriteLine("PASS: "+name);}
var corpus=await HadithRepository.LoadAsync();
Check(corpus.Entries.Length==3213,"Exactly 3213 unique, explicitly sahih records");
Check(corpus.Entries.All(h=>h.Grade=="صحيح"&&!string.IsNullOrWhiteSpace(h.Text)&&!string.IsNullOrWhiteSpace(h.Attribution)&&!string.IsNullOrWhiteSpace(h.Explanation)&&h.Version>0),"Every record has text, source, grade, explanation and edition");
Check(corpus.Entries.All(h=>h.Categories.All(id=>corpus.Categories.Any(c=>c.Id==id))),"All topic references resolve");
Check(corpus.Entries.Select(h=>h.Id).Distinct().Count()==3213,"No duplicate hadith identifiers");
Check(HadithSources.Matches("متفق عليه","both")&&!HadithSources.Matches("متفق عليه","bukhari")&&!HadithSources.Matches("متفق عليه","muslim"),"Agreed-upon category is separate from single-compiler filters");
Check(HadithSources.Matches("رواه البخاري","bukhari")&&HadithSources.Matches("رواه مسلم","muslim"),"Single-compiler attributions remain available");
Check(HadithSources.Matches("رواه البخاري ومسلم في صحيحيهما","both"),"Explicit attribution to both compilers belongs to agreed-upon source");
Check(!HadithSources.Matches("رواه مسلم","bukhari"),"Muslim-only attribution does not become Bukhari");
foreach(var source in HadithSources.All){var n=corpus.Entries.Count(h=>HadithSources.Matches(h.Attribution,source.Key));Check(n>0,"Nonempty source: "+source.Key+" "+n);}
Check(corpus.Entries.Any(h=>h.SearchText.Contains(ArabicSearch.Normalize("النيات"))),"Diacritic-insensitive Arabic search");
foreach(var h in corpus.Entries){_ = HadithRepository.TextLines(h.Hints);if(!string.IsNullOrWhiteSpace(h.Words)){using var doc=JsonDocument.Parse(h.Words);Check(doc.RootElement.ValueKind==JsonValueKind.Array,"Word-meaning list "+h.Id);}}
for(var i=0;i<366;i++){var day=new DateTime(2028,1,1).AddDays(i);var h=HadithRepository.Daily(corpus,day);Check(h==HadithRepository.Daily(corpus,day)&&h.Grade=="صحيح","Stable daily selection "+i);}
var clock=System.Diagnostics.Stopwatch.StartNew();
var engine=await HadithRepository.PrepareSearchAsync();
Console.WriteLine($"INDEX READY: {clock.ElapsedMilliseconds} ms");
var fasting=engine.Find(corpus.Entries,"فضل الصوم");
var siyam=engine.Find(corpus.Entries,"فضل الصيام");
Check(fasting.Length>0,"Fasting virtues query has results");
Check(fasting.Select(h=>h.Id).SequenceEqual(siyam.Select(h=>h.Id)),"Sawm and siyam produce exactly the same ranked results");
Check(fasting.Take(5).Any(h=>h.Categories.Contains(513)),"Source fasting virtues category ranks in top five");
Check(fasting.Any(h=>h.Id==4196),"Known Ramadan fasting reward hadith found");
Check(engine.Find(corpus.Entries,"أحاديث عن فضل الصوم").Select(h=>h.Id).SequenceEqual(fasting.Select(h=>h.Id)),"Natural topic phrase ignores filler words");
Check(engine.Find(corpus.Entries,"فَضْلُ الصِّيَامِ").Select(h=>h.Id).SequenceEqual(fasting.Select(h=>h.Id)),"Diacritics do not change topic results");
Check(engine.Find(corpus.Entries,"الصوم فضل").Select(h=>h.Id).SequenceEqual(fasting.Select(h=>h.Id)),"Reordered phrase matches same topics");
var tolerance=engine.Find(corpus.Entries,"التسامح");
Check(tolerance.Length>0,"Tolerance finds pardon without literal word requirement");
Check(tolerance.Select(h=>h.Id).SequenceEqual(engine.Find(corpus.Entries,"العفو").Select(h=>h.Id)),"Tolerance and pardon share topic family");
Check(engine.Find(corpus.Entries,"زززززز غيرموجود").Length==0,"Unknown topic returns no unrelated records");
Check(engine.Find(corpus.Entries,"").SequenceEqual(corpus.Entries),"Empty query preserves corpus order");
var muslim=corpus.Entries.Where(h=>HadithSources.Matches(h.Attribution,"muslim")).ToArray();
Check(engine.Find(muslim,"فضل الصوم").All(h=>muslim.Contains(h)),"Topic query preserves source filter");
var one=fasting.Take(1).ToArray();Check(engine.Find(one,"فضل الصيام").SequenceEqual(one),"Topic query preserves candidate restriction");
Check(fasting.Concat(tolerance).All(h=>corpus.Entries.Contains(h)&&h.Grade=="صحيح"),"Results are existing unchanged sahih source objects");
var tiny=new HadithCorpus {Entries=[new HadithEntry{Id=1,Title="فضل الصدقة"},new HadithEntry{Id=2,Title="فضل الصدق"}]};
Check(new HadithSearchEngine(tiny).Find(tiny.Entries,"الصدق").Select(h=>h.Id).SequenceEqual([2]),"Truthfulness does not match charity substring");
Console.WriteLine("FASTING TOP: "+string.Join(" | ",fasting.Take(5).Select(h=>h.Id+" "+h.Title)));
Console.WriteLine("TOLERANCE TOP: "+string.Join(" | ",tolerance.Take(5).Select(h=>h.Id+" "+h.Title)));
clock.Restart();for(var i=0;i<100;i++)engine.Find(corpus.Entries,i%2==0?"فضل الصوم":"التسامح");
Console.WriteLine($"100 topic searches: {clock.ElapsedMilliseconds} ms");
Console.WriteLine($"ALL {checks} HADITH CHECKS PASSED");
public static class Preferences {private static readonly Dictionary<string,bool> Data=[];public static bool Get(string key,bool value)=>Data.GetValueOrDefault(key,value);}
