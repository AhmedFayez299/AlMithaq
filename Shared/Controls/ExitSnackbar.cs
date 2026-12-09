using System.Diagnostics;
namespace AlMithaq.Shared.Controls;

public static class ExitSnackbar
{
    private static long _firstPress;
    private static CancellationTokenSource? _hint;
    private static Grid? _host,_overlay;
    private static readonly TimeSpan ExitWindow = TimeSpan.FromSeconds(2);
    public static void Reset()
    {
        _firstPress=0;
        _hint?.Cancel();_hint?.Dispose();_hint=null;
        if(_host is not null && _overlay is not null)_host.Remove(_overlay);
        _host=null;_overlay=null;
    }
    public static async Task ShowAsync(ContentPage? owner)
    {
        var now=Stopwatch.GetTimestamp();
        if(_firstPress!=0 && Stopwatch.GetElapsedTime(_firstPress,now)<=ExitWindow)
        {
            Reset();
#if ANDROID
            Platform.CurrentActivity?.Finish();
#else
            Application.Current?.Quit();
#endif
            return;
        }
        Reset();_firstPress=now;
        if(owner is null)return;
        var lifetime=_hint=new CancellationTokenSource();
        var label=Ui.Label("أضغط مرة أخرى للخروج",14);
        label.TextColor=Colors.White;label.HorizontalTextAlignment=TextAlignment.Center;
        var bubble=new Border {
            Content=label,Padding=new Thickness(16,10),StrokeThickness=0,
            BackgroundColor=Ui.Green,HorizontalOptions=LayoutOptions.Center,VerticalOptions=LayoutOptions.End,
            StrokeShape=new Microsoft.Maui.Controls.Shapes.RoundRectangle {CornerRadius=12}
        };
        var overlay=new Grid {Padding=new Thickness(12,0,12,86),ZIndex=1000,InputTransparent=true,CascadeInputTransparent=true,SafeAreaEdges=SafeAreaEdges.None};
        overlay.Add(bubble);
        var host=PopupSheet.Host(owner);host.Add(overlay);_host=host;_overlay=overlay;
        try
        {
            await Task.Delay(ExitWindow,lifetime.Token);
            if(ReferenceEquals(_overlay,overlay))Reset();
        }
        catch(OperationCanceledException) { }
    }
}

