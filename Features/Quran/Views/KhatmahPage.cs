using AlMithaq.Core.Abstractions;
using AlMithaq.Core.Logic;
using AlMithaq.Features.Quran.Services;
using AlMithaq.Features.Quran.Views;
using AlMithaq.Shared.Controls;
using System.Globalization;
namespace AlMithaq.Pages;

public sealed class KhatmahPage : ContentPage
{
    private readonly IAppNavigator _navigator;
    private readonly Label _intro = Note(""), _summary = Ui.Label("", 17, true), _range = Ui.Label("", 21, true);
    private readonly Label _assignmentSize = Note(""), _status = Note(""), _numbers = Ui.Label("", 14, true), _deadlineSummary = Note("");
    private readonly Label _preview = Ui.Label("", 14, true);
    private readonly Label _completionHint = Note("بعد القراءة، ارجع إلى هذه الصفحة واضغط «أتممت ورد اليوم» لتسجيل تقدمك.");
    private readonly ProgressBar _progress = new() { ProgressColor = Ui.Gold, HeightRequest = 6 };
    private readonly PageNumberDropdown _start = new();
    private readonly ChoicePicker _duration = new() { Title = "المدة التي تناسبك", ItemsSource = new[] { "خلال 30 يومًا", "خلال 60 يومًا", "خلال 90 يومًا", "أختار تاريخ الإتمام" }, SelectedIndex = 0 };
    private readonly DatePicker _target = new() { Date = DateTime.Today.AddDays(29), MinimumDate = DateTime.Today, MaximumDate = DateTime.Today.AddYears(10), Format = "dd / MM / yyyy", FontFamily = "Almarai-Regular", FontSize = 14 };
    private readonly DatePicker _extend = new() { MinimumDate = DateTime.Today, MaximumDate = DateTime.Today.AddYears(10), Format = "dd / MM / yyyy", FontFamily = "Almarai-Regular", FontSize = 14 };
    private readonly Switch _link = new();
    private readonly VerticalStackLayout _customTarget, _options, _deadlineEditor;
    private readonly Border _setupCard, _readingCard, _progressCard, _settingsCard;
    private readonly ScrollView _scroll = new();
    private readonly Button _open, _done, _create, _cancelSetup, _more, _restart, _fixDeadline;
    private bool _rendering, _editing;
    private static DateOnly Today => DateOnly.FromDateTime(DateTime.Today);
    private static string DateText(DateOnly date) => date.ToString("d MMMM yyyy", CultureInfo.GetCultureInfo("ar-EG"));
    private static Label Note(string text)
    {
        var label = Ui.Label(text, 12); Ui.ThemeProperty(label, Label.TextColorProperty, "AppMuted"); return label;
    }
    public KhatmahPage(IAppNavigator navigator)
    {
        _navigator = navigator; Ui.Page(this, "خطة الختمة");
        _editing = KhatmahStore.Load() is null;
        _start.OwnerPage = this; _duration.OwnerPage = this; _start.SelectedPage = 1;
        foreach (var picker in new[] { _target, _extend }) Ui.ThemeProperty(picker, DatePicker.TextColorProperty, "AppInk");

        var help = Ui.Icon("\uf059", "كيفية استخدام الختمة", () => PopupSheet.AlertAsync(this, "كيف أستخدم الختمة؟",
            "١. اختر صفحة البداية والمدة، ثم اضغط «ابدأ خطة الختمة».\n\n٢. افتح «ابدأ قراءة ورد اليوم» واقرأ من صفحة البداية إلى صفحة النهاية المعروضتين.\n\n٣. ارجع واضغط «أتممت ورد اليوم» بعد القراءة. يظهر وردك التالي غدًا.\n\nإذا فاتك يوم، نعيد توزيع الصفحات المتبقية على المدة؛ لا نتخطّى صفحات من الختمة.", "فهمت"));
        help.WidthRequest = help.MinimumWidthRequest = help.HeightRequest = help.MinimumHeightRequest = 40;
        var title = Ui.Label("ختمتك، خطوة كل يوم", 19, true); title.VerticalOptions = LayoutOptions.Center;
        var header = new Grid { ColumnDefinitions = { new(GridLength.Star), new(40) }, ColumnSpacing = 8 };
        header.Add(title); header.Add(help, 1);

        _customTarget = Ui.Stack(Ui.Label("موعد إتمام الختمة", 13, true), _target); _customTarget.Spacing = 5;
        var estimate = Ui.Card(_preview); estimate.Padding = 12; estimate.Margin = 0;
        Ui.ThemeProperty(estimate, Border.BackgroundColorProperty, "AppSoft");
        _create = Ui.AsyncButton("ابدأ خطة الختمة", CreateAsync);
        _cancelSetup = Ui.Button("العودة إلى خطتي الحالية", () => { _editing = false; Render(); ScrollToTop(); }, true);
        var setup = Ui.Stack(Ui.Label("اختر خطة تناسب وقتك", 16, true),
            Ui.Label("١. من أي صفحة ستبدأ؟", 14, true), _start,
            Note("ابدأ من أول المصحف أو من الصفحة التي وصلت إليها."),
            Ui.Label("٢. متى تريد إتمام الختمة؟", 14, true), _duration, _customTarget,
            estimate, _create, _cancelSetup);
        setup.Spacing = 8; _setupCard = Ui.Card(setup);

        _open = Ui.AsyncButton("ابدأ قراءة ورد اليوم", OpenAsync);
        _done = Ui.AsyncButton("أتممت ورد اليوم", CompleteAsync, true);
        var assignment = Ui.Stack(_summary, _range, _assignmentSize, _open, _completionHint, _done, _status);
        assignment.Spacing = 9; _readingCard = Ui.Card(assignment);
        _fixDeadline = Ui.AsyncButton("تعديل موعد الإتمام", () => { ShowDeadlineEditor(); return Task.CompletedTask; }, true);
        var progress = Ui.Stack(Ui.Label("تقدم ختمتك", 15, true), _numbers, _progress, _deadlineSummary, _fixDeadline);
        progress.Spacing = 8; _progressCard = Ui.Card(progress);
        _restart = Ui.Button("ابدأ ختمة جديدة", ShowEditor);

        _deadlineEditor = Ui.Stack(Ui.Label("اختر موعد الإتمام الجديد", 13, true), _extend,
            Note("يتغير الموعد وتوزيع الورد فقط، ويبقى ما قرأته محفوظًا."),
            Ui.Button("حفظ الموعد الجديد", () =>
            {
                if (KhatmahStore.Load() is not { } plan) return;
                KhatmahStore.Save(plan with { TargetDate = DateOnly.FromDateTime(_extend.Date ?? DateTime.Today) });
                _deadlineEditor!.IsVisible = false; Render();
            }));
        _deadlineEditor.Spacing = 7; _deadlineEditor.IsVisible = false;
        var linkRow = new Grid { ColumnDefinitions = { new(GridLength.Star), new(GridLength.Auto) }, ColumnSpacing = 8 };
        var linkLabel = Ui.Label("عرض ورد الختمة في بطاقة «وردي اليوم»", 13, true); linkLabel.VerticalOptions = LayoutOptions.Center;
        linkRow.Add(linkLabel); linkRow.Add(_link, 1); _link.VerticalOptions = LayoutOptions.Center;
        SemanticProperties.SetDescription(_link, "عرض ورد الختمة في بطاقة وردي اليوم");
        _link.Toggled += async (_, e) =>
        {
            if (_rendering || KhatmahStore.Load() is null) return;
            KhatmahStore.SetLinked(e.Value);
            if (e.Value && WirdReminders.Enabled) await WirdReminders.RequestPermissionAsync();
            Render();
        };
        _options = Ui.Stack(linkRow,
            Note("عند التفعيل، يظهر ورد هذه الخطة في الرئيسية وتتبعه تذكيرات الورد. عند إيقاف الربط، يعود وردك المستقل."),
            Ui.AsyncButton("تعديل الموعد مع الاحتفاظ بتقدمي", () => { ShowDeadlineEditor(); return Task.CompletedTask; }, true),
            _deadlineEditor, Ui.Button("بدء خطة جديدة بدل الحالية", ShowEditor, true));
        _options.Spacing = 10; _options.IsVisible = false;
        _more = Ui.Button("إعدادات الخطة ﹀", () => { _options.IsVisible = !_options.IsVisible; Render(); }, true);
        _settingsCard = Ui.Card(Ui.Stack(_more, _options));

        var body = Ui.Stack(header, _intro, _readingCard, _progressCard, _restart, _settingsCard, _setupCard);
        body.Padding = new Thickness(16, 12, 16, 24); body.Spacing = 8;
        _scroll.Content = body;
        var host = new Grid { ClassId = "choice-host" }; host.Add(_scroll); Content = host;
        _start.SelectedPageChanged += (_, _) => RefreshPreview();
        _duration.SelectedIndexChanged += (_, _) => RefreshPreview();
        _target.DateSelected += (_, _) => RefreshPreview();
        Render();
    }
    protected override void OnAppearing()
    {
        base.OnAppearing();
        _target.MinimumDate = _extend.MinimumDate = DateTime.Today;
        Render();
    }
    protected override bool OnBackButtonPressed()
    {
        if (PopupSheet.Dismiss(this)) return true;
        if (_editing && KhatmahStore.Load() is not null) { _editing = false; Render(); ScrollToTop(); return true; }
        return base.OnBackButtonPressed();
    }
    private void Render()
    {
        var plan = KhatmahStore.Load(); var range = plan?.Assignment(Today);
        var hasPlan = plan is not null; if (!hasPlan) _editing = true;
        _rendering = true; _link.IsToggled = KhatmahStore.Linked; _rendering = false;
        _intro.IsVisible = _editing;
        _intro.Text = _editing ? "اختر البداية والمدة؛ سنقسم الصفحات المتبقية على أيامك." : "اقرأ ورد اليوم، ثم أكّد إتمامه هنا ليُحفظ تقدمك.";
        _setupCard.IsVisible = _editing;
        _readingCard.IsVisible = _progressCard.IsVisible = _settingsCard.IsVisible = hasPlan && !_editing;
        _cancelSetup.IsVisible = hasPlan;
        _create.Text = hasPlan ? "اعتماد الخطة الجديدة" : "ابدأ خطة الختمة";
        _restart.IsVisible = plan?.IsFinished == true && !_editing;
        _more.Text = _options.IsVisible ? "إخفاء إعدادات الخطة ﹂" : "إعدادات الخطة ﹀";
        _summary.Text = plan?.IsFinished == true ? "الحمد لله، أتممت الختمة" : range?.Completed == true ? "أحسنت، أتممت ورد اليوم" : "وردك اليوم";
        _range.Text = range is null ? "" : $"من الصفحة {range.StartPage} إلى {range.EndPage}";
        _range.IsVisible = _assignmentSize.IsVisible = range is not null;
        _assignmentSize.Text = range is null ? "" : $"عدد صفحات الورد: {range.Pages}";
        _open.IsVisible = _open.IsEnabled = range is not null;
        _open.Text = range?.Completed == true ? "مراجعة ورد اليوم" : "ابدأ قراءة ورد اليوم";
        _done.IsVisible = _done.IsEnabled = range is { Completed: false };
        _completionHint.IsVisible = range is { Completed: false };
        _status.Text = plan?.IsFinished == true ? "بارك الله في استمرارك. يمكنك بدء ختمة جديدة متى شئت."
            : range?.Completed == true ? "✓ تم تسجيل الإتمام. وردك القادم متاح غدًا."
            : plan is not null && plan.TargetDate < Today ? "انتهى الموعد المحدد. يمكنك تمديده أدناه دون فقد تقدمك."
            : "تقدمك محفوظ على هذا الجهاز.";
        _progress.Progress = plan?.Progress ?? 0;
        _numbers.Text = plan is null ? "" : $"قرأت {plan.ReadPages} من {605 - plan.StartPage} صفحة · {plan.Progress:P0}";
        _deadlineSummary.Text = plan is null ? "" : $"المتبقي: {plan.RemainingPages} صفحة\nموعد الإتمام: {DateText(plan.TargetDate)}";
        _fixDeadline.IsVisible = plan is { IsFinished: false } && plan.TargetDate < Today;
        RefreshPreview();
    }
    private void RefreshPreview()
    {
        var custom = _duration.SelectedIndex == 3; _customTarget.IsVisible = custom;
        if (!custom)
        {
            var days = new[] { 30, 60, 90 }[Math.Clamp(_duration.SelectedIndex, 0, 2)];
            var date = DateTime.Today.AddDays(days - 1);
            if (_target.Date != date) _target.Date = date;
        }
        var target = DateOnly.FromDateTime(_target.Date ?? DateTime.Today);
        _create.IsEnabled = target >= Today;
        if (target < Today) { _preview.Text = "اختر موعد إتمام من اليوم فما بعد."; return; }
        var draft = new KhatmahPlan(_start.SelectedPage, _start.SelectedPage, Today, target);
        var pages = draft.Assignment(Today)!.Pages;
        var daysCount = target.DayNumber - Today.DayNumber + 1;
        _preview.Text = $"وردك نحو {pages} صفحة يوميًا\nالإتمام في {DateText(target)} · {daysCount} يومًا من اليوم";
    }
    private void ShowEditor()
    {
        _start.SelectedPage = 1; _duration.SelectedIndex = 0;
        _editing = true; _options.IsVisible = _deadlineEditor.IsVisible = false; Render(); ScrollToTop();
    }
    private void ScrollToTop() => Dispatcher.Dispatch(async () => await _scroll.ScrollToAsync(0, 0, true));
    private void ShowDeadlineEditor()
    {
        if (KhatmahStore.Load() is not { } plan) return;
        var minimum = plan.StartedOn > Today ? plan.StartedOn : Today;
        _extend.MinimumDate = minimum.ToDateTime(TimeOnly.MinValue);
        _extend.Date = (plan.TargetDate < minimum ? minimum : plan.TargetDate).ToDateTime(TimeOnly.MinValue);
        _options.IsVisible = _deadlineEditor.IsVisible = true; Render();
        Dispatcher.DispatchDelayed(TimeSpan.FromMilliseconds(80), async () =>
        {
            if (_scroll.Handler is not null && _deadlineEditor.IsVisible)
                await _scroll.ScrollToAsync(_deadlineEditor, ScrollToPosition.MakeVisible, true);
        });
    }
    private async Task CreateAsync()
    {
        var start = _start.SelectedPage; var target = DateOnly.FromDateTime(_target.Date ?? DateTime.Today);
        if (target < Today) { await PopupSheet.AlertAsync(this, "موعد الإتمام", "اختر موعدًا من اليوم فما بعد.", "حسنًا"); return; }
        if (KhatmahStore.Load() is not null && !await PopupSheet.AlertAsync(this, "بدء ختمة جديدة؟",
            "ستُستبدل خطة الختمة الحالية ويبدأ تقدم الخطة الجديدة من الصفر. تبقى سجلات إنجازاتك السابقة محفوظة.", "ابدأ الخطة الجديدة", "رجوع")) return;
        var linked = _link.IsToggled;
        KhatmahStore.Save(new(start, start, Today, target)); KhatmahStore.SetLinked(linked);
        if (linked && WirdReminders.Enabled) await WirdReminders.RequestPermissionAsync();
        _editing = false; _options.IsVisible = _deadlineEditor.IsVisible = false; Render(); ScrollToTop();
    }
    private async Task OpenAsync()
    {
        if (KhatmahStore.Load()?.Assignment(Today) is not { } range) return;
        Preferences.Set("quran.wird-page.request", range.StartPage); await _navigator.GoToAsync("quran");
    }
    private async Task CompleteAsync()
    {
        if (KhatmahStore.Load()?.Assignment(Today) is not { Completed: false } range) return;
        if (!await PopupSheet.AlertAsync(this, "تسجيل إتمام ورد اليوم", $"هل أتممت قراءة الصفحات {range.StartPage} إلى {range.EndPage}؟", "نعم، أتممت القراءة", "لم أنتهِ بعد")) return;
        var celebrate = KhatmahStore.Linked ? DailyWirdStore.Complete() : KhatmahStore.CompleteToday(); Render();
        if (celebrate) await WirdCelebration.ShowAsync(this);
    }
}
