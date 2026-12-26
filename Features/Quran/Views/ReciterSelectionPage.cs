using AlMithaq.Core.Logic;
using AlMithaq.Core.Models;
using AlMithaq.Features.Quran.Services;
using AlMithaq.Shared.Controls;

namespace AlMithaq.Features.Quran.Views;

public sealed record ReciterSelection(string Id, bool Download);

public sealed class ReciterSelectionPage : ContentPage
{
    private const string FavoritesKey = "reader.favorites";
    private readonly TaskCompletionSource<ReciterSelection?> _result = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly HashSet<string> _favorites;
    private readonly string _current;
    private bool _showFavorites;
    private readonly Button _allTab, _favoritesTab;
    private readonly CollectionView _all = new() { SelectionMode = SelectionMode.None, ItemsUpdatingScrollMode = ItemsUpdatingScrollMode.KeepScrollOffset };
    private readonly SearchBar _search = new() { Placeholder = "ابحث عن قارئ…", FontFamily = "Almarai-Regular", FontSize = 14 };
    private readonly Label _count = Ui.Label("", 12);
    private View _searchHost = null!;
    private Button _searchToggle = null!;
    private readonly IReadOnlyList<QuranVerse> _verses;
    private readonly QuranMediaService _media;
    private bool _closing;
    private readonly Dictionary<string, string> _details = [];
    private readonly Dictionary<string, int> _saved = [];
    private sealed record Row(Reciter Reader, bool Favorite, bool Current, string DownloadText, bool CanDownload, int AvailableChapters, bool HasCurrentChapter)
    {
        public string DisplayName => AvailableChapters is > 0 and < 114 ? $"{Reader.Name} · {QuranMediaService.ChapterCountText(AvailableChapters)}" : Reader.Name;
        public double AvailabilityOpacity => HasCurrentChapter ? 1 : .45;
    }

