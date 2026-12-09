using AlMithaq.Core.Abstractions;
using AlMithaq.Core.Logic;
using AlMithaq.Core.Models;
using AlMithaq.Features.Quran.Services;
using AlMithaq.Shared.Controls;
using AlMithaq.Features.Quran.Views;
namespace AlMithaq.Pages;

public sealed class MemorizationPage : ContentPage
{
    private readonly IQuranRepository _repository;
    private readonly IAppNavigator _navigator;
    private QuranDocument? _document;
    private readonly ChoicePicker _chapter = new() { Title = "السورة" }, _from = new() { Title = "من آية" }, _to = new() { Title = "إلى آية" };
    private readonly Label _status = HifzDesign.Text("", 12), _total = HifzDesign.Text("0", 21, true), _due = HifzDesign.Text("0", 21, true), _mastered = HifzDesign.Text("0", 21, true);
    private readonly VerticalStackLayout _items = new() { Spacing = 6 }, _editor;
    private readonly List<Button> _filters = [];
    private int _filter;
    private bool _active, _loaded;
    private static DateOnly Today => DateOnly.FromDateTime(DateTime.Today);
    public MemorizationPage(IQuranRepository repository, IAppNavigator navigator)
    {
        _repository = repository; _navigator = navigator; Ui.Page(this, "الحفظ والمراجعة");
        _chapter.OwnerPage = _from.OwnerPage = _to.OwnerPage = this;
        var range = HifzDesign.Columns(HifzDesign.Field("من آية", _from), HifzDesign.Field("إلى آية", _to));
        _editor = Ui.Stack(HifzDesign.Field("السورة", _chapter), range, HifzDesign.Button("إضافة إلى خطتي", AddPlan)); _editor.Spacing = 6; _editor.IsVisible = false;
        var editorCard = HifzDesign.Card(_editor); editorCard.SetBinding(IsVisibleProperty, new Binding(nameof(IsVisible), source: _editor));
        var heading = new Grid { ColumnDefinitions = { new(GridLength.Star), new(36), new(GridLength.Auto) }, ColumnSpacing = 4 };
        heading.Add(Ui.Stack(HifzDesign.Text("رحلتك مع الحفظ", 19, true), HifzDesign.Text("مقاطع صغيرة، ومراجعة في موعدها", 12)));
        heading.Add(HifzDesign.Icon("\uf05a", "دليل الحفظ والمراجعة", () => PopupSheet.AlertAsync(this, "خطوتك نحو حفظ أثبت", "١. اختر مقطعًا وتدرّب عليه.\n٢. أخفِ الآيات واختبر نفسك، ويمكنك تسجيل تسميعك.\n٣. استمع للقارئ ثم لتسجيلك، وحدّد بنفسك ما يحتاج مراجعة.\n٤. سجّل تقييمك ليُحدّد موعد المراجعة التالية.\n\nلا يوجد تصحيح آلي. التسجيل مؤقت ويُحذف عند مغادرة الجلسة، إلا إذا اخترت حفظه على جهازك.", "فهمت")), 1);
        var add = HifzDesign.Button("إضافة مقطع +", () => _editor.IsVisible = !_editor.IsVisible);
        add.FontFamily = "Almarai-Regular"; add.FontSize = 12; add.Padding = new Thickness(8, 2); add.WidthRequest = 105;
        SemanticProperties.SetDescription(add, "إضافة مقطع جديد"); heading.Add(add, 2);
        var metrics = HifzDesign.Columns(Metric(_due, "للمراجعة اليوم"), Metric(_total, "مقاطعك"), Metric(_mastered, "قيّمتها بالإتقان"));
        var filters = HifzDesign.Columns();
        for (var i = 0; i < 3; i++)
        {
            var index = i; var b = HifzDesign.Button(new[] { "مراجعة اليوم", "كل مقاطعي", "مواضع التعثر" }[i], () => { _filter = index; Render(); }, true);
            _filters.Add(b); filters.ColumnDefinitions.Add(new(GridLength.Star)); filters.Add(b, i);
        }
        _chapter.SelectedIndexChanged += (_, _) => { if (_chapter.SelectedItem is QuranChapter c) { _from.ItemsSource = Enumerable.Range(1, c.Verses.Count).ToArray(); _from.SelectedIndex = -1; _from.SelectedIndex = 0; UpdateEnd(); } };
        _from.SelectedIndexChanged += (_, _) => UpdateEnd();
        Ui.ThemeProperty(_status, Label.TextColorProperty, "AppMuted");
        var body = Ui.Stack(heading, HifzDesign.Card(metrics), editorCard, _status, filters, _items); body.Spacing = 8; body.Margin = new Thickness(12, 10, 12, 20);
        var scroll = new ScrollView { Content = body }; scroll.SizeChanged += (_, _) => { if (scroll.Width > 24) body.WidthRequest = scroll.Width - 24; };
        var host = new Grid { ClassId = "choice-host" }; host.Add(scroll); Content = host;
    }
    private static View Metric(Label value, string caption)
    {
        value.HorizontalTextAlignment = TextAlignment.Center; var label = HifzDesign.Text(caption, 11); label.HorizontalTextAlignment = TextAlignment.Center;
        var stack = Ui.Stack(value, label); stack.Spacing = 2; return stack;
    }
    protected override async void OnAppearing()
    {
        base.OnAppearing(); _active = true;
        try { _document = await _repository.LoadAsync(); if (!_active) return; if (!_loaded) { _chapter.ItemsSource = _document.Chapters; _chapter.SelectedIndex = 0; _loaded = true; } Render(); }
        catch (Exception ex) { _status.Text = "تعذّر تحميل القرآن. أعد فتح الصفحة."; _status.IsVisible = true; System.Diagnostics.Debug.WriteLine(ex); }
    }
    protected override void OnDisappearing() { _active = false; base.OnDisappearing(); }
    protected override bool OnBackButtonPressed() => PopupSheet.Dismiss(this) || base.OnBackButtonPressed();
    private List<MemorizationPlan> Plans() => MemorizationStore.Load().Where(p => _document is not null && p.EndAyah <= _document.Chapters[p.Surah - 1].Verses.Count).ToList();
    private void UpdateEnd()
    {
        if (_chapter.SelectedItem is not QuranChapter c || _from.SelectedItem is not int first) return;
        var end = _to.SelectedItem is int last ? last : first + 4; _to.ItemsSource = Enumerable.Range(first, c.Verses.Count - first + 1).ToArray(); _to.SelectedIndex = -1; _to.SelectedIndex = Math.Clamp(end, first, c.Verses.Count) - first;
    }
    private void AddPlan()
    {
        if (_chapter.SelectedItem is not QuranChapter c || _from.SelectedItem is not int first || _to.SelectedItem is not int last) return;
        var plans = Plans();
        if (plans.Any(p => p.Surah == c.Number && p.StartAyah == first && p.EndAyah == last)) _status.Text = "هذا المقطع موجود في خطتك بالفعل.";
        else if (plans.Count >= 200) _status.Text = "وصلت إلى 200 مقطع. احذف مقطعًا غير مستخدم لإضافة آخر.";
        else { MemorizationStore.Save(new(Guid.NewGuid().ToString(), c.Number, first, last, Today, Today)); _editor.IsVisible = false; _filter = 0; _status.Text = "أُضيف المقطع إلى مراجعة اليوم."; }
        Render();
    }
    private void Render()
    {
        if (_document is null) return;
        var plans = Plans(); _total.Text = plans.Count.ToString(); _due.Text = plans.Count(p => p.IsDue(Today)).ToString(); _mastered.Text = plans.Count(p => p.Memorized).ToString();
        _status.IsVisible = !string.IsNullOrEmpty(_status.Text);
        for (var i = 0; i < _filters.Count; i++) Ui.StyleChoice(_filters[i], i == _filter);
        _items.Clear();
        foreach (var p in plans.Where(p => _filter == 1 || (_filter == 2 ? p.DifficultAyahs.Length > 0 : p.IsDue(Today))).OrderBy(p => p.NextReviewOn).ThenBy(p => p.Surah).ThenBy(p => p.StartAyah))
        {
            var heading = new Grid { ColumnDefinitions = { new(GridLength.Star), new(40) } };
            heading.Add(HifzDesign.Text(_document.Chapters[p.Surah - 1].Name, 16, true));
            heading.Add(HifzDesign.Icon("\uf142", "إدارة المقطع", () => ManageAsync(p)), 1);
            var lastRating = p.LastRating switch { ReviewRating.Easy => "متقن", ReviewRating.Good => "جيد", _ => "أحتاج تدريبًا" };
            var reference = HifzDesign.Text($"الآيات {p.StartAyah}–{p.EndAyah} · عدد الجلسات: {p.Sessions}" + (p.LastReviewedOn is not null ? $" · تقييمك: {lastRating}" : ""), 12);
            var state = HifzDesign.Text(p.LastReviewedOn is null ? "مقطع جديد · ابدأ التدريب" : p.IsDue(Today) ? "حان موعد مراجعتك" : $"المراجعة التالية {p.NextReviewOn:dd / MM / yyyy}", 12, true); state.TextColor = Ui.Gold;
            var actions = HifzDesign.Columns(HifzDesign.AsyncButton("تدرّب", () => OpenAsync(p, false)), HifzDesign.AsyncButton("اختبر نفسك", () => OpenAsync(p, true), true));
            var stack = Ui.Stack(heading, reference, state); stack.Spacing = 4;
            if (p.DifficultAyahs.Length > 0) stack.Add(HifzDesign.AsyncButton($"مراجعة مواضع التعثر ({p.DifficultAyahs.Length})", () => OpenAsync(p, false, true), true));
            stack.Add(actions); _items.Add(HifzDesign.Card(stack));
        }
        if (_items.Count == 0)
        {
            var text = plans.Count == 0 ? "ابدأ بمقطع يناسبك" : _filter == 2 ? "لم تحدّد آيات تحتاج مراجعة" : "لا توجد مراجعات مستحقة اليوم";
            var detail = plans.Count == 0 ? "اضغط + وحدّد السورة والآيات؛ يمكنك البدء بخمس آيات فقط." : _filter == 2 ? "داخل الجلسة، اضغط «تحتاج مراجعة» بجانب الآية التي تعثّرت فيها." : "يمكنك التدريب من «كل مقاطعي» أو العودة في موعد المراجعة التالية.";
            _items.Add(HifzDesign.Card(Ui.Stack(HifzDesign.Text(text, 15, true), HifzDesign.Text(detail, 12))));
        }
    }
    private async Task ManageAsync(MemorizationPlan p)
    {
        var action = await PopupSheet.ChooseAsync(this, "إدارة مقطع الحفظ", "إعادة بدء هذا المقطع", "حذف هذا المقطع"); if (action is null) return;
        if (!await PopupSheet.AlertAsync(this, action + "؟", action == "حذف هذا المقطع" ? "يُحذف هذا المقطع وتقدّمه من خطتك فقط. نص القرآن وباقي مقاطعك محفوظة." : "يُعاد تقدّم هذا المقطع ومواعيده إلى البداية، مع الاحتفاظ بالآيات التي حدّدتها للمراجعة.", "تأكيد", "إلغاء")) return;
        if (action == "حذف هذا المقطع") MemorizationStore.Remove(p.Id);
        else MemorizationStore.Save(new MemorizationPlan(p.Id, p.Surah, p.StartAyah, p.EndAyah, Today, Today).WithDifficultAyahs(p.DifficultAyahs)); Render();
    }
    private Task OpenAsync(MemorizationPlan plan, bool test, bool focused = false) => _document is null ? Task.CompletedTask : Navigation.PushModalAsync(new NavigationPage(new MemorizationSessionPage(plan, _document.Chapters[plan.Surah - 1], test, _navigator, focused)) { BarBackgroundColor = Ui.Green, BarTextColor = Colors.White });
}

