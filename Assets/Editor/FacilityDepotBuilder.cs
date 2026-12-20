using UnityEngine;
using System.Collections.Generic;
using static PolarityFacility.LastTrain;

namespace PolarityFacility
{
    public static partial class FacilityBuilder
    {
        private sealed partial class FoundryArt
        {
            BoxCollider Limit(Transform g,float x,float z,float width,float depth,bool floor=false)
            {
                var b=Group(floor?"Running surface":"Safety stop",g).gameObject.AddComponent<BoxCollider>();
                b.center=V(x,floor?-.15f:1.7f,z);
                b.size=V(width,floor?.3f:4,depth);
                return b;
            }

            void Landing(Transform g,float x,float z,float w,float d,string number)
            {
                Part(g,"Girder",V(x,-2.13f,z),V(w,4.03f,d),shell,.066f);
                Part(g,"Sill",V(x,-.134f,z),V(w+.05f,.179f,d+.05f),edge,.032f);
                DeckFacade(g,x-w/2,x+w/2,z-d/2,0,3.77f,number);
                int nx=Mathf.RoundToInt(w/1.19f),nz=Mathf.RoundToInt(d/1.11f);
                for(int i=0;i<nx;i++)
                for(int j=0;j<nz;j++)
                    Part(g,"Enamel",V(x+w*((i+.5f)/nx-.5f),-.026f,z+d*((j+.5f)/nz-.5f)),
                        V(w/nx-.012f,.052f,d/nz-.012f),(i+j*5)%7==0?top:lightTop);
                for(int s=-1;s<=1;s+=2)
                {
                    float side=x+s*w*.5f;
                    Hazard(g,side-s*.1f,0,z-d*.5f+.13f,z+d*.5f-.13f,-s);
                    for(int t=-1;t<=1;t+=2)
                    {
                        var p=V(side,.189f,z+t*(d*.5f-.11f));
                        Part(g,"Post",p,V(.225f,.428f,.228f),armor,.032f);
                        Strip(g,p+Vector3.up*.227f,V(.153f,.046f,.192f),frost);
                    }
                    Pipe(g,V(x-w/2,.208f,z+s*(d/2-.07f)),V(x+w/2,.208f,z+s*(d/2-.07f)),.042f,edge);
                }
            }

            void MakeDepot()
            {
                var rooms=new[]{Group("06  Weighbridge"),Group("07  Dead letter office"),Group("08  Signal box")};
                PutArray(sim,"depots",rooms);
                var well=Group("07B  Inertial lift");
                MakeIncline(well);
                var padText=new TextMesh[Switches.Length];
                var ring=new Renderer[Switches.Length];
                for(int i=0;i<ring.Length;i++)
                {
                    var g=rooms[i<4?0:i<8?1:2];
                    if(i>=14) g=well;
                    var p=Switches[i];
                    SocketSkin(g,p,.729f,idle,out ring[i]);
                    if(i>=8 && i<12)
                    {
                        float a=i==8?-90:i==9?0:i==10?180:90;
                        for(int s=-1;s<=1;s+=2)
                        {
                            var rot=Quaternion.Euler(0,a,0);
                            Part(g,"Arrow",p+rot*V(.121f*s,.143f,.039f),V(.101f,.025f,.418f),frost)
                                .rotation=rot*Quaternion.Euler(0,-s*48,0);
                        }
                    }
                    else if(i>=14) Stencil(g,i>=16?"OUT":i==14?"I":"II",p+Vector3.up*.15f,.044f,Color.white);
                    else if(i>=12) Stencil(g,i==12?"N":"S",p+Vector3.up*.15f,.068f,i==12?new Color(1,.28f,.2f):Color.cyan);
                    else if(i>=6) Stencil(g,"OUT",p+Vector3.up*.15f,.034f,Color.white);
                    else Stencil(g,i<4?"KG":i==4?"I":"II",p+Vector3.up*.15f,.048f,Color.white);
                    padText[i]=g.GetChild(g.childCount-1).GetComponent<TextMesh>();
                }
                PutArray(sim,"padText",padText);
                PutArray(sim,"switches",ring);
                MakeScale(rooms[0]);
                MakeSorter(rooms[1]);
                MakeSignalBox(rooms[2]);
                foreach(var g in new[]{rooms[0],rooms[1],rooms[2],well})
                {
                    for(int s=-1;s<=1;s+=2)
                    {
                        float x=s*7.48f;
                        Part(g,"Service tower",V(x,-6,3.4f),V(.84f,17,1.13f),shell,.076f);
                        for(int j=0;j<5;j++)
                        {
                            var at=V(x,2.09f-2.63f*j,3.4f);
                            Part(g,"Collar",at,V(1,.29f,1.32f),armor);
                            Strip(g,at+V(0,0,-.672f),V(.629f,.068f,.034f),pilot);
                        }
                        for(int k=0;k<3;k++) Pipe(g,V(x+s*(.66f+.26f*k),-18,3.5f),V(x+s*(.66f+.26f*k),7,3.5f),.094f,patina);
                    }
                    g.gameObject.SetActive(false);
                }
            }

