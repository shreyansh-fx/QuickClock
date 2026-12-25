using System;
using System.Windows;
using System.Windows.Media;

namespace QuickClock;

public sealed partial class StyledFace
{
    private string ShortDate => now.ToString("ddd, dd MMM").ToUpper() + period;

    private void Original()
    {
        dc.DrawRoundedRectangle(Fade("#D1272931","#D00D0E14"),new Pen(Paint("#77FFFFFF"),1),
            new Rect(1,1,278,118),22,22);
        Label(ShortDate,67,21,112,12,"#D6D6D8","Consolas");
        Circle(256,21,4,"#FF4148");
        Digits(time,140,73,270,82,Brushes.WhiteSmoke);
    }

    private void LockScreen()
    {
        // Nothing behind the numbers. A narrow keyline keeps white type legible on light desktops.
        Digits(time,140,46,278,85,Paint("#88000000"),outline:"#44000000",stroke:4);
        Digits(time,140,44,278,85,Brushes.White,outline:"#44000000",stroke:0.8);
        Label(now.ToString("dddd, MMMM d")+period,140,103,260,15,"#FFFFFF","Segoe UI Semibold",false,"#66000000");
    }

    private void Flip()
    {
        for (int i=0;i<4;i++)
        {
            int x = 6 + i*66 + (i>=2 ? 10 : 0);
            dc.DrawRoundedRectangle(Fade("#44464C","#17181B"),new Pen(Paint("#66686D"),1),
                new Rect(x,4,60,88),8,8);
            Box(x,48,60,44,7,"#222328");
            Digits(time[i<2 ? i : i+1].ToString(),x+30,48,55,66,Paint("#FFF8E9"),bold:true);
            Line(x,48,x+60,48,"#E009090B",2);
            Line(x+2,50,x+58,50,"#38FFFFFF");
            foreach (int side in new[] { x, x+56 }) Box(side,43,4,10,1,"#0D0D10");
        }
        Box(62,98,156,21,6,"#E91B1B20");
        Label(ShortDate,140,108,138,10,"#E4DED1","Consolas",true);
    }

    private void Bauhaus()
    {
        // A real analog dial shares the minute and hour used by the numerals.
        Box(54,15,222,90,2,"#FFF0CC");
        Box(234,15,42,12,0,"#F7BA14");
        Box(93,81,183,24,0,"#2044BA");
        Circle(61,60,59,"#E94726");
        Circle(61,60,51,"#FFF0CC");
        for(int i=0;i<12;i++)
        {
            dc.PushTransform(new RotateTransform(i*30,61,60));
            Line(61,14,61,20,"#191A1E",3);
            dc.Pop();
        }
        dc.PushTransform(new RotateTransform((now.Hour%12 + now.Minute/60d)*30,61,60));
        Line(61,64,61,34,"#16171B",8);
        dc.Pop();
        dc.PushTransform(new RotateTransform(now.Minute*6,61,60));
        Line(61,67,61,23,"#2044BA",5);
        dc.Pop();
        Circle(61,60,5,"#E94726");
        Digits(time,197,54,143,44,Paint("#18181C"),true);
        Label(ShortDate,195,93,128,11,"#FFFFFF","Arial",true);
    }

    private void Lcd()
    {
        dc.DrawRoundedRectangle(Fade("#4F5352","#191C1B"),new Pen(Paint("#A6ABA6"),1),
            new Rect(2,4,276,112),13,13);
        Box(13,12,254,96,7,"#090F0B");
        dc.DrawRoundedRectangle(Fade("#97AB88","#D9E2B7"),null,new Rect(17,16,246,88),5,5);
        foreach(int x in new[]{8,272})
            foreach(int y in new[]{18,102})
            {
                Circle(x,y,3,"#979A93");
                Line(x-2,y+1,x+2,y-1,"#333333");
            }
        Label(ShortDate,102,29,138,11,"#273624","Consolas",true);
        for(int i=0;i<5;i++) Box(203+9*i,24,6,9,0,"#32422F");
        Line(26,39,254,39,"#8832422F");
        dc.PushTransform(new SkewTransform(-6,0,140,69));
        if (settings.Font == "Seven Segment")
            Digits("88:88",140,70,224,58,Paint("#15162715"));
        Digits(time,140,70,224,58,Paint("#1A2819"));
        dc.Pop();
    }

