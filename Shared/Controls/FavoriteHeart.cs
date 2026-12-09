namespace AlMithaq.Shared.Controls;
// Vector heart: the same empty/filled shape on Android and iOS, without font dependencies.
public sealed class FavoriteHeart : ContentView, IDrawable
{
 public static readonly BindableProperty IsFavoriteProperty=BindableProperty.Create(nameof(IsFavorite),typeof(bool),typeof(FavoriteHeart),false,propertyChanged:(b,_,_)=>((FavoriteHeart)b).Refresh());
 public bool IsFavorite {get=>(bool)GetValue(IsFavoriteProperty);set=>SetValue(IsFavoriteProperty,value);}
 public string Subject {get;set;}="العنصر";
 public string? ActionDescription {get;set;}
 public event EventHandler? Clicked;
 private readonly GraphicsView _art;private readonly Button _hit;
 public FavoriteHeart(){
  WidthRequest=HeightRequest=MinimumWidthRequest=MinimumHeightRequest=40;VerticalOptions=LayoutOptions.Center;
  _art=new GraphicsView{Drawable=this,InputTransparent=true};
  _hit=new Button{BackgroundColor=Colors.Transparent,BorderWidth=0,Padding=0,CornerRadius=16,MinimumWidthRequest=40,MinimumHeightRequest=40};
  _hit.Clicked+=(_,_)=>Clicked?.Invoke(this,EventArgs.Empty);
  var host=new Grid();host.Add(_art);host.Add(_hit);Content=host;Loaded+=(_,_)=>Refresh();
  var weak=new WeakReference<FavoriteHeart>(this);Action? changed=null;changed=()=>{if(weak.TryGetTarget(out var heart))heart.Refresh();else AppAppearance.Changed-=changed;};AppAppearance.Changed+=changed;
 }
 private void Refresh(){_art.Invalidate();SemanticProperties.SetDescription(_hit,ActionDescription??(IsFavorite?"إزالة "+Subject+" من المفضلة":"إضافة "+Subject+" إلى المفضلة"));}
 public void Draw(ICanvas c,RectF bounds){
  c.SaveState();var size=Math.Min(bounds.Width,bounds.Height);c.Translate(bounds.X+(bounds.Width-size)/2,bounds.Y+(bounds.Height-size)/2);c.Scale(size/40,size/40);c.Translate(5,5);c.Scale(.75f,.75f);
  var p=new PathF();p.MoveTo(20,30);p.CurveTo(17,27,7,21,7,14);p.CurveTo(7,7,15,6,20,12);p.CurveTo(25,6,33,7,33,14);p.CurveTo(33,21,23,27,20,30);p.Close();
  c.StrokeSize=1.9f;c.StrokeLineJoin=LineJoin.Round;c.StrokeColor=IsFavorite?Color.FromArgb("#D93B48"):Ui.Ink;c.FillColor=Color.FromArgb("#D93B48");if(IsFavorite)c.FillPath(p);else c.DrawPath(p);c.RestoreState();
 }
}
