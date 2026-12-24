using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Controls;
using System.Windows.Input;

namespace JadeTable
{
    static class Preview
    {
        static void Save(Table w,string name)
        {
            w.Render();
            var c=w.page;
            c.Measure(new Size(1440,900));c.Arrange(new Rect(0,0,1440,900));c.UpdateLayout();
            RenderTargetBitmap bm=new RenderTargetBitmap(1440,900,96,96,PixelFormats.Pbgra32);
            bm.Render(c);
            var enc=new PngBitmapEncoder();
            enc.Frames.Add(BitmapFrame.Create(bm));
            using(var f=File.Create(name+".png"))enc.Save(f);
            Console.WriteLine(name+" OK");
        }
        static void Click(Table w,double x,double y)
        {
            var c=w.page;
            c.Measure(new Size(1440,900));c.Arrange(new Rect(0,0,1440,900));c.UpdateLayout();
            var element=VisualTreeHelper.HitTest(c,new Point(x,y)).VisualHit as Border;
            if(element==null || element.Cursor!=Cursors.Hand)throw new Exception("Invalid click target "+x+"/"+y);
            var args=new MouseButtonEventArgs(Mouse.PrimaryDevice,Environment.TickCount,MouseButton.Left);
            args.RoutedEvent=UIElement.MouseLeftButtonUpEvent;
            element.RaiseEvent(args);
        }
        static bool Shows(DependencyObject node,string expected)
        {
            var label=node as TextBlock;
            if(label!=null)return label.Text==expected;
            for(int i=0;i<VisualTreeHelper.GetChildrenCount(node);i++)
                if(Shows(VisualTreeHelper.GetChild(node,i),expected))return true;
            return false;
        }
        static void AssertPractice(Table w)
        {
            var pending=Enumerable.Range(0,w.Q.Length).Where(i=>w.mistakes[i]).ToArray();
            if(pending.Length<2)throw new Exception("Missing review items");
            int origin=w.lesson,pick=w.answer;
            w.Open("lesson");Click(w,600,80);
            if(w.lesson!=pending[0] || w.answer!=-1)throw new Exception("Review entry");
            Click(w,435,225);
            Click(w,435,225);
            Click(w,192,814);
            if(w.lesson!=pending[1] || !w.mistakes[pending[0]])throw new Exception("Review skipped a question");
            Click(w,600,80);
            if(w.lesson!=origin || w.answer!=pick)throw new Exception("Lost question on return");
            Click(w,600,80);
            for(int i=0;i<pending.Length;i++)
            {
                int n=pending[i],right=w.Q[n].Right;
                if(w.lesson!=n || w.answer!=-1)throw new Exception("Review order "+n);
                if(i==0)
                {
                    int wrong=(right+2)%3;
                    Click(w,311+404*wrong,590);
                    if(!w.mistakes[n] || !Shows(w.page,w.Q[n].Hint))throw new Exception("Review hint");
                    Save(w,"review");
                    Click(w,1010,80);
                    if(w.modal!="atlas")throw new Exception("Missing dictionary in review");
                    Click(w,919,109);Click(w,1050,720);
                    if(w.modal!="lesson" || w.lesson!=n || w.answer!=wrong || !w.mistakes[n])
                        throw new Exception("Lost answer after dictionary");
                }
                Click(w,311+404*right,590);
                if(w.lesson!=n || w.mistakes[n] || w.mistakes.Count(b=>b)!=pending.Length-i-1)
                    throw new Exception("Incorrect review removal "+n);
                Click(w,1160,813);
            }
            if(w.lesson!=origin || w.answer!=pick || !w.learned.All(x=>x))throw new Exception("Review completion");
            Click(w,600,80);
            if(!Shows(w.page,"没有待复习的题目"))throw new Exception("Empty review");
            Click(w,716,719);Click(w,1200,80);
            w.Open("atlas");
            Click(w,217,270);
            foreach(int x in new[]{927,1032,1130,1230,1032})Click(w,x,480);
            Click(w,1050,720);
            if(w.modal!="lesson" || w.lesson!=27)throw new Exception("Tile to pair practice");
            Click(w,1200,80);
            w.Open("terms");Click(w,320,755);Click(w,1050,720);
            if(w.modal!="lesson" || w.lesson!=52)throw new Exception("Self-draw to practice");
            Click(w,1230,164);Click(w,1280,222);
            Click(w,311+404*w.Q[63].Right,590);
            Click(w,1160,813);
            if(w.modal!="levels" || w.mistakes.Any(b=>b))throw new Exception("Return to tables");
            Console.WriteLine("Practice, targeted review and dictionary OK");
        }
        static void AssertAudio(SoundBus bus)
        {
            // 每个缓冲区是一秒的双声道 PCM。先分开验证各路，避免音乐掩盖无声的报牌。
            short[] samples=new short[48000],reference=new short[48000];
            Func<short[],int,long> energy=(pcm,ch)=>{
                long sum=0;
                for(int i=ch;i<pcm.Length;i+=2)sum+=Math.Abs((int)pcm[i]);
                return sum;
            };
            if(!bus.HasSecondTrack)throw new Exception("Missing second track: tea");
            bus.Paused=false;bus.Muted=true;bus.Mix(samples);bus.Muted=false;
            bus.Track=0;bus.Level[0]=0;bus.Level[1]=0;bus.Level[2]=60;
            bus.PlayAt("v30",1);bus.Mix(reference);
            if(!bus.HasVoice || energy(reference,0)==0 || energy(reference,1)<=energy(reference,0))
                throw new Exception("Right-seat speech failed");
            bus.StopVoice();bus.RepeatVoice();bus.Mix(samples);
            if(!samples.SequenceEqual(reference))throw new Exception("Voice replay changed speech or seat");
            bus.Level[2]=20;bus.PlayAt("v30",3);bus.Mix(samples);
            if(energy(samples,1)==0 || energy(samples,0)<=energy(samples,1) || energy(samples,0)*2>=energy(reference,1))
                throw new Exception("Left-seat speech or voice volume failed");
            bus.Level[2]=0;bus.RepeatVoice();bus.Play("discard");bus.Mix(samples);
            if(samples.Any(v=>v!=0))throw new Exception("Zero channel volumes failed");
            bus.Level[1]=69;bus.PlayAt("discard",3,100);bus.Mix(samples);
            if(samples.Take(4800).Any(v=>v!=0) || energy(samples,0)<=energy(samples,1))
                throw new Exception("Delayed left-seat effect failed");

            // 与直接从第二首开始的播放器比对，验证淡入完成后确实只剩第二首。
            bus.Level[0]=32;bus.Mix(samples);
            using(var tea=new SoundBus())
            {
                tea.Track=1;tea.Level[0]=32;tea.Mix(reference);
                if(tea.Track!=1 || energy(samples,0)==0 || energy(reference,0)==0 || samples.SequenceEqual(reference))
                    throw new Exception("Background tracks missing or identical");
                bus.Track=1;bus.Mix(samples);
                if(energy(samples,0)==0 || samples.SequenceEqual(reference))throw new Exception("Music fade failed");
                bus.Mix(samples);tea.Mix(reference);
                if(!samples.Zip(reference,(a,b)=>Math.Abs(a-b)).All(delta=>delta<=1))
                    throw new Exception("Second track did not take over");
            }
            bus.Level[2]=82;
            using(var bw=new BinaryWriter(File.Create("mix.pcm")))
            {
                for(int j=0;j<12;j++)
                {
                    if(j==0){bus.Play("shuffle");bus.Play("t0",650);}
                    if(j==5){bus.PlayAt("discard",1);bus.PlayAt("v30",1,90);}
                    if(j==7){bus.PlayAt("place2",3);bus.PlayAt("v16",3,90);}
                    if(j==9){bus.Play("win");bus.Play("v38",180);}
                    bus.Mix(samples);
                    if(samples.All(v=>v==0) || samples.Any(v=>Math.Abs((int)v)>30600))
                        throw new Exception("Silent or overloaded mix");
                    foreach(short val in samples)bw.Write(val);
                }
            }
            bus.Paused=true;bus.Mix(samples);bus.Paused=false;
            if(samples.Any(v=>v!=0))throw new Exception("Pause failed");
            bus.Mix(samples);
            if(samples.All(v=>v==0))throw new Exception("Resume failed");
            bus.Muted=true;bus.Mix(samples);
            if(samples.Any(v=>v!=0))throw new Exception("Mute failed");
            try
            {
                bus.Start();
                for(int i=0;i<100 && bus.Completed<3 && bus.Problem=="";i++)System.Threading.Thread.Sleep(20);
                Console.WriteLine("Audio mix passed. Device completed buffers "+bus.Completed+" "+bus.Problem);
            }
            finally{bus.Dispose();}
        }
        const System.Reflection.BindingFlags Hidden=System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
        static void SetPrivate(Table w,string name,object value){typeof(Table).GetField(name,Hidden).SetValue(w,value);}
        static object CallPrivate(Table w,string name){return typeof(Table).GetMethod(name,Hidden).Invoke(w,null);}
        static void CheckResume(Table w)
        {
            string path=Path.Combine(Environment.CurrentDirectory,"test-player-"+Guid.NewGuid().ToString("N")+".txt");
            try
            {
                SetPrivate(w,"statePath",path);
                CallPrivate(w,"SaveState");CallPrivate(w,"SaveState");
                var other=new Table();
                SetPrivate(other,"statePath",path);
                CallPrivate(other,"ReadState");
                if(!(bool)CallPrivate(other,"Restore") || other.stepIndex!=w.stepIndex || other.g.Stage!=w.g.Stage ||
                    other.g.Status!=w.g.Status || other.Sound.Track!=w.Sound.Track || other.clearText!=w.clearText ||
                    !w.learned.SequenceEqual(other.learned) || !w.total.SequenceEqual(other.total) || !w.mistakes.SequenceEqual(other.mistakes) ||
                    !w.g.Wall.SequenceEqual(other.g.Wall) || !w.g.P.Zip(other.g.P,(a,b)=>a.Hand.SequenceEqual(b.Hand) &&
                    a.River.SequenceEqual(b.River) && a.Sets.SelectMany(z=>z).SequenceEqual(b.Sets.SelectMany(z=>z))).All(match=>match))
                    throw new Exception("Save and restore mismatch");
                SetPrivate(other,"statePath",null);other.Close();other.Sound.Dispose();
                Console.WriteLine("Restored game "+w.g.Steps+" steps, demo="+w.g.Demo);
            }
            finally{SetPrivate(w,"statePath",null);if(File.Exists(path))File.Delete(path);}
        }
        static void Simulate(Table w)
        {
            if(w.g.Stage==Phase.Advance)w.NextTurn();
            else if(w.g.Stage==Phase.Respond)w.Pick(w.g.Choices.First());
            else if(w.g.Choices.Any(m=>m.Kind=="自摸"))w.Pick(w.g.Choices.First(m=>m.Kind=="自摸"));
            else{w.selected=w.g.Me.Hand.IndexOf(w.g.Tips.First().Tile);w.Play();}
        }
        [STAThread]
        public static void Main()
        {
            try{
                var app=new Application();
                Table w=new Table();
                Save(w,"start");
                Click(w,1080,127);
                if(w.modal!="analyse")throw new Exception("Analysis entry");
                Click(w,767,448);
                if(!w.page.Children.OfType<TextBlock>().Any(x=>x.Text.Contains("金色的七万")))throw new Exception("Alternate wait");
                Save(w,"analysis");
                Click(w,242,242);
                if(!w.page.Children.OfType<TextBlock>().Any(x=>x.Text.StartsWith("打掉一万")))throw new Exception("Alternate discard");
                Click(w,526,780);Click(w,1030,788);
                if(w.selected!=13 || w.g.Steps!=0)throw new Exception("Analysis modified table");
                Click(w,1260,810);Click(w,1208,125);
                if(w.g.Steps!=0 || w.selected>=0 || w.stepIndex!=0 || w.g.Stage!=Phase.Play)throw new Exception("Undo failed");
                Click(w,1270,810);
                if(w.selected!=13)throw new Exception("Select failed");
                Save(w,"select");
                Click(w,1270,810);
                if(w.g.Last!=30)throw new Exception("Discard failed");
                Save(w,"pause");
                Click(w,1356,120);Save(w,"readable");w.Sound.Track=1;CheckResume(w);w.Sound.Track=0;Click(w,1356,120);
                var frame=new System.Windows.Threading.DispatcherFrame();
                var testClock=new System.Windows.Threading.DispatcherTimer{Interval=TimeSpan.FromMilliseconds(2400)};
                testClock.Tick+=delegate{testClock.Stop();frame.Continue=false;};
                testClock.Start(); System.Windows.Threading.Dispatcher.PushFrame(frame);
                if(w.g.Last!=30 || w.g.Steps!=1 || w.g.Stage!=Phase.Advance)throw new Exception("Dialogue advanced without input");
                for(int i=0;i<4;i++)Click(w,1260,660);
                Save(w,"win");
                Click(w,1250,656);
                if(w.g.Winner!=0)throw new Exception("Win failed");
                Save(w,"end");
                Click(w,551,770);
                if(w.modal!="reviewHand")throw new Exception("Review missing");
                Save(w,"replay");
                Click(w,600,680);Click(w,182,680);Click(w,1145,125);
                Click(w,275,272);
                if(w.modal!="atlas")throw new Exception("Winner lookup");
                Click(w,1190,110);
                Click(w,750,756);
                if(w.Q.Length!=64)throw new Exception("Question count");
                for(int i=0;i<64;i++)
                {
                    if(w.modal!="lesson" || w.lesson!=i)throw new Exception("Lesson "+i);
                    int right=w.Q[i].Right;
                    if(i==0)Save(w,"intro");
                    bool missed=i%10==1;
                    if(missed)
                    {
                        Click(w,311+404*((right+1)%3),590);
                        if(!w.mistakes[i] || w.learned[i] || !Shows(w.page,w.Q[i].Hint))throw new Exception("Missing hint "+i);
                        Click(w,311+404*((right+2)%3),590);
                        if(w.lesson!=i || !Shows(w.page,w.Q[i].Why))throw new Exception("Missing explanation "+i);
                    }
                    Click(w,311+404*right,590);
                    if(!w.learned[i] || w.mistakes[i]!=missed || w.answer!=right || !Shows(w.page,w.Q[i].Why))
                        throw new Exception("Practice feedback "+i);
                    if(i==52)Save(w,"lesson");
                    Click(w,1160,813);
                }
                if(w.modal!="levels" || !w.learned.All(x=>x))throw new Exception("Progress");
                Save(w,"levels");
                AssertPractice(w);
                Click(w,220,292);
                for(int n=0;n<16;n++)
                {
                    if(w.level!=n)throw new Exception("Level "+n);
                    if(n==6)Save(w,"chow");
                    if(n==15)Save(w,"capstone");
                    foreach(string a in Course.All[n].Actions)
                    {
                        while(w.g.Stage==Phase.Advance)Click(w,1260,658);
                        if(n==15 && a=="吃0" && !w.page.Children.OfType<TextBlock>().Any(label=>label.Text.Contains("接上家的三万")))throw new Exception("Wrong chow explanation");
                        if(n==15 && a=="胡")CheckResume(w);
                        if(w.g.Stage!=Phase.Finished){Click(w,1083,125);Click(w,1190,99);}
                        if(w.Expected()!=a)throw new Exception("Wrong guidance");
                        int t;
                        if(Int32.TryParse(a,out t))
                        {
                            Click(w,1248,678);
                            if(w.selected<0 || w.g.Me.Hand[w.selected]!=t)throw new Exception("Expected "+a);
                            Click(w,1248,678);
                        }
                        else if(a=="自摸") Click(w,1248,678);
                        else if(a=="暗杠" || a=="补杠"){Click(w,1260,641);Click(w,720,486);}
                        else
                        {
                            string[] opts=w.g.Choices.Select(x=>x.Kind).Distinct().Concat(new[]{"过"}).ToArray();
                            int j=Array.IndexOf(opts,a.StartsWith("吃")?"吃":a);
                            int cols=opts.Length==2?2:3;
                            Click(w,1158+(j%cols+.5)*(225/cols),646+56*(j/cols));
                            if(w.modal=="moves"){Save(w,"options");Click(w,433,489);}
                        }
                    }
                    if(w.g.Winner!=0 || !w.cleared[n])throw new Exception("Course failed "+n);
                    if(n==15)Save(w,"last");
                    Click(w,1040,765);
                }
                if(w.g.Demo || w.total.Sum()!=0)throw new Exception("Random game");
                Click(w,1059,698);Save(w,"rules");Click(w,1157,114);
                Click(w,380,54);Save(w,"atlas");
                for(int n=0;n<34;n++)Click(w,218+n%9*72,276+n/9*131);
                Click(w,914,112);Save(w,"glossary");
                for(int n=0;n<32;n++)Click(w,172+n%4*156,270+n/4*68);
                Click(w,1200,110);Click(w,520,55);Click(w,901,285);Save(w,"audio");
                if(w.Sound.Track!=1)throw new Exception("Track selection");
                Click(w,608,285);Click(w,1071,180);
                Click(w,1221,54);Save(w,"scores");Click(w,1068,148);
                if(w.modal!="")throw new Exception("Return failed");
                SetPrivate(w,"seed",23);
                w.g=new Game(false,new Random(23));w.Render();
                bool react=false,late=false;
                for(int i=0;i<500 && w.g.Stage!=Phase.Finished;i++)
                {
                    if(w.g.Stage==Phase.Respond && !react){Save(w,"response");react=true;}
                    if(w.g.Stage==Phase.Play && w.g.Steps>28 && !late){Save(w,"mid");CheckResume(w);late=true;}
                    if(i==0){Click(w,1085,125);Save(w,"analysisreal");Click(w,1200,95);}
                    Simulate(w);
                }
                Save(w,"real");
                var before=w.total.ToArray();w.Render();
                if(!before.SequenceEqual(w.total) || before.Sum()!=0)throw new Exception("Scores were repeated");
                Click(w,536,767);Save(w,"realreview");Click(w,1070,683);
                if(w.g.Stage==Phase.Finished || !Shows(w.page,"复盘试打  ·  不计分"))throw new Exception("Trial did not begin");
                CheckResume(w);
                for(int i=0;i<500 && w.g.Stage!=Phase.Finished;i++)Simulate(w);
                if(w.g.Stage!=Phase.Finished || !before.SequenceEqual(w.total) || !w.page.Children.OfType<TextBlock>().Any(t=>t.Text.Contains("原来的成绩保留")))throw new Exception("Repeat payments");
                Console.WriteLine("Analysis, undo, resume, replay and trial scores OK");
                AssertAudio(w.Sound);
                w.Close();
            }catch(Exception e){Console.WriteLine(e);Environment.Exit(1);}
        }
    }
}
