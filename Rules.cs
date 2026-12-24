using System;
using System.Collections.Generic;
using System.Linq;

namespace JadeTable
{
    // 0..8 万, 9..17 筒, 18..26 条, 27..33 东南西北中发白
    public static class Rules
    {
        public const string Numbers = "一二三四五六七八九";
        public static string Name(int t)
        {
            if (t < 0) return "";
            return t < 27 ? Numbers[t%9].ToString() + "万筒条"[t/9] :
                new[]{"东风","南风","西风","北风","红中","发财","白板"}[t-27];
        }
        public static int[] Count(IEnumerable<int> tiles)
        {
            int[] a = new int[34];
            foreach(int t in tiles) a[t]++;
            return a;
        }
        public static List<int[]> Split(IEnumerable<int> tiles,int open)
        {
            int[] a=Count(tiles);
            if(a.Sum()!=14-3*open || a.Any(n=>n>4)) return null;
            var groups=new List<int[]>();
            for(int i=0;i<34;i++) if(a[i]>=2)
            {
                a[i]-=2;
                if(MakeSets(a,groups))
                {
                    groups.Reverse();
                    groups.Add(new[]{i,i});
                    return groups;
                }
                a[i]+=2;
            }
            return null;
        }
        static bool MakeSets(int[] a,List<int[]> groups)
        {
            int i=0;
            while(i<34 && a[i]==0) i++;
            if(i==34) return true;
            if(a[i]>=3)
            {
                a[i]-=3;
                if(MakeSets(a,groups)) { groups.Add(new[]{i,i,i}); return true; }
                a[i]+=3;
            }
            if(i<27 && i%9<=6 && a[i+1]>0 && a[i+2]>0)
            {
                a[i]--; a[i+1]--; a[i+2]--;
                if(MakeSets(a,groups)) { groups.Add(new[]{i,i+1,i+2}); return true; }
                a[i]++; a[i+1]++; a[i+2]++;
            }
            return false;
        }
        // 在所有合法的四组一对中，求与当前手牌相差最少的张数。
        // 同时记录最优组合缺少的每一种牌，避免把同一张牌重复计入两组。
        public static int Distance(IEnumerable<int> tiles,int open)
        {
            long ignored;
            return Completion(Count(tiles),open,null,out ignored);
        }
        [ThreadStatic] static Solver current;
        internal static int Completion(int[] counts,int open,int[] caps,out long useful)
        {
            if(current==null)current=new Solver();
            return current.Evaluate(counts,open,caps,out useful);
        }
        sealed class Solver
        {
            struct Entry
            {
                public int Stamp,Missing;
                public long Mask;
            }
            readonly Entry[] cache=new Entry[34*5*2*5*5];
            const int Impossible=64;
            int[] hand,limit;
            int stamp;
            public int Evaluate(int[] counts,int open,int[] caps,out long useful)
            {
                if(stamp==Int32.MaxValue){Array.Clear(cache,0,cache.Length);stamp=0;}
                stamp++; hand=counts;limit=caps;
                var entry=Visit(0,4-open,1,0,0);
                useful=entry.Mask;
                return entry.Missing==Impossible?9:entry.Missing-1;
            }
            // due、later 是前面已经开始的顺子在当前牌和下一张牌上需要的数量。
            Entry Visit(int i,int sets,int eye,int due,int later)
            {
                if(sets+eye+due==0)return new Entry();
                if(i==34)return new Entry{Missing=Impossible};
                int k=(((i*5+sets)*2+eye)*5+due)*5+later;
                if(cache[k].Stamp==stamp)return cache[k];
                int cap=limit==null?4:limit[i];
                int best=Impossible;
                long mask=0;
                for(int pair=0;pair<=eye;pair++)
                for(int triple=0;triple<=(sets>0?1:0);triple++)
                {
                    int need=due+pair*2+triple*3;
                    int maxRuns=(i<27 && i%9<=6)?Math.Min(sets-triple,cap-need):0;
                    for(int runs=0;runs<=maxRuns && need+runs<=cap;runs++)
                    {
                        int extra=Math.Max(0,need+runs-hand[i]);
                        if(extra>best)break;
                        Entry next=Visit(i+1,sets-triple-runs,eye-pair,later+runs,runs);
                        int cost=extra+next.Missing;
                        if(cost>best || cost>=Impossible)continue;
                        if(cost<best){best=cost;mask=0;}
                        mask|=next.Mask;
                        if(extra>0)mask|=1L<<i;
                    }
                }
                return cache[k]=new Entry{Stamp=stamp,Missing=best,Mask=mask};
            }
        }
        public static List<int> Waits(IEnumerable<int> tiles,int open)
        {
            var h=tiles.ToList();
            var waits=new List<int>();
            for(int t=0;t<34;t++)
            {
                h.Add(t);
                if(Split(h,open)!=null) waits.Add(t);
                h.RemoveAt(h.Count-1);
            }
            return waits;
        }
        public static IEnumerable<int[]> Chows(List<int> hand,int tile)
        {
            if(tile>=27) yield break;
            for(int start=tile-2;start<=tile;start++)
                if(start>=0 && start/9==tile/9 && start%9<=6)
                {
                    int[] s={start,start+1,start+2};
                    if(s.All(t=>t==tile || hand.Contains(t))) yield return s;
                }
        }
        public static int Value(int[] counts,int t)
        {
            int v=counts[t]>1?40:0;
            if(t>=27) return v;
            for(int d=-2;d<=2;d++)
                if(d!=0 && t%9+d>=0 && t%9+d<=8 && counts[t+d]>0) v+=Math.Abs(d)==1?12:6;
            return v+1+Math.Min(t%9,8-t%9);
        }
    }
}
