using System.IO.Compression;
using System.Text.Json;
using AlMithaq.Core.Models;

namespace AlMithaq.Features.Quran.Services;

public sealed record ChapterVerseTiming(int Ayah, long Start, long End);
public sealed record ConnectedRecitation(int Surah, string Url, long Bytes, ChapterVerseTiming[] Timings, string? Checksum = null);

public sealed partial class QuranMediaService
{
    private static readonly Lazy<Task<Dictionary<string, Dictionary<string, ConnectedRecitation>>>> Bundled = new(() => Task.Run(LoadBundledAsync));
    private static async Task<Dictionary<string, Dictionary<string, ConnectedRecitation>>> LoadBundledAsync()
    {
        await using var source = await FileSystem.OpenAppPackageFileAsync("connected-recordings.json.gz");
        await using var compressed = new GZipStream(source, CompressionMode.Decompress);
        return await JsonSerializer.DeserializeAsync<Dictionary<string, Dictionary<string, ConnectedRecitation>>>(compressed) ?? [];
    }
    public async Task PrepareRecordingsAsync() => _ = await Bundled.Value;
    public bool SupportsConnected(string reciter) => ConnectedRecitationCatalog.Readers.Contains(reciter);
    public int AvailableChapterCount(string reciter) => Bundled.IsValueCreated && Bundled.Value.IsCompletedSuccessfully
        && Bundled.Value.Result.TryGetValue(reciter, out var chapters) ? chapters.Count : 0;
    public static string ChapterCountText(int count) => count is >= 3 and <= 10 ? $"{count} سور" : $"{count} سورة";
    public bool HasChapterTimings(string reciter, int surah) => Bundled.IsValueCreated && Bundled.Value.IsCompletedSuccessfully
        && Bundled.Value.Result.TryGetValue(reciter, out var chapters)
        && chapters.TryGetValue(surah.ToString(System.Globalization.CultureInfo.InvariantCulture), out var audio) && audio.Timings.Length > 0;
    public bool HasChapterRecording(string reciter, int surah) => Bundled.IsValueCreated && Bundled.Value.IsCompletedSuccessfully
        && Bundled.Value.Result.TryGetValue(reciter, out var chapters)
        && chapters.ContainsKey(surah.ToString(System.Globalization.CultureInfo.InvariantCulture));
    public static string MissingChapterMessage(string reciter, string chapter)
    {
        var reader = Reciters.FirstOrDefault(r => r.Id == reciter)?.Name ?? "القارئ المحدد";
        return $"لا يتوفر للقارئ {reader} تسجيل {chapter} ضمن التسجيلات المتاحة. اختر قارئًا آخر لهذه السورة.";
    }
    private static string ChapterFolder(string reciter) => Path.Combine(FileSystem.AppDataDirectory, "audio", reciter, "chapters-v2");
    private static string ChapterAudioPath(string reciter, int surah) => Path.Combine(ChapterFolder(reciter), $"{surah}.mp3");
    public bool IsChapterDownloaded(string reciter, int surah)
    {
        // A legacy or replaced recording must not masquerade as the current whole-surah download.
        if (!Bundled.IsValueCreated || !Bundled.Value.IsCompletedSuccessfully) return false;
        return Bundled.Value.Result.TryGetValue(reciter, out var chapters) &&
            chapters.TryGetValue(surah.ToString(System.Globalization.CultureInfo.InvariantCulture), out var audio) &&
            MatchesDownloadedSource(reciter, audio);
    }
    private static bool MatchesDownloadedSource(string reciter, ConnectedRecitation audio)
    {
        var path = ChapterAudioPath(reciter, audio.Surah);
        try { return File.Exists(path) && File.Exists(path + ".source") && File.ReadAllText(path + ".source") == SourceIdentity(audio); }
        catch (IOException) { return false; }
    }

    public async Task<ConnectedRecitation?> GetConnectedAsync(string reciter, IReadOnlyList<QuranVerse> verses, CancellationToken ct)
    {
        if (verses.Count == 0) return null;
        var surah = verses[0].Surah;
        var bundled = await Bundled.Value.WaitAsync(ct);
        if (bundled.TryGetValue(reciter, out var chapters) &&
            chapters.TryGetValue(surah.ToString(System.Globalization.CultureInfo.InvariantCulture), out var chapter) &&
            ValidChapter(chapter, surah, verses.Count)) return chapter;
        return null;
    }

