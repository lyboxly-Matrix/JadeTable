using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace JadeTable
{
    // Small repeating grain on the wooden rail, metal edging and paper.
    public partial class Table
    {
        static readonly Dictionary<string,Brush> BrushesByName=new Dictionary<string,Brush>();
        static readonly Brush grain=Grain();
        static Brush Grain()
        {
            var random=new Random(515);var px=new byte[128*128*4];
            for(int i=0;i<px.Length;i+=4)
            {
                byte c=(byte)(random.Next(2)*255);px[i]=px[i+1]=px[i+2]=c;
                px[i+3]=(byte)random.Next(26);
            }
            var src=BitmapSource.Create(128,128,96,96,PixelFormats.Bgra32,null,px,512);
            var b=new ImageBrush(src){TileMode=TileMode.Tile,ViewportUnits=BrushMappingMode.Absolute,Viewport=new Rect(0,0,98,98)};
            b.Freeze();return b;
        }
        static Brush B(string code)
        {
            Brush b;
            if(BrushesByName.TryGetValue(code,out b))return b;
            if(code.Contains("|"))
            {
                bool side=code[0]=='>';string[] colors=code.TrimStart('>').Split('|');
                var gradient=new LinearGradientBrush{StartPoint=new Point(0,0),EndPoint=side?new Point(1,0):new Point(0,1)};
                for(int i=0;i<colors.Length;i++)gradient.GradientStops.Add(new GradientStop((Color)ColorConverter.ConvertFromString("#"+colors[i]),i/(colors.Length-1.0)));
                b=gradient;
            }
            else b=(Brush)new BrushConverter().ConvertFromString(code);
            b.Freeze();BrushesByName[code]=b;return b;
        }
        const string Brass="FFF1AE|D59D5F|8C542F|E3BA79|7D472A";
        const string Inlay=">8D552F|F2D294|A8713C|F4D59E|996238";
        const string Lacquer="435E51|294537|1E342B|152A22";
        const string Timber="7C4F31|412419|2D1810|190F0D";
        const string Parchment="FFF0CD|F1D5A5|E6C28E";
        void Speckle(double x,double y,double w,double h,double r,double opacity)
        {
            var b=Box(x,y,w,h,"Transparent",null,0,r);
            b.Background=grain;b.IsHitTestVisible=false;b.Opacity=opacity;
        }
        void Depth(double x,double y,double w,double h,double radius,double depth)
        {
            for(int i=3;i>=1;i--)
            {
                var shade=Box(x-i+1,y+depth-i,w+2*i,h+i*2,i==1?"#850A0503":i==2?"#450B0804":"#220A0805",null,0,radius+i);
                shade.IsHitTestVisible=false;
            }
        }
        void Ornament(double x,double y,double side,double vertical,string ink)
        {
            var p=new System.Windows.Shapes.Path{
                Data=Geometry.Parse("M0,27 L0,0 27,0 M6,22 L6,6 18,6 18,12 12,12 12,18 6,18"),
                Stroke=B(ink),StrokeThickness=1.6,RenderTransform=new ScaleTransform(side,vertical),IsHitTestVisible=false
            };
            Add(p,x,y,30,30);
        }
        void Frame(double x,double y,double w,double h,string fill=Dark,string edge=Paper)
        {
            bool light=fill==Paper, large=h>365;
            double radius=large?22:14;
            Depth(x,y,w,h,radius,6);
            Box(x,y,w,h,Brass,"#291B12",2,radius);
            Box(x+4,y+4,w-8,h-8,light?Parchment:"233E35|182F28|112220","#58391E",1.3,radius-3);
            Speckle(x+5,y+5,w-10,h-10,radius-4,light?.57:.27);
            string trim=light?"#AC7841":"#B3935E";
            Box(x+9,y+9,w-18,h-18,"Transparent",trim,1,radius-6);
            if(w>240 && h>=100)
                foreach(int dx in new[]{1,-1})foreach(int dy in new[]{1,-1})
                    Ornament(x+(dx==1?10:w-10),y+(dy==1?10:h-10),dx,dy,trim);
        }
        void RuleLine(double center,double y,double width)
        {
            Box(center-width/2,y,width,1.3,">00C99E73|E3BF80|00C99E73");
            var d=Box(center-3,y-3,7,7,Gold);
            d.RenderTransformOrigin=new Point(.5,.5);d.RenderTransform=new RotateTransform(45);
        }
        void Button(string caption,double x,double y,double w,double h,Action action,bool hot=false,double font=25)
        {
            int begin=page.Children.Count;
            double r=h>70?15:10;
            Depth(x,y,w,h-2,r,3);
            Box(x,y,w,h,hot?"B67938|6E381C":Timber,"#24150C",1.8,r);
            Box(x+1.6,y+1,w-3.2,h-5,Brass,null,0,r-1);
            Box(x+3.6,y+3,w-7.2,h-9,hot?"FFF1AC|FAD184|E8A454|E8AC59":Lacquer,hot?"#9A5E26":"#211E14",1,r-3);
            Box(x+7,y+6,w-14,h-15,"Transparent",hot?"#A6622A":"#8FCCA66F",1,Math.Max(2,r-5));
            Speckle(x+5,y+5,w-10,h-14,r-3,.30);
            if(w>=192 && h>62)
            {
                foreach(double xx in new[]{x+17,x+w-23})
                {
                    var p=Box(xx,y+h/2-5,6,6,hot?"#915328":"#C6A167");
                    p.RenderTransformOrigin=new Point(.5,.5);p.RenderTransform=new RotateTransform(45);
                }
            }
            double padding=w>=192 && h>62?26:10;
            Text(caption,x+padding,y,w-2*padding,h,font,hot?"#8FFFF7C7":"#A0000000",true);
            Text(caption,x+padding,y-2,w-2*padding,h,font,hot?"#40240E":"#FFF0C8",true);
            int end=page.Children.Count;
            var top=Hit(x,y,w,h,delegate{
                if(modal!="" || y<600)Sound.Play("click");
                action();
            });
            top.CornerRadius=new CornerRadius(r);
            var motion=new TranslateTransform();
            for(int i=begin;i<end;i++)
            {
                var el=(UIElement)page.Children[i];
                if(el.RenderTransform.Value.IsIdentity)el.RenderTransform=motion;
            }
            top.MouseLeftButtonDown+=delegate{motion.Y=2.5;top.Background=B("#290E0601");};
            top.MouseLeave+=delegate{motion.Y=0;};
            top.MouseLeftButtonUp+=delegate{motion.Y=0;};
        }
        void Inactive(string title,double x,double y,double w,double h)
        {
            Box(x,y,w,h-3,"A0372B20|B82A201A","#91704D",1.4,10);
            Text(title,x+6,y-2,w-12,h,20,"#C8AF8E",true);
        }
        void Seat(int who,double x,double y)
        {
            bool lit=g.From==who && (g.Stage==Phase.Advance || g.Stage==Phase.Respond);
            Depth(x,y,132,39,19,3);
            Box(x,y,132,39,lit?"B86A35|884326":Timber,Brass,2,19);
            Box(x+4,y+3,33,33,"EFD3A0|C18C52","#4A2C13",1,18);
            Text(Game.Winds[who],x+4,y+1,33,35,22,Ink,true,true);
            Text(Game.Names[who],x+36,y,83,39,24,White,true,true);
        }
        void Rail()
        {
            Box(0,739,1440,161,"744328|351C13|160F0C|362217");
            Box(0,739,1440,3,Inlay);
            Box(0,745,1440,2,"#281408");
            Box(12,750,1416,146,"172820|11241E|0F1E18|2E1A10","#170D09",3,16);
            Box(17,755,1406,136,"Transparent","#92683F",1,11);
            Box(22,860,1396,32,"4C2D1A|27180F",null,0,8);
            Box(22,862,1396,2,Inlay);
            Speckle(0,740,1440,160,1,.42);
            for(int i=0;i<2;i++)
            {
                double x=i==0?45:1352;
                Box(x,793,43,43,Timber,Brass,2,23);
                Text(i==0?"东":"我",x,793,43,43,24,Paper,true,true);
            }
        }
        void Mentor(string a,string b)
        {
            double x=51,y=608;
            Frame(x,y,933,117,Paper,Ink);
            Depth(25,602,123,123,62,4);
            Box(25,602,123,123,Brass,Ink,2,62);
            var portrait=Pic(coach,31,608,111,111);
            portrait.Clip=new EllipseGeometry(new Point(55.5,55.5),55,55);
            Box(38,695,97,32,Timber,Brass,1.5,11);
            Text("重听",42,694,89,32,18,White,true);
            Hit(23,601,125,124,()=>Sound.RepeatVoice(),"重听上一句语音  ·  R").CornerRadius=new CornerRadius(63);
            Text(a,169,622,787,44,27,"#69351D",true,false,true);
            Box(169,669,770,1,">93653E|BE965E|00DBC396");
            Text(b,169,672,783,43,22,"#31251D",false,false,true);
        }
    }
}
