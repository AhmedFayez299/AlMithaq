using System.IO.Compression;
using System.Security.Cryptography;
using System.Text.Json.Serialization;
namespace AlMithaq.Features.Sunnah;
public sealed record SunnahLesson(int Number,string Title,int HadithId,string Situation,string Meaning,string Action,string Question,string[] Answers,int Correct,string Feedback)
{
    public int Level => (Number-1)/14+1;
    public int Step => (Number-1)%14+1;
}
public sealed record SunnahCompletion(int Lesson,DateOnly Day);
public sealed record SunnahJourney(SunnahCompletion[] Completed,int[] Learned,string Track="character")
{
    public static SunnahJourney Empty => new([],[]);
    public int Next => Enumerable.Range(1,SunnahCatalog.For(Track).Length).FirstOrDefault(n=>!Completed.Any(c=>c.Lesson==n));
    public bool Finished => Next==0;
    public bool CompletedOn(DateOnly day)=>Completed.Any(c=>c.Day==day);
    public int UnlockedLevel => Finished?SunnahCatalog.LevelCount:Math.Min(SunnahCatalog.LevelCount,(Next-1)/14+1);
    public bool CanComplete(int lesson,DateOnly day)=>lesson>=1&&lesson==Next&&!Completed.Any(c=>c.Day>day)&&Learned.Contains(lesson);
    public SunnahJourney Learn(int lesson,int answer)=>lesson>=1&&lesson<=SunnahCatalog.For(Track).Length&&lesson==Next&&SunnahCatalog.For(Track)[lesson-1].Correct==answer?this with{Learned=Learned.Append(lesson).Distinct().ToArray()}:this;
    public SunnahJourney Complete(int lesson,DateOnly day)=>CanComplete(lesson,day)?this with{Completed=Completed.Append(new(lesson,day)).ToArray()}:this;
}

public static class SunnahCatalog
{
    public const int LevelCount=6;
    public const int StepsPerLevel=14;
    public const int ContentVersion=2;
    public const string ContentSha256="80E9ED7A970AD85C9B45AC927D8BB2A7A3052ABADF42A37B51F21BD7C66B731E";
    private static readonly Lazy<SunnahTrack[]> Content=new(Load);
    public static SunnahTrack[] Tracks=>Content.Value;
    public static SunnahLesson[] All=>For("character");
    public static SunnahLesson[] For(string track)=>Tracks.FirstOrDefault(t=>t.Id==track)?.Lessons??Tracks[0].Lessons;
    public static string LevelTitle(int level)=>level switch{1=>"خطوات البداية",2=>"مواقف قريبة",3=>"في تفاصيل اليوم",4=>"مسؤولية ووعي",5=>"حسن الاختيار",_=>"ثبات وأثر"};
    private static SunnahTrack[] Load()
    {
        using var packed=typeof(SunnahCatalog).Assembly.GetManifestResourceStream("AlMithaq.Data.sunnah-catalog.json.gz")??throw new InvalidDataException("محتوى المسارات غير متاح");
        using var gzip=new GZipStream(packed,CompressionMode.Decompress);
        using var buffer=new MemoryStream();gzip.CopyTo(buffer);var raw=buffer.ToArray();
        if(Convert.ToHexString(SHA256.HashData(raw))!=ContentSha256)throw new InvalidDataException("تعذّر التحقق من سلامة محتوى المسارات");
        var tracks=JsonSerializer.Deserialize(raw,SunnahJsonContext.Default.SunnahTrackArray)??throw new InvalidDataException("تعذّر قراءة محتوى المسارات");
        if(tracks.Length!=8||tracks.Select(t=>t.Id).Distinct().Count()!=8||tracks.Any(t=>t.Lessons.Length!=LevelCount*StepsPerLevel||!t.Lessons.Select(l=>l.Number).SequenceEqual(Enumerable.Range(1,t.Lessons.Length))||t.Lessons.Any(l=>l.Correct<0||l.Correct>=l.Answers.Length)))throw new InvalidDataException("محتوى المسارات غير مكتمل");
        return tracks;
    }
}
public sealed record SunnahTrack(string Id,string Title,string Description,SunnahLesson[] Lessons);
[JsonSerializable(typeof(SunnahTrack[]))]
internal partial class SunnahJsonContext:JsonSerializerContext { }
