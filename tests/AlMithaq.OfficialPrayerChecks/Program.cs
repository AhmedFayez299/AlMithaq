using AlMithaq.Core.Logic;
using AlMithaq.Features.PrayerTimes.Services;
using Batoulapps.Adhan;
using System.Net;
if(args.Contains("--polar-probe"))
{
    // Read-only reproduction of the emulator's failing selected location.
    foreach(var polarRule in Enum.GetValues<HighLatitudeRule>())
    {
        var polarParameters=PrayerCalculationMethods.CreateParameters(CalculationMethod.MUSLIM_WORLD_LEAGUE,Madhab.SHAFI,
            highLatitudeRule:polarRule);
        var polarRaw=new PrayerTimes(new Coordinates(67.56721666666667,63.87575666666667),
            new Batoulapps.Adhan.Internal.DateComponents(2026,12,20),polarParameters);
        Console.WriteLine(JsonSerializer.Serialize(new {Date="2026-12-20",Rule=polarRule.ToString(),
            FajrAvailable=polarRaw.Fajr!=default,SunriseAvailable=polarRaw.Sunrise!=default,
            DhuhrAvailable=polarRaw.Dhuhr!=default,AsrAvailable=polarRaw.Asr!=default,
            MaghribAvailable=polarRaw.Maghrib!=default,IshaAvailable=polarRaw.Isha!=default}));
        try
        {
            PrayerCalculator.Calculate(67.56721666666667,63.87575666666667,new DateTime(2026,12,20),
                PrayerZoneRules.Find("Europe/Moscow")!,CalculationMethod.MUSLIM_WORLD_LEAGUE,Madhab.SHAFI,
                highLatitudeRule:polarRule);
            Console.WriteLine("APP_CALCULATION_OK");
        }
        catch(Exception polarError) { Console.WriteLine("APP_CALCULATION_REJECTED "+polarError.Message); }
    }
    return;
}
var passed=0;
void Check(bool ok,string name){if(!ok)throw new Exception("FAIL: "+name);passed++;Console.WriteLine("PASS: "+name);}
void Reject(Action action,string name){try{action();}catch(InvalidDataException){Check(true,name);return;}throw new Exception("FAIL: "+name);}
var city=EgyptPrayerCities.All[1];
var form=File.ReadAllText(Path.Combine(AppContext.BaseDirectory,"Fixtures/form.html"));
var html=File.ReadAllText(Path.Combine(AppContext.BaseDirectory,"Fixtures/alexandria-november-2026.html"));
var official=OfficialPrayerTableParser.Parse(html,city,2026,11);
Check(official.IsValid && official.Days.Length==30,"Validated full official month");
Check(official.Days[23].Minutes.SequenceEqual(new[]{303,395,707,879,1018,1101}),"24 November matches all six official times exactly, including 16:58 Maghrib");
Check(official.Days[22].Minutes.SequenceEqual(new[]{302,394,707,879,1019,1101}),"23 November also matches all six official times exactly");
Reject(()=>OfficialPrayerTableParser.Parse(html,city,2027,11),"Reject a different year instead of relabelling it");
Reject(()=>OfficialPrayerTableParser.Parse(html,city,2026,12),"Reject a different month");
Reject(()=>OfficialPrayerTableParser.Parse(html,EgyptPrayerCities.All[0],2026,11),"Reject data for a different city");
Reject(()=>OfficialPrayerTableParser.Parse("<html>Unavailable</html>",city,2026,11),"Reject error pages and incomplete tables");
Check(EgyptPrayerCities.All.Count==78 && EgyptPrayerCities.All.Select(c=>c.Id).Distinct().Count()==78,"78 supported source cities with stable unique keys");
Check(EgyptPrayerCities.Nearest(31.130618333333334,29.78076)==city,"Suggest Alexandria for the saved BiTash coordinates");
var handler=new TableHandler(form,html);
var remote=await new OfficialTimetableClient(new HttpClient(handler)).FetchMonthAsync(city,2026,11);
Check(handler.Requests==2 && remote.Days[23].Minutes.SequenceEqual(official.Days[23].Minutes),"GET/POST official-source transport preserves the published values");
Check(handler.PostBody!.Contains("DropDownList2=11") && !handler.PostBody.Contains("latitude"),"Transport requests a city/month without sending GPS coordinates");
// Unpublished next-year tables must not escape the recoverable failure path.
var unavailable = false;
try { await new OfficialTimetableClient(new HttpClient(new TableHandler(form,html))).FetchMonthAsync(city,2027,1); }
catch (OfficialTimetableUnavailableException ex) { unavailable = !ex.Message.Contains("ESA") && ex.Message.Contains("2027"); }
Check(unavailable,"Wrong-year source response becomes a recoverable Arabic error, never accepted as a new year");
foreach (var testYear in new[] { 2026, 2027, 2028, 2030 })
foreach (var testMonth in Enumerable.Range(1,12))
{
    var table = "<table>" + string.Concat(Enumerable.Range(1,DateTime.DaysInMonth(testYear,testMonth)).Select(day =>
        $"<tr><td>{city.SourceName}</td><td>{testYear:0000}-{testMonth:00}-{day:00}</td><td>هجري</td><td>5:00 ص</td><td>6:30 ص</td><td>11:47 ص</td><td>2:40 م</td><td>4:59 م</td><td>6:21 م</td></tr>")) + "</table>";
    var fetched = await new OfficialTimetableClient(new HttpClient(new TableHandler(form,table))).FetchMonthAsync(city,testYear,testMonth);
    Check(fetched.IsValid && fetched.Days.Length == DateTime.DaysInMonth(testYear,testMonth),$"Complete monthly table including leap years: {testYear}/{testMonth:00}");
    var rejected = false;
    try { await new OfficialTimetableClient(new HttpClient(new TableHandler(form,table))).FetchMonthAsync(city,testYear+1,testMonth); }
    catch (OfficialTimetableUnavailableException) { rejected = true; }
    Check(rejected,$"Wrong-year response remains recoverable: {testYear}/{testMonth:00}");
}
var cache=Path.Combine(FileSystem.AppDataDirectory,"official-egypt");Directory.CreateDirectory(cache);
File.WriteAllText(Path.Combine(cache,city.Id+"-202611.json"),JsonSerializer.Serialize(official));
Preferences.Clear();Preferences.Set("location.country","EG");
var location=new Location(31.130618333333334,29.78076);
Preferences.Set("location.latitude",location.Latitude); Preferences.Set("location.longitude",location.Longitude);
LocationTimeZones.Save(location,"EG","Africa/Cairo");
Check(PrayerSettings.UseOfficialEgypt,"Official city table is the actual default when no source preference exists");
Check(PrayerSettings.OfficialCity(location)==city,"Default Egypt location resolves to official Alexandria");
Check(new[]{"esa-91543d29b47b","esa-c3f5b0464999","esa-a5fb172eed12","esa-8d5421353378"}.All(id => EgyptPrayerCities.Find(id) is null),"Unavailable source cities cannot be selected or retained as valid official IDs");
var service=new PrayerService();var date=new DateTime(2026,11,24);
var times=service.GetDay(location,date);
var expected=official.Days[23].ToLocalTimes(PrayerService.Zone(location));
Check(times.SequenceEqual(expected),"Real PrayerService reads the saved official table without network or angle calculations");
Preferences.Set("prayer.adjustment",9);Preferences.Set("prayer.hanafi",true);
Check(service.GetDay(location,date).SequenceEqual(expected),"Saved GPS adjustments and Hanafi option cannot shift official table values");
PrayerSettings.UseOfficialEgypt=false;
var gps=service.GetDay(location,date);
Check(gps.SequenceEqual(PrayerCalculator.Calculate(location.Latitude,location.Longitude,date,PrayerService.Zone(location),CalculationMethod.EGYPTIAN,Madhab.HANAFI,9)),"GPS remains selectable and retains explicit calculation settings");
PrayerSettings.UseOfficialEgypt=true;
foreach(var (country,lat,lon,method) in new[]{("SA",21.4225,39.8262,1),("AE",25.2048,55.2708,4),("PK",24.8607,67.0011,3),("US",40.7128,-74.006,7),("FR",48.8566,2.3522,11),("TR",41.0082,28.9784,10),("AU",-33.8688,151.2093,2),("JP",35.6762,139.6503,2)}){
 Preferences.Set("location.country",country);PrayerSettings.MethodIndex=method;
 var p=new Location(lat,lon);
 LocationTimeZones.Save(p,country,country switch { "SA"=>"Asia/Riyadh","AE"=>"Asia/Dubai","PK"=>"Asia/Karachi","US"=>"America/New_York","FR"=>"Europe/Paris","TR"=>"Europe/Istanbul","AU"=>"Australia/Sydney",_=>"Asia/Tokyo" });
 Check(PrayerSettings.OfficialCity(p) is null,"Official Egypt mode cannot affect "+country);
 var reference=PrayerCalculator.Calculate(lat,lon,date,PrayerService.Zone(p),PrayerSettings.Method,PrayerSettings.Madhab,PrayerSettings.Adjustment,PrayerSettings.RamadanIsha,PrayerSettings.Variant,PrayerSettings.HighLatitude);
 Check(service.GetDay(p,date).SequenceEqual(reference),"Foreign calculations unchanged: "+country);
}
PrayerSettings.MethodIndex=0;Preferences.Set("location.country","SA");PrayerSettings.OfficialCityId=city.Id;
Check(PrayerSettings.OfficialCity(location) is null,"Known foreign country metadata overrides a saved Egyptian city");
Preferences.Set("location.country","EG");
LocationTimeZones.Save(location,"EG","Africa/Cairo");
Check(service.GetDay(location,new DateTime(2026,12,1)).Count == 6
    && PrayerService.SourceDescription(location,new DateTime(2026,12,1)).Contains("مؤقتًا"),
    "Missing official date uses a visibly labelled temporary calculation without changing source preference");
