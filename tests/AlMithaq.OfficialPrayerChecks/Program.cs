using AlMithaq.Core.Logic;
using AlMithaq.Features.PrayerTimes.Services;
using Batoulapps.Adhan;
using System.Net;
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
Check(EgyptPrayerCities.All.Count==82 && EgyptPrayerCities.All.Select(c=>c.Id).Distinct().Count()==82,"82 source cities with stable unique keys");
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
Check(PrayerSettings.UseOfficialEgypt,"Official city table is the actual default when no source preference exists");
Check(PrayerSettings.OfficialCity(location)==city,"Default Egypt location resolves to official Alexandria");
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
 var p=new Location(lat,lon);Check(PrayerSettings.OfficialCity(p) is null,"Official Egypt mode cannot affect "+country);
 var reference=PrayerCalculator.Calculate(lat,lon,date,PrayerService.Zone(p),PrayerSettings.Method,PrayerSettings.Madhab,PrayerSettings.Adjustment,PrayerSettings.RamadanIsha,PrayerSettings.Variant,PrayerSettings.HighLatitude);
 Check(service.GetDay(p,date).SequenceEqual(reference),"Foreign calculations unchanged: "+country);
}
PrayerSettings.MethodIndex=0;Preferences.Set("location.country","SA");PrayerSettings.OfficialCityId=city.Id;
Check(PrayerSettings.OfficialCity(location) is null,"Known foreign country metadata overrides a saved Egyptian city");
Preferences.Set("location.country","EG");
var missing=false;try{service.GetDay(location,new DateTime(2026,12,1));}catch(OfficialTimetableUnavailableException){missing=true;}
Check(missing,"Missing official dates never silently fall back to a calculated time");
var alarms=AdhanPlan.Build(new DateTime(2026,11,26),PrayerService.Zone(location),d=>service.GetDay(location,d),new HashSet<string>{"الفجر","الظهر","العصر","المغرب","العشاء"});
Check(alarms.Count==25,"Schedule known official days even if the following month is unavailable");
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
    var prayers = service.GetDay(new Location(21.4225, 39.8262), day);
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
var chileZone = PrayerService.Zone(chile);
Check(chileZone.Id == "America/Santiago", "Chile location resolves independently of phone timezone");
Check(chileZone.GetUtcOffset(new DateTime(2026, 11, 24)) == TimeSpan.FromHours(-3)
    && chileZone.GetUtcOffset(new DateTime(2026, 7, 24)) == TimeSpan.FromHours(-4), "Chile seasonal offsets");
Check(PrayerService.MethodIndexFor(chile) == 2 && service.GetDay(chile, date)[2].Time.Hour == 13,
    "Chile uses international calculation and local midday");
Console.WriteLine($"ALL {passed} OFFICIAL TABLE CHECKS PASSED");
sealed class TableHandler(string form,string table):HttpMessageHandler{
 public int Requests; public string? PostBody;
 protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request,CancellationToken token){
  Requests++;if(request.RequestUri!.AbsoluteUri!=OfficialPrayerTableParser.SourceUrl)throw new Exception("Unexpected source");
  if(request.Method==HttpMethod.Post)PostBody=await request.Content!.ReadAsStringAsync(token);
  return new HttpResponseMessage(HttpStatusCode.OK){Content=new StringContent(request.Method==HttpMethod.Get?form:table)};
 }
}
