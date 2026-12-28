using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;

namespace PolarityFacility
{
    public sealed partial class BackPlatform
    {
        // Controls follow the sockets even when players swap sides.
        int Driver(int index)=>index==0?operatorA:1-operatorA;
        string ControlKey(int slot,int key)=>Player(Driver(slot))+" "+KeyFor(Driver(slot),key);
        float gateL,gateR,ratchet,lockDepth;
        int strokes;
        float travelBlue,travelGold,lever;
        int Freight=>!s.stamp?0:s.p>1?1:2;
        float weightL=1.35f,weightR=3.85f,tilt,tiltRate,pinL,pinR;
        bool adjustedL,adjustedR;
        float LeftMass=>s.step[6]>=2?2:1;
        float Torque=>weightR-LeftMass*weightL;
        bool Balanced=>Abs(Torque)<.26f&&Abs(tilt)<1.6f&&Abs(tiltRate)<4;
        bool BrakeWindow=>Abs(DeltaAngle(ratchet,0))<32;
        void ResetTrim()
        {
            weightL=1.35f;weightR=3.85f;tilt=tiltRate=pinL=pinR=0;
        }
        void StartBridge(int j)
        {
            if(j==4)
            {
                gateL=gateR=s.step[4]==0?0:1;strokes=0;lockDepth=0;
                ratchet=s.step[4]==2?90:0;
            }
            if(j==5){stampTimer=handoff=0;travelBlue=s.k;travelGold=s.p;lever=0;}
            if(j==6)
            {
                adjustedL=adjustedR=false;
                pinL=pinR=0;
            }
        }
        void RunBridge(V a,V b,float dt)
        {
            if(workshop==6)IntegrateBeam(dt);
            if(workshop==4)Canal(a,b,dt);
            else if(workshop==5)Dispatch(a,b,dt);
            else TrimBridge(a,b,dt);
        }
        void Canal(V a,V b,float dt)
        {
            int step=s.step[4];
            if(step==0)
            {
                // A rack binds if one leaf gets too far ahead. The other can still catch up.
                gateL=Clamp(gateL+a.z*dt*.55f,Max(0,gateR-.27f),Min(1,gateR+.27f));
                gateR=Clamp(gateR+b.z*dt*.55f,Max(0,gateL-.27f),Min(1,gateL+.27f));
                if(a.z!=0||b.z!=0)servo=.14f;
                if(gateL>=1&&gateR>=1)CompleteControl(.88f);
            }
            else if(step==1)
            {
                if(a.z>=-.5f&&b.z>=-.5f)return;
                bool ok=strokes%2==0?a.z<-.5f&&b.z>=-.5f:b.z<-.5f&&a.z>=-.5f;
                released=false;
                if(!ok){miss=.65f;Tone(180,.13f);return;}
                strokes++;ratchet+=75;servo=.25f;Tone(315+strokes*56,.2f);
                if(strokes==6)CompleteControl(1.2f);
            }
            else
            {
                // Free-running wheel, one brake and one locking pawl.
                if(a.x>-.5f){ratchet+=dt*85;servo=.15f;}
                lockDepth=MoveTowards(lockDepth,BrakeWindow&&a.x<-.5f&&b.z<-.5f?1:0,dt*1.8f);
                if(lockDepth>=1)CompleteControl(2.3f);
            }
        }
        void SaveSwitch(int blue,int yellow,bool stamped)
        {
            undo.Push(JsonUtility.FromJson<State>(JsonUtility.ToJson(s)));
            if(!s.stamp&&stamped)stampTimer=.72f;
            if(yellow==1)handoff=.75f;
            s.k=blue;s.p=yellow;s.stamp=stamped;s.driver=-1;lever=0;
            travelBlue=blue;travelGold=yellow;
            servo=.2f;Tone(880,.36f);Save();released=false;
        }
        void Dispatch(V a,V b,float dt)
        {
            int pass=Freight;
            float pull=pass==1?b.x:a.x;
            float handle=pass==1?a.z:b.z;
            bool switchHeld=pass==1?handle<-.5f:handle>.5f;
            lever=MoveTowards(lever,switchHeld?1:0,dt*3);
            if(lever<.97f||!switchHeld||stampTimer>0||handoff>0)return;
            if(Abs(pull)>.2f)servo=.17f;
            if(pass==0)
            {
                travelGold=Clamp(travelGold+pull*dt*1.4f,s.p,6);
                travelBlue=Max(0,s.k-(travelGold-s.p));
                if(travelGold>=6)SaveSwitch(0,6,true);
            }
            else if(pass==1)
            {
                travelGold=Clamp(travelGold+pull*dt*1.9f,1,s.p);
                travelBlue=Min(2,s.k+s.p-travelGold);
                if(travelGold<=1)SaveSwitch(2,1,true);
            }
            else
            {
                travelBlue=Clamp(travelBlue+pull*dt*1.46f,s.k,5);
                if(travelBlue>=5){s.k=5;CompleteControl(2.3f);}
            }
        }
        void UndoDispatch()
        {

            if(undo.Count==0||Done(5))return;
            State prev=undo.Pop();s.k=prev.k;s.p=prev.p;s.driver=prev.driver;s.stamp=prev.stamp;
            stampTimer=handoff=0;StartBridge(5);released=false;Tone(294,.25f);Save();
        }
        void TrimBridge(V a,V b,float dt)
        {
            int step=s.step[6];
            if(step==0||step==3)
            {
                float l=step==0?a.z:a.x,r=step==0?b.z:-b.x;
                pinL=Clamp01(pinL+dt*(l>.5f?.86f:-.53f));
                pinR=Clamp01(pinR+dt*(r>.5f?.86f:-.53f));
                if(l>0||r>0)servo=.15f;
                if(pinL==1&&pinR==1)CompleteControl(step==0?1.1f:2.3f);
                return;
            }
            float oldL=weightL,oldR=weightR;
            weightL=Clamp(weightL-a.x*dt*1.34f,1.15f,3.95f);
            weightR=Clamp(weightR+b.x*dt*1.34f,1.15f,3.95f);
            if(oldL!=weightL){adjustedL=true;servo=.13f;}
            if(oldR!=weightR){adjustedR=true;servo=.13f;}
            bool level=Balanced&&adjustedL&&adjustedR&&a.x==0&&b.x==0;
            if(level&&settle==0)Tone(587,.14f);
            settle=level?settle+dt:0;
            if(settle>.72f)CompleteControl(1.25f);
        }
        void IntegrateBeam(float dt)
        {
            float target=s.step[6]==0||s.step[6]>=3?0:Clamp(-Torque*5.4f,-15,15);
            for(float left=Min(.1f,dt);left>0;left-=.01f)
            {
                float h=Min(.01f,left);
                tiltRate+=((target-tilt)*54-12*tiltRate)*h;tilt+=tiltRate*h;
            }
        }
        string BridgeText()
        {
            if(workshop==4)
            {
                if(s.step[4]==0)return "同时升闸    左闸 "+ControlKey(0,0)+"    右闸 "+ControlKey(1,0)+"    一边卡住时，让低的一边追上。";
                if(s.step[4]==1)return (miss>0?"按错了，松键再试。":"交替压泵  ")+strokes+"/6    轮到 "+ControlKey(strokes%2,2)+" 点按一次，另一人松手。";
                return BrakeWindow?"指针对准！"+ControlKey(0,3)+" 按住刹车，"+ControlKey(1,2)+" 按住插销。":"松开刹车让水轮转动。白点到正上方时，"+ControlKey(0,3)+" 刹车，"+ControlKey(1,2)+" 插销。";
            }
            if(workshop==5)
            {
                if(stampTimer>0)return "黄车到了右端，压印机正在盖章。两人松开方向键，接下来交换职责。";
                if(handoff>0)return "票据正在转到蓝车上。两人松开方向键，接下来左盘开车。";
                int f=Freight;
                string route=f==0?"黄车向右盖章":f==1?"黄车向左交票":"蓝车向右入库";
                return (f+1)+"/3  "+route+"    "+ControlKey(f==1?0:1,f==1?2:0)+" 按住扳道，"+ControlKey(f==1?1:0,f==1?3:1)+" 开车。退格撤回一段。";
            }
            if(s.step[6]==0)return "同时提起两端的保险销。按住 "+ControlKey(0,0)+" 和 "+ControlKey(1,0)+"，直到两端都亮。";
            if(s.step[6]==3)return "同时向内推锁。按住 "+ControlKey(0,1)+" 和 "+ControlKey(1,3)+"，让桥落在两端支座上。";
            string state=settle>0?"已水平，松键保持。":Abs(Torque)<.26f?(!adjustedL||!adjustedR?"两人都要移动过配重。":"松键，等横梁停稳。"):Torque>0?"右端重。左块向外，或右块向内。":"左端重。左块向内，或右块向外。";
            return (LeftMass>1?"左块加倍。":"两边等重。")+state+"   "+Player(operatorA)+" 左右移左块，"+Player(1-operatorA)+" 左右移右块。";
        }
        string BridgeHelp()
        {
            if(workshop==4)return s.step[4]==2?"白点在顶端蓝色区间内时才能插销。停早了就松手，水轮会继续转。":"两人先松开方向键。看闸门高度和水轮上的灯，轮到谁谁按。";
            if(workshop==5)return "扳道人先按住上下方向，等道岔亮起。驾驶员按水平方向。黄车盖章后两人换手。";
            return "横梁低的一侧更重。把重的一侧往中心挪，或把轻的一侧往外挪。看中间水平灯，亮蓝后松手。";
        }
        readonly Transform[,] ringMarks=new Transform[3,2];
        readonly Transform[] leaves=new Transform[2],loads=new Transform[2],pins=new Transform[2];
        readonly Renderer[] pumpLights=new Renderer[6],routeLights=new Renderer[3],levelLights=new Renderer[9];
        readonly Transform[] flow=new Transform[12];
        readonly Renderer[] brakeArc=new Renderer[9];
        Transform brakePin,extraLoad,switchArm,stampHead,ticketCargo;
        Renderer pawlLamp,handleLamp;
        bool OnExtension(V point)
        {
            for(int j=4;j<=6;j++)if(Done(j))
            {
                V d=point-site[j];
                if(Abs(j==6?d.z:d.x)<=6&&Abs(j==6?d.x:d.z)<=9.5f)return true;
            }
            return false;
        }
        void BuildExtension(int j,Transform bridge)
        {
            V along=site[j].normalized;
            for(int side=-1;side<=1;side+=2)
            {
                V across=V.Cross(V.up,along)*side;
                for(int n=-6;n<6;n++)
                {
                    V a=Ground(site[j]+along*n+across*8.75f);
                    V b=Ground(site[j]+along*(n+1)+across*8.75f);
                    V t=(b-a).normalized;
                    V up=V.Cross(t,V.Cross(V.up,along)).normalized;
                    V baseOffset=V.up*.155f-up*.35f;
                    Beam(a+t*.023f+baseOffset,b-t*.023f+baseOffset,1.48f,.7f,n%3==0?steel:deck,false,bridge);
                    Beam(a+across*.58f+V.up*.2f,b+across*.58f+V.up*.2f,.12f,.07f,gold,true,bridge);
                    if(n%2==0)Beam(a-V.up*.48f,a-across*1.4f-V.up*1.8f,.35f,.24f,navy,false,bridge);
                }
            }
        }
        void BuildProjects()
        {
            // West lock. The marked paddle must line up with the pawl above the axle.
            V hub=wheel.position;
            for(int n=0;n<2;n++)
            {
                int sign=n*2-1;
                V post=Ground(site[4]+new V(sign*4.6f,0,5.45f));
                Casing(post+V.up*1.61f,new V(2.05f,3.25f,.65f),fixtures);
                WorldBlock(post+V.up*1.68f,new V(2.15f,3.35f,.79f));
                leaves[n]=Group("Sluice leaf",post+V.back*.42f);
                for(int k=0;k<5;k++)Part(V.up*(.26f+k*.5f),new V(1.8f,.43f,.19f),k%2==0?steel:deck,false,leaves[n]);
                Part(V.up*2.64f,new V(1.92f,.16f,.29f),gold,true,leaves[n]);
                for(int k=0;k<6;k++)flow[n*6+k]=Part(post+V.back*.45f,new V(.14f,1,.09f),ice,true);
                Beam(post+V.up*3.1f,hub,.26f,.24f,navy,false,fixtures);
            }
            Disc(V.back*.35f,.83f,navy,false,wheel).localRotation=Quaternion.Euler(90,0,0);
            Disc(V.back*.47f,.46f,brass,false,wheel).localRotation=Quaternion.Euler(90,0,0);
            Disc(new V(0,2.95f,-.67f),.35f,white,true,wheel).localRotation=Quaternion.Euler(90,0,0);
            for(int i=0;i<9;i++)
            {
                Quaternion arc=Quaternion.Euler(0,0,(i-4)*7.15f);
                brakeArc[i]=Part(hub+arc*V.up*3.46f+V.back*.76f,new V(.32f,.14f,.11f),gold,true).GetComponent<Renderer>();
                brakeArc[i].transform.rotation=arc;
            }
            brakePin=Group("Wheel stop",hub+V.up*3.92f+V.back*.63f);
            Part(V.zero,new V(.49f,1.26f,.39f),steel,false,brakePin);
            pawlLamp=Part(V.down*.49f+V.back*.2f,new V(.62f,.26f,.15f),gold,true,brakePin).GetComponent<Renderer>();
            for(int k=0;k<6;k++)
                pumpLights[k]=Part(hub+new V((k-2.5f)*.55f,-3.38f,-.78f),new V(.43f,.24f,.25f),deck,false).GetComponent<Renderer>();

            // The three destinations sit just outside the running rails.
            for(int k=0;k<3;k++)
            {
                V p=Ground(site[5]+new V(k==0?5.1f:k==1?-3.4f:3.4f,0,k==2?-2.12f:2.15f));
                var socket=Group("Freight berth",p);socket.up=Normal(new V(p.x,0,p.z));
                Part(V.up*.21f,new V(1.45f,.1f,.38f),navy,false,socket);
                routeLights[k]=Part(V.up*.29f,new V(1.24f,.08f,.21f),gold,true,socket).GetComponent<Renderer>();
            }
            ticketCargo=Group("Stamped waybill",V.zero);
            Part(V.zero,new V(.98f,.07f,.68f),tile,false,ticketCargo);
            Part(new V(-.25f,.045f,0),new V(.1f,.05f,.65f),brass,false,ticketCargo);
            Disc(new V(.18f,.045f,0),.145f,red,true,ticketCargo);
            V stamp=Ground(site[5]+new V(5.1f,0,1));
            V column=stamp+V.forward*1.55f;
            Casing(column+V.up*1.55f,new V(.74f,3.05f,.66f),fixtures);
            WorldBlock(column+V.up*1.55f,new V(.83f,3.11f,.74f));
            Part(stamp+new V(0,3.08f,.75f),new V(.72f,.32f,2.25f),navy,false,fixtures);
            stampHead=Group("Embosser",stamp+V.up*2.75f);
            Part(V.up*.57f,new V(.31f,1.48f,.32f),brass,false,stampHead);
            Part(V.zero,new V(1.12f,.37f,1.06f),steel,false,stampHead);
            Part(V.down*.23f,new V(1.05f,.1f,.98f),gold,true,stampHead);
            V pivot=Ground(site[5]+V.forward*3.85f)+V.up*.43f;
            Casing(pivot,new V(1,.55f,.85f),fixtures);
            WorldBlock(pivot+V.up*.48f,new V(1,1.63f,.88f));
            switchArm=Group("Points lever",pivot);
            Part(V.up*.69f,new V(.16f,1.38f,.17f),brass,false,switchArm);
            handleLamp=Part(V.up*1.36f,new V(.84f,.3f,.32f),gold,true,switchArm).GetComponent<Renderer>();
            for(int k=0;k<2;k++)
                for(int d=-1;d<=1;d+=2)
                    Disc(new V(.32f*d,.04f,-.52f),.22f,navy,false,carts[k]).localRotation=Quaternion.Euler(90,0,0);

            // Balance beam. The scale marks and both blocks rotate about the same fulcrum.
            for(int n=0;n<2;n++)
            {
                int sign=n*2-1;
                loads[n]=Group("Sliding mass",V.zero);loads[n].SetParent(balance,false);
                Casing(V.zero,new V(.9f,.78f,.85f),loads[n]);
                Part(V.back*.47f,new V(.66f,.43f,.08f),n==0?gold:ice,true,loads[n]);
                V cap=balance.position+V.right*sign*4.73f;
                V baseAt=Ground(site[6]+new V(sign*4.73f,0,3.5f));
                Beam(baseAt,cap+V.up*.62f,.31f,.37f,steel,false,fixtures);
                WorldBlock((baseAt+cap)*.5f,new V(.4f,Dist(baseAt,cap)+.9f,.48f));
                Part(cap+V.up*.5f,new V(.68f,.43f,.55f),deck);
                pins[n]=Group("Bridge lock",cap);
                Part(V.zero,new V(.31f,1.41f,.41f),brass,false,pins[n]);
                Part(V.up*.67f,new V(.56f,.21f,.61f),ice,true,pins[n]);
                for(int k=1;k<9;k++)Part(new V(sign*k*.46f,0,-.298f),new V(.055f,k%2==0?.26f:.15f,.08f),white,true,balance);
            }
            extraLoad=Group("Second brass mass",V.zero);extraLoad.SetParent(loads[0],false);
            Casing(V.zero,new V(.88f,.7f,.83f),extraLoad);
            Part(V.back*.46f,new V(.64f,.4f,.09f),gold,true,extraLoad);
            Disc(balance.position+V.back*.46f,.47f,brass,false).localRotation=Quaternion.Euler(90,0,0);
            V level=balance.position+new V(0,-.96f,-.72f);
            Part(level,new V(4.5f,.42f,.25f),navy);
            for(int k=0;k<9;k++)
                levelLights[k]=Part(level+new V((k-4)*.46f,0,-.16f),new V(.34f,.24f,.11f),deck,false).GetComponent<Renderer>();
        }

