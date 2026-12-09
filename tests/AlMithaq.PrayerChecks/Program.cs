using AlMithaq.Core.Logic;
using Batoulapps.Adhan;
using Batoulapps.Adhan.Internal;
using System.Globalization;
using System.Text.Json;

var passed = 0;
void Check(bool condition, string name)
{
    if (!condition) throw new Exception("FAIL: " + name);
    passed++;
}
void Throws(Action action, string name)
{
    try { action(); } catch (ArgumentException) { passed++; return; }
    throw new Exception("FAIL: " + name);
}
T Read<T>(string name) => JsonSerializer.Deserialize<T>(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Fixtures", name)),
    new JsonSerializerOptions { PropertyNameCaseInsensitive = true })!;
DateTime Date(string value) => DateTime.Parse(value, CultureInfo.InvariantCulture);
var egyptZone = TimeZoneInfo.FindSystemTimeZoneById("Africa/Cairo");
var egypt = Read<List<EgyptDay>>("egypt-esa.json");
var egyptMax = 0d; var egyptExact = 0;
foreach (var row in egypt)
{
    var times = PrayerCalculator.Calculate(row.Lat, row.Lon, Date(row.Date), egyptZone, CalculationMethod.EGYPTIAN, Madhab.SHAFI);
    for (var i = 0; i < 6; i++)
    {
        var expected = Date(row.Date + " " + row.Times[i]);
        var delta = Math.Abs((times[i].Time - expected).TotalMinutes);
        egyptMax = Math.Max(egyptMax, delta); if (delta == 0) egyptExact++;
        Check(delta <= 1, $"ESA {row.City} {row.Date} {times[i].Name}: {times[i].Time:HH:mm} vs {expected:HH:mm}");
    }
}
Console.WriteLine($"ESA: {egypt.Count} city-days / {egypt.Count * 6} times, exact matches {egyptExact}/{egypt.Count * 6}, max difference {egyptMax} minute(s)");
foreach (var row in egypt.Where(r => r.Date == "2026-11-23" && (r.City == "Cairo" || r.City == "Alexandria")))
{
    var times = PrayerCalculator.Calculate(row.Lat, row.Lon, Date(row.Date), egyptZone, CalculationMethod.EGYPTIAN, Madhab.SHAFI);
    Check(times.Select(p => p.Time.ToString("HH:mm")).SequenceEqual(row.Times), "All six times match ESA exactly at the reported city coordinates");
}
var rows = Read<List<ReferenceDay>>("international-reference.json");
var referenceMax = 0d;
foreach (var row in rows)
{
    var method = PrayerCalculationMethods.All.Single(m => m.Id == row.Id);
    var zone = TimeZoneInfo.FindSystemTimeZoneById(row.Zone);
    var times = PrayerCalculator.Calculate(row.Lat, row.Lon, Date(row.Date), zone, method.Method,
        row.Hanafi ? Madhab.HANAFI : Madhab.SHAFI, variant: method.Variant);
    for (var i = 0; i < 6; i++)
    {
        var utc = DateTime.Parse(row.Utc[i], null, DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal);
        var expected = TimeZoneInfo.ConvertTimeFromUtc(utc, zone);
        var delta = Math.Abs((times[i].Time - expected).TotalMinutes);
        referenceMax = Math.Max(referenceMax, delta);
        Check(delta <= 1, $"Independent reference {row.Id} {row.Date} {row.Lat} {i}: {times[i].Time:HH:mm} vs {expected:HH:mm}");
    }
}
Console.WriteLine($"Independent Adhan JS reference: {rows.Count} days / {rows.Count * 6} times, max difference {referenceMax} minute(s)");
var legacy = new[] { CalculationMethod.EGYPTIAN, CalculationMethod.UMM_AL_QURA, CalculationMethod.MUSLIM_WORLD_LEAGUE,
    CalculationMethod.KARACHI, CalculationMethod.DUBAI, CalculationMethod.KUWAIT, CalculationMethod.QATAR,
    CalculationMethod.NORTH_AMERICA, CalculationMethod.SINGAPORE };
