using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;

namespace PolarityFacility
{
    public sealed partial class BackPlatform
    {

        void Detail()
        {

            for(int side=-1;side<=1;side+=2)
            {
                V c=site[0]+V.right*side*10.9f;
                for(int j=-1;j<=1;j+=2)
                {
                    // Leave clear sight lines to the axle and the two refuge pads.
                    Beam(c+new V(0,4.5f,j*4.4f),c+new V(0,4.5f,j*7.6f),1.38f,.24f,navy,false,fixtures);
                    Beam(c+new V(0,4.6f,j*4.5f),c+new V(0,4.6f,j*7.5f),.14f,.1f,ice,true,fixtures);
                    V foot=c+V.forward*j*6.9f;
                    Disc(foot+V.up*.4f,.86f,steel,false,fixtures);
                    Part(foot+V.up*1.2f,new V(1.15f,1.5f,1.15f),navy,false,fixtures);
                    Part(foot+V.up*1.69f,new V(1.2f,.18f,1.2f),gold,true,fixtures);
                    Beam(foot+V.up*2,foot+new V(0,4.4f,-j*2.3f),.24f,.24f,steel,false,fixtures);
                }
                for(int i=0;i<3;i++)
                {
                    V p=site[0]+new V(side*(11.5f+i*1.35f),-1.1f,-7);
                    Beam(p+V.forward,p+V.back*4,.68f,.7f,steel,false,fixtures);
                    for(int j=0;j<3;j++)Part(p-V.forward*j*1.4f,new V(.82f,.85f,.22f),navy,false,fixtures);
                }
            }
            for(int j=-1;j<=1;j+=2)
            {
                Part(new V(j*1.56f,2.78f,0),new V(.15f,.08f,10.8f),gold,true,train);
                for(int n=-4;n<=4;n+=2)
                    Part(new V(j*1.23f,2.8f,n),new V(.46f,.12f,1.34f),gold,true,train);
            }
            // A lower maintenance city silhouettes the three suspended tracks.
            var random=new System.Random(401);
            for(int k=0;k<96;k++)
            {
                V radial=Quaternion.Euler(0,k*3.75f,0)*V.forward;
                float r=99+random.Next(0,17),height=random.Next(4,14);
                V basePos=radial*r-V.up*12;
                float width=random.Next(3,8);
                Part(basePos+V.up*height*.5f,new V(width,height,width),navy,false,fixtures);
                Part(basePos+V.up*height,new V(width+.4f,.28f,width+.4f),steel,false,fixtures);
                for(int j=0;j<3;j++)
                    Part(basePos+V.up*(height+.2f)+V.right*(j-1)*.85f,new V(.38f,.12f,width*.52f),k%4==1?gold:deck,k%4==1,fixtures);
                if(k%4!=0||k%24==0)continue;
                V p=radial*72;
                Part(p+V.up*1.2f,new V(2.2f,12,2.2f),navy,false,fixtures);
                Disc(p+V.up*7.24f,1.4f,steel,false,fixtures);
                Disc(p+V.up*7.36f,.76f,gold,true,fixtures);
                Beam(p+V.up*6,radial*62+V.up*7,.34f,.32f,steel,false,fixtures);
                Beam(p+V.up*2,radial*75+V.down*.84f,.28f,.24f,navy,false,fixtures);
            }
            for(int i=0;i<128;i++)
            {
                V v=Quaternion.Euler(0,i*360f/128,0)*V.forward,w=V.Cross(V.up,v);
                if(Abs(v.x)<.14f||Abs(v.z)<.14f)continue;
                V p=v*82.8f;
                Beam(p-v*.56f-w*.65f,p+w*.52f,.21f,.16f,ice,true,fixtures);
                Beam(p+v*.56f-w*.65f,p+w*.52f,.21f,.16f,ice,true,fixtures);
                Part(v*78.5f,new V(.28f,.16f,.28f),steel,false,fixtures);
            }
            for(int k=0;k<3;k++)
            {
                for(int j=-1;j<=1;j+=2)
                {
                    Part(new V(j*1.75f,1.35f,(k-1)*3.6f),new V(.15f,2.42f,.23f),steel,false,train);
                    Part(new V(j*.84f,2.76f,(k-1)*3.4f),new V(.66f,.16f,2.46f),deck,false,train);
                }
            }
            for(int k=0;k<4;k++)
            {
                V v=Dir(k);V w=Dir(k+1);
                for(int j=0;j<3;j++)
                {
                    V p=Seat(k,j);
                    for(int m=0;m<=j;m++)
                    {
                        V q=p+v*1.86f+w*(m-j*.5f)*.47f;
                        Beam(Deck(q)+V.up*.055f,Deck(q+v*.67f)+V.up*.055f,.22f,.074f,palette[j],true,fixtures);
                    }
                }
            }
        }
    }
}
