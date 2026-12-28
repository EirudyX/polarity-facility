using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;

namespace PolarityFacility
{
    public sealed partial class BackPlatform
    {
        int keeper=-1,experiment;
        readonly Transform[] souvenirs=new Transform[7];
        readonly float[] raised=new float[7];
        readonly Transform[] trails=new Transform[7];
        int NearbyItem()
        {
            if(pick>=0)return pick;
            for(int j=0;j<7;j++)if(ItemOpen(j)&&(Dist(pos[0],relic[j])<4.6f||Dist(pos[1],relic[j])<4.6f))return j;
            return -1;
        }
        string First(int i)=>items[i]+" · "+(i%2==0?"一红一蓝":"两球同色")+"，各压一个紫盘。";
        string Experiment()
        {
            if(experiment==0)return First(pick);
            string who=keeper==0?"A":"B",mate=keeper==0?"B":"A";
            switch(pick)
            {
                case 0:return "票已印一面。两人绕开彼此，交换紫盘，仍要一红一蓝。";
                case 1:return who+" 在原盘变红，"+mate+" 在原盘变蓝。颜色已对就跳起再落下。";
                case 2:return who+" 留在紫盘，"+mate+" 跳起，等显示「现在」时落下   "+(Cos(phase*2)<-.15f?"现在":"等待回程");
                case 3:return experiment==1?mate+" 在原盘跳一次，"+who+" 先别动。":who+" 留在原盘，切换一次颜色。";
                case 4:return who+" 留在浮筒边，"+mate+" 沿蓝线向北走到白灯处停稳";
                case 5:return experiment==1?who+" 在紫盘上跳一次，另一人别动":mate+" 也在原盘跳一次";
                default:return "不要离开紫盘。A 按 Q，B 按右 Shift，各换一次颜色。";
            }
        }
        V Gauge=>relic[4]+V.forward*3.7f;
        int originalSign;
        bool Collect()
        {
            if(experiment>0)
            {
                int other=1-keeper;
                if(Dist(pos[0],relic[pick])>6||Dist(pos[1],relic[pick])>6){StopExperiment();return false;}
                bool a=Near(keeper,Spot(pick,-1)),b=Near(other,Spot(pick,1));
                if(pick==0){a=Near(keeper,Spot(pick,1));b=Near(other,Spot(pick,-1));}
                if(pick==4)b=Near(other,Gauge);
                if(!a||!b){Cancel();return true;}
                switch(pick)
                {
                    case 0:if(!Pair)return true;break;
                    case 1:if(!Pair||pole[keeper]<0)return true;break;
                    case 2:if(press[other]&&Cos(phase*2)<-.15f)Acquire();return true;
                    case 3:
                        if(press[other])experiment=2;
                        if(experiment==2&&press[keeper]&&pole[keeper]!=originalSign)Acquire();
                        return true;
                    case 4:if(press[other])Acquire();return true;
                    case 5:
                        if(experiment==2&&press[other])Acquire();
                        else if(press[keeper]){experiment=2;Tone(392);}
                        return true;
                    case 6:if(!Pair||pole[keeper]==originalSign)return true;break;
                }
                if(press[0]||press[1])Acquire();
                return true;
            }
            for(int j=0;j<7;j++)if(ItemOpen(j))
            {
                for(int i=0;i<2;i++)if(Near(i,Spot(j,-1))&&Near(1-i,Spot(j,1)))
                {
                    if(pick!=j)Cancel();pick=j;
                    if(press[0]||press[1])
                    {
                        Cancel();
                        if(Pair!=(j%2==0))Tell(First(j));
                        else{keeper=i;originalSign=pole[i];experiment=1;notice=0;Tone(659);}
                    }
                    return true;
                }
            }
            if(pick>=0)StopExperiment();return false;
        }
        void StopExperiment(){Cancel();experiment=0;keeper=pick=-1;}
        void Acquire()
        {
            StartCoroutine(Bank(pick));s.items|=1<<pick;Tell("已收进旧时刻表 · "+items[pick]+"    按住 Tab 查看");Tone(988,.58f);
            StopExperiment();Save();Refresh();
        }
        void MakeRelic(int i)
        {
            foreach(var p in plungers)if(p.small&&(p.point==Spot(i,-1)||p.point==Spot(i,1)||i==4&&p.point==Gauge))p.needed=true;
            if(souvenirs[i])return;
            var root=souvenirs[i]=Group(items[i],Deck(relic[i])+V.up*.84f);
            trails[i]=Group("Ticket leads",V.zero);
            root.SetParent(markers,true);
            if(i==1||i==4)
            {
                for(int k=0;k<3;k++)Disc(V.up*k*.15f,.44f-k*.075f,k==1?brass:steel,false,root);
                Disc(V.up*.48f,.16f,gold,true,root);
            }
            else if(i==2)
            {
                for(int k=-1;k<=1;k++)Part(new V(k*.29f,0,0),new V(.2f,.14f,1-k*.19f),brass,false,root);
            }
            else
            {
                Part(V.zero,new V(1.16f,.1f,.76f),tile,false,root);
                Part(V.up*.056f,new V(1.14f,.03f,.19f),brass,false,root);
                Disc(new V(.27f,.084f,0),.11f,red,true,root);
                Part(V.down*.061f,new V(1.12f,.03f,.18f),brass,false,root);
                for(int side=-1;side<=1;side+=2)
                    Disc(new V(side*.28f,-.108f,0),.123f,side<0?ice:red,true,root);
            }
            for(int k=0;k<(i==4?3:2);k++)
            {
                V p=k==2?Gauge:Spot(i,k*2-1);
                var g=Group("Ticket key",Deck(p));g.up=DeckNormal(p);
                Disc(V.zero,1.32f,voidColor,false,g);
                var light=Disc(V.up*.075f,1.19f,k==2?white:purple,true,g).GetComponent<Renderer>();
                Disc(V.up*.105f,.85f,deck,false,g);
                Disc(V.up*.14f,.31f,gold,true,g);
                Register(g,p,k==2?white:purple,light,true,false);
                for(int n=0;n<5;n++)
                {
                    V at=V.Lerp(p,relic[i],.45f+n*.1f);
                    Disc(Deck(at)+V.up*.047f,.069f,k==2?ice:purple,true,trails[i]);
                }
            }
        }
        System.Collections.IEnumerator Bank(int id)
        {
            Transform g=souvenirs[id],lead=trails[id];
            V from=g.position;Quaternion startRotation=g.rotation;float startScale=g.localScale.x;
            var sparks=new Transform[12];
            for(int k=0;k<sparks.Length;k++)sparks[k]=Part(from,V.one*.09f,k%2==0?gold:ice,true);
            for(float t=0;t<1;t+=Time.deltaTime/1.26f)
            {
                float u=SmoothStep(0,1,t);
                g.position=from+V.up*(u*2.2f);
                g.rotation=Quaternion.Slerp(startRotation,Quaternion.Euler(44,0,0),u)*Quaternion.AngleAxis(360*u,V.up);
                g.localScale=V.one*(startScale+.46f*Sin(PI*u))*(1-SmoothStep(0,1,(t-.6f)*2.5f));
                for(int k=0;k<sparks.Length;k++)
                {
                    V d=Quaternion.Euler(0,k*30+u*95,0)*V.forward;
                    sparks[k].position=g.position+d*(.35f+u*1.4f)-V.up*Sin(t*PI)*.62f;
                    sparks[k].localScale=V.one*(.135f*Sin(t*PI));
                }
                lead.position=V.down*u*.55f;
                yield return null;
            }
            foreach(var star in sparks)Destroy(star.gameObject);
            Destroy(g.gameObject);Destroy(lead.gameObject);
        }
        void FloatRelics()
        {
            for(int i=0;i<7;i++)if(ItemOpen(i)&&souvenirs[i])
            {
                var g=souvenirs[i];
                raised[i]=MoveTowards(raised[i],pick==i&&experiment>0?1:0,Time.deltaTime*1.6f);
                float u=SmoothStep(0,1,raised[i]);
                g.position=Deck(relic[i])+V.up*(1.21f+.09f*Sin(phase*2+i)+u*.64f);
                g.rotation=Quaternion.Euler(22+u*180,18*Sin(phase+i),0);
                g.localScale=V.one*(1+.29f*u);
            }
        }
    }
}
