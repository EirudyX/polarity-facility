using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using V = UnityEngine.Vector3;

namespace PolarityFacility
{
    public sealed partial class BackPlatform
    {
        readonly Color navy=new Color32(24,46,71,255),steel=new Color32(63,98,127,255),deck=new Color32(48,79,109,255),
            ice=new Color32(54,218,242,255),gold=new Color32(255,177,65,255),purple=new Color32(188,149,255,255),
            red=new Color32(255,48,68,255),blue=new Color32(38,131,255,255),white=new Color32(202,234,243,255);
        readonly Dictionary<(Color,bool),Material> mats=new Dictionary<(Color,bool),Material>();
        Material Mat(Color c,bool lit=false)
        {
            if(surface.TryGetValue((c,lit),out Material shared))return shared;
            if(!mats.TryGetValue((c,lit),out var m))
            {
                m=new Material(Resources.Load<Shader>("PlatformSteel"));m.color=c;m.SetFloat("_Glow",lit?1:0);
                mats[(c,lit)]=m;
            }
            return m;
        }
        Transform Group(string id,V point)
        {
            var g=new GameObject(id).transform;g.position=point;return g;
        }
        Transform Part(V p,V size,Color c,bool lit=false,Transform parent=null,PrimitiveType type=PrimitiveType.Cube)
        {
            var g=GameObject.CreatePrimitive(type);var visual=g.GetComponent<Collider>();visual.enabled=false;Destroy(visual);
            g.GetComponent<Renderer>().sharedMaterial=Mat(c,lit);
            var t=g.transform;t.SetParent(parent,false);t.localPosition=p;t.localScale=size;return t;
        }
        Transform Beam(V a,V b,float w,float h,Color color,bool lit=false,Transform parent=null)
        {
            var t=Part((a+b)/2,new V(w,h,Dist(a,b)+.03f),color,lit,parent);
            t.localRotation=Quaternion.LookRotation(b-a);return t;
        }
        Transform Disc(V p,float r,Color c,bool lit=false,Transform parent=null)
            =>Part(p,new V(2*r,.055f,2*r),c,lit,parent,PrimitiveType.Cylinder);
        readonly Transform[] rings=new Transform[3],ball=new Transform[2],carts=new Transform[2],bridges=new Transform[3],links=new Transform[3];
        readonly Camera[] cams=new Camera[2];
        readonly Color[] palette=new Color[3];
        Transform platform,train,arm,water,parcel,bucket,wheel,rod,fixtures,markers;
        AudioSource speaker;Font font;
        readonly Dictionary<int,AudioClip> notes=new Dictionary<int,AudioClip>();
        void Tone(int hz,float seconds=.28f)
        {
            if(LevelNavigation.Muted||!speaker||proof)return;
            if(!notes.TryGetValue(hz,out AudioClip clip))
            {
                float[] data=new float[(int)(22050*seconds)];
                for(int i=0;i<data.Length;i++)
                {
                    float t=i/22050f,x=2*PI*hz*t;
                    data[i]=.2f*(Sin(x)+.27f*Sin(x*2.01f))*Min(1,t*100)*Exp(-5*t/seconds);
                }
                clip=AudioClip.Create("Brass",data.Length,1,22050,false);clip.SetData(data,0);notes[hz]=clip;
            }
            speaker.PlayOneShot(clip);
        }
        void OnDestroy()
        {
            sky?.Dispose();
            if(proof&&checkText)Debug.Log($"QA-01 measured {measuredText.Count} distinct HUD text layouts");
            foreach(var m in mats.Values)Destroy(m);
            foreach(var clip in notes.Values)Destroy(clip);
            foreach(var mesh in trackMeshes)Destroy(mesh);
            if(road)Destroy(road);if(shellMaterial)Destroy(shellMaterial);
            if(ambience)Destroy(ambience);if(machinery)Destroy(machinery);
            if(font)Destroy(font);
        }
        void Build()
        {
            StationLight();
            font=LevelNavigation.FindChineseFont();speaker=gameObject.AddComponent<AudioSource>();
            palette[0]=ice;palette[1]=gold;palette[2]=purple;
            cams[0]=GetComponent<Camera>();cams[1]=new GameObject("Player B").AddComponent<Camera>();
            foreach(var cam in cams)
            {
                cam.orthographic=true;cam.cullingMask=-1;cam.clearFlags=CameraClearFlags.SolidColor;
                cam.backgroundColor=new Color32(6,16,32,255);cam.farClipPlane=450;
                cam.allowHDR=true;
                cam.transform.rotation=Quaternion.Euler(43,-11,0);
                cam.gameObject.AddComponent<FacilityFoundryAtmosphere>().UseStationShader();
            }
            fixtures=Group("Station structure",V.zero);
            water=Part(V.down*10,new V(350,.2f,350),new Color32(10,35,57,255));
            for(int n=0;n<4;n++)
            {
                int r=n==3?80:radius[n];Color c=n==3?white:palette[n];
                float y=Height(V.right*r),width=n==3?10:6;
                if(n<3)
                {
                    var ring=rings[n]=Group(ringName[n],V.up*y);
                    for(int side=-1;side<=1;side+=2)
                    {
                        var mark=ringMarks[n,(side+1)/2]=Group("Direction arrows",V.zero);mark.SetParent(ring,false);
                        V p=V.forward*r*side+V.up*.22f;
                        for(int k=0;k<3;k++)
                        {
                            V tip=p+V.forward*(k*1.5f-1.5f);
                            for(int a=-1;a<=1;a+=2)
                            {
                                Beam(tip,tip+new V(a*2,0,-1.1f),.38f,.16f,c,true,mark);
                                if(side<0)Beam(tip-V.forward*2.2f,tip+new V(a*2,0,-1.1f),.26f,.16f,c,true,mark);
                            }
                        }
                    }
                    for(int k=0;k<48;k++)
                    {
                        V v=Quaternion.Euler(0,k*7.5f,0)*V.forward;
                        Part(v*(r-2.65f)+V.up*.1f,new V(.36f,.22f,.36f),c,true,ring);
                    }
                }
                int count=n==3?128:80;
                RingDeck(r,width,y,count,c);
                for(int k=0;k<count;k++)
                {
                    V a=Quaternion.Euler(0,k*360f/count,0)*V.forward,b=Quaternion.Euler(0,(k+1)*360f/count,0)*V.forward;
                    V h=V.up*(y-.39f);
                    if(k%4==0&&!(n==3&&k==count/2))
                    {
                        Part(a*r+V.up*((y-14)/2),new V(1.8f,y+13,1.8f),navy,false,fixtures);
                        Beam(a*r+V.up*(y-5),b*r+h,.5f,.5f,steel,false,fixtures);
                    }
                    if(n==3&&k%3==0&&Min(Abs(a.x),Abs(a.z))>.14f)
                    {
                        V foot=a*85;
                        WorldBlock(foot+V.up*1.5f,new V(.22f,3,.22f));
                        Part(foot+V.up*1.5f,new V(.2f,3,.2f),navy,false,fixtures);
                        Part(foot+V.up*3,new V(.46f,.65f,.46f),gold,true,fixtures);
                    }
                }
            }
            for(int d=0;d<4;d++)
            {
                V v=Dir(d);int id=d==3?0:d==1?1:2;
                if(d!=2)links[id]=Group("Service track",V.zero);
                for(int k=0;k<62;k+=2)
                {
                    V a=Ground(v*k),b=Ground(v*(k+2));
                    Transform root=d==2||k>=60?fixtures:links[id];
                    Beam(a-V.up*.43f,b-V.up*.43f,6.5f,.8f,navy,false,root);
                    for(int side=-1;side<=1;side+=2)
                    {
                        V off=Dir(d+1)*side*2.75f;
                        Beam(a+off,b+off,.12f,.12f,d==2?gold:ice,true,root);
                    }
                }
                Patch(v*69,7,fixtures);
                for(int k=0;k<3;k++)Pad(Seat(d,k),palette[k],fixtures);
            }
            for(int j=1;j<=6;j++)
            {
                Patch(site[j],j<4?10:8,fixtures);
                if(j>=4)
                {
                    Transform tr=bridges[j-4]=Group(names[j],V.zero);
                    V v=site[j].normalized;
                    BuildExtension(j,tr);
                    for(int k=j==4?43:25;k<(j==5?43:61);k+=2)
                    {
                        V a=Ground(k*v),b=Ground((k+2)*v);
                        Beam(a-V.up*.345f,b-V.up*.345f,5,.65f,steel,false,tr);
                        V w=V.Cross(V.up,v)*2.3f;
                        foreach(int sign in new[]{-1,1})Beam(a+w*sign+V.up*.2f,b+w*sign+V.up*.2f,.22f,.16f,gold,true,tr);
                    }
                }
            }
            Disc(V.up*21.92f,10,steel,false,fixtures);
            platform=Group("01 / 02",site[0]);
            Part(V.zero,new V(20,.44f,18),deck,false,platform);
            for(int side=-1;side<=1;side+=2)
            {
                for(int k=-8;k<=8;k+=2)
                {
                    Part(new V(k,side*.24f,8*side),new V(1.55f,.08f,.24f),side<0?gold:ice,true,platform);
                    Part(new V(k,side*.24f,-8*side),new V(1.55f,.08f,.24f),white,true,platform);
                }
                for(int k=-3;k<=3;k++)
                    Disc(new V(side*1.7f,.26f,k),.11f,gold,true,platform);
                for(int end=-1;end<=1;end+=2)Part(new V(side*9,0,end*5.9f),new V(.65f,1,3.6f),navy,false,platform);
                for(int k=-1;k<=1;k+=2)
                {
                    V p=site[0]+new V(side*10.9f,0,k*7);
                    Part(p+V.up*2,new V(.52f,5,.52f),steel,false,fixtures);
                    Part(p+V.up*4,new V(.8f,.36f,.8f),gold,true,fixtures);
                }
            }
            Machines();Detail();Architecture();DressMachinery();
            StageSignals();DrawWorkshopParts();BuildProjects();BuildEntrance();FitMachineColliders();
            for(int i=0;i<2;i++)CreateBody(i);
            rod=Part(V.zero,V.one,gold,true);
            StaticBatchingUtility.Combine(fixtures.gameObject);
        }
        readonly List<Mesh> trackMeshes=new List<Mesh>();
        // Each segment owns its two triangles. Neighbours share the same
        // indexed edge, including the wrap at zero degrees.
        void RingDeck(float radius,float width,float y,int count,Color trim)
        {
            var points=new List<V>();
            var groups=new List<int>[5];
            for(int j=0;j<groups.Length;j++)groups[j]=new List<int>();
            float l=radius-width*.5f,h=radius+width*.5f;
            float[] radii={l,l,l+.12f,l+.26f,h-.26f,h-.12f,h,h};
            int stride=radii.Length;
            for(int k=0;k<count;k++)
            {
                V direction=Quaternion.Euler(0,k*360f/count,0)*V.forward;
                // The two fixed ends of the outer concourse meet the rotating
                // south deck at x = +/-10. Leave the full swept volume empty.
                int offset=k-count/2;
                bool south=radius==80;
                for(int j=0;j<stride;j++)
                {
                    V p=direction*radii[j];
                    if(south&&Abs(offset)==3)
                        p=new V(-Sign(offset)*10,0,-Sqrt(radii[j]*radii[j]-100));
                    points.Add(p+V.up*(y-(j==0||j==stride-1?.78f:0)));
                }
                if(south&&offset>=-3&&offset<3)continue;
                for(int j=0;j<stride-1;j++)
                {
                    int a=k*stride+j,b=((k+1)%count)*stride+j;
                    var g=groups[j==0||j==6?2:j==2||j==4?(k%4==0?1:3):j==3?(k%4==0?1:0):4];
                    g.Add(a);g.Add(a+1);g.Add(b);g.Add(b);g.Add(a+1);g.Add(b+1);
                }
            }
            var mesh=new Mesh{name="Continuous annulus",subMeshCount=groups.Length};
            mesh.SetVertices(points);
            for(int j=0;j<groups.Length;j++)mesh.SetTriangles(groups[j],j);
            mesh.RecalculateNormals();trackMeshes.Add(mesh);
            var root=Group("Ring deck",V.zero);root.SetParent(fixtures);
            root.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
            root.gameObject.AddComponent<MeshRenderer>().sharedMaterials=new[]{Mat(deck),Mat(steel),Mat(navy),Mat(trim,true),Mat(voidColor)};
        }
        void Patch(V p,int r,Transform parent)
        {
            V d=p.normalized,w=V.Cross(V.up,d);
            bool controls=r==7;
            for(int i=-r;i<r;i++)
            {
                // The workshop owns the shared strip. Stop at the south hinge.
                float run=p.magnitude+i;
                if(controls&&run>=(d.z<-.9f?71:70))continue;
                V a=Ground(p+i*d),b=Ground(p+(i+1)*d);
                // Follow the slope with a recessed backing. The illuminated ring
                // beneath the platform must not shine through subpixel tile joints.
                V backing=V.up*.08f-V.Cross(b-a,w).normalized*.315f;
                Beam(a+backing,b+backing,2*r,.63f,navy,false,parent);
                for(int j=-r;j<r;j+=2)
                {
                    V s=Ground(p+i*d+w*(j+1)),e=Ground(p+(i+1)*d+w*(j+1));
                    V normal=V.Cross(e-s,w).normalized;
                    V inset=(e-s).normalized*.024f;
                    V offset=V.up*.155f-normal*.145f;
                    Beam(s+inset+offset,e-inset+offset,1.984f,.29f,(j*7+i*11)%6==0?aged:tile,false,parent);
                }
            }
        }
        void Pad(V v,Color c,Transform parent)
        {
            V p=Deck(v)-DeckNormal(v)*.011f;
            if(parent==markers)
            {
                pads.Add(v);
                foreach(var old in plungers)if(!old.permanent&&!old.small&&old.color==c&&old.point==v&&Dist(old.home,p)<.1f&&old.hub.gameObject.activeSelf)
                {old.needed=true;return;}
            }
            var hub=Group("Ceramic socket",p);
            hub.SetParent(parent==fixtures?null:parent,true);
            hub.up=DeckNormal(v);
            Disc(V.down*.09f,1.4f,navy,false,hub);
            Disc(V.down*.03f,1.34f,steel,false,hub);
            var lamp=Disc(V.up*.034f,1.18f,c,true,hub).GetComponent<Renderer>();
            Disc(V.up*.09f,1.01f,navy,false,hub);
            Disc(V.up*.14f,.43f,deck,false,hub);
            for(int n=0;n<4;n++)
            {
                V d=Dir(n);var clip=Part(d*1.27f+V.up*.09f,new V(.28f,.18f,.34f),navy,false,hub);
                clip.localRotation=Quaternion.Euler(0,90*n,0);
                Disc(d*1.29f+V.up*.176f,.054f,steel,false,hub);
            }
            Register(hub,v,c,lamp,false,parent!=markers);
            if(c==red||c==blue)
            {
                Part(V.up*.216f,new V(.6f,.025f,.13f),c,true,hub);
                if(c==red)Part(V.up*.217f,new V(.13f,.025f,.6f),c,true,hub);
            }
        }
        void Machines()
        {
            train=Group("Last train",V.up*22);
            Part(V.up*1.25f,new V(3.4f,2.35f,11),navy,false,train);
            Part(V.up*2.56f,new V(3.6f,.28f,11.2f),steel,false,train);
            for(int side=-1;side<=1;side+=2)
            {
                for(int z=-4;z<=4;z+=2)Part(new V(side*1.71f,1.55f,z),new V(.08f,1.12f,1.42f),gold,true,train);
                Disc(new V(side*1.35f,.44f,-5.58f),.26f,white,true,train).localRotation=Quaternion.Euler(90,0,0);
                Part(new V(side*1.72f,.64f,0),new V(.1f,.12f,11),gold,true,train);
            }
            for(int j=1;j<=3;j++)
            {
                V c=site[j]+V.forward*8;
                for(int a=-1;a<=1;a+=2)
                {
                    Part(c+new V(a*7,3,0),new V(.72f,7,.72f),navy,false,fixtures);
                    Part(c+new V(a*7,4,-.4f),new V(.18f,4,.1f),palette[j-1],true,fixtures);
                }
                if(j!=2)Part(c+V.up*6.5f,new V(15,.7f,.7f),steel,false,fixtures);
                if(j!=2)for(int k=-6;k<=6;k++)Part(c+new V(k,6.54f,-.38f),new V(.66f,.2f,.12f),gold,true,fixtures);
            }
            arm=Group("Clock",site[2]+new V(0,6,7));
            Part(V.down*2.6f,new V(.2f,5.2f,.2f),gold,true,arm);
            Disc(V.down*5,1.1f,gold,true,arm).localRotation=Quaternion.Euler(90,0,0);
            bucket=Group("Hoist",site[1]+V.forward*7);
            Part(V.up*.7f,new V(3,1.4f,2),steel,false,bucket);
            for(int a=-1;a<=1;a+=2)Part(new V(a,3,0),new V(.12f,5,.12f),ice,true,bucket);
            parcel=Part(V.zero,V.one*1.22f,gold,true,null,PrimitiveType.Cylinder);
            wheel=Group("Waterwheel",Ground(site[4])+new V(0,4.28f,5.65f));
            for(int i=0;i<6;i++)Part(V.zero,new V(.18f,6,.32f),steel,false,wheel).localRotation=Quaternion.Euler(0,0,i*30);
            for(int i=0;i<2;i++)carts[i]=Part(V.zero,new V(1.4f,.72f,1.2f),i==0?ice:gold,true);
        }
        void Refresh()
        {
            foreach(var pad in plungers)if(!pad.permanent)pad.needed=false;
            BakeSurface();pads.Clear();
            if(!Done(0)){pads.Add(Brake(0));pads.Add(Brake(1));}
            else for(int d=0;d<4;d++)for(int k=0;k<3;k++)pads.Add(Seat(d,k));
            for(int i=0;i<2;i++){resting[i]=-1;}
            if(!markers)markers=Group("Contacts",V.zero);
            for(int j=0;j<9;j++)
            {
                if(j==0||Done(j)||!Open(j)||j==7&&!Done(0))continue;
                buildingStation=j;
                if(j==3){Task alt=tasks[3][1-s.step[3]];Pad(site[j]+alt.a,white,markers);Pad(site[j]+alt.b,white,markers);}
                Task t=Current(j);
                Pad(Center(j)+t.a,t.sign==1?red:t.sign==-1?blue:gold,markers);
                Pad(Center(j)+t.b,j==8&&s.step[8]==2?gold:t.sign==1?blue:t.sign==-1?red:gold,markers);
            }
            for(int i=0;i<3;i++)
            {
                bridges[i].position=V.zero;
                bridges[i].gameObject.SetActive(Done(i+4));
                int w=i==0?1:i==1?3:2;
                bool unlocked=Done(w)||Open(i+4);
                if(!initialized||InstantProof)trackRise[i]=unlocked?1:0;
                links[i].position=V.down*(1-trackRise[i])*3;
                links[i].gameObject.SetActive(unlocked||trackRise[i]>0);
            }
            for(int i=0;i<7;i++)if(ItemOpen(i))
                {MakeRelic(i);pads.Add(Spot(i,-1));pads.Add(Spot(i,1));if(i==4)pads.Add(Gauge);}
            RetireUnused();
        }
    }
}
