using System;
using System.Linq;
using System.Collections.Generic;
namespace JadeTable
{
    class GameTests
    {
        static void Assert(bool ok,string msg){if(!ok)throw new Exception(msg);}
        static void Validate(Game g)
        {
            var a=g.Wall.Concat(g.P.SelectMany(p=>p.Hand.Concat(p.River).Concat(p.Sets.SelectMany(s=>s))));
            Assert(Rules.Count(a).All(x=>x==4),"tile counts");
            foreach(var p in g.P)
            {
                int count=p.Hand.Count+3*p.Sets.Count;
                int expected=13;
                if(g.Stage==Phase.Play && p==g.Me || g.Stage==Phase.Finished && g.Winner>=0 && p==g.P[g.Winner])expected++;
                Assert(count==expected,"hand size "+count+" vs "+expected);
            }
        }
        static Game BeforeDraw(int from,int[] hand,int draw,int[] visible,bool last)
        {
            // 使用和教学模式相同的强制摸打，整副牌仍保持四份。
            var g=new Game(true,new Random(801));
            g.Wall.Clear();
            for(int i=0;i<136;i++)g.Wall.Add(i/4);
            for(int i=0;i<4;i++)g.P[i]=new Player();
            g.Me.Hand.AddRange(hand);
            g.P[2].River.AddRange(visible);
            foreach(int t in hand.Concat(visible).Concat(new[]{draw}))Assert(g.Wall.Remove(t),"fixture tile count");
            for(int seat=1;seat<4;seat++)
                for(int j=0;j<13;j++){g.P[seat].Hand.Add(g.Wall[0]);g.Wall.RemoveAt(0);}
            if(last){g.P[1].River.AddRange(g.Wall);g.Wall.Clear();}
            g.Wall.Insert(0,draw);
            g.From=g.Turn=from;g.Stage=Phase.Advance;
            g.Tips.Clear();g.Choices.Clear();g.Drawn=-1;
            Validate(g);
            return g;
        }
        static void ValidateAdvice(Game g)
        {
            int[] seen=g.Seen();
            foreach(var a in g.Tips)
            {
                var h=g.Me.Hand.ToList();h.Remove(a.Tile);
                var waits=g.WaitsAfter(h);
                Assert(a.Distance>=0 && a.LiveDistance>=a.Distance,"distance bounds");
                Assert(a.Waits.SequenceEqual(waits),"split and wait disagree");
                Assert(a.LiveWaits.SequenceEqual(g.LiveWaitsAfter(h)),"live waits disagree");
                Assert((a.LiveDistance==0)==(a.LiveWaits.Count>0),"bad live distance");
                var useful=a.Distance==0?a.LiveWaits:a.Improving;
                Assert(useful.All(t=>seen[t]<4) && useful.Sum(t=>4-seen[t])==a.Live,"invalid unseen count");
            }
        }
        static void Regression()
        {
            var noTiles=new int[0];
            var ready=new[]{0,1,2,2,9,10,11,14,15,16,24,25,26};
            var g=BeforeDraw(2,ready,2,noTiles,false);
            g.Advance();
            Assert(g.Choices.Any(m=>m.Kind=="胡") && g.Choices.Any(m=>m.Kind=="碰"),"win and pung");
            var original=g.Copy();
            g.Choose(g.Choices.First(m=>m.Kind=="吃"));
            Validate(g);
            Assert(g.Stage==Phase.Play && g.Winning(0)!=null && !g.Choices.Any(m=>m.Kind=="自摸"),"chow must not turn a discard into self draw");
            var copy=g.Copy();
            copy.P[0].Sets[0][0]=32;copy.Tips[0].Waits.Add(99);copy.Wall.Clear();
            Assert(g.Me.Sets[0][0]==0 && !g.Tips[0].Waits.Contains(99) && g.Wall.Count>0,"copy isolation");
            Assert(original.Stage==Phase.Respond && original.Me.Sets.Count==0,"response snapshot");
            original.Choose(original.Choices.First(m=>m.Kind=="胡"));
            Validate(original);
            Assert(original.Winner==0 && !original.SelfDraw && original.From==3,"discard win");
            var last=BeforeDraw(2,ready,2,noTiles,true);
            last.Advance();
            Assert(last.Choices.Count==1 && last.Choices[0].Kind=="胡","last tile only win");
            last.Choose(null);last.Advance();
            Assert(last.Stage==Phase.Finished && last.Winner<0,"last discard pass");
            Validate(last);
            var hand=new[]{0,1,2,9,10,11,18,19,20,27,27,13,15};
            var blocked=BeforeDraw(3,hand,30,new[]{14,14,14,14},false);
            blocked.Advance();Validate(blocked);ValidateAdvice(blocked);
            var dead=blocked.Tips.Single(a=>a.Tile==30);
            Assert(dead.Waits.SequenceEqual(new[]{14}) && dead.LiveWaits.Count==0 && dead.Live==0 && dead.LiveDistance>0,"dead wait");
            Assert(blocked.Tips.First().Tile!=30,"dead wait recommendation");
            var live=BeforeDraw(3,hand,30,new[]{14,14,14},false);
            live.Advance();ValidateAdvice(live);
            Assert(live.Tips.First().Tile==30 && live.Tips.First().Live==1,"one wait left");
            Assert(Rules.Distance(new[]{31,31,31,31},3)==1,"fifth copy is not legal");
            Assert(Rules.Distance(new[]{0,1,2,3,4,5,6,7,8,27,27,27,31,31},0)==-1,"completed hand distance");
            Console.WriteLine("Passed claim priority, final tile, copied state, unseen tiles and completion checks");
        }
        public static void Main()
        {
            Regression();
            var r=new Random(12);
            for(int i=0;i<Course.All.Length;i++)
            {
                var stage=Course.All[i];var training=new Game(true,r,i);
                foreach(string action in stage.Actions)
                {
                    Validate(training);
                    while(training.Stage==Phase.Advance){training.Advance();Validate(training);}
                    if(training.Stage==Phase.Play)ValidateAdvice(training);
                    int t;
                    if(Int32.TryParse(action,out t))
                    {
                        Assert(training.Stage==Phase.Play && training.Me.Hand.Contains(t),stage.Name+" discard "+t);
                        training.Play(t);
                    }
                    else
                    {
                        var move=training.Choices.FirstOrDefault(x=>Course.Key(x)==action);
                        Assert((move!=null || action=="过" && training.Stage==Phase.Respond),stage.Name+" move "+action+" at "+training.Status);
                        training.Choose(move);
                    }
                }
                Validate(training);
                Assert(training.Winner==0,stage.Name);
            }
            Console.WriteLine("Passed all "+Course.All.Length+" interactive tables");
            for(int w=-1;w<4;w++)for(int s=0;s<4;s++)foreach(bool self in new[]{true,false})
                if(w!=s || self)Assert(Score.Points(w,s,self).Sum()==0,"score sum");
            Game demo=new Game(true,r);
            Assert(demo.Tips.First().Tile==30 && demo.Tips.First().Waits.SequenceEqual(new[]{3,6}),"demo waits");
            demo.Play(30);
            for(int i=0;i<4;i++){Validate(demo);demo.Advance();}
            demo.Choose(demo.Choices.First(x=>x.Kind=="自摸"));Validate(demo);
            Assert(demo.Winner==0,"demo win");
            Assert(Rules.Split(new[]{0,0,0,1,1,1,2,2,2,9,10,11,31,31},0)!=null,"win");
            Assert(Rules.Split(new[]{7,8,9,31,31},3)==null,"suit crossover");
            Assert(Rules.Split(new[]{27,28,29,31,31},3)==null,"honor");
            Assert(Rules.Chows(new List<int>{0,1,3,4},2).Count()==3,"chow");
            int wins=0,draws=0;
            Dictionary<string,int> actions=new Dictionary<string,int>();
            for(int i=0;i<250;i++)
            {
                var g=new Game(false,r);
                if(i<30)ValidateAdvice(g);
                for(int j=0;j<400 && g.Stage!=Phase.Finished;j++)
                {
                    Validate(g);
                    if(g.Stage==Phase.Advance){g.Advance();continue;}
                    var m=g.Choices.FirstOrDefault();
                    if(g.Stage==Phase.Respond && r.Next(3)==0) m=null;
                    if(m!=null)
                    {
                        if(!actions.ContainsKey(m.Kind))actions[m.Kind]=0;
                        actions[m.Kind]++;g.Choose(m);
                    }
                    else if(g.Stage==Phase.Respond)g.Choose(null);
                    else g.Play(g.Tips.First().Tile);
                }
                Validate(g);
                Assert(g.Stage==Phase.Finished,"did not finish");
                if(g.Winner<0)draws++;
                else {Assert(g.Winning(g.Winner)!=null,"false win");if(g.Winner==0)wins++;}
            }
            Console.WriteLine("250 games OK. Player wins "+wins+" draws "+draws);
            foreach(var kv in actions)Console.WriteLine(kv.Key+" "+kv.Value);
        }
    }
}
