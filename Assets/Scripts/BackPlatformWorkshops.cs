using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;

namespace PolarityFacility
{
    public sealed partial class BackPlatform
    {
        int workshop=-1,operatorA;
        float liftTravel,slideTravel,aimX,aimY,settle,miss;
        bool released;
        readonly V[] dockStart=new V[2];
        float docking;
        bool alignedFirst,alignedSecond,accent;
        float servo;
        bool WorkingLift=>workshop==1||moving==1&&(s.step[1]==0||s.step[1]==2);
        float LoadHeight=>WorkingLift?liftTravel:s.step[1]==1||s.step[1]==2?1:0;
        float Slide=>WorkingLift?slideTravel:LoadHeight;
        float DialSwing=>Sin(clockPhase);
        float clockPhase;
        int ClockSide=>Current(2).beat;
        bool InWindow=>ClockSide==2?Abs(DialSwing)<.39f:DialSwing*ClockSide>.61f;
        int Striker=>ClockSide==1?1-operatorA:operatorA;
        static string Player(int i)=>i==0?"A":"B";
        static string KeyFor(int i,int dir)=>i==0?(dir==0?"W":dir==1?"D":dir==2?"S":"A"):(dir==0?"↑":dir==1?"→":dir==2?"↓":"←");
        void Engage(int id,int left)
        {
            alignedFirst=alignedSecond=accent=false;
            workshop=id;operatorA=left;notice=miss=settle=docking=0;released=false;
            for(int i=0;i<2;i++){dockStart[i]=bodies[i].position;drive[i]=V.zero;}
            MachineControl(true);Tone(493,.15f);
            if(id>=4)StartBridge(id);
            if(id==1)liftTravel=slideTravel=s.step[1]==2?1:0;
            if(id==3){aimX=s.step[3]==0?-1.07f:1.07f;aimY=s.step[3]==0?-.83f:.83f;}
        }
        void EndControls()
        {
            workshop=-1;settle=miss=0;leap[0]=leap[1]=false;
        }
        void CompleteControl(float seconds)
        {
            int id=workshop;
            if(id==2){Tone(523+s.step[2]*98,.56f);Tone(1046+s.step[2]*196,.32f);}
            EndControls();Motion(id,seconds);
        }
        void Operate(V a,V b,float dt)
        {
            if(workshop<0)return;
            docking=Min(1,docking+dt*3.4f);
            miss=Max(0,miss-dt);
            if(workshop==5){stampTimer=Max(0,stampTimer-dt);handoff=Max(0,handoff-dt);}
            if(docking<1)return;
            V first=operatorA==0?a:b,second=operatorA==0?b:a;
            if(!released){released=first==V.zero&&second==V.zero;return;}
            if(workshop>=4){RunBridge(first,second,dt);return;}
            if(workshop==2)
            {
                V hand=Striker==0?a:b;
                if(hand==V.zero)return;
                released=false;
                bool correct=ClockSide==2?hand.z<-.5f:hand.x*ClockSide>.5f;
                if(correct&&InWindow){CompleteControl(.75f);return;}
                miss=.75f;Tone(166,.18f);return;
            }
            bool goodX,goodY;
            if(workshop==1)
            {
                float target=s.step[1]==0?1:0;
                float oldY=liftTravel,oldX=slideTravel;
                liftTravel=Clamp01(liftTravel+first.z*dt*.55f);
                slideTravel=Clamp01(slideTravel+second.x*dt*.86f);
                goodX=liftTravel==target;goodY=slideTravel==target;
                if(oldY!=liftTravel||oldX!=slideTravel)servo=.16f;
            }
            else
            {
                // The near control moves the ring sideways, the far one raises it.
                float Approach(float v,float direction,float range)
                {
                    if(Abs(v)<.11f)return 0;
                    float next=Clamp(v+direction*1.28f*dt,-range,range);
                    return Abs(next)<.11f?0:next;
                }
                float beforeX=aimX,beforeY=aimY;
                aimX=Approach(aimX,first.x,1.09f);
                aimY=Approach(aimY,second.z,.92f);
                goodX=aimX==0;goodY=aimY==0;
                if(beforeX!=aimX||beforeY!=aimY)servo=.16f;
            }
            if(goodX&&!alignedFirst)Tone(659,.24f);
            if(goodY&&!alignedSecond)Tone(880,.24f);
            alignedFirst=goodX;alignedSecond=goodY;
            settle=goodX&&goodY?settle+dt:0;
            if(settle>=.33f)CompleteControl(workshop==1?.56f:3.15f);
        }
        string WorkText()
        {
            int a=operatorA,b=1-a;
            if(workshop==5&&(stampTimer>0||handoff>0)||workshop==4&&s.step[4]==1&&miss>0)return BridgeText();
            if(docking<1||(!released&&miss<=0))return "两球已就位。先松开方向键，再按提示操作。";
            if(workshop>=4)return BridgeText();
            string InputLine(int i,int key,bool complete)=>Player(i)+(complete?" 已对准":(" 按住 "+KeyFor(i,key)));
            if(workshop==1)
            {
                bool up=s.step[1]==0;
                return (up?"升斗  ":"降斗  ")+InputLine(a,up?0:2,liftTravel==(up?1:0))+(up?"       向右对锁  ":"       向左归位  ")+InputLine(b,up?1:3,slideTravel==(up?1:0));
            }
            if(workshop==2)
            {
                int direction=ClockSide==-1?3:ClockSide;
                string where=ClockSide<0?"左侧":ClockSide==1?"右侧":"正下方";
                return (miss>0?"没打中，松键再试。":InWindow?"现在！":"看钟面，等摆锤进入"+where+"亮区。")+
                    "  "+Player(Striker)+" 点按 "+KeyFor(Striker,direction)+(ClockSide==2?" 接住摆锤":" 敲钟")+"，"+Player(1-Striker)+" 守住盘。";
            }
            return InputLine(a,aimX<0?1:3,aimX==0)+"  移动圆环     "+InputLine(b,aimY<0?0:2,aimY==0)+"  调整高度。对准金色十字后自动送筒。";
        }

