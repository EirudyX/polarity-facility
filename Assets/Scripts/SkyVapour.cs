using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;

namespace PolarityFacility
{
    public sealed partial class BackPlatform
    {
        sealed partial class Sky
        {
            // One dynamic mesh, expanded towards each camera in the vertex shader.
            // Types: point light, steam, horizontal ripple, ember.
            readonly List<V> motes=new List<V>(3072);
            readonly List<Vector4> corners=new List<Vector4>(3072),kinds=new List<Vector4>(3072);
            readonly List<Color32> tints=new List<Color32>(3072);
            readonly List<int> quads=new List<int>(4608);
            struct Spark
            {
                public V p,velocity;
                public Color color;
                public float born,duration,size;
                public int kind;
            }
            readonly Spark[] sparks=new Spark[180];
            int cursor;
            Mesh steam;
            Material vapour;
            void StartSteam()
            {
                var g=G("Steam, sparks and magnetic wakes",V.zero);
                steam=new Mesh{name="Steam and induction"};
                steam.MarkDynamic();b.trackMeshes.Add(steam);
                vapour=new Material(Resources.Load<Shader>("SkyVapour"));
                g.gameObject.AddComponent<MeshFilter>().sharedMesh=steam;
                var mr=g.gameObject.AddComponent<MeshRenderer>();
                mr.sharedMaterial=vapour;mr.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            void Sprite(V point,float x,float y,Color color,float opacity,int kind=0,float noise=0)
            {
                if(opacity<=.003f)return;
                int a=motes.Count;
                color.a=opacity;
                for(int i=0;i<4;i++)
                {
                    motes.Add(point);tints.Add(color);
                    corners.Add(new Vector4(i==0||i==3?-1:1,i<2?-1:1,x,y));
                    kinds.Add(new Vector4(kind,noise,0,0));
                }
                quads.Add(a);quads.Add(a+1);quads.Add(a+2);
                quads.Add(a);quads.Add(a+2);quads.Add(a+3);
            }
            void Pulse(V point,Color color,float size,int count=14)
            {
                for(int i=0;i<=count;i++)
                {
                    float f=Repeat(i*.618f+elapsed,1);
                    sparks[cursor++%sparks.Length]=new Spark{
                        p=point,velocity=Yaw(137*i+elapsed*41)*X(0,size*(.4f+f),size*(.6f+.64f*Sin(i*2))),
                        color=i>0&&i%3==0?Chalk:color,kind=i==0?2:3,
                        size=size,born=elapsed,duration=i==0?.49f:.27f+.56f*f};
                }
            }
            void Pressure(V source,float strength,float seed)
            {
                for(int i=0;i<6;i++)
                {
                    float t=Repeat(i/6f+factoryClock*.34f+seed,1);
                    V drift=X(Sin(t*4+seed)*t*1.1f,t*.83f,3.4f*t);
                    float scale=.56f+1.98f*t;
                    Sprite(source+drift,scale,scale*1.2f,new Color(.64f,.8f,.87f),
                        strength*Sin(t*PI)*.39f,1,t*.68f+i*4.7f);
                }
            }
            void PaintSteam()
            {
                motes.Clear();corners.Clear();kinds.Clear();tints.Clear();quads.Clear();
                Color honey=new Color(1,.53f,.18f);
                bool wide=sizes[0]>22||overview>.3f;
                foreach(int h in practiceIds)
                {
                    if(!wide&&D(P[h],pos[0])>28&&D(P[h],pos[1])>28)continue;
                    for(int d=-1;d<=1;d+=2)
                    {
                        V a=Site(h,X(d*6.03f,9.31f,1.44f));
                        Sprite(a,1.66f,1.69f,honey,.52f);
                        Sprite(a,3.28f,.1f,Warm,.24f);
                        Pressure(Site(h,X(d*7.45f,8.42f,.23f)),.6f*(.58f+.42f*Sin(factoryClock+h+d)),h+d);
                    }
                }
                if(wide)
                {
                    for(int k=0;k<64;k++)
                    {
                        var p=At(127+(k%3)*17,k*5.625f)-U(k%5*2.5f);
                        Sprite(p,12,9,k%3==0?Cool:honey,.21f+.05f*Sin(k+factoryClock));
                        if(k%4==1)Sprite(At(23,k*5.625f)-U(7),7,7,k%3==1?honey:Cool,.17f);
                    }
                    for(int k=0;k<3;k++)
                    {
                        float radius=k==2?24:radii[k]-15.5f;
                        var center=rotor[k].TransformPoint(X(0,radius,1));
                        bool active=k==Gate||stage>locks[k];
                        Sprite(center,active?13:7,active?10:6,k==Gate?Warm:Cool,active?.43f:.12f);
                    }
                    Sprite(C+U(4),14,14,new Color(.47f,.88f,1),.36f);
                }
                if(Gate>=0)
                {
                    float radius=Gate==2?24:radii[Gate]-15.5f;
                    var p=rotor[Gate].TransformPoint(X(0,radius,1));
                    for(int d=-1;d<=1;d+=2)
                    {
                        Sprite(p+rotor[Gate].right*2.3f*d,2,2,Warm,.5f);
                        if(sync>3.78f)Pressure(p+rotor[Gate].forward*d*(Gate==2?13:6),1.35f,d);
                    }
                }
                if(stage==5&&shot==3&&shotTime<1.4f)
                    Pressure(Site(5,X(4.9f,-1.3f,.7f)),1.2f*Sin(PI*shotTime/1.4f),2);
                if(stage==10&&waterValue>0)
                {
                    for(int d=-1;d<=1;d+=2)Pressure(Site(10,X(2.2f*d,1.54f,.23f)),waterValue*.011f,d);
                }
                for(int i=0;i<2;i++)
                {
                    V p=pos[i];
                    Color c=poles[i]>0?b.red:b.blue;
                    Sprite(p+U(.15f),1.36f,1.36f,c,.34f);
                    if(!station&&ride==0)
                    {
                        V v=b.vel[i];
                        float fade=Clamp01((v.magnitude-2)*.17f);
                        for(int j=0;j<7&&fade>.004f;j++)
                        {
                            float t=j/7f;
                            Sprite(p-v*(.17f*t),.49f-.24f*t,.37f-.21f*t,c,.34f*fade*(1-t));
                        }
                    }
                }
                foreach(var s in sparks)
                {
                    if(s.duration<=0)continue;
                    float a=elapsed-s.born,t=a/s.duration;
                    if(t>=1)continue;
                    if(s.kind==2)
                    {
                        float r=s.size*(.16f+.84f*(1-(1-t)*(1-t)));
                        Sprite(s.p,r,r,s.color,.79f*(1-t),2);
                    }
                    else Sprite(s.p+s.velocity*a-U(2.6f*a*a),.031f,.071f,s.color,1-t*t,3);
                }
                // Keep dust in fixed world cells, so it never sticks to a moving camera.
                for(int view=0;view<views&&!wide;view++)
                {
                    var focusPoint=focus[view];
                    for(int i=0;i<104;i++)
                    {
                        float t=factoryClock;
                        float wrap(float center,float v)=>center+Repeat(v-center+17,34)-17;
                        V p=X(wrap(focusPoint.x,i*17.57f+.4f*Sin(i+t*.62f)),wrap(focusPoint.z,i*26.37f+t*.1f),
                            (ride>0?cab.position.y:0)+Repeat(i*.79f+t*(.27f+.09f*Sin(i)),9)-2);
                        float opacity=(1-Ease((D(p,focusPoint)-10)/7))*(.51f+.46f*Sin(i*3.4f+t*1.2f));
                        float r=(i%3==0?.034f:.019f);
                        Sprite(p,r,r*1.3f,i%4==0?Chalk:Warm,opacity*.76f,3);
                        if(i%3==0)Sprite(p,.18f,.16f,Warm,opacity*.22f);
                    }
                }
                if(ride>0&&ride<5.8f)
                    for(int d=-1;d<=1;d+=2)Pressure(cab.position+X(3.42f*d,0),1.2f,d);
                steam.Clear();steam.SetVertices(motes);steam.SetUVs(0,corners);steam.SetUVs(1,kinds);
                steam.SetColors(tints);steam.SetTriangles(quads,0,false);
                steam.bounds=new Bounds(C,V.one*540);
            }
        }
    }
}
