namespace AlMithaq.Features.Quran.Services;

// Keep one bounded local error report; nothing is uploaded automatically.
internal static class RecitationDiagnostics
{
    public static void Record(string reader, int surah, int ayah, double positionMs, string? source, string? error)
    {
        try
        {
            var host = Uri.TryCreate(source, UriKind.Absolute, out var uri) ? uri.Host : "local";
            var details = error ?? "No native error details";
            if (details.Length > 3000) details = details[..3000];
            var report = $"UTC: {DateTimeOffset.UtcNow:O}\nReader: {reader}\nSurah: {surah}\nAyah: {ayah}\nPositionMs: {positionMs:0}\nSourceHost: {host}\nNetwork: {Connectivity.Current.NetworkAccess}\nNativeError: {details}\n";
#if ANDROID
            global::Android.Util.Log.Warn("AlMithaq.Audio", report);
#endif
            var path = Path.Combine(FileSystem.CacheDirectory, "quran-audio-last-error.txt");
            _ = Task.Run(async () =>
            {
                try { await File.WriteAllTextAsync(path, report); }
                catch (Exception exception) { System.Diagnostics.Debug.WriteLine(exception); }
            });
        }
        catch (Exception exception) { System.Diagnostics.Debug.WriteLine(exception); }
    }
}