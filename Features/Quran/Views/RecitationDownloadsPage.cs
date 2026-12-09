using AlMithaq.Core.Abstractions;
using AlMithaq.Features.Quran.Services;
using AlMithaq.Shared.Controls;

namespace AlMithaq.Pages;

public sealed class RecitationDownloadsPage : ContentPage
{
    private readonly QuranMediaService _media;
    private readonly IQuranRepository _repository;
    private readonly VerticalStackLayout _files = new() { Spacing = 7 };
    private readonly Label _summary = Ui.Label("", 13);
    private readonly HashSet<string> _selected = [];
    private readonly CheckBox _selectAll = new() { VerticalOptions = LayoutOptions.Center };
    private readonly Button _selectIcon, _delete;
    private bool _syncingSelection;
    private IEnumerable<CheckBox> Checks => _files.Children.OfType<Border>().Select(b => b.Content).OfType<Grid>().SelectMany(r => r.Children.OfType<CheckBox>());
    private void SyncSelection()
    {
        var checks=Checks.ToArray(); var hasFiles=checks.Length>0;
        _syncingSelection=true;
        try { _selectAll.IsChecked=hasFiles && checks.All(c=>c.IsChecked); }
        finally { _syncingSelection=false; }
        _selectAll.IsEnabled=_selectIcon.IsEnabled=hasFiles;
        _selectIcon.Opacity=hasFiles?1:.35;
        _delete.IsEnabled=_selected.Count>0; _delete.Opacity=_delete.IsEnabled?1:.45;
    }
    public RecitationDownloadsPage(QuranMediaService media, IQuranRepository repository)
    {
        _media = media; _repository = repository; Ui.Page(this, "التلاوات المنزّلة");
        Ui.ThemeProperty(_selectAll,CheckBox.ColorProperty,"AppAccent");
        SemanticProperties.SetDescription(_selectAll, "تحديد جميع التلاوات أو إلغاء تحديدها");
        _selectAll.CheckedChanged += (_, e) =>
        {
            if(_syncingSelection)return;
            _syncingSelection=true;
            try { foreach(var check in Checks)check.IsChecked=e.Value; }
            finally { _syncingSelection=false; }
            SyncSelection();
        };
        _selectIcon = Ui.Icon("\uf560", "تحديد جميع التلاوات", () => { _selectAll.IsChecked = !_selectAll.IsChecked; return Task.CompletedTask; });
        Ui.ThemeProperty(_selectIcon,Button.TextColorProperty,"AppAccent");
        _delete = Ui.AsyncButton("حذف التلاوات", DeleteSelectedAsync);
        var actions = new Grid { ColumnDefinitions = { new(40), new(GridLength.Auto), new(GridLength.Star) }, ColumnSpacing = 6, Padding = new Thickness(12, 8, 12, 12), FlowDirection = FlowDirection.RightToLeft };
        var selectCaption=Ui.Label("تحديد الكل",12,true);selectCaption.VerticalOptions=LayoutOptions.Center;
        Ui.ThemeProperty(selectCaption,Label.TextColorProperty,"AppAccent");
        selectCaption.SetBinding(OpacityProperty,new Binding(nameof(Opacity),source:_selectIcon));
        var selectTap=new TapGestureRecognizer();selectTap.Tapped+=(_,_)=>{if(_selectAll.IsEnabled)_selectAll.IsChecked=!_selectAll.IsChecked;};selectCaption.GestureRecognizers.Add(selectTap);
        var selectGroup=new Grid { ColumnDefinitions={new(40),new(GridLength.Auto)},ColumnSpacing=0,FlowDirection=FlowDirection.RightToLeft };
        selectGroup.Add(_selectIcon);selectGroup.Add(selectCaption,1);
        actions.Add(_selectAll); actions.Add(selectGroup, 1); actions.Add(_delete, 2);
        var body = Ui.Stack(Ui.Label("مساحة أخف، واختيارك محفوظ", 18, true), _summary, _files);
        body.Padding = 16; body.Spacing = 10;
        var layout = new Grid { RowDefinitions = { new(GridLength.Star), new(GridLength.Auto) } };
        layout.Add(new ScrollView { Content = body }); layout.Add(actions, 0, 1); Content = layout;

    }
    protected override async void OnAppearing()
    {
        base.OnAppearing();
        try { await ReloadAsync(); }
        catch { _summary.Text = "تعذّر عرض التنزيلات. أعد فتح الشاشة."; }
    }
    protected override bool OnBackButtonPressed() => PopupSheet.Dismiss(this) || base.OnBackButtonPressed();
    private async Task ReloadAsync()
    {
        var document = await _repository.LoadAsync(); _selected.Clear(); _files.Clear();
        var root = Path.Combine(FileSystem.AppDataDirectory, "audio");
        var files = Directory.Exists(root) ? Directory.GetFiles(root, "*.mp3", SearchOption.AllDirectories) : [];
        _summary.Text = $"{files.Length} ملف صوتي · {_media.AudioBytes() / 1048576d:F1} MB";
        foreach (var path in files.OrderBy(p => p, StringComparer.Ordinal))
        {
            var relative = Path.GetRelativePath(root, path); var parts = relative.Split(Path.DirectorySeparatorChar);
            var reciter = QuranMediaService.Reciters.FirstOrDefault(r => r.Id == parts[0])?.Name ?? parts[0];
            var name = int.TryParse(Path.GetFileNameWithoutExtension(path), out var surah) && surah is >= 1 and <= 114 && parts.Contains("chapters-v2") ? document.Chapters[surah - 1].Name : Path.GetFileName(path);
            var check = new CheckBox(); Ui.ThemeProperty(check,CheckBox.ColorProperty,"AppAccent"); SemanticProperties.SetDescription(check,$"تحديد {name} بصوت {reciter}"); check.CheckedChanged += (_, e) => { if (e.Value) _selected.Add(path); else _selected.Remove(path); if(!_syncingSelection)SyncSelection(); };
            var row = new Grid { ColumnDefinitions = { new(GridLength.Star), new(40) }, ColumnSpacing = 6 };
            row.Add(Ui.Stack(Ui.Label(name, 14, true), Ui.Label($"{reciter} · {new FileInfo(path).Length / 1048576d:F1} MB", 11))); row.Add(check, 1);
            var card = Ui.Card(row); card.Padding = 10; _files.Add(card);
        }
        if (files.Length == 0) _files.Add(Ui.Label("لا توجد تلاوات منزّلة على الجهاز.", 14));
        SyncSelection();
    }
    private async Task DeleteSelectedAsync()
    {
        if (_selected.Count == 0) { await PopupSheet.AlertAsync(this, "اختر التلاوات", "حدّد سورة أو أكثر من القائمة أولًا.", "حسنًا"); return; }
        if (!await PopupSheet.AlertAsync(this, "حذف التلاوات المحددة؟", $"سيُحذف {_selected.Count} ملف صوتي من الجهاز. يمكنك تنزيلها مجددًا.", "حذف المحدد", "إلغاء")) return;
        await _media.DeleteDownloadsAsync(_selected.ToArray()); await ReloadAsync();
    }
}
