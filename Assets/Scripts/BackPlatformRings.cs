using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;

namespace PolarityFacility
{
    public sealed partial class BackPlatform
    {
        enum Selection { Waiting, Locked, SameRing, SamePole, Valid, Parked }
        readonly V[] parkedCenters=new V[2];
        readonly V[] ringContact=new V[2];
        bool turnLatched;
        int[] turnHeads;
        string turnRoute;
        const string Compass="北东南西";
        static readonly string[] bridgeName={"西桥","东桥","北桥"};
        const float TurnSeconds=3.2f, PreviewSeconds=.6f;

        int ReleasedRings=>(Done(1)?1:0)+(Done(2)?1:0)+(Done(3)?1:0);
        string OtherPlate(int chosen)
        {
            if(ReleasedRings==3)return "另一只环盘";
            for(int k=0;k<3;k++)if(k!=chosen&&Done(k+1))return ringName[k]+"环盘";
            return "";
        }
        Selection RingSelection()
        {
            if(turnLatched)return Selection.Parked;
            for(int i=0;i<2;i++)if(seat[i]>=0&&!Done(seat[i]+1))return Selection.Locked;
            if(seat[0]<0||seat[1]<0)return Selection.Waiting;
            if(seat[0]==seat[1])return Selection.SameRing;
            return Pair?Selection.Valid:Selection.SamePole;
        }
        void ReadConsole()
        {
            var state=RingSelection();
            for(int i=0;i<2;i++)
                ready[i]=(state==Selection.Waiting||state==Selection.Valid)?seat[i]:-1;
            if(!press[0]&&!press[1])return;
            if(state!=Selection.Valid)
            {
                if(state!=Selection.Waiting&&state!=Selection.Parked)Tone(196,.17f);
                return;
            }
            // Snapshot the two selections. Save() in Motion still writes only the
            // previous stable headings; the preview never changes Open or Floor.
            int positive=pole[0]>0?0:1;
            turnHeads=Turned(s.ring,seat[positive],seat[1-positive]);
            for(int i=0;i<2;i++)ringContact[i]=bodies[i].position;
            turnLatched=true;
            book=false;
            Motion(9,TurnSeconds);
        }
        // Keep the existing total lockout. Hold the overview still at both ends.
        float TurnFraction=>SmoothStep(0,1,InverseLerp(PreviewSeconds,TurnSeconds-PreviewSeconds,TurnSeconds-timer));
        float RingHead(int ring)
        {
            if(moving==9)for(int i=0;i<2;i++)
                if(seat[i]==ring)return s.ring[ring]+pole[i]*TurnFraction;
            return s.ring[ring];
        }
        V Pointer(int ring,float heading)=>rings[ring].position+Quaternion.Euler(0,90*heading,0)*V.forward*radius[ring];

        string RingDirection(int ring)
        {
            if(!Done(ring+1))return "锁定";
            string current=Compass[s.ring[ring]].ToString();
            if(moving==9)
                return s.ring[ring]==turnHeads[ring]?current:current+"→"+Compass[turnHeads[ring]];
            if(zone==9&&ReleasedRings>=2&&RingSelection()==Selection.Waiting)
                for(int i=0;i<2;i++)if(seat[i]==ring)
                    return current+"→"+Compass[(s.ring[ring]+pole[i]+4)%4];
            return current;
        }
        string RingBadge(int i)
        {
            switch(RingSelection())
            {
                case Selection.Locked:return Done(seat[i]+1)?"等候":"锁定";
                case Selection.SameRing:return "同环";
                case Selection.SamePole:return "同极";
                case Selection.Parked:return "停稳";
                default:return ReleasedRings<2?"等候":pole[i]>0?"顺转":"逆转";
            }
        }
        string RingPrompt()
        {
            var state=RingSelection();
            if(state!=Selection.Locked&&ReleasedRings<2)
                return "还需释放一个环。先完成"+(!Done(1)?names[1]:names[2])+"。";
            switch(state)
            {
                case Selection.Parked:
                    return turnRoute+"    ·    再转请一人先离盘再回来。";
                case Selection.Locked:
                    int who=seat[0]>=0&&!Done(seat[0]+1)?0:1;
                    int locked=seat[who];
                    return Player(who)+" 选的"+ringName[locked]+"环尚未释放。"+
                        (ReleasedRings>=2?"换到已释放的环盘，或":"")+"先完成"+names[locked+1]+"。";
                case Selection.SameRing:
                    return "两人都选了"+ringName[seat[0]]+"环。请一人改压"+OtherPlate(seat[0])+"。";
                case Selection.SamePole:
                    return "两球都是"+(pole[0]>0?"正极":"负极")+"。只需一人换极，A 按 Q 或 B 按右 Shift。";
                default:
                    int i=seat[0]>=0?0:1;
                    if(seat[i]<0)return Guidance();
                    return Player(i)+" 选中"+ringName[seat[i]]+"环，"+(pole[i]>0?"顺转":"逆转")+RingDirection(seat[i])+
                        "    ·    "+Player(1-i)+" 用"+(pole[i]>0?"负极":"正极")+"压"+OtherPlate(seat[i])+"。";
            }
        }
        string TurnCaption()
        {
            string Describe(int i)=>Player(i)+(pole[i]>0?" +  ":" −  ")+ringName[seat[i]]+"环 "+
                (pole[i]>0?"顺转 ":"逆转 ")+RingDirection(seat[i]);
            return (TurnFraction<=0?"预备":TurnFraction<1?"转动中":"落锁中")+"     /     "+Describe(0)+"       "+Describe(1);
        }

