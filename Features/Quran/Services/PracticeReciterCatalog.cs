using AlMithaq.Core.Models;

namespace AlMithaq.Features.Quran.Services;

internal sealed record PracticeReciterOption(Reciter Reader, bool HasSource, bool HasTimings, bool CanPlayRange)
{
    public string Detail => !HasSource ? "تسجيل هذه السورة غير متاح لهذا القارئ" : CanPlayRange ? HasTimings ? "يدعم الاستماع إلى مقطعك المحدّد" : "متاح · مقطعك يشمل السورة كاملة" : "سورة كاملة فقط · توقيتات المقطع غير متاحة";
}

public sealed partial class QuranMediaService
{
    internal async Task<PracticeReciterOption[]> GetPracticeRecitersAsync(QuranChapter chapter, int first, int last, CancellationToken ct)
    {
        // Read the bundled catalogue once, off the UI thread. Never build the picker by
        // awaiting and validating one recording at a time on the UI thread.
        var catalogue = await Bundled.Value.WaitAsync(ct).ConfigureAwait(false);
        return await Task.Run(() => Reciters.Select(reader =>
        {
            ct.ThrowIfCancellationRequested();
            var audio = catalogue.TryGetValue(reader.Id, out var chapters) && chapters.TryGetValue(chapter.Number.ToString(System.Globalization.CultureInfo.InvariantCulture), out var entry)
                && ValidChapter(entry, chapter.Number, chapter.Verses.Count) ? entry : null;
            var timed = audio?.Timings.Length > 0;
            return new PracticeReciterOption(reader, audio is not null, timed, audio is not null && (timed || first == 1 && last == chapter.Verses.Count));
        }).ToArray(), ct).ConfigureAwait(false);
    }
}