        float stampTimer;
        void DrawWaybill()
        {
            float pass=Freight==2||Done(5)?1:0;
            float t=SmoothStep(0,1,pass==1?1-Clamp01(handoff/.75f):0);
            V a=carts[1].position+carts[1].up*.63f,b=carts[0].position+carts[0].up*.63f;
            ticketCargo.position=V.Lerp(a,b,t)+V.up*Sin(t*PI)*1.25f;
            ticketCargo.rotation=Quaternion.Slerp(carts[1].rotation,carts[0].rotation,t);
        }
        float handoff;
        void DrawProjects(float dt)
        {
            for(int r=0;r<3;r++)for(int k=0;k<2;k++)
            {
                var mark=ringMarks[r,k];
                V center=mark.parent.rotation*V.forward*radius[r]*(k*2-1);
                bool overlap=false;
                for(int j=4;j<=6;j++)if(Dist(center,site[j])<9.5f&&(zone==j||workshop==j))overlap=true;
                mark.localPosition=V.MoveTowards(mark.localPosition,overlap&&!map&&moving!=9?V.down*.65f:V.zero,dt*2.4f);
            }
            if(workshop!=6&&!resetAsk)IntegrateBeam(dt);
            float opening=s.step[4]>0?1:0;
            for(int i=0;i<2;i++)
            {
                float target=workshop==4||moving==4?(i==0?gateL:gateR):opening;
                var leaf=leaves[i];V p=Ground(site[4]+new V(i==0?-4.6f:4.6f,0,5.45f))+V.back*.42f;
                leaf.position=V.MoveTowards(leaf.position,p+V.up*target*2.16f,dt*3);
                float height=Max(0,leaf.position.y-p.y)*(1-FinalMotion(4));
                for(int k=0;k<6;k++)
                {
                    var stream=flow[i*6+k];
                    float h=height*(.8f+.15f*Sin(phase*8+k*4+i));
                    stream.localScale=new V(.14f,Max(.001f,h),.08f);
                    stream.position=p+new V((k-2.5f)*.28f,.19f+h*.5f,-.1f);
                }
            }
            float angle=workshop==4||moving==4?ratchet:s.step[4]==2?90:0;
            wheelAngle=MoveTowardsAngle(wheelAngle,angle,dt*320);
            wheel.rotation=Quaternion.Euler(0,0,-wheelAngle);
            bool marked=Done(4)||workshop==4&&s.step[4]==2&&BrakeWindow;
            pawlLamp.sharedMaterial=Mat(marked?ice:gold,true);
            foreach(var segment in brakeArc)segment.sharedMaterial=Mat(marked?ice:gold,true);
            brakePin.position=wheel.position+V.back*.63f+V.up*(4.04f-.48f*(Done(4)?1:workshop==4||moving==4?lockDepth:0));
            for(int k=0;k<6;k++)
            {
                bool on=s.step[4]>=2||s.step[4]==1&&(workshop==4||moving==4)&&k<strokes;
                pumpLights[k].sharedMaterial=Mat(on?ice:deck,on);
            }
            float vane=workshop==5?lever:0;
            switchArm.rotation=Quaternion.Euler(0,0,Lerp(-37,37,vane));
            handleLamp.sharedMaterial=Mat(vane>.95f?ice:gold,true);
            if(workshop!=5){stampTimer=Max(0,stampTimer-dt);handoff=Max(0,handoff-dt);}
            stampHead.position=Ground(site[5]+new V(5.1f,0,1))+V.up*(2.75f-.83f*Sin(PI*stampTimer/.72f));
            for(int k=0;k<3;k++)
                routeLights[k].sharedMaterial=Mat(Done(5)||k<Freight?ice:k==Freight?gold:navy,k<=Freight);
            loads[0].localPosition=new V(-weightL,.61f,0);
            loads[1].localPosition=new V(weightR,.61f,0);
            float upper=s.step[6]>=2?1:moving==6&&s.step[6]==1?Progress:0;
            extraLoad.localPosition=V.up*(.43f+upper*.38f);
            extraLoad.localScale=new V(1,Max(.001f,upper),1);
            extraLoad.gameObject.SetActive(upper>0);
            for(int i=0;i<2;i++)
            {
                int d=i*2-1;
                float push=workshop==6||moving==6?(i==0?pinL:pinR):0;
                float free=s.step[6]==0?push:1;
                float locked=Done(6)?1:s.step[6]==3?push:0;
                pins[i].position=balance.position+new V(d*(4.73f-.48f*locked),1.14f*free*(1-locked),-.4f);
            }
            int dot=Clamp(4-RoundToInt(tilt*.29f),0,8);
            for(int k=0;k<9;k++)levelLights[k].sharedMaterial=Mat(k==dot?(Balanced||s.step[6]>=3?ice:gold):deck,k==dot);
        }

