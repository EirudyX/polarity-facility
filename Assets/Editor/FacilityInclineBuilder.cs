using UnityEngine;
using static PolarityFacility.LastTrain;

namespace PolarityFacility
{
    public static partial class FacilityBuilder
    {
        private sealed partial class FoundryArt
        {
            void MakeIncline(Transform g)
            {
                Put(sim,"incline",g);
                Landing(g,0,-2.64f,12,3.88f,"05");
                Limit(g,0,-2.64f,12,3.88f,true);
                Limit(g,0,-.61f,12,.18f);
                Limit(g,0,-4.67f,12,.18f);
                var terminals=new Renderer[2];
                var drivers=new Renderer[2];
                var stops=new Transform[2];
                var parcels=new Transform[2];
                var sacks=new Transform[2];
                var meter=new Renderer[21];
                for(int k=-23;k<=23;k++)
                {
                    var p=Bowl(k*.2f);
                    var q=Quaternion.Euler(0,0,Mathf.Atan(.214f*k*.2f)*Mathf.Rad2Deg);
                    float size=.204f*Mathf.Sqrt(1+Mathf.Pow(.214f*k*.2f,2));
                    Part(g,"Arch segment",p+q*V(0,-.42f,0),V(size+.022f,.612f,2.04f),k%3==0?armor:shell).rotation=q;
                    for(int s=-1;s<=1;s+=2)
                        Part(g,"Runner",p+q*V(0,-.068f,s*.561f),V(size,.124f,.172f),edge).rotation=q;
                    if(k%2==0)
                        Part(g,"Tie",p+q*V(0,-.177f,0),V(.151f,.137f,2.38f),patina).rotation=q;
                }
                for(int k=-10;k<=10;k++)
                {
                    var p=Bowl(.44f*k);
                    var q=Quaternion.Euler(0,0,Mathf.Atan(.214f*k*.44f)*Mathf.Rad2Deg);
                    meter[k+10]=Strip(g,p+q*V(0,-.381f,-1.044f),V(.266f,.132f,.061f),pilot);
                    meter[k+10].transform.rotation=q;
                }
                var car=Group("Induction cradle",g);
                Put(sim,"gondola",car);
                Part(car,"Trolley",V(0,.188f,0),V(1.16f,.347f,1.889f),edge,.061f);
                Part(car,"Tray",V(0,.371f,0),V(1.05f,.091f,1.747f),rib);
                Put(sim,"poleLamp",Strip(car,V(0,.215f,-.954f),V(.866f,.197f,.063f),ruby));
                for(int i=0;i<2;i++)
                {
                    int s=i*2-1;
                    Limit(g,6.08f*s,-2.64f,.16f,4);
                    sacks[i]=Envelope(car);
                    sacks[i].position=V(0,.484f,s*.405f);
                    var p=V(s*5.41f,0,1.34f);
                    Part(g,"Post lift",p+V(0,-2.4f,0),V(1.59f,10.15f,2.79f),shell,.08f);
                    Part(g,"Tray",p+V(0,2.71f,0),V(1.705f,.215f,2.76f),edge,.05f);
                    Part(g,"In tray",p+V(0,2.82f,0),V(1.09f,.05f,1.421f),recess);
                    terminals[i]=Strip(g,p+V(0,2.698f,-1.4f),V(1.481f,.138f,.068f),frost);
                    Stencil(g,i==0?"01":"02",p+V(0,2.14f,-1.411f),.104f,Color.white,0);
                    for(int k=0;k<6;k++)
                        Part(g,"Vent",p+V(0,1.45f-.146f*k,-1.408f),V(1.156f,.082f,.057f),armor);
                    parcels[i]=Envelope(g);
                    stops[i]=Group("Impact spring",g);
                    Part(stops[i],"Ram",p+V(-s*.49f,2.901f,0),V(.12f,.24f,1.814f),safety);
                    for(int j=0;j<3;j++)
                        Part(stops[i],"Spring",p+V(-s*(.64f+.071f*j),2.82f,0),V(.038f,.223f,1.336f),brass);
                    for(int j=0;j<2;j++)
                    {
                        float x=s*(1.26f+j*2.11f);
                        Disc(g,"Cylinder",V(x,-4.77f,1.34f),.651f,7.31f,armor);
                        Disc(g,"Piston",V(x,Bowl(x).y-1.763f,1.34f),.427f,2.51f,edge);
                        Disc(g,"Seal",V(x,-1.144f,1.34f),.733f,.192f,brass);
                    }
                    var key=Switches[14+i];
                    drivers[i]=Disc(g,"Winding",key+V(0,.046f,0),1.891f,.066f,brass,lampCollar);
                    Part(g,"Conduit",key+V(0,.035f,1.12f),V(.173f,.046f,.478f),armor);
                    for(int k=0;k<(i==0?3:1);k++)
                        Part(g,"Drive stripe",key+V(1.164f*s+.181f*k*s,.02f,0),V(.097f,.022f,.814f),safety);
                }
                PutArray(sim,"terminals",terminals);
                PutArray(sim,"drivers",drivers);
                PutArray(sim,"plungers",stops);
                PutArray(sim,"sacks",sacks);
                PutArray(sim,"deliveredMail",parcels);
                PutArray(sim,"meter",meter);
            }
        }
    }
}
