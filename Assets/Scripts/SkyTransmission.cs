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
            readonly Transform[] punch=new Transform[2];
            readonly Transform[] clockTicks=new Transform[13],pistons=new Transform[2];
            Transform drawbar,signal,returnGuide,curtain;
            float beamRelease,click;
            void Transmission()
            {
                for(int k=0;k<3;k++)
                {
                    float mid=(radii[k]-8+(k==2?10:radii[k+1]+8))/2;
                    for(int d=-1;d<=1;d+=2)
                    {
                        Box(X(1.98f*d,mid,-.7f),X(.38f,11,1.1f),b.ochre,rotor[k]);
                        for(int n=-4;n<=4;n++)
                            Lamp(X(d*2.36f,mid+n,.92f),X(.19f,.37f,.13f),Cool,rotor[k]);
                    }
                }
                for(int i=0;i<2;i++)
                {
                    int d=i*2-1;
                    Assemble(4);
                    punch[i]=Box(P[4]+X(d*.27f,2.04f,5.76f),X(.28f,.36f,.16f),Metal);
                    for(int n=0;n<2;n++)
                    {
                        var wheelPos=X((n==0?-.36f:.36f),-.41f,.31f);
                        var hub=Disk(wheelPos,.22f,.21f,Dark,cars[i]);hub.localRotation=Quaternion.Euler(90,0,0);
                        var cap=Disk(wheelPos+V.back*.12f,.11f,.06f,b.brass,cars[i]);cap.localRotation=hub.localRotation;
                    }
                    Assemble(10);
                    V basePoint=P[10]+X(3*d,-.32f,.14f);
                    pistons[i]=Box(basePoint,X(.26f,2,.22f),b.brass);
                    for(int j=0;j<6;j++)
                    {
                        var p=P[10]+X(3.83f*d,.24f+j*.51f,.24f);
                        Box(p,X(.34f,.43f,.47f),Metal);
                        Lamp(p+U(.26f),X(.31f,.23f,.04f),Cool);
                    }
                }
                Assemble(4);
                var arch=P[4]+X(0,2.26f,6);
                for(int j=0;j<=12;j++)
                {
                    float a=(j-6)*6.5f;
                    var q=Quaternion.Euler(0,0,a);
                    clockTicks[j]=Box(arch-q*U(4.02f),X(.09f,.13f,j==6?.88f:.36f),j==6?Chalk:b.brass,null,j==6);
                    clockTicks[j].rotation=q;
                }
                // A static flight reference and the moving lead dot have the same depth plane.
                Assemble(5);
                var aim=P[5]+X(3.18f,-1,2.44f);
                returnGuide=Loop(aim,.22f,.035f,Chalk);
                returnGuide.rotation=Quaternion.Euler(0,0,90);
                for(int i=0;i<14;i++)
                {
                    float t=.76f*i/14;
                    Disk(P[5]+X(-4.64f,-1,.49f)+V.right*(.967f+9.02f*t)+U(6.29f*t-4.905f*t*t),.043f,.08f,b.ice,null,true);
                }
                assembly=null;
                var track=G("Swing link",At(46,30f));
                track.rotation=Quaternion.Euler(0,30f,0);
                drawbar=G("Counterbalanced gate",X(0,0,.13f),track);
                Box(U(1.1f),X(.27f,17.6f,2.2f),b.navy,drawbar,false,true);
                for(int i=-7;i<=7;i++)
                    Box(X(0,i,2.13f),X(.36f,.51f,.22f),b.ochre,drawbar);
                for(int d=-1;d<=1;d+=2)
                    Lamp(X(0,7.46f*d,1.01f),X(.32f,.21f,1.83f),Warm,drawbar);
                Assemble(10);
                signal=Box(P[10]+X(0,1.72f,6.7f),X(.92f,.62f,.42f),Paint(0),null,true);
                assembly=null;
                curtain=G("Upper station light",C+U(Summit));
                for(int d=-1;d<=1;d+=2)
                {
                    Box(X(d*3.81f,-1,1.92f),X(.52f,.81f,4.1f),b.ochre,curtain);
                    Lamp(X(d*3.81f,-1.43f,1.94f),X(.19f,.12f,3.78f),Chalk,curtain);
                }
                beamRelease=stage>9?1:0;
                FinishMachines();

            }
            void AnimateTransmission(float dt)
            {
                beamRelease=MoveTowards(beamRelease,stage>9?1:0,dt*.84f);
                drawbar.localPosition=U(.13f-.38f*Ease(beamRelease));
                drawbar.localRotation=Quaternion.Euler(0,0,-90*Ease(beamRelease));
                drawbar.gameObject.SetActive(beamRelease<1);
                for(int i=0;i<2;i++)
                {
                    int d=i*2-1;
                    ColorOf(punch[i],stage>4||stage==4&&run.progress>i*2?Cool:Metal,stage>4||stage==4&&run.progress>i*2);
                    pistons[i].localPosition=P[10]+X(d*3,-.28f+.38f*Sin(waterValue*.31f+i*PI),.22f);
                }
                ColorOf(signal,stage>10?Cool:Paint(next));
                if(stage==4)for(int i=0;i<13;i++)
                    if(i==1||i==11)ColorOf(clockTicks[i],beat==0?Chalk:Paint(beatOwner));
                curtain.gameObject.SetActive(ride>5.8f||opening>2);
                TickDetail(dt);
                if(click>0)click-=dt;
                if(Gate>=0&&click<=0){b.Tone(205,.1f);click=.21f;}
            }
        }
    }
}
