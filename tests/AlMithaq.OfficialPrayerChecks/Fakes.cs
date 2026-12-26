global using System.Text.Json;
public sealed record Location(double Latitude,double Longitude);
public sealed class PrayerInfo { public string Name {get;set;}=""; public DateTime Time {get;set;} }
public interface IPrayerService {
 IReadOnlyList<AlMithaq.Core.Logic.PrayerMoment> GetDay(Location l,DateTime d);
 Task<PrayerInfo> GetNextPrayer(Location l);
}
public static class FileSystem { public static string AppDataDirectory {get;}=Path.Combine(AppContext.BaseDirectory,"AlMithaq-official-checks-"+Guid.NewGuid().ToString("N")); }
public static class Preferences {
 private static readonly Dictionary<string,object> Data=[];
 public static T Get<T>(string k,T fallback)=>Data.TryGetValue(k,out var value)?(T)value:fallback;
 public static void Set<T>(string k,T v)=>Data[k]=v!;
 public static bool ContainsKey(string k)=>Data.ContainsKey(k);
 public static void Clear()=>Data.Clear();
}