var alarms=AdhanPlan.Build(new DateTime(2026,11,26),PrayerService.Zone(location),d=>service.GetDay(location,d),new HashSet<string>{"الفجر","الظهر","العصر","المغرب","العشاء"});
Check(alarms.Count==35,"Schedule all seven days using official dates where cached and temporary calculations for missing dates");
var dayTimes=service.GetDay(location,date);
var realAlarm=AdhanPlan.Build(date,PrayerService.Zone(location),d=>service.GetDay(location,d),new HashSet<string>{"المغرب"}).First();
Check(realAlarm.At==new DateTimeOffset(dayTimes[4].Time,PrayerService.Zone(location).GetUtcOffset(dayTimes[4].Time)).ToUnixTimeMilliseconds(),"Alarm timestamp uses the exact same official Maghrib displayed in the UI");
PrayerSettings.MethodIndex = 1;
Preferences.Set("prayer.adjustment", 0);
Preferences.Set("prayer.ramadan", true);
var ummCalendar = new System.Globalization.UmAlQuraCalendar();
var firstFast = ummCalendar.ToDateTime(1448, 9, 1, 0, 0, 0, 0);
var firstShawwal = ummCalendar.ToDateTime(1448, 10, 1, 0, 0, 0, 0);
int IshaInterval(DateTime day)
{
    var point=new Location(21.4225,39.8262); LocationTimeZones.Save(point,"SA","Asia/Riyadh");
    var prayers = service.GetDay(point, day);
    return (int)(prayers[5].Time - prayers[4].Time).TotalMinutes;
}
Check(IshaInterval(firstFast.AddDays(-2)) == 90 && IshaInterval(firstFast.AddDays(-1)) == 120
    && IshaInterval(firstShawwal.AddDays(-2)) == 120 && IshaInterval(firstShawwal.AddDays(-1)) == 90,
    "Umm al-Qura uses 120 minutes only on Ramadan evenings, including both sunset boundaries");