internal sealed class MemorizationSessionPage : ContentPage
{
    internal Grid OverlayHost { get; private set; } = null!;
    private readonly MemorizationPlan _plan;
    private readonly IAppNavigator _navigator;
    private readonly List<PracticeVerseRow> _rows;
    private readonly CollectionView _list;
    private readonly List<Button> _stages = [], _ratings = [];
    private readonly Label _hint = HifzDesign.Text("", 12), _outcome = HifzDesign.Text("", 12);
    private readonly SessionTool _focus, _visibility, _audioTool;
    private readonly Button _advance;
    private readonly Grid _ratingPanel;
    private readonly SelfReviewPanel _selfReview;
    private int _stage;
    private bool _focused, _closing, _recorded, _ratingBusy, _changingVisibility;
    public MemorizationSessionPage(MemorizationPlan plan, QuranChapter chapter, bool test, IAppNavigator navigator, bool focused = false)
    {
        _plan = plan; _navigator = navigator; Ui.Page(this, "جلسة الحفظ والمراجعة"); NavigationPage.SetHasBackButton(this, false);
        _rows = chapter.Verses.Where(v => v.Ayah >= plan.StartAyah && v.Ayah <= plan.EndAyah).Select(v => new PracticeVerseRow(v, test, plan.DifficultAyahs.Contains(v.Ayah))).ToList();
        _focused = focused && _rows.Any(r => r.NeedsReview);
        var font = new Slider { Minimum = 18, Maximum = 32, Value = 22 };
        _list = new CollectionView { SelectionMode = SelectionMode.None, VerticalScrollBarVisibility = ScrollBarVisibility.Never };
        _list.ItemTemplate = new DataTemplate(() =>
        {
            var reference = HifzDesign.Text("", 12, true); reference.TextColor = Ui.Gold; reference.SetBinding(Label.TextProperty, nameof(PracticeVerseRow.Reference));
            var mark = HifzDesign.Button("", () => { }, true); mark.SetBinding(Button.TextProperty, nameof(PracticeVerseRow.MarkerText)); mark.HeightRequest = mark.MinimumHeightRequest = 36; mark.FontSize = 11; mark.Padding = new Thickness(8, 2);
            mark.SetBinding(SemanticProperties.DescriptionProperty, nameof(PracticeVerseRow.MarkerDescription));
            mark.Clicked += (_, _) => { if (mark.BindingContext is PracticeVerseRow row) { row.NeedsReview = !row.NeedsReview; MemorizationStore.SetDifficultAyahs(_plan.Id, _rows.Where(r => r.NeedsReview).Select(r => r.Ayah)); RefreshRows(); } };
            var selected = new DataTrigger(typeof(Button)) { Binding = new Binding(nameof(PracticeVerseRow.NeedsReview)), Value = true }; selected.Setters.Add(new Setter { Property = Button.BackgroundColorProperty, Value = Ui.Green }); selected.Setters.Add(new Setter { Property = Button.TextColorProperty, Value = Colors.White }); mark.Triggers.Add(selected);
            var rowHeading = new Grid { ColumnDefinitions = { new(GridLength.Star), new(GridLength.Auto) }, ColumnSpacing = 6 }; rowHeading.Add(reference); rowHeading.Add(mark, 1);
            // Keep the real verse in layout at all times: hiding must not collapse its card.
            var text = HifzDesign.Text("", 22); text.FontFamily = "AmiriQuran"; text.LineHeight = 1.25; text.Padding = new Thickness(0, 6);
            text.SetBinding(Label.TextProperty, nameof(PracticeVerseRow.VerseText)); text.SetBinding(Label.FontSizeProperty, new Binding(nameof(Slider.Value), source: font));
            var hidden = new DataTrigger(typeof(Label)) { Binding = new Binding(nameof(PracticeVerseRow.Hidden)), Value = true };
            hidden.Setters.Add(new Setter { Property = OpacityProperty, Value = 0d });
            hidden.Setters.Add(new Setter { Property = AutomationProperties.ExcludedWithChildrenProperty, Value = true }); text.Triggers.Add(hidden);
            var placeholder = HifzDesign.Text("المس لكشف الآية", 14); placeholder.HorizontalTextAlignment = TextAlignment.Center; placeholder.HorizontalOptions = LayoutOptions.Center; placeholder.VerticalOptions = LayoutOptions.Center;
            placeholder.SetBinding(IsVisibleProperty, nameof(PracticeVerseRow.Hidden));
            var verseArea = new Grid(); verseArea.Add(text); verseArea.Add(placeholder);
            var tap = new TapGestureRecognizer(); tap.Tapped += (_, _) => { if (verseArea.BindingContext is PracticeVerseRow row) row.Hidden = !row.Hidden; }; verseArea.GestureRecognizers.Add(tap);
            var stack = Ui.Stack(rowHeading, verseArea); stack.Spacing = 2; var card = HifzDesign.Card(stack); card.Margin = new Thickness(12, 3); return card;
        });
#if ANDROID
        AlMithaq.Platforms.Android.CollectionPinch.Attach(_list, scale => font.Value = Math.Clamp(font.Value * scale, font.Minimum, font.Maximum));
#endif
        var title = new Grid { ColumnDefinitions = { new(GridLength.Star), new(GridLength.Auto) }, ColumnSpacing = 8 };
        title.Add(HifzDesign.Text(chapter.Name, 14, true));
        var range = HifzDesign.Text($"الآيات {plan.StartAyah}–{plan.EndAyah}", 11); range.FontSize = 11; Ui.ThemeProperty(range, Label.TextColorProperty, "AppMuted"); title.Add(range, 1);
        var stageBar = HifzDesign.Columns(); stageBar.ColumnSpacing = 3;
        for (var i = 0; i < 3; i++)
        {
            var index = i; var b = HifzDesign.Button(new[] { "تدرّب", "اختبر", "التقييم" }[i], () => SetStage(index), true);
            b.HeightRequest = b.MinimumHeightRequest = 36; b.BorderWidth = 0; b.CornerRadius = 10; b.FontSize = 14; b.Padding = new Thickness(4, 0);
            SemanticProperties.SetDescription(b, new[] { "الخطوة الأولى: التدريب", "الخطوة الثانية: الاختبار", "الخطوة الثالثة: تقييم حفظك" }[i]);
            _stages.Add(b); stageBar.ColumnDefinitions.Add(new(GridLength.Star)); stageBar.Add(b, i);
        }
        var stagesHost = new Border { Content = stageBar, Padding = 3, StrokeThickness = 0, StrokeShape = new Microsoft.Maui.Controls.Shapes.RoundRectangle { CornerRadius = 14 } }; Ui.ThemeProperty(stagesHost, Border.BackgroundColorProperty, "AppSoft");
        _focus = new SessionTool(SessionToolKind.Focus, "مواضع التعثر", () => { if (!_rows.Any(r => r.NeedsReview)) { _hint.Text = "حدّد بنفسك الآية من زر «تحتاج مراجعة» بجانبها."; return; } _focused = !_focused; if (_stage == 2) SetStage(0); RefreshRows(); });
        _visibility = new SessionTool(SessionToolKind.Visibility, "كشف الآيات", () =>
        {
            var hide = _rows.Where(r => !_focused || r.NeedsReview).Any(r => !r.Hidden); _changingVisibility = true;
            foreach (var row in _rows.Where(r => !_focused || r.NeedsReview)) row.Hidden = hide;
            _changingVisibility = false; RefreshVisibility();
        });
        foreach (var row in _rows) row.PropertyChanged += (_, e) => { if (!_changingVisibility && e.PropertyName == nameof(PracticeVerseRow.Hidden)) RefreshVisibility(); };
        _selfReview = new SelfReviewPanel(this, chapter, plan, () =>
        {
            _changingVisibility = true; foreach (var row in _rows) row.Hidden = true; _changingVisibility = false; RefreshVisibility();
        }) { IsVisible = test };
        _audioTool = new SessionTool(SessionToolKind.Audio, "التسميع", () => _selfReview.Toggle());
        _audioTool.SetState("التسميع", _selfReview.IsVisible, "إظهار أو طي أدوات التسجيل والمراجعة الصوتية");
        _selfReview.PropertyChanged += (_, e) => { if (e.PropertyName == nameof(IsVisible)) _audioTool.SetState("التسميع", _selfReview.IsVisible, "إظهار أو طي أدوات التسجيل والمراجعة الصوتية"); };
        var tools = HifzDesign.Columns(_focus, _visibility, _audioTool); tools.ColumnSpacing = 3;
        var toolsHost = new Border { Content = tools, Padding = 3, StrokeThickness = .6, StrokeShape = new Microsoft.Maui.Controls.Shapes.RoundRectangle { CornerRadius = 13 } }; Ui.ThemeProperty(toolsHost, Border.StrokeProperty, "AppStrokeBrush");
        _hint.FontSize = 11; Ui.ThemeProperty(_hint, Label.TextColorProperty, "AppMuted");
        var header = Ui.Stack(title, stagesHost, toolsHost, _hint); header.Spacing = 6; header.Margin = new Thickness(12, 8, 12, 5);
        _ratingPanel = HifzDesign.Columns();
        for (var i = 0; i < 3; i++) { var rating = (ReviewRating)i; var b = HifzDesign.AsyncButton(new[] { "أحتاج تدريبًا", "جيد", "متقن" }[i], () => RateAsync(rating), true); _ratings.Add(b); _ratingPanel.ColumnDefinitions.Add(new(GridLength.Star)); _ratingPanel.Add(b, i); }
        _advance = HifzDesign.Button("", () => SetStage(_stage == 0 ? 1 : 2)); _advance.FontSize = 14;
        var footer = Ui.Stack(_selfReview, _outcome, _advance, _ratingPanel); footer.Spacing = 5; footer.Margin = new Thickness(12, 5, 12, 12);
        var layout = new Grid { ClassId = "choice-host", RowDefinitions = { new(GridLength.Auto), new(GridLength.Star), new(GridLength.Auto) } }; layout.Add(header); layout.Add(_list, 0, 1); layout.Add(footer, 0, 2); OverlayHost = layout; Content = layout;
        layout.SizeChanged += (_, _) => { if (layout.Width > 24) header.WidthRequest = footer.WidthRequest = layout.Width - 24; };
        SetStage(test ? 1 : 0);
    }
    private void SetStage(int stage)
    {
        var fullTestNeeded = stage == 2 && _focused;
        if (fullTestNeeded) { _focused = false; stage = 1; }
        _stage = stage;
        for (var i = 0; i < _stages.Count; i++)
        {
            if (i == stage) Ui.ThemeProperty(_stages[i], Button.BackgroundColorProperty, "AppChoiceFill"); else _stages[i].BackgroundColor = Colors.Transparent;
            Ui.ThemeProperty(_stages[i], Button.TextColorProperty, i == stage ? "AppChoiceInk" : "AppMuted");
        }
        _changingVisibility = true;
        if (stage < 2) foreach (var row in _rows) row.Hidden = stage == 1;
        _changingVisibility = false;
        _hint.Text = stage == 0 ? "المس الآية لإخفائها أو كشفها." : stage == 1 ? "سمّع من ذاكرتك؛ والمس الآية لكشفها." : "تقييم شخصي للمقطع كاملًا · بلا تصحيح آلي";
        if (fullTestNeeded) _hint.Text = "قبل التقييم، اختبر المقطع كاملًا؛ وليس مواضع التعثر فقط.";
        _ratingPanel.IsVisible = stage == 2; _outcome.IsVisible = stage == 2; _advance.IsVisible = stage != 2; _advance.Text = stage == 0 ? "اختبر حفظك ←" : "أنهيت الاختبار · قيّم حفظك";
        _selfReview.SetForStage(stage == 1);
        if (!_recorded) _outcome.Text = stage == 2 ? "تقييمك لحفظك · يحدّد موعد المراجعة التالية" : "علامة «تحتاج مراجعة» تُحفظ باختيارك فقط";
        RefreshRows();
    }
    private void RefreshRows()
    {
        var count = _rows.Count(r => r.NeedsReview); if (count == 0) _focused = false;
        _focus.SetState(_focused ? "المقطع كاملًا" : $"التعثر · {count}", _focused, _focused ? "عرض المقطع كاملًا" : $"مواضع التعثر: {count} آيات");
        _list.ItemsSource = _focused ? _rows.Where(r => r.NeedsReview).ToList() : _rows; RefreshVisibility();
    }
    private void RefreshVisibility()
    {
        var anyVisible = _rows.Where(r => !_focused || r.NeedsReview).Any(r => !r.Hidden);
        var action = anyVisible ? "إخفاء الآيات" : "كشف الآيات";
        _visibility.SetState(action, false, action, anyVisible);
    }
    private async Task ListenAsync()
    {
        if (_focused) _hint.Text = "الاستماع يشمل المقطع كاملًا، لتسمع اتصال الآيات.";
        var choice = await PopupSheet.ChooseAsync(this, "استماع وتكرار المقطع كاملًا", "مرة واحدة", "3 مرات", "5 مرات", "10 مرات");
        var repeats = choice switch { "مرة واحدة" => 1, "3 مرات" => 3, "5 مرات" => 5, "10 مرات" => 10, _ => 0 }; if (repeats == 0) return;
        MemorizationStore.RequestAudio(new(_plan.Surah, _plan.StartAyah, _plan.EndAyah, repeats)); await CloseAsync(); await _navigator.GoToAsync("quran");
    }
    private async Task RateAsync(ReviewRating rating)
    {
        if (_recorded || _ratingBusy || _focused) return; _ratingBusy = true;
        try
        {
            var current = MemorizationStore.Load().FirstOrDefault(p => p.Id == _plan.Id); if (current is null) return;
            var today = DateOnly.FromDateTime(DateTime.Today); var updated = current.Review(today, rating);
            if (ReferenceEquals(updated, current) && rating != current.LastRating)
            {
                _outcome.Text = $"لم يتغير تقييمك المسجّل أو موعد المراجعة ({current.NextReviewOn:dd / MM / yyyy}).";
                await PopupSheet.AlertAsync(this, "تقييمك السابق محفوظ", "سبق تسجيل تقييم لهذا المقطع اليوم. يمكنك مواصلة التدريب، دون احتساب جلسة أو إتقان إضافي. ويمكنك اختيار «أحتاج تدريبًا» لإعادة مراجعته اليوم.", "متابعة"); return;
            }
            if (!ReferenceEquals(updated, current)) MemorizationStore.Save(updated); _recorded = true;
            foreach (var b in _ratings) b.IsEnabled = false; Ui.StyleChoice(_ratings[(int)rating], true); _ratings[(int)rating].Text = "✓ " + _ratings[(int)rating].Text;
            var next = updated.IsDue(today) ? "يمكنك مراجعته اليوم." : $"المراجعة التالية {updated.NextReviewOn:dd / MM / yyyy}.";
            var label = rating switch { ReviewRating.Easy => "متقن", ReviewRating.Good => "جيد", _ => "أحتاج تدريبًا" };
            _outcome.Text = $"تقييمك لحفظك: {label} · {next}";
            if (rating == ReviewRating.Easy) await WirdCelebration.ShowAsync(this, "بارك الله فيك!", "سجّلتَ تقييم «متقن» للمقطع. واصل مراجعته لتثبيت حفظك.\n" + next);
            else await PopupSheet.AlertAsync(this, "سُجّل تقييمك لحفظك", next + (updated.DifficultAyahs.Length > 0 ? $"\nاحتفظنا بمواضع التعثر التي حدّدتها ({updated.DifficultAyahs.Length}) لمراجعتها." : ""), "متابعة");
        }
        finally { _ratingBusy = false; }
    }
    protected override bool OnBackButtonPressed() { if (!WirdCelebration.Dismiss(this) && !PopupSheet.Dismiss(this)) _ = CloseAsync(); return true; }
    protected override void OnDisappearing() { _selfReview.Dispose(); base.OnDisappearing(); }
    private async Task CloseAsync() { if (_closing) return; _closing = true; await Navigation.PopModalAsync(); }
}

