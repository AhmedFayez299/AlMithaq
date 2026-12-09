using AlMithaq.Core.Logic;
using AlMithaq.Features.Hadith;
using AlMithaq.Features.Quran.Services;
using AlMithaq.Shared.Controls;
namespace AlMithaq.Pages;
public partial class HomePage
{
 private readonly VerticalStackLayout _extraSections=new(){Spacing=11};
 private readonly Dictionary<string,Border> _extraCards=[];
 private readonly Label _sunnahSummary=Ui.Label("",14);
 private readonly Label _extraWird=Ui.Label("",14),_extraReview=Ui.Label("",14),_extraWeekly=Ui.Label("",14);
 private readonly Label _timelyDua=Ui.Label("",16),_timelySource=Ui.Label("",11),_timelyTitle=Ui.Label("دعاء في وقته",15,true);
 private readonly Label _dailyHadithText=Ui.Label("",16),_dailyHadithSource=Ui.Label("",12),_dailyHadithBenefit=Ui.Label("",14);
 private HadithEntry? _dailyHadithEntry;
 private int _timelyDhikrId;
 private readonly HomeProgressRing _weeklyProgress = new();
 private bool _refreshingExtras;
 private (DateTime Day,int Slot) _extraSlot;
 private static (DateTime,int) CurrentExtraSlot=>(DateTime.Today,DateTime.Now.Hour<12?0:DateTime.Now.Hour>=21?2:1);
 private static readonly string[] ExtraIds=["wird","review","hadith","sunnah","dua","khatmah","week"];
 private static string ExtraTitle(string id)=>id switch{"sunnah"=>"سُنّة نعيشها","wird"=>"باقي وردك اليوم","review"=>"مراجعتك اليوم","dua"=>"دعاء في وقته","hadith"=>"حديث اليوم","week"=>"إنجازك هذا الأسبوع","khatmah"=>"ختمتي",_=>id};
 private string[] ExtraOrder(){if(!Preferences.Get("home.extras.order.dec4",false)){Preferences.Set("home.extras.order",string.Join('|',ExtraIds));Preferences.Set("home.extras.order.dec4",true);}var saved=Preferences.Get("home.extras.order",string.Join('|',ExtraIds));return saved.Split('|').Where(ExtraIds.Contains).Concat(ExtraIds).Distinct().ToArray();}
 private View CreateExtraSections(){
  Border Card(string id,View content,Func<Task>? action=null){
   var arrow=action is null?null:Ui.Icon("\uf053",ExtraTitle(id),action);
   if(arrow is not null){arrow.WidthRequest=arrow.HeightRequest=arrow.MinimumWidthRequest=arrow.MinimumHeightRequest=26;arrow.FontSize=12;arrow.CornerRadius=7;Ui.ThemeProperty(arrow,Button.BackgroundColorProperty,"HomeSelected");}
   var body=Ui.Stack(SummaryHeading(ExtraTitle(id),id switch{"wird"=>"layers","review"=>"bookmark","week"=>"bars","dua"=>"lantern",_=>"book"},arrow),content);body.Spacing=8;
   var card=HomeCard(body);if(action is not null){var tap=new TapGestureRecognizer();tap.Tapped+=async(_,_)=>await action();card.GestureRecognizers.Add(tap);} _extraCards[id]=card;return card;
  }
  Card("sunnah",_sunnahSummary,()=>{
   var pendingTask=AlMithaq.Features.Sunnah.SunnahStore.Tasks.FirstOrDefault(t=>t.CompletedOn is null);
   if(pendingTask is not null)AlMithaq.Features.Sunnah.SunnahStore.OpenTask(pendingTask.Id);
   return _navigator.GoToAsync("sunnah");
  });
  Card("wird",_extraWird,OpenWirdAsync);
  Card("review",_extraReview,()=>_navigator.GoToAsync("hifz"));
  Card("dua",Ui.Stack(_timelyTitle,_timelyDua,_timelySource),()=>{Preferences.Set("azkar.home.item",_timelyDhikrId);return _navigator.GoToAsync("azkar");});
  Card("hadith",Ui.Stack(_dailyHadithText,_dailyHadithSource,_dailyHadithBenefit,Ui.AsyncButton("تصفّح الأحاديث النبوية",()=>_navigator.GoToAsync("hadith"),true)),OpenDailyHadithAsync);
  var weekly=new Grid{ColumnDefinitions={new(GridLength.Star),new(62)},ColumnSpacing=10};weekly.Add(_extraWeekly);
  var ringLabel=Ui.Label("المهام",11);ringLabel.HorizontalTextAlignment=TextAlignment.Center;
  var ring=Ui.Stack(_weeklyProgress,ringLabel);ring.Spacing=0;ring.VerticalOptions=LayoutOptions.Center;weekly.Add(ring,1);Card("week",weekly,()=>OpenAchievementsAsync(true));
  var heading=Ui.Label("خطوات تقرّبك",16,true);heading.VerticalOptions=LayoutOptions.Center;
  var subtitle=Ui.Label("رتّب بطاقاتك واختر ما يظهر",11);Ui.ThemeProperty(subtitle,Label.TextColorProperty,"AppMuted");
  var titles=Ui.Stack(heading,subtitle);titles.Spacing=3;titles.VerticalOptions=LayoutOptions.Center;
  var emblem=new HomeNavigationIcon("layers"){WidthRequest=23,HeightRequest=26,Tint=Ui.Gold,VerticalOptions=LayoutOptions.Center,HorizontalOptions=LayoutOptions.Center};
  var iconBox=new Border{Content=emblem,WidthRequest=37,HeightRequest=40,Padding=0,StrokeThickness=0,StrokeShape=new Microsoft.Maui.Controls.Shapes.RoundRectangle{CornerRadius=12}};Ui.ThemeProperty(iconBox,Border.BackgroundColorProperty,"AppSoft");
  var customize=Ui.AsyncButton("تخصيص",CustomizeExtrasAsync,true);customize.FontSize=12;customize.HeightRequest=customize.MinimumHeightRequest=34;customize.Padding=new Thickness(9,3);customize.VerticalOptions=LayoutOptions.Center;
  var customizeIcon=new FontImageSource{FontFamily="FontIconSolid",Glyph="\uf1de",Size=12};Ui.ThemeProperty(customizeIcon,FontImageSource.ColorProperty,"AppInk");customize.ImageSource=customizeIcon;customize.ContentLayout=new Button.ButtonContentLayout(Button.ButtonContentLayout.ImagePosition.Right,5);
  var headerRow=new Grid{ColumnDefinitions={new(3),new(37),new(GridLength.Star),new(GridLength.Auto)},ColumnSpacing=8,FlowDirection=FlowDirection.RightToLeft};
  headerRow.Add(new BoxView{Color=Ui.Gold,WidthRequest=3,HeightRequest=31,VerticalOptions=LayoutOptions.Center});headerRow.Add(iconBox,1);headerRow.Add(titles,2);headerRow.Add(customize,3);
  var intro=HomeCard(headerRow);intro.Padding=new Thickness(10,9);intro.Shadow=new Shadow{Opacity=0,Radius=0};
  _timelyDua.MaxLines=4;_timelyDua.LineBreakMode=LineBreakMode.TailTruncation;_timelySource.MaxLines=2;_timelySource.LineBreakMode=LineBreakMode.TailTruncation;
  var body=Ui.Stack(intro,_extraSections);ReorderExtras();RefreshExtraVisibility();return body;
 }
 private void ReorderExtras(){_extraSections.Clear();foreach(var id in ExtraOrder())_extraSections.Add(_extraCards[id]);}
 private async Task CustomizeExtrasAsync(){
  await PopupSheet.PresentAsync<string>(this,"فقرات الرئيسية",done=>{
   var list=Ui.Stack();void Paint(){list.Clear();var order=ExtraOrder();foreach(var id in order){
    var available=id switch{"wird"=>DailyWirdStore.Load() is not null,"review"=>MemorizationStore.Load().Count>0,_=>true};
    var toggle=new ReminderToggle{IsToggled=available&&!Preferences.Get($"home.extras.hidden.{id}",false),IsEnabled=available,Opacity=available?1:.45,VerticalOptions=LayoutOptions.Center};
    SemanticProperties.SetDescription(toggle,"إظهار "+ExtraTitle(id));
    toggle.Toggled+=(_,e)=>{Preferences.Set($"home.extras.hidden.{id}",!e.Value);RefreshExtraVisibility();};
    var up=Ui.Icon("\uf062","نقل إلى أعلى",()=>{MoveExtra(id,-1);return Task.CompletedTask;});var down=Ui.Icon("\uf063","نقل إلى أسفل",()=>{MoveExtra(id,1);return Task.CompletedTask;});up.FontSize=down.FontSize=19;up.BackgroundColor=down.BackgroundColor=Colors.Transparent;Ui.ThemeProperty(up,Button.BackgroundColorProperty,"AppSoft");Ui.ThemeProperty(down,Button.BackgroundColorProperty,"AppSoft");up.WidthRequest=down.WidthRequest=42;up.Padding=down.Padding=0;
    up.IsEnabled=Array.IndexOf(order,id)>0;down.IsEnabled=Array.IndexOf(order,id)<order.Length-1;
    SemanticProperties.SetDescription(up,"نقل "+ExtraTitle(id)+" إلى أعلى");SemanticProperties.SetDescription(down,"نقل "+ExtraTitle(id)+" إلى أسفل");
    var row=new Grid{ColumnDefinitions={new(GridLength.Star),new(44),new(44),new(52)},ColumnSpacing=4};var title=Ui.Label(ExtraTitle(id),13,true);title.VerticalOptions=LayoutOptions.Center;View words=title;
    if(!available){var reason=Ui.Label(id=="wird"?"لا توجد خطة ورد":"لا توجد مقاطع حفظ",12);Ui.ThemeProperty(reason,Label.TextColorProperty,"AppMuted");var lines=Ui.Stack(title,reason);lines.Spacing=2;lines.VerticalOptions=LayoutOptions.Center;words=lines;}
    row.Add(words);row.Add(up,1);row.Add(down,2);row.Add(toggle,3);list.Add(row);
   }list.Add(Ui.Button("تم",()=>done("done")));}
   void MoveExtra(string id,int direction){var order=ExtraOrder();var i=Array.IndexOf(order,id);var j=i+direction;if(j<0||j>=order.Length)return;(order[i],order[j])=(order[j],order[i]);Preferences.Set("home.extras.order",string.Join('|',order));ReorderExtras();Paint();}
   Paint();return list;
  });
 }
 private void RefreshExtraVisibility(){foreach(var(id,card)in _extraCards){var available=id switch{"wird"=>DailyWirdStore.Load() is not null,"review"=>MemorizationStore.Load().Count>0,"hadith"=>_dailyHadithEntry is not null,"dua"=>!string.IsNullOrWhiteSpace(_timelyDua.Text),"week"=>!string.IsNullOrWhiteSpace(_extraWeekly.Text),_=>true};card.IsVisible=available&&!Preferences.Get($"home.extras.hidden.{id}",false);}}
 private async Task RefreshExtraSectionsAsync(){
  if(_refreshingExtras)return;_refreshingExtras=true;
  try{await RefreshExtraSectionsCoreAsync();if(_active)_extraSlot=CurrentExtraSlot;}
  finally{_refreshingExtras=false;}
 }
 private async Task RefreshExtraSectionsCoreAsync(){
  var today=DateOnly.FromDateTime(DateTime.Today);var plan=DailyWirdStore.Load();
  _extraWird.Text=plan is null?"":plan.IsComplete(today)?"أتممت ورد اليوم، بارك الله فيك ✓":$"{plan.EndPage-plan.StartPage+1} صفحات في وردك · من {plan.StartPage} إلى {plan.EndPage}\n"+(plan.IsOverdue(today)?"وردك السابق ينتظرك؛ أكمله أولًا ثم ابدأ الجديد.":"وقت يسير مع القرآن يصنع فرقًا. أكمل وردك.");
  var plans=MemorizationStore.Load();var due=plans.Where(p=>p.IsDue(today)).OrderBy(p=>p.NextReviewOn).ToArray();
  var document=await _quran.LoadAsync();if(!_active)return;
  var difficult=due.Sum(p=>p.DifficultAyahs.Length);
  _extraReview.Text=due.Length==0?"لا توجد مراجعات مستحقة اليوم ✓ يمكنك التدريب متى أحببت."+(plans.Count>0?$"\nالمراجعة التالية {plans.Min(p=>p.NextReviewOn):dd / MM}":""):$"{due.Length} مقاطع تنتظر المراجعة\n{document.Chapters[due[0].Surah-1].Name} · الآيات {due[0].StartAyah}–{due[0].EndAyah}"+(difficult>0?$"\n{difficult} آيات حدّدتها للمراجعة":"");
  var data=await _azkar.LoadAsync();if(!_active)return;
  var hour=DateTime.Now.Hour;var morning=hour<12;var dhikr=hour>=21?data.FirstOrDefault(d=>d.Id==101):data.FirstOrDefault(d=>d.Chapter==(morning?27:28)&&d.Text.Length is >=30 and <=400&&!string.IsNullOrWhiteSpace(d.Source));
  if(dhikr is not null){_timelyDhikrId=dhikr.Id;_timelyTitle.Text=hour>=21?"قبل أن تنام":morning?"ابدأ صباحك بالذكر":"طمأنينة المساء";_timelyDua.Text=dhikr.Text;_timelySource.Text=dhikr.Source;}
  var sunnahTasks=AlMithaq.Features.Sunnah.SunnahStore.ForDay(today);
  var pending=sunnahTasks.Where(t=>t.CompletedOn is null).ToArray();
  var sunnahDone=sunnahTasks.Length-pending.Length;
  _sunnahSummary.Text=sunnahTasks.Length==0?"اختر المسارات التي تريد العمل عليها وأضف خطوة إلى مهامك":$"أنجزت {sunnahDone} · المتبقي {pending.Length} مهام"+(pending.Length>0?$"\nتابع: {pending[0].Title} · "+(AlMithaq.Features.Sunnah.SunnahStore.Load(pending[0].Track).Learned.Contains(pending[0].Lesson)?"بقي التطبيق":"الفهم والتطبيق"):"\nأتممت مهامك المختارة ✓");
  var achievements=await AlMithaq.Features.Home.AchievementStore.WeekAsync(_azkar);if(!_active)return;
  achievements=achievements.Where(d=>d.Day>=AlMithaq.Features.Home.AchievementMath.WeekStart(today)&&d.Day<=today).ToArray();
  var day=achievements.First(d=>d.Day==today);
  _dayProgress.Progress=day.Progress;
  _daySummary.Text=$"{day.Complete} من {day.Tasks.Length} مهام مكتملة · المتبقي {day.Tasks.Length-day.Complete}\nاضغط لعرض التفاصيل والمتابعة";
  _weeklyProgress.Progress=AlMithaq.Features.Home.AchievementMath.Progress(achievements);
  var allTasks=AlMithaq.Features.Home.AchievementMath.Tasks(achievements);
  _extraWeekly.Text=$"{allTasks.Count(t=>t.Complete)} من {allTasks.Length} مهام مكتملة\nهذا الأسبوع · اضغط للتفاصيل";
  var corpus=await HadithRepository.LoadAsync();if(!_active)return;_dailyHadithEntry=HadithRepository.Daily(corpus,DateTime.Today);
  _dailyHadithText.Text=_dailyHadithEntry.Text;_dailyHadithSource.Text=_dailyHadithEntry.Grade+" · "+_dailyHadithEntry.Attribution+" · HadeethEnc.com";
  var hints=HadithRepository.TextLines(_dailyHadithEntry.Hints);_dailyHadithBenefit.Text=hints.Length>0?"من هدي الحديث: "+hints[0]:"اقرأ شرح الحديث وتعرّف على معناه.";
  _dailyHadithText.MaxLines=5;_dailyHadithText.LineBreakMode=LineBreakMode.TailTruncation;_dailyHadithBenefit.MaxLines=2;_dailyHadithSource.MaxLines=2;
  RefreshExtraVisibility();
 }
 private async Task OpenDailyHadithAsync(){if(_dailyHadithEntry is null)return;var page=new HadithDetailPage(_dailyHadithEntry);BottomNavigation.Attach(page,_navigator,"hadith");await Navigation.PushAsync(page);}
}