        void BridgeLabels()
        {
            void Flag(int n,string text)
            {
                int i=Driver(n);
                Label(ball[i].position+V.up*2.28f,Player(i)+" "+text,n==0?gold:ice,111);
            }
            if(workshop==4)
            {
                if(s.step[4]==0){Flag(0,"升闸 "+KeyFor(operatorA,0));Flag(1,"升闸 "+KeyFor(1-operatorA,0));}
                else if(s.step[4]==1)Flag(strokes%2,"压泵 "+KeyFor(Driver(strokes%2),2));
                else{Flag(0,"刹车 "+KeyFor(operatorA,3));Flag(1,"插销 "+KeyFor(1-operatorA,2));}
            }
            if(workshop==5)
            {
                int driver=Freight==1?1:0;
                Flag(driver,"开车 "+KeyFor(Driver(driver),driver==1?3:1));
                Flag(1-driver,"扳道 "+KeyFor(Driver(1-driver),driver==1?2:0));
            }
            if(workshop==6)
            {
                Flag(0,s.step[6]==0?"提左销":s.step[6]==3?"向右推":"左块 "+(LeftMass>1?"×2":"×1"));
                Flag(1,s.step[6]==0?"提右销":s.step[6]==3?"向左推":"右块 ×1");
            }
        }
    }
}
