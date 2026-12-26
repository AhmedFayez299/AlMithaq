using System.Net.Http.Headers;
using System.Text;

namespace AlMithaq.Core.Logic;

public sealed class OfficialTimetableClient
{
    private readonly HttpClient _http;
    public OfficialTimetableClient(HttpClient http) => _http = http;

    public async Task<OfficialPrayerMonth> FetchMonthAsync(EgyptPrayerCity city, int year, int month, CancellationToken token = default)
    {
        using var get = new HttpRequestMessage(HttpMethod.Get, OfficialPrayerTableParser.SourceUrl);
        var html = await ReadAsync(get, token);
        var form = OfficialPrayerTableParser.FormFields(html);
        form["ctl00$placeholder1$DropDownList1"] = OfficialPrayerTableParser.CityFormValue(html, city);
        form["ctl00$placeholder1$DropDownList2"] = month.ToString(System.Globalization.CultureInfo.InvariantCulture);
        form["__EVENTTARGET"] = "ctl00$placeholder1$DropDownList2";
        form["__EVENTARGUMENT"] = "";
        using var post = new HttpRequestMessage(HttpMethod.Post, OfficialPrayerTableParser.SourceUrl)
        { Content = new FormUrlEncodedContent(form) };
        var table = await ReadAsync(post, token);
        try { return OfficialPrayerTableParser.Parse(table, city, year, month); }
        catch (InvalidDataException ex)
        {
            // A future month may still belong to the source's previous year.
            // Preserve strict date validation, but let callers keep valid cached months.
            System.Diagnostics.Debug.WriteLine(ex);
            throw new OfficialTimetableUnavailableException(
                $"جدول الهيئة لمدينة {city.Name} لشهر {month:00}/{year} غير متاح حاليًا. حدّث الجدول لاحقًا أو اختر حساب GPS من الإعدادات.");
        }
    }

    public async Task<OfficialPrayerDay> FetchDayAsync(EgyptPrayerCity city, DateOnly date, CancellationToken token = default)
    {
        using var get = new HttpRequestMessage(HttpMethod.Get, OfficialPrayerTableParser.DailySourceUrl);
        var html = await ReadAsync(get, token);
        // Explicitly select the city even when the default page already contains today's row.
        var day = (date.ToDateTime(TimeOnly.MinValue) - new DateTime(2000, 1, 1)).Days;
        if (!html.Contains("'" + day + "'", StringComparison.Ordinal))
        {
            var first = (new DateTime(date.Year, date.Month, 1) - new DateTime(2000, 1, 1)).Days;
            html = await PostDailyAsync(html, city, "V" + first.ToString(System.Globalization.CultureInfo.InvariantCulture), token);
        }
        html = await PostDailyAsync(html, city, day.ToString(System.Globalization.CultureInfo.InvariantCulture), token);
        return OfficialPrayerTableParser.ParseDaily(html, city, date);
    }

    private Task<string> PostDailyAsync(string html, EgyptPrayerCity city, string argument, CancellationToken token)
    {
        var form = OfficialPrayerTableParser.FormFields(html);
        form["ctl00$placeholder1$DropDownList1"] = OfficialPrayerTableParser.CityFormValue(html, city);
        form["__EVENTTARGET"] = "ctl00$placeholder1$Calendar1";
        form["__EVENTARGUMENT"] = argument;
        return PostAndReadAsync(form, token);
    }

    private async Task<string> PostAndReadAsync(Dictionary<string, string> form, CancellationToken token)
    {
        using var post = new HttpRequestMessage(HttpMethod.Post, OfficialPrayerTableParser.DailySourceUrl)
            { Content = new FormUrlEncodedContent(form) };
        return await ReadAsync(post, token);
    }

    private async Task<string> ReadAsync(HttpRequestMessage request, CancellationToken token)
    {
        request.Headers.UserAgent.ParseAdd("Mozilla/5.0 (compatible; AlMithaq/1.1)");
        request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("text/html"));
        using var response = await _http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, token);
        response.EnsureSuccessStatusCode();
        if (response.Content.Headers.ContentLength > 4_000_000) throw new InvalidDataException("ESA response is too large.");
        await using var stream = await response.Content.ReadAsStreamAsync(token);
        using var bytes = new MemoryStream(); var buffer = new byte[16384];
        while (true)
        {
            var read = await stream.ReadAsync(buffer, token); if (read == 0) break;
            if (bytes.Length + read > 4_000_000) throw new InvalidDataException("ESA response is too large.");
            bytes.Write(buffer, 0, read);
        }
        return new UTF8Encoding(false, true).GetString(bytes.ToArray());
    }
}
