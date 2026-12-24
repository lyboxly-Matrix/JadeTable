using System;
using System.Linq;
namespace JadeTable
{
    public partial class Table
    {
        int tilePattern;
        // 每个入口都跳到一题已经讲过对应牌型的练习。
        static readonly int[] relatedWord={0,32,32,33,38,38,32,35,35,15,20,36,4,27,24,26,28,40,42,44,45,45,46,48,48,49,50,51,63,52,54,39};
        static readonly int[] relatedTile={1,4,5,2,2,2,3,7,3,8,8,14,9,9,9,10,10,10,11,11,11,12,12,12,13,13,13,16,17,17,17,18,18,19};
        void DictionaryHeader(bool terms)
        {
            Shade(75,55,1290,790);
            Text("随身麻将词典",114,83,440,65,41,Ink,true,true,true);
            Button("34 种牌",660,86,174,56,()=>Open("atlas"),!terms);
            Button("常用术语",852,86,184,56,()=>Open("terms"),terms);
            Button(dictionaryOrigin=="lesson"?"返回练习":"返回牌桌",1126,86,182,56,Back);
        }
        void Atlas()
        {
            DictionaryHeader(false);
            Text("点一张听牌名，再选右边的组合，看看它能和谁搭配。",119,178,760,50,24,Rust,true,false,true);
            for(int i=0;i<34;i++)
            {
                int n=i,x=189+(i%9)*72,y=251+(i/9)*131;
                if(i%9==0)Text(new[]{"万","筒","条","字"}[i/9],108,y+15,70,53,30,Rust,true);
                Tile(n,x,y,64,n==tileInfo);
                Text(Rules.Name(n),x,y+86,65,34,19,Ink,true);
                Hit(x-2,y-2,70,124,()=>{tileInfo=n;tilePattern=0;Sound.Play("v"+n);Render();});
            }
            int t=tileInfo;string name=Rules.Name(t);
            Frame(865,186,444,603);
            Tile(t,1047,202,79,true,true);
            Hit(1043,202,88,108,()=>Sound.Play("v"+t),"再听一次");
            Text(name,891,316,394,51,34,Gold,true);
            string kind=t<9?"万子，看「萬」上面的数字":t<18?"筒子，数圆圈":t<27?"条子，数竹条":t<31?"风牌，属于字牌":"三元牌，属于字牌";
            string extra=t==18?"一条例外，认准这只小鸟。":t==33?"空框就是白板，不能代替别的牌。":t==32?"绿色的發是繁体字，不是万能牌。":
                         t==31?"红中可以配对、碰或杠。":t>=27?"东南西北不能当连续数字用。":t==9?"一个大花圈，里面的装饰不算。":"这张牌的数字是 "+(t%9+1)+"。";
            Text(kind,890,368,394,37,22,White,true);
            Text(extra,890,408,394,39,20,White);
            string[] labels={"顺子","对子","刻子","杠"};
            int pattern=t>=27 && tilePattern==0?2:tilePattern;
            for(int i=0;i<4;i++)
            {
                int n=i,x=886+102*i;
                bool enabled=t<27 || i!=0;
                Box(x,458,96,46,n==pattern?Gold:Dark,enabled?Line:"#6A6051",1.3);
                Text(labels[i],x,458,96,46,21,n==pattern?Ink:enabled?White:"#A89985",true);
                if(enabled)Hit(x,458,96,46,()=>{tilePattern=n;Sound.Play("click");Render();});
            }
            int start=t>=27?t:Math.Max(t-t%9,Math.Min(t-1,t-t%9+6));
            int count=pattern==0?3:pattern+1;
            for(int i=0;i<count;i++)
            {
                int v=pattern==0?start+i:t;double x=1087+67*(i-count*.5);
                Tile(v,x,521,66,pattern==0?v==t:i==0);
                Hit(x,521,66,86,()=>Sound.Play("v"+v),Rules.Name(v));
            }
            string[] helpText={"同花色的三个连号，算一组。","再找一张相同的，配成一对作将牌。","三张完全相同，算一组。","四张相同，杠后补摸一张。"};
            Text(helpText[pattern],884,621,405,41,21,White,true);
            int question=pattern==1?27:pattern==2?(t>=27?21:26):pattern==3?44:relatedTile[t];
            if(tilePattern==0 && t>=27)question=relatedTile[t];
            if(dictionaryOrigin=="lesson")Button("返回本题",970,693,234,61,Back,true,22);
            else Button("练一道  ·  "+chapters[question/8],938,693,296,61,()=>PracticeExample(question),true,22);
            Text(t>=27?"字牌没有数字，不能排顺子。你可以点「对子」「刻子」或「杠」。":
                "每种牌都有四张。数字牌能排顺子，也能找相同的牌配对、碰或杠。",120,766,713,39,20,Ink,false,false,true);
        }
        static readonly string[][] words=(@"手牌|你自己拿着、还没打出的牌。|屏幕下方能点选的，就是手牌。|0 1 4 10 11 31
牌墙|还没被任何人摸走的那堆牌。|桌面上的余牌数就是还能摸的数量。|-1 -1 -1 -1 -1 -1
摸牌|从牌墙拿一张，游戏自动帮你拿。|刚摸到的牌在手牌最右边，中间留一条缝。|1 2 3
出牌|把自己手中的一张放到桌上。|点一次选中，再点一次才打出。|30
弃牌|任何一家已经打出的牌。|别人刚打出的那张会亮起。|3 14 29
牌河|桌面摆放各家弃牌的区域。|能看到别人已经打过哪些牌。|31 29 5 17
庄家|开局先拿十四张、先出牌的人。|这款入门游戏固定由你坐东先打。|27
上家|按正常顺序，在你之前行动的人。|左边的阿玲是上家，你只能吃她的牌。|30
下家|按正常顺序，在你之后行动的人。|右边的阿杰是下家，对面是对家荣叔。|28
花色|数字牌的类别，有万、筒、条三种。|三万和三筒数字相同，花色却不同。|2 11 20
字牌|东南西北、中发白这七种。|只能和相同的字配合，不可以连号。|27 28 29 30 31 32 33
孤张|一张暂时找不到同伴的牌。|手里只一张北风，没有第二张和它配对。|30
对子|两张完全一样的牌。|比如两张三筒。可以留着，也可以再找第三张。|11 11
将牌|赢牌需要留下的一对，也叫雀头。|四组牌之外，再加这两张一样的红中。|31 31
顺子|同一种花色的三个连续数字。|一二三条能连起来，小鸟就是一条。|18 19 20
刻子|三张完全相同的牌。|三张发财就是一组，字牌也可以这样用。|32 32 32
搭子|差一张就能组成一组的两张牌。|四五万配三万或六万，都能连成一组。|3 4
吃|用上家的弃牌和自己的两张凑顺子。|手里二三万，上家打一万，可吃。吃完出一张。|0 1 2
碰|接任何一家打出的牌，凑成三张相同。|你有两张东风，别人打东风，可碰。碰完出一张。|27 27 27
明杠|已有三张相同，再接别人打出的第四张。|四张算一组，系统会再给你一张。|13 13 13 13
暗杠|自己手里集齐四张相同的牌。|点杠牌，选择暗杠，之后会补摸一张。|19 19 19 19
补杠|先碰过，后来又自己摸到第四张。|把第四张补进原来亮出的刻子中。|31 31 31 31
过|放弃当前这一次接别人牌的机会。|例如想留住唯一的一对，可以不碰。|33 33
听牌|再得到某一张牌就能赢。|假设其他牌都齐了，五六万等四万或七万。|4 5
两面听|连续的两张牌，前后两端都能补。|五六条能接四条，也能接七条。|22 23
边张|靠近一或九，只能往一边连。|一二筒只能补三筒，不能接九筒。|9 10
嵌张|两张牌隔一个数，缺正中间那张。|三万和五万只能靠四万连起来。|2 4
单钓|四组都齐了，单等一张来配对。|只剩一张白板，再来一张就赢。|33
胡牌|先凑齐四组和一对，就赢了。|四个顺子加一对红中，就是一手胡牌。|0 1 2 3 4 5 10 11 12 24 25 26 31 31
自摸|自己摸到最后一张需要的牌，赢了。|实战里你加三十分，另外三人各扣十分。|3 4 5
点炮|你打出的牌让别家直接赢了。|你扣三十分，赢家加三十分，另两人不扣。|6
流局|没人赢，牌墙已经摸完。这是平局。|本局不加不扣，可以直接开始新一局。|-1").Split(new[]{'\r','\n'},StringSplitOptions.RemoveEmptyEntries).Select(r=>r.Split('|')).ToArray();
        void Glossary()
        {
            DictionaryHeader(true);
            Text("选一个词看示例。点右边的牌，还能听牌名。",119,176,1123,46,23,Rust,true,false,true);
            for(int i=0;i<words.Length;i++)
            {
                int n=i,x=118+(i%4)*156,y=249+(i/4)*68;
                Box(x,y,143,54,n==word?Green:"#EDD0A3",Ink,2);
                Text(words[n][0],x,y,143,54,23,n==word?White:Ink,true);
                Hit(x,y,143,54,()=>{word=n;Sound.Play("click");Render();});
            }
            var w=words[word];
            Frame(770,249,535,531);
            Text(w[0],801,293,473,79,43,Gold,true,true);
            Text(w[1],791,394,493,58,25,White,true);
            int[] row=w[3].Split(' ').Select(Int32.Parse).ToArray();
            for(int j=0;j<row.Length;j++)
            {
                int t=row[j];
                double size=65,x=1037+(j-row.Length*.5)*size,y=489;
                if(row.Length==14)
                {
                    // 两行分开摆，读者能数清四组三张和一对将牌。
                    size=45;x=(j<6?895:845)+(j<6?j:j-6)*size+13*((j<6?j:j-6)/3);y=j<6?466:531;
                }
                Tile(t,x,y,size-1);
                if(t>=0)Hit(x,y,size,size*1.325,()=>Sound.Play("v"+t),Rules.Name(t));
            }
            Text(w[2],796,598,483,74,22,Paper);
            if(dictionaryOrigin=="lesson")Button("返回本题",915,690,249,61,Back,true,22);
            else Button("练一道  ·  "+chapters[relatedWord[word]/8],885,690,309,61,()=>PracticeExample(relatedWord[word]),true,22);
        }
    }
}
