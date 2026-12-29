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
        readonly V[] boarding=new V[2],returnFrom=new V[2];
        readonly Renderer[,] signalLamps=new Renderer[3,2];
        readonly Renderer[] directionLamps=new Renderer[2];
        float returnSeconds;
        float slackTime,dropTime,entry,wrongDirection;
        bool overextended;
        int leg;
        static readonly V[] PathNodes={new V(-4,0,0),new V(-4,0,5),new V(4,0,5),new V(4,0,-3)};
        int Leader=>leg%2==0?1-lower:lower;
        V Tangent=>(PathNodes[leg+1]-PathNodes[leg]).normalized;
        float LegLength=>Dist(PathNodes[leg],PathNodes[leg+1]);
        float RelayHeight(V point)=>Height(point)+4.65f;
        V RailPoint(V local)
        {
            V p=Center(lane)+local;return p+V.up*RelayHeight(p);
        }
        void BeginRelay(int bottom)
        {
            for(int i=0;i<2;i++)boarding[i]=bodies[i].position;
            MachineControl(true);lower=bottom;lane=zone;leg=0;entry=1;slackTime=dropTime=notice=0;
            book=map=split=overextended=false;splitTime=0;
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
            for(int j=0;j<path.Length;j++)
            {
                V p=RailPoint(path[j]);
                for(int d=-1;d<=1;d+=2)
                {
                    Beam(p+new V(d*1.08f,-1,0),p+new V(d*1.08f,1.52f,0),.14f,.2f,deck,false,relay);
                    var lamp=Part(p+new V(d*1.08f,1.6f,0),V.one*.32f,ice,true,relay);
                    if(j>0)signalLamps[j-1,(d+1)/2]=lamp.GetComponent<Renderer>();
                }
            }
            stopLight=Group("Lead indicator",V.zero);stopLight.SetParent(relay);
            for(int d=-1;d<=1;d+=2)
                directionLamps[(d+1)/2]=Beam(new V(d*.68f,0,-.62f),V.zero,.18f,.13f,gold,true,stopLight).GetComponent<Renderer>();
            ResetLeg();
        }
        void ResetLeg()
        {
            rail=slackTime=wrongDirection=0;
            for(int i=0;i<2;i++){travelAlong[i]=rate[i]=0;pos[i]=Center(lane)+PathNodes[leg];}
            Tone(leadNote);
        }
        int leadNote=>Leader==0?587:740;
        string LeadInput=>Player(Leader)+" 按住 "+KeyFor(Leader,leg)+" 向"+"上右下"[leg];
        string TowPrompt()
        {
            if(!Pair)return "同极断磁    /    A 按 Q 或 B 按右 Shift，只换一球。从第 "+(leg+1)+" 个支架重试。";
            if(dropTime>0)return (overextended?"间距过大":"已恢复异极")+"，正在退回第 "+(leg+1)+" 个支架。";
            if(entry>0)return "检修轨升起    /    一红一蓝，先由 "+LeadInput+"。";
            string other=Player(1-Leader);
            if(wrongDirection>.25f)return "方向不对    /    "+LeadInput+"。"+other+" 松开方向键跟随。";
            return "双面检修轨    "+(leg+1)+" / 3     "+(leg>0&&rail<.2f?"换手，":"")+LeadInput+
                "     ·     "+other+(slackTime>0?" 同向靠近":" 松键跟随");
        }
        void ReturnToSupport(bool stretched)
        {
            for(int i=0;i<2;i++)returnFrom[i]=RailBall(i);
            overextended=stretched;
            returnSeconds=dropTime=.38f+.075f*Max(travelAlong[0],travelAlong[1]);
            ResetLeg();Tone(110);
        }
        void Tow(V a,V b,float dt)
        {
            if(entry>0){entry=Max(0,entry-dt*.8f);return;}
            if(dropTime>0){dropTime=Max(0,dropTime-dt);return;}
            if(!Pair)
            {
                if(travelAlong[0]>0||travelAlong[1]>0)ReturnToSupport(false);
                return;
            }
            int x=Leader,y=1-x;
            float drive=V.Dot(x==0?a:b,Tangent),assist=V.Dot(y==0?a:b,Tangent);
            wrongDirection=drive<=0&&(a!=V.zero||b!=V.zero)?wrongDirection+dt:0;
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
                    // A hard stop absorbs speed. Holding a wrong key must not
                    // build up reverse momentum at the support.
                    if(travelAlong[k]<=0&&rate[k]<0||travelAlong[k]>=LegLength&&rate[k]>0)rate[k]=0;
                    pos[k]=Center(lane)+PathNodes[leg]+Tangent*travelAlong[k];
                }
                slackTime=Abs(gap)>1.53f?slackTime+h:0;
                if(slackTime>.3f){ReturnToSupport(true);return;}
            }
            rail=travelAlong[x];
            if(rail<LegLength-.04f||travelAlong[y]<LegLength-.47f)return;
            if(++leg<PathNodes.Length-1){ResetLeg();return;}
            leg--;
            BeginTrainRide(1-lower);
            lane=lower=-1;rail=0;
        }
        void ExitRail()
        {
            if(relay){Destroy(relay.gameObject);relay=null;}
            lane=lower=-1;rail=entry=dropTime=slackTime=wrongDirection=0;
        }
        V RailBall(int i)
        {
            float gap=Abs(travelAlong[0]-travelAlong[1]);
            V target=pos[i]+V.up*(RelayHeight(pos[i])+(i==lower?0:2.22f));
            if(i!=Leader)target-=V.up*Min(gap*.14f,.27f);
            if(entry>0)
            {
                float t=1-entry;
                // Raise the right shoe above the roof before crossing to the left rail.
                V high=boarding[i];high.y=target.y;
                target=V.Lerp(V.Lerp(boarding[i],high,SmoothStep(0,1,t*2)),target,SmoothStep(0,1,t*2-1));
            }
            if(dropTime>0)
            {
                float t=dropTime/returnSeconds;
                target=V.Lerp(target,returnFrom[i],SmoothStep(0,1,t))-V.up*Sin(t*PI)*.54f;
            }
            return target;
        }
        void RailSignals()
        {
            bool broken=!Pair||dropTime>0;
            Material active=Mat(broken?red:gold,true);
            for(int n=0;n<3;n++)for(int i=0;i<2;i++)
                signalLamps[n,i].sharedMaterial=n<leg?Mat(ice,true):n==leg?active:Mat(navy);
            for(int i=0;i<2;i++)
            {
                directionLamps[i].sharedMaterial=active;
                shoes[i].position=ball[i].position-V.up*.59f;
                shoes[i].rotation=Quaternion.LookRotation(Tangent);
            }
            stopLight.position=RailPoint(PathNodes[leg+1])+V.up*1.74f;
            stopLight.rotation=Quaternion.LookRotation(Tangent);
        }
        void RailLabel()
        {
            if(entry>0)return;
            bool blocked=!Pair||dropTime>0;
            Label(stopLight.position+V.up*1.28f,blocked?(!Pair?"断磁 · 换极":"返回支架"):Player(Leader)+"  "+KeyFor(Leader,leg)+" · "+"上右下"[leg],
                blocked?FacilityConsole.Red:gold,96);
        }
    }
}
