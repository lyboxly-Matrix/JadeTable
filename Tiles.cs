using System;
using System.Collections.Generic;
using System.Globalization;
using System.Windows;
using System.Windows.Media;

namespace JadeTable
{
    // 所有牌共用一套 80 x 106 的矢量图，手牌和牌河按比例绘制。
    public static class Tiles
    {
        static readonly Dictionary<int,DrawingImage> Cache=new Dictionary<int,DrawingImage>();
        static SolidColorBrush Paint(string hex) {return new SolidColorBrush((Color)ColorConverter.ConvertFromString("#"+hex));}
        static readonly Brush Ink=Paint("201D1A"),Red=Paint("942F26"),Green=Paint("18503B"),Blue=Paint("253751"),Ivory=Paint("F7EBD1");
        static void Glyph(DrawingContext dc,string s,double x,double y,double size,Brush ink)
        {
            var f=new FormattedText(s,CultureInfo.GetCultureInfo("zh-CN"),FlowDirection.LeftToRight,
                new Typeface(new FontFamily("KaiTi, SimSun"),FontStyles.Normal,FontWeights.Bold,FontStretches.Normal),size,ink,1.0);
            var pos=new Point(x-f.Width/2,y-f.Height/2);
            var die=f.BuildGeometry(pos);
            dc.PushTransform(new TranslateTransform(.45,1.25));
            dc.DrawGeometry(Paint("DAFFFFFB"),null,die);dc.Pop();
            dc.DrawGeometry(ink,new Pen(Paint("48250D00"),.53),die);
        }
        static void Dot(DrawingContext dc,double x,double y,double r,Brush b)
        {
            Point p=new Point(x,y);
            dc.DrawEllipse(Paint("C9FFFFF8"),null,new Point(x+.3,y+1.25),r+.4,r+.4);
            dc.DrawEllipse(b,new Pen(Paint("4A321607"),.6),p,r,r);
            dc.DrawEllipse(Shade(95,"550D0A02","00F6D0AC","44FFF6E0"),null,p,r-.5,r-.5);
            dc.DrawEllipse(Ivory,null,p,r*.60,r*.60);
            dc.DrawEllipse(b,null,p,r*.33,r*.33);
            dc.DrawEllipse(Paint("59FFFFFF"),null,new Point(x-r*.11,y-r*.13),r*.09,r*.085);
        }
        static void Bamboo(DrawingContext dc,double x,double y,double h,Brush b)
        {
            double w=h*.40;
            dc.DrawRoundedRectangle(Paint("BFFFFFF2"),null,new Rect(x-w*.38+1,y-h/2+1,w*.76,h),1,1);
            dc.DrawRoundedRectangle(b,null,new Rect(x-w*.38,y-h/2,w*.76,h),1,1);
            dc.DrawRoundedRectangle(Shade(0,"30140701","3CFFF6CD","460F0600"),null,new Rect(x-w*.38,y-h/2,w*.76,h),1,1);
            foreach(double k in new[]{-.45,0,.45})dc.DrawRoundedRectangle(b,null,new Rect(x-w/2,y+h*k-h*.06,w,h*.12),1,1);
            dc.DrawLine(new Pen(Ivory,1),new Point(x-w*.16,y-h*.33),new Point(x-w*.16,y-h*.09));
        }
        static void Pattern(DrawingContext dc,int n,bool sticks)
        {
            if(n==1)
            {
                if(!sticks)
                {
                    Dot(dc,40,48,30,Blue);Dot(dc,40,48,16,Red);
                    for(int i=0;i<12;i++)
                        dc.DrawEllipse(Ivory,null,new Point(40+23*Math.Cos(i*Math.PI/6),48+23*Math.Sin(i*Math.PI/6)),2,2);
                }
                else
                {
                    dc.DrawGeometry(Green,null,Geometry.Parse("M 10,85 L 23,55 Q 11,33 38,30 Q 42,8 54,16 L 68,13 61,24 69,29 58,31 Q 60,64 33,69 L 24,87 23,70 Z"));
                    dc.DrawGeometry(Ivory,null,Geometry.Parse("M 18,68 Q 27,35 49,33 L 38,45 48,41 Q 40,57 18,68"));
                    dc.DrawEllipse(Red,null,new Point(51,15),7,5);dc.DrawEllipse(Ivory,null,new Point(51,25),3,3);
                    dc.DrawLine(new Pen(Red,3),new Point(42,65),new Point(47,78));
                    dc.DrawLine(new Pen(Red,3),new Point(39,78),new Point(55,78));
                }
                return;
            }
            int[][] rows={null,null,new[]{1,1},new[]{1,1,1},new[]{2,2},new[]{2,1,2},new[]{2,2,2},new[]{3,2,2},new[]{2,2,2,2},new[]{3,3,3}};
            var row=rows[n];
            for(int j=0;j<row.Length;j++)
            for(int k=0;k<row[j];k++)
            {
                double y=48+(j-(row.Length-1)/2.0)*(row.Length==2?38:row.Length==4?20:27);
                double x=40+(k-(row[j]-1)/2.0)*(row[j]==2?31:21);
                if(n==3 && !sticks)x+=18*(j-1);
                if(n==3 && sticks){if(j==0){x=40;y=29;}else{x=j==1?24:56;y=66;}}
                Brush b=sticks ? Green : Blue;
                if(n==2 && !sticks && j==0)b=Green;
                if(n==3 && !sticks)b=new[]{Blue,Red,Green}[j];
                if(n==4 && !sticks && j==k)b=Green;
                if(n==5 && j==1 || n==6 && j>0 && !sticks || n==7 && j==0 || n==9 && j==1)b=Red;
                if(n==9 && j==2 && !sticks)b=Green;
                if(sticks)Bamboo(dc,x,y,n<=4?32:row.Length==4?17:23,b);
                else Dot(dc,x,y,n==2?17:n==4?14:n==8?9.5:n>=7?9.6:11.5,b);
            }
        }
        static LinearGradientBrush Shade(double angle,params string[] colors)
        {
            double a=angle*Math.PI/180;
            double dx=Math.Cos(a)*.5,dy=Math.Sin(a)*.5;
            var brush=new LinearGradientBrush{StartPoint=new Point(.5-dx,.5-dy),EndPoint=new Point(.5+dx,.5+dy)};
            for(int i=0;i<colors.Length;i++)brush.GradientStops.Add(new GradientStop(Paint(colors[i]).Color,i/(colors.Length-1.0)));
            return brush;
        }
        // 上手的牌露出上沿和右侧，平置的牌露出下沿和背层。
        static void Body(DrawingContext dc,bool upright,bool lit,bool back)
        {
            var edge=Shade(0,"785635","D6B581","C6A16E","B4895D","785131");
            var jade=Shade(0,"0E231A","315944","5D8871","356354","29513D","1C4034","0E201A");
            var ivory=lit?Shade(35,"FFFACC","FFE7A0","F6BB5A"):Shade(50,"FFFFFC","FFF9EE","F9EED6","EDD4A8","D6B888");
            var bevel=lit?Shade(68,"FFFBCC","F0AE43","B96820"):Shade(68,"FFFFF7","F7E4C2","AD875A");
            if(back)ivory=Shade(52,"D6B07A","BF945C","AA7541","76472A");
            dc.DrawRoundedRectangle(Ink,null,new Rect(0,0,80,106),8,8);
            dc.DrawRoundedRectangle(jade,null,new Rect(1.3,1.3,77.4,103.4),7,7);
            double y=upright?15:1.6,h=upright?89.5:86.5;
            if(upright)
            {
                dc.DrawRoundedRectangle(Shade(0,"B09A75","FAEACA","E8CDA1","D8B47F","967449"),null,new Rect(1.6,6,76.8,96),7,7);
                dc.DrawLine(new Pen(Paint("97FFFADF"),1.2),new Point(9,2.4),new Point(70,2.4));
                dc.DrawLine(new Pen(Paint("B0FFF5DD"),1.2),new Point(7,7),new Point(73,7));
                dc.DrawGeometry(Shade(0,"00885A2D","977A431B"),null,Geometry.Parse("M65,7 L73,7 Q78,8 78,13 L78,98 71,102 70,16 Z"));
            }
            else dc.DrawRoundedRectangle(edge,null,new Rect(1.5,1.4,77,97),7,7);
            dc.DrawRoundedRectangle(Shade(0,"9C7D55","D2B887","B09362","704629"),null,new Rect(1.5,y,77,h),6.5,6.5);
            dc.DrawRoundedRectangle(bevel,null,new Rect(1.5,y,73,h-1),6,6);
            dc.DrawRoundedRectangle(ivory,null,new Rect(4,y+2,68,h-6),5,5);
            dc.DrawLine(new Pen(Paint("CCFFFFF8"),1.7),new Point(9,y+1.6),new Point(67,y+1.6));
            dc.DrawLine(new Pen(Paint("66FFFBED"),1.3),new Point(3,y+7),new Point(3,y+h-10));
            dc.DrawLine(new Pen(Paint("407C592F"),1.7),new Point(7,y+h-3),new Point(69,y+h-3));
            dc.DrawGeometry(Shade(112,"4AFDFFFF","05FFFFFB"),null,Geometry.Parse(upright?"M6,21 L53,21 7,54 Z":"M6,6 L53,6 7,38 Z"));
            dc.DrawLine(new Pen(Paint("54FFF2CA"),.9),new Point(75.4,y+5),new Point(75.4,y+h-9));
            dc.PushTransform(new TranslateTransform(.3,y+1));
            dc.PushTransform(new ScaleTransform(.944,(h-4)/96));
        }
        public static DrawingImage Face(int t,bool lit,bool upright=false)
        {
            int key=t+(lit?100:0)+(upright?200:0);
            if(Cache.ContainsKey(key))return Cache[key];
            var dg=new DrawingGroup();
            using(var dc=dg.Open())
            {
                Body(dc,upright,lit,t<0);
                if(t<0)
                {
                    dc.DrawRoundedRectangle(null,new Pen(Paint("DAAE75"),3),new Rect(10,13,60,74),3,3);
                    dc.DrawRoundedRectangle(null,new Pen(Paint("744625"),3),new Rect(10,11,60,74),3,3);
                    dc.DrawGeometry(null,new Pen(Paint("744625"),3),Geometry.Parse("M 40,24 L 58,47 40,70 22,47 Z"));
                    dc.DrawRectangle(Paint("744625"),null,new Rect(34,41,12,12));
                }
                else if(t<9)
                {
                    Glyph(dc,Rules.Numbers[t].ToString(),40,26,43,Ink);
                    Glyph(dc,"萬",40,68,46,Red);
                }
                else if(t<27) Pattern(dc,t%9+1,t>=18);
                else if(t==33)
                {
                    dc.DrawRectangle(null,new Pen(Blue,5),new Rect(15,14,50,68));
                    dc.DrawRectangle(null,new Pen(Blue,1.8),new Rect(21,20,38,56));
                }
                else Glyph(dc,"東南西北中發"[t-27].ToString(),40,48,64,t==31?Red:t==32?Green:Ink);
                dc.Pop();dc.Pop();
            }
            DrawingImage img=new DrawingImage(dg);img.Freeze();Cache[key]=img;return img;
        }
    }
}
