using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;

namespace PolarityFacility
{
    public sealed partial class BackPlatform
    {
        // All phases refer to the same four-second clock. The deck is stationary
        // whenever a ball crosses the axle. Only Commit changes the saved face.
        bool Flipping=>moving==7&&s.step[7]==1;
        float MotionTime=>Clamp01(1-timer/duration);
        float Segment(float from,float to)=>SmoothStep(0,1,InverseLerp(from,to,MotionTime));
        float FlipTurn=>Flipping?Segment(.30f,.67f):Done(7)?1:0;
        float BoltExtension=>Done(7)?1:Flipping?Segment(.67f,.76f):0;
        const float Refuge=12.7f;
        readonly V[] hingeStart=new V[2];
        readonly Transform[] bolts=new Transform[4];
        readonly Renderer[] stops=new Renderer[4];
        readonly Transform[] beacons=new Transform[2];
        readonly Renderer[] refugeLight=new Renderer[2];
        int flipLeft;

        void BeginFlip()
        {
            for(int i=0;i<2;i++)hingeStart[i]=bodies[i].position;
            flipLeft=hingeStart[0].x<0?0:1;
            map=book=split=false;splitTime=0;
            Motion(7,4);
        }
        static V FlipLanding(int i,int left)=>site[0]+V.right*(i==left?-4:4);
        V FlipBall(int i)
        {
            V outside=site[0]+new V(i==flipLeft?-Refuge:Refuge,.70f,0);
            V dest=BallRest(FlipLanding(i,flipLeft));
            float retreat=Segment(.06f,.28f),back=Segment(.76f,.97f);
            V point=V.Lerp(V.Lerp(hingeStart[i],outside,retreat),dest,back);
            return point+V.up*(Sin(PI*retreat)+Sin(PI*back))*.61f;
        }
        void SeatFlip()
        {
            s.ring[0]=(s.ring[0]+2)%4;
            s.flipLeft=flipLeft;
            for(int i=0;i<2;i++)pos[i]=FlipLanding(i,flipLeft);
        }
        void BuildHinges()
        {
            for(int i=0;i<2;i++)
            {
                int d=i*2-1;
                var axle=Group("Turntable shaft",V.zero);
                axle.SetParent(platform,false);
                axle.localPosition=V.right*(9.89f*d);
                axle.localRotation=Quaternion.Euler(0,0,-d*90);
                Disc(V.zero,.49f,brass,false,axle).localScale=new V(.98f,.42f,.98f);
                Disc(V.up*.42f,.46f,navy,false,axle);
                for(int n=0;n<8;n++)
                {
                    Quaternion q=Quaternion.Euler(0,n*45,0);
                    var tooth=Part(q*V.forward*.44f,new V(.14f,.78f,.115f),n%2==0?gold:deck,n%2==0,axle);
                    tooth.localRotation=q;
                }
                var pad=beacons[i]=Group("Outer catch",site[0]+V.right*d*Refuge);
                Disc(V.up*.048f,1.11f,navy,false,pad);
                refugeLight[i]=Disc(V.up*.085f,.97f,gold,true,pad).GetComponent<Renderer>();
                Disc(V.up*.125f,.78f,deck,false,pad);
                Hoop(pad,V.up*.16f,.57f,.046f,white,true,16);
                for(int n=0;n<2;n++)
                {
                    int k=i*2+n;
                    V anchor=site[0]+new V(d*10.92f,0,(n*2-1)*2.7f);
                    Casing(anchor-V.up*.3f,new V(1.62f,.48f,.76f),fixtures);
                    bolts[k]=Group("Landing pin",anchor);
                    Part(V.zero,new V(1.4f,.22f,.46f),brass,false,bolts[k]);
                    stops[k]=Part(V.up*.13f,new V(1.23f,.07f,.22f),gold,true,bolts[k]).GetComponent<Renderer>();
                }
            }
        }
        void TickHinges()
        {
            float engaged=BoltExtension;
            for(int i=0;i<2;i++)
            {
                int d=i*2-1;
                bool lit=Open(7)&&!Done(7)&&s.step[7]==1;
                beacons[i].gameObject.SetActive(lit);
                if(lit)
                {
                    bool safe=Flipping&&MotionTime>=.28f;
                    refugeLight[i].sharedMaterial=Mat(safe?ice:gold,true);
                    float height=Flipping?1-Segment(.80f,.96f):1;
                    beacons[i].position=site[0]+new V(d*Refuge,-.24f*(1-height),0);
                }
                for(int n=0;n<2;n++)
                {
                    int k=i*2+n;
                    bolts[k].position=site[0]+new V(d*Lerp(10.94f,9.96f,engaged),.12f,(n*2-1)*2.7f);
                    stops[k].sharedMaterial=Mat(engaged>=1?ice:Flipping?gold:navy,Flipping||Done(7));
                }
            }
        }

        int FlipPhase=>MotionTime<.30f?0:MotionTime<.67f?1:MotionTime<.76f?2:3;
        string FlipPrompt()
        {
            if(!Flipping)return "两侧锁扣正在松开。接下来，一人去左轴，一人去右轴。";
            switch(FlipPhase)
            {
                case 0:return "退至外廊     /     两球自动移到金色安全圈。";
                case 1:return "翻到 02 面     /     外环跟随转轴，从北转向南。";
                case 2:return "锁定支撑     /     四只锁销正在合拢。";
                default:return "返回站台     /     等双球落地后再移动。";
            }
        }
        void FlipProgress()
        {
            Panel(401,17,478,49);
            for(int i=0;i<4;i++)
            {
                float x=417+i*114;
                Color color=i<FlipPhase?ice:i==FlipPhase?gold:FacilityConsole.Line;
                FacilityConsole.Fill(new Rect(x,52,102,3),color);
                Text(x,21,102,i==0?"撤离":i==1?"01 → 02":i==2?"锁定":"落位",i>FlipPhase?FacilityConsole.Muted:color,15);
            }
        }
    }
}