Preferences.Set("prayer.ramadan", false);
Check(IshaInterval(firstFast) == 90, "Disabling the Ramadan option restores 90 minutes");
PrayerSettings.MethodIndex = 0;
Preferences.Set("location.country", "CL");
var chile = new Location(-35.675, -71.543);
LocationTimeZones.Save(chile,"CL","America/Santiago");
var chileZone = PrayerService.Zone(chile);
Check(chileZone.Id == "America/Santiago", "Chile location resolves independently of phone timezone");
Check(chileZone.GetUtcOffset(new DateTime(2026, 11, 24)) == TimeSpan.FromHours(-3)
    && chileZone.GetUtcOffset(new DateTime(2026, 7, 24)) == TimeSpan.FromHours(-4), "Chile seasonal offsets");
Check(PrayerService.MethodIndexFor(chile) == 2 && service.GetDay(chile, date)[2].Time.Hour == 13,
    "Chile uses international calculation and local midday");

Check(OfficialPrayerRefresh.Targets(new DateOnly(2026,12,27)).Last() == new DateOnly(2026,12,31), "No premature next-month fetching before the four-day window");
Check(OfficialPrayerRefresh.Targets(new DateOnly(2026,12,28)).Last() == new DateOnly(2027,1,31), "Four-day window prepares the entire next month across year rollover");
Check(OfficialPrayerRefresh.Targets(new DateOnly(2028,2,26)).Last() == new DateOnly(2028,3,31), "Leap February coverage includes next month");
Preferences.Set("location.country","EG"); PrayerSettings.MethodIndex=0; LocationTimeZones.Save(location,"EG","Africa/Cairo");
foreach (var rollover in new[]{new DateTime(2027,1,1),new DateTime(2028,2,1)})
{
    Check(service.GetDay(location,rollover).Count==6 && PrayerSettings.UseOfficialEgypt,
        "Offline new month without any official cache still displays six calculated times: "+rollover.ToString("yyyy-MM-dd"));
    Check(AdhanPlan.Build(rollover,PrayerService.Zone(location),d=>service.GetDay(location,d),new HashSet<string>{"الفجر"}).Count==7,
        "Offline new month still schedules adhan from the displayed calculation");
}
var dailyDate = new DateOnly(2027,1,1);
string DayHtml(DateOnly day, string name, string time="5:00 ص") => $"<table><tr><td>{name}</td><td>{day:yyyy-MM-dd}</td><td>هجري</td><td>{time}</td><td>6:30 ص</td><td>12:00 م</td><td>3:00 م</td><td>5:00 م</td><td>6:30 م</td></tr></table>";
var dailyHtml=DayHtml(dailyDate,city.SourceName);
Check(OfficialPrayerTableParser.ParseDaily(dailyHtml,city,dailyDate).Date==dailyDate,"Daily parser accepts exact selected city/date");
Reject(()=>OfficialPrayerTableParser.ParseDaily(dailyHtml,city,dailyDate.AddDays(1)),"Daily parser rejects wrong date");
Reject(()=>OfficialPrayerTableParser.ParseDaily(dailyHtml,EgyptPrayerCities.All[0],dailyDate),"Daily parser rejects other city");
Reject(()=>OfficialPrayerTableParser.ParseDaily(dailyHtml+dailyHtml,city,dailyDate),"Daily parser rejects duplicate selected rows");
Reject(()=>OfficialPrayerTableParser.ParseDaily(DayHtml(dailyDate,city.SourceName,"25:00 ص"),city,dailyDate),"Daily parser rejects invalid hours");
var fixtureDaily=File.ReadAllText(Path.Combine(AppContext.BaseDirectory,"Fixtures/daily-one-city.html"));
var dabaa=EgyptPrayerCities.All.Single(c=>c.Name=="الضبعة");
Check(OfficialPrayerTableParser.ParseDaily(fixtureDaily,dabaa,new DateOnly(2026,12,19)).IsValid,"Saved live ESA selected-city fixture parses without changing its date");
var coverageDir=Path.Combine(FileSystem.AppDataDirectory,"coverage-case");
var transport=new DailyHandler(form,city);
var testClock=new DateTimeOffset(2026,12,28,0,0,0,TimeSpan.Zero);
var store=new OfficialPrayerStore(coverageDir,new OfficialTimetableClient(new HttpClient(transport)),()=>testClock);
var target=new[]{dailyDate,dailyDate.AddDays(1),dailyDate.AddDays(2)};
await store.RefreshAsync(city,target);
Check(store.GetDay(city,target[0]) is not null && store.GetDay(city,target[1]) is null && store.GetDay(city,target[2]) is not null,
    "Partial daily month preserves good/bad/good dates independently");
var requests=transport.Requests;
await store.RefreshAsync(city,target);
Check(transport.Requests==requests,"Persisted per-day backoff prevents repeated failed requests");
var reopened=new OfficialPrayerStore(coverageDir,new OfficialTimetableClient(new HttpClient(transport)),()=>testClock);
await reopened.RefreshAsync(city,target);
Check(transport.Requests==requests && reopened.GetDay(city,target[2]) is not null,"Restart preserves successful daily dates and retry backoff");
testClock=testClock.AddHours(7); transport.PublishMissing=true;
await reopened.RefreshAsync(city,target);
Check(reopened.GetDay(city,target[1]) is not null,"Later official publication automatically fills the missing middle date");
Check(transport.DailyDates.Count(d=>d==target[0])==1 && transport.DailyDates.Count(d=>d==target[2])==1,
    "Retry fetches only missing days, never refetching successful ones");
Check(transport.Bodies.All(b=>!b.Contains(System.Net.WebUtility.UrlEncode("كل المدن"))) && transport.Bodies.All(b=>!b.Contains("latitude")),
    "Daily requests select one city and do not transmit GPS coordinates");


