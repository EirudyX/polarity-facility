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
            readonly Transform[] clockGear=new Transform[2],pulleys=new Transform[2],gauge=new Transform[20];
            readonly Transform[] strikes=new Transform[4],sluices=new Transform[2];
            Transform bobHub,hoist,launchRod,launchPiston,plumb;
            void StopBox(V center,V size)
            {
                var t=G("Machine envelope",center);
                t.gameObject.AddComponent<BoxCollider>().size=size;
            }
            Transform Face(V p,float r,float thickness,Color c,Transform parent=null,bool glow=false)
            {
                var t=Disk(p,r,thickness,c,parent,glow);t.localRotation=Quaternion.Euler(90,0,0);return t;
            }
            Transform Pinion(V p,float r,Transform parent,int n)
            {
                var g=G("Reduction gear",p,parent);
                Face(V.zero,r*.83f,.21f,Dark,g);
                Face(V.back*.114f,r*.68f,.047f,Metal,g);
                Face(V.back*.15f,r*.54f,.045f,b.navy,g);
                Face(V.back*.22f,r*.24f,.15f,b.brass,g);
                Face(V.back*.313f,r*.105f,.086f,Chalk,g,true);
                for(int i=0;i<n;i++)
                {
                    var q=Quaternion.AngleAxis(i*360f/n,V.forward);
                    Box(q*U(.86f*r),X(2.9f*r/n,.18f,.27f*r),b.brass,g).localRotation=q;
                    if(i%2==0)
                        Box(q*U(.34f*r)+V.back*.191f,X(.082f,.055f,.51f*r),Metal,g).localRotation=q;
                }
                return g;
            }
            void PanelFeet(Transform g,V p,int d,float height)
            {
                Box(p+U(height*.5f),X(.76f,.82f,height),b.navy,g);
                for(int j=0;j<3;j++)
                {
                    V a=p+U(.23f+(height-.48f)*j/2);
                    Box(a,X(.98f,1,.29f),Metal,g);
                    Lamp(a+V.back*.512f,X(.62f,.045f,.074f),Cool,g);
                }
                for(int i=-1;i<=1;i++)
                    Line(p+X(i*.16f,-.446f,.48f),p+X(i*.16f,-.446f,height-.43f),.082f,i==0?b.brass:Metal,g);
                for(int i=0;i<4;i++)
                    Box(p+X(d*.49f,-.12f,.68f+.21f*i),X(.22f,.76f,.087f),b.brass,g);
            }
            void FinishMachines()
            {
                BuildFields();
                Assemble(4);ClockAssembly();
                Assemble(5);LauncherAssembly();BuildRecovery();
                Assemble(9);OreAssembly();
                Assemble(10);WaterAssembly();
                assembly=null;CabAssembly();
            }
            void ClockAssembly()
            {
                var g=G("Clockwork",P[4]);
                V c=X(0,2.45f,6);
                // Fixed graduated backplate, moving pendulum and exposed escapement.
                Box(X(0,3.06f,3.54f),X(8.94f,.29f,5.5f),b.navy,g);
                for(int i=0;i<36;i++)
                {
                    V Ray(int k)=>Quaternion.AngleAxis(-46+k*92f/36,V.forward)*V.down;
                    foreach(float r in new[]{3.61f,4.45f,5.48f})
                        Line(c+Ray(i)*r+V.forward*.29f,c+Ray(i+1)*r+V.forward*.29f,.085f,r==4.45f?b.ochre:Metal,g);
                    if(i%3==0)Face(c+Ray(i)*5.22f+V.forward*.29f,.082f,.08f,b.brass,g);
                }
                for(int d=-1;d<=1;d+=2)
                {
                    int i=(d+1)/2;
                    PanelFeet(g,X(4.43f*d,2.48f),d,6.56f);
                    clockGear[i]=Pinion(X(3.34f*d,2.39f,4.93f),.91f,g,18);
                    Pinion(X(2.14f*d,2.46f,5.49f),.47f,g,12);
                    Line(X(d*.9f,2.18f,6.4f),X(d*3.86f,2.18f,6.4f),.073f,Chalk,g,true);
                    for(int j=0;j<9;j++)Face(X(d*(1.2f+j*.36f),1.93f,.44f),.055f,.1f,Metal,g);
                    // Brass inlay connects each foot to its own side of the case.
                    Line(X(d*2,-.08f,.043f),X(d*2,.96f,.043f),.062f,b.brass,g);
                    Line(X(d*2,.96f,.043f),X(d*4.2f,.96f,.043f),.062f,b.brass,g);
                    Line(X(d*4.2f,.96f,.043f),X(d*4.2f,1.62f,.043f),.062f,b.brass,g);
                    for(int j=0;j<28;j++)
                    {
                        var q=Quaternion.Euler(0,j*360f/28,0);
                        Box(X(i*4-2,-1)+q*X(0,1.08f,.064f),X(.136f,.175f,.063f),j%7==0?b.ochre:Metal,g).localRotation=q;
                    }
                    Disk(X(i*4-2,-1)+U(.13f),.61f,.035f,Dark,g);
                    for(int j=0;j<5;j++)
                        Box(X(d*(4.04f+.34f*j),-1,.022f),X(.154f,.93f,.036f),b.ochre,g).localRotation=Quaternion.Euler(0,d*32,0);
                }
                bobHub=Pinion(c+V.back*.44f,.64f,g,16);
                Face(U(-4.8f),.84f,.68f,Dark,arm);
                Face(X(0,-.36f,-4.8f),.756f,.09f,b.brass,arm);
                Face(X(0,-.55f,-4.8f),.37f,.14f,Metal,arm);
                Face(X(0,-.635f,-4.8f),.19f,.09f,Dark,arm);
                for(int i=0;i<4;i++)
                    strikes[i]=Face(X((i-1.5f)*.48f,1.52f,.53f),.126f,.08f,Metal,g);
            }
            void LauncherAssembly()
            {
                var g=G("Pneumatic catapult",P[5]+X(0,-1));
                Box(X(-5.99f,0,.64f),X(1.12f,2.5f,1.28f),b.navy,g,false,true);
                for(int i=0;i<7;i++)
                    Box(X(-6.42f+i*.155f,0,1.29f),X(.082f,2.15f,.14f),i%2==0?Metal:b.brass,g);
                launchPiston=Box(X(-5.31f,0,.48f),X(.14f,1.33f,.81f),b.ochre,g);
                for(int d=-1;d<=1;d+=2)
                {
                    for(int k=0;k<12;k++)
                        Box(X(-5.15f+k*.248f,d*.87f,.106f),X(.18f,.31f,.205f),k%3==0?b.ochre:Metal,g);
                    for(int k=0;k<22;k++)
                        Box(X(-5.02f+k*.49f,d*2.25f,.029f),X(.071f,k%5==0?.56f:.21f,.048f),Dark,g);
                    PanelFeet(g,X(5.72f,d*1.87f),d,3.35f);
                    PanelFeet(g,X(3.18f,d*3.49f),d,4.92f);
                    StopBox(g.position+X(3.18f,d*3.49f,2.35f),X(1.13f,1.07f,4.75f));
                    StopBox(g.position+X(5.72f,d*1.87f,1.66f),X(.98f,1,3.4f));
                    pulleys[(d+1)/2]=Pinion(X(3.18f,d*3.49f-.49f,4.78f),.42f,g,12);
                    for(int k=0;k<8;k++)
                        Box(X(d*6.81f,-1.68f+k*.48f,.026f),X(.75f,.095f,.04f),b.brass,g);
                }
                for(int i=0;i<=8;i++)
                {
                    Line(X(5.59f,-1.65f+i*.4125f,.21f),X(5.59f,-1.65f+i*.4125f,3.04f),.039f,Metal,g);
                    Line(X(5.58f,-1.69f,.22f+i*.35f),X(5.58f,1.69f,.22f+i*.35f),.039f,Metal,g);
                }
                Box(X(3.18f,0,4.98f),X(.42f,7,.22f),Metal,g);
                Lamp(X(2.96f,0,4.99f),X(.053f,6.96f,.072f),Cool,g);
                hoist=Box(V.zero,X(.85f,.62f,.46f),b.ochre);
                launchRod=Box(V.zero,X(.096f,.096f,1),b.brass);
                for(int i=0;i<24;i++)
                {
                    var q=Quaternion.Euler(0,15*i,0);
                    Box(q*X(0,1.113f),X(.238f,.133f,.24f),i%3==0?b.ochre:Metal,hoop).localRotation=q;
                    for(int d=-1;d<=1;d+=2)
                        Disk(q*X(0,1.113f,d*.13f),.036f,.052f,Dark,hoop);
                }
                Box(X(-.38f,0,.016f),X(2.25f,1.33f,.022f),b.navy,g);
                for(int i=-1;i<=1;i++)for(int j=-1;j<=1;j+=2)
                    Line(X(-.66f+i*.65f,j*.36f,.065f),X(-.21f+i*.65f,0,.065f),.074f,Warm,g,true);
            }
            void OreAssembly()
            {
                var g=G("Counterweight cradle",P[9]);
                Box(X(0,1.4f,.145f),X(14.48f,1.84f,.29f),b.navy,g);
                for(int d=-1;d<=1;d+=2)
                {
                    PanelFeet(g,X(7.18f*d,1.4f),d,2.73f);
                    Line(X(1.1f*d,1.54f,.25f),X(0,1.54f,1.98f),.31f,Metal,g);
                    Box(X(0,d*.46f,.22f),X(13.57f,.097f,.091f),b.brass,beam);
                    Box(X(0,d*.51f,-.21f),X(13.56f,.143f,.19f),b.navy,beam);
                    for(int k=0;k<12;k++)
                    {
                        float at=.67f+k*.51f;
                        Line(X(d*at,-.45f,-.22f),X(d*(at+.47f),-.45f,-.51f),.076f,Metal,beam);
                        Box(X(d*at,-1.06f,.076f),X(.06f,.44f,.053f),b.brass,g);
                        Box(X(d*at,-2.04f,.045f),X(.32f,.11f,.06f),Metal,g);
                        Box(X(d*at,.4f,.046f),X(.31f,.18f,.063f),Dark,g);
                    }
                    int index=(d+1)/2;
                    for(int z=-1;z<=1;z+=2)
                    {
                        Box(X(0,z*.528f,.68f),X(1.2f,.104f,.164f),Dark,cars[index]);
                        Box(X(z*.604f,0,.58f),X(.08f,1.05f,.56f),Metal,cars[index]);
                        for(int k=0;k<3;k++)
                        {
                            Transform crate=loads[index,k];
                            Box(X(.34f*z,0,.03f),X(.09f,1.06f,1.06f),b.brass,crate);
                            Box(X(0,-.513f,.32f*z),X(.76f,.06f,.09f),b.ochre,crate);
                        }
                    }
                    Box(X(6.56f*d,0,.43f),X(.2f,1.13f,.52f),Dark,beam);
                    for(int k=0;k<4;k++)
                        Box(X(d*(6.53f+.069f*k),0,.44f),X(.038f,1.02f,.41f),b.brass,beam);
                }
                Face(X(0,.71f,1.95f),.46f,.36f,Dark,g);
                Face(X(0,.49f,1.95f),.35f,.12f,b.brass,g);
                for(int k=-7;k<=7;k++)
                {
                    var q=Quaternion.AngleAxis(k*3,V.forward);
                    Box(X(0,.34f,1.95f)-q*U(1.38f),X(.053f,.12f,.23f),k==0?Cool:Metal,g,k==0).localRotation=q;
                }
                plumb=G("Inclinometer",X(0,.28f,1.95f),g);
                Box(U(-.72f),X(.085f,.1f,1.42f),b.brass,plumb);
                Face(U(-1.29f),.148f,.105f,Warm,plumb,true);
                needle.gameObject.SetActive(false);
            }
            void WaterAssembly()
            {
                var g=G("Twin sluices",P[10]);
                for(int d=-1;d<=1;d+=2)
                {
                    PanelFeet(g,X(d*4.16f,1.9f),d,4.4f);
                    Line(X(4.16f*d,1.95f,4.02f),X(2.96f*d,2.41f,5.65f),.26f,Metal,g);
                    var q=G("Return crank",X(d*3.95f,1.28f,3.43f),g);
                    sluices[(d+1)/2]=Pinion(V.zero,.83f,q,18);
                    for(int k=0;k<5;k++)
                    {
                        var p=X(d*(3.61f+.2f*k),1.67f,.77f);
                        Disk(p,.124f,1.46f,Metal,g);Disk(p+U(.61f),.15f,.21f,b.brass,g);
                    }
                    Box(X(3*d,-.33f,.069f),X(.72f,1.1f,.12f),Dark,g);
                    for(int j=0;j<10;j++)Box(X(3*d,-1.97f+.128f*j,.059f),X(1.62f,.07f,.053f),Metal,g);
                    for(int k=-1;k<=1;k+=2)Box(X(d*3+k*1.1f,-1.4f,.07f),X(.094f,1.4f,.085f),b.ochre,g);
                }
                foreach(float r in new[]{.76f,2.35f,2.58f,3.12f})
                    b.Hoop(GearPlane(wheel),V.zero,r,.125f,r>2.45f?b.brass:Metal,false,48);
                Face(V.zero,.76f,1.36f,Dark,wheel);
                Face(V.back*.71f,.59f,.21f,Metal,wheel);
                Face(V.back*.84f,.4f,.17f,b.brass,wheel);
                Face(V.back*.95f,.2f,.128f,Cool,wheel,true);
                for(int j=0;j<20;j++)
                {
                    var q=Quaternion.AngleAxis(j*18,V.forward);
                    Face(q*U(2.38f)+V.back*.12f,.083f,.085f,Dark,wheel);
                    Box(q*U(2.84f)+V.back*.54f,X(.54f,.07f,.15f),b.navy,wheel).localRotation=q;
                    gauge[j]=Box(X(-3.33f+j*.35f,.482f,.354f),X(.287f,.17f,.39f),Dark,g);
                }
                Box(X(0,.54f,.365f),X(7.14f,.185f,.611f),b.navy,g);
                for(int j=0;j<8;j++)
                    Box(X(0,2.96f,.24f+(.12f*j)),X(7.19f,.21f,.092f),j%2==0?b.blue:Cool,g,true);
            }
            Transform GearPlane(Transform parent)
            {
                Transform t=G("Rim",V.zero,parent);t.localRotation=Quaternion.Euler(90,0,0);return t;
            }
            void CabAssembly()
            {
                for(int d=-1;d<=1;d+=2)
                {
                    for(int k=-4;k<=4;k++)
                    {
                        Box(X(2.77f*d,.56f*k,.8f),X(.26f,.41f,1.21f),b.navy,cab);
                        Box(X(2.58f*d,.56f*k,1.51f),X(.25f,.31f,.08f),b.ochre,cab);
                        Box(X(.56f*k,-2.74f,.76f),X(.33f,.25f,.74f),Dark,cab);
                    }
                    for(int j=-1;j<=1;j+=2)
                    {
                        Disk(X(d*2.66f,j*2.64f,1.94f),.163f,3.76f,Metal,cab);
                        Disk(X(d*2.66f,j*2.64f,3.52f),.239f,.21f,b.brass,cab);
                        Line(X(2.68f*d,2.65f*j,3.6f),X(2.68f*d,2.65f*j,9.8f),.067f,Dark,cab);
                    }
                    Lamp(X(2.61f*d,0,1.52f),X(.08f,4.98f,.08f),Warm,cab);
                    Disk(X(d*3.46f,0,1.3f),.65f,2.7f,Metal,cab);
                    for(int k=0;k<5;k++)Disk(X(d*3.46f,0,.44f+k*.39f),.7f,.14f,b.brass,cab);
                }
                for(int j=0;j<36;j++)
                {
                    var q=Quaternion.Euler(0,10*j,0);
                    Box(q*X(0,2.03f,.033f),X(.18f,.2f,.04f),Dark,cab).localRotation=q;
                }
            }
            void TickDetail(float dt)
            {
                if(!bobHub)return;
                PumpVisuals();
                bobHub.localRotation=arm.localRotation;
                for(int i=0;i<2;i++)
                {
                    clockGear[i].localRotation=Quaternion.Euler(0,0,arm.localEulerAngles.z*(i==0?1:-1));
                    pulleys[i].localRotation=Quaternion.Euler(0,0,hoop.position.y*67);
                    sluices[i].localRotation=Quaternion.Euler(0,0,waterValue*11.4f);
                }
                plumb.localRotation=Quaternion.Euler(0,0,Clamp(Torque*2.6f,-21,21));
                for(int i=0;i<4;i++)ColorOf(strikes[i],stage>4||stage==4&&run.progress>i?Cool:Dark,stage>4||stage==4&&run.progress>i);
                hoist.position=hoop.position+U(5.01f-hoop.position.y);
                float h=4.88f-hoop.position.y-Hole*1.14f;
                launchRod.position=hoist.position-U(.13f+h/2);launchRod.localScale=X(.1f,.1f,Max(.04f,h));
                launchPiston.localPosition=X(-5.31f-(shot==1?.17f:0),0,.48f);
                for(int i=0;i<20;i++)
                {
                    bool live=stage>10||waterValue>=5*(i+1);
                    ColorOf(gauge[i],live?Cool:Dark,live);
                }
            }
        }
    }
}
