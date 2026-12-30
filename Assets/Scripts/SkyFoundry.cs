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
            // No colliders or per-part renderers in the machinery below the playable deck.
            // Vertex alpha distinguishes iron, switched conductors and always-on pilot lights.
            sealed class Works
            {
                readonly List<V> points=new List<V>(), normals=new List<V>();
                readonly List<Color32> colors=new List<Color32>();
                readonly List<int> indices=new List<int>();
                public void Quad(V a,V b,V c,V d,Color32 color)
                {
                    int k=points.Count;
                    var n=V.Cross(b-a,d-a).normalized;
                    points.Add(a);points.Add(b);points.Add(c);points.Add(d);
                    for(int i=0;i<4;i++){colors.Add(color);normals.Add(n);}
                    indices.Add(k);indices.Add(k+1);indices.Add(k+2);
                    indices.Add(k);indices.Add(k+2);indices.Add(k+3);
                }
                public void Block(V p,V size,Color32 c,Quaternion q)
                {
                    V x=q*V.right*size.x*.5f,y=q*U(size.y*.5f),z=q*V.forward*size.z*.5f;
                    Quad(p-x+y-z,p-x+y+z,p+x+y+z,p+x+y-z,c);
                    Quad(p-x-y+z,p-x-y-z,p+x-y-z,p+x-y+z,c);
                    Quad(p-x-y-z,p-x+y-z,p+x+y-z,p+x-y-z,c);
                    Quad(p+x-y+z,p+x+y+z,p-x+y+z,p-x-y+z,c);
                    Quad(p+x-y-z,p+x+y-z,p+x+y+z,p+x-y+z,c);
                    Quad(p-x-y+z,p-x+y+z,p-x+y-z,p-x-y-z,c);
                }
                public void Bar(V a,V b,float w,float h,Color32 c)
                {
                    V z=b-a;
                    Block((a+b)*.5f,X(w,z.magnitude+.006f,h),c,
                        Quaternion.LookRotation(z,Abs(z.normalized.y)>.99f?V.right:V.up));
                }
                public void Band(V center,float radius,float depth,float width,Color32 c,int count)
                {
                    V arm=V.forward*radius;
                    for(int j=1;j<=count;j++)
                    {
                        V v=Yaw(j*360f/count)*V.forward*radius;
                        Bar(center+arm,center+v,width,depth,c);
                        arm=v;
                    }
                }
                public void Pipe(V a,V b,float r,Color32 c,int count=10)
                {
                    V axis=(b-a).normalized;
                    V x=V.Cross(axis,Abs(axis.y)>.99f?V.right:V.up).normalized*r,z=V.Cross(axis,x);
                    V last=x;
                    for(int j=1;j<=count;j++)
                    {
                        float ang=j*PI*2/count;
                        V next=x*Cos(ang)+z*Sin(ang);
                        Quad(a+last,a+next,b+next,b+last,c);
                        last=next;
                    }
                }
                public Transform Upload(Sky sky,string name,V pos,Transform parent=null)
                {
                    var m=new Mesh{name=name,indexFormat=UnityEngine.Rendering.IndexFormat.UInt32};
                    m.SetVertices(points);m.SetNormals(normals);m.SetColors(colors);m.SetTriangles(indices,0);
                    sky.b.trackMeshes.Add(m);
                    Transform root=sky.G(name,pos,parent);
                    root.gameObject.AddComponent<MeshFilter>().sharedMesh=m;
                    var renderer=root.gameObject.AddComponent<MeshRenderer>();
                    renderer.sharedMaterial=sky.iron;
                    renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
                    return root;
                }
            }
            static Quaternion Yaw(float a)=>Quaternion.Euler(0,a,0);
            static readonly Color32 Coal=new Color32(24,40,52,0),Rib=new Color32(66,86,98,0),
                Tin=new Color32(125,141,142,0),Oxide=new Color32(134,73,44,0),Copper=new Color32(188,123,60,0),
                Amber=new Color32(255,147,48,255),Frost=new Color32(90,206,227,255),Soot=new Color32(11,21,31,0);
            static readonly Color32[] Transport={new Color32(56,196,222,153),new Color32(245,150,50,153),new Color32(140,188,255,153)};
            Material iron;
            readonly Transform[] blades=new Transform[10];
            void Enamel()
            {
                var paint=Resources.Load<Shader>("SkyEnamel");
                void Replace(Color key,Color32 c,int finish=0,float gloss=.4f)
                {
                    if(b.mats.TryGetValue((key,false),out var old))Object.Destroy(old);
                    b.surface.Remove((key,false));
                    var m=new Material(paint){name="Fired steel "+c,color=c};
                    m.SetFloat("_Shine",gloss);m.SetFloat("_Finish",finish);
                    b.mats[(key,false)]=m;
                }
                Replace(b.tile,new Color32(174,172,151,255),1,.38f);
                Replace(b.aged,new Color32(141,146,136,255),1,.48f);
                Replace(Metal,new Color32(86,107,126,255));
                Replace(b.navy,new Color32(29,48,65,255));
                Replace(b.ochre,new Color32(221,140,40,255));
                Replace(b.brass,new Color32(165,96,37,255),0,.54f);
                Replace(b.deck,new Color32(79,103,118,255),2,.37f);
                iron=new Material(Resources.Load<Shader>("SkyIron"));
                foreach(var sun in Object.FindObjectsByType<Light>(FindObjectsSortMode.None))
                {
                    if(sun.type!=LightType.Directional||sun.shadows==LightShadows.None)continue;
                    sun.shadowBias=.063f;sun.shadowNormalBias=.32f;
                    sun.shadowStrength=.74f;
                }
                RenderSettings.ambientSkyColor=new Color(.39f,.51f,.62f);
                RenderSettings.ambientEquatorColor=new Color(.21f,.31f,.38f);
                RenderSettings.ambientGroundColor=new Color(.16f,.22f,.30f);
            }
            void Undercroft()
            {
                var rng=new System.Random(2003);
                // Continuous walls of the lift well, crossed by return pipes and latticework.
                for(int layer=0;layer<3;layer++)
                {
                    var w=new Works();
                    float radius=radii[layer];
                    int steps=48-layer*8;
                    for(int i=0;i<steps;i++)
                    {
                        float a=i*360f/steps;
                        var q=Yaw(a);
                        V foot=At(radius,a);
                        V nextFoot=At(radius,a+360f/steps);
                        V outDir=q*V.forward,other=Yaw(a+360f/steps)*V.forward;
                        for(int side=-1;side<=1;side+=2)
                        {
                            V wall=foot+outDir*6.95f*side,nextWall=nextFoot+other*6.95f*side;
                            w.Bar(wall-U(25),nextWall-U(25),1.25f,46,Coal);
                            // Leave a gap under the enamel so the top of the pier cannot flicker through it.
                            w.Block(wall-U(21.3f),X(1.26f,3.05f,42),Rib,q);
                            w.Block(wall-U(2.1f),X(2.7f,3.2f,2.56f),Oxide,q);
                            w.Bar(wall-U(6),nextWall-U(6),3,.9f,Tin);
                            w.Bar(wall-U(6.58f),nextWall-U(6.58f),3.11f,.22f,Transport[layer]);
                            w.Bar(wall-U(14.3f),nextWall-U(14.3f),3.05f,.14f,i%4==2?Amber:Rib);
                            w.Bar(wall+outDir*side*1.3f-U(3),nextWall+other*side*1.3f-U(13.6f),.56f,.55f,Rib);
                            if(i%2==0)w.Pipe(wall-U(2)+outDir*side*1.65f,wall-U(32)+outDir*side*1.65f,.42f,Copper);
                        }
                        float mid=layer==2?24:radius-15.5f;
                        V u=At(mid,a),v=At(mid,a+360f/steps);
                        w.Bar(u-U(23),v-U(23),3.5f,3,Oxide);
                        w.Bar(u-U(21.37f),v-U(21.37f),.31f,.31f,Transport[layer]);
                        if(i%3==0)
                        {
                            w.Bar(u-outDir*9-U(18),u+outDir*9-U(18),2.22f,1.88f,Rib);
                            for(int j=-1;j<=1;j++)w.Pipe(u-outDir*9-U(16.8f)+q*V.right*j*.68f,u+outDir*9-U(16.8f)+q*V.right*j*.68f,.29f,j==0?Copper:Coal,7);
                        }
                        w.Bar(u-U(55),v-U(55),26,.4f,Soot);
                    }
                    w.Upload(this,"Countershaft "+layer,V.zero);
                }
                for(int arc=0;arc<8;arc++)
                {
                    var w=new Works();
                    for(int i=arc*12;i<(arc+1)*12;i++)
                    {
                        float a=i*3.75f;
                        var q=Yaw(a);
                        V p=At(134,a);
                        float h=Abs(DeltaAngle(a,180))<14?-17:rng.Next(-13,9);
                        w.Block(p+U(h-24),X(8.73f,14,48),i%3==0?Oxide:Coal,q);
                        w.Block(p+U(h),X(8.9f,14.5f,.62f),Rib,q);
                        for(int j=-1;j<=1;j++)
                        {
                            var foot=p+q*X(j*2.63f,-7.28f,h);
                            w.Pipe(foot-U(32),foot,.6f,j==0?Copper:Rib,8);
                            w.Block(foot-U(.35f),X(1.54f,1.5f,.91f),Tin,q);
                            w.Block(foot+U(.18f),X(1.07f,1.2f,.18f),j==0&&i%3!=0?Amber:Soot,q);
                        }
                        for(int j=0;j<4;j++)
                        {
                            var off=p+q*X(0,-7.8f,h-j*5-2);
                            w.Block(off,X(8.3f,2.26f,.46f),Rib,q);
                            if(i%4!=2)w.Block(off+q*X(0,-1.23f,-.22f),X(rng.Next(1,7),.5f,.3f),j==0?Amber:Frost,q);
                        }
                        for(int row=0;row<4;row++)
                        {
                            float r=154+row*19+rng.Next(-7,8);
                            V stack=At(r,a);
                            float crown=rng.Next(-32,3);
                            w.Block(stack+U(crown-22),X(rng.Next(8,13),rng.Next(14,21),44),Coal,q);
                            w.Block(stack+U(crown),X(10,14,1),Rib,q);
                            for(int j=-1;j<=1;j++)w.Block(stack+q*X(2.55f*j,0,crown+.8f),X(1.73f,8.6f,.7f),j==0&&i%6==1?Amber:Coal,q);
                        }
                    }
                    w.Upload(this,"Abandoned blast furnaces "+arc,V.zero);
                }
                RotorHall();
                int serial=0;
                foreach(var sites in locations)
                    foreach(int id in sites)ServiceBay(id,serial++);
            }
            void RotorHall()
            {
                var w=new Works();
                w.Block(C-U(60),X(990,990,1),Soot,Quaternion.identity);
                for(int i=0;i<3;i++)
                {
                    w.Band(C-U(3+i*3),9.7f,.94f,1.21f,Rib,56);
                    w.Band(C-U(2.45f+i*3),9.7f,.22f,1.05f,Transport[i],56);
                }
                for(int k=0;k<blades.Length;k++)
                {
                    V point=At(24,18+k*36)-U(12+k%2*3);
                    w.Band(point,5.9f,2,.6f,Rib,32);
                    w.Band(point+U(1.08f),5.9f,.23f,.38f,k%2==0?Copper:Transport[2],32);
                    var fan=new Works();
                    fan.Band(V.zero,1.1f,.82f,1.5f,Oxide,16);
                    for(int i=0;i<9;i++)
                    {
                        var q=Yaw(40*i);
                        fan.Block(q*X(0,3.45f),X(1.66f,4.18f,.24f),Tin,q*Quaternion.Euler(0,13,22));
                        fan.Block(q*X(.5f,5.17f,.21f),X(1.42f,.32f,.22f),Copper,q*Quaternion.Euler(0,13,22));
                    }
                    blades[k]=fan.Upload(this,"Ventilator",point);
                }
                w.Upload(this,"Induction well",V.zero);
            }
        }
    }
}
