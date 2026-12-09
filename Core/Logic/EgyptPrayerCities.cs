namespace AlMithaq.Core.Logic;

public sealed record EgyptPrayerCity(string Id, string SourceName, double? Latitude, double? Longitude)
{
    public string Name => SourceName.Replace("ـ", "").Trim();
}

public static class EgyptPrayerCities
{
    // Names and form values come from ESA's city selector. Coordinates only suggest a city;
    // official times are always read from that city's published table, never calculated from these points.
    public static IReadOnlyList<EgyptPrayerCity> All { get; } = Array.AsReadOnly(new EgyptPrayerCity[]
    {
        new("esa-972ecc0cbd5b", "القـاهـرة", 30.0444, 31.2357),
        new("esa-5288e5900557", "الأسكندرية", 31.2001, 29.9187),
        new("esa-cbb600c7e27b", "طنطــا", 30.7865, 31.0004),
        new("esa-bd0cb5a60fee", "المنصورة", 31.0409, 31.3785),
        new("esa-7ec16effd035", "الزقـازيق", 30.5877, 31.502),
        new("esa-cba91acf4f9d", "أسيــوط", 27.1809, 31.1837),
        new("esa-0fc9ca042854", "سـوهاج", 26.5569, 31.6948),
        new("esa-5e09482eee47", "بنى سويف", 29.0661, 31.0994),
        new("esa-77bca7add02e", "المنـيـا", 28.1099, 30.7503),
        new("esa-1a85aa052070", "قـــنا", 26.1551, 32.716),
        new("esa-67ccb43a2422", "أســوان", 24.0889, 32.8998),
        new("esa-7277405f5784", "مطـروح", 31.3543, 27.2373),
        new("esa-fe28822c1aa8", "الغردقـة", 27.2579, 33.8116),
        new("esa-cd993c372166", "الخارجـة", 25.4406, 30.5586),
        new("esa-244dd1028e10", "الإسماعيلية", 30.5965, 32.2715),
        new("esa-8e3ec9d65e3d", "دميـاط", 31.4175, 31.8144),
        new("esa-edd669cdd0c6", "السـلوم", 31.5577, 25.1579),
        new("esa-869dec375495", "نويـبع", 29.0468, 34.6634),
        new("esa-81f93d221019", "حلايــب", 22.2231, 36.6475),
        new("esa-4449a7ce78ea", "شرم الشيخ", 27.9158, 34.3299),
        new("esa-6a8d78d90fb9", "الفـيــوم", 29.3084, 30.8428),
        new("esa-c7eec6969297", "6أكتـوبر", 29.9285, 30.9188),
        new("esa-c99ed5f6041e", "كفر الشيخ", 31.1117, 30.9398),
        new("esa-b76a0d5bebaa", "الحامول", null, null),
        new("esa-2f02b7398d3e", "بلطيم", 31.557, 31.0944),
        new("esa-201e3dc847a5", "طابا", 29.4925, 34.8966),
        new("esa-3666fa5033ed", "راس سدر", 29.592, 32.717),
        new("esa-0adafca615f5", "الطور", 28.241, 33.622),
        new("esa-9769c316ae60", "دهب", 28.5091, 34.5136),
        new("esa-d4c40b36afe8", "ابوزنيمة", null, null),
        new("esa-3e96d1ee14c5", "راس غارب", 28.358, 33.0783),
        new("esa-a5b17bac4cd4", "القصير", 26.1069, 34.2815),
        new("esa-94698afce91c", "برنيس", null, null),
        new("esa-7ffdb8871b25", "سفاجة", 25.0676, 34.879),
        new("esa-6e219e71a4b6", "مرسى علم", 23.137, 35.585),
        new("esa-d6dc1a097673", "شلاتين", 31.61, 25.925),
        new("esa-546b474e349c", "سيدى برانى", 31.0286, 28.444),
        new("esa-1c894c96625c", "الضبعة", 30.8333, 28.95),
        new("esa-d07116a5732d", "العلمين", 29.2032, 25.5195),
        new("esa-1b826354559f", "واحة سيوة", 25.487, 28.981),
        new("esa-021165783276", "موط (الداخلة )", 27.058, 27.97),
        new("esa-72741c898eaf", "الفرافرة", 28.349, 28.865),
        new("esa-00b466b27cff", "البويطى", null, null),
        new("esa-3d262e758140", "باريس", 30.97, 31.166),
        new("esa-0a5889ca87ca", "المحلة الكبرى", 30.842, 29.397),
        new("esa-6f6c3c22b232", "الحمام", 26.052, 32.241),
        new("esa-4e7313b9066f", "نجع حمادى", 31.2653, 32.3019),
        new("esa-5a29d82dee49", "بورسعيـد", 29.9668, 32.5498),
        new("esa-9b55199d2424", "السـويس", 31.132, 33.798),
        new("esa-fae986795411", "العريـش", 31.0341, 30.4682),
        new("esa-820c2c19b9c9", "دمنـهـور", 24.978, 32.878),
        new("esa-658a006f19aa", "ادفو", 25.293, 32.554),
        new("esa-a21dbb26fb61", "اسنا", 25.6872, 32.6396),
        new("esa-004a37055d2b", "الأقصر", null, null),
        new("esa-7d8806ecc017", "القاهرة الجديدة", null, null),
        new("esa-fe6c67bf56cb", "توشكى", null, null),
        new("esa-5f0c0974cf79", "الدلنجات", null, null),
        new("esa-83569e6d4149", "كاترين", null, null),
        new("esa-c60d3fd62153", "السادات", null, null),
        new("esa-4191c2c4de68", "مدينة 15 مايو", null, null),
        new("esa-67aab99ef902", "الصالحية الجديدة", null, null),
        new("esa-eae34d6b2b0f", "العاشر من رمضان", null, null),
        new("esa-8837c6f95448", "العاصمة الادارية الجديدة", null, null),
        new("esa-799482e49ce5", "العبور", null, null),
        new("esa-b535b1debeb3", "الفشن الجديدة", null, null),
        new("esa-bcabb43a082d", "المنصورة الجديدة", null, null),
        new("esa-8720536809ba", "النوبارية الجديدة", null, null),
        new("esa-6a69cfb3a09b", "بدر", null, null),
        new("esa-436971e467d6", "بنى مزار الجديدة", null, null),
        new("esa-cab370895ca0", "بورسعيد الجديدة سلام", null, null),
        new("esa-6fea666c9927", "بئر العبد الجديدة", null, null),
        new("esa-c2711b42d1c4", "توشكى الجديدة", null, null),
        new("esa-46603d77c00a", "حدائق العاصمة", null, null),
        new("esa-37b81884116b", "رشيد الجديدة", null, null),
        new("esa-c3395b4f7def", "رفح الجديدة", null, null),
        new("esa-c85117cb331f", "سفنكس الجديدة", null, null),
        new("esa-45693aa50eb1", "شرق العوينات", null, null),
        new("esa-8b7fb893c138", "غرب النوبارية", null, null),
        new("esa-91543d29b47b", "منوف", null, null),
        new("esa-c3f5b0464999", "ديرب نجم", null, null),
        new("esa-a5fb172eed12", "ابو تشت", null, null),
        new("esa-8d5421353378", "سمالوط", null, null),
    });

    public static EgyptPrayerCity? Find(string? id) => All.FirstOrDefault(c => c.Id == id);
    public static bool IsEgyptZone(TimeZoneInfo zone) => zone.Id is "Africa/Cairo" or "Egypt Standard Time" or "Egypt";
    public static bool IsEgyptLocation(double latitude, double longitude)
    {
        // Conservative offline eligibility guard; country metadata takes precedence in the app.
        if (!double.IsFinite(latitude) || !double.IsFinite(longitude) || latitude < 22 || latitude > 31.8 || longitude < 24.7 || longitude > 36.9) return false;
        if (longitude < 25 && latitude < 30.8) return false;
        if (longitude >= 34.93 && latitude > 29) return false;
        if (longitude > 34.3 && latitude > 30.4) return false;
        return true;
    }
    public static EgyptPrayerCity Nearest(double latitude, double longitude) => All.Where(c => c.Latitude is not null)
        .MinBy(c => Math.Pow((c.Latitude!.Value-latitude),2) + Math.Pow((c.Longitude!.Value-longitude)*Math.Cos(latitude*Math.PI/180),2))!;
}
