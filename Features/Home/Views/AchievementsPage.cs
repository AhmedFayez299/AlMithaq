using AlMithaq.Core.Abstractions;
using AlMithaq.Features.Azkar.Services;
using AlMithaq.Features.Quran.Services;
using AlMithaq.Features.Sunnah;
using AlMithaq.Features.Home;
using AlMithaq.Shared.Controls;
using System.Globalization;
namespace AlMithaq.Pages;

public sealed class AchievementsPage:ContentPage
{
    private readonly IAppNavigator _navigator;
    private readonly AzkarRepository _repository;
    private readonly VerticalStackLayout _body=new(){Padding=new Thickness(12,10,12,20),Spacing=10};
    private readonly Button _today,_week;
    private readonly ScrollView _scroll;
    private AchievementDay[] _days=[];
    private bool _weekly,_active,_loading;
    private int _filter;
    private DateOnly? _selectedDay;
    private DateOnly _shownDate;
    private IDispatcherTimer? _clock;
    public AchievementsPage(IAppNavigator navigator,AzkarRepository repository)
    {
        _navigator=navigator;_repository=repository;Ui.Page(this,"إنجازاتي");
        _today=Ui.Button("اليوم",()=>{_weekly=false;_selectedDay=null;_filter=0;Render();},true);
        _week=Ui.Button("هذا الأسبوع",()=>{_weekly=true;_selectedDay=null;Render();},true);
        var tabs=new Grid{Padding=new Thickness(12,9,12,0),ColumnDefinitions={new(GridLength.Star),new(GridLength.Star)},ColumnSpacing=8};
        foreach(var tab in new[]{_today,_week}){tab.FontSize=13;tab.Padding=new Thickness(8,5);tab.MinimumHeightRequest=40;}
        tabs.Add(_today);tabs.Add(_week,1);_scroll=new(){Content=_body};
        var root=new Grid{RowDefinitions={new(GridLength.Auto),new(GridLength.Star)}};root.Add(tabs);root.Add(_scroll,0,1);Content=root;
    }
    protected override async void OnAppearing()
    {
        base.OnAppearing();_active=true;
        if(Preferences.ContainsKey("achievements.week.request")){_weekly=Preferences.Get("achievements.week.request",false);Preferences.Remove("achievements.week.request");_selectedDay=null;_filter=0;}
        _shownDate=DateOnly.FromDateTime(DateTime.Today);_clock??=Dispatcher.CreateTimer();_clock.Interval=TimeSpan.FromSeconds(30);_clock.Tick-=DateTick;_clock.Tick+=DateTick;_clock.Start();
        await ReloadAsync();
    }
    private async void DateTick(object? sender,EventArgs e){if(_shownDate==DateOnly.FromDateTime(DateTime.Today))return;_shownDate=DateOnly.FromDateTime(DateTime.Today);_selectedDay=null;await ReloadAsync();}
    protected override void OnDisappearing(){_active=false;_clock?.Stop();base.OnDisappearing();}
    public async Task ShowTodayAsync(){_weekly=false;_selectedDay=null;_filter=0;Preferences.Remove("achievements.week.request");await ReloadAsync();}
    private async Task ReloadAsync()
    {
        if(_loading)return;_loading=true;
        try{_days=await AchievementStore.WeekAsync(_repository);if(_active)Render();}
        catch(Exception ex){_body.Clear();_body.Add(Ui.Label("تعذّر تحميل إنجازاتك الآن.",15));_body.Add(Ui.AsyncButton("إعادة المحاولة",ReloadAsync));System.Diagnostics.Debug.WriteLine(ex);}
        finally{_loading=false;}
    }
    private static Border Card(View content)=>ScreenDesign.Surface(content,new Thickness(12));
    private static Label Muted(string text,double size=12){var label=Ui.Label(text,size);Ui.ThemeProperty(label,Label.TextColorProperty,"AppMuted");return label;}
    private void Render()
    {
        _body.Clear();Ui.StyleChoice(_today,!_weekly);Ui.StyleChoice(_week,_weekly);
        var today=DateOnly.FromDateTime(DateTime.Today);var overview=_weekly&&_selectedDay is null;
        var days=overview?_days.Where(d=>d.Day>=AchievementMath.WeekStart(today)&&d.Day<=today).ToArray():_days.Where(d=>d.Day==(_selectedDay??today)).ToArray();
        var tasks=AchievementMath.Tasks(days);var done=tasks.Count(t=>t.Complete);var remaining=tasks.Length-done;
        var progress=AchievementMath.Progress(days);
        if(_selectedDay is not null)_body.Add(Ui.Button("‹ العودة إلى الأسبوع",()=>{_selectedDay=null;Render();},true));
        var period=overview?$"هذا الأسبوع · {AchievementMath.WeekStart(today):dd/MM}–{AchievementMath.WeekStart(today).AddDays(6):dd/MM}":_selectedDay is {} date?date.ToDateTime(TimeOnly.MinValue).ToString("dddd، d MMMM",CultureInfo.GetCultureInfo("ar-EG")):"رحلتك اليوم";
        var ring=new HomeProgressRing{Progress=progress,WidthRequest=60,HeightRequest=60,VerticalOptions=LayoutOptions.Center};
        var heading=Ui.Stack(Muted(period),Ui.Label(AchievementMath.Encouragement(progress),15,true),Muted($"{done} من {tasks.Length} مهام مكتملة"));heading.Spacing=2;heading.VerticalOptions=LayoutOptions.Center;
        var row=new Grid{ColumnDefinitions={new(GridLength.Star),new(64)},ColumnSpacing=10};row.Add(heading);row.Add(ring,1);
        var stats=new Grid{ColumnDefinitions={new(GridLength.Star),new(GridLength.Star),new(GridLength.Star)},ColumnSpacing=6};
        var third=overview?days.Length:tasks.Count(t=>t.Done>0&&!t.Complete);
        foreach(var (value,title,column) in new[]{(done,"مكتملة",0),(remaining,"متبقية",1),(third,overview?"أيام مسجّلة":"قيد التقدم",2)})
        {
            var number=Ui.Label(value.ToString(),16,true);number.HorizontalTextAlignment=TextAlignment.Center;number.TextColor=Ui.Gold;
            var caption=Muted(title);caption.HorizontalTextAlignment=TextAlignment.Center;
            var stack=Ui.Row(number,caption);stack.Spacing=4;stack.HorizontalOptions=LayoutOptions.Center;
            var pill=new Border{Content=stack,Padding=new Thickness(4,4),StrokeThickness=0,StrokeShape=new Microsoft.Maui.Controls.Shapes.RoundRectangle{CornerRadius=12}};
            Ui.ThemeProperty(pill,Border.BackgroundColorProperty,"AppPaper");stats.Add(pill,column);
        }
        var heroBody=Ui.Stack(row,stats);heroBody.Spacing=7;var hero=Card(heroBody);hero.Padding=10;Ui.ThemeProperty(hero,Border.BackgroundColorProperty,"AppSoft");_body.Add(hero);
        if(overview)
        {
            _body.Add(Ui.Label("كل يوم له أثر",16,true));_body.Add(WeekStrip(today));
            _body.Add(Muted("اضغط على يوم لتفاصيله. المهام المستمرة تُحسب مرة واحدة في إجمالي الأسبوع."));
            _body.Add(Ui.Label("تقدّمك في الأقسام",16,true));
            foreach(var group in tasks.GroupBy(t=>t.Route=="azkar"?t.Id:t.Route))
            {
                var items=group.ToArray();var first=items.FirstOrDefault(t=>!t.Complete)??items[0];
                var aggregate=new AchievementTask(first.Id,SectionTitle(first),first.Route,items.Count(t=>t.Complete),items.Length);
                _body.Add(TaskCard(aggregate,()=>OpenTaskAsync(first),$"{aggregate.Done} من {aggregate.Target} مهام مكتملة",items.Average(t=>t.Progress)));
            }
            _body.Add(Ui.AsyncButton("اختر خطوة جديدة",()=>_navigator.GoToAsync("sunnah"),true));
        }
        else
        {
            if(_selectedDay is {} past&&past<today)_body.Add(Muted("هذا سجل يوم سابق؛ متابعة المهمة تفتح مكانها الحالي دون تغيير تاريخ إنجازها."));
            var filterBar=new Grid{ColumnDefinitions={new(GridLength.Star),new(GridLength.Star),new(GridLength.Star)},ColumnSpacing=5};
            foreach(var (text,mode,column) in new[]{($"المتبقي ({remaining})",0,0),($"المكتمل ({done})",1,1),("الكل",2,2)})
            {
                var button=Ui.Button(text,()=>{_filter=mode;Render();},true);button.FontSize=12;button.Padding=new Thickness(3,5);button.MinimumHeightRequest=37;Ui.StyleChoice(button,_filter==mode);filterBar.Add(button,column);
            }
            _body.Add(filterBar);
            var filtered=tasks.Where(t=>_filter==2||(_filter==1?t.Complete:!t.Complete)).OrderByDescending(t=>!t.Complete&&t.Done>0).ThenBy(t=>t.Complete).ToArray();
            if(filtered.Length==0)
            {
                var title=_filter==0?"أتممت مهامك المختارة، أحسنت!":"خطوتك الأولى تنتظرك";
                var message=_filter==0?"يمكنك مراجعة ما أنجزته أو اختيار خطوة جديدة تناسب وقتك.":"تابع مهمة من المتبقي؛ سيظهر إنجازك هنا عند إتمامها.";
                _body.Add(Card(Ui.Stack(Ui.Label(title,16,true),Muted(message))));
            }
            foreach(var task in filtered)_body.Add(TaskCard(task,()=>OpenTaskAsync(task),TaskDetail(task),task.Progress));
            var choose=Ui.AsyncButton("+ اختيار مهام من سُنّة نعيشها",()=>_navigator.GoToAsync("sunnah"),true);choose.FontSize=13;_body.Add(choose);
            if(!_weekly&&DailyWirdStore.Load() is null)_body.Add(Ui.AsyncButton("إضافة خطة ورد قرآني",()=>_navigator.GoToAsync("khatmah"),true));
            if(!_weekly&&MemorizationStore.Load().Count==0)_body.Add(Ui.AsyncButton("إضافة خطة حفظ ومراجعة",()=>_navigator.GoToAsync("hifz"),true));
        }
        Dispatcher.Dispatch(()=>_=_scroll.ScrollToAsync(0,0,false));
    }
    private View WeekStrip(DateOnly today)
    {
        var cells=new List<View>();
        var start=AchievementMath.WeekStart(today);var names=new[]{"السبت","الأحد","الإثنين","الثلاثاء","الأربعاء","الخميس","الجمعة"};
        for(var i=0;i<7;i++)
        {
            var day=start.AddDays(i);var record=_days.FirstOrDefault(d=>d.Day==day);var current=day==today;var future=day>today;
            var dot=new WeekDayRing(day.Day,record?.Progress??0,current,future){WidthRequest=36,HeightRequest=36,HorizontalOptions=LayoutOptions.Center};
            var name=Ui.Label(names[i],14,current);name.MaxLines=1;name.LineBreakMode=LineBreakMode.NoWrap;name.HorizontalTextAlignment=TextAlignment.Center;
            var hint=Ui.Label(current?"اليوم":future?"قادم":record is null?"—":$"{record.Complete}/{record.Tasks.Length}",10);hint.HorizontalTextAlignment=TextAlignment.Center;Ui.ThemeProperty(hint,Label.TextColorProperty,"AppMuted");
            var visual=Ui.Stack(dot,name,hint);visual.Spacing=4;visual.InputTransparent=true;
            var slot=new Grid();slot.Add(visual);
            var action=Ui.AsyncButton("",async()=>
            {
                if(future){await PopupSheet.AlertAsync(this,"يوم قادم","ستظهر مهام هذا اليوم عند حلوله.","حسنًا");return;}
                if(record is null){await PopupSheet.AlertAsync(this,"لا يوجد سجل لهذا اليوم","لم نسجّل مهام لهذا اليوم. لا نفترض إتمامًا أو تقصيرًا دون سجل.","حسنًا");return;}
                _selectedDay=day;_filter=0;Render();
            });action.BackgroundColor=Colors.Transparent;action.Padding=0;action.BorderWidth=0;
            SemanticProperties.SetDescription(action,$"تفاصيل يوم {day:yyyy-MM-dd}"+(current?"، اليوم":future?"، قادم":""));slot.Add(action);
            var cell=new Border{Content=slot,Padding=new Thickness(3,8),StrokeThickness=current?1:0,Stroke=Ui.Gold,StrokeShape=new Microsoft.Maui.Controls.Shapes.RoundRectangle{CornerRadius=11}};Ui.ThemeProperty(cell,Border.BackgroundColorProperty,current?"AppSoft":"AppCard");cells.Add(cell);
        }
        // Three full names fit between fixed side arrows even on a narrow phone.
        // A bounded day window avoids platform-dependent RTL ScrollTo offsets.
        var days=new Grid{ColumnSpacing=4,FlowDirection=FlowDirection.RightToLeft,ColumnDefinitions={new(GridLength.Star),new(GridLength.Star),new(GridLength.Star)}};
        var cursor=AchievementMath.WeekWindowStart(today);Button previous=null!,next=null!;
        void DisplayDays()
        {
            days.Children.Clear();
            for(var i=0;i<3;i++)days.Add(cells[cursor+i],i);
            previous.IsEnabled=cursor>0;next.IsEnabled=cursor<4;
            previous.Opacity=previous.IsEnabled?1:.28;next.Opacity=next.IsEnabled?1:.28;
            SemanticProperties.SetDescription(days,$"أيام الأسبوع من {names[cursor]} إلى {names[cursor+2]}");
        }
        void MoveDays(int delta){cursor=Math.Clamp(cursor+delta,0,4);DisplayDays();}
        Button DayArrow(string glyph,string description,int delta)
        {
            var button=new Button{Text=glyph,FontFamily="FontIconSolid",BackgroundColor=Colors.Transparent,Padding=0,BorderWidth=0};
            Ui.ThemeProperty(button,Button.TextColorProperty,"AppInk");
            button.Clicked+=(_,_)=>MoveDays(delta);SemanticProperties.SetDescription(button,description);ToolTipProperties.SetText(button,description);return button;
        }
        previous=DayArrow("\uf054","عرض الأيام السابقة",-2);
        next=DayArrow("\uf053","عرض الأيام التالية",2);
        foreach(var button in new[]{previous,next}){button.WidthRequest=button.MinimumWidthRequest=32;button.HeightRequest=button.MinimumHeightRequest=44;button.FontSize=17;button.VerticalOptions=LayoutOptions.Center;}
        var row=new Grid{FlowDirection=FlowDirection.RightToLeft,ColumnDefinitions={new(32),new(GridLength.Star),new(32)},ColumnSpacing=3};
        row.Add(previous,0);row.Add(days,1);row.Add(next,2);DisplayDays();
        var body=Ui.Stack(Muted("من السبت إلى الجمعة"),row);body.Spacing=7;return Card(body);
    }

