using AlMithaq.Core.Logic;
using AlMithaq.Core.Models;
using AlMithaq.Features.Quran.Services;
using AlMithaq.Shared.Controls;

namespace AlMithaq.Pages;

internal static class PracticeReciterPicker
{
    public static async Task<string?> ShowAsync(ContentPage owner, QuranMediaService media, QuranChapter chapter, int first, int last, string current)
    {
        using var lifetime = new CancellationTokenSource();
        try
        {
            return await PopupSheet.PresentAsync<string>(owner, "قارئ المقطع", complete =>
            {
                var search = new SearchBar { Placeholder = "ابحث عن قارئ…", FontFamily = "Almarai-Regular", FontSize = 13, HeightRequest = 44, IsEnabled = false };
                Ui.ThemeProperty(search, SearchBar.TextColorProperty, "AppInk"); Ui.ThemeProperty(search, SearchBar.PlaceholderColorProperty, "AppMuted");
                var status = HifzDesign.Text("جميع قرّاء البرنامج", 11); status.FontSize = 11; Ui.ThemeProperty(status, Label.TextColorProperty, "AppMuted");
                var height = Math.Clamp(owner.Height - 330, 180, 370);
                var list = new CollectionView { SelectionMode = SelectionMode.None, HeightRequest = height, IsVisible = false, VerticalScrollBarVisibility = ScrollBarVisibility.Never, EmptyView = Ui.SearchEmptyView("لا يوجد قارئ يطابق البحث", 13) };
                var spinner = new ActivityIndicator { IsRunning = true, Color = Ui.Green, WidthRequest = 30, HeightRequest = 30, HorizontalOptions = LayoutOptions.Center };
                Ui.ThemeProperty(spinner, ActivityIndicator.ColorProperty, "AppAccent");
                var loadingText = HifzDesign.Text("جارٍ تجهيز قائمة القرّاء…", 13); loadingText.HorizontalTextAlignment = TextAlignment.Center;
                var retry = HifzDesign.Button("إعادة المحاولة", () => { }, true); retry.IsVisible = false;
                var loading = Ui.Stack(spinner, loadingText, retry); loading.Spacing = 10; loading.VerticalOptions = LayoutOptions.Center; loading.HorizontalOptions = LayoutOptions.Fill;
                var viewport = new Grid { HeightRequest = height }; viewport.Add(list); viewport.Add(loading);
                PracticeReciterOption[] options = [];
                var normalized = new Dictionary<string, string>();
                list.ItemTemplate = new DataTemplate(() =>
                {
                    var name = HifzDesign.Text("", 14, true); name.FontSize = 14; name.MaxLines = 2;
                    var detail = HifzDesign.Text("", 11); detail.FontSize = 11; detail.MaxLines = 2;
                    var indicator = Ui.Label("", 17); indicator.FontFamily = "FontIconSolid"; indicator.VerticalOptions = LayoutOptions.Center; indicator.HorizontalTextAlignment = TextAlignment.Center;
                    var labels = Ui.Stack(name, detail); labels.Spacing = 3;
                    var row = new Grid { ColumnDefinitions = { new(GridLength.Star), new(23) }, ColumnSpacing = 8, Padding = new Thickness(10, 9), MinimumHeightRequest = 65 };
                    row.Add(labels); row.Add(indicator, 1);
                    var card = new Border { Content = row, StrokeThickness = 0, Margin = new Thickness(0, 3), StrokeShape = new Microsoft.Maui.Controls.Shapes.RoundRectangle { CornerRadius = 12 } };
                    card.BindingContextChanged += (_, _) =>
                    {
                        if (card.BindingContext is not PracticeReciterOption option) return;
                        name.Text = option.DisplayName; detail.Text = option.Detail;
                        var selected = option.Reader.Id == current;
                        Ui.ThemeProperty(card, Border.BackgroundColorProperty, selected ? "AppSoft" : "AppCard");
                        Ui.ThemeProperty(name, Label.TextColorProperty, option.CanPlayRange ? "AppInk" : "AppMuted");
                        Ui.ThemeProperty(detail, Label.TextColorProperty, "AppMuted");
                        Ui.ThemeProperty(indicator, Label.TextColorProperty, option.CanPlayRange ? "AppAccent" : "AppMuted");
                        indicator.Text = selected ? "\uf058" : option.CanPlayRange ? "\uf104" : "\uf05a";
                        SemanticProperties.SetDescription(card, option.Reader.Name + "، " + option.Detail);
                    };
                    var tap = new TapGestureRecognizer(); tap.Tapped += async (_, _) =>
                    {
                        if (lifetime.IsCancellationRequested || card.BindingContext is not PracticeReciterOption option) return;
                        if (option.CanPlayRange) complete(option.Reader.Id);
                        else if (!option.HasSource) await PopupSheet.AlertAsync(owner, "تلاوة السورة غير متاحة", QuranMediaService.MissingChapterMessage(option.Reader.Id, chapter.Name), "حسنًا");
                        else await PopupSheet.AlertAsync(owner, option.Reader.Name, option.Detail + ".\nاختر قارئًا يدعم المقطع المحدّد. لن نشغّل سورة كاملة بدل مقطعك دون اختيارك.", "فهمت");
                    };
                    card.GestureRecognizers.Add(tap); return card;
                });
                void Filter()
                {
                    var query = ArabicSearch.Normalize(search.Text ?? "");
                    var shown = options.Where(o => normalized[o.Reader.Id].Contains(query, StringComparison.Ordinal)).ToArray();
                    list.ItemsSource = shown;
                    status.Text = query.Length == 0 ? $"{options.Length} قارئًا · {options.Count(o => o.CanPlayRange)} يدعمون مقطعك" : $"{shown.Length} من {options.Length} قارئًا";
                }
                search.TextChanged += (_, _) => Filter();
                var body = Ui.Stack(Ui.SearchField(search), status, viewport); body.Spacing = 6;
                var started = false;
                async Task LoadAsync()
                {
                    if (started || lifetime.IsCancellationRequested) return;
                    started = true; spinner.IsRunning = spinner.IsVisible = true; retry.IsVisible = false;
                    try
                    {
                        // The sheet is already attached and showing its loading state.
                        await Task.Yield();
                        options = await media.GetPracticeRecitersAsync(chapter, first, last, lifetime.Token);
                        if (lifetime.IsCancellationRequested) return;
                        normalized = options.ToDictionary(o => o.Reader.Id, o => ArabicSearch.Normalize(o.Reader.Name));
                        Filter(); search.IsEnabled = true; loading.IsVisible = false; spinner.IsRunning = false; list.IsVisible = true;
                    }
                    catch (OperationCanceledException) { }
                    catch (Exception ex)
                    {
                        System.Diagnostics.Debug.WriteLine(ex);
                        if (!lifetime.IsCancellationRequested) { loadingText.Text = "تعذّر تجهيز القرّاء. أعد المحاولة."; spinner.IsRunning = spinner.IsVisible = false; retry.IsVisible = true; started = false; }
                    }
                }
                body.Loaded += async (_, _) => await LoadAsync();
                retry.Clicked += async (_, _) => await LoadAsync();
                return body;
            });
        }
        finally { lifetime.Cancel(); }
    }
}
