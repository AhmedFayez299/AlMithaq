using AlMithaq.Core.Abstractions;
using AlMithaq.Core.Logic;
using AlMithaq.Features.Hadith;
using AlMithaq.Shared.Controls;
namespace AlMithaq.Features.Kinship;

public sealed class KinshipPage:ContentPage
{
    private KinshipState _state=new();
    private readonly VerticalStackLayout _header=new(){Spacing=7,Padding=new Thickness(12,8,12,4)};
    private readonly CollectionView _list=new(){SelectionMode=SelectionMode.None,ItemSizingStrategy=ItemSizingStrategy.MeasureAllItems};
    private readonly SearchBar _search=new(){Placeholder="ابحث في الرسائل…",FontFamily="Almarai-Regular",FontSize=14,IsVisible=false};
    private readonly Label _status=Ui.Label("",12);
    private int _tab;
    private string _category="friday",_tag="الكل";
    private bool _active;
    private Button? _favoriteTab;
    private readonly HorizontalStackLayout _categories=new(){Spacing=7,FlowDirection=FlowDirection.LeftToRight};
    private readonly VerticalStackLayout _filters=new(){Spacing=6};
    private string? _suggestionId;
    private double _textZoom=1;
    private readonly List<(WeakReference<Label> Label,double Size)> _zoomLabels=[];
    private readonly Button _resetZoom=Ui.Button("حجم النص 100٪",()=>{},true);
    private Label ZoomLabel(string text,double size,bool bold=false)
    {
        var label=Ui.Label(text,size*_textZoom,bold);_zoomLabels.Add((new(label),size));return label;
    }
    private void SetTextZoom(double factor)
    {
        _textZoom=Math.Clamp(_textZoom*factor,1,1.8);
        for(var i=_zoomLabels.Count-1;i>=0;i--)
            if(_zoomLabels[i].Label.TryGetTarget(out var label))label.FontSize=_zoomLabels[i].Size*_textZoom;else _zoomLabels.RemoveAt(i);
        _resetZoom.IsVisible=_textZoom>1.01;
    }
    public KinshipPage(IAppNavigator navigator)
    {
        Ui.Page(this,"صلة الرحم");
        Ui.ThemeProperty(_search,SearchBar.TextColorProperty,"AppInk");Ui.ThemeProperty(_search,SearchBar.PlaceholderColorProperty,"AppMuted");
        _search.TextChanged+=(_,_)=>RenderItems();
        _resetZoom.IsVisible=false;_resetZoom.FontSize=12;_resetZoom.MinimumHeightRequest=32;_resetZoom.Clicked+=(_,_)=>SetTextZoom(1/_textZoom);
#if ANDROID
        AlMithaq.Platforms.Android.CollectionPinch.Attach(_list,SetTextZoom);
#else
        var pinch=new PinchGestureRecognizer();pinch.PinchUpdated+=(_,e)=>{if(e.Status==GestureStatus.Running)SetTextZoom(e.Scale);};_list.GestureRecognizers.Add(pinch);
#endif
        _status.IsVisible=false;_status.PropertyChanged+=(_,e)=>{if(e.PropertyName==nameof(Label.Text))_status.IsVisible=!string.IsNullOrWhiteSpace(_status.Text);};
        _list.ItemTemplate=new DataTemplate(()=>new ContentView());
        _list.EmptyView=Ui.SearchEmptyView("لا توجد عناصر هنا. أضف ما يناسبك أو غيّر الفلتر.",14);
        var layout=new Grid{RowDefinitions={new(GridLength.Auto),new(GridLength.Star)}};
        layout.Add(_header);layout.Add(_list,0,1);Content=layout;
    }
    protected override void OnAppearing()
    {
        base.OnAppearing();_active=true;ApplyRequest();KinshipCoordinator.Refresh();
    }
    public void ApplyRequest()
    {
        if(Navigation.ModalStack.Count>0)return;
        try
        {
            var request=Preferences.Get("kinship.category.request","");
            if(request.Length>0){Preferences.Remove("kinship.category.request");if(request=="relatives")_tab=1;else{_tab=0;_category=request;}}
            _state=KinshipStore.Load();if(request.Length>0&&request!="relatives")_suggestionId=KinshipStore.Suggested(_state,request,DateTime.Today)?.Id;Render();
            var relativeId=Preferences.Get("kinship.relative.request","");
            if(relativeId.Length>0){Preferences.Remove("kinship.relative.request");var person=_state.Relatives.FirstOrDefault(x=>x.Id==relativeId);if(person is not null)Dispatcher.Dispatch(async()=>{if(_active&&Navigation.ModalStack.Count==0)await OpenRelativeMessageAsync(person);});else _status.Text="هذا القريب لم يعد موجودًا في القائمة.";}
        }
        catch(Exception ex){_header.Clear();_header.Add(Ui.Label(ex.Message,15));}
    }
    protected override void OnDisappearing(){_active=false;base.OnDisappearing();}
    private static Border Card(View view){var card=Ui.Card(view);card.Padding=new Thickness(13,11);card.Margin=new Thickness(12,6);return card;}
    private void Render()
    {
        _header.Clear();_search.Placeholder=_tab==1?"ابحث باسم القريب أو صلة القرابة…":_tab==2?"ابحث في الرسائل المفضلة…":"ابحث في الرسائل…";
        var title=Ui.Stack(Ui.Label("قربٌ يبدأ بسؤال",16,true),Ui.Label("كلمة طيبة لمن تحب",11));title.Spacing=3;
        var top=new Grid{ColumnDefinitions={new(GridLength.Star),new(42),new(34),new(34),new(104)},ColumnSpacing=3};top.Add(title);
        var add=Ui.Icon("\uf067","إضافة رسالة أو قريب",()=>_tab==1?EditRelativeAsync():EditMessageAsync());
        add.Text=_tab==1?"إضافة قريب +":"إضافة رسالة +";SemanticProperties.SetDescription(add,_tab==1?"إضافة قريب":"إضافة رسالة");add.FontFamily="Almarai-Regular";add.TextColor=Colors.White;add.BackgroundColor=Ui.Green;add.CornerRadius=12;add.Padding=0;add.FontSize=22;
        var reminders=Ui.Icon("\uf0f3","تذكيرات صلة الرحم",RemindersAsync);
        var find=Ui.Icon("\uf002","البحث في صلة الرحم",()=>{_search.IsVisible=!_search.IsVisible;if(_search.IsVisible)_search.Focus();else _search.Text="";return Task.CompletedTask;});
        foreach(var b in new[]{add,reminders,find}){b.WidthRequest=b.MinimumWidthRequest=38;b.HeightRequest=b.MinimumHeightRequest=38;if(b!=add)b.FontSize=18;}
        add.WidthRequest=add.MinimumWidthRequest=104;add.HeightRequest=add.MinimumHeightRequest=36;add.FontSize=12;add.CornerRadius=11;add.VerticalOptions=LayoutOptions.Center;
        top.Add(add,4);top.Add(reminders,2);top.Add(find,3);var cards=new Grid{WidthRequest=42,HeightRequest=42};cards.Add(new GraphicsView{Drawable=new GreetingLauncher(),InputTransparent=true});var open=Ui.AsyncButton("",()=>OpenCardsAsync(_category));open.BackgroundColor=Colors.Transparent;open.BorderWidth=0;open.Padding=0;open.MinimumHeightRequest=42;SemanticProperties.SetDescription(open,"بطاقات المعايدة");cards.Add(open);top.Add(cards,1);_header.Add(top);
        var tabs=new Grid{ColumnDefinitions={new(GridLength.Star),new(GridLength.Star),new(GridLength.Star)},ColumnSpacing=5};
        for(var i=0;i<3;i++)
        {
            var mode=i;var button=Ui.Button(i==0?"الرسائل":i==1?"أقاربي":$"المفضلة ({_state.Favorites.Count})",()=>{_tab=mode;_tag="الكل";_search.Text="";Render();},true);
            button.FontSize=13;button.Padding=new Thickness(3,5);button.MinimumHeightRequest=40;Ui.StyleChoice(button,_tab==i);tabs.Add(button,i);if(i==2)_favoriteTab=button;
        }
        _header.Add(tabs);
        if(_tab==0){_header.Add(_filters);UpdateFilters();}


        if(_tab==1)
        {
            _header.Add(Ui.Label("لكل قريب موعده المستقل. سجّل التواصل بعد حصوله لتجديد موعده القادم.",12));
        }
        _header.Add(Ui.SearchField(_search));_header.Add(_status);_header.Add(_resetZoom);RenderItems();
    }
    private void UpdateFilters()
    {
        _filters.Clear();
        var categories=KinshipCatalog.Categories.Append(("mine","رسائلي")).ToArray();
        var category=new ChoicePicker{Title="المناسبة",ItemsSource=categories.Select(x=>x.Item2).ToArray(),SelectedIndex=Array.FindIndex(categories,x=>x.Item1==_category)};
        var tags=new[]{"الكل"}.Concat(KinshipStore.All(_state).Where(m=>_category=="mine"?m.Id.StartsWith("u-"):m.Category==_category).Select(m=>m.Tag).Distinct()).Distinct().ToArray();
        var tag=new ChoicePicker{Title="نوع الرسالة",ItemsSource=tags,SelectedIndex=Math.Max(0,Array.IndexOf(tags,_tag))};
        category.SelectedIndexChanged+=(_,_)=>{if(category.SelectedIndex<0)return;_category=categories[category.SelectedIndex].Item1;_tag="الكل";UpdateFilters();RenderItems();};
        tag.SelectedIndexChanged+=(_,_)=>{if(tag.SelectedIndex<0)return;_tag=tags[tag.SelectedIndex];RenderItems();};
        var row=new Grid{ColumnDefinitions={new(GridLength.Star),new(GridLength.Star)},ColumnSpacing=7};row.Add(category);row.Add(tag,1);_filters.Add(row);
    }

