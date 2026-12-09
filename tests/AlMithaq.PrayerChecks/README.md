# Prayer calculation regression checks

Run: `dotnet run --project tests/AlMithaq.PrayerChecks`

## Root cause and scope

The installed NuGet package is **Adhan 0.9.0**, repository stankovski/adhan-csharp,
commit `5f44be98908b133f103ab19df02868068f8f279c`.
Its Egyptian implementation uses **20 / 18 degrees**, although its own documentation
says **19.5 / 17.5**. That reproduces the reported early Fajr / late Isha.
The application now explicitly sets 19.5 / 17.5 for this method only. Its additional
Dhuhr minute is removed for the Egyptian method to match the ESA city tables.
No constant correction is applied to other methods or all locations.

## Evidence

- Package source: https://github.com/stankovski/adhan-csharp/blob/5f44be98908b133f103ab19df02868068f8f279c/src/Adhan/CalculationMethod.cs
- Egyptian Fajr convention: https://www.dar-alifta.org/ar/fatwa/details/13816
- Official city tables: https://www.esa.gov.eg/praytimes.aspx
- Reference implementation: https://github.com/batoulapps/adhan-js/blob/master/src/CalculationMethod.ts
- France (12/12) and Russia (16/15) conventions: https://praytimes.org/docs/calculation

`Fixtures/egypt-esa.json` contains 56 city-days (336 individual times), transcribed
from ESA for 1, 8, 15, 22, 23, 24 and 30 November 2026, fetched 23 November 2026. Coordinates are
listed in each row; the website provides city names rather than its exact reference
coordinates. Therefore the cross-city comparison allows one minute; Cairo and
Alexandria on 23 November match all six times exactly at the listed coordinates.

`Fixtures/international-reference.json` was generated with **Adhan JS 4.4.3**:
312 days / 1,872 individual times, across twelve months, both Asr schools, and Cairo,
Alexandria, Makkah, London, Karachi, Dubai, Kuwait, Doha, New York, Singapore, Istanbul,
Paris and Moscow. The independent algorithm comparison allows one minute.
For Egyptian reference only, the extra Dhuhr minute is set to zero. Singapore uses
nearest-minute rounding to preserve the existing C# provider's behaviour; its newer
JS provider defaults to rounding up. These are algorithm reference tests, not a
claim to reproduce every local authority's timetable globally.

Every existing non-Egyptian standard method is also compared **exactly** against
its pre-change C# calculation for all months and both Asr schools. Tests preserve
the first nine saved method indexes and round-trip stable IDs. New choices are
appended, never inserted. Additional checks cover manual adjustments, Ramadan's
explicit Umm al-Qura option, time-zone/DST conversion, next-day Fajr, northern
latitude estimates and rejection of polar dates without a sunrise/sunset.

## New options and operational behaviour

Added Moonsighting Committee, Turkey's documented Adhan convention, France 12/12,
and Russia 16/15. These are selectable calculation conventions, not downloaded
national timetables. The selected method is not silently changed based on country.
Existing corrections and Asr settings are preserved. The default high-latitude
rule remains middle-of-night; one-seventh and angle-based estimation are explicit
new choices. This does not fabricate times for polar day/night.

All UI times and both Android/iOS adhan schedules use the same shared PrayerService.
The next-prayer card now labels tomorrow's Fajr with «غدًا», because the strip shows
today's times. This avoids confusing a normal daily change with inconsistent calculation.

Phone timezone must correspond to the selected location, as before. Calculated
coordinates can legitimately differ from a city's reference point. Exact official
worldwide timetable equivalence and device alarm delivery are not established by
these numerical tests. The GPS calculator has no network dependency. A separate official-table mode is now the default inside Egypt for the Egyptian method: it downloads validated city/month tables from ESA, saves the current and next available month, and never silently replaces missing official data with GPS values. Other methods keep their existing calculator. See tests/AlMithaq.OfficialPrayerChecks for the exact-table and source-isolation checks.

The extended audit includes the user's 24 November comparison. Of 336 ESA times,
294 match exactly and 42 differ by one minute at the listed city coordinates.
This means the calculated convention is NOT an exact reproduction of ESA tables.
In Alexandria on 24 November, even the reference city coordinates produce 16:59
Maghrib vs ESA 16:58. GPS displacement therefore does NOT explain every remaining
difference. Exact official timetable mode requires actual official city data;
never hide this residual difference using a global minute offset.