internal enum SessionToolKind { Focus, Visibility, Audio }

internal sealed class SessionTool : Grid
{
    private readonly Button _button;
    private readonly Label _caption;
    private readonly GraphicsView _icon;
    private readonly SessionToolDrawing _drawing;
    public SessionTool(SessionToolKind kind, string text, Action action)
    {
        MinimumHeightRequest = 42;
        _button = HifzDesign.Button("", action, true); _button.HeightRequest = -1; _button.MinimumHeightRequest = 42; _button.BorderWidth = 0; _button.CornerRadius = 9; _button.Padding = 0;
        _caption = HifzDesign.Text(text, 13); _caption.FontSize = 13; _caption.MaxLines = -1; _caption.LineBreakMode = LineBreakMode.WordWrap; _caption.HorizontalTextAlignment = TextAlignment.Center; _caption.VerticalTextAlignment = TextAlignment.Center; _caption.InputTransparent = true;
        _drawing = new SessionToolDrawing(kind, () => _button.TextColor);
        _icon = new GraphicsView { Drawable = _drawing, WidthRequest = 20, HeightRequest = 20, VerticalOptions = LayoutOptions.Center, InputTransparent = true };
        var contents = new Grid { ColumnDefinitions = { new(20), new(GridLength.Star) }, ColumnSpacing = 4, Padding = new Thickness(4, 3), VerticalOptions = LayoutOptions.Center, InputTransparent = true }; contents.Add(_icon); contents.Add(_caption, 1);
        Add(_button); Add(contents);
        _button.PropertyChanged += (_, e) => { if (e.PropertyName == nameof(Button.TextColor)) { _caption.TextColor = _button.TextColor; _icon.Invalidate(); } };
        SetState(text, false, text);
    }
    public void SetState(string caption, bool selected, string description, bool crossed = false)
    {
        _caption.Text = caption; _drawing.Crossed = crossed;
        if (selected) Ui.ThemeProperty(_button, Button.BackgroundColorProperty, "AppSoft"); else _button.BackgroundColor = Colors.Transparent;
        Ui.ThemeProperty(_button, Button.TextColorProperty, "AppInk");
        _caption.TextColor = _button.TextColor; _icon.Invalidate();
        SemanticProperties.SetDescription(_button, description); ToolTipProperties.SetText(_button, description);
    }
}