    private static void PrepareStrip(ScrollView strip,HorizontalStackLayout content)
    {
#if ANDROID
        void NativeDirection()
        {
            if(strip.Handler?.PlatformView is global::Android.Views.View native)
            {
                void Apply(global::Android.Views.View view)
                {
                    view.LayoutDirection=global::Android.Views.LayoutDirection.Ltr;
                    if(view is global::Android.Views.ViewGroup group)
                        for(var i=0;i<group.ChildCount;i++)if(group.GetChildAt(i) is {} child)Apply(child);
                }
                Apply(native);
            }
        }
        strip.HandlerChanged+=(_,_)=>NativeDirection();
#endif
        strip.Loaded+=(_,_)=>strip.Dispatcher.DispatchDelayed(TimeSpan.FromMilliseconds(100),async()=>
        {
#if ANDROID
            NativeDirection();
#endif
            await strip.ScrollToAsync(Math.Max(0,content.Width-strip.Width),0,false);
        });
    }
    private static Border MessageField(Editor editor)
    {
        var clear=Ui.Icon("\uf00d","مسح نص الرسالة بالكامل",()=>{editor.Text="";editor.Focus();return Task.CompletedTask;});
        clear.WidthRequest=clear.MinimumWidthRequest=36;clear.HeightRequest=clear.MinimumHeightRequest=36;clear.FontSize=16;
        clear.VerticalOptions=LayoutOptions.Start;clear.HorizontalOptions=LayoutOptions.Center;
        void Update()=>clear.IsVisible=!string.IsNullOrEmpty(editor.Text);
        editor.TextChanged+=(_,_)=>Update();Update();
        var row=new Grid{ColumnDefinitions={new(GridLength.Star),new(36)},ColumnSpacing=3,FlowDirection=FlowDirection.RightToLeft};
        row.Add(editor);row.Add(clear,1);return Field(row);
    }
    private static Border Field(View content)
    {
        var border=new Border{Content=content,Padding=new Thickness(10,5),StrokeThickness=.8,StrokeShape=new Microsoft.Maui.Controls.Shapes.RoundRectangle{CornerRadius=12}};
        Ui.ThemeProperty(border,Border.StrokeProperty,"HomeStrokeBrush");Ui.ThemeProperty(border,Border.BackgroundColorProperty,"HomeCard");return border;
    }
    private void RenderItems()
    {
        if(!_active)return;var query=ArabicSearch.Normalize(_search.Text??"");
        if(_tab==1)
        {
            _list.ItemTemplate=new DataTemplate(()=>{var host=new ContentView();host.BindingContextChanged+=(_,_)=>{if(host.BindingContext is RelativeReminder person)host.Content=RelativeCard(person);};return host;});
            _list.ItemsSource=_state.Relatives.Where(p=>query.Length==0||ArabicSearch.Normalize(p.Name+" "+p.Relation).Contains(query)).OrderBy(p=>p.DueLocal).ToArray();
        }
        else
        {
            _list.ItemTemplate=new DataTemplate(()=>{var host=new ContentView();host.BindingContextChanged+=(_,_)=>{if(host.BindingContext is KinshipMessage message)host.Content=MessageCard(message);};return host;});
            var messages=KinshipStore.All(_state).Where(m=>_tab==2?_state.Favorites.Contains(m.Id):_category=="mine"?m.Id.StartsWith("u-"):m.Category==_category);
            if(_tab==0&&_tag!="الكل")messages=messages.Where(m=>m.Tag==_tag);
            if(query.Length>0)messages=messages.Where(m=>ArabicSearch.Normalize(m.Text+" "+m.Tag+" "+KinshipCatalog.Title(m.Category)).Contains(query));
            _list.ItemsSource=messages.OrderByDescending(m=>m.Id==_suggestionId).ToArray();
        }
    }
    private View MessageCard(KinshipMessage message)
    {
        var heading=ZoomLabel((message.Category=="dua"?"🤲 ":message.Category is "parents" or "general"?"🌿 ":"✦ ")+KinshipCatalog.Title(message.Category)+" · "+message.Tag+(message.Id==_suggestionId?" · مقترحة لك":""),12,true);heading.TextColor=Ui.Gold;
        var body=ZoomLabel(message.Text,16);body.LineHeight=1.35;
        var heart=new FavoriteHeart{Subject="الرسالة",IsFavorite=_state.Favorites.Contains(message.Id)};
        heart.Clicked+=(_,_)=>{KinshipStore.ToggleFavorite(message.Id);_state=KinshipStore.Load();heart.IsFavorite=_state.Favorites.Contains(message.Id);if(_favoriteTab is not null)_favoriteTab.Text=$"المفضلة ({_state.Favorites.Count})";if(_tab==2)RenderItems();};
        var copyNoticeVersion=0;
        var copied=Ui.Label("تم نسخ الرسالة",12,true);copied.TextColor=Ui.Gold;copied.IsVisible=false;copied.HorizontalTextAlignment=TextAlignment.Center;
        var copy=Ui.Icon("\uf0c5","نسخ الرسالة",async()=>
        {
            await Clipboard.Default.SetTextAsync(message.Text);var version=++copyNoticeVersion;copied.IsVisible=true;
            Dispatcher.DispatchDelayed(TimeSpan.FromSeconds(3),()=>{if(version==copyNoticeVersion)copied.IsVisible=false;});
        });
        var share=Ui.Icon("\uf1e0","مشاركة الرسالة",()=>Share.Default.RequestAsync(new ShareTextRequest{Title="صلة الرحم",Text=message.Text}));
        foreach(var b in new[]{copy,share}){b.WidthRequest=b.MinimumWidthRequest=34;b.HeightRequest=b.MinimumHeightRequest=38;b.FontSize=16;}
        var send=Ui.AsyncButton("إرسال عبر واتساب",()=>WhatsAppAsync(message.Text));send.FontSize=12;send.Padding=new Thickness(5,4);send.MinimumHeightRequest=36;
        var cardIcon=new Grid{WidthRequest=34,HeightRequest=38,VerticalOptions=LayoutOptions.Center};cardIcon.Add(new GraphicsView{Drawable=new GreetingLauncher(),InputTransparent=true});
        var convert=Ui.AsyncButton("",()=>OpenCardsAsync(message.Category,message.Text));convert.BackgroundColor=Colors.Transparent;convert.BorderWidth=0;convert.Padding=0;convert.WidthRequest=convert.MinimumWidthRequest=34;convert.HeightRequest=convert.MinimumHeightRequest=38;SemanticProperties.SetDescription(convert,"تحويل الرسالة إلى بطاقة معايدة");cardIcon.Add(convert);
        var actions=new Grid{ColumnDefinitions={new(GridLength.Star),new(34),new(34),new(34),new(34)},ColumnSpacing=3};actions.Add(send);actions.Add(heart,1);actions.Add(copy,2);actions.Add(cardIcon,3);actions.Add(share,4);
        var caption=Ui.Label(message.Id.StartsWith("u-")?"رسالة شخصية محفوظة على جهازك":message.Category=="dua"?"دعاء عام؛ لا يُنسب إلى النبي ﷺ":"صياغة اجتماعية، وليست حديثًا نبويًا",11);Ui.ThemeProperty(caption,Label.TextColorProperty,"AppMuted");
        var content=message.Category=="dua"?Ui.Stack(heading,body,caption,actions,copied):Ui.Stack(heading,body,actions,copied);
        if(message.Id.StartsWith("u-"))
        {
            var edit=Ui.AsyncButton("تعديل رسالتي",()=>EditMessageAsync(message),true);
            var delete=Ui.AsyncButton("حذف رسالتي",async()=>{if(await DisplayAlertAsync("حذف الرسالة","هل تريد حذف رسالتك؟","حذف","إلغاء")){KinshipStore.DeleteMessage(message.Id);_state=KinshipStore.Load();Render();}},true);
            foreach(var button in new[]{edit,delete}){button.FontSize=12;button.MinimumHeightRequest=34;button.Padding=new Thickness(8,3);}
            var row=new Grid{ColumnDefinitions={new(GridLength.Star),new(GridLength.Star)},ColumnSpacing=7};row.Add(edit);row.Add(delete,1);content.Add(row);
        }
        return Card(content);
    }
    private Task OpenCardsAsync(string? category=null,string? text=null)=>Navigation.PushModalAsync(new NavigationPage(new GreetingCardPage(category,text)){BarBackgroundColor=Ui.Green,BarTextColor=Colors.White,FlowDirection=FlowDirection.RightToLeft});
    private async Task WhatsAppAsync(string message,string phone="")
    {
        var target="whatsapp://send?text="+Uri.EscapeDataString(message)+(phone.Length>0?"&phone="+Uri.EscapeDataString(phone.TrimStart('+')):"");
        try{if(await Launcher.Default.OpenAsync(new Uri(target)))return;}catch(Exception ex){System.Diagnostics.Debug.WriteLine(ex);}
        await Share.Default.RequestAsync(new ShareTextRequest{Title="صلة الرحم",Text=message});
    }
    private async Task ModalAsync(string title,View content,View? action=null)
    {
        var page=new ContentPage();Ui.Page(page,title);var close=Ui.AsyncButton("إغلاق",()=>page.Navigation.PopModalAsync(),true);
        if(action is null){var stack=Ui.Stack(content,close);stack.Padding=16;stack.Spacing=12;page.Content=new ScrollView{Content=stack};}
        else{var footer=new Grid{ColumnDefinitions={new(new GridLength(2,GridUnitType.Star)),new(GridLength.Star)},ColumnSpacing=8,Padding=new Thickness(12,6)};footer.Add(action);footer.Add(close,1);foreach(var button in footer.Children.OfType<Button>()){button.FontSize=13;button.Padding=new Thickness(8,5);button.MinimumHeightRequest=40;}var layout=new Grid{RowDefinitions={new(GridLength.Star),new(GridLength.Auto)}};content.Margin=new Thickness(12,8);var viewport=new ScrollView{Content=content,FlowDirection=FlowDirection.LeftToRight};viewport.SizeChanged+=(_,_)=>{if(viewport.Width>24)content.WidthRequest=viewport.Width-24;};layout.Add(viewport);layout.Add(footer,0,1);page.Content=layout;}
        await Navigation.PushModalAsync(new NavigationPage(page){BarBackgroundColor=Ui.Green,BarTextColor=Colors.White,FlowDirection=FlowDirection.RightToLeft});
    }
    private async Task EditMessageAsync(KinshipMessage? old=null)
    {
        var category=new ChoicePicker{Title="قسم الرسالة",ItemsSource=KinshipCatalog.Categories.Select(c=>c.Title).ToArray(),SelectedIndex=Math.Max(0,Array.FindIndex(KinshipCatalog.Categories,c=>c.Id==(old?.Category??(_category=="mine"?"general":_category))))};
        var editor=new Editor{Text=old?.Text??"",Placeholder="اكتب رسالة لطيفة لأهلك…",MaxLength=3000,HeightRequest=175,FontFamily="Almarai-Regular",FontSize=16,AutoSize=EditorAutoSizeOption.TextChanges};Ui.ThemeProperty(editor,Editor.TextColorProperty,"AppInk");
        var error=Ui.Label("",12);error.TextColor=Ui.Gold;
        var save=Ui.AsyncButton("حفظ الرسالة",async()=>{
            if(string.IsNullOrWhiteSpace(editor.Text)){error.Text="اكتب نص الرسالة أولًا";return;}
            var state=KinshipStore.Load();var id=old?.Id.StartsWith("u-")==true?old.Id:"u-"+Guid.NewGuid().ToString("N");
            var item=new KinshipMessage(id,KinshipCatalog.Categories[category.SelectedIndex].Id,"رسالة شخصية",editor.Text.Trim());state.Messages.RemoveAll(m=>m.Id==id);state.Messages.Add(item);
            try{KinshipStore.Save(state);}catch(ArgumentException ex){error.Text=ex.Message;return;}
            _state=state;_category="mine";_tab=0;_search.Text="";await Navigation.PopModalAsync();Render();
        });
        await ModalAsync(old?.Id.StartsWith("u-")==true?"تعديل رسالتي":"رسالة جديدة",Ui.Stack(Ui.Label("القسم",14,true),category,Ui.Label("نص الرسالة",14,true),MessageField(editor),error,save));
    }
    private View RelativeCard(RelativeReminder person)
    {
        var date=person.DueLocal.Date<=DateTime.Today?"حان وقت التواصل":$"الموعد: {person.DueLocal:dd/MM/yyyy}";
        var last=person.LastContact is {} at?$"آخر تواصل سجّلته: {at:dd/MM/yyyy}":"لم يُسجّل تواصل بعد";
        var complete=Ui.AsyncButton("تواصلت ✓",async()=>{
            if(!await KinshipDialog.ConfirmAsync(this,"تأكيد التواصل","\uf00c",$"هل تواصلت مع {person.Name}؟","سيُسجّل تواصلك اليوم، ويُجدّد الموعد القادم وفق التكرار الذي اخترته.","نعم، تواصلت","ليس بعد"))return;
            var state=KinshipStore.Load();var i=state.Relatives.FindIndex(p=>p.Id==person.Id);if(i<0)return;state.Relatives[i]=KinshipStore.Complete(state.Relatives[i],DateTime.Now);KinshipStore.Save(state);_state=state;KinshipCoordinator.Refresh();_status.Text="تواصل طيب. جُدّد موعدك القادم";RenderItems();
        });complete.FontSize=13;
        var act=Ui.AsyncButton(person.Method,async()=>{
            if(person.Method=="بطاقة معايدة"){await OpenCardsAsync("general",string.IsNullOrWhiteSpace(person.Message)?null:person.Message);return;}
            if(person.Method=="زيارة"){await PopupSheet.AlertAsync(this,"ترتيب زيارة","تواصل مع قريبك وحدّد وقتًا يناسبكما، ثم سجّل الزيارة بعد حصولها.","حسنًا");return;}
            if(person.Method=="مكالمة"){if(person.Phone.Length>0&&PhoneDialer.Default.IsSupported)PhoneDialer.Default.Open(person.Phone);else await PopupSheet.AlertAsync(this,"رقم القريب","أضف رقم قريبك من خيارات التعديل، أو اتصل به بالطريقة التي تناسبك.","حسنًا");return;}
            await OpenRelativeMessageAsync(person);
        },true);act.FontSize=13;
        var actions=new Grid{ColumnDefinitions={new(GridLength.Star),new(GridLength.Star),new(34)},ColumnSpacing=5};actions.Add(complete);actions.Add(act,1);
        var more=Ui.Icon("\uf141","خيارات القريب "+person.Name,async()=>{
            var choice=await PopupSheet.ChooseAsync(this,person.Name,"تعديل","تأجيل للغد","حذف القريب");
            if(choice=="تعديل")await EditRelativeAsync(person);
            if(choice=="تأجيل للغد"){var state=KinshipStore.Load();var i=state.Relatives.FindIndex(p=>p.Id==person.Id);if(i<0)return;state.Relatives[i]=state.Relatives[i] with{DueLocal=DateTime.Today.AddDays(1)+person.DueLocal.TimeOfDay};KinshipStore.Save(state);_state=state;KinshipCoordinator.Refresh();RenderItems();}
            if(choice=="حذف القريب"&&await KinshipDialog.ConfirmAsync(this,"حذف القريب","\uf2ed",$"هل تريد حذف {person.Name}؟","ستُحذف بياناته ورسالته وتذكيره من الميثاق فقط. لا يؤثر ذلك على جهات اتصال الهاتف.","حذف القريب","الاحتفاظ به")){var state=KinshipStore.Load();state.Relatives.RemoveAll(p=>p.Id==person.Id);KinshipStore.Save(state);_state=state;KinshipCoordinator.Refresh();RenderItems();}
        });more.WidthRequest=more.MinimumWidthRequest=34;actions.Add(more,2);
        return Card(Ui.Stack(ZoomLabel(person.Name+" · "+person.Relation,17,true),ZoomLabel(date+" · "+person.Method,14,true),ZoomLabel(last,12),Ui.Label(person.Enabled?"التذكير مفعّل عند حلول الموعد":"بدون إشعار؛ يبقى الموعد ظاهرًا هنا",12),actions));
    }
    private async Task OpenRelativeMessageAsync(RelativeReminder person)
    {
        if(person.Method=="بطاقة معايدة"){await OpenCardsAsync("general",string.IsNullOrWhiteSpace(person.Message)?null:person.Message);return;}
        if(person.Method!="رسالة"){await EditRelativeAsync(person);return;}
        var editor=new Editor{Text=string.IsNullOrWhiteSpace(person.Message)?KinshipStore.Suggested(_state,"general",DateTime.Today)?.Text:person.Message,MaxLength=3000,HeightRequest=145,FontSize=15,FontFamily="Almarai-Regular",FlowDirection=FlowDirection.LeftToRight,HorizontalTextAlignment=TextAlignment.End};Ui.ThemeProperty(editor,Editor.TextColorProperty,"AppInk");
        var notice=Ui.Label("",12);notice.IsVisible=false;
        void Notify(string text){notice.Text=text;notice.IsVisible=true;}
        var save=Ui.AsyncButton("حفظ الرسالة لهذا القريب",()=>{if(string.IsNullOrWhiteSpace(editor.Text)){Notify("اكتب رسالة أو اختر نصًا من المكتبة أولًا.");return Task.CompletedTask;}var state=KinshipStore.Load();var index=state.Relatives.FindIndex(x=>x.Id==person.Id);if(index<0){Notify("هذا القريب لم يعد موجودًا في القائمة.");return Task.CompletedTask;}state.Relatives[index]=state.Relatives[index] with{Message=editor.Text.Trim()};KinshipStore.Save(state);_state=state;Notify("حُفظت الرسالة لهذا القريب.");return Task.CompletedTask;},true);save.FontSize=12;save.MinimumHeightRequest=36;save.Padding=new Thickness(8,4);
        var send=Ui.AsyncButton("إرسال عبر واتساب",async()=>{
            if(string.IsNullOrWhiteSpace(editor.Text)){Notify("اكتب رسالة أو اختر نصًا من المكتبة أولًا.");return;}
            var phone=person.Phone;
            if(phone.Length>0){var host=Navigation.ModalStack.LastOrDefault() is NavigationPage modal&&modal.CurrentPage is ContentPage current?current:this;var choice=await PopupSheet.ChooseAsync(host,"إلى من تريد إرسال الرسالة؟","رقم "+person.Name+" · "+phone,"اختيار مستلمين آخرين في واتساب");if(choice is null)return;if(choice=="اختيار مستلمين آخرين في واتساب")phone="";}
            await WhatsAppAsync(editor.Text.Trim(),phone);
        });
        var destination=Ui.Label(person.Phone.Length>0?"عند الإرسال: اختر رقم القريب المحفوظ أو مستلمين آخرين.":"لم يُضف رقم للقريب؛ ستختار المستلمين عند المشاركة.",12);destination.FlowDirection=FlowDirection.LeftToRight;destination.HorizontalTextAlignment=TextAlignment.End;
        await ModalAsync("رسالة إلى "+person.Name,Ui.Stack(MessageLibrary(editor),MessageField(editor),save,notice,destination),send);
    }
    private View MessageLibrary(Editor editor)
    {
        var categories=KinshipCatalog.Categories.Append(("mine","رسائلي")).ToArray();
        var category=new ChoicePicker{Title="قسم الرسائل",ItemsSource=categories.Select(x=>x.Item2).ToArray()};
        var tags=new ChoicePicker{Title="نوع الرسالة"};var messages=new ChoicePicker{Title="اختر رسالة جاهزة"};
        foreach(var picker in new[]{category,tags,messages})picker.UseCompactLayout();
        KinshipMessage[] choices=[];var updating=false;
        void RefreshMessages(){if(updating)return;var id=categories[Math.Max(0,category.SelectedIndex)].Item1;var tag=tags.SelectedItem as string??"الكل";choices=KinshipStore.All(_state).Where(m=>(id=="mine"?m.Id.StartsWith("u-"):m.Category==id)&&(tag=="الكل"||m.Tag==tag)).ToArray();updating=true;messages.ItemsSource=choices.Select(x=>x.Text).ToArray();messages.Title=choices.Length>0?$"اختر رسالة جاهزة ({choices.Length})":"لا توجد رسائل في هذا القسم";messages.SelectedIndex=-1;updating=false;}
        void RefreshTags(){updating=true;var id=categories[Math.Max(0,category.SelectedIndex)].Item1;tags.ItemsSource=new[]{"الكل"}.Concat(KinshipStore.All(_state).Where(m=>id=="mine"?m.Id.StartsWith("u-"):m.Category==id).Select(m=>m.Tag).Distinct()).ToArray();tags.SelectedIndex=0;updating=false;RefreshMessages();}
        category.SelectedIndexChanged+=(_,_)=>{if(!updating)RefreshTags();};tags.SelectedIndexChanged+=(_,_)=>RefreshMessages();messages.SelectedIndexChanged+=(_,_)=>{if(!updating&&messages.SelectedIndex>=0)editor.Text=choices[messages.SelectedIndex].Text;};
        var initial=KinshipStore.All(_state).FirstOrDefault(m=>m.Text==editor.Text)?.Category??"general";category.SelectedIndex=Math.Max(0,Array.FindIndex(categories,x=>x.Item1==initial));
        var row=new Grid{FlowDirection=FlowDirection.RightToLeft,ColumnDefinitions={new(GridLength.Star),new(GridLength.Star)},ColumnSpacing=8};row.Add(category);row.Add(tags,1);
        var heading=Ui.Label("اختر من المكتبة أو اكتب رسالتك",14,true);heading.FlowDirection=FlowDirection.LeftToRight;heading.HorizontalTextAlignment=TextAlignment.End;var body=Ui.Stack(heading,row,messages);body.Spacing=7;return body;
    }
    private async Task EditRelativeAsync(RelativeReminder? old=null)
    {
        var name=new Entry{Text=old?.Name??"",Placeholder="اسم القريب",MaxLength=80,FontSize=16};Ui.ThemeProperty(name,Entry.TextColorProperty,"AppInk");
        name.FlowDirection=FlowDirection.LeftToRight;name.HorizontalTextAlignment=TextAlignment.End;name.ClearButtonVisibility=ClearButtonVisibility.WhileEditing;
        var message=new Editor{Text=old?.Message??"",Placeholder="رسالة لهذا القريب — اختياري",MaxLength=3000,HeightRequest=85,FontSize=14,FontFamily="Almarai-Regular",FlowDirection=FlowDirection.LeftToRight,HorizontalTextAlignment=TextAlignment.End};Ui.ThemeProperty(message,Editor.TextColorProperty,"AppInk");Ui.ThemeProperty(message,Editor.PlaceholderColorProperty,"AppMuted");
        var relations=new[]{"أمي","أبي","أختي","أخي","جدي","جدتي","عمي","عمتي","خالي","خالتي","ابن عمي","بنت عمي","ابن خالي","بنت خالي","ابن خالتي","بنت خالتي","ابن عمتي","بنت عمتي","صديق","قريب آخر"};var methods=new[]{"رسالة","مكالمة","زيارة","بطاقة معايدة"};var intervals=new[]{7,14,30,90};
        var relation=new ChoicePicker{ItemsSource=relations,Title="صلة القرابة",SelectedIndex=Math.Max(0,Array.IndexOf(relations,old?.Relation??"قريب آخر"))};
        var method=new ChoicePicker{ItemsSource=methods,Title="طريقة التواصل",SelectedIndex=Math.Max(0,Array.IndexOf(methods,old?.Method??"رسالة"))};
        var phone=new Entry{Text=old?.Phone??"",Placeholder="رقم دولي اختياري، مثل +201…",Keyboard=Keyboard.Telephone,MaxLength=30,FlowDirection=FlowDirection.LeftToRight};Ui.ThemeProperty(phone,Entry.TextColorProperty,"AppInk");
        var now=DateTime.Now;var initial=old is not null&&old.DueLocal>=now?old.DueLocal:now;
        var date=new DatePicker{Date=initial.Date,MinimumDate=now.Date,Format="dd/MM/yyyy"};
        var time=new TimePicker{Time=new TimeSpan(initial.Hour,initial.Minute,0),Format="hh:mm tt"};
        var interval=new ChoicePicker{ItemsSource=new[]{"كل أسبوع","كل أسبوعين","كل شهر (30 يومًا)","كل ثلاثة أشهر (90 يومًا)"},SelectedIndex=Math.Max(0,Array.IndexOf(intervals,old?.IntervalDays??7))};
        var enabled=new Switch{IsToggled=old?.Enabled??true};var notice=Ui.Label("",12);
        var save=Ui.AsyncButton("حفظ القريب والموعد",async()=>{
            var clock=DateTime.Now;var due=(date.Date??clock.Date).Date+(time.Time??clock.TimeOfDay);
            var minute=new DateTime(clock.Year,clock.Month,clock.Day,clock.Hour,clock.Minute,0);
            if(due<minute){notice.Text="اختر موعدًا الآن أو في المستقبل؛ لا يمكن حفظ موعد مضى.";return;}
            if(due<=clock)due=clock.AddSeconds(1);
            if(string.IsNullOrWhiteSpace(name.Text)){notice.Text="اكتب اسم القريب";return;}
            string number;try{number=KinshipStore.NormalizePhone(phone.Text??"");}catch(ArgumentException ex){notice.Text=ex.Message;return;}
            if(enabled.IsToggled&&!await KinshipCoordinator.PermissionAsync())
            {
                notice.Text="الإشعارات غير مفعّلة. فعّل إشعارات الميثاق وقسم صلة الرحم، ثم اضغط حفظ مجددًا.";
                if(await KinshipDialog.ConfirmAsync(Navigation.ModalStack.LastOrDefault() is NavigationPage modal&&modal.CurrentPage is ContentPage current?current:this,"تفعيل التذكيرات","\uf0f3","لتصلك تذكيرات أقاربك في موعدها","فعّل إشعارات الميثاق و«صلة الرحم» من إعدادات الهاتف، ثم عُد واضغط حفظ. ستبقى بياناتك المكتوبة كما هي.","فتح الإعدادات","لاحقًا"))AppInfo.Current.ShowSettingsUI();
                return;
            }
            if(due<=DateTime.Now)due=DateTime.Now.AddSeconds(5); // Permission dialogs may have taken time; keep a just-selected current appointment schedulable.
            var state=KinshipStore.Load();var id=old?.Id??"r-"+Guid.NewGuid().ToString("N");
            state.Relatives.RemoveAll(p=>p.Id==id);state.Relatives.Add(new(id,name.Text.Trim(),relations[relation.SelectedIndex],methods[method.SelectedIndex],number,DateTime.SpecifyKind(due,DateTimeKind.Unspecified),intervals[interval.SelectedIndex],old?.LastContact,enabled.IsToggled){Message=message.Text?.Trim()??""});
            try{KinshipStore.Save(state);}catch(ArgumentException ex){notice.Text=ex.Message;return;}
            _state=state;_tab=1;_search.Text="";KinshipCoordinator.Refresh();await Navigation.PopModalAsync();Render();
        });
        foreach(var picker in new[]{relation,method,interval})picker.UseCompactLayout();
        Label Caption(string text){var label=Ui.Label(text,12,true);label.FlowDirection=FlowDirection.LeftToRight;label.HorizontalTextAlignment=TextAlignment.End;return label;}
        View Pair(View right,View left){var grid=new Grid{FlowDirection=FlowDirection.RightToLeft,ColumnDefinitions={new(GridLength.Star),new(GridLength.Star)},ColumnSpacing=8};grid.Add(right);grid.Add(left,1);return grid;}
        View Group(string title,params View[] fields){var stack=Ui.Stack(Caption(title));stack.Spacing=7;foreach(var field in fields)stack.Add(field);var card=Ui.Card(stack);card.Padding=10;card.Margin=0;return card;}
        var personal=Ui.Stack(Caption("رسالة خاصة لهذا القريب"),MessageField(message),Ui.Label("تُستخدم للرسالة أو بطاقة المعايدة. يمكنك تعديلها قبل المشاركة.",12));personal.Spacing=5;personal.IsVisible=method.SelectedIndex is 0 or 3;
        method.SelectedIndexChanged+=(_,_)=>personal.IsVisible=method.SelectedIndex is 0 or 3;
        var phoneField=Field(phone);phoneField.IsVisible=method.SelectedIndex is 0 or 1;method.SelectedIndexChanged+=(_,_)=>phoneField.IsVisible=method.SelectedIndex is 0 or 1;
        var when=Pair(Field(Ui.Stack(Caption("التاريخ"),date)),Field(Ui.Stack(Caption("الوقت"),time)));
        var repeat=Ui.Stack(Caption("تجديد الموعد بعد تسجيل التواصل"),interval);repeat.Spacing=4;
        var reminder=SwitchRow("تنبيه عند الموعد",enabled);reminder.FlowDirection=FlowDirection.RightToLeft;
        var form=Ui.Stack(Group("١ · قريبك",Field(name),Pair(Ui.Stack(Caption("صلة القرابة"),relation),Ui.Stack(Caption("طريقة التواصل"),method)),phoneField),Group("٢ · رسالتك",personal),Group("٣ · موعد الصلة",when,repeat,reminder),Ui.Label("محفوظ على جهازك. الإرسال والاتصال باختيارك، ولا يُسجّل التواصل إلا بتأكيدك.",12),notice);form.Spacing=10;
        Ui.ThemeProperty(date,DatePicker.TextColorProperty,"AppInk");Ui.ThemeProperty(time,TimePicker.TextColorProperty,"AppInk");var personalGroup=(View)form.Children[1];personalGroup.IsVisible=method.SelectedIndex is 0 or 3;method.SelectedIndexChanged+=(_,_)=>personalGroup.IsVisible=method.SelectedIndex is 0 or 3;
        foreach(var label in form.Children.OfType<Label>()){label.FlowDirection=FlowDirection.LeftToRight;label.HorizontalTextAlignment=TextAlignment.End;}
        await ModalAsync(old is null?"إضافة قريب":"تعديل موعد قريب",form,save);
    }
    private static View Appointment(DatePicker date,TimePicker time)
    {
        Ui.ThemeProperty(date,DatePicker.TextColorProperty,"AppInk");Ui.ThemeProperty(time,TimePicker.TextColorProperty,"AppInk");
        var row=new Grid{ColumnDefinitions={new(GridLength.Star),new(GridLength.Star)},ColumnSpacing=8};
        row.Add(Field(Ui.Stack(Ui.Label("تاريخ التواصل",12,true),date)));row.Add(Field(Ui.Stack(Ui.Label("الوقت المناسب",12,true),time)),1);
        return Ui.Stack(Ui.Label("موعدٌ صغير، وصلةٌ تتجدّد",13),row);
    }
    private static Grid SwitchRow(string title,Switch toggle)
    {
        var label=Ui.Label(title,15);label.VerticalOptions=LayoutOptions.Center;
        var grid=new Grid{ColumnDefinitions={new(GridLength.Star),new(GridLength.Auto)},Padding=new Thickness(0,6),ColumnSpacing=10};grid.Add(label);grid.Add(toggle,1);return grid;
    }
    private async Task RemindersAsync()
    {
        var state=KinshipStore.Load();var body=new VerticalStackLayout{Spacing=9};var status=Ui.Label(KinshipCoordinator.Status,13);var syncing=false;var eidFields=new VerticalStackLayout{Spacing=6,IsVisible=state.Fitr||state.Adha};
        void Save(){KinshipStore.Save(state);KinshipCoordinator.Refresh();status.Text=KinshipCoordinator.Status;}
        void Toggle(string title,bool initial,Action<bool> set,View? fields=null)
        {
            var toggle=new Switch{IsToggled=initial};body.Add(SwitchRow(title,toggle));if(fields is not null){fields.IsVisible=initial;body.Add(fields);}
            toggle.Toggled+=async(_,e)=>{if(syncing)return;if(e.Value&&!await KinshipCoordinator.PermissionAsync()){syncing=true;toggle.IsToggled=false;syncing=false;status.Text="اسمح بإشعارات الميثاق لتفعيل التذكير";return;}set(e.Value);if(fields is not null)fields.IsVisible=e.Value;eidFields.IsVisible=state.Fitr||state.Adha;Save();};
        }
        var when=new ChoicePicker{ItemsSource=new[]{"صباح الجمعة","الخميس (ليلة الجمعة)"},SelectedIndex=state.FridayEve?1:0};
        var fridayTime=new TimePicker{Time=TimeSpan.FromMinutes(state.FridayMinute),Format="hh:mm tt"};
        when.SelectedIndexChanged+=(_,_)=>{state.FridayEve=when.SelectedIndex==1;Save();};fridayTime.PropertyChanged+=(_,e)=>{if(e.PropertyName==nameof(TimePicker.Time)&&fridayTime.Time is {} t){state.FridayMinute=(int)t.TotalMinutes;Save();}};
        Toggle("تذكير أسبوعي للسؤال عن الأهل",state.Friday,v=>state.Friday=v,Ui.Stack(when,fridayTime));
        var fitrDate=new DatePicker{Date=state.FitrDate is {} f&&f.Date>=DateTime.Today?f.Date:KinshipPlan.NextEid(DateTime.Today,10,1),MinimumDate=DateTime.Today,Format="dd/MM/yyyy"};
        var adhaDate=new DatePicker{Date=state.AdhaDate is {} a&&a.Date>=DateTime.Today?a.Date:KinshipPlan.NextEid(DateTime.Today,12,10),MinimumDate=DateTime.Today,Format="dd/MM/yyyy"};
        fitrDate.DateSelected+=(_,_)=>{state.FitrDate=fitrDate.Date;Save();};adhaDate.DateSelected+=(_,_)=>{state.AdhaDate=adhaDate.Date;Save();};
        Toggle("تذكير عيد الفطر",state.Fitr,v=>state.Fitr=v,fitrDate);Toggle("تذكير عيد الأضحى",state.Adha,v=>state.Adha=v,adhaDate);
        var eidTime=new TimePicker{Time=TimeSpan.FromMinutes(state.EidMinute),Format="hh:mm tt"};eidTime.PropertyChanged+=(_,e)=>{if(e.PropertyName==nameof(TimePicker.Time)&&eidTime.Time is {} t){state.EidMinute=(int)t.TotalMinutes;Save();}};
#if IOS
        foreach (var date in new[] { fitrDate, adhaDate })
        {
            Ui.ThemeProperty(date, DatePicker.TextColorProperty, "AppInk");
            date.FontFamily = "Almarai-Regular"; date.FontSize = 14;
            date.MinimumHeightRequest = date.HeightRequest = 44;
            date.HorizontalOptions = LayoutOptions.Fill;
        }
        foreach (var time in new[] { fridayTime, eidTime })
        {
            Ui.ThemeProperty(time, TimePicker.TextColorProperty, "AppInk");
            time.FontFamily = "Almarai-Regular"; time.FontSize = 14;
            time.MinimumHeightRequest = time.HeightRequest = 44;
            time.HorizontalOptions = LayoutOptions.Fill;
        }
#endif
        eidFields.Add(Ui.Label("وقت تذكير العيد",14,true));eidFields.Add(eidTime);eidFields.Add(Ui.Label("موعدا العيد محسوبان بتقويم أم القرى، وقد يختلفان في بلدك. يمكنك تعديل التاريخ للموسم القادم؛ راجع إعلان الجهة الرسمية في بلدك.",12));body.Add(eidFields);
        var pick=new ChoicePicker{ItemsSource=new[]{"رسالة متنوعة حسب المناسبة","من مفضلتي إن وجدت"},SelectedIndex=state.FavoriteReminders?1:0};pick.SelectedIndexChanged+=(_,_)=>{state.FavoriteReminders=pick.SelectedIndex==1;Save();};body.Add(Ui.Label("الرسالة المقترحة عند فتح التذكير",14,true));body.Add(pick);
        body.Add(Ui.Label("التنبيه يفتح القسم، وأنت تختار المستلم وتؤكد الإرسال. التذكيرات محلية وقد تتأخر حسب إعدادات الهاتف. تُحدّث المواعيد عند فتح التطبيق.",12));body.Add(status);
        body.Add(Ui.AsyncButton("إعادة جدولة التذكيرات",()=>{Save();return Task.CompletedTask;},true));
        body.Add(Ui.AsyncButton("دليل التواصل وفضائل الصلة",async()=>{await Navigation.PopModalAsync();await GuideAsync();},true));
        await ModalAsync("تذكيرات صلة الرحم",body);
    }
    private async Task VirtuesAsync()
    {
        var corpus=await HadithRepository.LoadAsync();var ids=new[]{5372,3854,5367,58181,3718,3493,66375,4182};
        var page=new ContentPage();Ui.Page(page,"فضائل وآداب صلة الرحم");
        var body=Ui.Stack(Ui.Label("أحاديث صحيحة مع تخريجها وشرحها. الصلة تكون بالسؤال والزيارة والمعونة وحسن المعاملة بحسب الاستطاعة.",14));body.Padding=14;
        foreach(var id in ids)
        {
            var entry=corpus.Entries.Single(h=>h.Id==id&&h.Grade.Trim()=="صحيح");
            var view=Ui.Stack(Ui.Label(entry.Text,16),Ui.Label(entry.Grade+" · "+entry.Attribution,12),Ui.AsyncButton("التخريج والشرح",()=>page.Navigation.PushAsync(new HadithDetailPage(entry)),true));
            body.Add(Ui.Card(view));
        }
        body.Add(Ui.AsyncButton("إغلاق",()=>page.Navigation.PopModalAsync(),true));page.Content=new ScrollView{Content=body};
        await Navigation.PushModalAsync(new NavigationPage(page){BarBackgroundColor=Ui.Green,BarTextColor=Colors.White,FlowDirection=FlowDirection.RightToLeft});
    }
    private async Task GuideAsync()
    {
        var platform=new ChoicePicker{ItemsSource=new[]{"أندرويد","iPhone"},SelectedIndex=DeviceInfo.Current.Platform==DevicePlatform.iOS?1:0};
        var steps=Ui.Label("",15);
        void Update()=>steps.Text=platform.SelectedIndex==0?"١. افتح واتساب ومن تبويب الدردشات افتح القائمة.\n\n٢. اختر بث جديد أو رسالة جماعية إذا كان الخيار متاحًا في إصدارك.\n\n٣. اختر أقاربك وأنشئ القائمة، ثم سمّها باسم يسهل تذكّره.\n\n٤. انسخ الرسالة من الميثاق، وافتح قائمة البث في واتساب، والصق النص ثم راجعه وأرسله.":"١. افتح واتساب واذهب إلى الدردشات.\n\n٢. ابحث عن قوائم البث أو بث جديد؛ قد يتغير موضع الخيار حسب الإصدار.\n\n٣. أنشئ قائمة وحدّد أقاربك واحفظها.\n\n٤. انسخ الرسالة من الميثاق ثم الصقها في قائمة البث، وراجعها قبل الإرسال.";
        platform.SelectedIndexChanged+=(_,_)=>Update();Update();
        var virtues=Ui.AsyncButton("أحاديث صحيحة في صلة الرحم",async()=>{await Navigation.PopModalAsync();await VirtuesAsync();},true);
        await ModalAsync("دليل التواصل مع الأهل",Ui.Stack(platform,steps,Ui.Label("رسائل البث تصل كمحادثات فردية، ويحتاج المستلم إلى حفظ رقمك ليستقبلها. أسماء الخيارات قد تختلف حسب نسخة واتساب. لا يستطيع الميثاق إنشاء قائمة البث أو الإرسال إليها تلقائيًا.",13),Ui.AsyncButton("دليل واتساب الرسمي",()=>Browser.Default.OpenAsync("https://faq.whatsapp.com/861663048350950/"),true),Ui.Label("لا تقتصر الصلة على الرسائل: اسأل، واستمع، وزُر حين يناسب، وقدّم العون بحسب استطاعتك مع احترام وقت الآخرين.",15),virtues));
    }
}




