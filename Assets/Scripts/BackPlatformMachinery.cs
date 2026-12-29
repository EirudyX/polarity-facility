using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;

namespace PolarityFacility
{
    public sealed partial class BackPlatform
    {
        Transform pressBeam, counter, lift, springCoil, needleHead, pressDesk;
        readonly Transform[] locks=new Transform[2];
        readonly Transform[] sockets=new Transform[3];
        readonly Transform[] shutters=new Transform[2];
        readonly Renderer[] socketsLight=new Renderer[3],tickets=new Renderer[4],punchRow=new Renderer[4];
        readonly Color ink=new Color32(68,86,108,255);
        void Casing(V at,V size,Transform parent)
        {
            Part(at,size,navy,false,parent);
            Part(at+V.up*size.y*.5f,new V(size.x+.09f,.09f,size.z+.09f),steel,false,parent);
            Part(at+V.up*(size.y*.5f+.076f),new V(size.x-.17f,.07f,size.z-.17f),deck,false,parent);
            for(int i=-1;i<=1;i+=2)
                Part(at+new V(i*(size.x*.5f-.13f),0,-size.z*.5f),new V(.15f,size.y,.16f),steel,false,parent);
        }
        void Motor(Transform parent,V p,float r)
        {
            Disc(p,r,voidColor,false,parent);
            Disc(p+V.up*.09f,r*.89f,brass,false,parent);
            Disc(p+V.up*.15f,r*.67f,navy,false,parent);
            Disc(p+V.up*.22f,r*.24f,steel,false,parent);
            for(int i=0;i<8;i++)
            {
                Quaternion q=Quaternion.Euler(0,i*45,0);
                Part(p+q*V.forward*r*.47f+V.up*.21f,new V(.12f,.09f,.39f*r),steel,false,parent).localRotation=q;
            }
        }
        void Stripes(V p,int n,Transform parent)
        {
            Part(p,new V(n*.37f+.32f,.11f,.66f),voidColor,false,parent);
            for(int k=0;k<n;k++)
                Part(p+new V((k-(n-1)*.5f)*.37f,.06f,0),new V(.165f,.035f,.63f),ochre,false,parent).localRotation=Quaternion.Euler(0,29,0);
        }
        void DressMachinery()
        {
            BuildHinges();
            // Signal bridge on the reverse side of the ticket reader.
            pressDesk=Group("Double punch",site[0]+V.forward*2.4f);
            Casing(new V(0,.61f,0),new V(8.6f,.67f,1.68f),pressDesk);
            Part(new V(0,1.09f,0),new V(7.55f,.04f,1.35f),tile,false,pressDesk);
            for(int j=0;j<4;j++)
            {
                float x=-2.4f+j*1.6f;
                tickets[j]=Disc(new V(x,1.143f,.29f),.235f,voidColor,false,pressDesk).GetComponent<Renderer>();
                punchRow[j]=Disc(new V(x,1.143f,-.29f),.2f,deck,false,pressDesk).GetComponent<Renderer>();
            }
            needleHead=Group("Punch head",V.zero);needleHead.SetParent(pressDesk,false);
            Part(V.up*1.83f,new V(.75f,.61f,.64f),navy,false,needleHead);
            Part(new V(0,1.81f,-.345f),new V(.68f,.17f,.08f),ice,true,needleHead);
            Part(V.up*1.4f,new V(.17f,.29f,.17f),brass,false,needleHead);
            for(int sign=-1;sign<=1;sign+=2)
            {
                Casing(new V(4.13f*sign,1.37f,0),new V(.53f,1.96f,1.7f),pressDesk);
                Part(new V(4.13f*sign,2.5f,0),new V(.41f,.11f,1.41f),white,true,pressDesk);
                Part(new V(4.13f*sign,1.47f,-.89f),new V(.28f,1.26f,.08f),gold,true,pressDesk);
            }
            Part(new V(0,1.83f,.59f),new V(7.9f,1.47f,.05f),glass,false,pressDesk);
            Part(new V(0,2.5f,.56f),new V(7.96f,.08f,.08f),ice,true,pressDesk);
            for(int i=0;i<2;i++)
            {
                locks[i]=Group("Brake jaw",site[0]);int sign=i*2-1;
                Casing(V.up*.65f,new V(1.59f,.61f,2.39f),locks[i]);
                Motor(locks[i],V.up*1.13f,.62f);
                Stripes(new V(0,1.18f,-.81f),3,locks[i]);
                Part(new V(6.7f*sign,.36f,0),new V(4,.14f,.45f),deck,false,platform);
            }
            // Hoist drum, travelling basket, gauge and counterweight.
            V west=site[1];
            BuildRamp(west);
            lift=Group("Weight transfer",west);
            Casing(V.zero,new V(3.4f,.39f,3.4f),lift);
            for(int i=0;i<2;i++)
                hooks[i]=Part(new V(i*2-1,.39f,1.45f),new V(.85f,.26f,.24f),gold,true,lift);
            Stripes(new V(0,.36f,-1.34f),7,lift);
            counter=Group("Ballast",west);
            for(int j=0;j<4;j++)Part(V.up*j*.37f,new V(2.21f,.3f,1.74f),j%2==1?brass:deck,false,counter);
            pressBeam=Group("Scale beam",west+new V(0,3.6f,5.8f));
            Casing(V.zero,new V(12,.46f,1),pressBeam);
            Motor(pressBeam,V.up*.36f,1.05f);
            for(int sign=-1;sign<=1;sign+=2)
            {
                Part(west+new V(1.5f*sign,.36f,-3),new V(3,.09f,.19f),brass,false,fixtures);
                Part(west+new V(4+sign*1.43f,.39f,.48f),new V(.18f,.11f,10.6f),steel,false,fixtures);

                Part(new V(sign*1.46f,.51f,0),new V(.17f,.62f,3.25f),navy,false,lift);
                Part(new V(sign*1.46f,.84f,0),new V(.12f,.08f,3.25f),ice,true,lift);
                Casing(west+new V(7*sign,1.8f,5.84f),new V(1.24f,3.52f,1.7f),fixtures);
            }
            // Dial in the plane of the swinging bob, indexed from the low point.
            var dial=Group("Escapement",site[2]+new V(0,6,7.65f));
            dial.rotation=Quaternion.Euler(-90,0,0);
            Disc(V.zero,5.64f,navy,false,dial);
            Hoop(dial,V.up*.14f,5.46f,.21f,brass,false,60);
            Hoop(dial,V.up*.18f,4.43f,.06f,steel,false,60);
            for(int i=0;i<60;i++)
            {
                Quaternion q=Quaternion.Euler(0,i*6,0);bool large=i%5==0;
                Part(q*V.forward*4.93f+V.up*.22f,new V(large?.16f:.07f,.08f,large?.7f:.28f),large?gold:tile,large,dial).localRotation=q;
            }
            Motor(dial,V.up*.16f,1);
            Stencil(dial,V.up*.26f+V.forward*2.55f,"XII",1.13f,Color.white);
            Disc(new V(0,-5,-.12f),.84f,navy,false,arm).localRotation=Quaternion.Euler(90,0,0);
            Disc(new V(0,-5,-.22f),.45f,brass,false,arm).localRotation=Quaternion.Euler(90,0,0);
            for(int i=-1;i<=1;i+=2)
                Beam(site[2]+new V(i*6,.31f,1),site[2]+new V(i*6,.31f,6),.19f,.15f,brass,false,fixtures);
            // The return spring and two postal tracks.
            var east=site[3];
            springCoil=Group("Return winding",east+new V(5,3.52f,6));
            for(int i=0;i<10;i++)Hoop(springCoil,V.up*(.18f*i),.82f,.074f,brass,false,14);
            Casing(east+new V(5,1.71f,6),new V(2.36f,3.46f,2.35f),fixtures);
            for(int i=0;i<2;i++)
            {
                V p=east+new V(i==0?-3:1,0,-4);
                Beam(p+new V(0,.17f,1.31f),p+new V(0,.17f,8.62f),.84f,.07f,navy,false,fixtures);
                Beam(p+new V(0,.21f,1.31f),p+new V(0,.21f,8.62f),.14f,.04f,ice,true,fixtures);
                Casing(p+new V(0,.5f,7.42f),new V(1.7f,.7f,.54f),fixtures);
                var port=ports[i]=Group("Return port",p+new V(0,3.25f,7.42f));port.rotation=Quaternion.Euler(-90,0,0);
                Hoop(port,V.zero,1.23f,.33f,deck,false);
                Hoop(port,V.up*.16f,1.05f,.09f,ice,true);
            }
            for(int side=-1;side<=1;side+=2)Disc(V.up*.95f*side,.5f,navy,false,parcel);
            // Rolling stock, bogies and slatted roof vents.
            for(int i=-1;i<=1;i+=2)
            {
                Casing(new V(i*2.38f,.05f,0),new V(1.44f,.22f,5.76f),train);
                Part(new V(i*3.09f,.26f,0),new V(.1f,.13f,5.6f),ice,true,train);
                for(int j=-4;j<=4;j+=2)
                {
                    Part(new V(i*1.74f,1.54f,j),new V(.12f,1.28f,.1f),deck,false,train);
                    Part(new V(i*1.74f,1.87f,j),new V(.12f,.08f,1.41f),navy,false,train);
                    Part(new V(i*1.76f,1.54f,j+.76f),new V(.2f,2.21f,.13f),steel,false,train);
                }
                for(int j=-1;j<=1;j+=2)
                {
                    V p=new V(1.43f*i,.17f,3.6f*j);
                    Disc(p,.65f,voidColor,false,train).localRotation=Quaternion.Euler(0,0,90);
                    Disc(p+V.right*i*.12f,.35f,brass,false,train).localRotation=Quaternion.Euler(0,0,90);
                }
                shutters[(i+1)/2]=Part(new V(.82f*i,1.62f,-5.69f),new V(1.56f,1.42f,.15f),deck,false,train);
                Part(new V(0,0,-.62f),new V(.78f,.5f,.25f),gold,true,shutters[(i+1)/2]);
            }
            Part(new V(0,1.32f,-5.515f),new V(2.96f,1.95f,.025f),voidColor,false,train);
            Part(new V(0,.19f,-6.41f),new V(3.54f,.24f,2),deck,false,train);
            for(int i=-1;i<=1;i+=2)
            {
                Part(new V(i*1.68f,.38f,-6.48f),new V(.12f,.14f,1.84f),ice,true,train);
                Part(new V(i*1.65f,1.45f,-5.63f),new V(.11f,2.3f,.12f),brass,false,train);
                Part(new V(i*.85f,.34f,-6.48f),new V(1.34f,.05f,1.49f),navy,false,train);
            }
            Casing(V.up*2.86f,new V(1.85f,.43f,6.64f),train);
            for(int i=-9;i<=9;i++)Part(new V(0,3.22f,i*.31f),new V(1.46f,.1f,.16f),voidColor,false,train);
            Stencil(train,new V(0,2.87f,-4.18f),"02",.82f,Color.white);
            // Marshalling tracks follow the gradient between the two rings.
            for(int i=0;i<2;i++)
            {
                for(int j=-3;j<=3;j++)
                {
                    V at=site[5]+new V(j*1.7f,0,i*2-1);
                    var tie=Part(Ground(at)+V.up*.29f,new V(.33f,.13f,1.59f),navy,false,fixtures);
                    tie.up=Normal(at);
                    if(j==3)continue;
                    for(int d=-1;d<=1;d+=2)
                    {
                        V a=at+V.forward*d*.53f;
                        Beam(Ground(a)+V.up*.41f,Ground(a+V.right*1.7f)+V.up*.41f,.14f,.12f,brass,false,fixtures);
                    }
                }
                Casing(new V(0,.34f,0),new V(1.07f,.39f,1),carts[i]);
                Stripes(new V(0,.71f,0),2,carts[i]);
            }
            for(int i=0;i<3;i++)
            {
                V p=site[4+i];V dir=p.normalized;
                sockets[i]=Group("Permanent pier",Ground(p));
                sockets[i].up=Normal(p);
                var side=i==0?V.left:V.Cross(V.up,dir);
                Casing(side*6.5f+V.up*.6f,new V(1.7f,1.54f,1.72f),sockets[i]);
                socketsLight[i]=Disc(side*6.5f+V.up*1.59f,.61f,gold,true,sockets[i]).GetComponent<Renderer>();
                BuildApproach(i);
                for(int d=-1;d<=1;d+=2)
                {
                    if(i==0&&d==1)continue;
                    V a=p+side*d*5.46f;
                    Beam(Ground(a)-V.up*13,Ground(a)+V.up*1.8f,.54f,.58f,navy,false,fixtures);
                    Beam(Ground(a)+V.up*1.88f,Ground(a)+V.up*2.17f,.44f,.44f,ice,true,fixtures);
                }
            }
            for(int k=0;k<12;k++)
            {
                var q=Quaternion.Euler(0,0,k*30);
                Part(q*V.up*2.97f,new V(1.24f,.37f,1.12f),brass,false,wheel).localRotation=q;
            }
            for(int sign=-1;sign<=1;sign+=2)
            {
                V p=site[6]+V.right*sign*5.5f;
                for(int d=-1;d<=1;d+=2)
                {
                    V anchor=Ground(p+V.forward*d*6);
                    var cap=anchor+V.up*4.2f;
                    Beam(anchor,cap,.48f,.46f,deck,false,fixtures);
                    Beam(cap,Ground(p)+V.up*.56f,.12f,.12f,brass,false,fixtures);
                    Part(cap,V.one*.55f,ice,true,fixtures);
                }
            }
        }
        Transform ramp;
        void BuildRamp(V west)
        {
            ramp=Group("Folding apron",west+V.up*.18f);
            var vertices=new V[15*23];
            var indices=new int[14*22*6];
            int n=0;
            for(int x=0;x<15;x++)for(int z=0;z<23;z++)
            {
                int a=x*23+z;
                V p=new V(1+x*.5f,0,-3+z*.5f);
                vertices[a]=p+V.up*RampHeight(west+p);
                if(x==14||z==22)continue;
                indices[n++]=a;indices[n++]=a+1;indices[n++]=a+24;
                indices[n++]=a;indices[n++]=a+24;indices[n++]=a+23;
            }
            var m=new Mesh{name="Scales apron",vertices=vertices,triangles=indices};
            m.RecalculateNormals();
            trackMeshes.Add(m);
            ramp.gameObject.AddComponent<MeshFilter>().sharedMesh=m;
            ramp.gameObject.AddComponent<MeshRenderer>().sharedMaterial=Mat(steel);
        }
        float LiftHeight(V v)=>(s.step[1]==1||s.step[1]==2)?RampHeight(v):0;
        float RampHeight(V v)
        {
            V q=v-site[1];
            return 2.78f*Clamp01((q.z+3)/6)*Clamp01((3.2f-Abs(q.x-4.5f))/1.54f)*Clamp01((8-q.z)/2.5f);
        }
        readonly Renderer[,] stageLights=new Renderer[9,5];
        Transform balance;
        readonly Transform[] hooks=new Transform[2];
        float needleY,needleX,desk;
        bool deskReady;
        void StageSignals()
        {
            for(int j=1;j<=6;j++)
            {
                if(j==5)continue;
                V p=Deck(site[j]+V.back*(j==2?5.55f:j==1||j==3?6.1f:6.6f))-V.up*.072f;
                Part(p,new V(limits[j]*.74f+.24f,.2f,.58f),navy,false,fixtures);
                for(int k=0;k<limits[j];k++)
                    stageLights[j,k]=Part(p+new V((k-(limits[j]-1)*.5f)*.74f,.115f,0),new V(.57f,.063f,.32f),deck,false,fixtures).GetComponent<Renderer>();
            }
            balance=Group("Tilting beam",Ground(site[6])+new V(0,3.6f,3.5f));
            Part(V.zero,new V(9,.32f,.52f),steel,false,balance);
            for(int d=-1;d<=1;d+=2)
            {
                Part(V.right*d*4,new V(.85f,.61f,.69f),d>0?ice:gold,true,balance);
                V basePoint=Ground(site[6]+new V(d*.5f,0,3.5f));
                Beam(basePoint,balance.position,.19f,.21f,navy,false,fixtures);
                WorldBlock(basePoint+V.up*1.45f,new V(.27f,3,.26f));
            }
        }
        void TickMachinery()
        {
            for(int j=1;j<=6;j++)if(j!=5)
            for(int k=0;k<limits[j];k++)
            {
                bool active=k==s.step[j]&&Open(j);
                Transform lamp=stageLights[j,k].transform;
                lamp.localScale=new V(.57f,active&&moving==j?.063f+.11f*Sin(Progress*PI):.063f,.32f);
                stageLights[j,k].sharedMaterial=Mat(k<s.step[j]?ice:active?gold:deck,k<s.step[j]||active);
            }
            balance.rotation=Quaternion.Euler(0,0,tilt);
            bool weigh=moving==1;
            float load=LoadHeight;
            ramp.localScale=new V(1,Max(.001f,load),1);ramp.gameObject.SetActive(load>0);
            lift.position=site[1]+new V(4+Slide,-.055f+load*2.78f,-3+load*7);
            float lockAmount=s.step[1]==1&&weigh?Progress:s.step[1]==2?1-(weigh?Progress:0):0;
            for(int i=0;i<2;i++)hooks[i].localPosition=new V((i*2-1)*Lerp(1.15f,.44f,lockAmount),.39f,1.45f);
            counter.position=site[1]+new V(-5,3.6f-load*3,5);
            pressBeam.localRotation=Quaternion.Euler(0,0,Lerp(-9,9,load));
            float compression=s.step[3]==1?1:0;
            if(moving==3)compression=s.step[3]==0?SmoothStep(0,1,(Progress-.86f)*7.15f):1-SmoothStep(0,1,Progress*12);
            springCoil.localScale=new V(1,1-.59f*compression,1);
            for(int i=0;i<3;i++)TickApproach(i);
            float show=Open(8)&&s.step[8]==2&&!ended?1:0;
            if(Travelling&&s.step[8]==1)show=Segment(.83f,.99f);
            if(Punching)show=1-Segment(.55f,.93f);
            desk=!deskReady||Travelling||Punching?show:MoveTowards(desk,show,Time.deltaTime*1.2f);
            deskReady=true;
            pressDesk.position=site[0]+V.back*3.56f+V.down*(1-SmoothStep(0,1,desk))*2.9f;
            pressDesk.gameObject.SetActive(desk>0);
            float step=Time.deltaTime*4;
            needleX=MoveTowards(needleX,paper,step);
            needleY=MoveTowards(needleY,needle,step);
            float stroke=Punching?Sin(PI*Segment(.25f,.53f)):0;
            if(Punching&&MotionTime>=.25f){needleX=paper;needleY=needle;}
            needleHead.localPosition=new V(-2.4f+needleX*1.6f,-.22f*stroke,.28f-.56f*needleY);
            for(int i=0;i<4;i++)
            {
                tickets[i].sharedMaterial=i==paper||paper==2&&i==3?Mat(ice,true):Mat(voidColor);
                punchRow[i].sharedMaterial=i==paper&&needle==1?Mat(gold,true):Mat(deck);
            }
            TickHinges();
            float door=ended?1-SmoothStep(0,1,(endTime-1.98f)*1.54f):s.step[8]==3?1:Punching?Segment(.55f,.98f):0;
            for(int i=0;i<2;i++)
            {
                float opening=s.step[7]>0?1:moving==7?Progress:0;
                locks[i].gameObject.SetActive(!Done(7)&&(!Flipping||MotionTime<.08f));
                locks[i].position=site[0]+V.right*(i*2-1)*Lerp(5.55f,7.7f,opening)-V.up*2*(Flipping?Segment(0,.08f):0);
                shutters[i].localPosition=new V((.82f+1.47f*door)*(i*2-1),1.62f,-5.69f);
            }
        }
    }
}