var catalog=LocationTimeZones.Catalog;
Check(catalog.SingleZone("EG")=="Africa/Cairo" && catalog.SingleZone("SA")=="Asia/Riyadh","Single-zone countries resolve without a daily internet dependency");
Check(catalog.SingleZone("US") is null && catalog.ForCountry("US").Length>4,"Multi-zone country is never collapsed to the phone zone");
Check(catalog.Allows("US","America/New_York") && !catalog.Allows("EG","America/New_York"),"Timezone ID must belong to the known country");
var cairo=PrayerZoneRules.Find("Africa/Cairo")!;
Check(cairo.GetUtcOffset(new DateTime(2026,1,15))==TimeSpan.FromHours(2) && cairo.GetUtcOffset(new DateTime(2026,7,15))==TimeSpan.FromHours(3),"Bundled IANA Egypt rules apply winter and summer offsets to the saved IANA ID");
var newYork=PrayerZoneRules.Find("America/New_York")!;
Check(newYork.GetUtcOffset(new DateTime(2027,1,15))==TimeSpan.FromHours(-5) && newYork.GetUtcOffset(new DateTime(2027,7,15))==TimeSpan.FromHours(-4),"Bundled IANA New York rules apply seasonal offsets independently of the phone");
Preferences.Set("location.country","US");
Preferences.Set("location.latitude",40.7128);Preferences.Set("location.longitude",-74.006);
var nyPoint=new Location(40.7128,-74.006);LocationTimeZones.Save(nyPoint,"US","America/New_York");
Check(LocationTimeZones.TryZone(nyPoint)?.Id=="America/New_York","Saved exact point works offline without a service request");
Check(LocationTimeZones.TryZone(new Location(34.0522,-118.2437)) is null,"Travel cannot silently reuse the old point's zone");
Preferences.Set("prayer.method.auto",true);
foreach(var (country,id) in new[]{("EG",0),("SA",1),("AE",4),("PK",3),("US",7),("SG",8),("JP",2)})
{ Preferences.Set("location.country",country); Check(PrayerService.MethodIndexFor(nyPoint)==id,"Automatic country calculation mapping: "+country); }
Preferences.Set("prayer.method.auto",false);PrayerSettings.MethodIndex=3;Preferences.Set("location.country","US");
Check(PrayerService.MethodIndexFor(nyPoint)==3,"Explicit manual calculation method is retained abroad");
var zoneClient=new LocationZoneClient(new HttpClient(new ZoneHandler("America/New_York")),catalog);
Check(await zoneClient.ResolveAsync(40.7128,-74.006,"US",default)=="America/New_York","Online timezone resolves a supported ID belonging to the country");
var mismatch=false;try{await zoneClient.ResolveAsync(30,31,"EG",default);}catch(InvalidDataException){mismatch=true;}
Check(mismatch,"Wrong-country online timezone is rejected");
foreach(var badZone in new[]{"Mars/Fiction",""})
{
 var rejected=false;try{await new LocationZoneClient(new HttpClient(new ZoneHandler(badZone)),catalog).ResolveAsync(30,31,"EG",default);}catch(InvalidDataException){rejected=true;}
 Check(rejected,"Unknown or empty online timezone is rejected");
}
var allDaily=File.ReadAllText(Path.Combine(AppContext.BaseDirectory,"Fixtures/daily-all-cities.html"));
foreach(var supported in EgyptPrayerCities.All)
 Check(OfficialPrayerTableParser.ParseDaily(allDaily,supported,new DateOnly(2026,12,19)).IsValid,"Recorded ESA daily data validates exact city/date: "+supported.Name);
if(args.Contains("--live"))
{
 using var liveHttp=new HttpClient{Timeout=TimeSpan.FromSeconds(15)};
 var live=new OfficialTimetableClient(liveHttp);
 foreach(var requestedDay in new[]{new DateOnly(2026,12,19),new DateOnly(2027,1,15)})
  Check((await live.FetchDayAsync(dabaa,requestedDay)).Date==requestedDay,"LIVE selected-city daily transport returns exact date: "+requestedDay);
 Check(await new LocationZoneClient(liveHttp,catalog).ResolveAsync(40.7128,-74.006,"US",default)=="America/New_York","LIVE .NET time-zone client resolves New York with the expected country");
}


Check(catalog.CountryForZone("Africa/Cairo")=="EG","Egypt can be inferred only from a uniquely associated IANA zone when geocoding is unavailable");
var middleCity=EgyptPrayerCities.All.First(c=>c.Name=="الضبعة");
var middlePoint=new Location(middleCity.Latitude!.Value,middleCity.Longitude!.Value);
Preferences.Set("location.latitude",middlePoint.Latitude);Preferences.Set("location.longitude",middlePoint.Longitude);Preferences.Set("location.country","EG");
PrayerSettings.MethodIndex=0;PrayerSettings.OfficialCityId=middleCity.Id;LocationTimeZones.Save(middlePoint,"EG","Africa/Cairo");
var partial=new OfficialPrayerCoverage(middleCity.Id,2027,3,new[]{
 new OfficialPrayerDay(middleCity.Id,new DateOnly(2027,3,1),new[]{300,390,720,900,1080,1170}),
 new OfficialPrayerDay(middleCity.Id,new DateOnly(2027,3,3),new[]{301,391,721,901,1081,1171})},[],DateTimeOffset.MinValue);
File.WriteAllText(Path.Combine(cache,middleCity.Id+"-202703.days.json"),JsonSerializer.Serialize(partial));
Check(service.GetDay(middlePoint,new DateTime(2027,3,1))[0].Time.Hour==5
 && PrayerService.SourceDescription(middlePoint,new DateTime(2027,3,1)).Contains("الرسمي"),"PrayerService uses an official cached daily row on the first day");
Check(service.GetDay(middlePoint,new DateTime(2027,3,2)).Count==6
 && PrayerService.SourceDescription(middlePoint,new DateTime(2027,3,2)).Contains("مؤقتًا"),"Only the missing middle date uses temporary coordinates");
Check(service.GetDay(middlePoint,new DateTime(2027,3,3))[0].Time.Minute==1
 && PrayerService.SourceDescription(middlePoint,new DateTime(2027,3,3)).Contains("الرسمي"),"The following saved official day resumes automatically without changing settings");
var stalePoint=new Location(24.0889,32.8998);LocationTimeZones.Save(stalePoint,"EG","Africa/Cairo");
Check(PrayerSettings.OfficialCity(stalePoint)?.Id!=middleCity.Id,"A manual city anchored to the old point cannot follow a different location");