internal sealed class SessionToolDrawing(SessionToolKind kind, Func<Color> color) : Microsoft.Maui.Graphics.IDrawable
{
    public bool Crossed { get; set; }
    public void Draw(Microsoft.Maui.Graphics.ICanvas canvas, Microsoft.Maui.Graphics.RectF bounds)
    {
        canvas.SaveState(); canvas.Scale(bounds.Width / 32, bounds.Height / 32);
        canvas.StrokeColor = canvas.FillColor = color(); canvas.StrokeSize = 2.1f; canvas.StrokeLineCap = Microsoft.Maui.Graphics.LineCap.Round; canvas.StrokeLineJoin = Microsoft.Maui.Graphics.LineJoin.Round;
        var path = new Microsoft.Maui.Graphics.PathF();
        if (kind == SessionToolKind.Audio)
        {
            // A single headset-and-boom silhouette, rather than two overlapping font glyphs.
            path.MoveTo(5, 18); path.LineTo(5, 15); path.CurveTo(5, 1, 27, 1, 27, 15); path.LineTo(27, 20); canvas.DrawPath(path);
            canvas.DrawRoundedRectangle(3.5f, 15, 5, 10, 2.3f); canvas.DrawRoundedRectangle(23.5f, 15, 5, 9, 2.3f);
            var boom = new Microsoft.Maui.Graphics.PathF(); boom.MoveTo(26, 24); boom.CurveTo(26, 28, 22, 29, 18, 29); canvas.DrawPath(boom); canvas.FillRoundedRectangle(13, 27, 7, 4, 2);
        }
        else if (kind == SessionToolKind.Focus)
        {
            path.MoveTo(8, 28); path.LineTo(8, 5); path.LineTo(25, 5); path.LineTo(21, 12); path.LineTo(25, 19); path.LineTo(8, 19); canvas.DrawPath(path);
        }
        else
        {
            path.MoveTo(2, 16); path.CurveTo(9, 4, 23, 4, 30, 16); path.CurveTo(23, 28, 9, 28, 2, 16); canvas.DrawPath(path); canvas.DrawCircle(16, 16, 4);
            if (Crossed) { canvas.StrokeSize = 3.5f; canvas.StrokeColor = Ui.Paper; canvas.DrawLine(5, 4, 27, 28); canvas.StrokeColor = color(); canvas.StrokeSize = 2.1f; canvas.DrawLine(5, 4, 27, 28); }
        }
        canvas.RestoreState();
    }
}

