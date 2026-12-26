using AlMithaq.Core.Logic;
using NodaTime.TimeZones;
using System.Net;

namespace AlMithaq.Features.PrayerTimes.Services;

public static class PrayerRuleUpdates
{
    private static readonly SemaphoreSlim Gate = new(1,1);
    private static readonly HttpClient Http = new() { Timeout=TimeSpan.FromSeconds(8) };
    private static string Cache => Path.Combine(FileSystem.AppDataDirectory,"prayer-timezones.nzd");
    private static int _initialized;
    public static void Initialize()
    {
        if(Interlocked.Exchange(ref _initialized,1)!=0) return;
        try
        {
            if(File.Exists(Cache) && new FileInfo(Cache).Length<=1_000_000)
            {
                using var input=File.OpenRead(Cache);
                PrayerZoneRules.Apply(TzdbDateTimeZoneSource.FromStream(input));
            }
        }
        catch(Exception ex) { System.Diagnostics.Debug.WriteLine(ex); } // The validated bundled copy remains active.
    }
    public static async Task EnsureUpdatedAsync(CancellationToken token)
    {
        Initialize();
        if(Connectivity.Current.NetworkAccess!=NetworkAccess.Internet || !await Gate.WaitAsync(0,token)) return;
        try
        {
            var now=DateTimeOffset.UtcNow;
            if(Preferences.Get("prayer.rules.retry",0L)>now.ToUnixTimeSeconds()) return;
            Preferences.Set("prayer.rules.retry",now.AddDays(1).ToUnixTimeSeconds());
            using var request=new HttpRequestMessage(HttpMethod.Get,"https://nodatime.org/tzdb/latest.nzd");
            // Required by the publisher: unchanged rule sets return 304 without downloading the data again.
            request.Headers.TryAddWithoutValidation("If-None-Match","\""+PrayerZoneRules.VersionId+"\"");
            using var response=await Http.SendAsync(request,HttpCompletionOption.ResponseHeadersRead,token);
            if(response.StatusCode==HttpStatusCode.NotModified)
            { Preferences.Set("prayer.rules.retry",now.AddDays(30).ToUnixTimeSeconds()); return; }
            response.EnsureSuccessStatusCode();
            await using var stream=await response.Content.ReadAsStreamAsync(token);
            using var bytes=new MemoryStream();var chunk=new byte[8192];int count;
            while((count=await stream.ReadAsync(chunk,token))!=0)
            {
                if(bytes.Length+count>1_000_000) throw new InvalidDataException("Timezone rule file too large.");
                bytes.Write(chunk,0,count);
            }
            bytes.Position=0;var source=TzdbDateTimeZoneSource.FromStream(bytes);source.Validate();
            if(source.ZoneLocations is not { Count: > 0 }) throw new InvalidDataException("Missing country metadata.");
            if(string.CompareOrdinal(source.TzdbVersion,PrayerZoneRules.TzdbVersion)<0) throw new InvalidDataException("Older timezone rules rejected.");
            var temporary=Cache+".tmp";
            await File.WriteAllBytesAsync(temporary,bytes.ToArray());File.Move(temporary,Cache,true);
            PrayerZoneRules.Apply(source);
            Preferences.Set("prayer.rules.retry",now.AddDays(30).ToUnixTimeSeconds());
        }
        catch(OperationCanceledException) when(token.IsCancellationRequested) { throw; }
        catch(Exception ex) { System.Diagnostics.Debug.WriteLine(ex); }
        finally { Gate.Release(); }
    }
}