        // One source for the bridge mouth, pier lamp and dashboard. A repaired
        // bridge always remains live even when its rings move out of alignment.
        const int Lamps=8;
        readonly Renderer[,,] approach=new Renderer[3,2,Lamps];
        readonly (int count,Material material)[] lastSignal=new (int,Material)[3];
        void BuildApproach(int index)
        {
            // The north approach can align before its service track rises.
            // Keep the lamps on the fixed outer rim, independent of that track.
            Transform mouth=Group("Bridge approach "+index,V.zero);
            V v=site[4+index].normalized,w=V.Cross(V.up,v);
            for(int n=0;n<Lamps;n++)
            for(int side=0;side<2;side++)
            {
                float run=Lerp(radius[0]+2.45f,radius[0]-2.45f,n/(Lamps-1f));
                V at=v*run+w*(side==0?-1.85f:1.85f);
                V from=Ground(at+v*.22f)+V.up*.23f,to=Ground(at-v*.22f)+V.up*.23f;
                approach[index,side,n]=Beam(from,to,.34f,.055f,navy,false,mouth).GetComponent<Renderer>();
            }
        }
        bool ChangingBridge(int j)=>moving==9&&!Done(j)&&Open(j)!=Aligned(j,turnHeads);
        float BridgeLevel(int j)
        {
            if(!ChangingBridge(j))return Open(j)?1:0;
            return Open(j)?1-TurnFraction:TurnFraction;
        }
        string BridgeStatus(int j)
        {
            if(Done(j))return "已修";
            if(ChangingBridge(j))return Open(j)?"转离中":"对位中";
            return Open(j)?"对齐":"—";
        }
        void TickApproach(int i)
        {
            int j=i+4;
            bool changing=ChangingBridge(j);
            int lit=RoundToInt(BridgeLevel(j)*Lamps);
            Material light=Mat(Done(j)?ice:changing?white:gold,true);
            if(lastSignal[i].count==lit&&lastSignal[i].material==light)return;
            lastSignal[i]=(lit,light);
            Material dark=Mat(navy);
            socketsLight[i].sharedMaterial=lit==Lamps?light:dark;
            for(int n=0;n<Lamps;n++)
            for(int side=0;side<2;side++)
                approach[i,side,n].sharedMaterial=n<lit?light:dark;
        }
        void BridgeStatusBar(int i)
        {
            int j=i+4;
            float x=728+i*105;
            Color c=Done(j)?ice:ChangingBridge(j)?white:Open(j)?gold:FacilityConsole.Muted;
            Text(x,22,102,bridgeName[i]+" "+BridgeStatus(j),c,14);
            int lit=RoundToInt(BridgeLevel(j)*Lamps);
            for(int n=0;n<Lamps;n++)
                FacilityConsole.Fill(new Rect(x+12+n*10,53,8,3),n<lit?c:FacilityConsole.Line);
        }
        void TurnTrails()
        {
            if(Event.current.type!=EventType.Repaint)return;
            float progress=TurnFraction;
            for(int i=0;i<2;i++)
            {
                int k=seat[i];
                for(int n=1;n<=24;n++)
                {
                    float t=n/24f;
                    V p=cams[0].WorldToScreenPoint(Pointer(k,s.ring[k]+pole[i]*t));
                    Color color=palette[k];
                    color.a=t<=progress?.95f:.36f;
                    float size=n==24?9:t<=progress?5:3;
                    FacilityConsole.Fill(new Rect(1280*p.x/Screen.width-size/2,720-720*p.y/Screen.height-size/2,size,size),color);
                }
            }
        }
    }
}