var cancelledDir=Path.Combine(FileSystem.AppDataDirectory,"cancelled-coverage");
using var cancelledJob=new CancellationTokenSource();
var cancelledStore=new OfficialPrayerStore(cancelledDir,new OfficialTimetableClient(new HttpClient(new DailyHandler(form,city))),()=>testClock);
cancelledStore.Changed+=cancelledJob.Cancel;
var wasCancelled=false;
try { await cancelledStore.RefreshAsync(city,target,cancelledJob.Token); } catch(OperationCanceledException){wasCancelled=true;}
var afterCancellation=new OfficialPrayerStore(cancelledDir,new OfficialTimetableClient(new HttpClient(new DailyHandler(form,city))));
Check(wasCancelled && afterCancellation.GetDay(city,target[0]) is not null && afterCancellation.GetDay(city,target[1]) is null,
    "Expiring background job preserves each completed day atomically without fabricating remaining days");
Check(afterCancellation.GetDay(dabaa,target[0]) is null,"Cached city data cannot leak into a different city");
var priorityDir=Path.Combine(FileSystem.AppDataDirectory,"priority");Directory.CreateDirectory(priorityDir);
File.WriteAllText(Path.Combine(priorityDir,city.Id+"-202611.json"),JsonSerializer.Serialize(official));
File.WriteAllText(Path.Combine(priorityDir,city.Id+"-202611.days.json"),JsonSerializer.Serialize(new OfficialPrayerCoverage(city.Id,2026,11,
    [new OfficialPrayerDay(city.Id,new DateOnly(2026,11,24),[400,500,800,900,1000,1100])],[],DateTimeOffset.MinValue)));
var priorityStore=new OfficialPrayerStore(priorityDir,new OfficialTimetableClient(new HttpClient(new DailyHandler(form,city))));
Check(priorityStore.GetDay(city,new DateOnly(2026,11,24))!.Minutes.SequenceEqual(official.Days[23].Minutes),"Validated complete monthly source has priority over partial daily cache");
var badCoverage=new OfficialPrayerCoverage(city.Id,2027,1,[new OfficialPrayerDay(city.Id,target[0],[300,390,720,900,1080,1170]),new OfficialPrayerDay(city.Id,target[0],[300,390,720,900,1080,1170])],[],DateTimeOffset.MinValue);
Check(!badCoverage.IsValid,"Duplicate cached dates are rejected on restart");
Check(new LocationZone(30,31,"EG","Africa/Cairo").Matches(30,31) && !new LocationZone(30,31,"EG","Africa/Cairo").Matches(30.01,31),"Timezone cache requires the exact saved point");


var forceHandler=new TableHandler(form,html);
var forceStore=new OfficialPrayerStore(priorityDir,new OfficialTimetableClient(new HttpClient(forceHandler)));
await forceStore.RefreshAsync(city,[new DateOnly(2026,11,24)],force:true);
Check(forceHandler.Requests==2 && forceStore.GetDay(city,new DateOnly(2026,11,24))!.Minutes.SequenceEqual(official.Days[23].Minutes),
    "Explicit refresh revalidates a previously cached complete month");
var failedForce=new OfficialPrayerStore(priorityDir,new OfficialTimetableClient(new HttpClient(new TableHandler(form,"<table>unavailable</table>"))));
await failedForce.RefreshAsync(city,[new DateOnly(2026,11,24)],force:true);
Check(failedForce.GetDay(city,new DateOnly(2026,11,24))!.Minutes.SequenceEqual(official.Days[23].Minutes),"Failed manual refresh preserves the last validated official month");
Check(EgyptPrayerCities.All.Select(c=>OfficialPrayerTableParser.NormalizeCity(c.SourceName)).Distinct().Count()==78,"All 78 normalized source city names remain unambiguous");


Check(PrayerZoneRules.TzdbVersion=="2026f","Bundled rules are the current verified IANA 2026f release");
var julyUtc=new DateTime(2027,7,15,9,0,0,DateTimeKind.Utc);
Check(cairo.FromUtc(julyUtc)==new DateTime(2027,7,15,12,0,0),"Cairo summer conversion uses +3 even when an older phone would use +2");
Check(cairo.ToUtc(new DateTime(2027,7,15,12,0,0))==julyUtc,"Cairo summer conversion round-trip preserves the instant");
Check(QiyamWindow.Instant(new DateTime(2027,7,15,20,0,0),cairo).Offset==TimeSpan.FromHours(3),"Qiyam uses the same modern summer rules");
var springGap=new DateTime(2027,4,30,0,30,0);
Check(cairo.IsInvalidTime(springGap),"Egypt spring clock-change gap is recognized by bundled rules");
var nyOverlap=new DateTime(2027,11,7,1,30,0);
Check(newYork.IsAmbiguousTime(nyOverlap) && newYork.GetAmbiguousTimeOffsets(nyOverlap).Distinct().Count()==2,"Autumn overlap keeps both valid UTC offsets");


Check(OfficialPrayerRefresh.AffectsSchedules([new DateOnly(2026,12,31)],new DateOnly(2027,1,1)),"Yesterday's official sunset can affect tonight's Qiyam across year rollover");
Check(OfficialPrayerRefresh.AffectsSchedules([new DateOnly(2027,1,8)],new DateOnly(2027,1,1)) && !OfficialPrayerRefresh.AffectsSchedules([new DateOnly(2027,1,9)],new DateOnly(2027,1,1)),"Scheduled window includes the final Qiyam night's following fajr, but excludes later dates");
var publishStore=new OfficialPrayerStore(Path.Combine(FileSystem.AppDataDirectory,"publish-order"),new OfficialTimetableClient(new HttpClient(new DailyHandler(form,city))));
var scheduledBeforeUi=false;
publishStore.Saved+=(savedCity,dates)=> {scheduledBeforeUi=savedCity==city.Id && dates.Count==1 && publishStore.GetDay(city,dates[0]) is not null;};
publishStore.Changed+=()=>Check(scheduledBeforeUi,"Committed day is available to the alarm-update callback before the UI revision is published");
await publishStore.RefreshAsync(city,[new DateOnly(2027,1,1)]);

