using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;

namespace PolarityFacility
{
    public sealed partial class BackPlatform
    {
        sealed partial class Sky
        {
            // Everything in this mesh stays outside the collision system. All raised
            // equipment sits beyond the fences. Grates and numbers are flush decals.
            void ServiceBay(int h,int index)
            {
                Works w=new Works();
                var flat=Quaternion.identity;
                int ring=h<4?0:h<8?1:2;
                Color32 light=Transport[ring];
                for(int side=-1;side<=1;side+=2)
                {
                    for(int end=-1;end<=1;end+=2)
                    {
                        var p=X(side*7.55f,8.43f*end);
                        w.Block(p+U(.034f),X(2.48f,.73f,.018f),Soot,flat);
                        for(int j=-6;j<=6;j++)w.Block(p+X(j*.18f,0,.067f),X(.096f,.62f,.029f),Rib,flat);
                        w.Block(p+X(0,-end*.43f,.02f),X(2.48f,.069f,.02f),Copper,flat);
                        w.Block(p+X(side*1.02f,-end*.79f,.018f),X(.4f,.34f,.03f),Coal,flat);
                        var lamp=X(side*6.03f,9.55f*end);
                        w.Block(lamp-U(2.57f),X(.7f,.82f,5.5f),Rib,flat);
                        w.Block(lamp+U(.58f),X(.42f,.45f,1.6f),Coal,flat);
                        for(int j=-1;j<=1;j+=2)
                            w.Block(lamp+X(j*.29f,0,1.21f),X(.07f,.46f,1.58f),Copper,flat);
                        w.Block(lamp+U(1.41f),X(.39f,.48f,.87f),end>0?Amber:light,flat);
                        w.Block(lamp+U(1.96f),X(.86f,.82f,.23f),Rib,flat);
                        w.Block(lamp+U(2.13f),X(.59f,.58f,.16f),Oxide,flat);
                        for(int j=0;j<4;j++)
                            w.Block(lamp+U(.99f+j*.27f),X(.53f,.53f,.045f),Coal,flat);
                        // Suspended water and electrical lines. Sag in short catenary spans.
                        for(int j=0;j<3;j++)
                        {
                            V start=X(0,(9.7f+.18f*j)*end,-.55f);
                            for(int m=1;m<=10;m++)
                            {
                                float t=m*.1f;
                                V point=X(6*side*t,(9.7f+j*.18f)*end,-.55f-(1+.42f*j)*Sin(t*PI));
                                w.Bar(start,point,.083f,.083f,j==1?Oxide:Soot);
                                start=point;
                            }
                        }
                    }
                    for(int j=0;j<3;j++)
                    {
                        V a=X(-8.45f,side*(9.47f+.51f*j),-.62f-j*.49f);
                        w.Pipe(a,a+V.right*16.9f,.226f,j==1?Oxide:Rib,12);
                        for(int k=0;k<=8;k++)
                            w.Pipe(a+V.right*(k*2),a+V.right*(k*2+.15f),.29f,Copper);
                    }
                    w.Block(X(side*8.48f,0,.012f),X(.055f,14.5f,.012f),Copper,flat);
                    for(int j=-3;j<=3;j++)
                    {
                        var p=X(side*8.71f,j*2.14f);
                        w.Block(p+U(.017f),X(.28f,.52f,.02f),Coal,flat);
                        w.Block(p+U(.032f),X(.14f,.36f,.014f),j%2==0?light:Tin,flat);
                    }
                    for(int j=-4;j<=4;j++)
                        w.Block(X(1.25f*j,8.4f*side,.013f),X(.96f,.083f,.016f),Oxide,flat);
                }
                // Wide, interrupted paint strokes, numbered in the order of travel.
                void Digit(float x,int value)
                {
                    int segments=new[]{63,6,91,79,102,109,125}[value];
                    for(int j=0;j<7;j++)
                    {
                        if((segments&(1<<j))==0)continue;
                        bool across=j==0||j==3||j==6;
                        float dx=across?0:j<3?.49f:-.49f;
                        float z=across?(j==0?.89f:j==3?-.89f:0):(j==1||j==5?.45f:-.45f);
                        w.Block(X(x+dx+.68f,-6.16f+z,.031f),across?X(.86f,.21f,.02f):X(.22f,.76f,.02f),Rib,flat);
                    }
                }
                Digit(-5.86f,0);Digit(-4.46f,index+1);
                for(int j=0;j<3;j++)
                {
                    w.Block(X(-6.29f,-6.74f+j*.56f,.032f),X(.31f,.34f,.015f),j<=ring?Oxide:Tin,flat);
                    w.Block(X(6.5f-j*.54f,-6.65f,.032f),X(.21f,1.92f,.015f),Oxide,Yaw(24));
                }
                var root=w.Upload(this,"Post office line • "+(index+1),P[h]);
                root.rotation=Basis(h);
            }
            float factoryClock;
            void FoundryTick(float dt)
            {
                factoryClock+=dt;
                float Feed(int k)=>stage>locks[k]?1:Gate==k?Ease(sync/2.98f):0;
                iron.SetVector("_Relay",new Vector4(Feed(0),Feed(1),Feed(2),0));
                iron.SetFloat("_Cycle",factoryClock);
                for(int k=0;k<blades.Length;k++)
                    blades[k].Rotate(V.up,dt*(7+5*(k%3)+Feed(2)*37)*(k%2==0?1:-1));
            }
        }
    }
}
