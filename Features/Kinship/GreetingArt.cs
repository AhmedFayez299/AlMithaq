namespace AlMithaq.Features.Kinship;

public sealed class GreetingArt(int kind,GreetingPalette palette,bool frame=false):IDrawable
{
    private readonly Color _paper=Color.FromArgb(palette.Paper),_ink=Color.FromArgb(palette.Ink),_gold=Color.FromArgb(palette.Accent),_soft=Color.FromArgb(palette.Soft);
    public void Draw(ICanvas c,RectF bounds)
    {
        c.SaveState();
        if(frame){c.Scale(bounds.Width/1000,bounds.Height/1000);DrawFrame(c);}
        else{var scale=Math.Min(bounds.Width/180,bounds.Height/145);c.Translate(bounds.Center.X-90*scale,bounds.Center.Y-72*scale);c.Scale(scale,scale);DrawArtwork(c);}
        c.RestoreState();
    }
    private void Star(ICanvas c,float x,float y,float r,Color color)
    {
        var p=new PathF();for(var i=0;i<16;i++){var a=-Math.PI/2+i*Math.PI/8;var length=i%2==0?r:r*.54f;var px=x+(float)Math.Cos(a)*length;var py=y+(float)Math.Sin(a)*length;if(i==0)p.MoveTo(px,py);else p.LineTo(px,py);}p.Close();c.FillColor=color;c.FillPath(p);
    }
    private void Leaves(ICanvas c,float x,float y,float angle)
    {
        c.SaveState();c.Translate(x,y);c.Rotate(angle);c.StrokeColor=_gold;c.StrokeSize=3;
        var stem=new PathF();stem.MoveTo(0,0);stem.CurveTo(35,-5,65,-35,95,-75);c.DrawPath(stem);
        for(var i=0;i<4;i++){c.SaveState();c.Translate(18+i*20,-i*14);c.Rotate(i%2==0?-40:28);c.FillColor=_ink;c.FillEllipse(0,-14,27,12);c.RestoreState();}
        c.RestoreState();
    }
    private void DrawFrame(ICanvas c)
    {
        c.StrokeColor=_gold;c.StrokeSize=3;
        if(kind is 0 or 8 or 9 or 10 or 11)
        {
            c.DrawRoundedRectangle(21,21,958,958,20);c.StrokeSize=1;c.DrawRoundedRectangle(32,32,936,936,18);
            foreach(var corner in new[]{(48f,48f,0f),(952f,48f,90f),(952f,952f,180f),(48f,952f,270f)})
            {
                c.SaveState();c.Translate(corner.Item1,corner.Item2);c.Rotate(corner.Item3);
                for(var i=0;i<4;i++){c.StrokeSize=i%2==0?4:2;var vine=new PathF();vine.MoveTo(0,95-i*17);vine.CurveTo(75-i*8,95,95,25,100+i*15,0);c.DrawPath(vine);}
                Star(c,30,30,20,_gold);Star(c,30,30,12,_paper);c.RestoreState();
            }
        }
        if(kind>=8)
        {
            for(var i=0;i<15;i++){var x=150+i*50;var y=kind==9?35:23;Star(c,x,y,kind==10?10:5,_gold);Star(c,x,1000-y,kind==10?10:5,_gold);}
            if(kind==8||kind==11){foreach(var y in new[]{210f,500f,790f}){Star(c,30,y,17,_gold);Star(c,970,y,17,_gold);Star(c,30,y,10,_paper);Star(c,970,y,10,_paper);}}
            if(kind==9){c.StrokeSize=5;c.DrawLine(18,165,18,835);c.DrawLine(982,165,982,835);}
            if(kind==10){for(var y=150;y<=850;y+=45){c.DrawCircle(27,y,6);c.DrawCircle(973,y,6);}}
            if(kind==11){c.StrokeSize=1;for(var i=0;i<3;i++)c.DrawRoundedRectangle(38+i*6,38+i*6,924-i*12,924-i*12,18);}
        }
        if(kind is 0 or 1){c.DrawRoundedRectangle(24,24,952,952,30);c.StrokeSize=1.5f;c.DrawRoundedRectangle(37,37,926,926,24);}
        if(kind==0){foreach(var x in new[]{32f,500f,968f})foreach(var y in new[]{32f,968f}){c.FillColor=_paper;c.FillCircle(x,y,22);Star(c,x,y,20,_gold);Star(c,x,y,14,_paper);}}
        if(kind==2){Leaves(c,45,145,0);Leaves(c,955,145,-90);Leaves(c,45,855,90);Leaves(c,955,855,180);c.DrawLine(180,30,820,30);c.DrawLine(180,970,820,970);}
        if(kind==3){var p=new PathF();p.MoveTo(35,955);p.LineTo(35,245);p.CurveTo(35,100,360,70,500,25);p.CurveTo(640,70,965,100,965,245);p.LineTo(965,955);c.DrawPath(p);c.DrawLine(35,955,965,955);c.StrokeSize=1;c.DrawRoundedRectangle(50,50,900,900,36);}
        if(kind==4){c.DrawRoundedRectangle(28,28,944,944,22);for(var x=100;x<=900;x+=100){Star(c,x,35,10,_gold);Star(c,x,965,10,_gold);}foreach(var y in new[]{210f,500f,790f}){Star(c,30,y,12,_gold);Star(c,970,y,12,_gold);}}
        if(kind==5){foreach(var y in new[]{25f,38f,962f,975f})c.DrawLine(40,y,960,y);c.DrawLine(25,75,25,925);c.DrawLine(975,75,975,925);Star(c,500,30,17,_gold);Star(c,500,970,17,_gold);}
        if(kind==6){c.FillColor=_gold;for(var x=30;x<=970;x+=25){c.FillCircle(x,30,3.5f);c.FillCircle(x,970,3.5f);}for(var y=55;y<=945;y+=25){c.FillCircle(30,y,3.5f);c.FillCircle(970,y,3.5f);}c.StrokeSize=1;c.DrawRoundedRectangle(42,42,916,916,25);}
        if(kind==7){foreach(var x in new[]{30f,970f})foreach(var y in new[]{30f,970f}){var dx=x<500?1:-1;var dy=y<500?1:-1;c.DrawLine(x,y,x+dx*95,y);c.DrawLine(x,y,x,y+dy*95);}Star(c,500,32,9,_gold);Star(c,500,968,9,_gold);}
    }
    private void DrawArtwork(ICanvas c)
    {
        c.FillColor=_soft.WithAlpha(.45f);c.FillEllipse(42,125,100,8);
        c.StrokeSize=2;c.StrokeColor=_gold;c.FillColor=_gold;
        switch(kind)
        {
            case 0:
                c.FillColor=_gold;c.FillCircle(82,70,51);c.FillColor=_ink;c.FillCircle(82,70,47);c.FillColor=_paper;c.FillCircle(102,54,46);Star(c,135,37,12,_gold);Star(c,142,92,6,_gold);break;
            case 1:
                c.FillColor=_gold;c.FillRoundedRectangle(48,97,11,28,4);c.FillRoundedRectangle(112,97,11,28,4);
                for(var i=0;i<9;i++){var a=i*Math.PI*2/9;var x=82+(float)Math.Cos(a)*38;var y=76+(float)Math.Sin(a)*24;c.FillColor=Color.FromArgb("#FFFDF5");c.FillCircle(x,y,20);c.StrokeColor=_gold;c.DrawCircle(x,y,20);}
                c.FillColor=Color.FromArgb("#FFFDF5");c.FillEllipse(48,47,74,61);c.FillColor=Color.FromArgb("#554432");c.FillRoundedRectangle(116,52,34,44,15);c.FillEllipse(105,48,22,11);c.FillEllipse(143,48,19,11);
                c.FillColor=Colors.White;c.FillCircle(126,67,3.5f);c.FillCircle(140,67,3.5f);c.FillColor=Colors.Black;c.FillCircle(127,67,1.5f);c.FillCircle(139,67,1.5f);c.StrokeColor=_gold;c.DrawLine(127,83,138,83);Star(c,36,34,9,_gold);Star(c,153,111,6,_gold);break;
            case 2:
                c.DrawCircle(90,19,10);c.FillRoundedRectangle(65,42,50,72,8);c.FillRectangle(60,114,60,7);
                var roof=new PathF();roof.MoveTo(61,41);roof.LineTo(90,24);roof.LineTo(119,41);roof.Close();c.FillPath(roof);c.FillColor=_soft;c.FillRoundedRectangle(72,50,36,55,7);c.FillColor=Color.FromArgb("#FFD678");c.FillEllipse(80,62,20,35);c.StrokeColor=_gold;c.DrawLine(90,46,90,109);Star(c,40,62,8,_gold);Star(c,143,72,11,_gold);break;
            case 3:
                c.FillColor=_ink;c.FillRoundedRectangle(49,74,82,48,3);var dome=new PathF();dome.MoveTo(54,75);dome.CurveTo(54,48,77,44,90,29);dome.CurveTo(103,44,126,48,126,75);dome.Close();c.FillPath(dome);
                c.FillColor=_gold;c.FillRectangle(34,37,9,85);c.FillRectangle(137,37,9,85);c.FillCircle(38,29,7);c.FillCircle(141,29,7);c.FillCircle(90,25,4);c.FillColor=_paper;c.FillRoundedRectangle(80,93,20,30,10);break;
            case 4:
                Leaves(c,34,115,0);Leaves(c,146,115,-90);foreach(var x in new[]{66f,112f}){for(var i=0;i<6;i++){c.SaveState();c.Translate(x,65);c.Rotate(i*60);c.FillColor=_soft;c.FillEllipse(-8,-28,16,26);c.RestoreState();}c.FillColor=_gold;c.FillCircle(x,65,9);}break;
            case 5:
                c.FillColor=_ink;var heart=new PathF();heart.MoveTo(90,116);heart.CurveTo(20,78,33,22,66,29);heart.CurveTo(80,30,85,43,90,49);heart.CurveTo(96,36,104,28,118,29);heart.CurveTo(156,30,164,79,90,116);heart.Close();c.FillPath(heart);Star(c,36,29,8,_gold);Star(c,147,110,9,_gold);break;
            case 6:
                c.StrokeColor=_gold;var cord=new PathF();cord.MoveTo(20,25);cord.CurveTo(70,62,110,62,160,25);c.DrawPath(cord);foreach(var item in new[]{(50f,65f,16f),(90f,91f,23f),(133f,65f,16f)}){c.DrawLine(item.Item1,40,item.Item1,item.Item2-15);Star(c,item.Item1,item.Item2,item.Item3,_gold);}break;
            case 7:
                c.FillColor=Color.FromArgb("#25352D");c.FillRoundedRectangle(42,43,90,78,4);c.FillColor=Color.FromArgb("#17251E");var side=new PathF();side.MoveTo(132,43);side.LineTo(151,55);side.LineTo(151,112);side.LineTo(132,121);side.Close();c.FillPath(side);c.FillColor=_gold;c.FillRectangle(42,61,90,10);c.FillRoundedRectangle(98,85,18,36,2);Star(c,34,24,8,_gold);Star(c,148,29,10,_gold);break;
            case 8:
                c.FillColor=_soft;c.FillRoundedRectangle(41,54,98,70,7);c.FillColor=_ink;c.FillRoundedRectangle(35,46,110,18,4);c.FillColor=_gold;c.FillRectangle(82,46,16,78);c.DrawEllipse(55,22,34,25);c.DrawEllipse(91,22,34,25);Star(c,34,28,8,_gold);Star(c,151,91,7,_gold);break;
            case 9:
                Leaves(c,55,122,0);Leaves(c,125,122,-90);foreach(var flower in new[]{(59f,52f),(92f,35f),(123f,63f)}){for(var i=0;i<8;i++){c.SaveState();c.Translate(flower.Item1,flower.Item2);c.Rotate(i*45);c.FillColor=i%2==0?_gold:_soft;c.FillEllipse(-6,-22,12,22);c.RestoreState();}c.FillColor=_ink;c.FillCircle(flower.Item1,flower.Item2,7);}break;
            case 10:
                c.SaveState();c.Translate(-8,-5);c.Scale(.77f,.77f);new GreetingArt(3,palette).DrawArtwork(c);c.RestoreState();c.FillColor=_gold;c.FillCircle(137,39,31);c.FillColor=_paper;c.FillCircle(149,30,29);Star(c,158,83,9,_gold);break;
            case 11:
                foreach(var pos in new[]{(18f,12f,.68f),(81f,35f,.53f)}){c.SaveState();c.Translate(pos.Item1,pos.Item2);c.Scale(pos.Item3,pos.Item3);new GreetingArt(2,palette).DrawArtwork(c);c.RestoreState();}Star(c,144,28,9,_gold);break;
            case 12:
                c.FillColor=_gold;c.FillRoundedRectangle(48,45,85,75,14);c.FillColor=_soft;c.FillRoundedRectangle(54,50,69,60,9);c.StrokeColor=_gold;c.StrokeSize=5;c.DrawEllipse(113,54,31,40);c.FillColor=_ink;foreach(var dx in new[]{65f,83f,101f})c.FillEllipse(dx,85,13,19);c.StrokeSize=2;c.DrawArc(70,15,12,28,0,150,false,false);c.DrawArc(92,10,12,30,0,150,false,false);break;
            case 13:
                c.FillColor=_gold;c.FillRoundedRectangle(32,50,116,74,7);c.FillColor=_soft;var flap=new PathF();flap.MoveTo(34,52);flap.LineTo(90,91);flap.LineTo(146,52);flap.Close();c.FillPath(flap);c.StrokeColor=_paper;c.DrawLine(34,122,72,87);c.DrawLine(146,122,108,87);c.SaveState();c.Translate(54,5);c.Scale(.4f,.4f);new GreetingArt(5,palette).DrawArtwork(c);c.RestoreState();break;
            case 14:
                foreach(var balloon in new[]{(54f,56f),(91f,38f),(128f,61f)}){c.StrokeColor=_gold;var stringPath=new PathF();stringPath.MoveTo(balloon.Item1,balloon.Item2+20);stringPath.CurveTo(balloon.Item1-12,105,110,111,91,132);c.DrawPath(stringPath);c.FillColor=balloon.Item1==91?_gold:_ink;c.FillEllipse(balloon.Item1-19,balloon.Item2-27,38,50);c.FillColor=Colors.White.WithAlpha(.4f);c.FillEllipse(balloon.Item1-11,balloon.Item2-18,6,16);}break;
            case 15:
                c.FillColor=_gold;c.FillRoundedRectangle(83,49,13,78,5);foreach(var angle in new[]{-70f,-35f,0f,35f,70f}){c.SaveState();c.Translate(90,55);c.Rotate(angle);c.FillColor=_ink;var leaf=new PathF();leaf.MoveTo(0,0);leaf.CurveTo(-44,-58,20,-54,0,0);leaf.Close();c.FillPath(leaf);c.RestoreState();}c.FillColor=_gold;c.FillCircle(80,60,5);c.FillCircle(99,63,5);break;
        }
    }
}
