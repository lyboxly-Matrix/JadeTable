using System;
using System.Linq;
namespace JadeTable
{
    // 每关给出初始牌、牌墙开头和学习步骤。吃碰杠与胡牌均由同一套规则判定。
    public sealed class Course
    {
        public readonly string Name,Goal;
        public readonly int[] Hand,Wall;
        public readonly string[] Actions;
        public readonly int Source,Offer;
        Course(string name,string goal,string hand,string wall,string plan,int source=0,int offer=-1)
        {
            Name=name;Goal=goal;Hand=Read(hand);Wall=Read(wall);Actions=plan.Split(' ');Source=source;Offer=offer;
        }
        static int[] Read(string s){return s.Split(new[]{' '},StringSplitOptions.RemoveEmptyEntries).Select(int.Parse).ToArray();}
        public static string Key(Move m)
        {
            return m==null?"过":m.Kind=="吃"?"吃"+m.Group[0]:m.Kind;
        }
        public static readonly Course[] All={
            new Course("第一次出牌","把落单的北风打掉，学会自己摸牌赢。","0 1 2 4 5 10 11 12 24 25 26 31 31 30","27 28 29 3","30 自摸"),
            new Course("数圆圈","留下有一个和两个圆圈的牌，等三筒。","0 1 2 5 6 7 9 10 18 19 20 33 33 29","27 28 30 11","29 自摸"),
            new Course("小鸟是一条","小鸟和三条中间缺二条，别打掉小鸟。","1 2 3 9 10 11 18 20 23 24 25 32 32 27","28 29 30 19","27 自摸"),
            new Course("字牌找伙伴","两个东风能成一对，保留它们，打掉南风。","0 1 2 10 11 12 13 14 24 25 26 27 27 28","30 29 31 15","28 自摸"),
            new Course("给白板找一对","四组已经齐了。留下空框白板，等另一张。","0 1 2 3 4 5 9 10 11 21 22 23 33 30","27 28 29 33","30 自摸"),
            new Course("第一次吃牌","阿玲是上家。用一万、二万接她的三万。","0 1 4 5 10 11 12 24 25 26 31 31 30","27 28 29 3","吃0 30 自摸",3,2),
            new Course("三种吃法","选一二三万，留下四万、五万，等两头。","0 1 3 4 12 13 14 21 22 23 33 33 29","27 28 30 5","吃0 29 自摸",3,2),
            new Course("碰出红中","两张红中加别人打的一张，能凑成三张相同。","0 1 2 9 10 11 21 22 27 27 31 31 30","28 29 32 23","碰 30 自摸",1,31),
            new Course("学会说过","你已有一二三万，别拆它。点过，等自己摸。","0 1 2 4 5 10 11 12 24 25 26 31 31","6","过 自摸",3,0),
            new Course("明杠再补摸","三张发财加别人打的第四张，选杠，自动补一张。","0 1 2 4 5 9 10 11 27 27 32 32 32","30 28 29 31 3","杠 30 自摸",2,32),
            new Course("自己凑四张","四张红中都在手里。点杠牌，再选暗杠。","0 1 2 4 5 9 10 11 28 28 31 31 31 31","30 27 29 32 3","暗杠 30 自摸"),
            new Course("碰后再补杠","先碰发财。以后自己摸到第四张，还能再杠。","0 1 2 4 5 9 10 11 27 27 32 32 30","28 29 31 32 3","碰 30 补杠 自摸",1,32),
            new Course("接别人的牌赢","留下五万、六万。别人打七万时，点胡就赢。","0 1 2 4 5 10 11 12 24 25 26 31 31 30","27 6","30 胡"),
            new Course("别急着碰","两张白板是你的一对。放过第三张，等四条。","0 1 2 9 10 11 14 15 16 20 22 33 33","27 28 21","过 自摸",1,33),
            new Course("先吃再碰","先吃三万，再碰东风。保留五条和六条。","0 1 10 11 12 22 23 27 27 31 31 29 30","27 28 32 33 24","吃0 30 碰 29 自摸",3,2),
            new Course("毕业实战","先打落单北风，再吃上家的三万，碰东风，等四条。","0 1 10 11 12 20 22 27 27 31 31 28 29 30","33 32 2 27 33 21","30 吃0 29 碰 28 胡")
        };
    }

    public static class Score
    {
        public static int[] Points(int winner,int from,bool self)
        {
            var a=new int[4];
            if(winner>=0)
            {
                a[winner]=30;
                if(self){for(int i=0;i<4;i++)if(i!=winner)a[i]=-10;}
                else a[from]=-30;
            }
            return a;
        }
        public static string Label(int n){return (n>0?"+":"")+n+" 分";}
    }
}
