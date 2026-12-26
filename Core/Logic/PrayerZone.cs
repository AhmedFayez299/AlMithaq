using NodaTime;
using NodaTime.TimeZones;

namespace AlMithaq.Core.Logic;

// Rules are independent of the phone's tzdata. No latitude/longitude boundary map is included.
public static class PrayerZoneRules
{
    private static TzdbDateTimeZoneSource _source = Bundled();
    private static IDateTimeZoneProvider _provider = new DateTimeZoneCache(_source);
    private static long _revision;
    public static long Revision => Interlocked.Read(ref _revision);
    public static TzdbDateTimeZoneSource Source => _source;
    public static string VersionId => _provider.VersionId;
    public static string TzdbVersion => _source.TzdbVersion;
    private static TzdbDateTimeZoneSource Bundled()
    {
        using var stream = typeof(PrayerZoneRules).Assembly.GetManifestResourceStream("AlMithaq.TimeZoneRules");
        if (stream is null) return TzdbDateTimeZoneSource.Default;
        var source = TzdbDateTimeZoneSource.FromStream(stream); source.Validate(); return source;
    }
    public static bool Apply(TzdbDateTimeZoneSource source)
    {
        source.Validate();
        if (string.CompareOrdinal(source.TzdbVersion,_source.TzdbVersion)<0) return false;
        if (source.VersionId==_provider.VersionId) return false;
        var provider=new DateTimeZoneCache(source);
        _source=source; Volatile.Write(ref _provider,provider); Interlocked.Increment(ref _revision); return true;
    }
    public static PrayerZone? Find(string id)
    {
        var zone=Volatile.Read(ref _provider).GetZoneOrNull(id);
        return zone is null ? null : new PrayerZone(zone);
    }
}

public sealed class PrayerZone(DateTimeZone zone)
{
    public string Id => zone.Id;
    private static LocalDateTime Local(DateTime value) => LocalDateTime.FromDateTime(DateTime.SpecifyKind(value,DateTimeKind.Unspecified));
    public TimeSpan GetUtcOffset(DateTime value) => value.Kind==DateTimeKind.Utc
        ? zone.GetUtcOffset(Instant.FromDateTimeUtc(value)).ToTimeSpan() : zone.AtLeniently(Local(value)).Offset.ToTimeSpan();
    public DateTime FromUtc(DateTime value) => Instant.FromDateTimeUtc(DateTime.SpecifyKind(value,DateTimeKind.Utc)).InZone(zone).ToDateTimeUnspecified();
    public DateTime ToUtc(DateTime value) => zone.AtLeniently(Local(value)).ToInstant().ToDateTimeUtc();
    public DateTimeOffset Convert(DateTimeOffset value) => Instant.FromDateTimeOffset(value).InZone(zone).ToDateTimeOffset();
    public bool IsInvalidTime(DateTime value) => zone.MapLocal(Local(value)).Count==0;
    public bool IsAmbiguousTime(DateTime value) => zone.MapLocal(Local(value)).Count==2;
    public TimeSpan[] GetAmbiguousTimeOffsets(DateTime value)
    {
        var map=zone.MapLocal(Local(value));
        if(map.Count!=2) throw new ArgumentException("Local time is not ambiguous.");
        return [map.EarlyInterval.WallOffset.ToTimeSpan(),map.LateInterval.WallOffset.ToTimeSpan()];
    }
    // Preserve existing APIs/tests that explicitly supply a system/custom zone; app locations use Find above.
    public static implicit operator PrayerZone(TimeZoneInfo system) => new(BclDateTimeZone.FromTimeZoneInfo(system));
}
