using System.Globalization;
using AlMithaq.Shared.Controls;
namespace AlMithaq.Features.Kinship;

public sealed class GreetingCardPage:ContentPage
{
    private readonly ChoicePicker _occasion=new(){Title="المناسبة"},_preset=new(){Title="قالب جاهز"},_art=new(){Title="الرسمة"},_frame=new(){Title="الإطار"},_palette=new(){Title="ألوان البطاقة"},_titles=new(){Title="اختر عنوانًا جاهزًا"},_messages=new(){Title="اختر رسالة جاهزة"};
    private readonly Entry _title=new(){Placeholder="العنوان الرئيسي",MaxLength=60,FontFamily="Almarai-Regular",FontSize=16,ClearButtonVisibility=ClearButtonVisibility.WhileEditing};
    private readonly Editor _message=new(){Placeholder="اكتب تهنئتك أو اختر رسالة جاهزة…",MaxLength=1000,HeightRequest=118,FontFamily="Almarai-Regular",FontSize=15,AutoSize=EditorAutoSizeOption.TextChanges};
    private readonly Entry _sender=new(){Placeholder="اسمك أو توقيعك — اختياري",MaxLength=40,FontFamily="Almarai-Regular",FontSize=15,ClearButtonVisibility=ClearButtonVisibility.WhileEditing};
    private readonly Grid _preview=new(){WidthRequest=300,HeightRequest=300,HorizontalOptions=LayoutOptions.Center,IsClippedToBounds=true,FlowDirection=FlowDirection.RightToLeft};
    private readonly Image _seasonalIllustration = new() { Aspect = Aspect.AspectFit, InputTransparent = true, IsVisible = false };
    private readonly GraphicsView _decoration=new(){InputTransparent=true},_illustration=new(){InputTransparent=true};
    private readonly Label _headline=CardLabel(true),_body=CardLabel(false),_signature=CardLabel(false),_brand=CardLabel(true);
    private readonly Image _logo=new(){Source="mithaqlogo.png",Aspect=Aspect.AspectFit,WidthRequest=23,HeightRequest=23};
    private readonly Label _notice=Ui.Label("",12);
    private string[] _suggestions=[];
    private bool _updating;
    private static Label CardLabel(bool bold)=>new(){FontFamily=bold?"Almarai-Bold":"Almarai-Regular",HorizontalTextAlignment=TextAlignment.Center,VerticalTextAlignment=TextAlignment.Center,LineBreakMode=LineBreakMode.WordWrap,FontAutoScalingEnabled=false,FlowDirection=FlowDirection.RightToLeft};
    public GreetingCardPage(string? category=null,string? initialMessage=null)
    {
        Ui.Page(this,"بطاقات المعايدة");_notice.TextColor=Ui.Gold;_notice.IsVisible=false;
        foreach(var input in new[]{_title,_sender}){input.FlowDirection=FlowDirection.LeftToRight;input.HorizontalTextAlignment=TextAlignment.End;Ui.ThemeProperty(input,Entry.TextColorProperty,"AppInk");Ui.ThemeProperty(input,Entry.PlaceholderColorProperty,"AppMuted");}
        _message.FlowDirection=FlowDirection.LeftToRight;_message.HorizontalTextAlignment=TextAlignment.End;
        Ui.ThemeProperty(_message,Editor.TextColorProperty,"AppInk");Ui.ThemeProperty(_message,Editor.PlaceholderColorProperty,"AppMuted");
        _occasion.ItemsSource=GreetingCatalog.Occasions.Select(x=>x.Name).ToArray();_occasion.SelectedIndex=Array.IndexOf(GreetingCatalog.Occasions,GreetingCatalog.ForCategory(category));
        _preset.ItemsSource=GreetingCatalog.Presets.Select(x=>x.Name).ToArray();_preset.SelectedIndex=0;
        _art.ItemsSource=GreetingCatalog.ArtNames;_art.SelectedIndex=Current.Art;
        _frame.ItemsSource=GreetingCatalog.FrameNames;_frame.SelectedIndex=0;
        _palette.ItemsSource=GreetingCatalog.Palettes.Select(x=>x.Name).ToArray();_palette.SelectedIndex=0;
        _title.Text=Current.Titles[0];_message.Text=initialMessage??GreetingCatalog.Messages(Current).FirstOrDefault()??"";
        var cardContent=new Grid{Padding=new Thickness(24,10),RowDefinitions={new(new GridLength(5,GridUnitType.Star)),new(new GridLength(23,GridUnitType.Star)),new(new GridLength(17,GridUnitType.Star)),new(new GridLength(34,GridUnitType.Star)),new(new GridLength(8,GridUnitType.Star)),new(new GridLength(10,GridUnitType.Star)),new(new GridLength(3,GridUnitType.Star))}};
        cardContent.Add(_illustration,0,1);cardContent.Add(_seasonalIllustration,0,1);cardContent.Add(_headline,0,2);cardContent.Add(_body,0,3);cardContent.Add(_signature,0,4);
        _brand.Text="الميثاق";var branding=new HorizontalStackLayout{Spacing=5,HorizontalOptions=LayoutOptions.Center,VerticalOptions=LayoutOptions.Center,FlowDirection=FlowDirection.RightToLeft};branding.Add(_logo);branding.Add(_brand);cardContent.Add(branding,0,5);
        _preview.Add(_decoration);_preview.Add(cardContent);SemanticProperties.SetDescription(_preview,"معاينة بطاقة المعايدة مع شعار الميثاق واسمه");
        var previewFrame=Ui.Card(_preview);previewFrame.Padding=5;previewFrame.HorizontalOptions=LayoutOptions.Center;
        var ready=Ui.Stack(Ui.Label("المناسبة",12,true),_occasion,Ui.Label("القالب الجاهز",12,true),_preset);ready.Spacing=5;
        var words=Ui.Stack(_titles,InputFrame(_title),_messages,MessageFrame(),InputFrame(_sender));words.Spacing=6;
        var styling=Ui.Stack(Ui.Label("الرسمة",12,true),_art,Ui.Label("الإطار",12,true),_frame,Ui.Label("الألوان",12,true),_palette);styling.Spacing=5;
        var panels=new[]{ready,words,styling};
        foreach(var panel in panels){panel.HorizontalOptions=LayoutOptions.Fill;panel.Margin=new Thickness(12,4);foreach(var label in panel.Children.OfType<Label>()){label.FlowDirection=FlowDirection.LeftToRight;label.HorizontalTextAlignment=TextAlignment.End;label.HorizontalOptions=LayoutOptions.Fill;}}
        var panelHost=new Grid();for(var i=0;i<panels.Length;i++){panels[i].IsVisible=i==0;panelHost.Add(panels[i]);}
        var tools=new ScrollView{Content=panelHost,FlowDirection=FlowDirection.LeftToRight,HorizontalOptions=LayoutOptions.Fill};
        tools.SizeChanged+=(_,_)=>{if(tools.Width>24)foreach(var panel in panels)panel.WidthRequest=tools.Width-24;};
        var tabs=new Grid{ColumnDefinitions={new(GridLength.Star),new(GridLength.Star),new(GridLength.Star)},ColumnSpacing=6,Padding=new Thickness(12,4)};
        var choices=new List<Button>();
        for(var i=0;i<3;i++){var index=i;var button=Ui.Button(new[]{"القالب","النص","التصميم"}[i],()=>{_title.Unfocus();_message.Unfocus();_sender.Unfocus();for(var j=0;j<panels.Length;j++)panels[j].IsVisible=j==index;foreach(var item in choices)Ui.StyleChoice(item,item==choices[index]);},true);button.FontSize=13;button.MinimumHeightRequest=36;button.Padding=new Thickness(6,4);choices.Add(button);Ui.StyleChoice(button,i==0);tabs.Add(button,i);}
        var share=Ui.AsyncButton("مشاركة البطاقة",ShareAsync);var large=Ui.AsyncButton("عرض كامل",ShowLargeAsync,true);var close=Ui.AsyncButton("إغلاق",()=>Navigation.PopModalAsync(),true);
        foreach(var button in new[]{share,large,close}){button.FontSize=12;button.Padding=new Thickness(5,4);button.MinimumHeightRequest=38;}
        var footer=new Grid{ColumnDefinitions={new(new GridLength(1.4,GridUnitType.Star)),new(GridLength.Star),new(new GridLength(.7,GridUnitType.Star))},ColumnSpacing=6,Padding=new Thickness(12,6)};footer.Add(share);footer.Add(large,1);footer.Add(close,2);
        var layout=new Grid{RowDefinitions={new(GridLength.Auto),new(GridLength.Auto),new(GridLength.Auto),new(GridLength.Star),new(GridLength.Auto)},RowSpacing=3};layout.Add(previewFrame);layout.Add(_notice,0,1);layout.Add(tabs,0,2);layout.Add(tools,0,3);layout.Add(footer,0,4);Content=layout;
        _title.TextChanged+=(_,_)=>Refresh();_message.TextChanged+=(_,_)=>Refresh();_sender.TextChanged+=(_,_)=>Refresh();
        var previousOccasion=Current;
        _occasion.SelectedIndexChanged+=(_,_)=>{if(_updating)return;var next=Current;if(_title.Text==previousOccasion.Titles[0])_title.Text=next.Titles[0];if(_message.Text==GreetingCatalog.Messages(previousOccasion).FirstOrDefault())_message.Text=GreetingCatalog.Messages(next).FirstOrDefault();previousOccasion=next;_art.SelectedIndex=next.Art;PopulateSuggestions();Refresh();};
        _preset.SelectedIndexChanged+=(_,_)=>{if(_updating||_preset.SelectedIndex<0)return;_updating=true;var preset=GreetingCatalog.Presets[_preset.SelectedIndex];_palette.SelectedIndex=preset.Palette;_frame.SelectedIndex=preset.Frame;_art.SelectedIndex=preset.Art<0?Current.Art:preset.Art;_updating=false;Refresh();};
        foreach(var picker in new[]{_art,_frame,_palette})picker.SelectedIndexChanged+=(_,_)=>{if(!_updating)Refresh();};
        _titles.SelectedIndexChanged+=(_,_)=>{if(!_updating&&_titles.SelectedIndex>=0)_title.Text=Current.Titles[_titles.SelectedIndex];};
        _messages.SelectedIndexChanged+=(_,_)=>{if(!_updating&&_messages.SelectedIndex>=0)_message.Text=_suggestions[_messages.SelectedIndex];};
        SizeChanged+=(_,_)=>{var side=Math.Min(240,Math.Min(Width-44,Math.Max(150,Height*.34)));if(Math.Abs(_preview.WidthRequest-side)>.5){_preview.WidthRequest=_preview.HeightRequest=side;Refresh();}};
        PopulateSuggestions();Refresh();
    }
    private GreetingOccasion Current=>GreetingCatalog.Occasions[Math.Max(0,_occasion.SelectedIndex)];
    private void PopulateSuggestions()
    {
        _updating=true;_titles.ItemsSource=Current.Titles;_titles.SelectedIndex=-1;_suggestions=GreetingCatalog.Messages(Current);
        _messages.ItemsSource=_suggestions.Select((x,i)=>$"{i+1}. {x}").ToArray();_messages.Title=$"اختيار رسالة جاهزة ({_suggestions.Length})";_messages.SelectedIndex=-1;_updating=false;
    }
    private void Refresh()
    {
        if(_palette.SelectedIndex<0||_frame.SelectedIndex<0||_art.SelectedIndex<0)return;
        var colors=GreetingCatalog.Palettes[_palette.SelectedIndex];var ink=Color.FromArgb(colors.Ink);var accent=Color.FromArgb(colors.Accent);var side=_preview.WidthRequest;
        var seasonalArt = SeasonalAppearance.GreetingArtwork(_art.SelectedIndex);
        _illustration.IsVisible = seasonalArt is null; _seasonalIllustration.IsVisible = seasonalArt is not null; _seasonalIllustration.Source = seasonalArt;
        _preview.BackgroundColor=Color.FromArgb(colors.Paper);_decoration.Drawable=new GreetingArt(_frame.SelectedIndex,colors,true);_illustration.Drawable=new GreetingArt(_art.SelectedIndex,colors);_decoration.Invalidate();_illustration.Invalidate();
        _headline.Text=_title.Text??"";_body.Text=_message.Text??"";_signature.Text=_sender.Text??"";
        foreach(var label in new[]{_headline,_body,_signature,_brand})label.TextColor=ink;
        var titleLength=new StringInfo(_headline.Text).LengthInTextElements;var bodyLength=new StringInfo(_body.Text).LengthInTextElements;
        _headline.FontSize=side*(titleLength>24?.069:.086);_body.FontSize=side*Math.Clamp(.046-bodyLength/22000d,.029,.044);
        _signature.FontSize=side*.034;_signature.TextColor=accent;_brand.FontSize=side*.039;_logo.WidthRequest=_logo.HeightRequest=side*.073;
        _notice.IsVisible=false;
    }
    private static Border Section(string title,params View[] controls)
    {
        var body=Ui.Stack(Ui.Label(title,16,true));body.Spacing=9;foreach(var control in controls)body.Add(control);var card=Ui.Card(body);card.Padding=12;card.Margin=0;return card;
    }
    private static Border InputFrame(View view){var frame=Ui.Card(view);frame.Padding=new Thickness(8,3);frame.Margin=0;frame.StrokeThickness=.8;return frame;}
    private Border MessageFrame()
    {
        var clear=Ui.Icon("\uf00d","مسح رسالة البطاقة",()=>{_message.Text="";_message.Focus();return Task.CompletedTask;});clear.WidthRequest=clear.MinimumWidthRequest=34;clear.HeightRequest=clear.MinimumHeightRequest=34;clear.VerticalOptions=LayoutOptions.Start;
        void Update()=>clear.IsVisible=!string.IsNullOrEmpty(_message.Text);_message.TextChanged+=(_,_)=>Update();Update();
        var row=new Grid{FlowDirection=FlowDirection.LeftToRight,ColumnDefinitions={new(34),new(GridLength.Star)},ColumnSpacing=3};row.Add(clear);row.Add(_message,1);return InputFrame(row);
    }
    private async Task<string?> ExportAsync()
    {
        _title.Unfocus();_message.Unfocus();_sender.Unfocus();
        if(string.IsNullOrWhiteSpace(_title.Text)){Notice("اكتب عنوانًا للبطاقة أولًا");return null;}
        var titleBounds=_headline.Bounds;var bodyBounds=_body.Bounds;
        var titleHeight=((IView)_headline).Measure(titleBounds.Width,double.PositiveInfinity).Height;var bodyHeight=((IView)_body).Measure(bodyBounds.Width,double.PositiveInfinity).Height;
        ((IView)_headline).Arrange(titleBounds);((IView)_body).Arrange(bodyBounds);
        if(titleHeight>_headline.Height+1||bodyHeight>_body.Height+1){Notice("النص أطول من مساحة البطاقة. اختصره قليلًا ليظهر كاملًا بوضوح.");return null;}
        for(var i=0;i<20&&(_logo.IsLoading||_seasonalIllustration.IsLoading);i++)await Task.Delay(50);
        var image=await _preview.CaptureAsync();if(image is null){Notice("تعذّر تجهيز البطاقة الآن. أعد المحاولة بعد ظهور المعاينة.");return null;}
        var directory=Path.Combine(FileSystem.CacheDirectory,"greeting-card");Directory.CreateDirectory(directory);
        var path=Path.Combine(directory,"almithaq-greeting.png");using(var file=File.Create(path))await image.CopyToAsync(file,Microsoft.Maui.Media.ScreenshotFormat.Png);
        return path;
    }
    private void Notice(string text){_notice.Text=text;_notice.IsVisible=true;}
    private async Task ShareAsync(){if(await ExportAsync() is {} path)await ShareImageAsync(path,this);}
    private async Task ShareImageAsync(string path,ContentPage host)
    {
        await Share.Default.RequestAsync(new ShareFileRequest("بطاقة معايدة من الميثاق",new ShareFile(path,"image/png")));
    }
    private async Task ShowLargeAsync()
    {
        if(await ExportAsync() is not {} path)return;
        var page=new ContentPage();Ui.Page(page,"بطاقتك جاهزة");var snapshot=await File.ReadAllBytesAsync(path);var image=new Image{Source=ImageSource.FromStream(()=>new MemoryStream(snapshot)),Aspect=Aspect.AspectFit};
        var footer=Ui.Stack(Ui.AsyncButton("مشاركة البطاقة",()=>ShareImageAsync(path,page)),Ui.AsyncButton("العودة للتعديل",()=>page.Navigation.PopModalAsync(),true));footer.Padding=12;
        var body=new Grid{RowDefinitions={new(GridLength.Star),new(GridLength.Auto)}};body.Add(image);body.Add(footer,0,1);page.Content=body;
        await Navigation.PushModalAsync(new NavigationPage(page){BarBackgroundColor=Ui.Green,BarTextColor=Colors.White,FlowDirection=FlowDirection.RightToLeft});
    }
}
