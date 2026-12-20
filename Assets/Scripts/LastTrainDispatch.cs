using System.Collections.Generic;
using UnityEngine;

namespace PolarityFacility
{
    public sealed partial class LastTrain
    {
        // Both input and the optional route finder use this atomic move. The cars cannot
        // pass through one another, even if their final cells would be different.
        static readonly int[] Deltas={-1,7,-7,1};
        const int Destination=23*28+25;
        int Board=>location[0]*28+location[1];
        readonly Stack<int> undo=new();
        float hintUntil;
        int suggestion=-1;

        static int Shunt(int state,int action)
        {
            int a=state/28,b=state%28;
            int delta=Deltas[action%4],brake=action/4;
            int x=brake==1?a:Move(a,delta);
            int y=brake==2?b:Move(b,-delta);
            return x==y || x==b && y==a ? state:x*28+y;
        }

        // Search only on request. One edge is a single pulse, optionally with a brake held.
        static int Suggest(int start)
        {
            var pending=new Queue<int>();
            var seen=new bool[28*28];
            var first=new int[28*28];
            pending.Enqueue(start);
            seen[start]=true;
            while(pending.Count>0)
            {
                int u=pending.Dequeue();
                for(int cmd=0;cmd<12;cmd++)
                {
                    int v=Shunt(u,cmd);
                    if(seen[v]) continue;
                    first[v]=u==start?cmd:first[u];
                    if(v==Destination) return first[v];
                    seen[v]=true;
                    pending.Enqueue(v);
                }
            }
            return -1;
        }

        public static void CheckDispatch()
        {
            var seen=new HashSet<int>{6};
            var pending=new Queue<int>();
            pending.Enqueue(6);
            while(pending.Count>0)
            {
                int u=pending.Dequeue(),p=u;
                for(int n=0;p!=Destination;n++)
                {
                    int cmd=Suggest(p);
                    if(cmd<0 || n>28) throw new System.InvalidOperationException("Unsolvable dispatch position "+u);
                    p=Shunt(p,cmd);
                }
                if(u==Destination) continue;
                for(int cmd=0;cmd<12;cmd++)
                {
                    int v=Shunt(u,cmd);
                    if(seen.Add(v)) pending.Enqueue(v);
                }
            }
            Debug.Log("PASS dispatch: every reachable position has a route, states="+seen.Count);
        }

        void SetBoard(int state)
        {
            prior[0]=location[0]; prior[1]=location[1];
            location[0]=state/28; location[1]=state%28;
            advance=.31f;
            idleSince=age;
            suggestion=-1;
            Sound(2);
            if(state==Destination) { aligned=true; Sound(7); }
        }

        void Rewind()
        {
            if(aligned || undo.Count==0) return;
            SetBoard(undo.Pop());
            Sound(9);
        }

        string Advice()
        {
            int brake=suggestion/4;
            string tip=brake==0?L("两端都松开","Release both brakes"):
                brake==1?L("一球压左端 N 盘","Hold left brake"):L("一球压右端 S 盘","Hold right brake");
            string arrow=(suggestion%4) switch
            {
                0=>L("左","left"),1=>L("上","up"),2=>L("下","down"),_=>L("右","right")
            };
            return tip+L("   ·   用 N 球踩","   ·   N steps ")+arrow+L("箭头"," ");
        }
    }
}
