using AlMithaq.Core.Abstractions;
using AlMithaq.Features.Hadith;
using AlMithaq.Shared.Controls;
namespace AlMithaq.Features.Sunnah;

public sealed class SunnahPage : ContentPage
{
    private readonly IAppNavigator _navigator;
    private readonly VerticalStackLayout _body=new(){Spacing=10,Padding=new Thickness(12,10,12,20)};
    private readonly ScrollView _scroll;
    private HadithCorpus? _corpus;
    private int _selected,_level;
    private bool _active;
    private DateOnly _shownDay;
    private IDispatcherTimer? _clock;
    public SunnahPage(IAppNavigator navigator)
    {
        _navigator=navigator;Ui.Page(this,"سُنّة نعيشها");_scroll=new(){Content=_body};Content=_scroll;
    }
    protected override async void OnAppearing()
    {
        base.OnAppearing();_active=true;_selected=0;_level=0;
        try
        {
        var request=Preferences.Get("sunnah.lesson.request",0);Preferences.Remove("sunnah.lesson.request");
        var state=SunnahStore.Load();
        if(request>0&&(request==state.Next||state.Completed.Any(c=>c.Lesson==request))){_selected=request;_level=(request-1)/14+1;}
        _shownDay=DateOnly.FromDateTime(DateTime.Today);
        _clock??=Dispatcher.CreateTimer();_clock.Interval=TimeSpan.FromSeconds(15);_clock.Tick-=DateTick;_clock.Tick+=DateTick;_clock.Start();
        _corpus=await HadithRepository.LoadAsync();if(_active)
        {
            Render();
            if(Preferences.Get("sunnah.archive.request",false)){Preferences.Remove("sunnah.archive.request");await ShowLegacyAsync(state.Track);}
        }}
        catch(Exception ex){_body.Clear();_body.Add(Ui.Label("تعذّر فتح المسارات. أعد المحاولة.",15));_body.Add(Ui.AsyncButton("إعادة المحاولة",ReloadAsync));System.Diagnostics.Debug.WriteLine(ex);}
    }
    private async Task ReloadAsync(){_corpus=await HadithRepository.LoadAsync();Render();}
    private void DateTick(object? sender,EventArgs args){var today=DateOnly.FromDateTime(DateTime.Today);if(today==_shownDay)return;_shownDay=today;Render();}
    protected override void OnDisappearing(){_active=false;_clock?.Stop();base.OnDisappearing();}
    private static Border Card(params View[] views)=>ScreenDesign.Surface(Ui.Stack(views),new Thickness(12));
    private void Render()
    {
        if(_corpus is null)return;
        var day=DateOnly.FromDateTime(DateTime.Today);var state=SunnahStore.Load();
        var track=SunnahCatalog.Tracks.Single(t=>t.Id==state.Track);var lessons=track.Lessons;
        if(_selected==0)_selected=state.Next==0?lessons.Length:state.Next;
        if(_level==0)_level=(_selected-1)/14+1;
        if((_selected-1)/14+1!=_level)_selected=(_level-1)*14+1;
        _selected=Math.Clamp(_selected,1,lessons.Length);
        var lesson=lessons[_selected-1];var hadith=_corpus.Entries.SingleOrDefault(h=>h.Id==lesson.HadithId);
        _body.Clear();
        var tracks=new Grid{ColumnSpacing=5,RowSpacing=5};
        for(var i=0;i<4;i++)tracks.ColumnDefinitions.Add(new(GridLength.Star));
        tracks.RowDefinitions.Add(new(GridLength.Auto));tracks.RowDefinitions.Add(new(GridLength.Auto));
        var all=SunnahCatalog.Tracks;
        for(var i=0;i<all.Length;i++)
        {
            var item=all[i];var button=Ui.Button(item.Title,()=>{SunnahStore.SelectedTrack=item.Id;_selected=0;_level=0;Render();},true);
            button.FontSize=11;button.Padding=new Thickness(2,3);button.MinimumHeightRequest=button.HeightRequest=40;button.LineBreakMode=LineBreakMode.WordWrap;
            Ui.StyleChoice(button,item.Id==state.Track);SemanticProperties.SetDescription(button,"مسار "+item.Title);
            tracks.Add(button,i%4,i/4);
        }
        _body.Add(tracks);
        var levels=new Grid{ColumnSpacing=2,Padding=new Thickness(2,5)};for(var i=0;i<SunnahCatalog.LevelCount;i++)levels.ColumnDefinitions.Add(new(GridLength.Star));
        var connector=new BoxView{Color=Ui.Gold.WithAlpha(.38f),HeightRequest=2,VerticalOptions=LayoutOptions.Start,Margin=new Thickness(24,16,24,0),InputTransparent=true};Grid.SetColumnSpan(connector,SunnahCatalog.LevelCount);levels.Add(connector);
        for(var i=1;i<=SunnahCatalog.LevelCount;i++)
        {
            var number=i;var available=number<=state.UnlockedLevel;var selected=number==_level;
            var finished=state.Completed.Count(c=>(c.Lesson-1)/14+1==number)==14;
            var symbol=Ui.Label(!available?"\uf023":finished?"\uf00c":number.ToString(),14,true);
            if(!available||finished)symbol.FontFamily="FontIconSolid";
            symbol.HorizontalTextAlignment=TextAlignment.Center;symbol.VerticalTextAlignment=TextAlignment.Center;
            Ui.ThemeProperty(symbol,Label.TextColorProperty,selected?"AppChoiceInk":"AppInk");
            var badge=new Border{Content=symbol,WidthRequest=30,HeightRequest=30,Padding=0,Stroke=Ui.Gold,StrokeThickness=selected?2:1,StrokeShape=new Microsoft.Maui.Controls.Shapes.RoundRectangle{CornerRadius=15},HorizontalOptions=LayoutOptions.Center};
            Ui.ThemeProperty(badge,Border.BackgroundColorProperty,selected?"AppChoiceFill":"AppPaper");
            var caption=Ui.Label(number switch{1=>"الأول",2=>"الثاني",3=>"الثالث",4=>"الرابع",5=>"الخامس",_=>"السادس"},11,selected);caption.HorizontalTextAlignment=TextAlignment.Center;
            var indicator=new BoxView{Color=selected?Ui.Gold:Colors.Transparent,WidthRequest=26,HeightRequest=3,HorizontalOptions=LayoutOptions.Center};
            var visuals=Ui.Stack(badge,caption,indicator);visuals.Spacing=3;visuals.InputTransparent=true;
            var slot=new Grid();slot.Add(visuals);
            var action=Ui.AsyncButton("",async()=>
            {
                if(!available){await PopupSheet.AlertAsync(this,"المستوى مقفل","أتم خطوات المستوى السابق لفتح هذا المستوى.","حسنًا");return;}
                _level=number;_selected=state.Next>0&&(state.Next-1)/14+1==number?state.Next:(number-1)*14+1;Render();
            });
            action.BackgroundColor=Colors.Transparent;action.BorderWidth=0;action.CornerRadius=0;action.Padding=0;action.MinimumHeightRequest=60;
            SemanticProperties.SetDescription(action,$"المستوى {number}"+(selected?"، الحالي":available?"، متاح":"، مقفل"));slot.Add(action);levels.Add(slot,i-1);
        }
        var levelsPanel=ScreenDesign.Surface(levels,new Thickness(4,4));levelsPanel.Margin=0;levelsPanel.Shadow=new Shadow{Opacity=0,Radius=0};
        levelsPanel.StrokeShape=new Microsoft.Maui.Controls.Shapes.RoundRectangle{CornerRadius=12};
        _body.Add(levelsPanel);
        var levelLessons=lessons.Where(l=>l.Level==_level).ToArray();var levelDone=state.Completed.Count(c=>(c.Lesson-1)/14+1==_level);
        var ring=new HomeProgressRing{Progress=levelDone/14d};
        var heading=new Grid{ColumnDefinitions={new(GridLength.Star),new(60)},ColumnSpacing=8};
        heading.Add(Ui.Stack(Ui.Label(track.Title+" · "+SunnahCatalog.LevelTitle(_level),17,true),Ui.Label($"{levelDone} من 14 خطوة · إجمالي المسار {state.Completed.Length}/{lessons.Length}",13)));heading.Add(ring,1);
        _body.Add(Card(heading,Ui.Label("مواقف عملية مختلفة، وكل موقف مرتبط بحديثه. اختر ما تضيفه إلى مهامك واستكمل بالسرعة التي تناسبك.",13)));
        var legacyCount=SunnahStore.LegacyCompleted(track.Id).Length;
        if(legacyCount>0||SunnahStore.LegacyNotes(track.Id).Length>0)_body.Add(Ui.AsyncButton($"سجلي السابق · {legacyCount} إنجازًا محفوظًا",()=>ShowLegacyAsync(track.Id),true));
        var path=new Grid{ColumnSpacing=5,RowSpacing=5};for(var c=0;c<7;c++)path.ColumnDefinitions.Add(new(GridLength.Star));
        path.RowDefinitions.Add(new(GridLength.Auto));path.RowDefinitions.Add(new(GridLength.Auto));
        foreach(var item in levelLessons)
        {
            var number=item.Number;var done=state.Completed.Any(c=>c.Lesson==number);var open=done||number==state.Next;
            var button=Ui.AsyncButton(done?$"{item.Step} ✓":item.Step.ToString(),async()=>
            {
                if(!open){await PopupSheet.AlertAsync(this,"خطوة لاحقة","أتم الخطوة السابقة أولًا. يمكنك اختيار مسار آخر والعمل عليه في أي وقت.","حسنًا");return;}
                _selected=number;Render();
            },true);
            button.FontSize=12;button.Padding=2;button.MinimumHeightRequest=38;button.Opacity=open?1:.82;Ui.StyleChoice(button,number==_selected);
            SemanticProperties.SetDescription(button,$"الخطوة {item.Step}: {item.Title}"+(done?"، مكتملة":open?"، متاحة":"، لاحقًا"));
            path.Add(button,(item.Step-1)%7,(item.Step-1)/7);
        }
        _body.Add(path);
        var assignment=SunnahStore.Tasks.FirstOrDefault(a=>a.Track==track.Id&&a.Lesson==lesson.Number);
        var completed=state.Completed.Any(c=>c.Lesson==lesson.Number);
        if(state.Finished)_body.Add(Card(Ui.Label("أتممت المستويات الستة، أحسنت!",17,true),Ui.Label("تبقى خطواتك متاحة للمراجعة. يمكنك العمل على مسار آخر ومتابعة تطبيق ما تعلمته.",14)));
        if(!completed&&lesson.Number==state.Next)
        {
            if(assignment is null)_body.Add(Ui.Button("أضف هذه الخطوة إلى مهامي",()=>{SunnahStore.Assign(track.Id,day);Render();}));
            else _body.Add(Card(Ui.Label("ضمن مهامك · مستمرة حتى إتمامها",14,true),Ui.Label(state.Learned.Contains(lesson.Number)?"فهمت المعنى؛ بقي تطبيق الخطوة وتسجيل الإنجاز.":"المتبقي: فهم المعنى ثم تجربة التطبيق المناسب لك.",13)));
        }
        else if(completed&&state.Next>0)_body.Add(Ui.Button("إضافة الخطوة التالية إلى مهامي",()=>{SunnahStore.Assign(track.Id,day);_selected=SunnahStore.Load(track.Id).Next;_level=(_selected-1)/14+1;Render();},true));
        _body.Add(Card(Ui.Label($"الخطوة {lesson.Step} · {lesson.Title}",17,true),Ui.Label("موقف وتأمّل",14,true),Ui.Label(lesson.Situation,15)));
        if(hadith is null){_body.Add(Card(Ui.Label("مصدر الخطوة غير متاح؛ لم يُسجّل إنجاز.",14)));return;}
        _body.Add(Card(Ui.Label("من هدي النبي ﷺ",15,true),Ui.Label(hadith.Text,17),Ui.Label(hadith.Grade+" · "+hadith.Attribution+" · HadeethEnc.com",12),
            Ui.AsyncButton("قراءة التخريج والشرح",async()=>{var page=new HadithDetailPage(hadith);BottomNavigation.Attach(page,_navigator,"sunnah");await Navigation.PushAsync(page);},true)));
        _body.Add(Card(Ui.Label("المعنى في حياتك",15,true),Ui.Label(lesson.Meaning,15),Ui.Label("اقتراح للتطبيق",15,true),Ui.Label(lesson.Action,15)));
        if(lesson.Level>1)
        {
            var key=$"sunnah.note.v2.{track.Id}.{lesson.Number}";
            var note=new Editor{Text=Preferences.Get(key,""),Placeholder="ملاحظتي الخاصة (اختياري)",FontFamily="Almarai-Regular",FontSize=14,AutoSize=EditorAutoSizeOption.TextChanges,MinimumHeightRequest=75,MaxLength=800};
            Ui.ThemeProperty(note,Editor.TextColorProperty,"AppInk");Ui.ThemeProperty(note,Editor.PlaceholderColorProperty,"AppMuted");
            note.TextChanged+=(_,e)=>Preferences.Set(key,e.NewTextValue??"");_body.Add(Card(Ui.Label("ملاحظتي للتدريب",14,true),note));
        }
        var feedback=Ui.Label(state.Learned.Contains(lesson.Number)?"فهمت المعنى ✓ "+lesson.Feedback:"اختر إجابة؛ ستجد تفسيرًا يساعدك على التعلّم.",14);
        var quiz=Ui.Stack(Ui.Label("لحظة تفكّر",15,true),Ui.Label(lesson.Question,15));Button? complete=null;var choices=new List<Button>();
        for(var i=0;i<lesson.Answers.Length;i++)
        {
            var answer=i;var choice=Ui.Button(lesson.Answers[i],()=>
            {
                var correct=answer==lesson.Correct;foreach(var c in choices)Ui.StyleChoice(c,false);Ui.StyleChoice(choices[answer],true);
                feedback.Text=(correct?"أحسنت ✓ ":"محاولة طيبة؛ فكّر مرة أخرى. ")+lesson.Feedback;
                if(correct&&!completed)SunnahStore.Save(SunnahStore.Load(track.Id).Learn(lesson.Number,answer));
                if(complete is not null)complete.IsEnabled=SunnahStore.Load(track.Id).CanComplete(lesson.Number,DateOnly.FromDateTime(DateTime.Today));
            },true);choice.FontSize=14;choice.LineBreakMode=LineBreakMode.WordWrap;choices.Add(choice);quiz.Add(choice);
        }
        quiz.Add(feedback);_body.Add(Card(quiz));
        if(!completed&&lesson.Number==state.Next&&assignment is not null)
        {
            complete=Ui.AsyncButton("سجّلت تطبيقي · إتمام المهمة",async()=>
            {
                var now=DateOnly.FromDateTime(DateTime.Today);
                if(!SunnahStore.CompleteAssigned(track.Id,lesson.Number,now))return;
                var finishedLevel=lesson.Step==14;Render();
                await PopupSheet.AlertAsync(this,finishedLevel?"أتممت المستوى، أحسنت!":"خطوة لها أثر",finishedLevel?(lesson.Level<SunnahCatalog.LevelCount?"فُتح المستوى التالي. يمكنك اختياره وإضافة خطوة منه إلى مهامك متى أردت.":"أتممت المستويات الستة لهذا المسار. تبقى خطواتك وملاحظاتك محفوظة للمراجعة."):"أحسنت! أتممت مهمتك. اختر متى تضيف الخطوة التالية، أو تابع مهمة من مسار آخر.","الحمد لله");
            });complete.IsEnabled=state.CanComplete(lesson.Number,day);_body.Add(complete);
        }
        _body.Add(Ui.AsyncButton("مشاركة فائدة الخطوة",()=>Share.Default.RequestAsync(new ShareTextRequest{Title="سُنّة نعيشها · "+lesson.Title,Text=$"{track.Title} — {lesson.Title}\n{hadith.Title}\n{hadith.Attribution}\n{HadithRepository.SourceUrl(hadith.Id)}\n\nاقتراح للتطبيق: {lesson.Action}\nمن تطبيق الميثاق"}),true));
        _body.Add(Ui.AsyncButton("عرض مهامي وإنجازاتي",()=>{Preferences.Set("achievements.week.request",false);return _navigator.GoToAsync("achievements");},true));
        Dispatcher.Dispatch(()=>_=_scroll.ScrollToAsync(0,0,false));
    }
    private Task ShowLegacyAsync(string track)
    {
        var completed=SunnahStore.LegacyCompleted(track);
        var rows=completed.GroupBy(c=>(c.Lesson-1)/14+1).Select(g=>$"المستوى السابق {g.Key}: {g.Count()} خطوة مكتملة");
        var notes=SunnahStore.LegacyNotes(track);
        var text="استبدلنا التدريبات العامة بمواقف جديدة. بقيت إنجازاتك وملاحظاتك السابقة محفوظة، ولا نسجّل لك إتمام موقف جديد لم تطّلع عليه.\n\n"+string.Join("\n",rows);
        if(notes.Length>0)text+="\n\nملاحظاتي السابقة:\n"+string.Join("\n\n",notes.Select(n=>$"الخطوة السابقة {n.Step}: {n.Text}"));
        return PopupSheet.AlertAsync(this,"سجلي السابق",text,"حسنًا");
    }
}

