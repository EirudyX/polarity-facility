using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;

namespace PolarityFacility
{
    public sealed partial class BackPlatform
    {
        sealed partial class Sky
        {
            Transform arm,bob,hoop,projected,ghost,beam,wheel,waterLine,needle;
            readonly Transform[] feet=new Transform[2],cars=new Transform[2];
            readonly Transform[,] loads=new Transform[2,3];
            readonly Transform[] signals=new Transform[6], teeth=new Transform[20];
            readonly Transform[] leads=new Transform[2],tracks=new Transform[2];
            readonly int[,] weights={{1,1},{2,1},{2,3}};
            static V Foot(int i)=>Site(4,X(i*4-2,-1));
            static V Port(int h,int i)=>Site(h,h==10?X(i*6-3,-1.4f):LastTrain.Switches[(h==1?4:14)+i]);
            static V Slot(int i)=>Site(1,X(4.82f,LastTrain.Slot(i),.45f));
            void BuildMachines()
            {
                Assemble(10);
                for(int i=0;i<2;i++)
                {
                    int k=i+4;
                    V p=P[10]+X(i*6-3,-1.4f);
                    Box(p+U(.02f),X(2.55f,1.68f,.026f),Dark);
                    for(int d=-1;d<=1;d+=2)
                        Lamp(p+X(d*1.21f,0,.048f),X(.065f,1.67f,.04f),Paint(i));
                    signals[k]=Lamp(p+X(0,.78f,.063f),X(2.41f,.1f,.072f),Chalk);
                    Box(p+U(.054f),X(.12f,1,.03f),b.ochre);
                }
                Assemble(4);
                var frame=P[4]+X(0,2.45f);
                for(int i=0;i<2;i++)
                {
                    int d=i*2-1;
                    Box(frame+X(d*4.5f,0,3.2f),X(.38f,.54f,6.4f),Metal,null,false,true);
                    V pad=P[4]+X(i*4-2,-1);
                    Disk(pad,1.17f,.07f,Dark);
                    feet[i]=Disk(pad+U(.09f),1,.12f,Paint(i),null,true);
                    Loop(pad+U(.17f),.76f,.048f,Chalk);
                    for(int j=0;j<=10;j++)
                    {
                        float t=j/10f;
                        Lamp(pad+X((t-.5f)*1.22f,-1.52f+Sin(t*PI)*.78f,.04f),X(.085f,.12f,.044f),Chalk);
                    }
                }
                Box(frame+U(6.26f),X(9.6f,.75f,.45f),b.brass);
                Lamp(frame+U(.026f),X(.25f,2,.04f),Chalk);
                arm=G("Escapement",frame+U(6));
                Box(U(-2.42f),X(.15f,.26f,4.84f),b.brass,arm);
                bob=Disk(X(0,-.43f,-4.8f),.64f,.13f,Paint(0),arm,true);
                bob.localRotation=Quaternion.Euler(90,0,0);
                Box(frame+U(.37f),X(9,1.78f,.74f),Dark);
                StopBox(frame+U(1.36f),X(9.35f,1.82f,2.72f));
                Assemble(5);
                V launch=P[5]+X(0,-1);
                Box(launch+X(-5.4f,0,.54f),X(.3f,2.24f,1.08f),Metal,null,false,true);
                for(int d=-1;d<=1;d+=2)
                {
                    Box(launch+X(-3.72f,d*.77f,.12f),X(3.28f,.14f,.26f),b.brass);
                    Lamp(launch+X(.15f,d*1.86f,.04f),X(11.3f,.065f,.05f),Cool);
                }
                StopBox(launch+X(5.76f,0,1.69f),X(.48f,3.52f,3.38f));
                hoop=Loop(launch,1,.083f,Warm);hoop.rotation=Quaternion.Euler(0,0,90);
                projected=Disk(launch,.22f,.045f,Cool,null,true);
                ghost=Disk(launch,.15f,.08f,b.red,null,true);ghost.gameObject.SetActive(false);
                for(int i=0;i<2;i++)Loop(launch+X(-4.64f+i*1.02f,0,.056f),.53f,.045f,i==0?Warm:Cool);
                Assemble(9);
                V w=P[9];
                beam=G("Balance",w+X(0,1.4f,1.95f));
                Box(V.zero,X(13.6f,1.13f,.36f),Metal,beam);
                Box(w+X(0,1.4f,.93f),X(.65f,1.36f,1.86f),b.brass);
                StopBox(w+X(0,1.4f,1.3f),X(14.54f,1.91f,2.7f));
                needle=Box(U(-.86f),X(.12f,.24f,1.65f),Warm,beam,true);
                Line(w+X(0,.86f,.04f),w+X(0,-2,.04f),.075f,Chalk,null,true);
                for(int i=0;i<2;i++)
                {
                    int d=i*2-1;
                    tracks[i]=Box(w+X(d*3.58f,-1.07f,.025f),X(6.72f,1.68f,.039f),Dark);
                    for(int j=1;j<=6;j++)
                    {
                        Lamp(X(j*d,0,.23f),X(.085f,.96f,.08f),Warm,beam);
                        Lamp(w+X(j*d,-1.07f,.06f),X(.059f,1.48f,.038f),Chalk);
                    }
                    cars[i]=G("Ore wagon",V.zero,beam);
                    Box(U(.47f),X(1.18f,.92f,.48f),b.ochre,cars[i]);
                    Lamp(X(0,-.47f,.47f),X(.47f,.06f,.36f),b.red,cars[i]);
                    leads[i]=Lamp(w,X(.052f,1,.052f),Cool);
                    for(int k=0;k<3;k++)loads[i,k]=Box(U(.93f+.42f*k),X(.82f,.7f,.36f),Metal,cars[i]);
                }
                Assemble(10);
                V water=P[10]+X(0,1.78f);
                wheel=G("Ratchet",water+U(3.28f));
                Loop(V.zero,2.86f,.14f,b.brass,wheel,true);
                for(int i=0;i<20;i++)
                {
                    var q=Quaternion.Euler(0,0,18*i);
                    teeth[i]=Box(q*U(2.86f),X(.61f,1,.43f),Paint(i%2),wheel,true);
                    teeth[i].localRotation=q;
                    if(i%2==0)Line(V.zero,q*U(2.78f),.13f,Metal,wheel);
                }
                waterLine=Box(water+U(.16f),X(7,1.76f,.29f),b.blue,null,true);
                Box(water+U(.34f),X(6.8f,.64f,.68f),Dark);
                StopBox(water+U(1.55f),X(9.48f,2.5f,3.1f));
                Lamp(water+U(6.61f),X(.3f,.56f,.58f),Warm);
                assembly=null;
            }
            int Seated(int h,int i)
            {
                var p=Port(h,i);int id=Near(p,1.13f);
                int k=h==1?i:h==8?i+2:i+4;
                ColorOf(signals[k],id<0?Chalk:poles[id]>0?b.red:b.blue);
                return id;
            }
            bool clockLive,air,attempt;
            float phase,settled,rigTime,deliveryTime;
            int beat,beatOwner;
            void ResetMachines()
            {
                clockLive=air=attempt=false;
                phase=settled=rigTime=deliveryTime=0;beat=0;
                ghost.gameObject.SetActive(false);
                ResetShot();LoadOre();ResetWater();
                SetHoop();DrawOre();
                arm.localRotation=Quaternion.identity;
            }
            void MachineStep(float dt)
            {
                rigTime+=dt;
                switch(stage)
                {
                    case 1:case 8:OriginalRoom(dt);break;
                    case 4:Clock(dt);break;
                    case 5:Shoot(dt);break;

                    case 9:Balance(dt);break;
                    case 10:Water(dt);break;
                }
            }
            void OriginalRoom(float dt)
            {
                bool office=stage==1;
                bool complete=office?(run.progress&9)==9:run.progress==3;
                int value=rooms.RunRoom(office,rb,b.grounded,poles,b.drive,dt,complete);
                if(office)SetFields(!complete);
                if(value!=run.progress)
                {
                    ProgressMark(value);
                    if(!office&&value!=3)Say("一端已签收，掉头时切换主线圈",660);
                    if(office&&(value&9)!=9)Say((value&9)==0?"信落在铜格中，试试让两段同向偏转":"一封已送达，切换两段线圈",660);
                }
                if(complete)
                {
                    deliveryTime+=dt;
                    if(deliveryTime>=.72f){deliveryTime=0;Next();}
                }
            }
            const float Half=2.38f;
            float Error=>phase-Half*.5f;
            void Clock(float dt)
            {
                int actor=run.progress%2,other=1-actor;
                bool On(int i)=>D(pos[i],Foot(i))<1.09f&&b.grounded[i];
                for(int i=0;i<2;i++)
                {
                    feet[i].position=Foot(i)+U(On(i)?.047f:.1f);
                    if(On(i)&&b.drive[i]==V.zero)rb[i].AddForce(MagnetRules.Planar(Foot(i)-pos[i])*44f,ForceMode.Acceleration);
                }
                if(!clockLive)
                {
                    if(!On(0)||!On(1))return;
                    clockLive=true;phase=0;beat=0;attempt=false;
                }
                phase+=dt;
                if(phase>=Half)
                {
                    phase-=Half;beat++;beatOwner=actor;attempt=false;air=false;
                    if(!On(0)||!On(1)){clockLive=false;return;}
                    b.Tone(actor==0?600:780);
                }
                float swing=Cos(phase*PI/Half)*(beat%2==0?1:-1);
                arm.localRotation=Quaternion.Euler(0,0,39*swing);
                ColorOf(bob,beat==0?Chalk:Paint(beatOwner));
                if(beat==0||attempt)return;
                if(!On(other))
                {
                    attempt=true;air=false;Say("另一人需要留在原板上",185,1);return;
                }
                if(jumped[actor]&&D(pos[actor],Foot(actor))<1.09f)air=true;
                if(!air||!b.grounded[actor])return;
                air=false;attempt=true;
                if(!On(actor)||Abs(Error)>(run.progress<2?.24f:.18f))
                {
                    Say(!On(actor)?"落回自己的板":Error<0?"落早了，稍晚一点起跳":"落晚了，提前起跳",190,1.12f);return;
                }
                if(run.progress==3){Next();return;}
                ProgressMark(run.progress+1);Say("命中   /   下一趟换人",880,.72f);
            }
        }
    }
}