for (var i = 0; i < legacy.Length; i++)
{
    Check(PrayerCalculationMethods.All[i].Method == legacy[i], "Existing method preference index preserved " + i);
    Check(PrayerCalculationMethods.ResolveIndex(null, i) == i, "Legacy preference migration " + i);
    Check(PrayerCalculationMethods.ResolveIndex(PrayerCalculationMethods.All[i].Id, 0) == i, "Stable method ID round-trip " + i);
}
Check(PrayerCalculationMethods.All.Select(m => m.Id).Distinct().Count() == PrayerCalculationMethods.All.Count, "Unique stable method IDs");
foreach (var row in rows.Where(r => r.Id != "egyptian"))
{
    var method = PrayerCalculationMethods.All.Single(m => m.Id == row.Id);
    if (method.Variant != PrayerMethodVariant.Standard) continue;
    var date = Date(row.Date);
    var p = method.Method.GetParameters(); p.Madhab = row.Hanafi ? Madhab.HANAFI : Madhab.SHAFI;
    var old = new PrayerTimes(new Coordinates(row.Lat, row.Lon), new DateComponents(date.Year, date.Month, date.Day), p);
    var expected = new[] { old.Fajr, old.Sunrise, old.Dhuhr, old.Asr, old.Maghrib, old.Isha };
    var result = PrayerCalculator.Calculate(row.Lat, row.Lon, date, TimeZoneInfo.Utc, method.Method, p.Madhab);
    Check(result.Select(t => t.Time).SequenceEqual(expected), "Non-Egyptian legacy results remain byte-for-byte equal " + row.Id + " " + row.Date);
}
var fixedParameters = PrayerCalculationMethods.CreateParameters(CalculationMethod.EGYPTIAN, Madhab.SHAFI);
Check(fixedParameters.FajrAngle == 19.5 && fixedParameters.IshaAngle == 17.5 && fixedParameters.MethodAdjustments.Dhuhr == 0, "Egyptian angles and noon match published convention");
Check(CalculationMethod.EGYPTIAN.GetParameters().FajrAngle == 20, "Upstream package not mutated");
foreach (var method in PrayerCalculationMethods.All)
{
    var date = new DateTime(2026, 11, 23);
    var plain = PrayerCalculator.Calculate(31.2001, 29.9187, date, egyptZone, method.Method, Madhab.SHAFI, variant: method.Variant);
    var adjusted = PrayerCalculator.Calculate(31.2001, 29.9187, date, egyptZone, method.Method, Madhab.SHAFI, 4, variant: method.Variant);
    Check(adjusted.Zip(plain).All(t => t.First.Time - t.Second.Time == TimeSpan.FromMinutes(4)), "Explicit manual correction preserved for " + method.Id);
    var next = PrayerCalculator.Next(31.2001, 29.9187, date.AddHours(23), egyptZone, method.Method, Madhab.SHAFI, variant: method.Variant);
    var tomorrow = PrayerCalculator.Calculate(31.2001, 29.9187, date.AddDays(1), egyptZone, method.Method, Madhab.SHAFI, variant: method.Variant)[0];
    Check(next == tomorrow, "Next day uses same method/profile " + method.Id);
}
var normal = PrayerCalculator.Calculate(21.4225, 39.8262, new DateTime(2026, 2, 20), TimeZoneInfo.Utc, CalculationMethod.UMM_AL_QURA, Madhab.SHAFI);
var ramadan = PrayerCalculator.Calculate(21.4225, 39.8262, new DateTime(2026, 2, 20), TimeZoneInfo.Utc, CalculationMethod.UMM_AL_QURA, Madhab.SHAFI, ramadanIsha: true);
Check((normal[5].Time - normal[4].Time).TotalMinutes == 90 && (ramadan[5].Time - ramadan[4].Time).TotalMinutes == 120, "Umm al-Qura 90/120 minute intervals preserved");
Check(normal.Take(5).SequenceEqual(ramadan.Take(5)), "Ramadan switch only changes Umm al-Qura Isha");
foreach (var rule in Enum.GetValues<HighLatitudeRule>())
{
    var times = PrayerCalculator.Calculate(59.3293, 18.0686, new DateTime(2026, 6, 21), TimeZoneInfo.FindSystemTimeZoneById("Europe/Stockholm"), CalculationMethod.MUSLIM_WORLD_LEAGUE, Madhab.SHAFI, highLatitudeRule: rule);
    Check(times.All(t => t.Time.Year == 2026), "High latitude estimates available: " + rule);
    Check(times[0].Time < times[1].Time && times[4].Time < times[5].Time, "High latitude estimates surround daylight: " + rule);
}
var polarRejected = false;
try { PrayerCalculator.Calculate(69.6492, 18.9553, new DateTime(2026, 6, 21), TimeZoneInfo.Utc, CalculationMethod.MUSLIM_WORLD_LEAGUE, Madhab.SHAFI); }
catch (InvalidOperationException) { polarRejected = true; }
Check(polarRejected, "No invented midnight times when the sun never sets");
Throws(() => PrayerCalculator.Calculate(double.NaN, 0, DateTime.Today, TimeZoneInfo.Utc, CalculationMethod.EGYPTIAN, Madhab.SHAFI), "Reject invalid coordinates");
Throws(() => PrayerCalculationMethods.CreateParameters(CalculationMethod.OTHER, Madhab.SHAFI), "Reject unspecified zero-angle method");
Throws(() => PrayerCalculationMethods.CreateParameters(CalculationMethod.EGYPTIAN, Madhab.SHAFI, variant: PrayerMethodVariant.Turkey), "Reject mixed regional methods");
Console.WriteLine($"ALL {passed} PRAYER CHECKS PASSED");
record ReferenceDay(string Id, double Lat, double Lon, string Date, string Zone, bool Hanafi, string[] Utc);
record EgyptDay(string City, double Lat, double Lon, string Date, string[] Times);

