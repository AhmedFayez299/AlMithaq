using System.IO.Compression;
using System.Text.Json.Serialization;
using AlMithaq.Core.Logic;
namespace AlMithaq.Features.Hadith;
public sealed class HadithEntry : System.ComponentModel.INotifyPropertyChanged
{
 [JsonPropertyName("id")] public int Id {get;set;}
 [JsonPropertyName("title")] public string Title {get;set;}="";
 [JsonPropertyName("hadeeth")] public string Text {get;set;}="";
 [JsonPropertyName("grade")] public string Grade {get;set;}="";
 [JsonPropertyName("attribution")] public string Attribution {get;set;}="";
 [JsonPropertyName("explanation")] public string Explanation {get;set;}="";
 [JsonPropertyName("reference")] public string Reference {get;set;}="";
 [JsonPropertyName("hints")] public string Hints {get;set;}="";
 [JsonPropertyName("words_meanings")] public string Words {get;set;}="";
 [JsonPropertyName("version")] public int Version {get;set;}
 [JsonPropertyName("categories")] public int[] Categories {get;set;}=[];
 [JsonIgnore] public string SearchText {get;set;}="";
 public event System.ComponentModel.PropertyChangedEventHandler? PropertyChanged;
 public void RefreshFavorite()=>PropertyChanged?.Invoke(this,new(nameof(Favorite)));
 public bool Favorite => Preferences.Get($"hadith.favorite.{Id}",false);
}
public sealed class HadithCategory
{
 [JsonPropertyName("id")] public int Id {get;set;}
 [JsonPropertyName("title")] public string Title {get;set;}="";
 [JsonPropertyName("parent_id")] public int ParentId {get;set;}
 public override string ToString()=>Title;
}
public sealed class HadithCorpus
{
 [JsonPropertyName("categories")] public HadithCategory[] Categories {get;set;}=[];
 [JsonPropertyName("hadeeths")] public HadithEntry[] Entries {get;set;}=[];
}
public static class HadithRepository
{
 private static readonly Lazy<Task<HadithCorpus>> Corpus=new(()=>BackgroundWork.Run(()=>{
  using var packed=typeof(HadithRepository).Assembly.GetManifestResourceStream("AlMithaq.Data.hadith-corpus.json.gz") ?? throw new InvalidDataException("بيانات الأحاديث غير متاحة");
  using var stream=new GZipStream(packed,CompressionMode.Decompress);
  var corpus=JsonSerializer.Deserialize<HadithCorpus>(stream) ?? throw new InvalidDataException("تعذّر تحميل الأحاديث");
  corpus.Entries=corpus.Entries.Where(h=>h.Grade.Trim()=="صحيح" && h.Id>0 && !string.IsNullOrWhiteSpace(h.Text) && !string.IsNullOrWhiteSpace(h.Attribution)).DistinctBy(h=>h.Id).ToArray();
  foreach(var h in corpus.Entries) h.SearchText=ArabicSearch.Normalize(h.Title+" "+h.Text+" "+h.Attribution);
  return corpus;
 }));
 private static readonly Lazy<Task<HadithSearchEngine>> Search=new(async()=>{
  var corpus=await Corpus.Value.ConfigureAwait(false);
  return await BackgroundWork.Run(()=>new HadithSearchEngine(corpus)).ConfigureAwait(false);
 });
 public static Task<HadithSearchEngine> PrepareSearchAsync()=>Search.Value;
 public static Task<HadithCorpus> LoadAsync()=>Corpus.Value;
 public static string SourceUrl(int id)=>$"https://hadeethenc.com/ar/browse/hadith/{id}";
 public static HadithEntry Daily(HadithCorpus corpus,DateTime date){
  var topics=new HashSet<int>{5};
  bool added;do{added=false;foreach(var category in corpus.Categories)if(topics.Contains(category.ParentId))added|=topics.Add(category.Id);}while(added);
  var shortOnes=corpus.Entries.Where(h=>h.Categories.Any(topics.Contains)&&h.Text.Length<=650 && h.Explanation.Length<=2200).ToArray();
  if(shortOnes.Length==0)shortOnes=corpus.Entries;
  return shortOnes[(int)((date.Date-new DateTime(2020,1,1)).TotalDays%shortOnes.Length+shortOnes.Length)%shortOnes.Length];
 }
 public static string[] TextLines(string value){
  if(string.IsNullOrWhiteSpace(value))return [];
  try { using var doc=JsonDocument.Parse(value); if(doc.RootElement.ValueKind==JsonValueKind.Array) return doc.RootElement.EnumerateArray().Select(e=>e.ValueKind==JsonValueKind.String?e.GetString()??"":e.ToString()).ToArray(); }catch(JsonException){}
  return [value];
 }
}
