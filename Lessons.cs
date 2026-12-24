using System;
using System.Linq;
namespace JadeTable
{
    public partial class Table
    {
        int reviewOrigin=-1,originalPick=-1,attempts;
        bool showNames=true;
        int StudyBookmark{get{return reviewOrigin>=0?reviewOrigin:lesson;}}
        int FindMissed(int after)
        {
            for(int i=1;i<=Q.Length;i++)
            {
                int n=(after+i)%Q.Length;
                if(mistakes[n])return n;
            }
            return -1;
        }
        void ShowReview()
        {
            if(reviewOrigin>=0){LeaveReview();return;}
            reviewOrigin=lesson;originalPick=answer;
            Sound.StopVoice();
            int n=FindMissed(-1);
            if(n>=0)GoQuestion(n);
            else {answer=-1;Render();}
        }
        void LeaveReview()
        {
            if(reviewOrigin<0)return;
            lesson=reviewOrigin;reviewOrigin=-1;answer=originalPick;
            attempts=answer<0?0:1;showNames=true;
            Sound.StopVoice();SaveState();Render();
        }
        void RepeatNext()
        {
            int n=FindMissed(lesson);
            if(n<0)LeaveReview();else GoQuestion(n);
        }
        void PracticeExample(int n)
        {
            dictionaryOrigin="";
            reviewOrigin=-1;modal="lesson";GoQuestion(n);
        }
        void QuizAudio()
        {
            if(lesson%8==0)Sound.Say("c"+lesson/8,0,0,lesson==56?"t12":null);
            else if(lesson==3*8+1)Sound.Play("t7");
            else if(lesson==42)Sound.Play("t9");
            else if(lesson==41)Sound.Play("t10");
            else if(lesson==44)Sound.Play("t13");
            else if(lesson==63)Sound.Play("t14");
        }
        void GoQuestion(int index)
        {
            if(index>=Q.Length){Open("levels");return;}
            lesson=Math.Max(0,index);answer=-1;attempts=0;
            showNames=reviewOrigin<0 || lesson>=24;
            Sound.StopVoice();if(reviewOrigin<0)QuizAudio();
            SaveState();Render();
        }
        void Answer(int pick)
        {
            answer=pick;bool ok=answer==Q[lesson].Right;
            Sound.StopVoice();Sound.Play(ok?"yes":"no");
            if(ok)
            {
                learned[lesson]=true;showNames=true;
                if(reviewOrigin>=0)
                {
                    mistakes[lesson]=false;
                    if(lesson==reviewOrigin)originalPick=answer;
                }
                Sound.Play("t5",220);
            }
            else
            {
                mistakes[lesson]=true;attempts++;
                Sound.Play("t6",140);
            }
            SaveState();
            Render();
        }
        void ShowChapter(int n)
        {
            if(reviewOrigin>=0)
            {
                for(int k=0;k<8;k++)if(mistakes[8*n+k]){GoQuestion(8*n+k);return;}
                return;
            }
            GoQuestion(n*8);
        }
        void Lesson()
        {
            int chapter=lesson/8;
            var q=Q[lesson];bool ok=answer==q.Right;
            bool again=reviewOrigin>=0;
            int pending=mistakes.Count(b=>b);
            Shade(68,30,1304,840);
            Text(again?"错题重练":"从零学起",114,53,224,59,39,Ink,true,true,true);
            Text(again?"还剩 "+pending+" 题":"已学 "+learned.Count(v=>v)+" / 64",343,62,164,49,22,Rust,true,false,true);
            Button(again?"回到原题":"错题本  "+pending,527,55,188,55,ShowReview,!again && pending>0,21);
            Button("听本章讲解",735,55,179,55,()=>Sound.Play("c"+chapter),false,21);
            Button("看图查词",933,55,176,55,()=>{dictionaryOrigin="lesson";tileInfo=q.Examples[0];tilePattern=0;Open("atlas");},false,21);
            Button("返回牌桌",1125,55,193,55,()=>{if(again)LeaveReview();Open("");},false,22);
            if(again && pending==0 && !ok)
            {
                Frame(214,198,1012,438);
                Pic(coach,653,239,134,134);
                Text("没有待复习的题目",252,395,940,65,35,Gold,true);
                Text("答错的题会自动收在这里。回头再做对一次，就从错题本里移走。",255,475,930,56,24,White);
                Button("继续原来的练习",562,687,316,68,LeaveReview,true);
                return;
            }
            for(int i=0;i<8;i++)
            {
                int n=i,x=114+i*152;
                int count=mistakes.Skip(n*8).Take(8).Count(b=>b);
                bool enabled=!again || count>0;
                Box(x,133,145,54,i==chapter?Lacquer:enabled?"F9DDAE|DCB888":"#EACBA5",enabled||i==chapter?"#644226":"#B49776",1.5,8);
                Text(again?chapters[n]+" "+count:(n+1)+" "+chapters[n],x+4,133,137,54,21,i==chapter?Gold:enabled?Ink:"#89694B",true);
                if(enabled)Hit(x,133,145,54,()=>ShowChapter(n));
            }
            Text("第 "+(chapter+1)+" 章  /  第 "+(lesson%8+1)+" 题",118,201,248,49,23,Rust,true,false,true);
            Button(showNames?"遮住牌名":"显示牌名",365,202,144,45,()=>{showNames=!showNames;Render();},false,18);
            Text(again?"红点题可重练":"红点代表错题",526,201,210,49,18,Rust,true);
            for(int i=0;i<8;i++)
            {
                int n=chapter*8+i,x=770+i*69;
                bool dark=again?mistakes[n]:learned[n],enabled=!again || mistakes[n];
                Box(x,205,58,40,n==lesson?"AE5734|71301E":dark?Lacquer:"F8DCAE|D2A97A",enabled?"#644226":"#B49776",1,7);
                Text((i+1).ToString(),x,205,58,40,21,n==lesson||dark?White:enabled?Ink:"#89694B",true);
                if(mistakes[n])Box(x+46,201,13,13,"#AF3527",White,1.5,7);
                if(enabled)Hit(x,205,58,40,()=>GoQuestion(n));
            }
            Text(q.Intro,125,262,1190,49,26,Ink,true);
            Frame(118,326,1204,166);
            // 先尝试自己找组合，答对后再给已经配好的组留出空隙。
            int[] spaces=ok?q.GroupBreaks:new int[0];
            int step=Math.Min(86,(1140-17*spaces.Length)/q.Examples.Length);
            for(int i=0;i<q.Examples.Length;i++)
            {
                int t=q.Examples[i];double x=720+step*(i-q.Examples.Length*.5)+17*(spaces.Count(v=>v<=i)-spaces.Length*.5);
                Tile(t,x,338,step-1,ok&&q.Highlight.Contains(i));
                Text(showNames?Rules.Name(t):"？",x,451,step,34,19,White,true);
                Hit(x,338,step,141,()=>Sound.Play("v"+t),"点牌听读音");
            }
            Text(q.Prompt,118,500,1204,53,29,Rust,true);
            for(int i=0;i<3;i++)
            {
                int idx=i,x=122+i*404;
                bool chosen=i==answer;
                Depth(x,564,387,67,12,3);
                Box(x,564,387,67,chosen?(ok?Lacquer:"AB553B|7B392A"):"FFF4D9|F8DEB6|E8BD83","#683D23",2,12);
                Box(x+5,569,377,57,"Transparent",chosen?Line:"#B48551",1,8);
                Text(q.Options[i],x+12,564,363,67,25,chosen?White:Ink,true);
                if(!ok)Hit(x,564,387,67,()=>Answer(idx));
            }
            Frame(117,655,1204,105);
            Box(127,664,86,86,Brass,Ink,1.5,43);
            var teacher=Pic(coach,130,667,80,80);
            teacher.Clip=new System.Windows.Media.EllipseGeometry(new System.Windows.Point(40,40),40,40);
            Hit(129,666,82,82,()=>Sound.RepeatVoice(),"重听上次语音");
            string label=answer<0?(again?"这次自己试试看":"师傅提示"):
                ok?(again?(pending==0?"都答对了！错题本清空了。":"答对了！已从错题本移出。"):mistakes[lesson]?"答对了！这题留在错题本里，过一会儿再巩固。":"答对了！"):
                attempts==1?"你选了「"+q.Options[answer]+"」。换个角度想想，咱们再试一次。":"答案是「"+q.Options[q.Right]+"」。看完下面的理由，再选一次。";
            Text(label,233,665,1058,39,22,Gold,true,false,true);
            string note=answer<0?(again?"答对就会移出错题本。忘记了可以点牌听读音，或点「看图查词」。":
                "点牌听读音。想自己认牌时，可以点「遮住牌名」。选好答案后再看讲解。"):(!ok&&attempts==1?q.Hint:q.Why);
            Text(note,233,707,1058,38,22,White,false,false,true);
            if(again)
            {
                if(!ok && pending>1)Button("先换一题",119,781,183,58,RepeatNext,false,22);
                Text(pending==0?"这一轮复习完成。点右边的按钮接着学。":"不着急，想好了再作答。",335,781,707,58,20,Rust);
                if(ok)Button(pending==0?"返回原题":"下一道错题",1080,781,236,58,RepeatNext,true,23);
                return;
            }
            if(lesson>0)Button("上一题",119,781,183,58,()=>GoQuestion(lesson-1),false,22);
            Text("看完再点，页面不会自动跳转",353,781,665,58,20,Rust);
            if(ok || (answer<0 && learned[lesson])) Button(lesson==63?"去跟打闯关":lesson%8==7?"进入下一章":"下一题",1080,781,236,58,()=>GoQuestion(lesson+1),true,23);
        }
        void RulesPanel()
        {
            Shade(158,55,1124,790);
            Text("新手图解  ·  十三张麻将",204,77,790,68,42,Ink,true,true,true);
            Button("返回牌桌",1060,85,176,56,()=>Open(""),false,23);
            Text("你坐东位，先打出一张。之后每轮自动摸一张，再打出一张。",206,161,1030,46,26,Ink,true,false,true);
            Text("目标是凑成四组牌和一对将牌。顺子、刻子、杠都算一组。",206,211,1030,42,25,Rust,true,false,true);
            string[] headings={"顺子","刻子","杠","将牌"};
            string[] lines={"同花色的三个连号","三张完全相同的牌","四张相同，补摸一张","两张相同的牌"};
            int[][] sample={new[]{0,1,2},new[]{13,13,13},new[]{22,22,22,22},new[]{32,32}};
            for(int i=0;i<4;i++)
            {
                int cx=332+i*258;
                Box(cx-122,272,244,183,Green,Ink,3);
                Text(headings[i],cx-110,284,220,40,28,Gold,true,true);
                for(int j=0;j<sample[i].Length;j++)Tile(sample[i][j],cx+52*(j-sample[i].Length*.5),331,52);
                Text(lines[i],cx-113,404,226,40,21,White);
            }
            string[] text={
                "认牌　万、筒、条各有一到九。一条画成小鸟，白板画成空框。",
                "字牌　东南西北、中发白只能凑相同的牌，不能组成顺子。",
                "吃碰　只能吃左边阿玲的牌。谁打的牌都可以碰。吃碰后直接出一张。",
                "听牌　只差一张就能胡。自己摸到叫自摸，别人打出时点「胡」。",
                "顺序　胡优先，其次是碰或杠，最后是吃。同级按出牌后的座次优先。"
            };
            for(int i=0;i<text.Length;i++)Text(text[i],211,471+43*i,1014,41,23,Ink,false,false,true);
            Text("入门规则用 136 张牌，不含花牌、七对和特殊胡法，不计番。",210,690,1020,44,21,Rust,true,false,true);
            Button("从零学起",211,752,243,57,()=>Open("lesson"),true,23);
            Text("回车出牌    空格继续    M 静音    H 提示    Esc 返回",489,752,742,57,21,Ink);
        }
    }
}
