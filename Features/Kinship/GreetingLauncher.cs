namespace AlMithaq.Features.Kinship;
public sealed class GreetingLauncher:IDrawable
{
    public void Draw(ICanvas c,RectF r)
    {
        c.SaveState();c.Scale(r.Width/42,r.Height/42);
        c.FillColor=Color.FromArgb("#B58A35").WithAlpha(.18f);c.FillRoundedRectangle(5,11,34,26,5);
        c.FillColor=Color.FromArgb("#FFF5DD");c.FillRoundedRectangle(3,7,34,26,4);c.StrokeColor=Color.FromArgb("#B58A35");c.StrokeSize=1.3f;c.DrawRoundedRectangle(3,7,34,26,4);
        c.FillColor=Color.FromArgb("#176B58");c.FillCircle(13,18,5);c.FillColor=Color.FromArgb("#FFF5DD");c.FillCircle(15,16,4.7f);
        c.StrokeColor=Color.FromArgb("#176B58");c.StrokeSize=1.6f;c.DrawLine(22,16,31,16);c.DrawLine(22,21,29,21);c.StrokeColor=Color.FromArgb("#B58A35");c.DrawLine(9,28,30,28);
        c.RestoreState();
    }
}
