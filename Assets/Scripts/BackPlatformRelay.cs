using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;

namespace PolarityFacility
{
    public sealed partial class BackPlatform
    {
        // Independent coordinates along each face of a shared glass rail.
        // Only the supported ball can push forward. The follower hangs from
        // a damped spring and can brake or help it along the same tangent.
        readonly float[] travelAlong=new float[2],rate=new float[2];
        readonly Transform[] shoes=new Transform[2];
        Transform relay,stopLight;
        readonly V[] boarding=new V[2],alighting=new V[2];
        float slackTime,dropTime,entry;
        int leg;
        static readonly V[] PathNodes={new V(-4,0,0),new V(-4,0,5),new V(4,0,5),new V(4,0,-3)};
        int Leader=>leg%2==0?1-lower:lower;
        V Tangent=>(PathNodes[leg+1]-PathNodes[leg]).normalized;
        float LegLength=>Dist(PathNodes[leg],PathNodes[leg+1]);
        float RelayHeight(V point)=>Height(point)+3.95f;
        V RailPoint(V local)
        {
            V p=Center(lane)+local;return p+V.up*RelayHeight(p);
        }
        void BeginRelay(int bottom)
        {
            for(int i=0;i<2;i++)boarding[i]=bodies[i].position;
            MachineControl(true);lower=bottom;lane=zone;leg=0;entry=1;slackTime=dropTime=0;
            if(relay)Destroy(relay.gameObject);
            relay=Group("Double sided track",V.zero);
            for(int i=0;i<2;i++)
            {
                shoes[i]=Group("Magnet shoe",V.zero);shoes[i].SetParent(relay);
                Part(V.zero,new V(1.62f,.14f,1.54f),deck,false,shoes[i]);
                Stripes(new V(0,.09f,-.61f),4,shoes[i]);
                Hoop(shoes[i],V.up*.14f,.66f,.06f,ice,true,18);
                vel[i]=V.zero;
            }
            V[] path=PathNodes;
            for(int j=0;j<path.Length-1;j++)
            {
                V dir=(path[j+1]-path[j]).normalized,across=V.Cross(V.up,dir);
                int length=RoundToInt(Dist(path[j],path[j+1]));
                for(int k=0;k<length;k++)
                {
                    V a=RailPoint(path[j]+dir*k),b=RailPoint(path[j]+dir*(k+1));
                    Beam(a+V.up*1.32f,b+V.up*1.32f,1.9f,.14f,glass,false,relay);
                    for(int side=-1;side<=1;side+=2)
                    {
                        V off=across*side*.91f+V.up*(j%2==0?1.38f:-.81f);
                        Beam(a+off,b+off,.135f,.17f,brass,false,relay);
                        Disc(a+off+V.up*.12f,.085f,gold,true,relay);
                        if(k==0||k==length-1)
                        {
                            V safe=across*side*.91f+V.up*(j%2==0?-.81f:1.38f);
                            Beam(a+safe,b+safe,.14f,.15f,steel,false,relay);
                        }
                    }
                }
            }
            foreach(V n in path)
            {
                V p=RailPoint(n);
                for(int d=-1;d<=1;d+=2)
                {
                    Beam(p+new V(d*1.08f,-1,0),p+new V(d*1.08f,1.52f,0),.14f,.2f,deck,false,relay);
                    Part(p+new V(d*1.08f,1.6f,0),V.one*.23f,ice,true,relay);
                }
            }
            stopLight=Group("Lead indicator",V.zero);stopLight.SetParent(relay);
            for(int d=-1;d<=1;d+=2)Beam(new V(d*.58f,0,-.5f),V.zero,.16f,.11f,gold,true,stopLight);
            ResetLeg();
        }
        void ResetLeg()
        {
            rail=slackTime=0;
            for(int i=0;i<2;i++){travelAlong[i]=rate[i]=0;pos[i]=Center(lane)+PathNodes[leg];}
            Tone(leadNote);
        }
        int leadNote=>Leader==0?587:740;
        string TowPrompt()
        {
            if(!Pair)return "磁力脱开    /    切回异极，从最近支架再出发";
            V d=Tangent;string toward=d.z>.5f?"上":d.z<-.5f?"下":d.x>0?"右":"左";
            return "双面检修轨    "+(leg+1)+" / "+(PathNodes.Length-1)+"      "+(Leader==0?"A":"B")+" 向"+toward+"滚动     ·     "+
                (slackTime>0?"同伴靠近，减小间距":"同伴可松键跟随");
        }
        void Tow(V a,V b,float dt)
        {
            if(entry>0&&!proof){entry=Max(0,entry-dt*1.4f);return;}
            entry=0;
            if(dropTime>0){dropTime=Max(0,dropTime-dt);return;}
            if(!Pair)
            {
                if(rail>.05f){dropTime=.49f;Tone(110);ResetLeg();}
                return;
            }
            int x=Leader,y=1-x;
            float drive=V.Dot(x==0?a:b,Tangent),assist=V.Dot(y==0?a:b,Tangent);
            int steps=CeilToInt(dt*120);
            for(int i=0;i<steps;i++)
            {
                float h=dt/steps;
                float gap=travelAlong[x]-travelAlong[y];
                rate[x]=MoveTowards(rate[x],drive*4.4f*Clamp01((1.85f-Abs(gap))*1.55f),21*h);
                rate[y]+=(48*gap-11*rate[y]+assist*19)*h;
                for(int k=0;k<2;k++)
                {
                    travelAlong[k]=Clamp(travelAlong[k]+rate[k]*h,0,LegLength);
                    pos[k]=Center(lane)+PathNodes[leg]+Tangent*travelAlong[k];
                }
                slackTime=Abs(gap)>1.53f?slackTime+h:0;
                if(slackTime>.3f){dropTime=.49f;ResetLeg();return;}
            }
            rail=travelAlong[x];
            if(rail<LegLength-.04f||travelAlong[y]<LegLength-.47f)return;
            if(++leg<PathNodes.Length-1){ResetLeg();return;}
            leg--;
            for(int i=0;i<2;i++)
            {
                alighting[i]=RailBall(i);
                pos[i]=Center(8)+V.right*(i*8-4);
            }
            lane=lower=-1;rail=0;Motion(8,6);
        }
        void ExitRail()
        {
            if(relay)Destroy(relay.gameObject);
            lane=lower=-1;rail=0;
        }
        V RailBall(int i)
        {
            float gap=Abs(travelAlong[0]-travelAlong[1]);
            V target=pos[i]+V.up*(RelayHeight(pos[i])+(i==lower?0:2.22f));
            if(i!=Leader)target-=V.up*(Min(gap*.14f,.27f)+Sin(dropTime/.49f*PI)*.9f);
            V first=boarding[i];
            target=V.Lerp(target,first,SmoothStep(0,1,entry));
            shoes[i].position=target-V.up*.59f;
            shoes[i].rotation=Quaternion.LookRotation(Tangent);
            stopLight.position=RailPoint(PathNodes[leg+1])+V.up*1.68f;
            stopLight.rotation=Quaternion.LookRotation(Tangent);
            return target;
        }
    }
}