internal sealed partial class PracticeVerseRow(QuranVerse verse, bool initiallyHidden, bool initiallyNeedsReview) : ObservableObject
{
    [ObservableProperty] [NotifyPropertyChangedFor(nameof(Display))] private bool hidden = initiallyHidden;
    [ObservableProperty] [NotifyPropertyChangedFor(nameof(MarkerText))] [NotifyPropertyChangedFor(nameof(MarkerDescription))] private bool needsReview = initiallyNeedsReview;
    public int Ayah => verse.Ayah;
    public string VerseText => verse.Text;
    public string Display => Hidden ? "المس لكشف الآية" : verse.Text;
    public string Reference => $"آية {verse.Ayah}";
    public string MarkerText => NeedsReview ? "✓ تحتاج مراجعة" : "+ تحتاج مراجعة";
    public string MarkerDescription => NeedsReview ? $"إزالة علامة المراجعة من الآية {Ayah}" : $"تحديد الآية {Ayah} للمراجعة";
}

internal static class HifzDesign
{
    public static Label Text(string text, double size = 13, bool bold = false)
    {
        var label = Ui.Label(text, size, bold); label.FlowDirection = FlowDirection.LeftToRight; label.HorizontalTextAlignment = TextAlignment.End; label.VerticalOptions = LayoutOptions.Center; return label;
    }
    public static Button Button(string text, Action action, bool secondary = false) => Compact(Ui.Button(text, action, secondary));
    public static Button AsyncButton(string text, Func<Task> action, bool secondary = false) => Compact(Ui.AsyncButton(text, action, secondary));
    private static Button Compact(Button b) { b.HeightRequest = b.MinimumHeightRequest = 42; b.FontSize = 12; b.Padding = new Thickness(8, 3); b.CornerRadius = 13; return b; }
    public static Button Icon(string glyph, string description, Func<Task> action)
    {
        var b = Ui.Icon(glyph, description, action); b.WidthRequest = b.HeightRequest = b.MinimumWidthRequest = b.MinimumHeightRequest = 42; b.FontSize = 17; return b;
    }
    public static Grid Columns(params View[] views)
    {
        var grid = new Grid { ColumnSpacing = 6 }; for (var i = 0; i < views.Length; i++) { grid.ColumnDefinitions.Add(new(GridLength.Star)); grid.Add(views[i], i); } return grid;
    }
    public static Border Card(View content) { var card = Ui.Card(content); card.Padding = 12; card.Margin = new Thickness(0, 2); return card; }
    public static View Field(string label, View control) { var stack = Ui.Stack(Text(label, 12, true), control); stack.Spacing = 3; return stack; }
}

