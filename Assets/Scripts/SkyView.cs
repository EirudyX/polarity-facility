using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;

namespace PolarityFacility
{
    public sealed partial class BackPlatform
    {
        sealed partial class Sky
        {
            readonly Transform[] trace=new Transform[88];
            readonly FacilityFoundryAtmosphere[] fog=new FacilityFoundryAtmosphere[2];
            readonly V[] focus=new V[2];
            readonly float[] sizes=new float[2];
            bool dual;
            float merge,controlYaw;
            int views;
            static string Who(int i)=>i==0?"A":"B";
            static string KeyOf(int i)=>i==0?"Q":"右 Shift";
            static string Pole(int p)=>p>0?"N":"S";
            static string Compass(int i)=>new[]{"北","东","南","西"}[(i+4)%4];
            void BuildGuide()
            {
                for(int i=0;i<trace.Length;i++)trace[i]=Lamp(V.zero,X(.11f,.7f,.038f),Warm);
                ResetGuide();
            }
            void ResetGuide()
            {
                int target=Max(1,Min(stage,13));
                V start=target==1?X(0,20):P[target-1];
                if(target==3||target==7||target==12)start=P[target-2];
                V end=P[target];float angle=V.SignedAngle(start-C,end-C,V.up);
                bool curved=Abs(angle)>10&&target!=13;
                V Sample(float t)
                {
                    if(target==3||target==7||target==12)
                    {
                        float join=target==7?.59f:.38f;
                        return t<join?C+V.Slerp(start-C,P[target-1]-C,t/join):V.Lerp(P[target-1],end,(t-join)/(1-join));
                    }
                    if(!curved)return V.Lerp(start,end,t);
                    return C+V.Slerp(start-C,end-C,t);
                }
                int count=Clamp(CeilToInt(D(start,end)/.8f),2,trace.Length);
                for(int i=0;i<trace.Length;i++)
                {
                    var g=trace[i];bool active=i<count&&stage<14&&Gate<0;
                    g.gameObject.SetActive(active);if(!active)continue;
                    V a=Sample(i/(float)count),z=Sample((i+.8f)/count);
                    g.gameObject.SetActive(!OnBay(a)&&!OnBay(z));
                    g.position=(a+z)*.5f+U(.046f);g.rotation=Quaternion.LookRotation(z-a);
                    g.localScale=X(.088f,(z-a).magnitude,.043f);
                }
            }
            void InitCameras()
            {
                b.cams[0]=b.GetComponent<Camera>();b.cams[1]=new GameObject("Lift B").AddComponent<Camera>();
                for(int i=0;i<2;i++)
                {
                    var cam=b.cams[i];cam.enabled=i==0;cam.orthographic=true;cam.cullingMask=-1;
                    cam.backgroundColor=new Color32(7,17,32,255);cam.clearFlags=CameraClearFlags.SolidColor;
                    cam.nearClipPlane=.1f;cam.farClipPlane=500;cam.allowHDR=true;
                    fog[i]=cam.GetComponent<FacilityFoundryAtmosphere>()??cam.gameObject.AddComponent<FacilityFoundryAtmosphere>();
                    fog[i].UseStationShader();
                }
            }
            public void Render()
            {
                if(loading)return;
                float dt=Min(Time.unscaledDeltaTime,.07f);
                if(station)
                {
                    station.StationVisual();
                    for(int i=0;i<2;i++){pos[i]=station.StationBall(i);poles[i]=station.StationPole(i);}
                }
                else
                {
                    for(int i=0;i<2;i++)
                    {
                        b.halo[i].position=b.ball[i].position-U(.37f);
                        if(b.lastPole[i]!=poles[i])
                        {
                            b.lastPole[i]=poles[i];var tint=poles[i]>0?b.red:b.blue;
                            b.ball[i].GetComponent<Renderer>().sharedMaterial=b.Mat(tint,true);
                            b.core[i].color=tint;
                            foreach(var mark in b.halo[i].GetComponentsInChildren<Renderer>())mark.sharedMaterial=b.Mat(tint,true);
                        }
                    }
                    b.Soundscape();
                }
                if(stage<14)
                {
                    int lit=FloorToInt(elapsed*8)%9;
                    for(int i=0;i<trace.Length;i++)if(trace[i].gameObject.activeSelf)
                        ColorOf(trace[i],i%9==lit?Chalk:Warm);
                }
                float gap=D(pos[0],pos[1]);
                if(Gate>=0)dual=false;else if(gap>16)dual=true;else if(gap<12)dual=false;
                float mapT=Ease(overview);
                merge=MoveTowards(merge,dual&&overview<.9f?1:0,dt*4);
                views=merge>0?2:1;
                b.cams[1].enabled=views>1;
                for(int i=0;i<views;i++)
                {
                    var cam=b.cams[i];bool split=views>1;
                    cam.rect=split?new Rect(.5f*i,0,.5f,1):new Rect(0,0,1,1);
                    V center=(pos[0]+pos[1])*.5f;
                    float desired=!split&&stage>0?Heading(stage)*Ease((17-D(center,P[stage]))/10):0;
                    if(i==0)controlYaw=proof?desired:LerpAngle(controlYaw,desired,1-Exp(-dt*6));
                    float pitch=52,yaw=controlYaw,size=Max(7.45f,gap*.55f+3.6f);
                    if(station)
                    {
                        float a=Ease(station.Travel/3.84f);
                        center=V.Lerp(X(0,1.42f),X(0,16.28f),a);
                        pitch=43+10*a;yaw=-12*(1-a);size=6.25f+1.5f*a;
                    }
                    else if(stage>0&&D(center,P[stage])<10&&!split&&ride==0)
                    {
                        float t=Ease((10-D(center,P[stage]))/5);
                        center=V.Lerp(center,P[stage]+U(stage==4||stage==10?1.48f:stage==5?.94f:.4f),t);
                        size=Lerp(size,stage==4||stage==10?7.45f:stage==8?6.28f:stage==1?6.38f:stage==5?8.86f:7.1f,t);
                        pitch=Lerp(pitch,stage==8?39:stage==1?52:stage==4?36:stage==9?38:stage==10?37:46,t);
                        yaw+=Lerp(0,stage==8?-7:stage==1?-8:stage==5?-32:-9,t);
                    }
                    if(Gate>=0&&!split)
                    {
                        float away=Ease(sync/.82f);
                        float close=Ease((sync-2.6f)/.94f);
                        float angle=rotor[Gate].eulerAngles.y;
                        float outer=radii[Gate]-8,inner=Gate==2?10:radii[Gate+1]+8;
                        V spanCenter=At((outer+inner)/2,angle);
                        V destination=V.Lerp(C,spanCenter,close);
                        center=V.Lerp(center,destination,away);
                        size=Lerp(size,Lerp(radii[Gate]+18,(outer-inner)*.65f+7,close),away);
                        pitch=Lerp(pitch,78-22*close,away);
                        yaw=0;
                    }
                    if(ride>0)
                    {
                        float far=Sin(PI*Clamp01((ride-.55f)/6.48f));
                        size=7.25f+far*54;pitch=51+far*24;
                        center=cab.position+U(.75f);
                    }
                    if(opening>0)
                    {
                        float t=1-opening/4.6f;
                        float a=Ease(t/.49f),z=Ease((t-.46f)/.54f);
                        center=V.Lerp(C+U(53*(1-a)),center,z);
                        size=Lerp(Lerp(9,130,a),size,z);pitch=Lerp(Lerp(48,79,a),pitch,z);
                    }
                    float follow=proof||sizes[i]==0||opening>0?1:1-Exp(-dt*10);
                    focus[i]=V.Lerp(focus[i],center,follow);sizes[i]=Lerp(sizes[i],size,follow);
                    float scale=Max(1,1.5f*Screen.height/Screen.width);
                    float s=Lerp(sizes[i],160,mapT)*scale;
                    V aim=V.Lerp(focus[i],C,mapT);
                    if(split)
                    {
                        float u=Ease(merge)*(1-mapT);
                        V half=aim+V.right*((i==0?-1:1)*s*cam.aspect);
                        aim=V.Lerp(half,pos[i],u);s=Lerp(s,8.6f*scale,u);
                    }
                    var q=Quaternion.Euler(Lerp(pitch,80,mapT),Lerp(yaw,0,mapT),0);
                    cam.orthographicSize=s;cam.transform.SetPositionAndRotation(aim-q*V.forward*195,q);
                    // Cut to the upper shaft at the peak of the daylight transition.
                    // The shaft is 46 m in front of the inner workshops at a tangent
                    // view. Exclude it from close-ups, preserving the full map and ride.
                    cam.nearClipPlane=stage>=8&&stage<=10?Lerp(166,.1f,Max(mapT,Ease((s-12)/12))):.1f;
                    cam.farClipPlane=ride>=5.9f?222:500;
                    fog[i].StationOrigin=aim;fog[i].enabled=ride<5.9f;
                    cam.backgroundColor=Color.Lerp(new Color(.025f,.06f,.13f),new Color(.83f,.94f,1),Ease((ride-5.4f)/1.5f));
                }
            }
            GUIStyle ink;
            void Panel(float x,float y,float w,float h,string text,int size,Color color,bool plate=true)
            {
                var r=new Rect(x,y,w,h);
                if(plate)
                {
                    GUI.color=new Color(.024f,.064f,.11f,.94f);
                    GUI.DrawTexture(r,Texture2D.whiteTexture);
                    GUI.color=color;GUI.DrawTexture(new Rect(x,y,2,h),Texture2D.whiteTexture);GUI.color=Color.white;
                }
                ink.fontSize=size;ink.normal.textColor=color;
                float width=ink.CalcSize(new GUIContent(text)).x;
                if(width>w-10)ink.fontSize=Max(11,FloorToInt(size*(w-10)/width));
                GUI.Label(r,text,ink);
            }
            Vector2 ScreenPoint(int i,V p)
            {
                V v=b.cams[i].WorldToScreenPoint(p);
                return new Vector2(v.x*1280/Screen.width,720-v.y*720/Screen.height);
            }
            void Tag(int view,V p,string text,Color color,float width=148,float shift=0,int size=16)
            {
                Vector2 a=ScreenPoint(view,p);float x=a.x-width/2,y=a.y-15+shift;
                float l=1280f*view/views,r=l+1280f/views;
                if(x<l||x+width>r||y<59||y>587)return;
                Panel(x,y,width,30,text,size,color);
            }
            string Goal()
            {
                if(station)return station.StationGoal;
                if(Gate>=0)return titles[stage]+"   /   "+(sync<3.2f?"信号已送达，桥轨自动旋转":sync<4.45f?"桥面升起，连接两岸":"锁销就位，护栏放行");
                switch(stage)
                {
                    case 0:return "下车后向上走，两球一起登上外环";
                    case 1:return "两球分站 I 和 II，切极给 01 和 02 各送一封信，随后南桥自动对接";
                    case 3:case 7:case 12:return "两球一起沿金线过桥，抵达对岸";
                    case 4:return "提前跳，摆锤过白线时落回原板   /   另一人留在板上     "+run.progress+" / 4";
                    case 5:return (shot>=2?(shot==2?"弹射中":clean?"蓄压完成，磁托回收中":"偏离环心，磁托回收中"):shot==1?"后球 "+Who(rear)+" 按 "+KeyOf(rear)+" 切极   /   预测点变青时发射":"两球异极进入左侧发射槽，后球切极将前球弹进移动环")+"     "+run.progress+" / 3";
                    case 8:return "站上两侧线圈   /   小车掉头时切换主线圈，给两端各送一封信";
                    case 9:return "沿刻度轨推拉矿车   /   S 吸 N 推，重车靠里，轻车靠外    "+run.progress+" / 3";
                    case 10:return "A 左 B 右    Q → 右 Shift → Q → 右 Shift    严格交替，顶住回力至少 4 秒";
                    case 13:return descent>0?"电梯正在下行":ride==0?"两球走进轿厢，离开门槛，停稳后上行":"上行中    /    下一站，地面";
                }
                return "抵达地面";
            }
            string Hint()
            {
                if(Gate>=0)return "接轨完成后，沿金色电缆走到对岸。";
                switch(stage)
                {
                    case 0:return "A 踩住玻璃下方踏盘，B 保持 S 在玻璃前向右滚。向左回卷可以取票。";
                    case 1:return "线圈 I 控制弧线前半，II 控制后半。先同时 N，命中后同时 S。";
                    case 4:return "白色为空摆。看到自己的颜色，摆锤经过同色短刻度时起跳。";
                    case 5:return "青点亮起时由后球切极。每次穿环点亮一座蓄压罐，磁托沿地轨送回前球。";
                    case 8:return "左 N 右 S 起步。小车在右侧掉头时左球切 S，撞到左弹簧再切回 N。";
                    case 9:return "距离乘重量相等并稳定一秒。两边可移出刻度带，松开磁力让车停稳。";
                    case 10:return "四声预拍后从 A 开始，每人每秒约 1.5 次。抢在同一拍会脱齿。";
                    default:return "按住 V 查看井心和当前目标。R 或 P 可回到最近安全点。";
                }
            }
            void Labels(int v)
            {
                if(overview>.78f)
                {
                    Tag(v,C,"井心  ↑  地面",Chalk,136);
                    for(int k=0;k<3;k++)
                    {
                        var p=At(radii[k],240+k*30);
                        Tag(v,p,ringName[k]+"环 · "+Compass(run.heading[k]),stage>locks[k]?Cool:Warm,91);
                    }
                    Tag(v,P[stage],titles[stage],Warm,138,-41);
                    return;
                }
                if(overview>.02f||opening>0)return;
                V p0=P[stage];
                if(Gate>=0)return;
                switch(stage)
                {
                    case 0:
                        if(station&&station.Travel==0){Tag(v,LastTrain.Pad,"停稳松闸",Warm,109,38);Tag(v,X(2.2f,1,.6f),"通电",Cool,78,-32);}
                        break;
                    case 1:

                        Tag(v,Slot(3)+Basis(1)*V.right*1.65f,(run.progress&8)!=0?"已送达":"N N",Warm,81);
                        Tag(v,Slot(0)+Basis(1)*V.right*1.65f,(run.progress&1)!=0?"已送达":"S S",Warm,81);
                        break;
                    case 4:
                        Tag(v,Foot(0),"A   空格起跳",b.red,145,63);
                        Tag(v,Foot(1),"B   右 Ctrl 起跳",b.blue,156,63);
                        Tag(v,Site(4,X(0,2.5f,6)),beat==0?"示范":Who(beatOwner)+"  落地",Chalk,103,-30);
                        if(clockLive&&beat>0&&!attempt&&phase>.22f&&phase<.55f)
                            Tag(v,Foot(beatOwner),"起跳",Warm,93,-84);
                        Tag(v,Site(4,X(0,-3.49f)),"提前跳  ·  白线处落地",Chalk,235,57);
                        break;
                    case 5:
                        if(shot<2)Tag(v,Muzzle,"后球  ·  切极",Warm,138,55);
                        if(shot<3)Tag(v,hoop.position,shot==1&&InWindow?"现在切极":"穿过环心",shot==1&&!InWindow?Warm:Cool,117,-77);
                        break;
                    case 8:
                        for(int i=0;i<2;i++)Tag(v,Port(8,i),i==0?"主线圈  ×3":"辅助线圈",Warm,145,49);
                        break;
                    case 9:
                        for(int i=0;i<2;i++)Tag(v,cars[i].position,Weight(i)+" 吨 × "+cart[i].ToString("0.0"),Chalk,104,-92);
                        Tag(v,Site(9,X(0,-3.4f)),settled>0?"稳住   "+settled.ToString("0.0")+" 秒":Torque>0?"左侧重":"右侧重",Warm);
                        break;
                    case 10:
                        for(int i=0;i<2;i++)Tag(v,Port(10,i),Who(i)+"   "+KeyOf(i),Paint(i),131,50);
                        Tag(v,wheel.position,(countdown>0?"预拍 "+CeilToInt(countdown*2):"下一位 "+Who(next))+"    "+RoundToInt(waterValue)+"%",Chalk,187);
                        if(failures>=3)Tag(v,Site(10,X(0,-3.9f)),slow?"G 恢复标准速度":"G 慢速练习",Warm,180);
                        break;
                    case 13:if(ride==0)Tag(v,C,"↑   地面",Warm,104,-53);break;
                }
            }
            public void Hud()
            {
                if(ink==null)ink=FacilityConsole.TextStyle(b.font,16,Chalk,FontStyle.Bold,TextAnchor.MiddleCenter);
                var old=GUI.matrix;
                GUI.matrix=Matrix4x4.Scale(new V(Screen.width/1280f,Screen.height/720f,1));
                if(loading){Panel(0,0,1280,720,"南站    /    短驳准备中",24,Warm);GUI.matrix=old;return;}
                if(ride>0&&ask==0)
                {
                    float light=Ease(Clamp01(1-Abs(ride-5.9f)/.74f));
                    if(light>0)FacilityConsole.Fill(new Rect(0,0,1280,720),new Color(.83f,.94f,1,light));
                    if(won)
                    {
                        Panel(250,506,780,78,"抵达地面     /     两人同行",32,Warm);
                        Panel(250,590,780,54,"Enter  选关        L  重乘电梯        T  重玩南站补票",19,Chalk);
                    }
                    GUI.matrix=old;return;
                }
                string mode=practice>0?"独立练习":trial?"独立试玩档":"第二关";
                Panel(20,17,332,42,mode+"     /     "+titles[stage],20,Chalk);
                Panel(906,17,354,42,"V  俯瞰     H  提示     Tab  图纸     F6  重试",15,Cool);
                for(int v=0;v<views;v++)
                {
                    Labels(v);
                    for(int i=0;i<2;i++)
                    {
                        if(Gate>=0||views==2&&i!=v)continue;
                        var xy=ScreenPoint(v,pos[i]+U(.45f));
                        var peer=ScreenPoint(v,pos[1-i]+U(.45f));
                        if(views==1&&Abs(xy.x-peer.x)<68&&Abs(xy.y-peer.y)<45)
                        {
                            float sign=xy.x==peer.x?(i==0?-1:1):Sign(xy.x-peer.x);
                            xy.x=(xy.x+peer.x)*.5f+sign*34;
                        }
                        float xLeft=v*1280f/views;
                        Panel(Clamp(xy.x-30,xLeft+4,xLeft+1280f/views-64),Clamp(xy.y-39,62,584),60,29,Who(i)+" "+Pole(poles[i]),16,Paint(i));
                    }
                }
                if(opening>0)
                {
                    Panel(322,556,636,77,"转动三圈桥轨，抵达井心，乘电梯回到地面",25,Chalk);
                    Panel(534,646,212,32,"Enter   跳过",16,Warm);
                }
                else
                {
                    string text=overview>.4f?"俯瞰    /    金线通向当前目标，三座桥接到中央电梯":Goal();
                    Panel(184,620,912,46,text,21,Chalk);
                    Panel(245,671,790,34,"A    WASD  ·  Q 切极  ·  空格跳       |       B    方向键  ·  右 Shift 切极  ·  右 Ctrl 跳",16,Cool);
                    if(help)Panel(185,568,910,39,Hint(),17,Warm);
                    if(flash>0)Panel(354,17,550,42,note,17,Warm);
                    else if(run.ticket)Panel(363,17,155,42,"半张车票   已取",16,Warm);
                }
                if(diagram)
                {
                    Panel(290,167,700,366,"",16,Cool);
                    Panel(345,201,590,51,"通天电梯      /      传动图",26,Warm,false);
                    for(int k=0;k<3;k++)Panel(330,269+53*k,620,42,ringName[k]+"环     "+(stage>=locks[k]?Compass(directions[k])+"桥   "+(stage==locks[k]?"接轨中":"已通行"):new[]{"退信局分拣两封信","钟摆冲孔，回油塔蓄压","弧轨井、长桥、水车依次传动"}[k]),18,Chalk);
                    Panel(321,445,638,50,stage>=2?"每层最后一台机组完成后，桥轨自动转向对应的桥座":"给 01 和 02 各送一封信，南桥自动接通",18,Cool,false);
                }
                if(won)
                {
                    Panel(250,262,780,96,practice>0?"练习完成":"抵达地面     /     两人同行",32,Warm);
                    Panel(250,363,780,54,practice>0?"Enter  返回进度":"Enter  选关        L  重乘电梯        T  重玩南站补票",19,Chalk);
                }
                if(ask!=0)Panel(257,320,766,82,(ask==1?"重试当前机关？":"重开新版第二关并清除此档的铜票？")+"      Y 确认    Esc 取消",22,Warm);
                GUI.matrix=old;
            }
        }
    }
}