Check(await new LocationZoneClient(new HttpClient(new ZoneHandler("Europe/Belgrade")),catalog).ResolveAsync(42.66,21.16,"XK",default)=="Europe/Belgrade","An unlisted territory code does not block a valid coordinate-service timezone; known-country mismatches still fail");

// A foreground/manual request must wait for the in-flight request instead of reporting
// a false failure. Once it obtains the gate, saved coverage prevents duplicate I/O.
var blockingHandler = new BlockingTableHandler(form, html);
var concurrentStore = new OfficialPrayerStore(Path.Combine(FileSystem.AppDataDirectory,"serialized-requests"),
    new OfficialTimetableClient(new HttpClient(blockingHandler)));
var firstRefresh = concurrentStore.RefreshAsync(city,[new DateOnly(2026,11,24)]);
await blockingHandler.Entered.Task.WaitAsync(TimeSpan.FromSeconds(3));
var waitingRefresh = concurrentStore.RefreshAsync(city,[new DateOnly(2026,11,24)]);
Check(!waitingRefresh.IsCompleted,"A competing request is awaited instead of silently dropped");
using var waitingCancellation = new CancellationTokenSource();
var cancelledRefresh = concurrentStore.RefreshAsync(dabaa,[new DateOnly(2026,11,24)],waitingCancellation.Token);
waitingCancellation.Cancel();
var waiterCancelled=false;
try { await cancelledRefresh; } catch(OperationCanceledException) { waiterCancelled=true; }
Check(waiterCancelled,"Changing away can cancel a queued city before it makes network requests");
blockingHandler.Release.TrySetResult(true);
await Task.WhenAll(firstRefresh,waitingRefresh).WaitAsync(TimeSpan.FromSeconds(3));
Check(blockingHandler.Requests==2 && concurrentStore.GetDay(city,new DateOnly(2026,11,24)) is not null,
    "A waiting duplicate reuses saved coverage without additional downloads");

// Some new towns have an ESA table but no trustworthy geocoder coordinate.
// An explicit table selection must not calculate from the previous city's point.
Preferences.Set("location.country","EG");
Preferences.Set("location.latitude",location.Latitude); Preferences.Set("location.longitude",location.Longitude);
LocationTimeZones.Save(location,"EG","Africa/Cairo");
PrayerSettings.AutomaticMethod=true; PrayerSettings.UseOfficialEgypt=true;
var rafah=EgyptPrayerCities.All.Single(c=>c.Name=="رفح الجديدة");
PrayerSettings.OfficialCityId=rafah.Id; PrayerSettings.OfficialCityHasCoordinates=false;
var noPointDate=new DateTime(2027,2,3);
var blockedWrongPoint=false;
try { service.GetDay(location,noPointDate); } catch(OfficialTimetableUnavailableException) { blockedWrongPoint=true; }
Check(blockedWrongPoint,"Missing official-only city day never uses the previous city's GPS coordinates");
Check(!PrayerService.SourceDescription(location,noPointDate).Contains("حساب بالإحداثيات"),"A city without verified coordinates does not advertise a calculation fallback");
var noPointMonth=new OfficialPrayerMonth(rafah.Id,2027,2,DateTimeOffset.UtcNow,
    Enumerable.Range(1,28).Select(day=>new OfficialPrayerDay(rafah.Id,new DateOnly(2027,2,day),[300,390,720,900,1080,1170])).ToArray());
var officialDirectory=Path.Combine(FileSystem.AppDataDirectory,"official-egypt");Directory.CreateDirectory(officialDirectory);
File.WriteAllText(Path.Combine(officialDirectory,rafah.Id+"-202702.json"),JsonSerializer.Serialize(noPointMonth));
Check(service.GetDay(location,noPointDate).Select(p=>p.Time.Hour*60+p.Time.Minute).SequenceEqual(noPointMonth.Days[2].Minutes),
    "A verified official table works without any city coordinates");
Check(PrayerSettings.PrayerLocationDescription(location,"الموقع الفعلي السابق")==rafah.Name,"Prayer display identifies the selected official city independently of the real GPS point");
PrayerSettings.UseOfficialEgypt=false;
Check(service.GetDay(location,noPointDate).Count==6 && PrayerSettings.PrayerLocationDescription(location,"الموقع الفعلي السابق")=="الموقع الفعلي السابق",
    "Explicit GPS mode uses and names the actual saved location rather than the table-only city");
PrayerSettings.OfficialCityId="";
Check(PrayerSettings.OfficialCityHasCoordinates,"A fresh GPS/manual city selection clears the table-only restriction");

// Failure presentation must not label unrelated errors as a polar condition.
Check(PrayerFailure.From(new LocationTimeZoneUnavailableException()).Title=="المنطقة الزمنية غير محددة",
    "Unresolved timezone has its own user-facing message");
Check(PrayerFailure.From(new OfficialTimetableUnavailableException("missing day")).Title=="جدول المدينة غير متاح",
    "Missing official day is not misreported as missing solar events");
Check(PrayerFailure.From(new InvalidOperationException("engine failure")).Title=="تعذّر حساب المواقيت"
    && PrayerFailure.From(new HttpRequestException("offline")).Title=="تعذّر حساب المواقيت",
    "Generic and network errors never claim a polar location");
foreach(var missingSolarCase in new[]{(67.56721666666667,63.87575666666667,new DateTime(2026,12,20)),
    (69.6492,18.9553,new DateTime(2026,6,21)),(-69.0,20.0,new DateTime(2026,6,21))})
{
    var identifiedSolarCase=false;
    try { PrayerCalculator.Calculate(missingSolarCase.Item1,missingSolarCase.Item2,missingSolarCase.Item3,
        PrayerZoneRules.Find("Etc/UTC")!,CalculationMethod.MUSLIM_WORLD_LEAGUE,Madhab.SHAFI); }
    catch(SolarPrayerTimesUnavailableException solarFailure)
    {
        var presentation=PrayerFailure.From(solarFailure);
        identifiedSolarCase=presentation.Title=="ظروف شمسية خاصة" && presentation.Details.Contains("العلامات الشمسية");
    }
    Check(identifiedSolarCase,"Confirmed absent sunrise/sunset is identified for the exact location/date: "+missingSolarCase);
}
var normalNorthernDay=PrayerCalculator.Calculate(59.3293,18.0686,new DateTime(2026,6,21),
    PrayerZoneRules.Find("Europe/Stockholm")!,CalculationMethod.MUSLIM_WORLD_LEAGUE,Madhab.SHAFI);