            void MakeScale(Transform g)
            {
                var span=Group("Weigh span",g);
                Put(sim,"span",span);
                Limit(g,0,0,12,7.3f,true);
                Put(sim,"spanLock",Limit(g,0,0,3.2f,3.16f));
                var weights=new Transform[2];
                for(int i=0;i<2;i++)
                {
                    int s=i*2-1;
                    Landing(g,s*3.8f,0,4.4f,7.2f,i==0?"03":"04");
                    Limit(g,s*6.07f,0,.14f,7.5f);
                    Limit(g,0,s*3.68f,12.2f,.16f);
                    Limit(g,0,s*2.57f,3.2f,2.3f);
                    Part(g,"Door lintel",V(s*3.87f,.043f,0),V(3.34f,.073f,.169f),armor);
                    for(int t=-1;t<=1;t+=2)
                    {
                        Part(g,"Pipe duct",V(s*3.3f,.023f,t*.896f),V(.183f,.04f,1.76f),rib);
                        Strip(g,V(s*3.3f,.049f,t*.896f),V(.067f,.018f,1.76f),brass);
                        Part(g,"Guard",V(t*1.61f,.118f,s*2.52f),V(.14f,.23f,2.124f),armor);
                        Pipe(g,V(t*1.61f,.37f,s*1.49f),V(t*1.61f,.37f,s*3.51f),.058f,edge);
                    }
                    Pipe(g,V(6*s,.32f,-3.55f),V(6*s,.32f,3.55f),.051f,edge);
                    for(int k=0;k<3;k++)
                    {
                        var at=V(s*(2.06f+.235f*k),.021f,.33f);
                        Part(g,"Travel marking",at,V(.104f,.02f,.391f),s<0?safety:armor).rotation=Quaternion.Euler(0,29,0);
                    }
                    weights[i]=Group("Ballast",g);
                    for(int k=0;k<3;k++) Disc(weights[i],"Weight",V(0,.12f+k*.109f,0),1.177f,.075f,copper,collar);
                    Part(span,"Lift rail",V(0,.066f,s*1.38f),V(3.23f,.137f,.126f),shell);
                    Strip(span,V(0,.145f,s*1.38f),V(3.13f,.022f,.095f),live);
                    for(int t=-1;t<=1;t+=2)
                    {
                        Disc(g,"Hydraulic barrel",V(t*.99f,-4.56f,s*.83f),.5f,4.56f,armor);
                        Disc(span,"Ram",V(t*.99f,-2.24f,s*.83f),.324f,4.34f,edge);
                        Disc(g,"Seal",V(t*.99f,-2.26f,s*.83f),.59f,.17f,brass);
                    }
                }
                PutArray(sim,"weights",weights);
                Part(span,"Lift",V(0,-.25f,0),V(3.21f,.393f,2.86f),shell,.043f);
                for(int k=-5;k<=5;k++)
                    Part(span,"Slats",V(k*.289f,-.055f,0),V(.274f,.11f,2.77f),Mathf.Abs(k)>3?safety:edge);
                Stencil(span,"1.0 T",V(0,.027f,0),.087f,Color.white);
                Stencil(g,"03",V(-4.86f,.021f,2.53f),.131f,new Color32(99,111,124,255));
                Stencil(g,"MAIL",V(4.82f,.021f,2.53f),.063f,new Color32(99,111,124,255));
                Envelope(g).position=V(4.91f,.14f,-2.49f);
            }

            Transform Envelope(Transform g)
            {
                var e=Group("Return to sender",g);
                Part(e,"Paper",Vector3.zero,V(.77f,.092f,.503f),paper,.014f);
                for(int s=-1;s<=1;s+=2)
                    Part(e,"Fold",V(.18f*s,.054f,.084f),V(.442f,.016f,.029f),brass).rotation=Quaternion.Euler(0,-s*34,0);
                Disc(e,"Seal",V(0,.064f,-.055f),.164f,.037f,ruby);
                return e;
            }

