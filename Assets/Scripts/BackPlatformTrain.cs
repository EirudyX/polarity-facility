using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;

namespace PolarityFacility
{
    public sealed partial class BackPlatform
    {
        // The same two landing points are used by the last frame, Commit and
        // resume. They are clear of the pressure plates at the next stop.
        static readonly V MidStop=new V(0,0,-43);
        const float TrainSouth=-74.2f;
        readonly V[] rideStart=new V[2];
        int rideLeft;
        bool Travelling=>moving==8&&s.step[8]<2;
        bool Punching=>moving==8&&s.step[8]==2;
        bool EnteringCar=>moving==8&&s.step[8]==3;
        static V TrainLanding(int step,int i,int left)
        {
            V stop=step==0?V.zero:step==1?MidStop:site[0];
            float dz=step>=2?2.15f:-2.15f;
            return stop+new V(i==left?-4:4,0,dz);
        }
        void BeginTrainRide(int left)
        {
            rideLeft=left;
            for(int i=0;i<2;i++)
                rideStart[i]=lane>=0?RailBall(i):bodies[i].position;
            book=map=split=false;splitTime=0;
            Motion(8,6);
        }
        float TrainZ()
        {
            if(ended||s.step[8]>=2)return TrainSouth;
            float u=Travelling?Segment(.20f,.81f):0;
            return s.step[8]==0?Lerp(0,MidStop.z,u):Lerp(MidStop.z,TrainSouth,u);
        }
        V RideBall(int i)
        {
            float side=i==rideLeft?-1:1;
            V seatPoint=train.TransformPoint(new V(side*2.6f,.73f,0));
            V landing=BallRest(TrainLanding(s.step[8]+1,i,rideLeft));
            float board=Segment(.015f,.195f),off=Segment(.82f,.99f);
            V p=V.Lerp(rideStart[i],seatPoint,board);
            // Traverse above the roof vents before descending to the left step.
            if(s.step[8]==1&&side<0)
            {
                V above=seatPoint;above.y=rideStart[i].y;
                p=V.Lerp(V.Lerp(rideStart[i],above,Segment(.005f,.13f)),seatPoint,Segment(.118f,.197f));
            }
            return V.Lerp(p,landing,off)+V.up*(Sin(PI*board)*.4f+Sin(PI*off)*.42f);
        }
        void BeginBoarding(int left)
        {
            rideLeft=left;
            for(int i=0;i<2;i++)rideStart[i]=bodies[i].position;
            map=book=split=false;splitTime=0;
            Motion(8,1.25f);
        }
        V DoorBall(int i)
        {
            float advance=ended?SmoothStep(0,2.9f,(endTime-.43f-i*.36f)*.87f):0;
            V door=train.TransformPoint(new V(i==rideLeft?-.85f:.85f,1,-7.17f+advance));
            if(ended)return door;
            return V.Lerp(rideStart[i],door,Progress)+V.up*(.36f*Sin(PI*Progress));
        }
        void AdvanceEnding(float dt)
        {
            float before=endTime;endTime+=dt;
            if(before<.54f&&endTime>=.54f)Tone(932,.18f);
            if(before<1.17f&&endTime>=1.17f)Tone(1244,.23f);
        }
        void ExploreAgain()
        {
            ended=false;notice=0;zone=8;hint=0;
            for(int i=0;i<2;i++)Respawn(i);
            MachineControl(false);
        }
        string PunchPrompt()
        {
            int feed=OnPunchPad(true),punch=OnPunchPad(false);
            if(feed<0)return paper==2?"左侧蓝球回到送纸盘，压住纸带。":"左盘需要蓝球。踩下送纸，原地跳起再落下可以多送一次。";
            if(pole[feed]>0)return Player(feed)+" 在左盘换成蓝球。";
            if(paper<2)return Player(feed)+" 原地跳一次，落下时送纸。"+(feed==0?"按空格。":"按右 Ctrl 或小键盘 0。");
            if(needle==0)return "双窗已对齐。左球留在盘上，右盘用蓝球换到下排。";
            if(punch<0)return "下排已就位。左球保持蓝色，另一人用红球压右盘打孔。";
            if(pole[punch]>0)return Player(punch)+" 在右盘跳起再落下，用红球打孔。";
            return Player(feed)+" 留在左盘。"+Player(punch)+" 按 "+(punch==0?"Q":"右 Shift")+" 换红色打孔。";
        }
        bool TrainStatus=>!map&&(lane>=0||moving==8||zone==8&&Open(8)&&s.step[8]>=2&&pick<0);
        void DrawTrainStatus()
        {
            Panel(376,17,528,49);
            if(lane>=0)
            {
                for(int j=0;j<3;j++)
                {
                    int leader=j==1?lower:1-lower;
                    Color c=j<leg?ice:j==leg?(!Pair||dropTime>0?FacilityConsole.Red:gold):FacilityConsole.Muted;
                    float x=391+j*168;
                    Text(x,21,158,(j+1)+"    "+Player(leader)+"  "+KeyFor(leader,j)+"   向"+"上右下"[j],c,15);
                    FacilityConsole.Fill(new Rect(x,52,158,3),FacilityConsole.Line);
                    float progress=j<leg?1:j>leg?0:rail/LegLength;
                    FacilityConsole.Fill(new Rect(x,52,158*progress,3),c);
                }
            }
            else if(s.step[8]==2)
            {
                Text(387,25,156,"左 · 送纸   "+paper+" / 2",paper==2?ice:gold,15);
                for(int n=0;n<2;n++)
                    FacilityConsole.Fill(new Rect(545+n*26,32,21,18),paper>n?ice:FacilityConsole.Line);
                Text(607,25,155,"右 · "+(needle==0?"上排":"下排"),needle==0?gold:ice,15);
                Text(762,25,125,Punching?(MotionTime<.55f?"打孔中":"已检票"):needle==0?"蓝球换排":"红球打孔",white,15);
            }
            else if(s.step[8]==3)
            {
                Text(394,25,492,EnteringCar?"双人登车    /    02 南站":"左门    "+(ready[0]==0?"A":ready[1]==0?"B":"等候")+"       /       右门    "+(ready[0]==1?"A":ready[1]==1?"B":"等候"),white,16);
            }
            else
            {
                Text(398,21,484,s.step[8]==0?"井心       →       中环":"中环       →       02 南站",white,15);
                FacilityConsole.Fill(new Rect(402,52,476*Segment(.20f,.81f),3),gold);
            }
        }
        void PunchLabels()
        {
            Task t=tasks[8][2];
            Label(Deck(site[0]+t.a)+V.up*1.52f,paper<2?"蓝 · 送纸":"蓝 · 压住",ice,100);
            Label(Deck(site[0]+t.b)+V.up*1.52f,needle==0?"蓝 · 换排":"红 · 打孔",needle==0?ice:FacilityConsole.Red,100);
        }
        string TrainMotion()
        {
            if(Punching)return MotionTime<.55f?"双窗对齐，针头正在下排打孔。":"车门打开。到车尾左右两侧，一人一盘。";
            if(EnteringCar)return "两张车票已检。两人从车尾登车。";
            if(MotionTime<.20f)return s.step[8]==0?"双球就位，准备发车。":"检修完成，双球回到车上。";
            if(MotionTime<.81f)return s.step[8]==0?"井心 → 中环     /     下一站，双面检修轨。":"中环 → 南站     /     下一站，双窗打孔。";
            return s.step[8]==0?"下车后，一红一蓝，各压一侧的入口盘。":"下车后，左盘用蓝球送纸，右盘负责换排和打孔。";
        }
    }
}
