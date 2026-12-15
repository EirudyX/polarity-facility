using UnityEngine;
using UnityEditor;
using System.Collections.Generic;
using static PolarityFacility.LastTrain;

namespace PolarityFacility
{
    public static partial class FacilityBuilder
    {
        private sealed partial class FoundryArt
        {
            void MakeTransfer()
            {
                Transform g=Group("05   Cross transfer");
                Put(sim,"workshop",g);
                var frame=Group("Moving safety cage",g);
                Put(sim,"carriageFrame",frame);
                var locks=new BoxCollider[5];
                var bridges=new Transform[3];
                var shutters=new Transform[3];
                var dock=new Renderer[3];
                BoxCollider Wall(Transform parent,float x,float z,float w,float d)
                {
                    var b=Group("Interlock",parent).gameObject.AddComponent<BoxCollider>();
                    b.center=V(x,1.85f,z);
                    b.size=V(w,4,d);
                    return b;
                }
                var floor=Group("Flush thresholds",g).gameObject.AddComponent<BoxCollider>();
                floor.center=V(3,-.15f,0);
                floor.size=V(12,.3f,11);
                for(int s=-1;s<=1;s+=2) Wall(frame,s*1.005f,0,.13f,3.98f);
                locks[3]=Wall(frame,0,-1.91f,2,.12f);
                locks[4]=Wall(frame,0,1.91f,2,.12f);
                for(int i=0;i<3;i++)
                {
                    int sign=i<2?-1:1;
                    float x=i*3;
                    locks[i]=Wall(g,x,2*sign,1.96f,.10f);
                    var leaf=Group("Platform screen "+i,g);
                    shutters[i]=leaf;
                    Part(leaf,"Steel blade",V(0,.164f,0),V(1.82f,.35f,.11f),armor,.022f);
                    Strip(leaf,V(0,.35f,0),V(1.82f,.035f,.102f),idle);
                    for(int k=-3;k<=3;k++)
                        Part(leaf,"Chevron",V(.249f*k,.19f,-.061f),V(.117f,.237f,.017f),safety)
                            .rotation=Quaternion.Euler(0,0,-24);
                    bridges[i]=Group("Boarding ramp "+i,g);
                    Part(bridges[i],"Foldout",V(0,-.084f,0),V(1.81f,.166f,.56f),edge,.019f);
                    for(int k=-1;k<=1;k++)
                        Part(bridges[i],"Grip",V(0,.006f,k*.115f),V(1.75f,.012f,.033f),rib);
                    Part(g,"Guide slot",V(x,.009f,sign*2.21f),V(1.81f,.025f,.155f),armor);
                    dock[i]=Strip(g,V(x,.029f,sign*2.21f),V(1.73f,.016f,.077f),frost);
                    for(int s=-1;s<=1;s+=2)
                    {
                        var foot=V(x+s*1.016f,.176f,sign*2.077f);
                        Part(g,"Gatepost",foot,V(.132f,.395f,.24f),armor,.018f);
                        Strip(g,foot+Vector3.up*.207f,V(.108f,.036f,.175f),pilot);
                    }
                }
                PutArray(sim,"closures",locks); PutArray(sim,"shutters",shutters);
                PutArray(sim,"bridges",bridges); PutArray(sim,"dockLamps",dock);

                void Guard(float left,float right,int side)
                {
                    float z=side*2.0f;
                    Wall(g,(left+right)*.5f,z,right-left,.1f);
                    Part(g,"Kickplate",V((left+right)*.5f,.086f,z),V(right-left,.16f,.09f),shell);
                    Pipe(g,V(left,.21f,z),V(right,.21f,z),.036f,edge);
                }
                Guard(-1.94f,-.94f,-1); Guard(.94f,2.06f,-1); Guard(3.94f,4.34f,-1);
                Guard(4.0f,5.06f,1); Guard(6.94f,7.76f,1);
                for(int s=-1;s<=1;s+=2)
                {
                    float left=s<0?-1.91f:4.0f, right=s<0?4.28f:7.68f;
                    float mid=(left+right)*.5f, w=right-left;
                    Wall(g,mid,s*4.89f,w+.4f,.18f);
                    float near=s<0?-4.83f:2.04f;
                    Part(g,"Cast footing",V(mid,-2.49f,s*3.44f),V(w,4.82f,2.79f),shell,.065f);
                    Part(g,"Platform lip",V(mid,-.109f,s*3.44f),V(w+.06f,.18f,2.81f),edge,.026f);
                    DeckFacade(g,left,right,near,0,4.1f,s<0?"01":"02");
                    int n=s<0?6:4;
                    for(int k=0;k<n;k++)
                    for(int j=0;j<3;j++)
                        Part(g,"Galvanised tile",V(left+w*(k+.5f)/n,-.025f,s*(2.51f+j*.93f)),
                            V(w/n-.011f,.05f,.919f),(k+j)%5==0?top:lightTop);
                    foreach(float x in new[]{left,right})
                    {
                        Wall(g,x+(x==left?-.07f:.07f),s*3.45f,.14f,3.04f);
                        Hazard(g,x+(x==left?.1f:-.1f),0,near+.1f,near+2.67f,x==left?1:-1);
                        Pipe(g,V(x,.31f,s*2.12f),V(x,.31f,s*4.77f),.048f,edge);
                        for(int j=0;j<3;j++)
                        {
                            var p=V(x,.193f,s*(2.14f+1.311f*j));
                            Part(g,"Steel post",p,V(.187f,.448f,.192f),armor,.024f);
                            Strip(g,p+Vector3.up*.236f,V(.135f,.038f,.14f),frost);
                        }
                    }
                    Part(g,"End sill",V(mid,.059f,s*4.79f),V(w,.12f,.097f),shell);
                    Pipe(g,V(left,.24f,s*4.79f),V(right,.24f,s*4.79f),.041f,edge);
                    float u=s<0?2.1f:6.9f;
                    for(int j=-2;j<=2;j++)
                        Part(g,"Contact scoring",V(u+j*.13f,.017f,s*2.65f),V(.052f,.011f,.596f-.089f*Mathf.Abs(j)),j%2==0?copper:brass)
                            .rotation=Quaternion.Euler(0,32,0);
                    Disc(g,"Wear ring",V(u,.019f,s*2.65f),.94f,.011f,brass,lampCollar);
                }
                Stencil(g,"01",V(-1.08f,.027f,-3.57f),.129f,new Color32(91,107,122,255));
                Stencil(g,"TRANSFER",V(-1.08f,.027f,-4.25f),.033f,new Color32(91,107,122,255));
                for(int k=-1;k<=1;k+=2)
                {
                    Part(g,"Travel wear",V(1.85f,.008f,-2.65f+k*.106f),V(3.92f,.015f,.041f),top);
                    Part(g,"Turnback wear",V(3.38f,.01f,-3.21f+k*.095f),V(1.22f,.016f,.046f),top);
                    Part(g,"Direction",V(2.81f,.021f,-3.21f+k*.093f),V(.318f,.014f,.079f),armor)
                        .rotation=Quaternion.Euler(0,-k*39,0);
                    Part(g,"Exit stripe",V(k*.13f,.023f,-2.47f),V(.39f,.016f,.08f),armor)
                        .rotation=Quaternion.Euler(0,-k*40,0);
                }
                var release=SocketSkin(g,ReleasePad,.602f,idle,out var ring);
                Put(sim,"releasePedal",release); Put(sim,"releaseRing",ring);
                for(int k=0;k<6;k++)
                    Part(g,"Release linkage",V(2.29f+.127f*k,.02f,-3.45f+.214f*k),V(.169f,.031f,.058f),brass)
                        .rotation=Quaternion.Euler(0,-58,0);
                // Tread marks and a steel return arrow link the pedal to the pickup lock.
                for(int sign=-1;sign<=1;sign+=2)
                    Part(g,"Return arrow",ReleasePad+V(.071f,.142f,.068f*sign),V(.211f,.015f,.061f),frost)
                        .rotation=Quaternion.Euler(0,sign*41,0);
                TransferRail(g);
                MakeBadge(g);
                g.gameObject.SetActive(false);
            }

