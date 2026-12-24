using System;
using System.Collections.Generic;
using System.Linq;
using System.IO;

namespace JadeTable
{
    public partial class Table
    {
        class Moment
        {
            public Game Before;
            public string Command;
            public int Index;
            public string Caption
            {
                get
                {
                    if(Command=="走")return Before.Status;
                    if(Command.StartsWith("出"))return "你打出"+Rules.Name(Int32.Parse(Command.Substring(1)));
                    if(Command=="自摸")return "你自摸"+Rules.Name(Before.Drawn);
                    if(Command=="过")return "你放过"+Rules.Name(Before.Last);
                    if(Command.StartsWith("补杠") || Command.StartsWith("暗杠"))
                        return "你选择"+Command.Substring(0,2)+(Command.Contains("#")?" · "+Rules.Name(Int32.Parse(Command.Split('#')[1])):"");
                    return "你"+Command.Substring(0,1)+"了"+Game.Names[Before.From]+"的"+Rules.Name(Before.Last);
                }
            }
        }
        int seed,reviewIndex;
        bool trial;
        readonly List<Moment> records=new List<Moment>();
        void Mark(string command)
        {
            records.Add(new Moment{Before=g.Copy(),Command=command,Index=stepIndex});
        }
        void Undo()
        {
            if(g.Stage==Phase.Finished || records.Count==0)return;
            ReturnTo(records.Count-1);
        }
        void ReturnTo(int index)
        {
            bool ended=g.Stage==Phase.Finished;
            var at=records[index];
            g=at.Before.Copy();stepIndex=at.Index;modal="";selected=-1;feedback="";counted=false;
            records.RemoveRange(index,records.Count-index);
            if(ended && !g.Demo)trial=true;
            Sound.Silence();Sound.Play("page");Render();SaveState();
        }
        string SaveRun()
        {
            if(g==null || g.Stage==Phase.Finished)return "";
            return String.Join("|",new[]{seed.ToString(),g.Demo?"1":"0",trial?"1":"0",help?"1":"0",String.Join(";",records.Select(x=>x.Command))});
        }
        string runFromFile="";
        bool Restore()
        {
            if(String.IsNullOrEmpty(runFromFile))return false;
            try
            {
                string[] parts=runFromFile.Split('|');
                if(parts.Length!=5)return false;
                seed=Int32.Parse(parts[0]);
                g=new Game(parts[1]=="1",new Random(seed),level);
                records.Clear();stepIndex=0;
                foreach(string key in parts[4].Split(new[]{';'},StringSplitOptions.RemoveEmptyEntries))
                {
                    if(records.Count>220)return false;
                    Mark(key);
                    if(key=="走")
                    {
                        if(g.Stage!=Phase.Advance)return false;
                        g.Advance();
                    }
                    else
                    {
                        if(g.Demo)
                        {
                            if(Expected()!=key.Replace("出",""))return false;
                            stepIndex++;
                        }
                        if(key.StartsWith("出"))
                        {
                            int t=Int32.Parse(key.Substring(1));
                            if(g.Stage!=Phase.Play || !g.Me.Hand.Contains(t))return false;
                            g.Play(t);
                        }
                        else if(key=="过" && g.Stage==Phase.Respond)g.Choose(null);
                        else
                        {
                            var partsOfMove=key.Split('#');
                            g.Choose(g.Choices.First(x=>Course.Key(x)==partsOfMove[0] &&
                                (partsOfMove.Length==1 || x.Group[0]==Int32.Parse(partsOfMove[1]))));
                        }
                    }
                    if(g.Stage==Phase.Finished)return false;
                }
                help=parts[3]=="1";trial=parts[2]=="1" && !g.Demo;
                Render();return true;
            }catch(Exception){return false;}
        }
        void ReviewAt(int n)
        {
            if(n<0 || n>=records.Count)return;
            reviewIndex=n;Sound.Play("page");Open("reviewHand");
        }
        void LastDecision()
        {
            int n=records.FindLastIndex(r=>r.Command!="走" && r.Command!="胡" && r.Command!="自摸");
            ReviewAt(Math.Max(0,n));
        }
        static string Summarize(Advice adv)
        {
            if(adv.LiveWaits.Any())return "等"+String.Join("、",adv.LiveWaits.Select(Rules.Name))+"，还有 "+adv.Live+" 张没露面";
            if(adv.Waits.Count>0)return "所等的牌已全部露面，已经等不到了";
            return adv.Improving.Count+" 种牌可以让你更接近赢牌，共 "+adv.Live+" 张没露面";
        }
        void ReviewPanel()
        {
            Shade(96,65,1248,770);
            var snap=records[reviewIndex];Game old=snap.Before;
            Game after=reviewIndex==records.Count-1?g:records[reviewIndex+1].Before;
            Text("本局复盘",154,95,479,60,41,Ink,true,true,true);
            Text("第 "+(reviewIndex+1)+" / "+records.Count+" 步",558,99,325,50,24,Rust,true);
            Button(g.Stage==Phase.Finished?"返回结算":"回到牌桌",1104,97,181,54,()=>Open(""),false,22);
            int focus=snap.Command.StartsWith("出")?Int32.Parse(snap.Command.Substring(1)):-1;
            string title=snap.Command=="走"?after.Status:snap.Caption;
            Text(title,146,183,1148,50,32,Rust,true);
            Text("做决定前，你手里的牌",147,246,1125,42,23,Ink,true,false,true);
            var row=old.Me.Sets.SelectMany(z=>z).Concat(old.Me.Hand).ToArray();
            Frame(146,299,1148,150);
            double wi=Math.Min(75,1098.0/row.Length);
            for(int i=0;i<row.Length;i++)
            {
                int t=row[i];double tx=720+wi*(i-row.Length*.5);
                bool mark=t==focus && i==Array.LastIndexOf(row,t);
                Tile(t,tx,315,wi-1,mark,true);Text(Rules.Name(t),tx,413,wi,26,18,White,true);
                Hit(tx,310,wi,130,()=>Sound.Play("v"+t),"点牌听读音");
            }
            string line1="",line2="";
            if(focus>=0)
            {
                Advice pick=old.Tips.First(a=>a.Tile==focus),best=old.Tips.First();
                line1="你选了"+Rules.Name(focus)+"。"+Summarize(pick)+"。";
                if(pick.Tile==best.Tile)line2="这也是师傅的建议。选择时只计算看得见的牌，不能预知别人的手牌。";
                else if(pick.LiveDistance==best.LiveDistance && pick.Live==best.Live)
                    line2="打"+Rules.Name(best.Tile)+"也可以。这两种选法留下的机会一样多。";
                else line2="如果打"+Rules.Name(best.Tile)+"，"+Summarize(best)+"。";
            }
            else if(after.Stage==Phase.Finished)
            {
                line1=after.Winner<0?"这手没有人赢。":Game.Names[after.Winner]+"凑齐了四组和一对。";
                line2=after.Winner<0?"牌墙用完，这局不加减分。":after.SelfDraw?"自己摸到的最后一张牌叫自摸，另外三家各给 10 分。":
                    Game.Names[after.From]+"打出的"+Rules.Name(after.Last)+"让赢家凑齐牌，所以付 30 分。";
            }
            else if(snap.Command=="走")
            {
                line1="上一步  ·  "+old.Status+"。这一步  ·  "+after.Status+"。";
                line2=after.Stage==Phase.Respond?"现在可以"+String.Join("、",after.Choices.Select(x=>x.Kind).Distinct())+"。也可以点过，保留原来的牌。":
                    after.Stage==Phase.Play?"已经轮到你了。要先看看能不能赢，没赢再选一张打出。":"别人打出的牌会留在牌桌上。看他们打过什么，能知道还剩几张没露面。";
            }
            else
            {
                line1=snap.Command=="过"?"你保留了原来的手牌。这一次没有接别人的牌。":
                    snap.Command.StartsWith("吃")?"你用上家的牌，凑成了连续的三张。":
                    snap.Command=="碰"?"你用别人的牌，凑成了三张完全相同的牌。":"凑成四张相同的牌算一组，系统又给你补了一张。";
                line2=after.Status+"。可以退回这一步，重新试一次。";
            }
            Frame(148,484,1144,137);
            Text(line1,179,499,1080,49,26,Gold,true,false,true);
            Text(line2,179,552,1080,48,23,White,false,false,true);
            Button("从头看",151,657,170,57,()=>ReviewAt(0),false,22);
            if(reviewIndex>0)Button("上一步",339,657,174,57,()=>ReviewAt(reviewIndex-1),false,22);
            else Inactive("上一步",339,657,174,57);
            if(reviewIndex+1<records.Count)Button("下一步",530,657,174,57,()=>ReviewAt(reviewIndex+1),false,22);
            else Inactive("下一步",530,657,174,57);
            Button("上次选牌",719,657,193,57,()=>{
                int n=records.FindLastIndex(reviewIndex,r=>r.Command.StartsWith("出"));
                if(n==reviewIndex && n>0)n=records.FindLastIndex(n-1,r=>r.Command.StartsWith("出"));
                ReviewAt(Math.Max(n,0));
            },false,22);
            Button("从这一步重试",951,654,334,62,()=>ReturnTo(reviewIndex),true,25);
            Text(g.Stage==Phase.Finished?"已结算的积分保持不变。重试只练习，不重复加减分。":"从这里重试将撤回这一步和之后的出牌。",144,750,1150,40,22,Ink);
        }
    }
}
