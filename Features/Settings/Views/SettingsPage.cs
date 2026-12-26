using AlMithaq.Core.Abstractions;
using AlMithaq.Core.Models;
using AlMithaq.Features.PrayerTimes.Services;
using AlMithaq.Features.Quran.Services;
using AlMithaq.Shared.Controls;
using System.Globalization;

namespace AlMithaq.Pages;

public sealed class SettingsPage : ContentPage
{
    private readonly IAppNavigator _navigator;
    private readonly LocationService _locations;
    private readonly QuranMediaService _media;
    private readonly IQuranRepository _quran;
    private readonly IReadingStore _reading;
    private readonly AlMithaq.Features.PrayerTimes.Views.AdhanSettingsView _adhan;
    private readonly AlMithaq.Features.Salawat.Views.SalawatSettingsView _salawat;
    private readonly List<SettingsSection> _sections = [];
    private readonly Label _reminderAccess = Ui.Label("", 12);
    private readonly Label _storage = Ui.Label("", 12);
    private readonly Label _location = Ui.Label("", 12);
    private Action? _refreshPrayerControls;
    private readonly ScrollView _scroll = new();
    private int _sectionScrollVersion;
    private bool _visible;
    private void RevealSection(SettingsSection section)
    {
        var version = ++_sectionScrollVersion;
        var handled = false;
        EventHandler? laidOut = null;
        async void Reveal()
        {
            if (handled) return;
            handled = true;
            section.SizeChanged -= laidOut;
            if (!_visible || version != _sectionScrollVersion || !section.IsExpanded || _scroll.Height <= 0) return;
            var top = section.Y;
            var bottom = top + section.Height;
            var visibleTop = _scroll.ScrollY;
            var visibleBottom = visibleTop + _scroll.Height;
            var fullyVisible = top >= visibleTop - 1 && bottom <= visibleBottom + 1;
#if ANDROID
            // Native scrolling can finish before MAUI's remembered ScrollY is synchronized
            // after revisiting this page. Compare actual screen bounds to avoid a false jump.
            if (section.Handler?.PlatformView is global::Android.Views.View nativeSection
                && _scroll.Handler?.PlatformView is global::Android.Views.View nativeScroll
                && nativeSection.Height > 0)
            {
                using var viewport = new global::Android.Graphics.Rect();
                if (nativeScroll.GetGlobalVisibleRect(viewport))
                {
                    var position = new int[2]; nativeSection.GetLocationOnScreen(position);
                    fullyVisible = position[1] >= viewport.Top - 2
                        && position[1] + nativeSection.Height <= viewport.Bottom + 2;
                }
            }
#elif IOS
            if (section.Handler?.PlatformView is UIKit.UIView nativeSection
                && _scroll.Handler?.PlatformView is UIKit.UIView nativeScroll && nativeSection.Bounds.Height > 0)
            {
                var rectangle = nativeSection.ConvertRectToView(nativeSection.Bounds, nativeScroll);
                var viewport = nativeScroll.Bounds;
                fullyVisible = rectangle.Top >= viewport.Top - 1 && rectangle.Bottom <= viewport.Bottom + 1;
            }
#endif
            if (fullyVisible) return;
            await _scroll.ScrollToAsync(section, ScrollToPosition.Start, true);
        }
        // Start as soon as expansion is laid out, rather than waiting a fixed delay.
        // The one-shot fallback covers an unchanged size; neither path polls in the background.
        laidOut = (_, _) => Dispatcher.Dispatch(Reveal);
        section.SizeChanged += laidOut;
        Dispatcher.DispatchDelayed(TimeSpan.FromMilliseconds(60), Reveal);
    }
    private void OnOfficialTableChanged() => Dispatcher.Dispatch(() =>
    {
        if (_visible) _refreshPrayerControls?.Invoke();
    });
    public SettingsPage(LocationService locations, QuranMediaService media, IQuranRepository quran, IReadingStore reading, IAppNavigator navigator)
    {
        Ui.Page(this, "الإعدادات"); _navigator = navigator; _locations = locations; _media = media; _quran = quran; _reading = reading;
        var syncingMethod = false;
        var method = new ChoicePicker { Title = "طريقة حساب الصلاة", DropdownMaxHeight = 500, ItemsSource = PrayerSettings.Methods.Select(m => m.Name).ToArray(), SelectedIndex = PrayerSettings.MethodIndex };
        method.SelectedIndexChanged += (_, _) => { if (syncingMethod) return; PrayerSettings.AutomaticMethod = false; PrayerSettings.MethodIndex = Math.Max(0, method.SelectedIndex); _refreshPrayerControls?.Invoke(); AdhanCoordinator.Refresh(); };
        var automaticMethod = new Switch { IsToggled = PrayerSettings.AutomaticMethod };
        automaticMethod.Toggled += (_,e) => { PrayerSettings.AutomaticMethod=e.Value; _refreshPrayerControls?.Invoke(); AdhanCoordinator.Refresh(); };
        var highLatitude = new ChoicePicker { Title = "تقدير الفجر والعشاء في خطوط العرض العليا", ItemsSource = PrayerSettings.HighLatitudeRules.Select(r => r.Name).ToArray(), SelectedIndex = PrayerSettings.HighLatitudeIndex };
        highLatitude.SelectedIndexChanged += (_, _) => { PrayerSettings.HighLatitudeIndex = Math.Max(0, highLatitude.SelectedIndex); AdhanCoordinator.Refresh(); };
        var hanafi = new Switch { IsToggled = Preferences.Get("prayer.hanafi", false) };
        hanafi.Toggled += (_, e) => { Preferences.Set("prayer.hanafi", e.Value); AdhanCoordinator.Refresh(); };
        var ramadan = new Switch { IsToggled = PrayerSettings.RamadanIsha };
        ramadan.Toggled += (_, e) => { Preferences.Set("prayer.ramadan", e.Value); AdhanCoordinator.Refresh(); };
        var adjustment = new Stepper { Minimum = -30, Maximum = 30, Increment = 1, Value = PrayerSettings.Adjustment };
        var adjustmentLabel = Ui.Label($"تصحيح عام للمواقيت: {PrayerSettings.Adjustment} دقيقة", 12);
        adjustment.ValueChanged += (_, e) => { Preferences.Set("prayer.adjustment", (int)e.NewValue); adjustmentLabel.Text = $"تصحيح عام للمواقيت: {e.NewValue:F0} دقيقة"; AdhanCoordinator.Refresh(); };
        var egyptSource = new ChoicePicker { Title = "مصدر المواقيت داخل مصر", ItemsSource = new[] { "جدول المدينة الرسمي — الافتراضي", "حساب GPS حسب الموقع الدقيق" } };
        var egyptCity = new ChoicePicker { Title = "المدينة المعتمدة في جدول الهيئة", DropdownMaxHeight = 500, ItemsSource = AlMithaq.Core.Logic.EgyptPrayerCities.All.Select(c => c.Name).ToArray() };
        var egyptNote = Ui.Label("", 11);
        var sourceHeading = Ui.Label("مصدر المواقيت داخل مصر", 13, true);
        var cityHeading = Ui.Label("المدينة المعتمدة", 13, true);
        var hanafiRow = Ui.SwitchRow(Ui.Label("العصر وفق المذهب الحنفي", 12), hanafi);
        var ramadanOptions = Ui.Stack(
            Ui.SwitchRow(Ui.Label("توقيت العشاء في رمضان", 12), ramadan),
            Ui.Label("عند التفعيل، يكون العشاء بعد المغرب بساعتين في ليالي رمضان حسب تقويم أم القرى. باقي السنة ساعة ونصف.", 11));
        var gpsOptions = Ui.Stack(Ui.Label("تحدد طريقة الحساب قواعد المواقيت. يُستخدم موقعك لحسابها في أي مدينة، حتى لو لم يظهر اسمها في القائمة.", 11), hanafiRow,
            Ui.Label("تقدير الفجر والعشاء عند استمرار الشفق في المناطق الشمالية", 11), highLatitude,
            ramadanOptions, adjustmentLabel, adjustment);
        var syncingEgypt = false;
        var refreshTable = Ui.AsyncButton("تحديث جدول المدينة الرسمي", async () =>
        {
            if (_locations.Saved() is not { } saved || PrayerSettings.OfficialCity(saved.Location) is not { } city) return;
            await PrayerService.PrepareAsync(saved.Location, PrayerService.Now(saved.Location).Date, 7, force: true);
            _refreshPrayerControls?.Invoke(); AdhanCoordinator.Refresh();
            if (EgyptOfficialTimetable.GetDay(city, PrayerService.Now(saved.Location).Date) is null)
                await PopupSheet.AlertAsync(this,"جدول المدينة غير متاح",EgyptOfficialTimetable.Missing(city,PrayerService.Now(saved.Location).Date).Message,"حسنًا");
            else await PopupSheet.AlertAsync(this,"جدول المدينة",$"تم حفظ الأيام المتاحة من جدول {city.Name}. " + (PrayerSettings.OfficialCityHasCoordinates ? "تُستخدم بيانات الهيئة لكل يوم محفوظ، والحساب بالإحداثيات مؤقتًا للأيام الناقصة." : "للحساب عند غياب جدول يوم، حدد موقعك للتحقق من الإحداثيات."),"حسنًا");
        },true);
        _refreshPrayerControls = () =>
        {
            syncingEgypt = true;
            method.IsEnabled = !PrayerSettings.AutomaticMethod;
            try
            {
                var egyptian = PrayerSettings.AutomaticMethod || PrayerSettings.Method == Batoulapps.Adhan.CalculationMethod.EGYPTIAN;
                var saved = _locations.Saved();
                syncingMethod = true;
                try { method.SelectedIndex = saved is null ? PrayerSettings.MethodIndex : PrayerService.MethodIndexFor(saved.Location); }
                finally { syncingMethod = false; }
                var city = AlMithaq.Core.Logic.EgyptPrayerCities.Find(PrayerSettings.OfficialCityId)
                    ?? (saved is null ? AlMithaq.Core.Logic.EgyptPrayerCities.All[0] : AlMithaq.Core.Logic.EgyptPrayerCities.Nearest(saved.Location.Latitude,saved.Location.Longitude));
                egyptSource.SelectedIndex = PrayerSettings.UseOfficialEgypt ? 0 : 1;
                egyptCity.SelectedIndex = AlMithaq.Core.Logic.EgyptPrayerCities.All.ToList().FindIndex(c => c.Id == city.Id);
                var canUseOfficial = egyptian && (saved is null || PrayerSettings.CanUseOfficialEgypt(saved.Location));
                var official = canUseOfficial && PrayerSettings.UseOfficialEgypt;
                sourceHeading.IsVisible = egyptSource.IsVisible = canUseOfficial;
                cityHeading.IsVisible = egyptCity.IsVisible = refreshTable.IsVisible = official && saved is not null;
                egyptNote.IsVisible = official;
                egyptNote.Text = saved is null ? "حدّد موقعك لاختيار المدينة وتنزيل جدولها الرسمي."
                    : PrayerRefreshCoordinator.RefreshingCityId == PrayerSettings.OfficialCity(saved.Location)?.Id
                        && PrayerSettings.OfficialCity(saved.Location) is { } downloadingCity
                        && EgyptOfficialTimetable.GetDay(downloadingCity, PrayerService.Now(saved.Location)) is null
                    ? PrayerSettings.OfficialCityHasCoordinates
                        ? $"جارٍ جلب جدول الهيئة لمدينة {downloadingCity.Name}… يُستخدم الحساب مؤقتًا حتى وصوله."
                        : $"جارٍ جلب جدول الهيئة لمدينة {downloadingCity.Name}…"
                    : PrayerService.SourceDescription(saved.Location);
                gpsOptions.IsVisible = !official;
                ramadanOptions.IsVisible = PrayerSettings.Method == Batoulapps.Adhan.CalculationMethod.UMM_AL_QURA;
            }
            finally { syncingEgypt = false; }
        };
        egyptSource.SelectedIndexChanged += (_,_) => { if (syncingEgypt) return; PrayerSettings.UseOfficialEgypt = egyptSource.SelectedIndex == 0; _refreshPrayerControls(); AdhanCoordinator.Refresh(); };
        egyptCity.SelectedIndexChanged += async (_,_) =>
        {
            if (syncingEgypt || egyptCity.SelectedIndex < 0) return;
            var selected = AlMithaq.Core.Logic.EgyptPrayerCities.All[egyptCity.SelectedIndex];
            egyptCity.IsEnabled=false;
            try { await _locations.SelectOfficialCityAsync(selected, (country,zones) => LocationZonePrompt.ChooseAsync(this,country,zones)); UpdateLabels(); }
            catch(Exception ex) { await PopupSheet.AlertAsync(this,"اختيار المدينة",ex.Message,"حسنًا"); }
            finally { egyptCity.IsEnabled=true; _refreshPrayerControls(); }
        };
        var appearance = new ChoicePicker { Title = "مظهر التطبيق", ItemsSource = AppAppearance.Names, SelectedIndex = AppAppearance.Selection };
        var syncingAppearance = false;
        appearance.SelectedIndexChanged += (_, _) => { if (!syncingAppearance) AppAppearance.Apply(appearance.SelectedIndex); };
        AppAppearance.Changed += () => { syncingAppearance = true; try { appearance.SelectedIndex = AppAppearance.Selection; } finally { syncingAppearance = false; } };
        _salawat = new AlMithaq.Features.Salawat.Views.SalawatSettingsView();
        _adhan = new AlMithaq.Features.PrayerTimes.Views.AdhanSettingsView();
        var heading = Ui.Label("إعدادات تناسب يومك", 17, true);
        var caption = Ui.Label("المظهر والصلاة والصوت، في مكان واحد", 11); Ui.ThemeProperty(caption, Label.TextColorProperty, "AppMuted");
        SettingsSection Section(string title, string caption, string glyph, params View[] views)
        {
            var section = new SettingsSection(title, caption, glyph, views);
            section.Opening += selected => { foreach (var other in _sections) if (other != selected) other.SetExpanded(false); };
            section.Opened += RevealSection;
            _sections.Add(section); return section;
        }
        var salawatSection = Section("الصلاة على النبي", "وقت التذكير والصوت ومستواه", "\uf0f3", _salawat);
        salawatSection.Closed += AlMithaq.Features.Salawat.Services.SalawatCoordinator.StopPreview;
        var adhanSection = Section("الأذان والتنبيهات", "صوت الأذان وتنبيهات الصلاة", "\uf028", _adhan);
        adhanSection.Closed += AdhanCoordinator.StopPreview;
        var accessSection = Section("أذونات التنبيهات", ReminderAccess.SettingsCaption, "\uf0f3", _reminderAccess,
            Ui.AsyncButton("مراجعة أذونات التنبيهات", async () => { await ReminderAccess.ReviewAsync(); RefreshReminderAccess(); }, true));
#if !ANDROID && !IOS
        accessSection.IsVisible = false;
#endif
        var stack = Ui.Stack(heading, caption, accessSection,
            Section("المظهر", "ألوان التطبيق والنمط المفضل", "\uf042", appearance), salawatSection, adhanSection,
            Section("حساب مواقيت الصلاة", "الموقع وطريقة الحساب وتصحيح الوقت", "\uf017", Ui.SwitchRow(Ui.Label("اختيار طريقة الحساب تلقائيًا حسب البلد",12),automaticMethod), method,
                sourceHeading, egyptSource, cityHeading, egyptCity, egyptNote, refreshTable,
                gpsOptions, _location,
                Ui.AsyncButton("إدخال إحداثيات يدويًا", ManualLocationAsync, true),
                Ui.AsyncButton("المنطقة الزمنية للموقع المحفوظ",()=>LocationZonePrompt.SelectSavedAsync(this),true),
                Ui.Label("يُحفظ الموقع والمنطقة الزمنية على جهازك. قد تُرسل الإحداثيات لخدمة عبر الإنترنت لتحديد المنطقة عند تغيير الموقع. حدّث الموقع عند السفر، وراجع طريقة الحساب مع مسجدك المحلي.", 11)),
            Section("إعدادات الورد اليومي", "الصفحات والتذكيرات وإيقاف خطة الورد", "\uf5da",
                Ui.AsyncButton("فتح إعدادات الورد", OpenWirdSettingsAsync, true)),
            Section("التلاوات والتنزيلات", "إدارة مساحة الصوت المحفوظ", "\uf019", _storage,
                Ui.AsyncButton("إدارة التلاوات المنزّلة", () => Navigation.PushAsync(new RecitationDownloadsPage(_media, _quran)), true),
                Ui.Label("النص والعلامات لا تتأثر بالحذف. تحتاج التلاوات والتفسير الإنترنت أول مرة فقط.", 11)),
            Section("العلامات والملاحظات", "حفظ نسخة من علاماتك أو استعادتها", "\uf02e", Ui.AsyncButton("تصدير نسخة", ExportAsync, true), Ui.AsyncButton("استيراد نسخة", ImportAsync, true)),
            Section("شارك الميثاق", "أرسل رابط البرنامج لمن تحب", "\uf1e0", Ui.Label("لحظات تقربك... وتملأ يومك طمأنينة", 12), Ui.AsyncButton("مشاركة رابط البرنامج", ShareAppAsync, true)));

        stack.Padding = new Thickness(16, 12, 16, 24); stack.Spacing = 6;
        _scroll.Content = stack; Content = _scroll;
    }
    protected override bool OnBackButtonPressed() => ChoicePicker.Dismiss(this) || base.OnBackButtonPressed();
    protected override async void OnAppearing() { base.OnAppearing(); _visible = true; PrayerRefreshCoordinator.StatusChanged -= OnOfficialTableChanged; PrayerRefreshCoordinator.StatusChanged += OnOfficialTableChanged; EgyptOfficialTimetable.Changed -= OnOfficialTableChanged; EgyptOfficialTimetable.Changed += OnOfficialTableChanged; await ReminderAccess.RefreshAsync(); App.Foregrounded -= OnAppForegrounded; App.Foregrounded += OnAppForegrounded; foreach (var section in _sections) section.SetExpanded(false); UpdateLabels(); _adhan.Refresh(); _salawat.Refresh(); }
    protected override void OnDisappearing() { _visible = false; ++_sectionScrollVersion; PrayerRefreshCoordinator.StatusChanged -= OnOfficialTableChanged; EgyptOfficialTimetable.Changed -= OnOfficialTableChanged; App.Foregrounded -= OnAppForegrounded; AdhanCoordinator.StopPreview(); AlMithaq.Features.Salawat.Services.SalawatCoordinator.StopPreview(); base.OnDisappearing(); }
    private void OnAppForegrounded() => Dispatcher.Dispatch(async () => { await ReminderAccess.RefreshAsync(); RefreshReminderAccess(); });
    private void RefreshReminderAccess() { _reminderAccess.Text = ReminderAccess.Status; _adhan.Refresh(); _salawat.Refresh(); }
    private async Task OpenWirdSettingsAsync()
    {
        await PopupSheet.PresentAsync<string>(this, "إعدادات الورد اليومي", done =>
            new AlMithaq.Features.Quran.Views.DailyWirdView(this, async () => { done("read"); await _navigator.GoToAsync("quran"); },
                async () => { done("plan"); await _navigator.GoToAsync("khatmah"); }));
    }
    private void UpdateLabels() { RefreshReminderAccess(); _storage.Text = $"المساحة المستخدمة للصوت: {_media.AudioBytes() / 1048576d:F1} MB"; _location.Text = _locations.Saved()?.Description ?? "لا يوجد موقع محفوظ"; _refreshPrayerControls?.Invoke(); }
    private static Task ShareAppAsync() => Share.Default.RequestAsync(new ShareTextRequest
    {
        Title = "الميثاق",
        Text = "الميثاق — رفيقك للقرآن والذكر\nلحظات تقربك... وتملأ يومك طمأنينة\n\nhttps://play.google.com/store/apps/details?id=com.companyname.almithaq"
    });
    private async Task ManualLocationAsync()
    {
        var lat = await PopupSheet.PromptAsync(this, "خط العرض", "قيمة من ‎-90 إلى 90. مثال القاهرة: 30.0444", "التالي", "إلغاء"); if (lat is null) return;
        var lon = await PopupSheet.PromptAsync(this, "خط الطول", "قيمة من ‎-180 إلى 180. مثال القاهرة: 31.2357", "حفظ", "إلغاء"); if (lon is null) return;
        if (!double.TryParse(AlMithaq.Core.Logic.NumberInput.Normalize(lat), NumberStyles.Float, CultureInfo.InvariantCulture, out var a) || !double.TryParse(AlMithaq.Core.Logic.NumberInput.Normalize(lon), NumberStyles.Float, CultureInfo.InvariantCulture, out var b)
            || !double.IsFinite(a) || !double.IsFinite(b) || Math.Abs(a) > 90 || Math.Abs(b) > 180)
        { await PopupSheet.AlertAsync(this, "إحداثيات غير صحيحة", "اكتب أرقامًا صحيحة ضمن الحدود، واستخدم النقطة للفاصل العشري.", "حسنًا"); return; }
        try { await _locations.SaveManualAsync(a, b, (country,zones) => LocationZonePrompt.ChooseAsync(this,country,zones)); UpdateLabels(); }
        catch(Exception ex) { await PopupSheet.AlertAsync(this,"تحديد الموقع",LocationFailure.Message(ex),"حسنًا"); }
    }
    private async Task ClearAudioAsync()
    {
        if (!await PopupSheet.AlertAsync(this, "حذف التلاوات", "حذف ملفات الصوت المنزّلة فقط؟", "حذف", "إلغاء")) return;
        await _media.ClearAudioAsync(); UpdateLabels();
    }
    private async Task ExportAsync()
    {
        var path = Path.Combine(FileSystem.CacheDirectory, "almithaq-bookmarks.json");
        await File.WriteAllTextAsync(path, JsonSerializer.Serialize(_reading.GetBookmarks()));
        await Share.Default.RequestAsync(new ShareFileRequest("نسخة من علامات الميثاق", new ShareFile(path, "application/json")));
    }
    private async Task ImportAsync()
    {
        var file = await FilePicker.Default.PickAsync(new PickOptions { PickerTitle = "اختر ملف علامات الميثاق JSON" }); if (file is null) return;
        await using var stream = await file.OpenReadAsync();
        using var limited = new MemoryStream(); var buffer = new byte[8192];
        while (true) { var read = await stream.ReadAsync(buffer); if (read == 0) break; if (limited.Length + read > 64 * 1024 * 1024) throw new InvalidDataException("الملف كبير جدًا"); limited.Write(buffer, 0, read); }
        var marks = JsonSerializer.Deserialize<List<VerseBookmark>>(limited.ToArray()); var document = await _quran.LoadAsync();
        if (marks is null || marks.Count > 6236 || marks.Any(b => b is null || b.Surah is < 1 or > 114 || b.Ayah < 1 || b.Ayah > document.Chapters[b.Surah - 1].Verses.Count || b.Note is null || b.Note.Length > 1000))
        { await PopupSheet.AlertAsync(this, "ملف غير صالح", "تأكد من أن الملف نسخة علامات صحيحة من الميثاق.", "حسنًا"); return; }
        if (!await PopupSheet.AlertAsync(this, "استيراد العلامات", $"دمج {marks.Count} علامة؟ ملاحظة الملف ستحل محل الملاحظة الحالية للآية نفسها.", "دمج", "إلغاء")) return;
        _reading.MergeBookmarks(marks);
        await PopupSheet.AlertAsync(this, "تم الاستيراد", "العلامات متاحة الآن في قارئ القرآن.", "حسنًا");
    }
    private async Task ShowQuranLicenseAsync()
    {
        var document = await _quran.LoadAsync();
        await PopupSheet.AlertAsync(this, "Tanzil Quran Text License", document.CopyrightNotice, "إغلاق");
    }
}

