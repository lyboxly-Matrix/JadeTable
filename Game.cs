using System;
using System.Linq;
using System.Collections.Generic;

namespace JadeTable
{
    public enum Phase { Play, Respond, Advance, Finished }
    public class Player
    {
        public List<int> Hand=new List<int>(), River=new List<int>();
        public List<int[]> Sets=new List<int[]>();
    }
    public class Move
    {
        public string Kind;
        public int[] Group;
        public Move(string kind,params int[] group) { Kind=kind;Group=group; }
    }
    public class Advice
    {
        public int Tile,Distance,LiveDistance,Live,Rank;
        public List<int> Waits=new List<int>();
        public List<int> LiveWaits=new List<int>();
        public List<int> Improving=new List<int>();
        public string WaitNames { get {return String.Join("、",Waits.Select(Rules.Name));} }
    }
    public class Game
    {
        public Player[] P={new Player(),new Player(),new Player(),new Player()};
        public Player Me {get{return P[0];}}
        public List<int> Wall=new List<int>();
        public List<Move> Choices=new List<Move>();
        public List<Advice> Tips=new List<Advice>();
        public int Turn,Last=-1,From=-1,Drawn=-1,Winner=-1;
        public bool Demo,SelfDraw;
        public Phase Stage;
        public string Status;
        public static string[] Names={"你","阿杰","荣叔","阿玲"};
        public static string[] Winds={"东","南","西","北"};
        public int Steps;
        // 每个分支都有独立的牌墙、手牌、操作及分析结果，撤回不会污染后面的分支。
        public Game Copy()
        {
            var copy=(Game)MemberwiseClone();
            copy.P=P.Select(p=>new Player{Hand=p.Hand.ToList(),River=p.River.ToList(),
                Sets=p.Sets.Select(s=>s.ToArray()).ToList()}).ToArray();
            copy.Wall=Wall.ToList();
            copy.Choices=Choices.Select(m=>new Move(m.Kind,m.Group.ToArray())).ToList();
            copy.Tips=Tips.Select(a=>new Advice{Tile=a.Tile,Distance=a.Distance,LiveDistance=a.LiveDistance,
                Live=a.Live,Rank=a.Rank,Waits=a.Waits.ToList(),LiveWaits=a.LiveWaits.ToList(),
                Improving=a.Improving.ToList()}).ToList();
            return copy;
        }
        public Game(bool demo,Random rng,int lesson=0)
        {
            Demo=demo;
            for(int i=0;i<136;i++) Wall.Add(i/4);
            for(int i=Wall.Count-1;i>0;i--)
            {
                int j=rng.Next(i+1),tmp=Wall[i];Wall[i]=Wall[j];Wall[j]=tmp;
            }
            if(demo)
            {
                var c=Course.All[lesson];
                Me.Hand.AddRange(c.Hand);
                foreach(int t in c.Hand.Concat(c.Wall))if(!Wall.Remove(t))throw new InvalidOperationException(c.Name);
                if(c.Source>0 && !Wall.Remove(c.Offer))throw new InvalidOperationException(c.Name);
                for(int p=1;p<4;p++) for(int i=0;i<13;i++) P[p].Hand.Add(Take());
                Wall.InsertRange(0,c.Wall);
                if(c.Source>0){Turn=c.Source;P[Turn].Hand.Add(c.Offer);Discard(c.Offer);return;}
                Drawn=c.Hand.Last();
            }
            else
            {
                foreach(var p in P) for(int i=0;i<13;i++) p.Hand.Add(Take());
                Me.Hand.Sort(); Drawn=Take();Me.Hand.Add(Drawn);
            }
            Status="轮到你出牌";
            Prepare();
        }
        int Take() { int t=Wall[0];Wall.RemoveAt(0);return t; }
        public List<int[]> Winning(int p)
        {
            return Rules.Split(P[p].Hand,P[p].Sets.Count);
        }
        public int[] Seen()
        {
            return Rules.Count(Me.Hand.Concat(P.SelectMany(x=>x.River)).Concat(P.SelectMany(x=>x.Sets).SelectMany(x=>x)));
        }
        public List<int> WaitsAfter(List<int> h)
        {
            return Rules.Waits(h,Me.Sets.Count).Where(n=>Me.Sets.Sum(s=>s.Count(x=>x==n))+h.Count(x=>x==n)<4).ToList();
        }
        public List<int> LiveWaitsAfter(List<int> h)
        {
            int[] seen=Seen();
            return WaitsAfter(h).Where(t=>seen[t]<4).ToList();
        }
        void Prepare()
        {
            Choices.Clear(); Tips.Clear();
            if(Turn!=0) return;
            Stage=Phase.Play;
            if(Drawn>=0 && Winning(0)!=null) Choices.Add(new Move("自摸"));
            if(Drawn>=0 && Wall.Count>0)
                foreach(int t in Me.Hand.Distinct())
                {
                    if(Me.Hand.Count(n=>n==t)==4) Choices.Add(new Move("暗杠",t,t,t,t));
                    if(Me.Sets.Any(s=>s.Length==3 && s.All(n=>n==t))) Choices.Add(new Move("补杠",t,t,t,t));
                }
            int[] seen=Seen(), counts=Rules.Count(Me.Hand);
            int[] grouped=Rules.Count(Me.Sets.SelectMany(s=>s));
            int[] legal=new int[34],possible=new int[34];
            for(int i=0;i<34;i++)
            {
                legal[i]=4-grouped[i];
                possible[i]=counts[i]+4-seen[i];
            }
            foreach(int t in Me.Hand.Distinct())
            {
                var a=new Advice{Tile=t,Rank=Rules.Value(counts,t)};
                counts[t]--;possible[t]--;
                long optimal,available;
                a.Distance=Rules.Completion(counts,Me.Sets.Count,legal,out optimal);
                a.LiveDistance=Rules.Completion(counts,Me.Sets.Count,possible,out available);
                counts[t]++;possible[t]++;
                for(int n=0;n<34;n++)
                {
                    if(a.Distance==0 && (optimal&(1L<<n))!=0)
                    {
                        a.Waits.Add(n);
                        if(seen[n]<4){a.LiveWaits.Add(n);a.Live+=4-seen[n];}
                    }
                    if(a.Distance>0 && (available&(1L<<n))!=0)
                    {
                        a.Improving.Add(n);a.Live+=4-seen[n];
                    }
                }
                Tips.Add(a);
            }
            // 明面上已经没有第四张时，优先保留还有机会补全的牌形。
            Tips=Tips.OrderBy(x=>x.LiveDistance).ThenByDescending(x=>x.Live)
                .ThenBy(x=>x.Distance).ThenBy(x=>x.Rank).ToList();
        }
        public void Play(int tile)
        {
            if(Stage!=Phase.Play || !Me.Hand.Contains(tile)) return;
            Discard(tile);
        }
        void Discard(int t)
        {
            var p=P[Turn];p.Hand.Remove(t); p.Hand.Sort();p.River.Add(t);
            Drawn=-1; Last=t; From=Turn; Steps++;
            Status=Names[Turn]+"打出"+Rules.Name(t);
            Stage=Phase.Advance;Choices.Clear();Tips.Clear();
            if(Demo && From==0)return;
            bool anotherWinner=false;
            for(int k=1;k<4;k++)
            {
                int s=(Turn+k)%4;
                if(Demo && s!=0)continue;
                if(Rules.Split(P[s].Hand.Concat(new[]{t}),P[s].Sets.Count)==null) continue;
                if(s==0) {Choices.Add(new Move("胡"));continue;}
                if(Choices.Count==0)return; // 先到的电脑玩家已取得唯一的胡牌权。
                anotherWinner=true;
                break;
            }
            // 牌墙摸完后仍可胡最后的弃牌，但不能再吃、碰、杠或补摸。
            if(From==0)return;
            if(Wall.Count==0 || anotherWinner)
            {
                if(Choices.Count>0)Stage=Phase.Respond;
                return;
            }
            int count=Me.Hand.Count(x=>x==t);
            if(count>=2) Choices.Add(new Move("碰",t,t,t));
            if(count==3 && Wall.Count>0) Choices.Add(new Move("杠",t,t,t,t));
            if(From==3 && (Demo || (!BotWillClaim(1) && !BotWillClaim(2))))
                foreach(int[] c in Rules.Chows(Me.Hand,t)) Choices.Add(new Move("吃",c));
            if(Choices.Count>0) Stage=Phase.Respond;
        }
        public void Choose(Move m)
        {
            if(m==null && Stage==Phase.Respond) {Choices.Clear();Stage=Phase.Advance;return;}
            if(m==null || !Choices.Contains(m))return;
            if(Stage==Phase.Play)
            {
                if(m.Kind=="自摸"){Finish(0,true);return;}
                if(m.Kind=="补杠") Me.Sets.RemoveAll(s=>s.Length==3 && s.All(t=>t==m.Group[0]));
                Me.Hand.RemoveAll(t=>t==m.Group[0]);Me.Sets.Add(m.Group);
                Draw(0,"补摸");return;
            }
            if(Stage==Phase.Respond)
            {
                Choices.Clear();
                if(m.Kind=="胡") {Finish(0,false);return;}
                Resolve(m);
            }
        }
        void Finish(int winner,bool self)
        {
            if(!self && winner>=0)
            {
                P[From].River.RemoveAt(P[From].River.Count-1);
                P[winner].Hand.Add(Last);
            }
            Stage=Phase.Finished;Winner=winner;SelfDraw=self;Choices.Clear();Tips.Clear();
            Status=winner<0?"流局":Names[winner]+(self?"自摸":"胡牌");
        }
        void Draw(int who,string action)
        {
            if(Wall.Count==0) {Finish(-1,false);return;}
            Turn=who; Drawn=Take(); var p=P[Turn];p.Hand.Sort();p.Hand.Add(Drawn);
            Status=who==0?"你"+(action=="补摸"?"补摸":"摸到")+Rules.Name(Drawn):Names[Turn]+action;
            if(who==0) Prepare();
            else
            {
                if(!Demo && Winning(who)!=null) {Finish(who,true);return;}
                BotDiscard(action);
            }
        }
        void BotDiscard(string act)
        {
            var p=P[Turn];
            int[] counts=Rules.Count(p.Hand);
            int t=Demo ? Drawn :
                p.Hand.Distinct().OrderBy(x=>Rules.Distance(Without(p.Hand,x),p.Sets.Count)).ThenBy(x=>Rules.Value(counts,x)).First();
            int who=Turn; Discard(t);
            if(act!="摸牌") Status=Names[who]+act+"，打出"+Rules.Name(t);
        }
        static List<int> Without(List<int> h,int t) {var a=h.ToList();a.Remove(t);return a;}
        public void Advance()
        {
            if(Stage!=Phase.Advance)return;
            Resolve(null);
        }
        void Resolve(Move selection)
        {
            if(Demo && selection!=null){Claim(0,selection);return;}
            if(!Demo)
            {
                for(int k=1;k<4;k++)
                {
                    int s=(From+k)%4;
                    if(s!=0 && Rules.Split(P[s].Hand.Concat(new[]{Last}),P[s].Sets.Count)!=null) { Finish(s,false);return; }
                }
                if(Wall.Count>0)
                {
                    for(int k=1;k<4;k++)
                    {
                        int s=(From+k)%4;
                        if(s==0)
                        {
                            if(selection!=null && selection.Kind!="吃") {Claim(s,selection);return;}
                            continue;
                        }
                        if(BotWillClaim(s))
                        {
                            Claim(s,P[s].Hand.Count(x=>x==Last)==3 ?
                                new Move("杠",Last,Last,Last,Last) : new Move("碰",Last,Last,Last));
                            return;
                        }
                    }
                    int next=(From+1)%4;
                    if(selection!=null) {Claim(0,selection);return;}
                    if(next!=0)
                        foreach(int[] g in Rules.Chows(P[next].Hand,Last))
                            if(Improves(next,g)) {Claim(next,new Move("吃",g));return;}
                }
            }
            Draw((From+1)%4,"摸牌");
        }
        bool BotWillClaim(int seat)
        {
            int n=P[seat].Hand.Count(t=>t==Last);
            return n==3 || (n==2 && Improves(seat,new[]{Last,Last,Last}));
        }
        bool Improves(int seat,int[] g)
        {
            var p=P[seat]; var h=new List<int>(p.Hand){Last};
            foreach(int t in g)h.Remove(t);
            return Rules.Distance(h,p.Sets.Count+1)<Rules.Distance(p.Hand,p.Sets.Count);
        }
        void Claim(int who,Move m)
        {
            var p=P[who];
            P[From].River.RemoveAt(P[From].River.Count-1);
            p.Hand.Add(Last);
            foreach(int t in m.Group)p.Hand.Remove(t);
            p.Sets.Add(m.Group);
            Last=-1;Turn=who;Drawn=-1;
            Status=Names[who]+m.Kind+"牌，请出牌";
            if(m.Kind=="杠") { Draw(who,"杠后补摸");return; }
            if(who==0) {Prepare();return;}
            BotDiscard(m.Kind+"牌");
        }
    }
}
