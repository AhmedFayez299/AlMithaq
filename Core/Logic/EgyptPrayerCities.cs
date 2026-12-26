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
        new("esa-972ecc0cbd5b", "القـاهـرة", 30.06263, 31.24967),
        new("esa-5288e5900557", "الأسكندرية", 31.20176, 29.91582),
        new("esa-cbb600c7e27b", "طنطــا", 30.78847, 31.00192),
        new("esa-bd0cb5a60fee", "المنصورة", 31.03637, 31.38069),
        new("esa-7ec16effd035", "الزقـازيق", 30.58768, 31.502),
        new("esa-cba91acf4f9d", "أسيــوط", 27.18096, 31.18368),
        new("esa-0fc9ca042854", "سـوهاج", 26.55695, 31.69478),
        new("esa-5e09482eee47", "بنى سويف", 29.07441, 31.09785),
        new("esa-77bca7add02e", "المنـيـا", 28.09193, 30.75813),
        new("esa-1a85aa052070", "قـــنا", 26.16418, 32.72671),
        new("esa-67ccb43a2422", "أســوان", 24.09082, 32.89942),
        new("esa-7277405f5784", "مطـروح", 31.3529, 27.23725),
        new("esa-fe28822c1aa8", "الغردقـة", 27.25738, 33.81291),
        new("esa-cd993c372166", "الخارجـة", 25.45101, 30.54653),
        new("esa-244dd1028e10", "الإسماعيلية", 30.60427, 32.27225),
        new("esa-8e3ec9d65e3d", "دميـاط", 31.41648, 31.81332),
        new("esa-edd669cdd0c6", "السـلوم", 31.55371, 25.15793),
        new("esa-869dec375495", "نويـبع", 29.04681, 34.6634),
        new("esa-81f93d221019", "حلايــب", 22.22273, 36.64679),
        new("esa-4449a7ce78ea", "شرم الشيخ", 27.91582, 34.32995),
        new("esa-6a8d78d90fb9", "الفـيــوم", 29.30995, 30.8418),
        new("esa-c7eec6969297", "6أكتـوبر", 29.81667, 31.05),
        new("esa-c99ed5f6041e", "كفر الشيخ", 31.11174, 30.93991),
        new("esa-b76a0d5bebaa", "الحامول", 31.31146, 31.14766),
        new("esa-2f02b7398d3e", "بلطيم", 31.55582, 31.08918),
        new("esa-201e3dc847a5", "طابا", 29.49199, 34.89572),
        new("esa-3666fa5033ed", "راس سدر", 29.59023, 32.71537),
        new("esa-0adafca615f5", "الطور", 28.24168, 33.6222),
        new("esa-9769c316ae60", "دهب", 28.48208, 34.49505),
        new("esa-d4c40b36afe8", "ابوزنيمة", 29.0475, 33.11034),
        new("esa-3e96d1ee14c5", "راس غارب", 28.35831, 33.07829),
        new("esa-a5b17bac4cd4", "القصير", 26.10611, 34.27716),
        new("esa-94698afce91c", "برنيس", 23.94556, 35.48417),
        new("esa-7ffdb8871b25", "سفاجة", 26.74906, 33.93891),
        new("esa-6e219e71a4b6", "مرسى علم", 25.06305, 34.89005),
        new("esa-d6dc1a097673", "شلاتين", 23.13905, 35.59821),
        new("esa-546b474e349c", "سيدى برانى", 31.61166, 25.92539),
        new("esa-1c894c96625c", "الضبعة", 31.02819, 28.44498),
        new("esa-d07116a5732d", "العلمين", 30.83007, 28.95502),
        new("esa-1b826354559f", "واحة سيوة", 29.2032, 25.51965),
        new("esa-021165783276", "موط (الداخلة )", 25.48742, 28.97918),
        new("esa-72741c898eaf", "الفرافرة", 27.0568, 27.96979),
        new("esa-00b466b27cff", "البويطى", 28.34827, 28.86936),
        new("esa-3d262e758140", "باريس", 24.67379, 30.60101),
        new("esa-0a5889ca87ca", "المحلة الكبرى", 30.97063, 31.1669),
        new("esa-6f6c3c22b232", "الحمام", 30.84532, 29.38818),
        new("esa-4e7313b9066f", "نجع حمادى", 26.04949, 32.24142),
        new("esa-5a29d82dee49", "بورسعيـد", 31.26531, 32.3019),
        new("esa-9b55199d2424", "السـويس", 29.97371, 32.52627),
        new("esa-fae986795411", "العريـش", 31.13159, 33.79844),
        new("esa-820c2c19b9c9", "دمنـهـور", 31.03408, 30.46823),
        new("esa-658a006f19aa", "ادفو", 24.97916, 32.87722),
        new("esa-a21dbb26fb61", "اسنا", 25.29336, 32.55402),
        new("esa-004a37055d2b", "الأقصر", 25.69893, 32.6421),
        new("esa-7d8806ecc017", "القاهرة الجديدة", 30.04214, 31.44446),
        new("esa-fe6c67bf56cb", "توشكى", null, null),
        new("esa-5f0c0974cf79", "الدلنجات", 30.82796, 30.53552),
        new("esa-83569e6d4149", "كاترين", 28.56191, 33.94934),
        new("esa-c60d3fd62153", "السادات", 30.36742, 30.50871),
        new("esa-4191c2c4de68", "مدينة 15 مايو", 29.82983, 31.36965),
        new("esa-67aab99ef902", "الصالحية الجديدة", 30.63146, 31.93927),
        new("esa-eae34d6b2b0f", "العاشر من رمضان", 30.29636, 31.74633),
        new("esa-8837c6f95448", "العاصمة الادارية الجديدة", null, null),
        new("esa-799482e49ce5", "العبور", 30.22886, 31.48149),
        new("esa-b535b1debeb3", "الفشن الجديدة", null, null),
        new("esa-bcabb43a082d", "المنصورة الجديدة", null, null),
        new("esa-8720536809ba", "النوبارية الجديدة", 30.6687, 30.07391),
        new("esa-6a69cfb3a09b", "بدر", 30.136, 31.715),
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
    });

    public static EgyptPrayerCity? Find(string? id) => All.FirstOrDefault(c => c.Id == id);
    public static bool IsEgyptZone(PrayerZone zone) => zone.Id is "Africa/Cairo" or "Egypt Standard Time" or "Egypt";
    public static bool IsEgyptLocation(double latitude, double longitude)
    {
        // Conservative offline eligibility guard; country metadata takes precedence in the app.
        if (!double.IsFinite(latitude) || !double.IsFinite(longitude) || latitude < 22 || latitude > 31.8 || longitude < 24.7 || longitude > 36.9) return false;
        if (longitude < 25 && latitude < 30.8) return false;
        if (longitude >= 34.93 && latitude > 29) return false;
        if (longitude > 34.3 && latitude > 30.4) return false;
        return true;
    }
    public static double DistanceKm(EgyptPrayerCity city, double latitude, double longitude)
    {
        if (city.Latitude is not { } lat || city.Longitude is not { } lon) return double.PositiveInfinity;
        var dLat = (lat-latitude)*Math.PI/180; var dLon = (lon-longitude)*Math.PI/180;
        var a = Math.Pow(Math.Sin(dLat/2),2) + Math.Cos(latitude*Math.PI/180)*Math.Cos(lat*Math.PI/180)*Math.Pow(Math.Sin(dLon/2),2);
        return 6371 * 2 * Math.Asin(Math.Sqrt(Math.Clamp(a,0,1)));
    }
    public static EgyptPrayerCity? Nearby(double latitude, double longitude, double maximumKm = 25)
    {
        var city = Nearest(latitude,longitude);
        return DistanceKm(city,latitude,longitude) <= maximumKm ? city : null;
    }
    public static EgyptPrayerCity Nearest(double latitude, double longitude) => All.Where(c => c.Latitude is not null)
        .MinBy(c => Math.Pow((c.Latitude!.Value-latitude),2) + Math.Pow((c.Longitude!.Value-longitude)*Math.Cos(latitude*Math.PI/180),2))!;
}
