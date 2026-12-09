using AlMithaq.Shared.Controls;
namespace AlMithaq.Features.Kinship;

internal static class KinshipDialog
{
    public static async Task<bool> ConfirmAsync(ContentPage page,string title,string glyph,string message,string detail,string accept,string cancel)
    {
        var answer=await PopupSheet.PresentAsync<string>(page,title,done=>
        {
            Label Text(string value,double size,bool bold=false){var label=Ui.Label(value,size,bold);label.FlowDirection=FlowDirection.LeftToRight;label.HorizontalTextAlignment=TextAlignment.End;label.HorizontalOptions=LayoutOptions.Fill;return label;}
            var symbol=new Label{Text=glyph,FontFamily="FontIconSolid",FontSize=23,HorizontalTextAlignment=TextAlignment.Center,VerticalTextAlignment=TextAlignment.Center};Ui.ThemeProperty(symbol,Label.TextColorProperty,"AppChoiceIcon");
            var badge=Ui.Card(symbol);badge.Padding=0;badge.WidthRequest=badge.HeightRequest=48;badge.Margin=0;badge.StrokeThickness=0;badge.StrokeShape=new Microsoft.Maui.Controls.Shapes.RoundRectangle{CornerRadius=16};Ui.ThemeProperty(badge,Border.BackgroundColorProperty,"AppSoft");
            var intro=new Grid{FlowDirection=FlowDirection.RightToLeft,ColumnDefinitions={new(48),new(GridLength.Star)},ColumnSpacing=12};intro.Add(badge);var question=Text(message,16,true);question.VerticalOptions=LayoutOptions.Center;intro.Add(question,1);
            var note=Ui.Card(Text(detail,13));note.Padding=new Thickness(12,10);note.Margin=0;note.StrokeThickness=0;Ui.ThemeProperty(note,Border.BackgroundColorProperty,"AppSoft");
            var yes=Ui.Button(accept,()=>done("yes"));var no=Ui.Button(cancel,()=>done("no"),true);
            foreach(var button in new[]{yes,no}){button.FontSize=13;button.MinimumHeightRequest=44;button.Padding=new Thickness(10,7);button.CornerRadius=14;}
            var actions=new Grid{FlowDirection=FlowDirection.RightToLeft,ColumnDefinitions={new(new GridLength(1.4,GridUnitType.Star)),new(GridLength.Star)},ColumnSpacing=8};actions.Add(yes);actions.Add(no,1);
            var body=Ui.Stack(intro,note,actions);body.Spacing=14;return body;
        });
        return answer=="yes";
    }
}
