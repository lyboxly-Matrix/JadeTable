using System;
using System.Collections.Generic;
using System.Linq;

namespace JadeTable
{
    public partial class Table
    {
        int inspect=-1,simulate=-1;
        void ShowAnalysis()
        {
            if(g.Stage==Phase.Finished)return;
            inspect=-1;simulate=-1;
            if(g.Stage==Phase.Play && !g.Choices.Any(x=>x.Kind=="自摸"))
                inspect=selected<0?TargetTile():g.Me.Hand[selected];
            if(inspect<0 && g.Stage==Phase.Play && !g.Choices.Any(x=>x.Kind=="自摸"))
                inspect=g.Tips[0].Tile;
            Open("analyse");
        }
        void AnalysisPanel()
        {
            Shade(86,40,1268,820);
            Text("拆牌讲解",147,68,337,63,42,Ink,true,true,true);
            Text("在这里试牌，牌桌不会变。",447,73,609,55,24,Rust,true);
            Button("返回牌桌",1104,74,191,55,()=>Open(""),false,22);
            bool playing=inspect>=0;
            bool won=g.Choices.Any(m=>m.Kind=="自摸" || m.Kind=="胡");
            var tiles=g.Me.Hand.ToList();
            var shown=g.Me.Sets;
            Advice a=playing?g.Tips.First(t=>t.Tile==inspect):null;
            Text(playing?"点一张手牌，试试看打掉它会怎样":won?"这手牌已经可以赢了":"你现在手里的牌",151,144,790,42,24,Ink,true,false,true);
            if(shown.Count>0)Text("另外已有 "+shown.Count+" 组亮在桌上",929,144,358,42,22,Rust);
            Frame(144,198,1152,147);
            double wi=Math.Min(73,1098.0/tiles.Count);
            for(int i=0;i<tiles.Count;i++)
            {
                int t=tiles[i];double tx=720+wi*(i-tiles.Count*.5);
                bool mark=t==inspect && i==tiles.LastIndexOf(t);
                Tile(t,tx,mark?207:217,wi-1,mark,true);Text(Rules.Name(t),tx,309,wi,26,18,mark?Gold:White,true);
                Hit(tx,206,wi,126,()=>{
                    if(playing){inspect=t;simulate=-1;Render();}
                    Sound.Play("v"+t);
                },playing?"试打"+Rules.Name(t):"听读音");
            }
            if(playing)tiles.Remove(inspect);
            var waits=won?new List<int>():playing?a.LiveWaits:g.LiveWaitsAfter(tiles);
            int[] seen=g.Seen();
            string title=playing?"打掉"+Rules.Name(inspect)+"后，":"";
            bool winning=won || waits.Count>0;
            if(won)title=g.Stage==Phase.Play?"自己摸到"+Rules.Name(g.Drawn)+"，点「自摸」就赢了。":
                Game.Names[g.From]+"打出"+Rules.Name(g.Last)+"，点「胡」就赢了。";
            else if(winning)title+="再来下面任意一张就能赢。点牌看它补在哪一组。";
            else if(playing)title+=a.Waits.Any()?"缺的牌都已露面，换一张试试。":"还不能直接赢。下面这些牌有助于成组。";
            else if(g.Stage==Phase.Respond)title=g.Status+"，可选"+String.Join("、",g.Choices.Select(x=>x.Kind).Distinct())+"，也可以过。";
            else title="现在还缺几张。先看看手里有哪些同类牌。";
            Text(title,146,352,1148,52,27,Rust,true);
            int added=-1;
            if(won)added=g.Stage==Phase.Play?g.Drawn:g.Last;
            else if(winning)added=waits.Contains(simulate)?simulate:waits.First();
            var candidates=won?new List<int>{added}:winning?waits:playing?a.Improving:new List<int>();
            if(candidates.Count>0)
            {
                double stride=Math.Min(97,1104.0/candidates.Count);
                for(int i=0;i<candidates.Count;i++)
                {
                    int t=candidates[i];double x=720+(i-candidates.Count*.5+.5)*stride;
                    double w=Math.Min(54,stride-2);
                    Tile(t,x-w*.5,412+(54-w)*.65,w,t==added);
                    string name=stride>=79?Rules.Name(t):"";
                    Text(won?Rules.Name(t):name+" ×"+(4-seen[t]),x-stride*.5,486,stride,30,18,t==added?Rust:Ink,true);
                    Hit(x-stride*.5,410,stride,105,()=>{
                        if(winning && !won){simulate=t;Render();}
                        Sound.Play("v"+t);
                    },Rules.Name(t)+" · "+(won?"赢牌":(4-seen[t])+" 张没露面"));
                }
            }
            else
            {
                Text(g.Stage==Phase.Respond?"吃是三张同类连号，碰是三张一样，杠是四张一样。":
                     playing?Reason(inspect):"万、筒、条各自按数字排。风牌和中、发、白只能跟相同的牌成组。",150,423,1140,61,24,Ink);
            }
            var parts=shown.ToList();
            if(winning)
            {
                if(!won || g.Stage!=Phase.Play)tiles.Add(added);
                parts.AddRange(Rules.Split(tiles,shown.Count));
            }
            else parts.AddRange(tiles.GroupBy(t=>t/9).OrderBy(z=>z.Key).Select(z=>z.OrderBy(t=>t).ToArray()));
            Frame(144,523,1152,165);
            double step=Math.Min(64,(1082.0-20*(parts.Count-1))/parts.Sum(z=>z.Length));
            double xx=720-(parts.Sum(z=>z.Length)*step+20*(parts.Count-1))*.5;
            int group=parts.FindLastIndex(z=>z.Contains(added));
            for(int i=0;i<parts.Count;i++)
            {
                var set=parts[i];double width=set.Length*step;
                string label=i<shown.Count?"已成组":winning?set.Length==2?"一对":set[0]==set[1]?"三张一样":"同类连号":
                    new[]{"万","筒","条","字牌"}[set[0]/9];
                Text(label,xx-5,637,width+10,34,21,i==group?Gold:Paper,true);
                for(int k=0;k<set.Length;k++)
                {
                    int t=set[k];Tile(t,xx,546,step-1,i==group && k==Array.IndexOf(set,added));
                    Hit(xx,545,step,88,()=>Sound.Play("v"+t),Rules.Name(t));xx+=step;
                }
                xx+=20;
            }
            string tip=winning?"金色的"+Rules.Name(added)+"补齐了这一手。四组加一对，刚好可以赢。":
                playing?"这里按花色排好剩下的牌。"+Reason(inspect):"同类连续三张，或三张一样，都算一组。最后还需要两张一样的牌。";
            if(candidates.Count>0 && !won)tip+="  × 后是还没露面的张数。";
            Text(tip,152,694,1136,49,22,Ink);
            if(records.Count>0)Button("本局复盘",149,758,213,62,LastDecision,false,24);
            if(playing)
            {
                int preferred=TargetTile();if(preferred<0)preferred=g.Tips.First().Tile;
                Button((g.Demo && TargetTile()>=0?"本关练习":"师傅建议")+"打"+Rules.Name(preferred),422,758,326,62,()=>{inspect=preferred;simulate=-1;Render();},false,23);
                Button("回桌选中"+Rules.Name(inspect),906,756,383,66,()=>{modal="";SelectTile(g.Me.Hand.IndexOf(inspect));},true,25);
            }
            else Button("看懂了，回到牌桌",898,756,392,66,()=>Open(""),true,25);
        }
    }
}
