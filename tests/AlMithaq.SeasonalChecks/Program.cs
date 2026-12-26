using AlMithaq.Core.Logic;
using System.Globalization;
var calendar = new UmAlQuraCalendar(); var tested = 0;
for (var year = 1446; year <= 1500; year++)
{
    for (var month = 1; month <= 12; month++)
    for (var day = 1; day <= calendar.GetDaysInMonth(year, month); day++)
    {
        var expected = month == 9 ? AppSeason.Ramadan : month == 10 && day <= 3 ? AppSeason.Fitr : month == 12 && day >= 10 && day <= 13 ? AppSeason.Adha : month == 3 && day == 12 ? AppSeason.Mawlid : AppSeason.None;
        var date = calendar.ToDateTime(year, month, day, 0, 0, 0, 0);
        if (SeasonalCalendar.ForDate(date) != expected || SeasonalCalendar.ForDate(date.AddHours(23)) != expected) throw new Exception($"Boundary mismatch {year}/{month}/{day}");
        tested++;
    }
}
if (SeasonalCalendar.Title(AppSeason.Ramadan) != "رمضان كريم") throw new Exception("Ramadan wording");
if (SeasonalCalendar.ForDate(DateTime.MinValue) != AppSeason.None) throw new Exception("Unsupported date");
_ = SeasonalCalendar.ForDate(new DateTime(2100, 1, 1));
Console.WriteLine($"PASS {tested} dates across 55 Hijri years, midnight/end-of-day, season boundaries, Ramadan wording, calendar fallback.");