    private static string SectionTitle(AchievementTask task)=>task.Route switch{"sunnah"=>"سُنّة نعيشها","quran"=>"الورد القرآني","hifz"=>"الحفظ والمراجعة","tasbeeh"=>"التسبيح",_=>task.Title};
    private static string TaskDetail(AchievementTask task)=>task.Route=="sunnah"?(task.Complete?"فهمت المعنى وسجّلت التطبيق ✓":task.Done>0?"فهمت المعنى؛ بقي التطبيق":"فهم الموقف ثم التطبيق · مستمرة حتى إتمامها"):$"{task.Done} من {task.Target}";
    private View TaskCard(AchievementTask task,Func<Task> action,string detail,double progress)
    {
        var title=Ui.Label(task.Title,14,true);title.MaxLines=2;title.LineBreakMode=LineBreakMode.TailTruncation;
        var caption=Muted(detail);caption.MaxLines=2;caption.LineBreakMode=LineBreakMode.TailTruncation;
        var text=Ui.Stack(title,caption);text.Spacing=4;
        var glyph=task.Complete?"\uf00c":task.Id=="azkar28"?"\uf186":task.Route switch{"sunnah"=>"\uf4ce","quran"=>"\uf02d","hifz"=>"\uf02e","tasbeeh"=>"\uf192",_=>"\uf185"};
        var icon=Ui.Label(glyph,17);icon.FontFamily="FontIconSolid";icon.TextColor=Ui.Gold;icon.HorizontalTextAlignment=TextAlignment.Center;icon.VerticalTextAlignment=TextAlignment.Center;
        var badge=new Border{Content=icon,WidthRequest=38,HeightRequest=38,StrokeThickness=0,Padding=0,StrokeShape=new Microsoft.Maui.Controls.Shapes.RoundRectangle{CornerRadius=12},VerticalOptions=LayoutOptions.Center};Ui.ThemeProperty(badge,Border.BackgroundColorProperty,"AppSoft");
        var arrow=Ui.Label("\uf053",13);arrow.FontFamily="FontIconSolid";arrow.HorizontalTextAlignment=TextAlignment.Center;arrow.VerticalTextAlignment=TextAlignment.Center;Ui.ThemeProperty(arrow,Label.TextColorProperty,"AppMuted");
        var row=new Grid{ColumnDefinitions={new(38),new(GridLength.Star),new(20)},ColumnSpacing=9};row.Add(badge);row.Add(text,1);row.Add(arrow,2);
        var line=new ProgressBar{Progress=progress,HeightRequest=3,ProgressColor=task.Complete?Ui.Gold:Ui.Green};
        var visual=Ui.Stack(row,line);visual.Spacing=9;visual.InputTransparent=true;
        var overlay=new Grid();overlay.Add(visual);var button=Ui.AsyncButton("",action);button.BackgroundColor=Colors.Transparent;button.BorderWidth=0;button.Padding=0;button.MinimumHeightRequest=60;
        SemanticProperties.SetDescription(button,(task.Complete?"فتح ":"متابعة ")+task.Title);overlay.Add(button);
        return Card(overlay);
    }
    private async Task OpenTaskAsync(AchievementTask task)
    {
        if(task.Route=="sunnah")SunnahStore.OpenTask(task.Id);
        if(task.Id is "azkar27" or "azkar28")Preferences.Set("azkar.home.chapter",task.Id=="azkar27"?27:28);
        if(task.Id=="wird")
        {
            if(DailyWirdStore.Load() is {} plan)Preferences.Set("quran.wird-page.request",plan.StartPage);
            else{await _navigator.GoToAsync("khatmah");return;}
        }
        await _navigator.GoToAsync(task.Route);
    }
}