            void MakeSorter(Transform g)
            {
                var coils=new Renderer[2];
                for(int i=0;i<2;i++)
                {
                    int s=i*2-1;
                    Landing(g,0,s*3.48f,11.8f,2.29f,i==0?"04":"05");
                    Limit(g,0,s*3.48f,11.8f,2.29f,true);
                    Limit(g,0,s*4.71f,12,.17f);
                    Limit(g,s*5.98f,0,.16f,10);
                    Part(g,"Induction bed",V(s*1.92f,-.36f,0),V(3.823f,.625f,4.53f),shell,.064f);
                    for(int j=-4;j<=4;j++)
                    {
                        Part(g,"Calibration",V(s*1.92f,-.031f,j*.47f),V(3.74f,.018f,.02f),edge);
                        Part(g,"Calibration",V(s*1.92f+j*.415f,-.031f,0),V(.02f,.018f,4.4f),edge);
                    }
                    var p=V(s*1.83f,0,0);
                    Disc(g,"Core",p,2.82f,.063f,rib);
                    Disc(g,"Collar",p+Vector3.up*.043f,2.74f,.054f,edge,collar);
                    coils[i]=Disc(g,"Inductor",p+Vector3.up*.067f,2.31f,.061f,north,lampCollar);
                    for(int k=0;k<16;k++)
                    {
                        Quaternion q=Quaternion.Euler(0,k*22.5f,0);
                        Part(g,"Winding",p+q*V(1.285f,.097f,0),V(.248f,.051f,.074f),brass).rotation=q;
                    }
                    Stencil(g,i==0?"I":"II",p+Vector3.up*.083f,.123f,Color.white);
                    Part(g,"Wire",V(p.x,.034f,s*2.19f),V(.134f,.046f,1.91f),brass);
                    Part(g,"Feed rail",V(0,-.423f,s*2.24f),V(11.74f,.62f,.143f),armor);
                    Strip(g,V(0,-.097f,s*2.24f),V(11.59f,.036f,.083f),pilot);
                    for(int j=0;j<3;j++) Disc(g,"Insulator",V(-5.23f+j*.38f,.12f,s*1.64f),.292f,.35f,edge);
                }
                PutArray(sim,"coils",coils);
                Limit(g,0,0,12,4.68f);
                Part(g,"Spring housing",V(-4.795f,-.35f,0),V(1.83f,.846f,4.433f),armor,.062f);
                Part(g,"Breech",V(-4.795f,.097f,0),V(1.8f,.092f,1.34f),rib);
                var piston=Group("Return spring",g);
                Put(sim,"piston",piston);
                for(int k=0;k<7;k++)
                    Part(piston,"Bellows",V(-5.61f+k*.176f,.325f,0),V(.094f,.34f,.574f),brass);
                Part(piston,"Ram",V(-4.43f,.339f,0),V(.202f,.43f,1.161f),safety,.025f);
                Put(sim,"mail",Envelope(g));
                Put(sim,"trace",MakeSignal(g));
                var slots=new Renderer[4];
                Part(g,"Sorting comb",V(4.78f,-.206f,0),V(1.83f,.53f,4.51f),rib,.059f);
                for(int i=0;i<4;i++)
                {
                    float z=Slot(i);
                    Part(g,"Pigeonhole",V(4.82f,.183f,z),V(1.64f,.269f,.814f),armor,.038f);
                    Part(g,"Tray",V(4.82f,.326f,z),V(1.51f,.027f,.721f),recess);
                    slots[i]=Strip(g,V(4.13f,.36f,z),V(.122f,.043f,.708f),frost);
                    Stencil(g,i==0?"01":i==3?"02":"*",V(4.88f,.356f,z),.059f,i==1||i==2?new Color(1,.66f,.2f):Color.white);
                }
                PutArray(sim,"boxes",slots);
                var seal=Group("Postmark",g);
                Disc(seal,"Stamp",Vector3.zero,.814f,.121f,copper);
                Disc(seal,"Relief",V(0,.076f,0),.649f,.058f,recess);
                Stencil(seal,"01",V(0,.113f,0),.056f,Color.white);
                Put(sim,"seal",seal);
            }

