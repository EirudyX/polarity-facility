using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;

namespace PolarityFacility
{
    public sealed partial class BackPlatform
    {
        [SerializeField] Material[] trainMaterials;
        readonly Dictionary<(Color,bool),Material> surface=new Dictionary<(Color,bool),Material>();
        readonly Color tile=new Color32(208,206,197,255),aged=new Color32(188,187,182,255),
            ochre=new Color32(218,155,48,255),brass=new Color32(150,97,31,255),voidColor=new Color32(26,40,58,255),
            porcelain=new Color32(218,239,255,255),glass=new Color32(134,221,255,255);
        readonly Light[] core=new Light[2];
        readonly Transform[] halo=new Transform[2];
        readonly int[] lastPole=new int[2];
        readonly V[] look=new V[2];
        readonly float[] zoom=new float[2];
        void StationLight()
        {
            void Link(Color c,string key,bool lit=false)
            {
                Material m=System.Array.Find(trainMaterials,x=>x!=null&&x.name==key);
                if(!m)return;
                if((c==deck||c==steel)&&m.HasProperty("_FilterDeckGrain"))
                {
                    // Never change the shared Last Train assets. Mat owns these copies.
                    var filtered=new Material(m);
                    filtered.SetFloat("_FilterDeckGrain",1);
                    mats[(c,lit)]=filtered;
                }
                else surface[(c,lit)]=m;
            }
            Link(navy,"Midnight steel");Link(steel,"Cast aluminium");Link(deck,"Foundry cladding");
            Link(ochre,"Safety ochre");Link(aged,"Ceramic deck");Link(tile,"Ceramic panel");
            Link(voidColor,"Recess");Link(brass,"Machined brass");Link(glass,"Instrument glass");
            Link(ice,"Live frost",true);Link(gold,"Ticket foil",true);Link(white,"Porcelain contact",true);
            Link(white,"Cast aluminium");Link(red,"Vermilion core",true);Link(blue,"Cobalt core",true);
            Link(porcelain,"Blue pilot light",true);
            void Sun(string title,float x,float y,Color c,float power,bool shadow)
            {
                Light l=new GameObject(title).AddComponent<Light>();l.type=LightType.Directional;
                l.transform.rotation=Quaternion.Euler(x,y,0);l.color=c;l.intensity=power;
                if(shadow){l.shadows=LightShadows.Soft;l.shadowStrength=.87f;l.shadowBias=.025f;l.shadowNormalBias=.22f;}
            }
            Sun("Overhead service lighting",47,37,new Color(1,.94f,.84f),.78f,true);
            Sun("Residual blue bounce",-25,-121,new Color(.44f,.60f,1),.44f,false);
            RenderSettings.ambientMode=AmbientMode.Trilight;
            RenderSettings.ambientSkyColor=new Color(.47f,.57f,.72f);
            RenderSettings.ambientEquatorColor=new Color(.25f,.34f,.49f);
            RenderSettings.ambientGroundColor=new Color(.16f,.24f,.40f);
            RenderSettings.fog=false;
        }
        static V Normal(V v)
        {
            return new V(Height(v-V.right*.5f)-Height(v+V.right*.5f),1,
                Height(v-V.forward*.5f)-Height(v+V.forward*.5f)).normalized;
        }
        bool OnPad(int i)
        {
            if(seat[i]>=0)return true;
            if(zone<=0||zone>8||Done(zone)||!Open(zone))return false;
            Task t=Current(zone);return Near(i,Center(zone)+t.a)||Near(i,Center(zone)+t.b);
        }
        void Frame(Camera cam,V focus,float size,bool wide,float dt)
        {
            int i=cam==cams[0]?0:1;
            float follow=InstantProof||zoom[i]==0||intro>0?1:1-Exp(-dt*(wide?4:10));
            look[i]=V.Lerp(look[i],focus,follow);
            zoom[i]=Lerp(zoom[i],size,follow);
            float overview=InverseLerp(14,80,zoom[i]);
            float turn=Flipping?Sin(FlipTurn*PI):0;
            float ride=Travelling?Segment(0,.174f)-Segment(.825f,1):0;
            float north=Clamp01((focus.z-49)/14);
            // Look along the car while it rolls. At an oblique angle the roof
            // blocks the far step, particularly on the steeper slopes.
            float yaw=Flipping?Lerp(-11,-2,Segment(0,.18f)-Segment(.82f,1)):Lerp(-11,-2,ride);
            cam.transform.rotation=Quaternion.Euler(Lerp(44+north*13-turn*14+ride*6,64,overview),Lerp(yaw,0,overview),0);
            cam.orthographicSize=zoom[i]*Max(1,(cam.rect.width<1?.82f:1.52f)/cam.aspect);
            cam.farClipPlane=Lerp(94,360,overview);
            cam.transform.position=look[i]-cam.transform.forward*Lerp(32,160,overview);
            var air=cam.GetComponent<FacilityFoundryAtmosphere>();
            air.StationOrigin=new V(look[i].x,Max(0,look[i].y-2),look[i].z);
        }
        void Hoop(Transform root,V center,float radius,float width,Color c,bool lit,int segments=24)
        {
            for(int i=0;i<segments;i++)
            {
                V a=Quaternion.Euler(0,i*360f/segments,0)*V.forward;
                V b=Quaternion.Euler(0,(i+1)*360f/segments,0)*V.forward;
                Beam(center+a*radius,center+b*radius,width,width,c,lit,root);
            }
        }
        readonly List<Renderer> plateNames=new List<Renderer>();
        void Stencil(Transform root,V at,string label,float size,Color color,float pitch=90)
        {
            var obj=new GameObject(label).AddComponent<TextMesh>();
            obj.transform.SetParent(root,false);obj.transform.localPosition=at;
            obj.transform.localRotation=Quaternion.Euler(pitch,0,0);
            obj.font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            obj.GetComponent<MeshRenderer>().sharedMaterial=obj.font.material;
            obj.text=label;obj.fontSize=80;obj.fontStyle=FontStyle.Bold;obj.characterSize=size*.123f;
            obj.anchor=TextAnchor.MiddleCenter;obj.alignment=TextAlignment.Center;obj.color=color;
            var r=obj.GetComponent<MeshRenderer>();r.shadowCastingMode=ShadowCastingMode.Off;r.receiveShadows=false;
            if(root.parent==platform)plateNames.Add(r);
        }
        void Guard(V a,V b,Transform root)
        {
            Beam(a,b,.19f,.25f,navy,false,root);
            Beam(a+V.up*.84f,b+V.up*.84f,.09f,.08f,steel,false,root);
            Beam(a+V.up*.33f,b+V.up*.33f,.06f,.08f,ochre,false,root);
            int n=CeilToInt(Dist(a,b)/2.5f);
            for(int i=0;i<=n;i++)
            {
                V p=V.Lerp(a,b,i/(float)n);
                Part(p+V.up*.48f,new V(.16f,.99f,.16f),deck,false,root);
                Part(p+V.up*1.03f,new V(.16f,.17f,.16f),ice,true,root);
            }
        }
        void Facade(V pos,int count)
        {
            for(int i=0;i<count;i++)
            {
                V p=pos+V.right*(i-(count-1)*.5f)*2;
                Part(p-V.up*3.8f,new V(1.98f,7.4f,.7f),navy,false,fixtures);
                Part(p+new V(.91f,-3.8f,-.4f),new V(.15f,7.55f,.24f),steel,false,fixtures);
                Part(p+new V(0,-1.8f,-.39f),new V(1.52f,2.5f,.14f),deck,false,fixtures);
                Part(p+new V(0,-1.46f,-.5f),new V(1.26f,.71f,.16f),voidColor,false,fixtures);
                for(int j=0;j<4;j++)Part(p+new V(0,-1.21f-j*.16f,-.61f),new V(1.1f,.065f,.09f),steel,false,fixtures);
                for(int side=-1;side<=1;side+=2)
                {
                    Part(p+new V(side*.34f,-4.33f,-.51f),new V(.14f,2.36f,.12f),brass,false,fixtures);
                    Disc(p+new V(.68f*side,-.83f,-.49f),.061f,steel,false,fixtures).localRotation=Quaternion.Euler(90,0,0);
                }
                Part(p+new V(0,-.28f,-.4f),new V(2,.16f,.3f),steel,false,fixtures);
            }
        }
        void Architecture()
        {
            // Double-sided ceramic deck. The text and latch rails rotate with the plate.
            for(int face=-1;face<=1;face+=2)
            {
                var side=Group("Face "+face,V.zero);side.SetParent(platform,false);
                side.localRotation=Quaternion.Euler(face>0?0:180,0,0);
                for(int x=0;x<12;x++)for(int z=0;z<12;z++)
                    Part(new V((x-5.5f)*1.5f,.251f,(z-5.5f)*1.5f),new V(1.477f,.06f,1.477f),
                        (x*7+z*11)%6==0?aged:tile,false,side);
                var ink=new Color32(80,98,114,255);
                Stencil(side,new V(6,.305f,-5.91f),face>0?"01":"02",2.52f,ink);
                Stencil(side,new V(6,.31f,-7.02f),"TRANSIT",.56f,ink);
                for(int s=-1;s<=1;s+=2)
                {
                    for(int j=-10;j<=10;j++)Part(new V(s*8.53f,.295f,j*.79f),new V(.82f,.024f,.2f),ochre,false,side).localRotation=Quaternion.Euler(0,s*29,0);
                    Part(new V(0,.31f,s*8.88f),new V(18,.13f,.16f),deck,false,side);
                    Part(new V(s*2.55f,.311f,.64f),new V(.47f,.07f,4.17f),navy,false,side);
                    Part(new V(s*2.55f,.354f,.64f),new V(.16f,.07f,4.17f),gold,true,side);
                    for(int i=0;i<8;i++)Part(new V(s*2.55f,.391f,-1.34f+i*.61f),new V(.53f,.065f,.14f),deck,false,side);
                    Guard(new V(s*3.6f,.35f,8.66f),new V(s*8.7f,.35f,8.66f),side);
                }
                var cabinet=new V(-6,.4f,-4.2f);
                Part(cabinet,new V(2.1f,.4f,2.8f),navy,false,side);
                for(int i=0;i<9;i++)Part(cabinet+new V(0,.21f,-1+i*.25f),new V(1.77f,.08f,.13f),steel,false,side);
                Part(cabinet+new V(0,.3f,1.24f),new V(1.76f,.1f,.09f),ice,true,side);
            }
            Facade(site[0]+V.back*9,10);
            for(int j=1;j<=6;j++)
            {
                V p=site[j];int r=j<=3?10:8;
                if(j<=3)
                {
                    if(j!=2)Facade(p+V.back*10,10);
                    Stencil(fixtures,Ground(p+new V(0,0,j==2?-3.24f:-7.5f))+V.up*.24f,
                        j==1?"01   /   HOIST":j==2?"02   /   CLOCK":"03   /   POST",.85f,new Color32(67,86,105,255));
                }
                for(int side=-1;side<=1;side+=2)
                {
                    V v=V.Cross(V.up,p.normalized)*side*(r-.34f);
                    for(int k=-r+1;k<r;k++)
                    {
                        V q=p+v+k*p.normalized;
                        var bar=Part(Ground(q)+V.up*.26f,new V(.77f,.042f,.22f),ochre,false,fixtures);
                        bar.rotation=Quaternion.FromToRotation(V.up,Normal(q))*Quaternion.LookRotation(p.normalized)*Quaternion.Euler(0,side*28,0);
                    }
                }
            }
            for(int d=0;d<4;d++)
            {
                V forward=Dir(d),w=Dir(d+1);
                for(int k=1;k<68;k++)
                {
                    V p=Ground(forward*k);
                    var parent=d==2||k>=61?fixtures:links[d==3?0:d==1?1:2];
                    if(k<11||k>59)continue;
                    Part(p+V.up*.062f,new V(4.55f,.12f,.27f),deck,false,parent).rotation=Quaternion.LookRotation(forward);
                    for(int sign=-1;sign<=1;sign+=2)
                    {
                        V a=p+w*sign*1.25f+V.up*.16f;
                        Beam(a,Ground(forward*(k+1))+w*sign*1.25f+V.up*.16f,.15f,.16f,brass,false,parent);
                    }
                }
            }

        }
    }
}
