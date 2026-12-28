using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;

namespace PolarityFacility
{
    public sealed partial class BackPlatform
    {
        Transform carriage,sideGate,entranceFrame;
        readonly Renderer[] brakeLamp=new Renderer[2];
        Renderer magnetFace;
        int hits,firstHolder=-1;
        float impulseTime,slider,sliderRate;
        V LineCenter=>site[0]+V.back*3;
        V Brake(int side)=>LineCenter+V.right*(side==0?-2.55f:2.55f);
        void BuildEntrance()
        {
            entranceFrame=Group("01    Signal interlock",site[0]);
            sideGate=Group("Retractable perimeter",site[0]);
            for(int i=0;i<2;i++)
            {
                int sign=i*2-1;
                V at=new V(sign*8.82f,0,0);
                Guard(at+V.back*8.6f,at+V.forward*8.6f,sideGate);
                Block(sideGate,at+V.up*.79f,new V(.22f,1.45f,17.5f));
                V p=new V(sign*2.55f,.35f,-3);
                Pad(Brake(i),gold,entranceFrame);
                brakeLamp[i]=Part(p+V.forward*1.57f,new V(1.86f,.09f,.18f),gold,true,entranceFrame).GetComponent<Renderer>();
                for(int k=0;k<2;k++)
                {
                    V tip=new V(sign*(.47f+k*.54f),.35f,-3);
                    for(int z=-1;z<=1;z+=2)
                        Beam(tip,tip+new V(-sign*.25f,0,z*.29f),.09f,.035f,ochre,false,entranceFrame);
                }
                V post=new V(sign*4.25f,1.02f,2.4f);
                Casing(post,new V(.63f,1.48f,2.06f),entranceFrame);
                Part(post+V.up*.84f,new V(.48f,.1f,1.72f),ice,true,entranceFrame);
                Stripes(new V(sign*3.27f,.4f,1.12f),4,entranceFrame);
            }
            Guard(new V(-3.6f,0,8.65f),new V(3.6f,0,8.65f),sideGate);
            Block(sideGate,new V(0,.79f,8.65f),new V(7.2f,1.48f,.23f));
            Part(new V(0,.34f,-3),new V(.075f,.04f,1.55f),navy,false,entranceFrame);
            Part(new V(0,.65f,2.4f),new V(8.5f,.63f,1.93f),navy,false,entranceFrame);
            Block(entranceFrame,new V(0,1,2.4f),new V(9.12f,1.75f,2.08f));
            for(int d=-1;d<=1;d+=2)
            {
                Part(new V(0,1,2.4f+d*.6f),new V(8.25f,.15f,.14f),steel,false,entranceFrame);
                Part(new V(0,1.42f,2.4f+d*.85f),new V(8,.95f,.064f),glass,false,entranceFrame);
                Part(new V(0,1.93f,2.4f+d*.85f),new V(8,.076f,.08f),ice,true,entranceFrame);
            }
            carriage=Group("Magnetic shuttle",V.zero);carriage.SetParent(entranceFrame,false);
            Casing(V.zero,new V(1.42f,.58f,1.34f),carriage);
            magnetFace=Part(V.up*.447f,new V(1.25f,.1f,1.13f),blue,true,carriage).GetComponent<Renderer>();
            Part(new V(0,.53f,0),new V(.78f,.04f,.13f),white,true,carriage);
            foreach(var t in new[]{sideGate,entranceFrame})t.gameObject.SetActive(!Done(0));
            DrawEntrance();
        }
        void DrawEntrance()
        {
            if(Done(0)){sideGate.gameObject.SetActive(false);entranceFrame.gameObject.SetActive(false);return;}
            float retract=moving==0?Progress:0;
            sideGate.position=site[0]+V.down*retract*1.75f;
            entranceFrame.position=site[0]+V.down*retract*2.44f;
            carriage.localPosition=new V(slider,1.37f,2.4f);
            magnetFace.sharedMaterial=Mat(s.introLock==2?red:blue,true);
            for(int i=0;i<2;i++)brakeLamp[i].sharedMaterial=Mat(s.introLock>0||(hits&(1<<i))!=0?ice:gold,true);
        }
        void Released(V axis)
        {
            if(Done(0)||s.introLock!=0)return;
            hits=0;
            if(Dist((pos[0]+pos[1])*.5f,LineCenter)<1.05f&&Abs(axis.x)>.8f)
                impulseTime=1.05f;
            else Tell("在两只橙盘之间横向吸合，让两球分别弹向左右");
        }
        void EntranceStep(float dt)
        {
            if(s.introLock==0)
            {
                if(impulseTime<=0)return;
                impulseTime-=dt;
                for(int i=0;i<2;i++)for(int k=0;k<2;k++)
                    if(grounded[i]&&Dist(pos[i],Brake(k))<1.02f)hits|=1<<k;
                if(hits==3){s.introLock=1;Tone(784);Save();notice=0;}
                else if(impulseTime<=0){hits=0;Tell("两个锁要一起弹开。对准中央白线，松开方向键再换极");}
                return;
            }
            int pass=s.introLock-1;
            int hold=Rest(0,Brake(pass))?0:Rest(1,Brake(pass))?1:-1;
            if(hold<0||hold==firstHolder){sliderRate=0;return;}
            int mover=1-hold;
            V d=pos[mover]-(site[0]+new V(slider,0,2.4f));
            float force=0;
            if(d.sqrMagnitude<36&&d.z<0)
                force=MagnetRules.PairForce(pole[mover]==(pass==0?-1:1),d.magnitude)*d.normalized.x*6.5f;
            sliderRate=Clamp(sliderRate+(force-3*sliderRate)*dt,-3.7f,3.7f);
            slider=Clamp(slider+sliderRate*dt,-3.13f,3.13f);
            if((pass==0?slider:-slider)<2.08f)return;
            sliderRate=0;Tone(988);notice=0;
            if(pass==0){s.introLock=2;firstHolder=hold;s.first=hold;Save();}
            else Motion(0,1.55f);
        }
        string EntranceHint()
        {
            if(s.introLock==0)
            {
                if(impulseTime>0)return "两端接收中";
                if(coupled)return "吸合成功    /    松开方向键，一人切极，把两球弹向两端";
                return Pair?"在两只橙盘之间相向滚动，沿铜线横向吸合":"一人按 Q 或右 Shift 切成异极，在铜线中央靠拢";
            }
            if(s.introLock==1)return "一球停在左盘，另一球用红色 N 靠近玻璃窗，把蓝梭引向右端";
            return (firstHolder==0?"B":"A")+" 留在右盘，"+(firstHolder==0?"A":"B")+" 用蓝色 S 沿玻璃窗把红梭引回左端";
        }
    }
}
