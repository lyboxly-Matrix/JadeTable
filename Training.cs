using System;
using System.Linq;
using System.IO;
using System.Windows;

namespace JadeTable
{
    public partial class Table
    {
        public readonly int[] total=new int[4];
        public readonly bool[] learned=new bool[64],cleared=new bool[16];
        string feedback="";
        string statePath;
        int tileInfo,word;
        string dictionaryOrigin="";

        void LoadState()
        {
            if(AssemblyTest())return;
            statePath=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"JadeTable","player-v2.txt");
            ReadState();
        }
        void ReadState()
        {
            try
            {
                if(!File.Exists(statePath))return;
                var lines=File.ReadAllLines(statePath);
                var a=lines[0].Split(',').Select(Int32.Parse).ToArray();
                if((a.Length!=92 && a.Length!=158) || a.Take(3).Any(n=>n<0 || n>100) || a[4]<0 || a[4]>=64 || a[5]<0 || a[5]>=16 || a.Skip(8).Take(4).Sum()!=0)return;
                Array.Copy(a,Sound.Level,3);Sound.Muted=a[3]==1;lesson=a[4];level=a[5];games=a[6];wins=a[7];
                Array.Copy(a,8,total,0,4);
                for(int i=0;i<64;i++)learned[i]=a[12+i]==1;
                for(int i=0;i<16;i++)cleared[i]=a[76+i]==1;
                if(a.Length==158)
                {
                    for(int i=0;i<64;i++)mistakes[i]=a[92+i]==1;
                    clearText=a[156]==1;Sound.Track=a[157];
                    if(lines.Length>1)runFromFile=lines[1];
                }
            }catch(Exception){}
        }
        static bool AssemblyTest(){return System.Reflection.Assembly.GetEntryAssembly()!=typeof(Table).Assembly;}
        void SaveState()
        {
            if(statePath==null)return;
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(statePath));
                var state=Sound.Level.Concat(new[]{Sound.Muted?1:0,StudyBookmark,level,games,wins}).Concat(total)
                            .Concat(learned.Concat(cleared).Concat(mistakes).Select(v=>v?1:0))
                            .Concat(new[]{clearText?1:0,Sound.Track});
                string path=statePath+"."+System.Diagnostics.Process.GetCurrentProcess().Id+".tmp";
                File.WriteAllText(path,String.Join(",",state)+Environment.NewLine+SaveRun());
                if(File.Exists(statePath))File.Replace(path,statePath,null);
                else File.Move(path,statePath);
            }catch(Exception){}
        }
        void Back()
        {
            if(modal=="atlas" || modal=="terms"){string origin=dictionaryOrigin;dictionaryOrigin="";modal=origin;Sound.StopVoice();Render();}
            else Open("");
        }
        public string Expected()
        {
            if(!g.Demo || stepIndex>=Course.All[level].Actions.Length)return "";
            return Course.All[level].Actions[stepIndex];
        }
        int TargetTile()
        {
            int tile;
            if(g.Demo)return Int32.TryParse(Expected(),out tile)?tile:-1;
            return g.Tips.First().Tile;
        }
        void SelectTile(int idx)
        {
            feedback="";selected=idx;
            Sound.Play(idx%2==0?"pick":"select");Sound.Play("v"+g.Me.Hand[idx],90);Render();
        }
        string CoachAction()
        {
            string key=Expected();int n;
            if(Int32.TryParse(key,out n))return "打出"+Rules.Name(n);
            if(key.StartsWith("吃"))
            {
                int start=Int32.Parse(key.Substring(1));
                return "吃成"+String.Join("、",Enumerable.Range(start,3).Select(Rules.Name));
            }
            return "选择「"+key+"」";
        }
        bool Accept(string key,Move move=null)
        {
            if(!g.Demo)
            {
                if(move!=null && (key=="补杠" || key=="暗杠"))key+="#"+move.Group[0];
                Mark(Char.IsDigit(key[0])?"出"+key:key);return true;
            }
            if(key!=Expected())
            {
                feedback="这个操作也符合规则。本关练习"+CoachAction()+"。";
                Sound.Play("no");Sound.Play("t6",150);selected=-1;Render();return false;
            }
            Mark(Char.IsDigit(key[0])?"出"+key:key);
            stepIndex++;return true;
        }
        public void Play()
        {
            if(selected<0 || g.Stage!=Phase.Play || g.Choices.Any(m=>m.Kind=="自摸"))return;
            int t=g.Me.Hand[selected];feedback="";
            if(!Accept(t.ToString()))return;
            g.Play(t);selected=-1;Sound.PlayAt("discard",0);
            if(g.Demo && level==0 && help)Sound.Play("t2",230);
            else Sound.Play("v"+t,100);
            if(g.LiveWaitsAfter(g.Me.Hand).Count>0)Sound.Play("ready",430);
            SaveState();
            Render();
        }
        public void NextTurn()
        {
            if(modal!="" || g.Stage!=Phase.Advance)return;
            Sound.StopVoice();
            feedback="";selected=-1;Mark("走");g.Advance();
            if(g.Stage==Phase.Play)
            {
                Sound.Play("draw");if(g.Drawn>=0)Sound.Say("v"+g.Drawn,0,110,help && g.Choices.Any(m=>m.Kind=="自摸")?"t17":null);
            }
            else if(g.Stage!=Phase.Finished)
            {
                bool claimed=g.Status.Contains("碰")||g.Status.Contains("吃")||g.Status.Contains("杠");
                if(claimed)Sound.PlayAt(g.Status.Contains("杠")?"four":g.Status.Contains("吃")?"slide":"three",g.From);
                Sound.PlayAt("place"+(1+g.Steps%3),g.From,claimed?430:0);
                Sound.Say("v"+g.Last,g.From,claimed?590:135,help && g.Choices.Any(m=>m.Kind=="胡")?"t17":null);
            }
            Render();SaveState();
        }
        public void Pick(Move m)
        {
            modal="";feedback="";
            if(m==null && g.Stage!=Phase.Respond || m!=null && !g.Choices.Contains(m))return;
            if(!Accept(Course.Key(m),m))return;
            selected=-1;g.Choose(m);
            if(g.Stage!=Phase.Finished)
            {
                string key=m==null?"过":m.Kind;
                bool other=g.Stage==Phase.Advance && m!=null;
                if(other){Sound.PlayAt("three",g.From);Sound.PlayAt("v"+g.Last,g.From,330);Render();SaveState();return;}
                Sound.Play(key=="吃"?"slide":key=="碰"?"pong":key=="过"?"page":"four");
                if(key=="过")Sound.StopVoice();
                else Sound.Say(key=="吃"?"v34":key=="碰"?"v35":"v36",0,130,
                    key.Contains("杠") && g.Drawn>=0?"v"+g.Drawn:!help?null:key=="吃"?"t15":"t16");
            }
            Render();SaveState();
        }
        void CourseBoard()
        {
            var c=Course.All[level];
            Frame(385,370,670,127);
            Text("第 "+(level+1)+" 关  ·  "+c.Name+"     |     "+g.Status,400,383,640,45,26,Gold,true);
            Box(420,435,600,1,Line);
            string goal=c.Goal;
            if(g.Stage==Phase.Advance)goal="下一步轮到"+Game.Names[(g.From+1)%4]+"。等你点「继续」才会走。";
            else if(stepIndex>0)goal="接下来，"+CoachAction()+"。";
            Text(goal,408,440,624,43,23,White);
            if(g.Stage==Phase.Advance)
            {
                var waits=g.LiveWaitsAfter(g.Me.Hand);
                if(waits.Count==0)return;
                double x=881;
                Box(x,504,286,101,Dark,Line,2,6);
                Text("再来任意一张",x+10,516,134,30,18,Gold,true);
                Text("你就赢了",x+10,550,134,36,23,White,true);
                int count=Math.Min(waits.Count,3);
                double size=126.0/Math.Max(count,2);
                for(int i=0;i<count;i++)
                {
                    int tile=waits[i];double tx=x+216+(i-count*.5)*size;
                    Tile(tile,tx,552-size*.63,size-4);
                    Hit(tx,507,size,94,()=>Sound.Play("v"+tile),Rules.Name(tile)+" · 听读音");
                }
            }
        }
        void Coach(ref string a,ref string b)
        {
            if(g.Stage==Phase.Finished)return;
            if(feedback!=""){a=feedback;b=Course.All[level].Goal;return;}
            if(g.Stage==Phase.Advance)
            {
                if(g.Demo && g.From==0 && stepIndex>0 && Expected()=="碰")b="接下来留意东风。你手里已有两张，再来一张就能碰。";
                if(g.Demo && g.From==0 && stepIndex>0 && Expected().StartsWith("吃"))b="接下来留意上家阿玲打出的三万，可以和一万、二万凑一组。";
                if(g.Demo && help && g.LiveWaitsAfter(g.Me.Hand).Count>0)
                    b="只差一张就能赢，叫听牌。等"+String.Join("或",g.LiveWaitsAfter(g.Me.Hand).Select(Rules.Name))+"。点旁边的牌听读音。";
                if(!help)b="看完点「继续」，每点一次只走一步。";
                return;
            }
            if(!g.Demo || !help)return;
            string key=Expected();
            if(key=="自摸"){a="你摸到"+Rules.Name(g.Drawn)+"，牌凑齐了！点「自摸」就赢。";b="最后缺的那张是自己摸到的，这种赢法叫自摸。";return;}
            if(key=="胡"){a=g.Status+"，正是你缺的牌，点「胡」就赢了！";b="别人打出你需要的最后一张牌，你可以接过来赢。";return;}
            if(key=="过"){a=g.Status+"，这次选「过」，就是放弃这张。";b=Course.All[level].Goal;return;}
            if(key=="补杠" || key=="暗杠"){a="点右边的「杠牌」，再"+CoachAction()+"。";b=key=="暗杠"?"手里四张一样叫暗杠。它们算一组，系统会再给你一张。":"之前碰了三张发财，现在第四张来了，能补成四张。";return;}
            if(g.Stage==Phase.Respond)
            {
                a=g.Status+"。这一步要"+CoachAction()+"。";
                string face=Rules.Name(g.Last);
                if(key.StartsWith("吃"))
                {
                    var opt=g.Choices.First(x=>Course.Key(x)==key);
                    b="用手中的"+String.Join("和",opt.Group.Where(t=>t!=g.Last).Select(Rules.Name))+"接上家的"+face+"，三张连续，凑成一组。";
                }
                else b=key=="碰"?"手中两张"+face+"，接这一张刚好三张。碰了以后还要打掉一张。":"接这张"+face+"正好凑齐四张，点杠后系统会补摸一张。";
                return;
            }
            if(g.Stage!=Phase.Play)return;
            if(selected>=0 && g.Me.Hand[selected]!=TargetTile())
            {
                int tile=g.Me.Hand[selected];
                var alt=g.Tips.First(t=>t.Tile==tile);
                a="你选了"+Rules.Name(tile)+"。"+(alt.LiveWaits.Any()?"打它也能等"+String.Join("或",alt.LiveWaits.Select(Rules.Name))+"。":Reason(tile));
                b="本关练习"+CoachAction()+"。想看其他选法，可以点「拆牌讲解」。";return;
            }
            if(level==0){a="最右边是北风。它只有一张，先把它打出去。";b=selected<0?"点一下北风选牌，再点同一张打出。点错可以换。":"再点北风。留下五万、六万，等四万或七万就能赢。";return;}
            a=(selected<0?"这一步，":"选对了！再点一次，")+CoachAction()+"。";
            b=stepIndex==0?Course.All[level].Goal:"吃碰后要打一张。留下能成组的牌，优先打掉落单的字牌。";
            if(stepIndex>0 && g.Drawn>=0)b="杠完已经帮你补摸了一张。把这张落单的牌打掉。";
        }
        void Levels()
        {
            Shade(95,54,1250,788);
            Text("牌桌跟打  ·  16 关",146,77,650,70,43,Ink,true,true,true);
            Text("已过 "+cleared.Count(v=>v)+" / 16",823,80,265,54,24,Rust,true);
            Button("返回牌桌",1120,82,179,54,()=>Open(""),false,23);
            Text("点关卡开始练，当前牌局会结束。每次只走一步，做错可以重试。",146,158,1142,49,24,Ink,false,false,true);
            string[] headings={"一  ·  认识手牌","二  ·  找对子与吃碰","三  ·  过牌和杠","四  ·  连续决策"};
            for(int i=0;i<16;i++)
            {
                int n=i,x=149+(i%4)*288,y=260+i/4*132;
                if(i%4==0)Text(headings[i/4],150,y-41,1130,36,23,Rust,true,false,true);
                Button((i+1)+"  "+Course.All[i].Name+(cleared[i]?"  ✓":""),x,y,272,73,()=>Start(true,n),i==level,23);
            }
            Text("从第 1 关开始，也可以任选一关。每次重玩都会用相同的练习牌。",156,753,1128,51,22,Ink);
        }
        void Mute(){Sound.Muted=!Sound.Muted;Sound.Silence();SaveState();Render();}
        void Volume(int ch,int v)
        {
            Sound.Level[ch]=Math.Min(100,Math.Max(0,v));Sound.Muted=false;
            if(ch==1)Sound.Play("discard");if(ch==2)Sound.Play("v30");
            SaveState();Render();
        }
        void Fader(int channel,int y,int value)
        {
            double pos=578+276*value/100.0;
            Box(569,y+17,294,24,"8E603F|E4C18A","#693D22",1.6,12);
            Box(573,y+20,286,17,"3A2416|563322",null,0,9);
            var fill=Box(576,y+21,pos-574,15,"47765C|23432E",null,0,8);
            for(int j=0;j<=10;j++)Box(577+j*27.6,y+44,1.4,j%5==0?7:4,"#9B6B42");
            var knob=Box(pos-12,y+13,29,33,Timber,Ink,1.5,13);
            var rim=Box(pos-13,y+11,29,33,Brass,"#4A2D1C",1.5,13);
            var center=Box(pos-8,y+16,19,23,Lacquer,"#774321",1.5,10);
            var label=Text(value+"%",951,y,85,56,23,Ink,true);
            Func<int> read=()=>Math.Max(0,Math.Min(100,(int)Math.Round((System.Windows.Input.Mouse.GetPosition(page).X-578)*100/276)));
            var target=Hit(562,y,309,56,()=>Volume(channel,read()),"拖动调节音量");
            Action update=()=>{
                int n=read();Sound.Level[channel]=n;
                double change=(n-value)*2.76;
                fill.Width=pos-574+change;
                label.Text=n+"%";
                knob.RenderTransform=rim.RenderTransform=center.RenderTransform=new System.Windows.Media.TranslateTransform(change,0);
            };
            target.MouseLeftButtonDown+=delegate{target.CaptureMouse();update();};
            target.MouseMove+=delegate{if(target.IsMouseCaptured)update();};
            target.AddHandler(System.Windows.UIElement.PreviewMouseLeftButtonUpEvent,
                new System.Windows.Input.MouseButtonEventHandler((s,e)=>{if(target.IsMouseCaptured)target.ReleaseMouseCapture();}),true);
        }
        void HearTable()
        {
            Sound.Muted=false;if(Sound.Level[1]==0)Sound.Level[1]=69;
            Sound.PlayAt("pick",0);
            Sound.PlayAt("place2",3,470);Sound.PlayAt("three",1,970);
            SaveState();Render();
        }
        void AudioPanel()
        {
            Shade(267,88,906,726);
            Text("声音设置",315,135,480,63,42,Ink,true,true,true);
            Button("返回牌桌",950,153,179,58,()=>Open(""),false,23);
            Text(Sound.Problem!=""?Sound.Problem:Sound.Muted?"全局已静音，调整音量即可恢复。":"报牌时音乐自动调低，最小化时暂停播放。",318,209,798,45,22,Rust);
            Text("切换曲目",315,268,163,53,22,Ink,true);
            Button("海港小调",502,265,281,55,()=>{Sound.Track=0;SaveState();Render();},Sound.Track==0,23);
            if(Sound.HasSecondTrack)Button("茶楼春早",800,265,283,55,()=>{Sound.Track=1;SaveState();Render();},Sound.Track==1,23);
            for(int i=0;i<3;i++)
            {
                int c=i,y=342+i*87,v=Sound.Level[i];
                Text(new[]{"背景音乐","牌桌音效","普通话语音"}[i],311,y,163,58,24,Ink,true);
                Button("−",495,y,55,56,()=>Volume(c,v-10));
                Fader(c,y,v);
                Button("+",880,y,55,56,()=>Volume(c,v+10));
                Button(v==0?"开":"关",1046,y,72,56,()=>Volume(c,v>0?0:c==0?32:75),false,21);
            }
            Button(Sound.Muted?"恢复声音":"全部静音",314,626,181,64,Mute,true,23);
            Button("试听牌声",519,626,181,64,HearTable,false,23);
            Button("试听报牌",724,626,181,64,()=>Volume(2,Sound.Level[2]==0?75:Sound.Level[2]),false,23);
            Button(Sound.Problem!=""?"重新连接":"默认音量",929,626,186,64,()=>{
                if(Sound.Problem!=""){Sound.Reconnect();Sound.Play("draw");}
                else{Sound.Level[0]=32;Sound.Level[1]=69;Sound.Level[2]=82;Sound.Muted=false;}
                SaveState();Render();
            },false,23);
            Text("M 静音  ·  R 重听  ·  戴耳机可以听出左右两家的出牌方向",311,729,810,39,20,Ink);
        }
    }
}
