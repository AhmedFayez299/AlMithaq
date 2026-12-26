using AlMithaq.Core.Models;
using System.Net.Http.Json;
using AlMithaq.Core.Logic;

namespace AlMithaq.Features.Quran.Services;

public sealed partial class QuranMediaService(HttpClient client)
{
    public static readonly Reciter[] Reciters = new Reciter[]
    {
        new("ar.abdulbasitmurattal", "عبد الباسط عبد الصمد المرتل"),
        new("ar.abdullahbasfar", "عبد الله بصفر"),
        new("ar.abdurrahmaansudais", "عبدالرحمن السديس"),
        new("ar.abdulsamad", "عبدالباسط عبدالصمد"),
        new("ar.shaatree", "أبو بكر الشاطري"),
        new("ar.ahmedajamy", "أحمد بن علي العجمي", "Ahmed_ibn_Ali_al-Ajamy_128kbps_ketaballah.net"),
        new("ar.alafasy", "مشاري العفاسي"),
        new("ar.hanirifai", "هاني الرفاعي"),
        new("ar.husary", "محمود خليل الحصري (المرتل)"),
        new("ar.husarymujawwad", "محمود خليل الحصري (المجود)"),
        new("ar.hudhaify", "علي بن عبدالرحمن الحذيفي"),
        new("ar.mahermuaiqly", "ماهر المعيقلي"),
        new("ar.minshawi", "محمد صديق المنشاوي"),
        new("ar.minshawimujawwad", "محمد صديق المنشاوي (المجود)"),
        new("ar.muhammadayyoub", "محمد أيوب"),
        new("ar.muhammadjibreel", "محمد جبريل"),
        new("ar.saoodshuraym", "سعود الشريم"),
        new("ar.aymanswoaid", "أيمن سويد"),
        new("ea.16", "سعد الغامدي", "Ghamadi_40kbps"),
        new("ea.35", "محمد الطبلاوي", "Mohammad_al_Tablaway_64kbps"),
        new("ea.51", "صلاح بوخاطر", "Salaah_AbdulRahman_Bukhatir_128kbps"),
        new("ea.52", "عبد المحسن القاسم", "Muhsin_Al_Qasim_192kbps"),
        new("ea.53", "عبد الله عواد الجهني", "Abdullaah_3awwaad_Al-Juhaynee_128kbps"),
        new("ea.54", "صلاح البدير", "Salah_Al_Budair_128kbps"),
        new("ea.55", "عبد الله المطرود", "Abdullah_Matroud_128kbps"),
        new("ea.56", "أحمد نعينع", "Ahmed_Neana_128kbps"),
        new("ea.57", "محمد عبد الكريم", "Muhammad_AbdulKareem_128kbps"),
        new("ea.58", "خليفة الطنيجي", "khalefa_al_tunaiji_64kbps"),
        new("ea.59", "محمود علي البنا", "mahmoud_ali_al_banna_32kbps"),
        new("ea.65", "محمود خليل الحصري (المعلم)", "Husary_Muallim_128kbps"),
        new("ea.66", "خالد القحطاني", "Khaalid_Abdullaah_al-Qahtaanee_192kbps"),
        new("ea.67", "ياسر الدوسري", "Yasser_Ad-Dussary_128kbps"),
        new("ea.68", "ناصر القطامي", "Nasser_Alqatami_128kbps"),
        new("ea.69", "علي حجاج السويسي", "Ali_Hajjaj_AlSuesy_128kbps"),
        new("ea.70", "سهل ياسين", "Sahl_Yassin_128kbps"),
        new("ea.73", "عزيز عليلي", "aziz_alili_128kbps"),
        new("ea.74", "ياسر سلامة", "Yaser_Salamah_128kbps"),
        new("ea.75", "أكرم العلاقمي", "Akram_AlAlaqimy_128kbps"),
        new("ea.76", "علي جابر", "Ali_Jaber_64kbps"),
        new("ea.ibrahim-akhdar", "إبراهيم الأخضر", "Ibrahim_Akhdar_32kbps"),
        new("ea.77", "فارس عباد", "Fares_Abbad_64kbps"),
        new("mp3quran.253", "إسلام صبحي", ChapterOnly: true),
        new("mp3quran.259", "أحمد النفيس", ChapterOnly: true),
        new("mp3quran.12", "إدريس أبكر", ChapterOnly: true),
        new("mp3quran.13", "الزين محمد أحمد", ChapterOnly: true),
        new("mp3quran.217", "بندر بليلة", ChapterOnly: true),
        new("mp3quran.17", "توفيق الصايغ", ChapterOnly: true),
        new("mp3quran.159", "خالد المهنا", ChapterOnly: true),
        new("mp3quran.258", "عبد الرشيد صوفي", ChapterOnly: true),
        new("mp3quran.56", "عبد العزيز الزهراني", ChapterOnly: true),
        new("mp3quran.225", "عبد الرحمن العوسي", ChapterOnly: true),
        new("mp3quran.70", "عبد الهادي كناكرى", ChapterOnly: true),
        new("mp3quran.198", "محمد رشاد الشريف", ChapterOnly: true),
        new("mp3quran.219", "وديع اليمني", ChapterOnly: true),
        new("mp3quran.254", "بدر التركي", ChapterOnly: true),
        new("mp3quran.302", "عبد الرحمن الشحات", ChapterOnly: true),
        new("mp3quran.107", "محمد اللحيدان", ChapterOnly: true),
        new("mp3quran.125", "مصطفى إسماعيل", ChapterOnly: true),
        new("mp3quran.87", "نبيل الرفاعي", ChapterOnly: true),
        new("mp3quran.138", "نورين محمد صديق (الدوري عن أبي عمرو)", ChapterOnly: true),
        new("archive.abdulrahman-mosad", "عبد الرحمن مسعد", ChapterOnly: true),
        new("archive.hadi-toure", "محمد الهادي توري", ChapterOnly: true),
        new("archive.asmari", "عبد الله الأسمري (المختصر الصوتي · تفسير)", ChapterOnly: true),
        new("qa.husary-radio", "محمود خليل الحصري (تسجيل الإذاعة)", ChapterOnly: true),
    }.OrderBy(r => r.Name, StringComparer.Create(System.Globalization.CultureInfo.GetCultureInfo("ar"), false)).ToArray();
    private readonly SemaphoreSlim _cacheLock = new(1, 1);
    public async Task DownloadAsync(string reciter, IReadOnlyList<QuranVerse> verses, IProgress<double> progress, CancellationToken ct)
    {
        var connected = await GetConnectedAsync(reciter, verses, ct);
        if (connected is null) throw new InvalidDataException("تسجيل السورة الكامل غير متاح لهذا القارئ.");
        await DownloadConnectedAsync(reciter, connected, progress, ct);
    }
    public Task<string> GetTafsirAsync(QuranVerse verse, CancellationToken ct) => BackgroundWork.Run(() => GetTafsirCoreAsync(verse, ct), ct);
    private async Task<string> GetTafsirCoreAsync(QuranVerse verse, CancellationToken ct)
    {
        var path = Path.Combine(FileSystem.AppDataDirectory, "tafsir", $"{verse.Number}.txt");
        if (File.Exists(path)) return await File.ReadAllTextAsync(path, ct);
        using var response = await client.GetAsync($"https://api.alquran.cloud/v1/ayah/{verse.Surah}:{verse.Ayah}/ar.muyassar", ct);
        response.EnsureSuccessStatusCode();
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync(ct));
        var data = json.RootElement.GetProperty("data");
        if (data.GetProperty("number").GetInt32() != verse.Number) throw new InvalidDataException("مرجع التفسير لا يطابق الآية.");
        var text = data.GetProperty("text").GetString();
        if (string.IsNullOrWhiteSpace(text)) throw new InvalidDataException("التفسير غير متاح.");
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        var temporaryPath = path + "." + Guid.NewGuid().ToString("N") + ".part";
        try
        {
            await File.WriteAllTextAsync(temporaryPath, text, ct);
            ct.ThrowIfCancellationRequested();
            File.Move(temporaryPath, path, true);
        }
        finally { if (File.Exists(temporaryPath)) File.Delete(temporaryPath); }
        return text;
    }
    public long AudioBytes() => Directory.Exists(Path.Combine(FileSystem.AppDataDirectory, "audio"))
        ? Directory.EnumerateFiles(Path.Combine(FileSystem.AppDataDirectory, "audio"), "*.mp3", SearchOption.AllDirectories).Sum(p => new FileInfo(p).Length) : 0;
    public async Task DeleteDownloadsAsync(IReadOnlyList<string> paths)
    {
        var root = Path.GetFullPath(Path.Combine(FileSystem.AppDataDirectory, "audio")) + Path.DirectorySeparatorChar;
        await _cacheLock.WaitAsync();
        try
        {
            foreach (var path in paths)
            {
                var full = Path.GetFullPath(path);
                if (!full.StartsWith(root, StringComparison.Ordinal) || !full.EndsWith(".mp3", StringComparison.OrdinalIgnoreCase)) throw new InvalidOperationException("ملف غير صالح.");
                if (File.Exists(full)) File.Delete(full);
            }
        }
        finally { _cacheLock.Release(); }
    }
    public async Task ClearAudioAsync()
    {
        await _cacheLock.WaitAsync();
        try
        {
            var path = Path.Combine(FileSystem.AppDataDirectory, "audio");
            if (Directory.Exists(path)) Directory.Delete(path, true);
        }
        finally { _cacheLock.Release(); }
    }
}