    private void Sakura()
    {
        // A scalloped paper silhouette with a flower pinned to one edge.
        const string paper = "#FFE6EE";
        Box(20,29,240,73,35,paper);
        for(int i=0;i<6;i++)
        {
            Circle(41+i*39,40,28+5*Math.Sin(i*2),paper);
            Circle(41+i*39,85,24,paper);
        }
        foreach(var (x,y,r) in new[]{(30,34,13),(247,85,11),(261,23,6)})
        {
            for(int n=0;n<5;n++)
            {
                dc.PushTransform(new RotateTransform(72*n,x,y));
                dc.DrawEllipse(Paint("#F36C91"),null,new Point(x,y-r),r*0.65,r);
                dc.Pop();
            }
            Circle(x,y,r*0.48,"#FFDD70");
        }
        Digits(time,142,50,177,54,Paint("#772E50"),true);
        Label(now.ToString("ddd  ·  d MMM")+period,140,90,152,12,"#A44165","Segoe Print",true);
    }

    private void Synthwave()
    {
        dc.PushClip(new EllipseGeometry(new Point(140,57),56,56));
        var sunset = Fade("#FFDF62","#FF1487");
        for (int y=0;y<112;y+=9)
        {
            dc.PushClip(new RectangleGeometry(new Rect(80,y,120,y<32 ? 9 : 9-y/16)));
            dc.DrawRectangle(sunset,null,new Rect(80,0,120,112));
            dc.Pop();
        }
        dc.Pop();
        var peaks = Geometry.Parse("M2,88 L48,40 75,64 108,33 144,71 196,40 212,54 237,30 278,88 Z");
        dc.DrawGeometry(Paint("#211137"),new Pen(Paint("#FE4BC6"),1.5),peaks);
        Digits(time,142,67,266,62,Paint("#FF35A5"),true,true,"#240D40",5);
        Digits(time,139,63,266,62,Fade("#FFFFFF","#60ECFF"),true,true,"#29113F",2);
        Box(58,92,164,21,2,"#261038");
        Label(ShortDate,140,102,150,11,"#FF95DF","Consolas",true);
    }

    private void Midnight()
    {
        // A crescent, two engraved rules and italic old-style numerals.
        var moon = Geometry.Combine(new EllipseGeometry(new Point(33,54),24,24),
            new EllipseGeometry(new Point(43,45),23,23),GeometryCombineMode.Exclude,null);
        dc.DrawGeometry(Paint("#FFDC9B"),new Pen(Paint("#88634024"),1),moon);
        foreach(var (x,y) in new[]{(24,16),(46,43),(65,25),(10,87)})
        {
            dc.PushTransform(new TranslateTransform(x,y));
            dc.DrawGeometry(Paint("#FFE6B8"),null,Geometry.Parse("M0,-7 L1,-1 5,0 1,1 0,7 -1,1 -5,0 -1,-1 Z"));
            dc.Pop();
        }
        Digits(time,171,53,206,66,Paint("#6D241934"),false,true,"#65190F2A",4);
        Digits(time,171,51,206,66,Paint("#FFF0CE"),false,true,"#65301B43");
        Line(27,99,65,99,"#F9DCA1");
        Line(215,99,253,99,"#F9DCA1");
        Label(now.ToString("d MMMM  ·  dddd")+period,140,98,144,13,"#FFE4B3","Georgia",false,"#661B1223");
    }

    private void Ticket()
    {
        var card = new RectangleGeometry(new Rect(2,10,276,100),7,7);
        var cuts = new GeometryGroup();
        foreach(int y in new[]{10,110}) cuts.Children.Add(new EllipseGeometry(new Point(203,y),7,7));
        var ticket = Geometry.Combine(card,cuts,GeometryCombineMode.Exclude,null);
        dc.PushClip(ticket);
        dc.DrawGeometry(Paint("#FFF9E8"),null,ticket);
        Box(2,10,201,24,0,"#FF612F");
        Label(now.ToString("dddd").ToUpper()+period,102,22,168,11,"#241C15","Consolas",true);
        Digits(time,102,71,184,65,Paint("#181A20"),true);
        for(int y=18;y<103;y+=7) Line(203,y,203,y+4,"#786959",1.4);
        Label(now.ToString("MMM").ToUpper(),241,27,49,12,"#DD421D","Consolas",true);
        Label(now.ToString("dd"),241,55,49,24,"#171820","Arial",true);
        for(int x=216;x<266;x+=4) Box(x,79,x%3+1,20,0,"#15171B");
        dc.Pop();
    }
}
