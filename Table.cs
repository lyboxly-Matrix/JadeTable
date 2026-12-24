using System;
using System.IO;
using System.Reflection;
using System.Linq;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Controls;
using System.Windows.Input;

using System.Collections.Generic;

namespace JadeTable
{
    public partial class Table : Window
    {
        public const string Ink="#211E1C", Paper="#F2D2A6", Gold="#FBC36F", White="#FFF1D1",
                            Rust="#853E2B", Dark="#1D201F",Line="#C99E73", Green="#364735";
        public Canvas page=new Canvas{Width=1440,Height=900,ClipToBounds=true};
        readonly Random rng=new Random();
        public readonly SoundBus Sound=new SoundBus();
        readonly BitmapImage bg=ImageResource("Harbour.png"), coach=ImageResource("Coach.png",256);
        public Game g;
        public int selected=-1, lesson=0,answer=-1;
        public string modal="";
        public bool help=true;
        public int level,stepIndex;
        int games=0, wins=0;
        bool counted;
        public readonly bool[] mistakes=new bool[64];
        public bool clearText;
        static BitmapImage ImageResource(string name,int size=0)
        {
            var a=new BitmapImage();
            using(var f=Assembly.GetExecutingAssembly().GetManifestResourceStream(name))
            {
                a.BeginInit();a.CacheOption=BitmapCacheOption.OnLoad;
                if(size>0)a.DecodePixelWidth=size;
                a.StreamSource=f;a.EndInit();a.Freeze();
            }
            return a;
        }
        public Table()
        {
            Title="香江雀馆  ·  看牌学麻将";
            Background=B("#141310");WindowStartupLocation=WindowStartupLocation.CenterScreen;
            SizeToContent=SizeToContent.Manual;
            Width=Math.Min(1460,Math.Min(SystemParameters.WorkArea.Width*.96,(SystemParameters.WorkArea.Height-56)*1.6));
            Height=Width/1.6+32; MinWidth=760;MinHeight=508;
            Content=new Viewbox{Child=page,Stretch=Stretch.Uniform};
            RenderOptions.SetBitmapScalingMode(page,BitmapScalingMode.HighQuality);
            TextOptions.SetTextFormattingMode(page,TextFormattingMode.Ideal);
            Icon=Tiles.Face(31,false);
            Loaded+=delegate{
                Sound.Start();Sound.Play("shuffle");
                if(g.Stage==Phase.Respond || (records.Count>0 && g.Last>=0))Sound.PlayAt("v"+g.Last,g.From,650);
                else if(records.Count>0 && g.Drawn>=0)Sound.Play("v"+g.Drawn,650);
                else Sound.Play("t0",650);
            };
            bool skipRelease=false;
            PreviewMouseDown+=(s,e)=>{var pos=e.GetPosition(page);skipRelease=e.ClickCount>1 && pos.X>1140 && pos.Y>605 && pos.Y<735 && modal=="";};
            PreviewMouseUp+=(s,e)=>{if(skipRelease)e.Handled=true;skipRelease=false;};
            StateChanged+=delegate{Sound.Paused=WindowState==WindowState.Minimized;};
            Closed+=delegate{SaveState();Sound.Dispose();};
            KeyDown+=InputKey;
            LoadState();
            if(!Restore())Start(true,level);
        }
        public void Start(bool demo,int chapter=0)
        {
            if(demo)level=chapter;
            stepIndex=0;feedback="";seed=rng.Next();g=new Game(demo,new Random(seed),level);selected=-1;counted=false;
            records.Clear();trial=false;
            if(demo)help=true;
            Sound.Silence();
            if(IsVisible){Sound.Play("shuffle");Sound.Play(g.Stage==Phase.Respond?"v"+g.Last:demo && level==0?"t1":"t4",580);}
            modal="";Render();SaveState();
        }
        void InputKey(object sender,KeyEventArgs e)
        {
            if(e.IsRepeat)return;
            if(e.Key==Key.R){Sound.RepeatVoice();return;}
            if(e.Key==Key.F11){WindowStyle=WindowStyle==WindowStyle.None?WindowStyle.SingleBorderWindow:WindowStyle.None;WindowState=WindowStyle==WindowStyle.None?WindowState.Maximized:WindowState.Normal;return;}
            if(e.Key==Key.M){Mute();return;}
            if(e.Key==Key.Escape)
            {
                if(modal!=""){Back();return;}
                else if(g.Stage==Phase.Respond){Pick(null);return;}
                else {selected=-1;feedback="";}
                Render();return;
            }
            if(modal!="")return;
            if(e.Key==Key.Z && Keyboard.Modifiers==ModifierKeys.Control){Undo();return;}
            if(e.Key==Key.A){ShowAnalysis();return;}
            if(g.Stage==Phase.Advance && (e.Key==Key.Space || e.Key==Key.Enter)){NextTurn();return;}
            if(e.Key==Key.F1)Open("rules");
            else if(e.Key==Key.H)Toggle();
            else if(g.Stage==Phase.Play && !g.Choices.Any(m=>m.Kind=="自摸"))
            {
                if(e.Key==Key.Enter && selected>=0){Play();return;}
                int n=g.Me.Hand.Count;
                if(e.Key==Key.Left || e.Key==Key.Right)
                {
                    selected=selected<0?(e.Key==Key.Left?n-1:0):(selected+n+(e.Key==Key.Left?-1:1))%n;
                    Render();
                }
            }
        }
        void Toggle(){help=!help;Render();SaveState();}
        public void Open(string which)
        {
            Sound.StopVoice();
            if(which=="lesson" && modal!="lesson")QuizAudio();
            modal=which;Render();
        }
        void Add(FrameworkElement el,double x,double y,double w,double h)
        {
            el.Width=w;el.Height=h;Canvas.SetLeft(el,x);Canvas.SetTop(el,y);page.Children.Add(el);
        }
        Border Box(double x,double y,double w,double h,string fill,string border=null,double stroke=0,double radius=0)
        {
            var b=new Border{Background=B(fill),CornerRadius=new CornerRadius(radius)};
            if(border!=null){b.BorderBrush=B(border);b.BorderThickness=new Thickness(stroke);}
            Add(b,x,y,w,h);return b;
        }
        readonly FontFamily script=new FontFamily(new Uri("pack://application:,,,/"),"/JadeTable;component/Art/#Zhi Mang Xing, KaiTi");
        readonly FontFamily brushFont=new FontFamily(new Uri("pack://application:,,,/"),"/JadeTable;component/Art/#Ma Shan Zheng, KaiTi");
        readonly FontFamily regularFont=new FontFamily("KaiTi, SimSun");
        TextBlock Text(string text,double x,double y,double w,double h,double sz,string color=White,bool bold=false,bool kai=false,bool left=false)
        {
            bool headline=kai && sz>=22 && !text.Contains("余") || sz>=30 && bold;
            bool brush=bold || sz>=20;
            bool normal=clearText && sz<31 && text!="香江雀馆";
            sz*=normal?1.02:headline?1.18:brush?1.11:1.04;
            var t=new TextBlock{Text=text,Foreground=B(color),TextAlignment=left?TextAlignment.Left:TextAlignment.Center,
                FontFamily=normal?new FontFamily("Microsoft YaHei UI, Microsoft YaHei"):headline?script:brush?brushFont:regularFont,
                FontWeight=normal && bold?FontWeights.SemiBold:FontWeights.Normal,FontSize=sz,TextWrapping=TextWrapping.NoWrap};
            t.Measure(new Size(Double.PositiveInfinity,Double.PositiveInfinity));
            double scale=Math.Min(1,w/Math.Max(1,t.DesiredSize.Width));
            t.FontSize=sz*scale;
            t.Measure(new Size(Double.PositiveInfinity,Double.PositiveInfinity));
            double th=t.DesiredSize.Height;
            Add(t,x,y+(h-th)*.5,w+1,th+4);return t;
        }
        Image Pic(ImageSource src,double x,double y,double w,double h)
        {
            var img=new Image{Source=src,Stretch=Stretch.Fill};Add(img,x,y,w,h);return img;
        }
        void Tile(int t,double x,double y,double w,bool lit=false,bool upright=false)
        {
            double h=w*1.325;
            if(upright && lit) Box(x+3,y+12,w,h,"#7A0A0908",null,0,8);
            Box(x+w*.04,y+w*.09,w,h,"#470A0906",null,0,w*.11);
            Box(x+w*.025,y+w*.05,w,h,"#660A0906",null,0,w*.09);
            var pic=Pic(Tiles.Face(t,lit,upright),x,y,w,h);
            if(upright && lit && IsVisible)
            {
                var lift=new System.Windows.Media.Animation.DoubleAnimation(17,0,TimeSpan.FromMilliseconds(115));
                lift.EasingFunction=new System.Windows.Media.Animation.QuadraticEase{EasingMode=System.Windows.Media.Animation.EasingMode.EaseOut};
                var offset=new TranslateTransform();
                pic.RenderTransform=offset;
                offset.BeginAnimation(TranslateTransform.YProperty,lift);
            }
            if(t>=0)pic.ToolTip=Rules.Name(t);
        }
        Border Hit(double x,double y,double w,double h,Action action,string tip=null)
        {
            Border b=Box(x,y,w,h,"Transparent");
            b.Cursor=Cursors.Hand;
            b.MouseEnter+=delegate{b.Background=B("#27FFE6A5");};
            b.MouseLeave+=delegate{b.Background=Brushes.Transparent;};
            b.MouseLeftButtonUp+=(s,e)=>{e.Handled=true;action();};
            if(tip!=null)b.ToolTip=tip;
            return b;
        }
        void Plaque(string s,double x,double y,double w)
        {
            Depth(x,y,w,36,10,2);
            Box(x,y,w,36,Timber,Brass,1.6,10);
            Text(s,x+7,y,w-14,35,22,Paper,true,true);
        }
        void Header()
        {
            Box(0,0,1440,186,"8C120E08|33181005|00181005");
            Frame(24,18,278,86,Paper,Ink);
            Text("香江雀馆",37,20,216,77,49,Ink,true,true);
            Box(259,39,26,50,Rust);
            Text("麻",259,40,26,22,20,Paper,true,true);
            Text("将",259,63,26,22,20,Paper,true,true);
            Button("图鉴词典",318,30,139,56,()=>Open("atlas"),false,23);
            Button(Sound.Muted?"已静音":"声音",469,30,112,56,()=>Open("audio"),false,23);
            Button("从零学起",888,30,144,56,()=>Open("lesson"),true,23);
            Button("跟打闯关",1043,30,136,56,()=>Open("levels"),false,23);
            Button("计分",1190,30,98,56,()=>Open("scores"),false,23);
            Button("新一局",1299,30,119,56,()=>Open("new"),false,23);
            Plaque(trial?"复盘试打  ·  不计分":g.Demo?"第 "+(level+1)+" / 16 关  ·  "+Course.All[level].Name:"实战 "+(games+1)+"  ·  我的积分 "+Score.Label(total[0]),26,115,300);
            Seat(3,49,497);Seat(1,1256,497);Seat(2,851,172);
            Button("拆牌讲解",1010,103,145,47,ShowAnalysis,false,20);
            if(records.Count>0)Button("退一步",1165,103,119,47,Undo,false,20);
            else Inactive("退一步",1165,103,119,47);
            Button(clearText?"用行楷":"用黑体",1294,103,124,47,()=>{clearText=!clearText;SaveState();Render();},false,20);
            if(g.Last>=0 && g.From>0 && (g.Stage==Phase.Advance || g.Stage==Phase.Respond))
            {
                double xxCall=g.From==1?1116:g.From==2?427:196;
                double yyCall=g.From==2?161:386;
                Box(xxCall+4,yyCall+5,128,63,"#950E0D09",null,0,23);
                Box(xxCall,yyCall,128,63,White,Ink,3,23);
                Text(Rules.Name(g.Last)+"！",xxCall+9,yyCall,113,60,31,Ink,true,true);
            }
            var p=g.P[2];
            double step=31,xx=720-(p.Hand.Count*step+p.Sets.Sum(m=>m.Length*step+8))*.5;
            for(int i=0;i<p.Hand.Count;i++){Tile(-1,xx,222,31);xx+=step;}
            foreach(var m in p.Sets){xx+=8;foreach(int t in m){Tile(t,xx,222,31);xx+=step;}}
            foreach(int s in new[]{1,3})
            {
                int row=0;
                foreach(var m in g.P[s].Sets)
                {
                    double cx=(s==1?1332:108)+(s==1?-1:1)*(row%2)*123;
                    double left=cx-m.Length*13.5;
                    double y=542+(row/2)*37;
                    row++;
                    foreach(int t in m){Tile(t,left,y,27);left+=27;}
                }
            }
        }
        void River(int s)
        {
            var river=g.P[s].River;
            int columns=s%2==0?10:7;
            double size=s%2==0?28:31;
            int rows=(river.Count+columns-1)/columns;
            if(s%2==0 && rows>3)size=27.0*3/rows;
            if(s%2!=0 && rows>6)size=30.0*6/rows;
            for(int i=0;i<river.Count;i++)
            {
                int col=i%columns,row=i/columns;
                double x,y;
                if(s%2==0){x=720-size*columns/2+size*col;y=(s==0?506:277)+row*size*1.305;}
                else{x=(s==3?342:888)+col*size;y=320+row*size*1.305;}
                bool last=g.From==s && g.Last>=0 && i==river.Count-1;
                if(last)Box(x-2,y-2,size+4,size*1.325+4,Gold);
                Tile(river[i],x,y,size,last);
            }
        }
        void Center()
        {
            Frame(586,397,268,98);
            Text((g.Demo?"教学局":"东一局")+"   ·   余 "+g.Wall.Count+" 张",600,407,240,37,23,Paper,true,true);
            Box(613,445,214,1,Line);
            Text(g.Status,603,447,234,37,23,Gold,true);
        }
        void DemoTable()
        {
            Frame(331,286,778,289,"#ED1E241F",Line);
            RuleLine(488,330,170);RuleLine(952,330,170);
            Text("怎样才算赢",378,313,684,40,31,Gold,true,true);
            Text("凑齐四组，再加两张相同的牌，就赢了",378,354,684,35,22,White);
            int[][] sets={new[]{0,1,2},new[]{10,11,12},new[]{24,25,26},new[]{4,5},new[]{31,31}};
            string[] labels={"连续三张","连续三张","连续三张","缺四万或七万","两张一样"};
            double x=363;
            for(int i=0;i<sets.Length;i++)
            {
                double w=i==4?88:132;
                for(int j=0;j<sets[i].Length;j++){
                    int face=sets[i][j];double ax=x+j*44;
                    Tile(face,ax,403,44);Hit(ax,403,44,58,()=>Sound.Play("v"+face),"点牌听读音");
                }
                if(i==3)
                {
                    Box(x+89,405,41,54,"#354133",Gold,2,6);
                    Text("?",x+89,405,41,54,30,Gold,true);
                }
                Text(labels[i],x-6,471,w+12,32,21,i==3?Gold:Paper,true);
                x+=w+23;
            }
            RuleLine(720,514,540);
            Text("点牌听读音  ·  点右上角「从零学起」认识每一种牌",373,521,694,37,20,Paper);
        }
        void Hand()
        {
            var me=g.Me;
            int count=me.Hand.Count;
            double mw=me.Sets.Sum(m=>m.Length*49+16);
            double gap=g.Drawn>=0 && g.Stage==Phase.Play ? 19:0;
            double step=Math.Min(84,(1240-mw-gap)/Math.Max(1,count));
            double x=(1440-count*step-mw-gap)/2;
            if(me.Sets.Count>0)
            {
                Text("已亮出的牌",x,764,mw-16,30,18,Paper,true);
                foreach(var s in me.Sets)
                {
                    foreach(int t in s) {Tile(t,x,798,49);x+=49;}
                    x+=16;
                }
            }
            bool playing=g.Stage==Phase.Play && !g.Choices.Any(m=>m.Kind=="自摸");
            int best=help && playing && !g.Choices.Any(m=>m.Kind=="自摸")?me.Hand.IndexOf(TargetTile()):-1;
            for(int i=0;i<count;i++)
            {
                if(i==count-1)x+=gap;
                int t=me.Hand[i],idx=i;
                bool lit=i==selected;
                double y=758-(lit?17:0);
                if(i==best && selected<0)
                {
                    Box(x+step*.5-29,731,58,27,"A05A30|74351E",Brass,1.4,8);
                    Text("建议",x,730,step,27,17,White,true);
                }
                Tile(t,x,y,step-1,lit,true);
                Text(Rules.Name(t),x,867,step,25,19,lit?Gold:White,true);
                if(playing)Hit(x,y,step-1,step*1.325+(lit?21:0),delegate{
                    if(selected==idx)Play();
                    else SelectTile(idx);
                },Rules.Name(t)+(lit?" · 再点一下打出":" · 点击选牌"));
                else if(g.Stage!=Phase.Finished)Hit(x,y,step-1,step*1.325,()=>Sound.Play("v"+t),"听牌名");
                x+=step;
            }
        }
        public void Render()
        {

            page.Children.Clear();
            Pic(bg,0,0,1440,900);
            Rail();
            Header();
            for(int s=0;s<4;s++) River(s);
            if(g.Demo && level==0 && g.Steps==0 && help)DemoTable();
            else if(g.Demo && help && g.Stage!=Phase.Finished)CourseBoard();
            else Center();
            Guide();Hand();
            if(g.Stage==Phase.Finished)
            {
                if(!counted)Settle();
                if(modal=="")Results();
            }
            if(modal=="analyse")AnalysisPanel();
            else if(modal=="reviewHand")ReviewPanel();
            else if(modal!="")Overlay();

        }
    }
}


