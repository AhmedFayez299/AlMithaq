namespace AlMithaq.Shared.Controls;
public sealed class WeekDayRing:GraphicsView,IDrawable
{
    private readonly int _day;private readonly double _progress;private readonly bool _current,_future;
    public WeekDayRing(int day,double progress,bool current,bool future){_day=day;_progress=Math.Clamp(progress,0,1);_current=current;_future=future;Drawable=this;InputTransparent=true;var weak=new WeakReference<WeekDayRing>(this);Action? changed=null;changed=()=>{if(weak.TryGetTarget(out var view))view.Invalidate();else AppAppearance.Changed-=changed;};AppAppearance.Changed+=changed;}
    public void Draw(ICanvas canvas,RectF bounds)
    {
        var side=Math.Min(bounds.Width,bounds.Height)-5;var x=(bounds.Width-side)/2;var y=(bounds.Height-side)/2;
        canvas.StrokeSize=_current?2.5f:2;canvas.StrokeColor=AppAppearance.IsDark?Color.FromArgb("#345344"):Color.FromArgb("#DED9C7");canvas.DrawEllipse(x,y,side,side);
        if(_progress>0){canvas.StrokeColor=Ui.Gold;if(_progress>=1)canvas.DrawEllipse(x,y,side,side);else canvas.DrawArc(x,y,side,side,90,(float)(90-_progress*360),true,false);}
        if(_current&&_progress==0){canvas.StrokeColor=Ui.Gold;canvas.DrawEllipse(x,y,side,side);}
        canvas.FontColor=_future?Ui.Ink.WithAlpha(.45f):Ui.Ink;canvas.FontSize=12;canvas.DrawString(_day.ToString(),bounds,HorizontalAlignment.Center,VerticalAlignment.Center);
    }
}