            void TransferRail(Transform g)
            {
                var rail=new List<Renderer>();
                var flux=new Transform[2];
                for(int i=0;i<2;i++)
                    flux[i]=Primitive(PrimitiveType.Sphere,"Induction pulse",Vector3.zero,Vector3.one,frost,g,false);
                PutArray(sim,"flux",flux);
                var outgoing=new List<Renderer>();
                for(int k=0;k<=35;k++)
                {
                    float x=-1.15f+k*.535f;
                    Part(g,"Tie",V(x,-.734f,0),V(.214f,.191f,3.4f),armor);
                    for(int s=-1;s<=1;s+=2)
                    {
                        Part(g,"Clip",V(x,-.58f,s*1.35f),V(.121f,.114f,.138f),brass);
                        (k<=15?rail:outgoing).Add(Strip(g,V(x,-.617f,s*1.61f),V(.17f,.037f,.132f),pilot));
                    }
                }
                PutArray(sim,"railLamps",rail.ToArray()); PutArray(sim,"exitLamps",outgoing.ToArray());
                for(int s=-1;s<=1;s+=2)
                {
                    Part(g,"I beam",V(8,-.701f,s*1.09f),V(19,.552f,.217f),rib);
                    Part(g,"Track face",V(8,-.39f,s*1.09f),V(19,.074f,.241f),edge);
                    Part(g,"Inner flange",V(8,-.46f,s*.943f),V(19,.144f,.061f),patina);
                    Part(g,"Bus",V(8,-.561f,s*.59f),V(19,.108f,.125f),brass);
                    Part(g,"Bump stop",V(-1.619f,-.34f,s*1.09f),V(.37f,1.1f,.65f),shell,.053f);
                    Strip(g,V(-1.619f,.231f,s*1.09f),V(.246f,.066f,.51f),idle);
                    for(int i=0;i<2;i++)
                    {
                        float x=11.75f+3.01f*i;
                        Part(g,"Portal",V(x,-1.83f,s*2.45f),V(.81f,10.52f,.84f),shell,.08f);
                        Strip(g,V(x-.437f,1.42f,s*2.45f),V(.047f,2.11f,.158f),pilot);
                    }
                }
                Part(g,"Tunnel",V(16,1.08f,0),V(.6f,6,5.71f),recess);
                Part(g,"Lintel",V(11.75f,3.18f,0),V(.87f,.66f,5.59f),armor);
                var buffer=Group("Impact springs",g);
                Put(sim,"buffer",buffer);
                for(int s=-1;s<=1;s+=2)
                {
                    for(int k=0;k<5;k++)
                        Part(buffer,"Spring",V(-1.394f+.072f*k,-.14f,s*1.09f),V(.037f,.35f,.31f),brass);
                    Part(buffer,"Head",V(-1.044f,-.12f,s*1.09f),V(.086f,.561f,.57f),safety);
                }
                var pawl=Group("Ratchet",g);
                Put(sim,"pawl",pawl);
                for(int s=-1;s<=1;s+=2)
                {
                    Part(pawl,"Ratchet tooth",V(1.91f,-.227f,s*1.233f),V(.314f,.65f,.499f),brass,.043f);
                    Strip(pawl,V(1.91f,.114f,s*1.233f),V(.239f,.055f,.36f),idle);
                }
                var fly=Group("Winding drum",g);
                Put(sim,"flywheel",fly);
                Disc(fly,"Winding drum",Vector3.zero,1.66f,.33f,rib);
                Disc(fly,"Brake rim",V(0,.18f,0),1.58f,.06f,brass,collar);
                Disc(fly,"Hub",V(0,.19f,0),.64f,.077f,edge);
                for(int k=0;k<8;k++)
                {
                    var q=Quaternion.Euler(0,k*45,0);
                    Part(fly,"Spoke",q*V(.49f,.185f,0),V(.398f,.041f,.125f),k==0?safety:armor).rotation=q;
                }
                fly.position=V(-1.88f,-.39f,0);
                // Turntable bearing below the first bay, driven by the winding drum.
                var pit=Group("Turntable well",g);
                Disc(pit,"Base",V(0,-.995f,0),3.93f,.22f,rib);
                Disc(pit,"Runner",V(0,-.861f,0),3.94f,.084f,edge,lampCollar);
                Disc(pit,"Belt",V(0,-.826f,0),3.27f,.054f,patina,collar);
                for(int k=0;k<30;k++)
                {
                    var q=Quaternion.Euler(0,k*12,0);
                    Part(pit,"Scale",q*V(1.854f,-.807f,0),V(.158f,.035f,.067f),k%5==0?pilot:armor).rotation=q;
                }
                for(int i=-1;i<=1;i+=2)
                {
                    float z=2.45f*i;
                    for(int j=0;j<3;j++)
                    {
                        float x=11.75f;
                        Part(g,"Portal collar",V(x,2.67f-1.61f*j,z),V(.985f,.199f,1.04f),armor,.026f);
                        Part(g,"Portal lamp",V(x,2.55f-1.61f*j,z-.432f),V(.641f,.054f,.093f),pilot);
                    }
                    Part(g,"Service conduit",V(11.407f,1.12f,z-.36f),V(.137f,3.736f,.167f),patina);
                    Strip(g,V(11.75f,1.054f,z-.434f),V(.206f,1.045f,.058f),pilot);
                }
                for(int j=0;j<3;j++)
                    Pipe(g,V(-4.8f+j*.38f,-24,4.4f),V(-4.8f+j*.38f,7,4.4f),.123f,patina);
                for(int k=0;k<4;k++)
                {
                    var at=V(-4.42f,.57f-k*4.15f,4.4f);
                    Part(g,"Conduit clamp",at,V(1.23f,.27f,.413f),armor,.044f);
                    Part(g,"Wall anchor",at+V(0,0,1.11f),V(.326f,.208f,2.06f),shell);
                    Strip(g,at+V(0,0,-.21f),V(.48f,.048f,.034f),pilot);
                }
                for(int j=0;j<6;j++)
                    Part(g,"Lintel hazard",V(11.75f,3.16f,-2.81f+j*.001f)+V((j-2.5f)*.134f,0,0),
                        V(.069f,.355f,.03f),safety).rotation=Quaternion.Euler(0,0,-25);
                var pole=Group("Empty  /  N",g);
                Put(sim,"fixedPole",pole);
                Part(pole,"Coil",Vector3.zero,V(.86f,.33f,.83f),ruby,.036f);
                Part(pole,"Face",V(0,.171f,0),V(.64f,.031f,.646f),recess);
                Stencil(pole,"N",V(0,.196f,0),.074f,Color.white);
                var shoe=Group("Passenger pole",g);
                Put(sim,"shoe",shoe);
                Part(shoe,"Telescoping arm",V(.316f,-.147f,0),V(.871f,.121f,.351f),armor);
                Strip(shoe,V(.424f,-.079f,0),V(.469f,.029f,.103f),pilot);
                Disc(shoe,"Pole housing",Vector3.zero,.793f,.255f,shell);
                Put(sim,"shoeFace",Disc(shoe,"Passenger winding",V(0,.148f,0),.733f,.074f,north));
                Stencil(shoe,"N",V(0,.198f,0),.067f,Color.white);
                Put(sim,"shoeLetter",shoe.GetComponentInChildren<TextMesh>());
            }

