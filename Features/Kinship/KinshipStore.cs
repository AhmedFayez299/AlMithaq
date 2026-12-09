using System.IO.Compression;
using System.Text.Json.Serialization;
namespace AlMithaq.Features.Kinship;

public sealed record KinshipMessage(string Id,string Category,string Tag,string Text);
public sealed record RelativeReminder(string Id,string Name,string Relation,string Method,string Phone,DateTime DueLocal,int IntervalDays,DateTime? LastContact,bool Enabled)
{
    public string Message {get;init;}="";
}
public sealed class KinshipState
{
    public List<KinshipMessage> Messages {get;set;}=[];
    public List<RelativeReminder> Relatives {get;set;}=[];
    public HashSet<string> Favorites {get;set;}=[];
    public bool Friday {get;set;}
    public bool FridayEve {get;set;}
    public bool Fitr {get;set;}
    public bool Adha {get;set;}
    public int FridayMinute {get;set;}=600;
    public int EidMinute {get;set;}=540;
    public DateTime? FitrDate {get;set;}
    public DateTime? AdhaDate {get;set;}
    public bool FavoriteReminders {get;set;}
}
public static class KinshipCatalog
{
    public static readonly (string Id,string Title)[] Categories=[("friday","الجمعة"),("fitr","عيد الفطر"),("adha","عيد الأضحى"),("general","سؤال واطمئنان"),("dua","أدعية للأهل"),("parents","الوالدان"),("sick","عيادة المريض"),("reconcile","صلح واعتذار"),("condolence","تعزية ومواساة"),("thanks","شكر ومناسبات")];
    public static string Title(string category)=>Categories.FirstOrDefault(c=>c.Id==category).Title??"رسائلي";
    private static readonly Lazy<KinshipMessage[]> Library=new(()=>{
        using var packed=typeof(KinshipCatalog).Assembly.GetManifestResourceStream("AlMithaq.Data.kinship-messages.json.gz")??throw new InvalidDataException("الرسائل غير متاحة");
        using var stream=new GZipStream(packed,CompressionMode.Decompress);
        var messages=JsonSerializer.Deserialize(stream,KinshipJsonContext.Default.KinshipMessageArray)??throw new InvalidDataException("الرسائل غير صالحة");
        if(messages.Length<100||messages.Select(m=>m.Id).Distinct().Count()!=messages.Length)throw new InvalidDataException("فهرس الرسائل غير مكتمل");
        return messages;
    });
    public static IReadOnlyList<KinshipMessage> Messages=>Library.Value;
}
public static class KinshipStore
{
    private const string Key="kinship.state.v1";
    public static KinshipState Load()
    {
        var text=Preferences.Get(Key,"");if(text.Length==0)return new();
        try{var state=JsonSerializer.Deserialize(text,KinshipJsonContext.Default.KinshipState)??throw new JsonException();if(state.Messages is null||state.Relatives is null||state.Favorites is null)throw new JsonException();for(var i=0;i<state.Relatives.Count;i++)if(state.Relatives[i].Message is null)state.Relatives[i]=state.Relatives[i] with{Message=""};return state;}
        catch(JsonException ex){throw new InvalidDataException("تعذّر قراءة بيانات صلة الرحم المحفوظة. لم تُحذف بياناتك.",ex);}
    }
    public static void Save(KinshipState state)
    {
        if(state.Messages.Count>500||state.Relatives.Count>50||state.FridayMinute is <0 or >1439||state.EidMinute is <0 or >1439)throw new ArgumentException("تحقق من حدود البيانات والأوقات");
        if(state.Messages.Any(m=>m.Text.Trim().Length is <1 or >3000||!m.Id.StartsWith("u-")||!KinshipCatalog.Categories.Any(c=>c.Id==m.Category)))throw new ArgumentException("تحقق من نص الرسالة وقسمها");
        if(state.Relatives.Any(p=>p.Name.Trim().Length is <1 or >80||p.IntervalDays is <1 or >365||p.Phone.Length>30||(p.Message?.Length??0)>3000))throw new ArgumentException("تحقق من اسم القريب ومواعيده ورسالته");
        if(state.Messages.Select(m=>m.Id).Distinct().Count()!=state.Messages.Count||state.Relatives.Select(p=>p.Id).Distinct().Count()!=state.Relatives.Count)throw new ArgumentException("لا يمكن تكرار معرّفات الرسائل أو الأقارب");
        Preferences.Set(Key,JsonSerializer.Serialize(state,KinshipJsonContext.Default.KinshipState));
    }
    public static IEnumerable<KinshipMessage> All(KinshipState state)=>KinshipCatalog.Messages.Concat(state.Messages);
    public static void ToggleFavorite(string id){var state=Load();if(!state.Favorites.Add(id))state.Favorites.Remove(id);Save(state);}
    public static void DeleteMessage(string id){var state=Load();state.Messages.RemoveAll(m=>m.Id==id);state.Favorites.Remove(id);Save(state);}
    public static string NormalizePhone(string value)
    {
        var result=new StringBuilder();
        foreach(var c in value)
        {
            if(char.IsDigit(c))result.Append((int)char.GetNumericValue(c));
            else if(c=='+')result.Append(c);
            else if(!char.IsWhiteSpace(c)&&c is not ('-' or '(' or ')'))throw new ArgumentException("اكتب رقمًا دوليًا صحيحًا يبدأ بعلامة + أو اتركه فارغًا");
        }
        var phone=result.ToString();
        if(phone.Length>0&&(!phone.StartsWith('+')||phone.Count(c=>c=='+')!=1||phone.Length is <8 or >16))throw new ArgumentException("اكتب الرقم الدولي كاملًا مع رمز البلد بعد +");
        return phone;
    }
    public static RelativeReminder Complete(RelativeReminder person,DateTime now)=>person with{LastContact=now,DueLocal=DateTime.SpecifyKind(now.Date.AddDays(person.IntervalDays)+person.DueLocal.TimeOfDay,DateTimeKind.Unspecified)};
    public static KinshipMessage? Suggested(KinshipState state,string category,DateTime date)
    {
        var all=All(state).Where(m=>m.Category==category).ToArray();var favorites=all.Where(m=>state.Favorites.Contains(m.Id)).ToArray();
        var choices=state.FavoriteReminders&&favorites.Length>0?favorites:all;
        return choices.Length==0?null:choices[(int)((date.Date-new DateTime(2000,1,1)).TotalDays%choices.Length+choices.Length)%choices.Length];
    }
}
[JsonSerializable(typeof(KinshipState))]
[JsonSerializable(typeof(KinshipMessage[]))]
internal partial class KinshipJsonContext:JsonSerializerContext{}