    public static async Task<ReciterSelection?> ShowAsync(ContentPage owner, string current, IReadOnlyList<QuranVerse> verses, QuranMediaService media)
    {
        await media.PrepareRecordingsAsync();
        var page = new ReciterSelectionPage(current, verses, media);
        await owner.Navigation.PushModalAsync(new NavigationPage(page) { BarBackgroundColor = Ui.Green, BarTextColor = Colors.White });
        return await page._result.Task;
    }
    private ReciterSelectionPage(string current, IReadOnlyList<QuranVerse> verses, QuranMediaService media)
    {
        _current = current; _verses = verses; _media = media;
        _favorites = Preferences.Get(FavoritesKey, "").Split('|', StringSplitOptions.RemoveEmptyEntries).ToHashSet(StringComparer.Ordinal);
        _favorites.IntersectWith(QuranMediaService.Reciters.Select(reader => reader.Id));
        Ui.Page(this, "اختر القارئ"); NavigationPage.SetHasBackButton(this, false);
        Ui.ThemeProperty(_search, SearchBar.TextColorProperty, "AppInk");
        Ui.ThemeProperty(_search, SearchBar.PlaceholderColorProperty, "AppMuted");
        DataTemplate Template() => new(() =>
        {
            var name = new ReciterNameTicker(); name.SetBinding(ReciterNameTicker.TextProperty, nameof(Row.DisplayName)); name.SetBinding(OpacityProperty, nameof(Row.AvailabilityOpacity));
            var detail = Ui.Label("", 11); detail.MaxLines=2;Ui.ThemeProperty(detail,Label.TextColorProperty,"AppMuted"); detail.SetBinding(Label.TextProperty, nameof(Row.DownloadText));
            var currentBadge=Ui.Label("القارئ الحالي",10,true);currentBadge.TextColor=Ui.Gold;currentBadge.SetBinding(IsVisibleProperty,nameof(Row.Current));
            var labels = Ui.Stack(name, currentBadge, detail);
            labels.Spacing = 3; labels.VerticalOptions = LayoutOptions.Center;
            var choose = new TapGestureRecognizer(); choose.Tapped += async (_, _) =>
            {
                if (labels.BindingContext is not Row row) return;
                DismissSearchKeyboard();
                if (!row.HasCurrentChapter)
                {
                    await PopupSheet.AlertAsync(this, "تلاوة السورة غير متاحة", QuranMediaService.MissingChapterMessage(row.Reader.Id, "السورة الحالية"), "حسنًا");
                    return;
                }
                await CloseAsync(new(row.Reader.Id, false));
            }; labels.GestureRecognizers.Add(choose);
            var selected = Ui.Label("\uf058", 17); selected.FontFamily = "FontIconSolid"; Ui.ThemeProperty(selected, Label.TextColorProperty, "AppAccent"); selected.SetBinding(IsVisibleProperty, nameof(Row.Current)); selected.VerticalOptions = LayoutOptions.Center; selected.InputTransparent = true;
            var star = new FavoriteHeart { Subject = "القارئ" };
            star.BindingContextChanged += (_, _) => { if (star.BindingContext is Row row) star.IsFavorite = _favorites.Contains(row.Reader.Id); };
            star.Clicked += (_, _) => { if (star.BindingContext is not Row row) return; if (!_favorites.Add(row.Reader.Id)) _favorites.Remove(row.Reader.Id); Preferences.Set(FavoritesKey, string.Join('|', _favorites)); star.IsFavorite=_favorites.Contains(row.Reader.Id); _favoritesTab.Text=$"المفضّلة ({_favorites.Count})";
                if (_showFavorites && _all.ItemsSource is System.Collections.ObjectModel.ObservableCollection<Row> visible) { visible.Remove(row); _count.Text=$"عدد القرّاء: {visible.Count}"; } };
            var download = Ui.Icon("\uf019", "تنزيل السورة الحالية بهذا الصوت", () => Task.CompletedTask);
            download.SetBinding(IsVisibleProperty, nameof(Row.CanDownload)); download.SetBinding(OpacityProperty, nameof(Row.AvailabilityOpacity));
            download.Clicked += async (_, _) =>
            {
                if (download.BindingContext is not Row row) return;
                DismissSearchKeyboard();
                if (_verses.Count > 0 && !_media.HasChapterRecording(row.Reader.Id, _verses[0].Surah))
                {
                    await PopupSheet.AlertAsync(this, "تلاوة السورة غير متاحة", QuranMediaService.MissingChapterMessage(row.Reader.Id, $"السورة رقم {_verses[0].Surah}"), "حسنًا");
                    return;
                }
                await CloseAsync(new(row.Reader.Id, true));
            };
            var audioIcon=Ui.Label("\uf028",18);audioIcon.FontFamily="FontIconSolid";audioIcon.TextColor=Ui.Gold;audioIcon.HorizontalTextAlignment=TextAlignment.Center;audioIcon.VerticalTextAlignment=TextAlignment.Center;
            audioIcon.SetBinding(OpacityProperty, nameof(Row.AvailabilityOpacity));
            var medallion=new Border { Content=audioIcon,WidthRequest=40,HeightRequest=40,StrokeThickness=.6,Stroke=new SolidColorBrush(Ui.Gold.WithAlpha(.5f)),StrokeShape=new Microsoft.Maui.Controls.Shapes.RoundRectangle { CornerRadius=14 },VerticalOptions=LayoutOptions.Center };Ui.ThemeProperty(medallion,Border.BackgroundColorProperty,"AppSoft");
            var grid = new Grid { ColumnDefinitions = { new(40),new(GridLength.Star), new(20), new(40), new(40) }, ColumnSpacing = 7, Padding = new Thickness(10, 9), MinimumHeightRequest = 76 };
            star.WidthRequest = download.WidthRequest = star.MinimumWidthRequest = download.MinimumWidthRequest = 40;
            grid.Add(medallion);grid.Add(labels,1); grid.Add(selected, 2); grid.Add(star, 3); grid.Add(download, 4);
            var card = Ui.Card(grid); card.Padding = 0; card.Margin = new Thickness(0, 0, 0, 7); card.Stroke=new SolidColorBrush(Ui.Gold.WithAlpha(.35f)); card.StrokeThickness=.6; return card;
        });
        _all.ItemTemplate = Template();
        _allTab = Ui.Button("كل القرّاء", () => { _showFavorites = false; Render(); }, true);
        _favoritesTab = Ui.Button("المفضّلة", () => { _showFavorites = true; Render(); }, true);
        _searchToggle=Ui.Icon("\uf002","البحث في القراء",()=>{ToggleSearch();return Task.CompletedTask;});
        _searchToggle.WidthRequest=_searchToggle.HeightRequest=_searchToggle.MinimumWidthRequest=_searchToggle.MinimumHeightRequest=40;
        var tabs = new Grid { ColumnSpacing = 6, ColumnDefinitions = { new(GridLength.Star), new(GridLength.Star),new(40) } };
        tabs.Add(_allTab); tabs.Add(_favoritesTab, 1);tabs.Add(_searchToggle,2);
        _all.EmptyView = Ui.SearchEmptyView("لا يوجد قارئ يطابق البحث", 14);

        var layout = new Grid { Padding = new Thickness(12, 8), RowSpacing = 5, RowDefinitions = { new(GridLength.Auto), new(GridLength.Auto), new(GridLength.Auto), new(GridLength.Star) } };
        layout.Add(tabs, 0, 0);
        _searchHost=Ui.SearchField(_search);layout.Add(_searchHost,0,1);
        _searchHost.IsVisible=false;
        var top = Ui.Icon("\uf062", "الانتقال إلى أول قائمة القراء", () =>
        {
            DismissSearchKeyboard();
            if (_all.ItemsSource is IEnumerable<Row> items && items.FirstOrDefault() is { } first)
                _all.ScrollTo(first, position: ScrollToPosition.Start, animate: false);
            return Task.CompletedTask;
        });
        top.WidthRequest = top.HeightRequest = top.MinimumWidthRequest = top.MinimumHeightRequest = 36;
        var countRow = new Grid { ColumnDefinitions = { new(GridLength.Star), new(36) }, ColumnSpacing = 6 };
        _count.VerticalOptions = LayoutOptions.Fill;
        _count.VerticalTextAlignment = TextAlignment.Center;
        countRow.HeightRequest = 36;
        countRow.Add(_count); countRow.Add(top, 1);
        layout.Add(countRow, 0, 2); layout.Add(_all, 0, 3);
        _all.Loaded += (_, _) => _all.Dispatcher.DispatchDelayed(TimeSpan.FromMilliseconds(100), () =>
        {
            if (!_closing && string.IsNullOrWhiteSpace(_search.Text) && _all.Handler is not null &&
                _all.ItemsSource is IEnumerable<Row> items && items.FirstOrDefault(row => row.Current) is { } selected)
                _all.ScrollTo(selected, position: ScrollToPosition.Center, animate: false);
        });
        // Keep the popup backdrop outside the list's padded content area.
        var root = new Grid { SafeAreaEdges = SafeAreaEdges.None }; root.Add(layout);
        Content = root; _search.TextChanged += (_, _) => Render(); Render();
    }
    private void Render()
    {
        var query = ArabicSearch.Normalize(_search.Text ?? "");
        var rows = QuranMediaService.Reciters.Where(r => ArabicSearch.Normalize(r.Name).Contains(query, StringComparison.OrdinalIgnoreCase))
            .Select(r => new Row(r, _favorites.Contains(r.Id), r.Id == _current, Detail(r), _verses.Count > 0 && Saved(r) < _verses.Count, _media.AvailableChapterCount(r.Id), _verses.Count == 0 || _media.HasChapterRecording(r.Id, _verses[0].Surah))).ToArray();
        var visible = _showFavorites ? rows.Where(r => r.Favorite).ToArray() : rows;
        _all.ItemsSource = new System.Collections.ObjectModel.ObservableCollection<Row>(visible);
        _all.EmptyView = Ui.SearchEmptyView(_showFavorites && _favorites.Count == 0
            ? "اضغط القلب بجانب قارئ لإضافته إلى المفضّلة" : "لا يوجد قارئ يطابق البحث", 14);
        _count.Text = $"عدد القرّاء: {visible.Length}";
        _favoritesTab.Text = $"المفضّلة ({_favorites.Count})";
        StyleTab(_allTab, !_showFavorites);
        StyleTab(_favoritesTab, _showFavorites);
    }
    private static void StyleTab(Button button, bool selected)
    {
        Ui.StyleChoice(button, selected);
        SemanticProperties.SetDescription(button, selected ? button.Text + "، محدد" : button.Text);
    }
    private int Saved(Reciter r) => _saved.TryGetValue(r.Id, out var count) ? count : _saved[r.Id] = (_verses.Count > 0 && _media.IsChapterDownloaded(r.Id, _verses[0].Surah) ? _verses.Count : 0);
    private string Detail(Reciter r)
    {
        if (_details.TryGetValue(r.Id, out var cached)) return cached;
        var saved = Saved(r);
        if (_verses.Count > 0 && !_media.HasChapterRecording(r.Id, _verses[0].Surah))
            return _details[r.Id] = "غير متاح للسورة الحالية";
        if (_verses.Count > 0 && !_media.HasChapterTimings(r.Id, _verses[0].Surah))
            return _details[r.Id] = saved > 0 ? "سورة كاملة محفوظة · دون تتبع الآيات" : "استماع للسورة كاملة · دون تتبع الآيات";
        return _details[r.Id] = saved == _verses.Count && saved > 0 ? "السورة الحالية محفوظة دون إنترنت" : saved > 0 ? $"منزّل {saved} من {_verses.Count} آية من السورة" : _media.SupportsConnected(r.Id) ? "تلاوة متصلة · استماع أو تنزيل السورة" : "التسجيل الكامل غير متاح حاليًا";
    }
    private void DismissSearchKeyboard()
    {
        _search.Unfocus();
#if ANDROID
        if (_search.Handler?.PlatformView is global::Android.Views.View native &&
            native.Context?.GetSystemService(global::Android.Content.Context.InputMethodService) is global::Android.Views.InputMethods.InputMethodManager keyboard)
            keyboard.HideSoftInputFromWindow(native.WindowToken, global::Android.Views.InputMethods.HideSoftInputFlags.None);
#elif IOS
        if (_search.Handler?.PlatformView is UIKit.UIView native) UIKit.UIView_UITextField.EndEditing(native, true);
#endif
    }
    private void ToggleSearch(){_searchHost.IsVisible=!_searchHost.IsVisible;_searchToggle.Text=_searchHost.IsVisible?"\uf00d":"\uf002";SemanticProperties.SetDescription(_searchToggle,_searchHost.IsVisible?"إغلاق بحث القراء":"البحث في القراء");if(_searchHost.IsVisible)_search.Focus();else{_search.Unfocus();_search.Text="";}}
    protected override bool OnBackButtonPressed() { if(_searchHost.IsVisible){ToggleSearch();return true;} _ = CloseAsync(null); return true; }
    protected override void OnDisappearing() { base.OnDisappearing(); if (!_closing) _result.TrySetResult(null); }
    private async Task CloseAsync(ReciterSelection? selection)
    {
        if (_closing) return; _closing = true;
        try { await Navigation.PopModalAsync(); _result.TrySetResult(selection); }
        catch (Exception ex) { _result.TrySetException(ex); }
    }
}