    private static bool ValidChapter(ConnectedRecitation audio, int surah, int count)
    {
        if (audio.Surah != surah || (audio.Timings.Length != count && audio.Timings.Length != 0) ||
            !Uri.TryCreate(audio.Url, UriKind.Absolute, out var url) || url.Scheme != "https") return false;
        long previous = -1;
        for (var i = 0; i < audio.Timings.Length; i++)
        {
            var verse = audio.Timings[i];
            if (verse.Ayah != i + 1 || verse.Start < 0 || verse.End < verse.Start || verse.Start < previous) return false;
            previous = verse.Start;
        }
        return true;
    }

    private static string SourceIdentity(ConnectedRecitation audio) => $"{audio.Url}|{audio.Bytes}|{audio.Checksum}" +
        (audio.Url.Contains("/mahmood_khaleel_al-husaree_iza3a/128kbps/", StringComparison.Ordinal) ? "|id3v1-clean" : "");

    public string ChapterSource(string reciter, ConnectedRecitation audio) =>
        MatchesDownloadedSource(reciter, audio) ? ChapterAudioPath(reciter, audio.Surah) : audio.Url;

    private static async Task RemoveRadioDescriptionTagAsync(string path, CancellationToken ct)
    {
        // This legacy recording appends a standard 128-byte description tag that
        // some decoders treat as an audio packet. Preserve every MPEG audio byte.
        await using var stream = new FileStream(path, FileMode.Open, FileAccess.ReadWrite, FileShare.None);
        if (stream.Length < 128) return;
        stream.Seek(-128, SeekOrigin.End);
        var tag = new byte[128];
        await stream.ReadExactlyAsync(tag, ct);
        if (tag[0] == (byte)'T' && tag[1] == (byte)'A' && tag[2] == (byte)'G' &&
            System.Text.Encoding.ASCII.GetString(tag, 33, 30).Contains("Husary", StringComparison.OrdinalIgnoreCase))
            stream.SetLength(stream.Length - 128);
    }

    private async Task DownloadConnectedAsync(string reciter, ConnectedRecitation audio, IProgress<double> progress, CancellationToken ct)
    {
        await _cacheLock.WaitAsync(ct);
        var path = ChapterAudioPath(reciter, audio.Surah);
        var temporary = path + ".part";
        try
        {
            if (MatchesDownloadedSource(reciter, audio)) { progress.Report(1); return; }
            Directory.CreateDirectory(ChapterFolder(reciter));
            using var request = new HttpRequestMessage(HttpMethod.Get, audio.Url);
            request.Headers.UserAgent.ParseAdd("AlMithaq/1.1");
            using var response = await client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, ct);
            response.EnsureSuccessStatusCode();
            if (response.Content.Headers.ContentType?.MediaType is not ("audio/mpeg" or "audio/mp3" or "application/octet-stream"))
                throw new InvalidDataException("استجابة التلاوة ليست ملفًا صوتيًا.");
            var expected = response.Content.Headers.ContentLength ?? (audio.Bytes > 0 ? audio.Bytes : (long?)null);
            var downloaded = 0L;
            using var checksum = System.Security.Cryptography.IncrementalHash.CreateHash(System.Security.Cryptography.HashAlgorithmName.MD5);
            await using (var input = await response.Content.ReadAsStreamAsync(ct))
            await using (var output = File.Create(temporary))
            {
                var buffer = new byte[81920];
                int read;
                while ((read = await input.ReadAsync(buffer, ct)) > 0)
                {
                    await output.WriteAsync(buffer.AsMemory(0, read), ct);
                    checksum.AppendData(buffer, 0, read);
                    downloaded += read;
                    if (expected > 0) progress.Report(Math.Min(.99, downloaded / (double)expected));
                }
            }
            if (downloaded < 100 || expected is > 0 && downloaded != expected)
                throw new InvalidDataException("تنزيل السورة غير مكتمل؛ أعد المحاولة.");
            if (audio.Checksum is not null && !Convert.ToHexString(checksum.GetHashAndReset()).Equals(audio.Checksum, StringComparison.OrdinalIgnoreCase))
                throw new InvalidDataException("ملف السورة لا يطابق بصمة المصدر؛ أعد التنزيل.");
            if (reciter == "qa.husary-radio") await RemoveRadioDescriptionTagAsync(temporary, ct);
            File.Delete(path + ".source");
            File.Move(temporary, path, true);
            await File.WriteAllTextAsync(path + ".source", SourceIdentity(audio), ct);
            progress.Report(1);
        }
        finally { File.Delete(temporary); _cacheLock.Release(); }
    }
}