            void MakeBadge(Transform g)
            {
                Part(g,"Inspection line",V(4.5f,-.534f,0),V(.068f,.078f,3.88f),copper);
                var feel=Group("Contact lever",g);
                Put(sim,"feeler",feel);
                Part(feel,"Toe",V(4.5f,-.251f,-1.83f),V(.24f,.55f,.257f),brass,.031f);
                Strip(feel,V(4.5f,.035f,-1.83f),V(.211f,.055f,.223f),copper);
                for(int k=0;k<9;k++)
                    Part(g,"Inspection circuit",V(4.5f,-.28f,-1.61f+k*.415f),V(.056f,.062f,.297f),copper);
                var c=CabinetMouth;
                Part(g,"Lost property",c+V(0,.15f,1.47f),V(1.57f,1.72f,.71f),shell,.041f);
                Part(g,"Slot",c+V(0,.079f,1.1f),V(1.344f,1.055f,.056f),recess);
                for(int i=-1;i<=1;i+=2)
                    Strip(g,c+V(.69f*i,.098f,1.02f),V(.046f,1.199f,.071f),copper);
                var box=Group("Register drawer",g);
                Put(sim,"cabinet",box);
                Part(box,"Tray",V(0,-.22f,.417f),V(1.11f,.171f,1.1f),edge,.032f);
                Part(box,"Front",V(0,-.161f,-.144f),V(1.19f,.311f,.071f),brass,.024f);
                Strip(box,V(0,-.127f,-.19f),V(.968f,.035f,.022f),copper);
                Transform Badge(string name)
                {
                    var t=Group(name,g);
                    Disc(t,"Brass seat number",Vector3.zero,.722f,.097f,copper);
                    Disc(t,"Enamel",V(0,.052f,0),.607f,.028f,recess);
                    Stencil(t,"02",V(0,.078f,.029f),.044f,Color.white);
                    for(int k=0;k<3;k++)
                        Part(t,"Scrape",V(.102f+k*.039f,.084f,-.156f+k*.036f),
                            V(.235f-.038f*k,.014f,.027f),copper).rotation=Quaternion.Euler(0,31,0);
                    return t;
                }
                Put(sim,"token",Badge("Lost seat badge"));
                Put(sim,"inlay",Badge("Restored seat badge"));
                Part(g,"Paper guide",V(8.53f,.045f,2.05f),V(1.257f,.179f,.459f),rib,.039f);
                for(int k=0;k<8;k++)
                    Part(g,"Paper feed",V(8.07f+.13f*k,.145f,2.05f),V(.066f,.026f,.366f),edge);
            }
        }
    }
}