        readonly Transform[] ports=new Transform[2], sights=new Transform[2];
        readonly Renderer[] dialBand=new Renderer[25];
        readonly Transform[] shafts=new Transform[2];
        readonly Transform[] ropes=new Transform[2];
        readonly Renderer[,] gantry=new Renderer[2,9];
        Transform striker,driveWheel;
        void ControlLabels()
        {
            if(workshop<0||docking<.6f)return;
            if(workshop>=4){BridgeLabels();return;}
            int a=operatorA,b=1-a;
            void Control(int i,int direction,bool readyAxis,string role)
            {
                Label(ball[i].position+V.up*2.45f,Player(i)+" "+role+" "+(readyAxis?"已好":KeyFor(i,direction)),readyAxis?ice:gold,108);
            }
            if(workshop==1)
            {
                bool up=s.step[1]==0;float target=up?1:0;
                Control(a,up?0:2,liftTravel==target,up?"上升":"下降");
                Control(b,up?1:3,slideTravel==target,up?"右移":"左移");
            }
            else if(workshop==2)
                Control(Striker,ClockSide<0?3:ClockSide,false,InWindow?"现在":"等蓝光");
            else
            {
                Control(a,aimX<0?1:3,aimX==0,"横移");
                Control(b,aimY<0?0:2,aimY==0,"升降");
            }
        }
        void DrawWorkshopParts()
        {
            V top=site[1]+new V(0,7.45f,4);
            Part(top,new V(13,.26f,.46f),navy,false,fixtures);
            for(int k=0;k<2;k++)
            {
                float x=k==0?-5:4.5f;
                ropes[k]=Part(top,V.one,brass);
                Disc(top+new V(x,0,0),.43f,steel,false,fixtures).localRotation=Quaternion.Euler(90,0,0);
                for(int n=0;n<9;n++)
                {
                    V p=k==0?site[1]+new V(-2.6f,.22f,-3+n*.78f):site[1]+new V(2.4f+n*.53f,.22f,-5.6f);
                    gantry[k,n]=Part(p,k==0?new V(.52f,.09f,.24f):new V(.22f,.09f,.5f),deck,false,fixtures).GetComponent<Renderer>();
                }
            }
            driveWheel=Group("Hoist drum",top+new V(0,0,-.4f));
            Disc(V.zero,.76f,deck,false,driveWheel).localRotation=Quaternion.Euler(90,0,0);
            for(int n=0;n<6;n++)Part(V.back*.08f,new V(.08f,1.35f,.06f),gold,true,driveWheel).localRotation=Quaternion.Euler(0,0,n*30);
            striker=Group("Beat target",site[2]+new V(0,6,7.09f));
            for(int k=0;k<25;k++)
            {
                var rot=Quaternion.Euler(0,0,(k-12)*5.4f);
                dialBand[k]=Part(rot*V.down*4.85f,new V(.40f,.86f,.10f),deck,false,striker).GetComponent<Renderer>();
                dialBand[k].transform.localRotation=rot;
            }
            for(int i=0;i<2;i++)
            {
                shafts[i]=Part(V.zero,V.one,brass);
                sights[i]=Group("Alignment mark",site[3]+new V(i==0?-3:1,3.25f,3.42f));
                for(int n=0;n<4;n++)
                {
                    Quaternion r=Quaternion.Euler(0,0,n*90);
                    Part(r*V.up*.42f,new V(.14f,.73f,.1f),gold,true,sights[i]).localRotation=r;
                }
            }
        }
        // The launch and return share the same straight section through the hoop.
        void DrawShipment()
        {
            bool back=s.step[3]>0;
            float x=back?1:-3;
            float t=moving==3?Progress:0;
            float u=Done(3)?0:back?1-t:t;
            V rail=new V(x,1.56f,-1.85f);
            V entry=new V(x,3.25f,1.84f),exit=new V(x,3.25f,5.1f);
            V spring=new V(5,5.56f,6);
            V point;
            float tilt;
            if(u<.31f)
            {
                float f=u/.31f;
                point=V.Lerp(rail,entry,f);
                tilt=SmoothStep(0,90,f);
            }
            else if(u<.58f)
            {
                point=V.Lerp(entry,exit,(u-.31f)/.27f);tilt=90;
            }
            else
            {
                float f=(u-.58f)/.42f;
                point=V.Lerp(exit,spring,f)+V.up*(3.2f*4*f*(1-f));
                tilt=90*(1-SmoothStep(0,1,f));
            }
            parcel.position=site[3]+point;
            parcel.rotation=Quaternion.Euler(tilt,0,0);
        }
        void WorkshopVisuals(float dt)
        {
            for(int k=0;k<2;k++)
            {
                V p=k==0?counter.position+V.up*1.54f:lift.position+new V(0,.45f,1.43f);
                V q=site[1]+new V(k==0?-5:4.5f,7.45f,4);
                ropes[k].position=(p+q)*.5f;ropes[k].rotation=Quaternion.LookRotation(q-p);
                ropes[k].localScale=new V(.078f,.078f,Dist(p,q));
                float f=k==0?LoadHeight:Slide;
                for(int n=0;n<9;n++)gantry[k,n].sharedMaterial=Mat(n<=f*8?k==0?gold:ice:deck,n<=f*8);
            }
            driveWheel.localRotation=Quaternion.Euler(0,0,LoadHeight*450);
            servo=Max(0,servo-dt);
            bool cue=workshop==2&&released&&InWindow&&!resetAsk;
            if(cue&&!accent)Tone(1046,.105f);
            accent=cue;
            bool clock=!Done(2)&&s.step[2]<4;
            for(int k=0;k<25;k++)
            {
                float angle=(k-12)*5.4f;
                bool target=clock&&(ClockSide==2?Abs(angle)<25:angle*ClockSide>39);
                bool hit=moving==2&&target;
                dialBand[k].sharedMaterial=Mat(hit?white:target?workshop==2&&InWindow?ice:gold:deck,target);
            }
            for(int k=0;k<2;k++)
            {
                bool active=workshop==3&&s.step[3]==k;
                V offset=active?new V(aimX,aimY,0):V.zero;
                V rest=site[3]+new V(k==0?-3:1,3.25f,3.42f);
                ports[k].position=V.MoveTowards(ports[k].position,rest+offset,dt*4.8f);
                V foot=rest-V.up*2.56f,cap=ports[k].position-V.up*1.24f;
                shafts[k].position=(foot+cap)*.5f;
                shafts[k].rotation=Quaternion.LookRotation(cap-foot);
                shafts[k].localScale=new V(.24f,.24f,Dist(foot,cap));
                float scale=MoveTowards(sights[k].localScale.x,active?1:0,dt*4);
                sights[k].localScale=V.one*scale;
            }
        }
    }
}
