using Microsoft.Maui.Graphics.Platform;
namespace AlMithaq.Shared.Controls;

public sealed class HomeSectionDivider : GraphicsView, IDrawable
{
 private static readonly Lazy<Task<Microsoft.Maui.Graphics.IImage>> LightArtwork=new(()=>LoadAsync("home_mithaq_divider.png"));
 private static readonly Lazy<Task<Microsoft.Maui.Graphics.IImage>> DarkArtwork=new(()=>LoadAsync("home_mithaq_divider_dark.png"));
 private static readonly Lazy<Task<Microsoft.Maui.Graphics.IImage>> MintArtwork=new(()=>LoadAsync("home_mithaq_divider_mint.png"));
 private Microsoft.Maui.Graphics.IImage? _light,_dark,_mint;
 public HomeSectionDivider(){
  Drawable=this;HeightRequest=60;Margin=new Thickness(2,6);InputTransparent=true;
  var weak=new WeakReference<HomeSectionDivider>(this);Action? changed=null;
  changed=()=>{if(weak.TryGetTarget(out var view))view.Invalidate();else AppAppearance.Changed-=changed;};AppAppearance.Changed+=changed;
  Loaded+=async(_,_)=>{try{_light=await LightArtwork.Value;_dark=await DarkArtwork.Value;_mint=await MintArtwork.Value;Invalidate();}catch(Exception ex){System.Diagnostics.Debug.WriteLine(ex);}};
 }
 private static async Task<Microsoft.Maui.Graphics.IImage> LoadAsync(string name){
  using var stream=await FileSystem.OpenAppPackageFileAsync(HomeArtworkAssets.Name(name)).ConfigureAwait(false);
  return PlatformImage.FromStream(stream);
 }
 public void Draw(ICanvas canvas,RectF bounds){
  var image=AppAppearance.IsDark?_dark:_light;
  if(image is null || bounds.Width<=0 || bounds.Height<=0)return;
  // Fit the central transparent band while preserving the complete side ribbons.
  var bandHeight=image.Height*.42f;
  var scale=Math.Min(bounds.Width/image.Width,bounds.Height/bandHeight);
  var width=image.Width*scale;var height=image.Height*scale;
  canvas.SaveState();canvas.ClipRectangle(bounds);
    var x=bounds.Center.X-width/2;var y=bounds.Center.Y-height/2;
  if(AppAppearance.IsDark && _mint is not null){
   // Keep the approved white word and its gold medallion exactly unchanged.
   // Only the two exterior ribbon bands use the app's light mint accent.
   var left=x+width*.412f;var right=x+width*.588f;
   canvas.SaveState();canvas.ClipRectangle(bounds.X,bounds.Y,left-bounds.X,bounds.Height);
   canvas.DrawImage(_mint,x,y,width,height);canvas.RestoreState();
   canvas.SaveState();canvas.ClipRectangle(right,bounds.Y,bounds.Right-right,bounds.Height);
   canvas.DrawImage(_mint,x,y,width,height);canvas.RestoreState();
   canvas.SaveState();canvas.ClipRectangle(left,bounds.Y,right-left,bounds.Height);
   canvas.DrawImage(image,x,y,width,height);canvas.RestoreState();
  }else canvas.DrawImage(image,x,y,width,height);
  canvas.RestoreState();
 }
}

