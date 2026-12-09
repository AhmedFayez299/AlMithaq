using AlMithaq.Core.Abstractions;
using AlMithaq.Core.Logic;
using AlMithaq.Shared.Controls;
namespace AlMithaq.Features.Hadith;
public sealed class HadithPage : ContentPage
{
 private readonly IAppNavigator _navigator;
 private readonly SearchBar _search=new(){Placeholder="ابحث عن موضوع، مثل فضل الصوم…",FontFamily="Almarai-Regular",FontSize=14};
 private readonly ChoicePicker _category=new(){Title="موضوع الحديث"};
 private readonly CollectionView _list=new(){SelectionMode=SelectionMode.None};
 private readonly Label _count=Ui.Label("جارٍ تحميل الأحاديث…",12);
 private readonly Button _all,_sources,_favorites;
 private readonly Button _searchToggle;
 private readonly ChoicePicker _source=new(){Title="مصدر الحديث"};
 private readonly HorizontalStackLayout _loadingDots=new(){Spacing=4,VerticalOptions=LayoutOptions.Center};
 private IDispatcherTimer? _loadingTimer;
 private int _loadingStep;
 private int _mode;
 private int _favoriteCount;
 private HadithSearchEngine? _searchEngine;
 private HadithCorpus? _corpus; private bool _onlyFavorites;
 public HadithPage(IAppNavigator navigator){
  _navigator=navigator;Ui.Page(this,"الأحاديث النبوية");_category.OwnerPage=this;
  Ui.ThemeProperty(_search,SearchBar.TextColorProperty,"AppInk");Ui.ThemeProperty(_search,SearchBar.PlaceholderColorProperty,"AppMuted");
  _all=Ui.Button("الموضوعات",()=>{_mode=0;_onlyFavorites=false;Render();},true);
  _sources=Ui.Button("المصادر",()=>{_mode=1;_onlyFavorites=false;Render();},true);
  _source.SelectionProvider=async()=>{_search.Unfocus();await Task.Delay(180);return await PopupSheet.ShowAsync(this,"مصدر الحديث",HadithSources.All.Select(x=>x.Title).ToArray(),_source.SelectedIndex,selection:true);};
  _category.SelectionProvider=async()=>{_search.Unfocus();await Task.Delay(180);return await PopupSheet.ShowAsync(this,"موضوع الحديث",_category.ItemsSource!.Cast<HadithCategory>().Select(x=>x.Title).ToArray(),_category.SelectedIndex,selection:true);};
  _source.OwnerPage=this;_source.ItemsSource=HadithSources.All;_source.SelectedIndex=0;_source.IsVisible=false;_source.SelectedIndexChanged+=(_,_)=>Render();
  _favorites=Ui.Button("المفضّلة",()=>{_mode=2;_onlyFavorites=true;Render();},true);
  _search.IsVisible=false;
  _searchToggle=Ui.Icon("\uf002","البحث في الأحاديث",()=>{ToggleSearch();return Task.CompletedTask;});
  _searchToggle.WidthRequest=_searchToggle.HeightRequest=_searchToggle.MinimumWidthRequest=_searchToggle.MinimumHeightRequest=40;
  foreach(var tab in new[]{_all,_sources,_favorites}){tab.FontSize=13;tab.Padding=new Thickness(4,2);tab.MinimumHeightRequest=44;}
  var tabs=new Grid{ColumnDefinitions={new(GridLength.Star),new(GridLength.Star),new(GridLength.Star),new(40)},ColumnSpacing=5};tabs.Add(_all);tabs.Add(_sources,1);tabs.Add(_favorites,2);tabs.Add(_searchToggle,3);
  _list.ItemTemplate=new DataTemplate(()=>{
   var title=Ui.Label("",15,true);title.MaxLines=3;title.SetBinding(Label.TextProperty,nameof(HadithEntry.Title));
   var reference=Ui.Label("",12);reference.SetBinding(Label.TextProperty,nameof(HadithEntry.Attribution));reference.MaxLines=2;Ui.ThemeProperty(reference,Label.TextColorProperty,"AppMuted");
   var star=new FavoriteHeart{Subject="الحديث"};star.SetBinding(FavoriteHeart.IsFavoriteProperty,nameof(HadithEntry.Favorite));
   star.Clicked+=(_,_)=>{if(star.BindingContext is HadithEntry h){Preferences.Set($"hadith.favorite.{h.Id}",!h.Favorite);h.RefreshFavorite();_favoriteCount+=h.Favorite?1:-1;Render();}};
   var text=Ui.Stack(title,reference);var row=new Grid{ColumnDefinitions={new(GridLength.Star),new(42)},ColumnSpacing=8};row.Add(text);row.Add(star,1);
   var tap=new TapGestureRecognizer();tap.Tapped+=async(_,_)=>{if(text.BindingContext is HadithEntry h)await OpenAsync(h);};text.GestureRecognizers.Add(tap);
   var card=ScreenDesign.Surface(row,new Thickness(12));card.Margin=new Thickness(0,0,0,8);return card;
  });
  _list.EmptyView=Ui.SearchEmptyView("لا توجد أحاديث مطابقة. جرّب كلمة أخرى أو غيّر الموضوع.",13);
  var layout=new Grid{Padding=new Thickness(12,10),RowSpacing=8,RowDefinitions={new(GridLength.Auto),new(GridLength.Auto),new(GridLength.Auto),new(GridLength.Auto),new(GridLength.Auto),new(GridLength.Star)}};
  layout.Add(tabs);layout.Add(Ui.SearchField(_search),0,1);var filters=new Grid();filters.Add(_category);filters.Add(_source);layout.Add(filters,0,2);for(var i=0;i<3;i++)_loadingDots.Add(new BoxView{WidthRequest=5,HeightRequest=5,CornerRadius=2.5,Color=Ui.Gold,Opacity=.25});var status=new HorizontalStackLayout{FlowDirection=FlowDirection.RightToLeft,Spacing=8};status.Add(_count);status.Add(_loadingDots);layout.Add(status,0,4);layout.Add(_list,0,5);Content=layout;
  _search.TextChanged+=(_,_)=>Render();_category.SelectedIndexChanged+=(_,_)=>Render();
 }
 private void ToggleSearch(){_search.IsVisible=!_search.IsVisible;_searchToggle.Text=_search.IsVisible?"\uf00d":"\uf002";SemanticProperties.SetDescription(_searchToggle,_search.IsVisible?"إغلاق بحث الأحاديث":"البحث في الأحاديث");if(_search.IsVisible)_search.Focus();else{_search.Unfocus();_search.Text="";}}
 protected override bool OnBackButtonPressed(){if(PopupSheet.Dismiss(this))return true;if(_search.IsVisible){ToggleSearch();return true;}return base.OnBackButtonPressed();}
 protected override async void OnAppearing(){base.OnAppearing();_loadingDots.IsVisible=_corpus is null;if(_corpus is null){_loadingTimer??=Dispatcher.CreateTimer();_loadingTimer.Interval=TimeSpan.FromMilliseconds(240);_loadingTimer.Tick-=LoadingTick;_loadingTimer.Tick+=LoadingTick;_loadingTimer.Start();}try{
  _corpus=await HadithRepository.LoadAsync();_searchEngine=await HadithRepository.PrepareSearchAsync();_favoriteCount=_corpus.Entries.Count(h=>h.Favorite);
  if(_category.ItemsSource is null){_category.ItemsSource=new[]{new HadithCategory{Id=0,Title="كل الموضوعات"}}.Concat(_corpus.Categories.Where(c=>c.ParentId==0 && _corpus.Entries.Any(h=>InCategory(h,c.Id)))).ToArray();_category.SelectedIndex=0;}
  Render();
 }catch(Exception ex){_count.Text="تعذّر تحميل مكتبة الأحاديث. أعد فتح القسم.";System.Diagnostics.Debug.WriteLine(ex);}finally{_loadingTimer?.Stop();_loadingDots.IsVisible=false;}}
 private void LoadingTick(object? sender,EventArgs e){_loadingStep=(_loadingStep+1)%3;for(var i=0;i<3;i++)((View)_loadingDots.Children[i]).Opacity=i==_loadingStep?1:.25;}
 protected override void OnDisappearing(){_loadingTimer?.Stop();base.OnDisappearing();}
 private bool InCategory(HadithEntry h,int id){if(id==0)return true;return h.Categories.Any(c=>{var seen=new HashSet<int>();while(c>0 && seen.Add(c)){if(c==id)return true;c=_corpus?.Categories.FirstOrDefault(x=>x.Id==c)?.ParentId??0;}return false;});}
 private void Render(){_category.IsVisible=_mode==0;_source.IsVisible=_mode==1;if(_corpus is null)return;var query=ArabicSearch.Normalize(_search.Text??"");var id=(_category.SelectedItem as HadithCategory)?.Id??0;
  var candidates=_corpus.Entries.Where(h=>(!_onlyFavorites||h.Favorite)&&(_mode!=0||InCategory(h,id))&&(_mode!=1||HadithSources.Matches(h.Attribution,(_source.SelectedItem as HadithSource)?.Key??"all"))).ToArray();var matches=_searchEngine?.Find(candidates,query)??candidates;if(_list.ItemsSource is not HadithEntry[] previous || !previous.Select(h=>h.Id).SequenceEqual(matches.Select(h=>h.Id))) _list.ItemsSource=matches;
  _favorites.Text=$"المفضّلة ({_favoriteCount})";
  _count.Text=$"{matches.Length} حديث · المصدر: HadeethEnc.com";Ui.StyleChoice(_all,_mode==0);Ui.StyleChoice(_sources,_mode==1);Ui.StyleChoice(_favorites,_mode==2);
 }
 private async Task OpenAsync(HadithEntry h){var page=new HadithDetailPage(h);BottomNavigation.Attach(page,_navigator,"hadith");await Navigation.PushAsync(page);}
}
public sealed class HadithDetailPage : ContentPage
{
 private bool _leaving;
 protected override bool OnBackButtonPressed(){
  if(PopupSheet.Dismiss(this))return true;
  if(Navigation.NavigationStack.Count<=1)return base.OnBackButtonPressed();
  if(!_leaving){_leaving=true;_ = LeaveAsync();}return true;
 }
 private async Task LeaveAsync(){try{await Navigation.PopAsync();}finally{_leaving=false;}}
 public HadithDetailPage(HadithEntry h){Ui.Page(this,"حديث نبوي");NavigationPage.SetHasBackButton(this,false);
  var title=Ui.Label(h.Title,17,true);var text=Ui.Label(h.Text,18);text.LineHeight=1.35;
  var source=Ui.Label($"{h.Grade} · {h.Attribution}",13,true);source.TextColor=Ui.Gold;
  var star=new FavoriteHeart{Subject="الحديث",IsFavorite=h.Favorite};
  var favoriteCaption=Ui.Label(h.Favorite?"محفوظ في المفضّلة":"إضافة للمفضّلة",13);favoriteCaption.VerticalOptions=LayoutOptions.Center;
  star.Clicked+=(_,_)=>{Preferences.Set($"hadith.favorite.{h.Id}",!h.Favorite);h.RefreshFavorite();star.IsFavorite=h.Favorite;favoriteCaption.Text=h.Favorite?"محفوظ في المفضّلة":"إضافة للمفضّلة";};
  var body=Ui.Stack(ScreenDesign.Surface(Ui.Stack(title,source,text)),Ui.Row(star,favoriteCaption));
  void Section(string heading,string value){if(!string.IsNullOrWhiteSpace(value))body.Add(ScreenDesign.Surface(Ui.Stack(Ui.Label(heading,15,true),Ui.Label(value,15))));}
  Section("شرح الحديث",h.Explanation);var hints=HadithRepository.TextLines(h.Hints);if(hints.Length>0)Section("من فوائد الحديث",string.Join("\n\n",hints));
  if(!string.IsNullOrWhiteSpace(h.Words)){try{using var words=JsonDocument.Parse(h.Words);Section("معاني الكلمات",string.Join("\n",words.RootElement.EnumerateArray().Select(w=>(w.TryGetProperty("word",out var a)?a.GetString():"")+": "+(w.TryGetProperty("meaning",out var b)?b.GetString():""))));}catch(JsonException){Section("معاني الكلمات",h.Words);}}
  Section("المراجع",h.Reference);
  body.Add(Ui.Label($"المصدر والناشر: موسوعة الأحاديث النبوية HadeethEnc.com · الحديث {h.Id} · إصدار المحتوى {h.Version} · نسخة 1 ديسمبر 2026. النص والشرح محفوظان كما وردا في المصدر.",11));
  body.Add(Ui.AsyncButton("عرض الحديث في المصدر",()=>Browser.Default.OpenAsync(HadithRepository.SourceUrl(h.Id)),true));
  body.Add(Ui.AsyncButton("مشاركة الحديث",()=>Share.Default.RequestAsync(new ShareTextRequest{Title="حديث نبوي",Text=h.Text+"\n"+h.Attribution+" · "+h.Grade+"\n"+HadithRepository.SourceUrl(h.Id)}),true));
  body.Padding=new Thickness(14,12,14,24);body.Spacing=9;Content=new ScrollView{Content=body};
 }
}
