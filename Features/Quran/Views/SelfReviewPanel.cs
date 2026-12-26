using AlMithaq.Core.Logic;
using AlMithaq.Core.Models;
using AlMithaq.Shared.Controls;
using AlMithaq.Features.Quran.Services;

namespace AlMithaq.Pages;

internal sealed class SelfReviewPanel : ContentView, IDisposable
{
    private readonly ContentPage _owner;
    private readonly QuranChapter _chapter;
    private readonly MemorizationPlan _plan;
    private readonly SelfReviewAudio _audio = new();
    private readonly Label _state = HifzDesign.Text("سجّل تسميعك، ثم قارِن بالاستماع", 11), _clock = HifzDesign.Text("00:00", 12, true);
    private readonly Button _record, _mine, _reciter, _save, _library, _delete, _reader, _repeat;
    private readonly ProgressBar _input = new() { HeightRequest = 4, ProgressColor = Ui.Gold, IsVisible = false };
    private int _repeats = 1;
    private readonly IDispatcherTimer _timer;
    private readonly Action _hideVerses;
    private Window? _window;
    private bool _busy, _disposed, _permissionPending, _choosingReader;
    private string _reciterId = Preferences.Get("self-review.reciter.id", Preferences.Get("reader.reciter.id", "ar.husary"));
    private CancellationTokenSource? _request;
    private string Root => Path.Combine(FileSystem.AppDataDirectory, "self-review", _plan.Id);
    public SelfReviewPanel(ContentPage owner, QuranChapter chapter, MemorizationPlan plan, Action hideVerses)
    {
        _owner = owner; _chapter = chapter; _plan = plan; _hideVerses = hideVerses;
        _clock.FlowDirection = FlowDirection.LeftToRight; _clock.HorizontalTextAlignment = TextAlignment.Start; _clock.TextColor = Ui.Gold;
        var heading = new Grid { ColumnDefinitions = { new(GridLength.Star), new(GridLength.Auto) } }; heading.Add(HifzDesign.Text("سجّل وراجع", 13, true)); heading.Add(_clock, 1);
        _record = ActionButton("● سجّل صوتك", RecordAsync);
        _mine = ActionButton("▷ صوتي", () => PlayAsync(false), true);
        _reciter = ActionButton("▷ القارئ", () => PlayAsync(true), true);
        _save = ActionIcon("\uf0c7", "حفظ التسجيل على الجهاز", SaveAsync);
        _library = ActionIcon("\uf07c", "تسجيلاتي المحفوظة لهذا المقطع", LibraryAsync);
        _delete = ActionIcon("\uf2ed", "حذف التسجيل المؤقت", DeleteAsync);
        _reader = ActionButton("", ChooseReaderAsync, true); _reader.FontSize = 10; _reader.HeightRequest = _reader.MinimumHeightRequest = 36;
        _repeat = ActionButton("×1", RepeatAsync, true); _repeat.FontSize = 11; _repeat.Padding = 0; _repeat.HeightRequest = _repeat.MinimumHeightRequest = 36;
        SemanticProperties.SetDescription(_repeat, "عدد مرات تكرار تلاوة القارئ");
        var options = new Grid { ColumnSpacing = 2, ColumnDefinitions = { new(GridLength.Star), new(36), new(38), new(38), new(38) } };
        options.Add(_reader); options.Add(_repeat, 1); options.Add(_save, 2); options.Add(_library, 3); options.Add(_delete, 4);
        foreach (var button in new[] { _save, _library, _delete }) button.WidthRequest = button.HeightRequest = button.MinimumWidthRequest = button.MinimumHeightRequest = 36;
        SemanticProperties.SetDescription(_input, "مستوى الصوت الملتقط من الميكروفون");
        var content = Ui.Stack(heading, HifzDesign.Columns(_record, _reciter, _mine), _input, _state, options); content.Spacing = 3;
        var card = HifzDesign.Card(content); card.Padding = new Thickness(10, 7); Content = card;
        _audio.Changed += Refresh;
        _timer = Dispatcher.CreateTimer(); _timer.Interval = TimeSpan.FromSeconds(1); _timer.Tick += Tick;
        Loaded += (_, _) => { if (_window is not null) _window.Deactivated -= Deactivated; _window = owner.Window; if (_window is not null) _window.Deactivated += Deactivated; };
        Refresh();
    }
    private QuranMediaService Media => _owner.Handler!.MauiContext!.Services.GetRequiredService<QuranMediaService>();
    private Button ActionButton(string text, Func<Task> action, bool secondary = false)
    {
        var button = HifzDesign.Button(text, () => { }, secondary);
        button.Clicked += async (_, _) => { try { await action(); } catch (Exception ex) { System.Diagnostics.Debug.WriteLine(ex); await ErrorAsync("تعذّر إتمام العملية. أعد المحاولة."); } finally { Refresh(); } };
        return button;
    }
    private Button ActionIcon(string glyph, string description, Func<Task> action)
    {
        var button = ActionButton(glyph, action, true); button.FontFamily = "FontIconSolid"; button.FontSize = 17; button.Padding = 0; button.BorderWidth = 0; button.BackgroundColor = Colors.Transparent;
        SemanticProperties.SetDescription(button, description); ToolTipProperties.SetText(button, description); return button;
    }
    private void Refresh()
    {
        if (_disposed) return;
        _clock.Text = _audio.Elapsed.ToString(@"mm\:ss");
        _record.Text = _audio.IsRecording ? "■ إنهاء التسجيل" : _audio.RecordingPath is null ? "● سجّل صوتك" : "● محاولة جديدة";
        _mine.Text = _audio.Playing == "mine" ? "■ صوتي" : "▷ صوتي"; _reciter.Text = _audio.Playing == "reader" ? "■ القارئ" : "▷ القارئ";
        var hasRecording = _audio.RecordingPath is { } recording && File.Exists(recording);
        var hasSaved = Directory.Exists(Root) && Directory.EnumerateFiles(Root, "*.m4a").Any();
        _record.IsEnabled = !_busy; _mine.IsEnabled = !_busy && !_audio.IsRecording && hasRecording;
        _reciter.IsEnabled = !_busy && !_audio.IsRecording; _reader.IsEnabled = _repeat.IsEnabled = !_busy && !_audio.IsRecording;
        _save.IsEnabled = !_busy && !_audio.IsRecording && hasRecording && !_audio.Saved;
        _delete.IsEnabled = !_busy && !_audio.IsRecording && hasRecording;
        _library.IsEnabled = !_busy && !_audio.IsRecording && hasSaved;
        _input.IsVisible = _audio.IsRecording;
        _save.Text = _audio.Saved ? "\uf058" : "\uf0c7";
        SemanticProperties.SetDescription(_save, _audio.Saved ? "تم حفظ التسجيل على الجهاز" : "حفظ التسجيل على الجهاز");
        foreach (var button in new[] { _record, _mine, _reciter, _save, _delete, _library, _reader, _repeat }) button.Opacity = button.IsEnabled ? 1 : .4;
        _reader.Text = _choosingReader ? "جارٍ تجهيز القرّاء…" : "القارئ: " + (QuranMediaService.Reciters.FirstOrDefault(r => r.Id == _reciterId)?.Name ?? "اختر القارئ") + " ⌄";
        if (_audio.IsRecording) { _state.Text = "الميكروفون يعمل · اضغط إنهاء عند اكتمال تسميعك"; _state.TextColor = Color.FromArgb("#BA4146"); _timer.Start(); }
        else { _timer.Stop(); Ui.ThemeProperty(_state, Label.TextColorProperty, "AppMuted"); _state.Text = _audio.Loading ? "جارٍ تجهيز الصوت…" : _audio.Playing is not null ? (_audio.Playing == "reader" ? "تستمع للقارئ · المقطع المحدّد فقط" : "تستمع لتسجيلك · حدّد بنفسك ما يحتاج مراجعة") : _audio.Saved ? "محفوظ على جهازك · ستجده في تسجيلات هذا المقطع" : "تسجيل مؤقت · يُحذف عند الخروج ما لم تحفظه"; }
    }
    private void Tick(object? sender, EventArgs e)
    {
        _clock.Text = _audio.Elapsed.ToString(@"mm\:ss");
        _input.Progress = _audio.SampleInput();
        if (_audio.IsRecording) _state.Text = _audio.HasInput ? "الصوت يصل إلى الميكروفون · واصل تسميعك" : "لم تظهر إشارة صوت واضحة بعد · تكلّم قرب الميكروفون";
        if (_audio.Elapsed.TotalMinutes >= 15) { _audio.StopRecording(); Refresh(); _state.Text = "انتهى التسجيل بعد 15 دقيقة. يمكنك حفظه أو بدء محاولة أخرى."; }
    }
    private async Task RecordAsync()
    {
        if (_disposed || _busy) return;
        if (_audio.IsRecording)
        {
            var valid = _audio.StopRecording(); Refresh();
            if (!valid) _state.Text = "التسجيل قصير جدًا. سجّل ثانية واحدة على الأقل ثم أنهِه.";
            else if (!_audio.HasInput) await PopupSheet.AlertAsync(_owner, "لم يصل صوت واضح", "التسجيل منخفض جدًا وقد لا تسمعه. تحقق من تشغيل الميكروفون وقربه، ثم جرّب محاولة جديدة. عند استخدام المحاكي، فعّل ميكروفون الكمبيوتر في إعداداته.", "فهمت");
            return;
        }
        Stop(); _busy = true; Refresh();
        try
        {
            if (_audio.RecordingPath is not null && !_audio.Saved && !await PopupSheet.AlertAsync(_owner, "محاولة جديدة؟", "سيُحذف التسجيل المؤقت الحالي. احفظه أولًا إذا أردت الاحتفاظ به.", "ابدأ محاولة جديدة", "رجوع")) return;
            _permissionPending = true;
            var permission = await Permissions.RequestAsync<Permissions.Microphone>(); _permissionPending = false;
            if (_disposed) return;
            if (permission != PermissionStatus.Granted)
            {
                if (await PopupSheet.AlertAsync(_owner, "اسمح بتسجيل تسميعك", "نحتاج الميكروفون فقط عند ضغط «سجّل صوتك». لا نرفع تسجيلاتك إلى الإنترنت. يمكنك تفعيله من أذونات التطبيق.", "فتح الإعدادات", "لاحقًا")) AppInfo.ShowSettingsUI();
                return;
            }
            _hideVerses(); _audio.StartRecording();
        }
        catch (Exception ex) { System.Diagnostics.Debug.WriteLine(ex); await ErrorAsync("تعذّر بدء التسجيل. تحقق من إذن الميكروفون، وأغلق أي تطبيق يستخدمه ثم أعد المحاولة."); }
        finally { _permissionPending = false; _busy = false; Refresh(); }
    }
    private async Task PlayAsync(bool reader)
    {
        if (_disposed || _busy || _audio.IsRecording) return;
        var kind = reader ? "reader" : "mine";
        if (_audio.Playing == kind) { Stop(); return; }
        Stop(); _request = new(); var ct = _request.Token;
        try
        {
            if (!reader) { if (_audio.RecordingPath is { } path) await _audio.PlayAsync(path, kind); return; }
            _state.Text = "جارٍ تجهيز المقطع…";
            var connected = await Media.GetConnectedAsync(_reciterId, _chapter.Verses, ct); ct.ThrowIfCancellationRequested();
            if (_disposed) return;
            var fullChapter = _plan.StartAyah == 1 && _plan.EndAyah == _chapter.Verses.Count;
            if (connected is null) { await ErrorAsync(QuranMediaService.MissingChapterMessage(_reciterId, _chapter.Name)); return; }
            if (connected.Timings.Length == 0 && !fullChapter) { await ErrorAsync("اختر قارئًا تتوفر له توقيتات الآيات، للاستماع إلى مقطعك فقط."); return; }
            var source = Media.ChapterSource(_reciterId, connected);
            if (!Path.IsPathRooted(source) && Connectivity.Current.NetworkAccess != NetworkAccess.Internet) { await ErrorAsync("تلاوة هذا القارئ غير منزّلة. اتصل بالإنترنت أو اختر قارئًا منزّلًا."); return; }
            var start = _plan.StartAyah == 1 ? 0 : connected.Timings[_plan.StartAyah - 1].Start;
            long? end = connected.Timings.Length > 0 ? connected.Timings[_plan.EndAyah - 1].End : null;
            for (var i = 0; i < _repeats && !ct.IsCancellationRequested && !_disposed; i++)
            {
                await _audio.PlayAsync(source, kind, start, end);
#if ANDROID
                if (_audio.StoppedByFocus) break;
#endif
            }
        }
        catch (OperationCanceledException) { }
        catch (Exception ex) { System.Diagnostics.Debug.WriteLine(ex); await ErrorAsync("تعذّر تشغيل الصوت. تحقق من الاتصال، أو جرّب قارئًا آخر. تسجيلك لم يُحذف."); }
        finally { if (!_disposed) Refresh(); }
    }
    private void Stop() { _request?.Cancel(); _request?.Dispose(); _request = null; _audio.StopPlayback(); }
    private async Task ChooseReaderAsync()
    {
        if (_busy || _audio.IsRecording || _disposed) return;
        Stop(); _busy = _choosingReader = true; Refresh();
        try
        {
            var selected = await PracticeReciterPicker.ShowAsync(_owner, Media, _chapter, _plan.StartAyah, _plan.EndAyah, _reciterId);
            if (!_disposed && selected is not null) { _reciterId = selected; Preferences.Set("self-review.reciter.id", _reciterId); }
        }
        catch (Exception ex) { System.Diagnostics.Debug.WriteLine(ex); await ErrorAsync("تعذّر عرض القرّاء. أعد المحاولة."); }
        finally { _busy = _choosingReader = false; Refresh(); }
    }
    private Task SaveAsync()
    {
        try { if (_audio.RecordingPath is null || _audio.IsRecording || _audio.Saved) return Task.CompletedTask; _audio.Keep(Path.Combine(Root, DateTime.Now.ToString("yyyyMMdd-HHmmss") + "-" + Guid.NewGuid().ToString("N")[..6] + ".m4a")); }
        catch (Exception ex) { System.Diagnostics.Debug.WriteLine(ex); return ErrorAsync("لم نتمكّن من حفظ التسجيل. تحقق من مساحة الجهاز؛ تسجيلك المؤقت ما زال متاحًا."); }
        return Task.CompletedTask;
    }
    private async Task RepeatAsync()
    {
        var choice = await PopupSheet.ShowAsync(_owner, "تكرار المقطع بصوت القارئ", new[] { "مرة واحدة", "3 مرات", "5 مرات", "10 مرات" });
        if (choice is { } i) { Stop(); _repeats = new[] { 1, 3, 5, 10 }[i]; _repeat.Text = "×" + _repeats; }
    }
    public void Toggle() { if (!_audio.IsRecording) IsVisible = !IsVisible; }
    public void SetForStage(bool open)
    {
        if (!open) { Stop(); _audio.Suspend(); Refresh(); }
        IsVisible = open;
    }
    private async Task DeleteAsync()
    {
        if (_audio.RecordingPath is not { } path) return;
        if (await PopupSheet.AlertAsync(_owner, "حذف هذا التسجيل؟", _audio.Saved ? "يُحذف هذا التسجيل المحفوظ من جهازك. لا يتأثر تقدّم الحفظ." : "يُحذف تسجيلك المؤقت فقط. يمكنك تسجيل محاولة جديدة في أي وقت.", "حذف التسجيل", "احتفاظ")) { Stop(); _audio.Discard(); File.Delete(path); Refresh(); }
    }
    private async Task LibraryAsync()
    {
        Stop();
        var files = Directory.Exists(Root) ? Directory.GetFiles(Root, "*.m4a").OrderDescending().ToArray() : [];
        if (files.Length == 0) { await PopupSheet.AlertAsync(_owner, "تسجيلات هذا المقطع", "لم تحفظ تسجيلًا بعد. بعد إنهاء التسميع، اضغط رمز الحفظ للاحتفاظ بمحاولتك.", "فهمت"); return; }
        var options = files.Select(p => { var f = new FileInfo(p); return $"{f.LastWriteTime:dd / MM / yyyy · HH:mm}  ·  {f.Length / 1048576d:0.0} MB"; }).ToArray();
        var index = await PopupSheet.ShowAsync(_owner, "تسجيلاتي · هذا المقطع", options); if (index is not { } i || _disposed) return;
        var action = await PopupSheet.ChooseAsync(_owner, options[i], "استماع للتسجيل", "حذف التسجيل");
        if (_disposed) return;
        if (action == "استماع للتسجيل") { try { await _audio.PlayAsync(files[i], "saved"); } catch (Exception ex) { System.Diagnostics.Debug.WriteLine(ex); await ErrorAsync("تعذّر فتح التسجيل المحفوظ."); } }
        else if (action == "حذف التسجيل" && await PopupSheet.AlertAsync(_owner, "حذف التسجيل المحفوظ؟", "لا يمكن استعادة هذا التسجيل بعد حذفه. لا يتأثر مقطع الحفظ أو تقدّمك.", "حذف التسجيل", "رجوع"))
        { if (files[i] == _audio.RecordingPath) _audio.Discard(); File.Delete(files[i]); Refresh(); }
    }
    private Task ErrorAsync(string message) => _disposed ? Task.CompletedTask : PopupSheet.AlertAsync(_owner, "المراجعة الصوتية", message, "حسنًا");
    private void Deactivated(object? sender, EventArgs e) { if (!_permissionPending) { _audio.StopRecording();
#if !IOS
        if (_audio.Playing != "reader") Stop();
#endif
 Refresh(); } }
    public void Dispose()
    {
        if (_disposed) return; _disposed = true; if (_window is not null) _window.Deactivated -= Deactivated;
        _timer.Stop(); _timer.Tick -= Tick; Stop(); _audio.Dispose();
    }
}
