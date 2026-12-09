namespace AlMithaq.Shared.Controls;

public static class TogglePalette
{
    private static readonly List<WeakReference<Switch>> Controls=[];
    static TogglePalette(){AppAppearance.Changed+=()=>{foreach(var weak in Controls.ToArray())if(weak.TryGetTarget(out var toggle))Apply(toggle);else Controls.Remove(weak);};}
    public static void Register(Switch toggle){if(!Controls.Any(x=>x.TryGetTarget(out var t)&&ReferenceEquals(t,toggle)))Controls.Add(new(toggle));Apply(toggle);}
    public static void Apply(Switch toggle)
    {
#if ANDROID
        if(toggle.Handler?.PlatformView is not global::AndroidX.AppCompat.Widget.SwitchCompat native||native.Handle==IntPtr.Zero)return;
        var on=global::Android.Graphics.Color.ParseColor(AppAppearance.IsDark?"#83D8B5":"#176B57").ToArgb();
        var off=global::Android.Graphics.Color.ParseColor(AppAppearance.IsDark?"#617F70":"#80998A").ToArgb();
        var disabled=global::Android.Graphics.Color.ParseColor(AppAppearance.IsDark?"#425C4F":"#B6C1B9").ToArgb();
        native.TrackTintList=new global::Android.Content.Res.ColorStateList(new[]{new[]{-global::Android.Resource.Attribute.StateEnabled},new[]{global::Android.Resource.Attribute.StateChecked},Array.Empty<int>()},new[]{disabled,on,off});
        native.ThumbTintList=new global::Android.Content.Res.ColorStateList(new[]{new[]{-global::Android.Resource.Attribute.StateEnabled},Array.Empty<int>()},new[]{global::Android.Graphics.Color.ParseColor("#BBC8BE").ToArgb(),global::Android.Graphics.Color.ParseColor("#FFF8EC").ToArgb()});
#elif IOS
        if(toggle.Handler?.PlatformView is not UIKit.UISwitch native)return;
        var off=AppAppearance.IsDark?UIKit.UIColor.FromRGB(97,127,112):UIKit.UIColor.FromRGB(128,153,138);
        native.OnTintColor=AppAppearance.IsDark?UIKit.UIColor.FromRGB(131,216,181):UIKit.UIColor.FromRGB(23,107,87);
        native.ThumbTintColor=UIKit.UIColor.FromRGB(255,248,236);native.TintColor=off;native.BackgroundColor=toggle.IsToggled?UIKit.UIColor.Clear:off;
        native.Layer.CornerRadius=16;native.ClipsToBounds=true;
#endif
    }
}
