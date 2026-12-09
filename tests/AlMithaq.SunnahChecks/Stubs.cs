global using System.Text.Json;
namespace AlMithaq.Features.Azkar.Services {
 public sealed class Dhikr { public int Id{get;set;} public int Chapter{get;set;} public int Repeat{get;set;} }
 public sealed class AzkarRepository {public Task<List<Dhikr>> LoadAsync()=>Task.FromResult(new List<Dhikr>{new(){Id=2701,Chapter=27,Repeat=1},new(){Id=2702,Chapter=27,Repeat=3},new(){Id=2801,Chapter=28,Repeat=1}});}
}
namespace AlMithaq.Features.Quran.Services {public static class WirdReminders {public static void Refresh(){} public static Task<bool> RequestPermissionAsync()=>Task.FromResult(true);}}