Check(normalNorthernDay.Count==6,"A high latitude with valid estimated times still returns its normal prayer day");
var invalidPointMislabelled=false;
try { PrayerCalculator.Calculate(double.NaN,0,new DateTime(2026,12,20),PrayerZoneRules.Find("Etc/UTC")!,CalculationMethod.MUSLIM_WORLD_LEAGUE,Madhab.SHAFI); }
catch(Exception pointError) { invalidPointMislabelled=PrayerFailure.From(pointError).Title=="ظروف شمسية خاصة"; }
Check(!invalidPointMislabelled,"Invalid coordinates are not classified as a solar-event absence");

// A dropped socket can surface during response-body reads, outside HttpRequestException.
var oldTravelPoint=new Location(40.7128,-74.006);
Preferences.Set("location.latitude",oldTravelPoint.Latitude);Preferences.Set("location.longitude",oldTravelPoint.Longitude);
Preferences.Set("location.country","US");LocationTimeZones.Save(oldTravelPoint,"US","America/New_York");
var freshTravelPoint=new Location(-53.787,-70.886);
var socketRecovery=new RecoveringZoneHandler(1,"America/Punta_Arenas");
var recoveredZone=await LocationTimeZones.ResolveAsync(freshTravelPoint,"CL",null,default,new HttpClient(socketRecovery));
Check(recoveredZone=="America/Punta_Arenas" && socketRecovery.Requests==2,"A fast socket/read failure receives exactly one retry and can recover");
Check(LocationTimeZones.TryZone(oldTravelPoint)?.Id=="America/New_York" && LocationTimeZones.TryZone(freshTravelPoint) is null,
    "Resolving a candidate does not overwrite the saved point or reuse its old zone");
var socketOffline=new RecoveringZoneHandler(5,"America/Punta_Arenas");
Check(await LocationTimeZones.ResolveAsync(freshTravelPoint,"CL",null,default,new HttpClient(socketOffline)) is null && socketOffline.Requests==2,
    "Repeated transport failure returns unavailable after two attempts, without a retry loop");
var exactCacheHandler=new RecoveringZoneHandler(5,"America/Punta_Arenas");
Check(await LocationTimeZones.ResolveAsync(oldTravelPoint,"US",null,default,new HttpClient(exactCacheHandler))=="America/New_York" && exactCacheHandler.Requests==0,
    "A valid timezone for the exact saved point requires no internet request");
var wrongCountryHandler=new RecoveringZoneHandler(0,"America/New_York");
Check(await LocationTimeZones.ResolveAsync(freshTravelPoint,"CL",null,default,new HttpClient(wrongCountryHandler)) is null && wrongCountryHandler.Requests==1,
    "Invalid timezone/country data is rejected without a transport retry");
using(var travelCancel=new CancellationTokenSource())
{
    travelCancel.Cancel();var stoppedTravel=false;var cancelledTransport=new RecoveringZoneHandler(5,"America/Punta_Arenas");
    try { await LocationTimeZones.ResolveAsync(freshTravelPoint,"CL",null,travelCancel.Token,new HttpClient(cancelledTransport)); }
    catch(OperationCanceledException) { stoppedTravel=true; }
    Check(stoppedTravel && cancelledTransport.Requests==0,"Cancelled location requests do not start retries or return cached candidates");
}
Check(LocationFailure.IsConnectionError(new IOException("Socket closed"))
    && LocationFailure.IsConnectionError(new HttpRequestException("transport",new IOException("closed"))),
    "Connection classification handles stream failures and wrapped transport exceptions");
Check(!LocationFailure.Message(new IOException("Socket closed")).Contains("Socket")
    && !LocationFailure.Message(new InvalidOperationException("technical backend detail")).Contains("technical"),
    "Location prompts never expose raw transport or unknown backend text");
Check(LocationFailure.Message(new LocationTimeZoneUnavailableException()).Contains("المنطقة الزمنية"),
    "Timezone resolution failure still gives the relevant user action");

var interruptedBody=new BodyReadZoneHandler();
Check(await LocationTimeZones.ResolveAsync(new Location(-53.787,-70.886),"CL",null,default,new HttpClient(interruptedBody))=="America/Punta_Arenas"
    && interruptedBody.Requests==2,"A socket closed while reading the response body also recovers with one bounded retry");

var cachedDubaiPoint=new Location(25.2048,55.2708);
Preferences.Set("location.latitude",cachedDubaiPoint.Latitude);Preferences.Set("location.longitude",cachedDubaiPoint.Longitude);
Preferences.Set("location.country","AE");LocationTimeZones.Save(cachedDubaiPoint,"AE","Asia/Dubai");
Check(LocationTimeZones.CountryForResolvedLocation(cachedDubaiPoint,"","Asia/Dubai")=="AE",
    "Offline reuse of the same point retains its verified country and automatic calculation method");
Check(LocationTimeZones.CountryForResolvedLocation(new Location(25.2058,55.2708),"","Asia/Dubai")==catalog.CountryForZone("Asia/Dubai"),
    "A different point cannot inherit the old country's metadata");
Check(LocationTimeZones.CountryForResolvedLocation(cachedDubaiPoint,"OM","Asia/Dubai")=="OM",
    "Fresh detected country takes precedence over cached metadata");