            void MakeSignalBox(Transform g)
            {
                Landing(g,0,-3.205f,12,3.31f,"05");
                Limit(g,0,-3.205f,12,3.31f,true);
                Limit(g,0,-1.47f,12,.16f);
                Limit(g,0,-4.94f,12,.16f);
                Part(g,"Interlocking frame",V(0,-.66f,1.45f),V(11.11f,1.17f,5.92f),shell,.087f);
                var lamps=new Renderer[28];
                for(int k=0;k<28;k++)
                {
                    var p=Cell(k);
                    Part(g,"Track panel",p-Vector3.up*.071f,V(1.477f,.134f,1.315f),k%2==0?armor:shell);
                    for(int s=-1;s<=1;s+=2)
                    {
                        Part(g,"Track",p+V(.236f*s,.021f,0),V(.053f,.052f,1.35f),edge);
                        Part(g,"Track",p+V(0,.021f,.236f*s),V(1.51f,.055f,.053f),edge);
                    }
                    lamps[k]=Disc(g,"Point lamp",p+Vector3.up*.059f,.249f,.037f,brass);
                    if(System.Array.IndexOf(Blocks,k)>=0)
                    {
                        Part(g,"Fuse box",p+Vector3.up*.318f,V(1.297f,.607f,1.102f),rib,.068f);
                        for(int j=-2;j<=2;j++)
                            Part(g,"No entry",p+V(.214f*j,.632f,0),V(.102f,.023f,.754f),safety)
                                .rotation=Quaternion.Euler(0,25,0);
                    }
                }
                PutArray(sim,"pathLights",lamps);
                var cars=new Transform[2]; var fin=new Transform[2];
                var letters=new Transform[2]; var lights=new Transform[2];
                var windows=new Renderer[12];
                for(int i=0;i<2;i++)
                {
                    int s=i*2-1;
                    Limit(g,s*6.08f,-3.24f,.16f,3.57f);
                    var color=i==0?north:south;
                    var p=Cell(23+i*2);
                    Disc(g,"Receiver",p+V(0,.086f,0),1.271f,.081f,color,collar);
                    Disc(g,"Receiver",p+V(0,.114f,0),1.003f,.055f,frost,lampCollar);

                    var t=Group("Postal trolley",g);
                    cars[i]=t;
                    Part(t,"Truck",V(0,.22f,0),V(1.055f,.239f,.895f),rib,.045f);
                    Part(t,"Fascia",V(0,.418f,0),V(1.119f,.181f,.958f),color,.031f);
                    Part(t,"Roof",V(0,.514f,0),V(.927f,.021f,.743f),armor);
                    letters[i]=Envelope(g);
                    lights[i]=Group("Last platform lamp",g);
                    Disc(lights[i],"Lamp",Vector3.zero,.72f,.16f,live);
                    Disc(lights[i],"Light",V(0,.096f,0),.541f,.061f,frost);
                    fin[i]=Group("Letter box flap",g);
                    Part(fin[i],"Shutter",Vector3.zero,V(1.41f,.796f,.101f),edge,.037f);
                    Strip(fin[i],V(0,-.31f,-.063f),V(1.253f,.068f,.032f),color);
                    Part(g,"Locker",V(p.x,.594f,4.72f),V(1.72f,1.82f,.81f),shell,.063f);
                    Part(g,"Slot",V(p.x,.72f,4.281f),V(1.504f,1.15f,.081f),recess);
                    Stencil(g,i==0?"01":"02",V(p.x,1.41f,4.261f),.046f,Color.white,0);
                    for(int k=0;k<6;k++)
                    {
                        float x=s*(2.85f+k*.456f);
                        Part(g,"Station",V(x,.49f,4.94f),V(.46f,1.52f,.869f),armor);
                        windows[6*i+k]=Strip(g,V(x,.692f,4.48f),V(.346f,.588f,.056f),recess);
                    }
                    Disc(g,"Brake collar",Switches[i+12]+V(0,.06f,0),1.726f,.049f,color,lampCollar);
                    Pipe(g,V(-10,1.178f,6.2f+s*.45f),V(10,1.178f,6.2f+s*.45f),.09f,edge);
                }
                Part(g,"High line",V(0,.81f,6.2f),V(20,.532f,1.31f),rib);
                for(int i=-12;i<=12;i++)
                    Part(g,"Tie",V(i*.79f,1.101f,6.2f),V(.216f,.146f,1.59f),armor);
                var train=Group("Return service",g);
                for(int i=0;i<3;i++)
                {
                    Part(train,"Coach",V(-2.83f*i,.647f,0),V(2.751f,1.164f,1.372f),edge,.091f);
                    Part(train,"Vent",V(-2.83f*i,1.282f,0),V(1.81f,.105f,.88f),armor,.032f);
                    for(int j=-3;j<=3;j++) Part(train,"Grille",V(-2.83f*i+j*.214f,1.35f,0),V(.112f,.039f,.67f),rib);
                    for(int j=-1;j<=1;j+=2)
                    {
                        Part(train,"Running gear",V(-2.83f*i+j*.85f,.06f,0),V(.62f,.22f,1.23f),recess);
                        Strip(train,V(-2.83f*i+j*1.27f,.667f,-.701f),V(.06f,.87f,.05f),pilot);
                    }
                    Part(train,"Stripe",V(-2.83f*i,.351f,-.697f),V(2.732f,.169f,.083f),brass);
                    for(int k=0;k<4;k++) Strip(train,V(-2.83f*i-.91f+.61f*k,.795f,-.696f),V(.469f,.432f,.046f),copper);
                }
                Put(sim,"homeTrain",train);
                PutArray(sim,"windows",windows); PutArray(sim,"couriers",cars);
                PutArray(sim,"fins",fin); PutArray(sim,"envelopes",letters); PutArray(sim,"lanterns",lights);
            }
        }
    }
}
