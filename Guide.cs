using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;

namespace JadeTable
{
    public partial class Table
    {
        string Reason(int t)
        {
            int[] n=Rules.Count(g.Me.Hand);
            if(n[t]>=3)return "这张和另外两张相同，能组成刻子。";
            if(n[t]==2)return "这两张一样，可以留作将牌。";
            if(t>=27)return "这是单张字牌，不能和别的字牌凑顺子。";
            var chows=Rules.Chows(g.Me.Hand,t);
            if(chows.Any())return "它已经能和手里的牌凑成顺子。";
            for(int d=1;d<=2;d++)
                foreach(int i in new[]{t-d,t+d}) if(i>=0 && i/9==t/9 && n[i]>0)
                    return "它和"+Rules.Name(i)+"有机会凑成顺子。";
            return "附近没有同花色的牌，暂时很难凑成顺子。";
        }
        void AdviceText(out string first,out string second)
        {
            first=g.Status;second="";
            if(g.Stage==Phase.Finished) return;
            if(g.Stage==Phase.Respond)
            {
                first=g.Status+"，可以"+String.Join("、",g.Choices.Select(x=>x.Kind).Distinct())+"。";
                if(g.Choices.Any(x=>x.Kind=="胡"))second="这张牌正好补齐四组和一对。点「胡」拿下这局！";
                else if(g.Choices.Any(x=>x.Kind=="杠"))second="杠出四张一样的牌算一组，还要再补摸一张。";
                else if(g.Choices.Any(x=>x.Kind=="碰"))second="碰可以凑出三张一样的牌。碰完要打出一张。";
                else
                {
                    string trio=String.Join("、",g.Choices.First().Group.Select(Rules.Name));
                    second="吃牌能凑成"+trio+"。想保留手里的搭配就点「过」。";
                }
                if(!help)second="请选择操作，或点「过」放弃。";
                return;
            }
            if(g.Stage==Phase.Advance)
            {
                if(help)
                {
                    var waits=g.LiveWaitsAfter(g.Me.Hand);
                    if(waits.Count>0)second="已经听牌！等"+String.Join("、",waits.Select(Rules.Name))+"。自己摸到叫自摸，别人打出也能胡。";
                    else second="先看大家打什么。轮到你时，系统会自动帮你摸牌。";
                }
                else second="等待其他牌友出牌…";
                return;
            }
            if(g.Choices.Any(x=>x.Kind=="自摸"))
            {
                first="你摸到了"+Rules.Name(g.Drawn)+"，可以自摸了！";
                second="四组牌和一对将牌都齐了，点「自摸」看这手牌是怎么凑成的。";return;
            }
            if(!help)
            {
                first=selected<0?g.Status:"已选"+Rules.Name(g.Me.Hand[selected]);
                second="点一下选牌，再点同一张或按回车打出。";return;
            }
            Advice best=g.Tips.First();
            int tile=selected<0?best.Tile:g.Me.Hand[selected];
            Advice a=g.Tips.First(x=>x.Tile==tile);
            if(g.Demo && level==0 && g.Steps==0 && tile==30)
            {
                first="北风只有一张，也不能凑顺子，先打掉它。";
                second=selected<0?"点一下右边的北风选牌，再点一次打出。":"打出后就听牌了！五万、六万等四万或七万，来一张就能胡。";
                return;
            }
            first=(selected<0?"建议打":"你选了")+Rules.Name(tile)+"。"+Reason(tile);
            if(a.LiveWaits.Count>0)
            {
                first="打出"+Rules.Name(tile)+"就能听牌，等"+String.Join("、",a.LiveWaits.Select(Rules.Name))+"。";
                second=a.Live==0?"这些牌都已露面，试试换一种打法。":"还有 "+a.Live+" 张没露面，可能在牌墙里，也可能在别人手里。";
            }
            else if(a.Waits.Any())
                second="能补上缺口的牌都已经露面了。换一张试试。";
            else if(a.LiveDistance>best.LiveDistance)
                second="这样会离胡牌更远。试试打"+Rules.Name(best.Tile)+(best.LiveWaits.Count>0?"，能听"+String.Join("、",best.LiveWaits.Select(Rules.Name))+"。":"，能保留更好的组合。");
            else if(a.Live<best.Live)second="打这张还有 "+a.Live+" 张牌能改善手牌，打"+Rules.Name(best.Tile)+"则有 "+best.Live+" 张。";
            else if(a.Improving.Count>0)
            {
                string examples=String.Join("、",a.Improving.Take(3).Select(Rules.Name));
                second="摸到"+examples+(a.Improving.Count>3?"等":"")+"能"+(a.LiveDistance==1?"让你听牌":"让你更接近听牌")+"，共 "+a.Live+" 张没露面。";
            }
            else second="离听牌还差约 "+a.LiveDistance+" 步。先留对子和同花色的连号牌。";
        }
        void Guide()
        {
            string first,second;AdviceText(out first,out second);Coach(ref first,ref second);
            Mentor(first,second);
            Button(help?"提示  开":"提示  关",1006,621,136,49,Toggle,false,20);
            Button("玩法图解",1006,678,136,49,()=>Open("rules"),false,20);
            if(g.Stage==Phase.Play)
            {
                var win=g.Choices.FirstOrDefault(x=>x.Kind=="自摸");
                if(win!=null){Button("自  摸",1162,625,219,98,()=>Pick(win),true,38);return;}
                bool kong=g.Choices.Count>0;
                if(kong) Button("杠牌…",1162,618,219,50,()=>Open("moves"),g.Demo);
                double y=kong?677:625,h=kong?50:98;
                if(selected>=0)Button("打出"+Rules.Name(g.Me.Hand[selected]),1162,y,219,h,Play,true,30);
                else if(help && TargetTile()>=0)
                {
                    Button("选中"+Rules.Name(TargetTile()),1162,y,219,h,()=>{
                        SelectTile(g.Me.Hand.IndexOf(TargetTile()));
                    },true,30);
                }
                else Plaque("请点选手牌",1180,666,183);
            }
            else if(g.Stage==Phase.Respond)
            {
                string[] types=g.Choices.Select(x=>x.Kind).Distinct().Concat(new[]{"过"}).ToArray();
                for(int i=0;i<types.Length;i++)
                {
                    string kind=types[i];
                    int cols=types.Length==2?2:3;
                    int width=225/cols;
                    Button(kind,1158+i%cols*width,types.Length<=3?632:620+56*(i/cols),width-6,types.Length<=3?87:50,()=>{
                        var opts=g.Choices.Where(m=>m.Kind==kind).ToArray();
                        if(opts.Length>1)Open("moves");else Pick(opts.FirstOrDefault());
                    },g.Demo && help?Expected().StartsWith(kind):kind!="过",29);
                }
            }
            else if(g.Stage==Phase.Advance)Button("继续  ›",1162,625,219,98,NextTurn,true,34);
        }
        void Shade(double x,double y,double w,double h)
        {
            Box(0,0,1440,900,"#B20D100F");
            Frame(x,y,w,h,Paper,Ink);
        }
        void Overlay()
        {
            if(modal=="scores"){PointsPanel();return;}
            if(modal=="levels"){Levels();return;}
            if(modal=="atlas"){Atlas();return;}
            if(modal=="terms"){Glossary();return;}
            if(modal=="audio"){AudioPanel();return;}
            if(modal=="lesson"){Lesson();return;}
            if(modal=="rules"){RulesPanel();return;}
            if(modal=="new")
            {
                Shade(375,228,690,440);
                Text("再开一桌",400,251,640,72,48,Ink,true,true);
                Text("选择后会结束当前牌局",420,326,600,45,24,Rust);
                Button("选跟打关卡",433,403,271,80,()=>Open("levels"),false,31);
                Button("随机实战",736,403,271,80,()=>Start(false),true,31);
                Text("跟着师傅听牌、自摸",426,497,287,36,22,Ink);
                Text("和三位电脑牌友过招",726,497,287,36,22,Ink);
                Button("返回牌桌",602,565,236,64,()=>Open(""));
            }
            if(modal=="moves")
            {
                var moves=g.Choices.Where(m=>g.Stage==Phase.Play || m.Kind=="吃").ToArray();
                Shade(251,218,938,460);
                Text("选择要亮出的组合",271,245,898,65,41,Ink,true,true);
                for(int i=0;i<moves.Length;i++)
                {
                    var m=moves[i];
                    double w=872.0/moves.Length,cx=284+w*(i+.5);
                    double step=Math.Min(60,(w-14)/m.Group.Length);
                    for(int j=0;j<m.Group.Length;j++)
                        Tile(m.Group[j],cx+step*(j-m.Group.Length*.5),359,step,m.Kind=="吃" && m.Group[j]==g.Last);
                    Button(m.Kind,cx-79,461,158,63,()=>Pick(m),!g.Demo || Course.Key(m)==Expected());
                    if(g.Demo && level==6 && m.Kind=="吃" && m.Group[0]<3)
                        Text(new[]{"剩四五万，可接三或六万","剩一万和五万，不能相连","剩一二万，只能接三万"}[m.Group[0]],cx-w/2+6,528,w-12,36,20,Rust);
                }
                Button("返回",629,572,182,62,()=>Open(""));
            }
        }
        void Settle()
        {
            counted=true;
            int p=g.Winner;
            if(g.Demo){if(p==0)cleared[level]=true;}
            else if(!trial)
            {
                games++;if(p==0)wins++;
                int[] pts=Score.Points(p,g.From,g.SelfDraw);
                for(int i=0;i<4;i++)total[i]+=pts[i];
            }
            Sound.Play("fall");Sound.Play(p==0?"win":p<0?"no":"pong",230);
            Sound.Play(p<0?"v40":g.SelfDraw?"v38":"v37",420);
            SaveState();
        }
        void PointsPanel()
        {
            Shade(231,90,978,720);
            Text("实战积分",281,116,543,78,43,Ink,true,true,true);
            Button("返回牌桌",973,127,188,56,()=>Open(""),false,23);
            Text("已打 "+games+" 局，赢了 "+wins+" 局。跟打教学只演示，不影响这里的积分。",282,206,873,47,24,Ink);
            for(int i=0;i<4;i++)
            {
                int x=282+i*223;Frame(x,282,199,124);
                Text(Game.Names[i],x+10,296,179,40,25,Paper);
                Text(Score.Label(total[i]),x+8,337,183,50,29,Gold,true);
            }
            Text("这款游戏怎么算分？",278,443,867,51,28,Rust,true,false,true);
            string[] lines={"自摸赢  ·  自己摸到最后一张。其他三家各给 10 分，赢家加 30 分。",
                "接牌赢  ·  别人打出最后一张。出牌的人给 30 分，另外两人不扣分。",
                "流局  ·  牌摸完了也没人赢，大家都不加不扣。",
                "每人从 0 分开始，只算练习积分。吃、碰、杠不单独算分。"};
            for(int i=0;i<4;i++)Text(lines[i],282,514+i*60,876,53,22,Ink,false,false,true);
        }
        void Results()
        {
            Shade(128,49,1184,802);
            int p=g.Winner;
            var pts=Score.Points(p,g.From,g.SelfDraw);
            string title=p<0?"平局，没人赢":p==0?"你赢了！":pts[0]<0?"你输了，"+Game.Names[p]+"赢了":Game.Names[p]+"赢了，你没扣分";
            Text(title,186,74,681,77,49,p==0?Green:Rust,true,true,true);
            Frame(897,77,359,78);
            Text((g.Demo || trial?"模拟得分  ":"你本局  ")+Score.Label(pts[0]),911,86,329,56,30,Gold,true);
            string info=p<0?"牌都摸完了，没有人凑齐。麻将里这叫流局。":g.SelfDraw?
                Game.Names[p]+"自己摸到"+Rules.Name(g.Drawn)+"，凑齐四组和一对就赢了。这叫「自摸」。":
                Game.Names[g.From]+"打出了"+Rules.Name(g.Last)+"，"+Game.Names[p]+"用它凑齐牌赢了。打出这张牌叫「点炮」。";
            Text(info,183,166,1073,48,26,Ink,true,false,true);
            if(p>=0)
            {
                var groups=g.P[p].Sets.Concat(g.Winning(p)).ToList();
                double step=Math.Min(60,917.0/groups.Sum(set=>set.Length));
                double x=(1440-groups.Sum(set=>set.Length)*step-4*26)/2;
                Frame(181,228,1078,170);
                int mark=g.SelfDraw?g.Drawn:g.Last;
                int gi=groups.FindLastIndex(set=>set.Contains(mark));
                for(int i=0;i<groups.Count;i++)
                {
                    int[] group=groups[i];double width=group.Length*step;
                    string kind=group.Length==2?"两张相同":group.Length==4?"四张相同":group[0]==group[1]?"三张相同":"同类连号";
                    Text(kind,x-7,335,width+14,43,22,White,true);
                    for(int j=0;j<group.Length;j++)
                    {
                        bool last=gi==i && j==Array.IndexOf(group,mark);
                        int tile=group[j];Tile(tile,x,246,step,last);
                        Hit(x,246,step,step*1.325,()=>{tileInfo=tile;Sound.Play("v"+tile);modal="atlas";Render();},Rules.Name(tile)+" · 看用法");
                        x+=step;
                    }
                    x+=26;
                }
            }
            else Text("再来一局，试着先留住相邻的牌。",212,238,1017,140,34,Green,true,true);
            string pay=p<0?"大家都不加不扣。":g.SelfDraw?
                "其余三人各付 10 分，"+Game.Names[p]+"一共得到 30 分。":
                Game.Names[g.From]+"给"+Game.Names[p]+" 30 分，其余两人不加不扣。";
            Text(pay,183,412,1070,50,26,Ink,true);
            for(int i=0;i<4;i++)
            {
                int x=189+i*266;
                Depth(x,478,250,94,12,3);
                Box(x,478,250,94,i==0?Lacquer:"FFE6BB|F3D0A1|DFB682",i==0?Ink:"#794925",2,12);
                Box(x+5,483,240,84,"Transparent",i==0?Line:"#A97949",1,9);
                Text(Game.Names[i]+(i==p?"  ·  赢家":""),x+6,484,238,36,22,i==0?White:Ink);
                Text(Score.Label(pts[i]),x+6,520,238,41,26,i==0?Gold:pts[i]<0?Rust:Green,true);
            }
            Text(g.Demo?"第 "+(level+1)+" 关已完成。以上仅为模拟分，本局实战积分变化为 0 分。":trial?"这是复盘试打。原来的成绩保留，本次实战积分变化为 0 分。":
                "你的累计实战积分 "+Score.Label(total[0])+"    已打 "+games+" 局，赢了 "+wins+" 局。",180,591,1080,52,24,Rust,true);
            Text(p<0?"从牌桌的「计分」可以查看计分规则。":"金色的是赢牌时拿到的那张，最右边的一对叫将牌。点任意一张可以听读音、看用法。",176,650,1088,43,22,Ink);
            Button(g.Demo?"重练这关":"计分说明",190,729,209,71,()=>{if(g.Demo)Start(true,level);else Open("scores");});
            if(records.Count>0)Button("本局复盘",423,729,212,71,LastDecision);
            else Button("跟打闯关",423,729,212,71,()=>Open("levels"));
            Button("从零学起",655,729,219,71,()=>Open("lesson"));
            bool next=g.Demo && level<Course.All.Length-1;
            Button(next?"下一关  ·  "+Course.All[level+1].Name:"再来一局实战",902,729,345,71,()=>Start(next,next?level+1:0),true);
        }
    }
}