if(args.Contains("--audit-cities"))
{
    var requestedDate=DateOnly.FromDateTime(PrayerZoneRules.Find("Africa/Cairo")!.FromUtc(DateTime.UtcNow));
    using var network=new HttpClient { Timeout=TimeSpan.FromSeconds(15) };
    var liveCities=new OfficialTimetableClient(network);
    var results=new List<object>(); var successCount=0;
    foreach(var selectedCity in EgyptPrayerCities.All)
    {
        try
        {
            var published=await liveCities.FetchDayAsync(selectedCity,requestedDate);
            if(!published.IsValid || published.Date!=requestedDate || published.CityId!=selectedCity.Id) throw new InvalidDataException("Wrong selected city/day");
            results.Add(new {selectedCity.Id,selectedCity.Name,Date=requestedDate,Success=true,CoordinatesKnown=selectedCity.Latitude is not null,Minutes=published.Minutes});
            successCount++;Console.WriteLine("LIVE_CITY_OK "+selectedCity.Name);
        }
        catch(Exception error)
        {
            results.Add(new {selectedCity.Id,selectedCity.Name,Date=requestedDate,Success=false,Error=error.GetType().Name+": "+error.Message});
            Console.WriteLine("LIVE_CITY_FAIL "+selectedCity.Name+" "+error.Message);
        }
        await Task.Delay(80);
    }
    var auditDirectory="E:/Projects/_BuildArtifacts/AlMithaq/city-selection-fix";Directory.CreateDirectory(auditDirectory);
    File.WriteAllText(Path.Combine(auditDirectory,"all-78-selected-city-live.json"),JsonSerializer.Serialize(new {Date=requestedDate,Success=successCount,Total=EgyptPrayerCities.All.Count,Results=results},new JsonSerializerOptions{WriteIndented=true}));
    Console.WriteLine($"LIVE_SELECTED_CITY_TOTAL {successCount}/{EgyptPrayerCities.All.Count}");
}

Console.WriteLine($"ALL {passed} OFFICIAL TABLE CHECKS PASSED");
sealed class TableHandler(string form,string table):HttpMessageHandler{
 public int Requests; public string? PostBody;
 protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request,CancellationToken token){
  Requests++;if(request.RequestUri!.AbsoluteUri!=OfficialPrayerTableParser.SourceUrl)throw new Exception("Unexpected source");
  if(request.Method==HttpMethod.Post)PostBody=await request.Content!.ReadAsStringAsync(token);
  return new HttpResponseMessage(HttpStatusCode.OK){Content=new StringContent(request.Method==HttpMethod.Get?form:table)};
 }
}

sealed class DailyHandler(string form,EgyptPrayerCity city):HttpMessageHandler
{
 public int Requests; public bool PublishMissing; public List<DateOnly> DailyDates=[]; public List<string> Bodies=[];
 protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request,CancellationToken token)
 {
  Requests++; string body=form;
  if(request.Method==HttpMethod.Post)
  {
   var encoded=await request.Content!.ReadAsStringAsync(token); Bodies.Add(encoded);
   var fields=encoded.Split('&').Select(p=>p.Split('=',2)).ToDictionary(p=>WebUtility.UrlDecode(p[0]),p=>WebUtility.UrlDecode(p.ElementAtOrDefault(1)??""));
   var arg=fields.GetValueOrDefault("__EVENTARGUMENT","");
   if(request.RequestUri!.AbsoluteUri==OfficialPrayerTableParser.SourceUrl) body="<table></table>";
   else if(int.TryParse(arg,out var day))
   {
    var date=new DateOnly(2000,1,1).AddDays(day); DailyDates.Add(date);
    if(date.Day!=2 || PublishMissing) body=$"<tr><td>{city.SourceName}</td><td>{date:yyyy-MM-dd}</td><td>هجري</td><td>5:00 ص</td><td>6:30 ص</td><td>12:00 م</td><td>3:00 م</td><td>5:00 م</td><td>6:30 م</td></tr>";
   }
  }
  return new HttpResponseMessage(HttpStatusCode.OK){Content=new StringContent(body)};
 }
}

sealed class ZoneHandler(string id):HttpMessageHandler
{
 protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request,CancellationToken token)=>
  Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK){Content=new StringContent(JsonSerializer.Serialize(new {timeZone=id}))});
}

sealed class BlockingTableHandler(string form,string table):HttpMessageHandler
{
 public int Requests;
 public TaskCompletionSource<bool> Entered {get;}=new(TaskCreationOptions.RunContinuationsAsynchronously);
 public TaskCompletionSource<bool> Release {get;}=new(TaskCreationOptions.RunContinuationsAsynchronously);
 protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request,CancellationToken token)
 {
  if(Interlocked.Increment(ref Requests)==1) { Entered.TrySetResult(true); await Release.Task.WaitAsync(token); }
  return new HttpResponseMessage(HttpStatusCode.OK){Content=new StringContent(request.Method==HttpMethod.Get?form:table)};
 }
}

sealed class RecoveringZoneHandler(int failures,string id):HttpMessageHandler
{
 public int Requests;
 protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request,CancellationToken token)
 {
  Requests++;
  if(Requests<=failures)throw new IOException("Socket closed");
  return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK){Content=new StringContent(JsonSerializer.Serialize(new {timeZone=id}))});
 }
}

sealed class BodyReadZoneHandler:HttpMessageHandler
{
 public int Requests;
 protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request,CancellationToken token)
 {
  Requests++;
  HttpContent body=Requests==1?new BrokenZoneBody():new StringContent("{\"timeZone\":\"America/Punta_Arenas\"}");
  return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK){Content=body});
 }
}
sealed class BrokenZoneBody:HttpContent
{
 protected override bool TryComputeLength(out long length){length=0;return false;}
 protected override Task SerializeToStreamAsync(Stream stream,System.Net.TransportContext? context)=>throw new IOException("Socket closed");
 protected override Task<Stream> CreateContentReadStreamAsync()=>Task.FromResult<Stream>(new BrokenZoneStream());
}
sealed class BrokenZoneStream:MemoryStream
{
 public override ValueTask<int> ReadAsync(Memory<byte> buffer,CancellationToken cancellationToken=default)=>throw new IOException("Socket closed");
}
