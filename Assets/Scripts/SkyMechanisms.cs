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
            int rear=-1,fly=-1,shot;
            float shotTime,previousX;
            bool clean;
            V back,front;
            static V Muzzle=>Site(5,X(-4.64f,-1,.49f));
            static V Axis5=>Basis(5)*V.right;
            float Hole=>stage!=5?1.38f:run.progress==0?1.38f:run.progress==1?1.13f:1.03f;
            V Target(float t)
            {
                int n=stage==5?run.progress:0;
                float a=t*(n==0?1.46f:n==1?1.69f:1.43f);
                return Site(5,X(3.18f,-1+(n==1?0:1.52f*Sin(a)),2.54f+(n==0?0:n==1?.94f*Sin(a):.38f*Cos(a)+.22f*Sin(a))));
            }
            bool InWindow=>V.Distance(projected.position,Site(5,X(3.18f,-1,2.44f)))<Hole-.544f;
            void SetHoop()
            {
                if(returnGuide)returnGuide.localScale=V.one*((Hole-MagnetRules.Radius-.064f)/.22f);
                hoop.position=Target(rigTime);hoop.localScale=V.one*Hole;
                projected.position=Target(rigTime+.76f);
                ColorOf(projected,InWindow?Cool:Warm);
            }
            void ResetShot(){boreLock.enabled=true;shot=0;rear=fly=-1;shotTime=0;clean=false;}
            void Freeze(int i)
            {
                if(!rb[i].isKinematic){rb[i].linearVelocity=rb[i].angularVelocity=V.zero;rb[i].isKinematic=true;}
            }
            void Shoot(float dt)
            {
                SetHoop();
                if(shot==0)
                {
                    int r=Near(Muzzle,.8f);
                    if(r<0||D(pos[1-r],Muzzle+Axis5)>.78f||!b.grounded[1-r]||poles[0]==poles[1])return;
                    rear=r;fly=1-r;shot=1;shotTime=0;
                    back=pos[r];front=pos[fly];Freeze(r);Freeze(fly);b.coupled=false;
                    Say("已吸合   /   后球 "+Who(r)+" 切极发射，向后移动可退出",550,1.2f);
                    return;
                }
                shotTime+=dt;
                if(shot==1)
                {
                    float f=Ease(shotTime/.26f);
                    rb[rear].position=V.Lerp(back,Muzzle,f);
                    rb[fly].position=V.Lerp(front,Muzzle+Axis5*.967f,f);
                    if(V.Dot(b.drive[rear],Axis5)<-.5f||flips[fly]||flips[rear]&&f<1)
                    {
                        rb[rear].isKinematic=rb[fly].isKinematic=false;ResetShot();
                        Say("退出发射槽   /   异极靠近，再由后球切极");return;
                    }
                    if(!flips[rear]||poles[0]!=poles[1])return;
                    float boost=MagnetRules.PairForce(false,V.Distance(rb[rear].position,rb[fly].position));
                    boreLock.enabled=false;
                    rb[fly].isKinematic=false;
                    rb[fly].linearVelocity=Basis(5)*new V(5.2f+boost*.63f,6.39f,0);
                    previousX=Offset(5,rb[fly].position).x;shotTime=0;shot=2;clean=false;b.Tone(182);Strike(vent,.81f);Pulse(Muzzle,Warm,2.13f,26);
                    return;
                }
                if(shot==2)
                {
                    V p=pos[fly],h=hoop.position;
                    V local=Offset(5,p),target=Offset(5,h);
                    if(previousX<target.x&&local.x>=target.x)
                    {
                        float error=new Vector2(p.y-h.y,local.z-target.z).magnitude;
                        if(proof)Debug.Log($"Sky flight crossing {p} ring {h} miss={error}");
                        clean=error+MagnetRules.Radius<=Hole-.035f;
                        ghost.position=p;ghost.gameObject.SetActive(!clean);
                        b.Tone(clean?990:160);Strike(lockBar,.75f);Pulse(h,clean?Cool:b.red,2.31f,29);
                        if(!clean)rb[fly].linearVelocity=Basis(5)*new V(-1.35f,1,0);
                    }
                    previousX=local.x;
                    if(shotTime<1.18f&&local.x<4.81f)return;
                    back=p;Freeze(fly);boreLock.enabled=true;shot=3;shotTime=0;
                    if(clean)Say("穿环成功   /   回收中",880,1);
                    else Say("红点是上次穿越位置，观察青点再发射",210,1.4f);
                    return;
                }
                float t=RecoveryT;
                float lift=.49f+.192f*Clamp01((1-t)*16);
                rb[fly].position=V.Lerp(back,Site(5,Recycle(t,clean)+U(lift)),Ease(shotTime/.25f));
                if(t<1)return;
                poles[fly]=-poles[rear];
                if(clean&&run.progress==2)
                {
                    rb[fly].isKinematic=rb[rear].isKinematic=false;ResetShot();Next();return;
                }
                if(clean)ProgressMark(run.progress+1);
                front=rb[fly].position;back=rb[rear].position;
                shot=1;shotTime=0;
            }

            readonly float[] cart={2,5},speed={0,0};
            static readonly float[,] starts={{2,5},{4,3},{5,5}};
            int Round=>stage==9?Clamp(run.progress,0,2):0;
            int Weight(int i)=>weights[Round,i];
            float Torque=>cart[0]*Weight(0)-cart[1]*Weight(1);
            void LoadOre()
            {
                settled=0;
                for(int i=0;i<2;i++){cart[i]=starts[Round,i];speed[i]=0;}
            }
            void DrawOre()
            {
                beam.localRotation=Quaternion.Euler(0,0,Clamp(Torque*1.4f,-9,9));
                for(int i=0;i<2;i++)
                {
                    cars[i].localPosition=X((i*2-1)*cart[i],0);
                    for(int k=0;k<3;k++)loads[i,k].gameObject.SetActive(k<Weight(i));
                    leads[i].gameObject.SetActive(false);
                }
            }
            void Balance(float dt)
            {
                for(int i=0;i<2;i++)
                {
                    int d=i*2-1;
                    float force=0;
                    for(int k=0;k<2;k++)
                    {
                        V p=Offset(9,pos[k]);float x=p.x*d;
                        if(x<.12f||x>7.35f||Abs(p.z+1.07f)>1.04f||!b.grounded[k])continue;
                        // Mechanical detents absorb sub-tile input drift on oblique tracks.
                        if(Abs(x-Round(x))<.16f)x=Round(x);
                        float dx=x-cart[i];
                        force-=poles[k]*19*dx/Pow(.65f+dx*dx,1.5f);
                    }
                    if(Abs(force)<.16f)force+=20*(RoundToInt(cart[i])-cart[i]);
                    speed[i]+=(force/Sqrt(Weight(i))-5*speed[i])*dt;
                    cart[i]=Clamp(cart[i]+speed[i]*dt,1,6);
                    if(cart[i]<=1||cart[i]>=6)speed[i]=0;
                }
                DrawOre();
                for(int k=0;k<2;k++)
                {
                    V p=Offset(9,pos[k]);int side=p.x<0?0:1;
                    if(Abs(p.z+1.07f)>1.04f||Abs(p.x)>7.35f)continue;
                    var lead=leads[k];lead.gameObject.SetActive(true);
                    V v=cars[side].position+U(.5f)-pos[k];
                    lead.position=pos[k]+v*.5f;lead.rotation=Quaternion.LookRotation(v);
                    lead.localScale=X(.056f,v.magnitude,.056f);ColorOf(lead,poles[k]<0?Cool:Warm);
                }
                bool level=Abs(Torque)<=.05f*Max(cart[0]*Weight(0),cart[1]*Weight(1))&&Abs(speed[0])<.2f&&Abs(speed[1])<.2f;
                settled=level?settled+dt:0;
                if(settled<1)return;
                if(run.progress==2)
                {
                    for(int i=0;i<2;i++)leads[i].gameObject.SetActive(false);
                    beam.localRotation=Quaternion.identity;Next();return;
                }
                ProgressMark(run.progress+1);LoadOre();Say("横梁锁定   /   下一批货物就位",760);
            }

            int next,failures;
            float waterValue,activeTime,resetTime,countdown;
            bool slow;
            void ResetWater()
            {
                waterValue=activeTime=resetTime=0;next=0;countdown=2;
                wheel.localRotation=Quaternion.identity;
                waterLine.localPosition=P[10]+X(0,1.78f,stage>10?-.25f:.16f);
            }
            void Water(float dt)
            {
                int a=Seated(10,0),z=Seated(10,1);
                if(resetTime>0)
                {
                    resetTime=Max(0,resetTime-dt);wheel.localRotation=Quaternion.Slerp(wheel.localRotation,Quaternion.identity,dt*14);
                    if(resetTime==0)ResetWater();
                    return;
                }
                if(a!=0||z!=1)
                {
                    if(waterValue>0)WaterError("离开轨道");else countdown=2;
                    return;
                }
                if(countdown>0)
                {
                    int before=CeilToInt(countdown*2);
                    countdown=Max(0,countdown-dt);
                    if(CeilToInt(countdown*2)!=before)b.Tone(countdown==0?810:380,.1f);
                    return;
                }
                if(waterValue>0)
                {
                    activeTime+=dt;waterValue-=dt*(slow?7:12);
                    if(waterValue<=0){WaterError("水车退回起点");return;}
                }
                if(flips[0]||flips[1])
                {
                    if(flips[1-next]){WaterError(flips[next]?"两人同时切极":"顺序错了，应由 "+Who(next)+" 切极");return;}
                    next=1-next;waterValue=Min(100,waterValue+10);b.Tone(next==0?660:550,.13f);
                    if(waterValue>=100&&activeTime>=4)
                    {
                        waterLine.localPosition=P[10]+X(0,1.78f,-.25f);Next();return;
                    }
                }
                wheel.localRotation=Quaternion.Euler(0,0,-waterValue*3.6f);
                waterLine.localPosition=P[10]+X(0,1.78f,.16f-.004f*waterValue);
            }
            void WaterError(string message)
            {
                failures++;next=0;waterValue=activeTime=0;resetTime=.65f;
                Say(message+"   /   复位后从 A 开始",156,2);
            }
        }
    }
}
