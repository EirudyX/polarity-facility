using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;

namespace PolarityFacility
{
    public sealed partial class BackPlatform
    {
        sealed partial class Sky
        {
            // Service sidings on the disused arcs behind the six existing barricades.
            void Galleries()
            {
                for(int tier=0;tier<3;tier++)
                {
                    var w=new Works();
                    float radius=radii[tier];
                    int count=tier==0?120:tier==1?88:52;
                    bool Closed(float a)=>tier==0?a>213||a<162:tier==1?a>204||a<69:a>122&&a<327;
                    for(int j=0;j<count;j++)
                    {
                        float a=360f*j/count;
                        var q=Yaw(a);
                        V p=At(radius,a);
                        V z=At(radius,a+360f/count);
                        float length=(p-z).magnitude;
                        if(OnBay(p)||OnBay(z)||D(p,P[locks[tier]])<6||D(p,P[locks[tier]+1])<6)continue;
                        for(int d=-1;d<=1;d+=2)
                        {
                            var u=At(radius+d*6.53f,a)+U(.036f);
                            var v=At(radius+d*6.53f,a+360f/count)+U(.036f);
                            w.Bar(u,v,.82f,.042f,Coal);
                            w.Bar(u+U(.032f),v+U(.032f),.39f,.042f,Transport[tier]);
                            w.Bar(u-q*V.right*.08f,u+q*V.right*.08f,1.16f,.14f,Tin);
                            if(j%3==0)
                            {
                                var anchor=At(radius+8.26f*d,a);
                                w.Block(anchor+U(.65f),X(.73f,.73f,1.7f),Rib,q);
                                w.Block(anchor+U(1.6f),X(.65f,.66f,.35f),j%2==0?Amber:Transport[tier],q);
                                w.Block(anchor+U(1.91f),X(.83f,.82f,.26f),Oxide,q);
                            }
                        }
                        if(!Closed(a))continue;
                        for(int d=-1;d<=1;d+=2)
                        {
                            V start=At(radius+2*d,a)+U(.34f),finish=At(radius+2*d,a+360f/count)+U(.34f);
                            w.Pipe(start,finish,.29f,j%7==0?Oxide:Rib,7);
                        }
                        if(j%6==0)
                        {
                            // Open loading cranes break the skyline at irregular intervals.
                            float height=4+(j/6*7%6)*1.33f;
                            V head=p+U(height);
                            for(int d=-1;d<=1;d+=2)
                            {
                                V post=p+q*X(0,d*4.9f);
                                w.Block(post+U(height*.5f),X(1.18f,1.5f,height),Coal,q);
                                w.Block(post+U(1.28f),X(2.11f,2.19f,2.56f),Rib,q);
                                w.Block(post+U(2.7f),X(2.31f,2.48f,.26f),Copper,q);
                                w.Bar(post+U(height*.39f),head+q*X(0,d*2.2f),.43f,.54f,Oxide);
                                w.Block(post+U(height+1.1f),X(.5f,.5f,.78f),Amber,q);
                                w.Bar(post+U(height*.87f),post+q*X(length*1.45f,0,.07f),.14f,.14f,Rib);
                            }
                            w.Block(head,X(1.53f,13,1.16f),Oxide,q);
                            w.Block(head+U(.64f),X(1.81f,13,.23f),Tin,q);
                            w.Block(head+U(.8f),X(.5f,6.3f,.21f),Transport[tier],q);
                            w.Block(head-U(.94f),X(2.02f,2.61f,1.41f),Rib,q);
                            w.Bar(head,head-U(2.4f),.13f,.13f,Soot);
                            w.Block(head-U(2.46f),X(.75f,1.1f,.71f),Copper,q);
                        }
                        else if(j%6==3)
                        {
                            V pad=p+q*X(0,j%4==1?3:-3);
                            w.Block(pad+U(.76f),X(5,5,1.52f),Coal,q);
                            w.Block(pad+U(1.52f),X(5.1f,5.12f,.2f),Tin,q);
                            w.Pipe(pad+U(1.62f),pad+U(3.61f),2.17f,Rib,16);
                            w.Band(pad+U(3.58f),2.16f,.3f,.41f,Copper,16);
                            w.Band(pad+U(3.35f),2.18f,.18f,.31f,Transport[tier],16);
                            for(int n=-2;n<=2;n++)
                                w.Block(pad+q*X(n*.68f,0,3.45f),X(.29f,3.81f,.27f),Coal,q);
                        }
                    }
                    w.Upload(this,"Postal gantries "+tier,V.zero);
                    var side=new Works();
                    float mid=tier==2?24:radius-15.5f,lengthOfSpan=tier==2?28:15;
                    for(int d=-1;d<=1;d+=2)
                    {
                        V hub=X(d*2.75f,mid);
                        side.Block(hub-U(.84f),X(.66f,lengthOfSpan,1.41f),Oxide,Quaternion.identity);
                        side.Block(hub+U(.046f),X(.53f,lengthOfSpan,.126f),Amber,Quaternion.identity);
                        for(int j=-1;j<=1;j++)
                        {
                            V seat=hub+X(0,j*(lengthOfSpan/2-1.76f));
                            side.Block(seat,X(1.11f,1.93f,.73f),Rib,Quaternion.identity);
                            side.Block(seat+U(.46f),X(.59f,1.52f,.32f),Frost,Quaternion.identity);
                        }
                    }
                    side.Upload(this,"Docking beacons "+tier,V.zero,rotor[tier]);
                }
            }
        }
    }
}
