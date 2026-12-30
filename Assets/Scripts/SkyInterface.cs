using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;

namespace PolarityFacility
{
    public sealed partial class BackPlatform
    {
        sealed partial class Sky
        {
            static readonly Color Paper=new Color32(245,236,209,255);
            static readonly Color Backing=new Color32(10,23,32,234);
            static readonly Color Muted=new Color32(181,207,210,255);
            static readonly Color Stroke=new Color32(156,179,175,101);
            static void Fill(float x,float y,float w,float h,Color c)=>FacilityConsole.Fill(new Rect(x,y,w,h),c);
            void Text(float x,float y,float w,float h,string s,int pixels,Color color,TextAnchor anchor=TextAnchor.MiddleLeft)
            {
                ink.alignment=anchor;
                Panel(x,y,w,h,s,pixels,color,false);
                ink.alignment=TextAnchor.MiddleCenter;
            }
            void Nameplate(float x,float y,float w,float h,Color edge)
            {
                Fill(x+2,y+3,w,h,new Color(0,0,0,.22f));
                Fill(x,y,w,h,Backing);
                Fill(x,y,3,h,edge);
                Fill(x+4,y,w-4,1,Stroke);
                Fill(x+4,y+h-1,w-4,1,Stroke);
                Fill(x+w-1,y,1,h,Stroke);
            }
            void ChapterTitle()
            {
                float t=IntroLength-opening;
                float a=Ease(t/.72f)*Ease((opening-.48f)/.8f);
                var previous=GUI.color;
                GUI.color=new Color(1,1,1,a);
                float x=61-32*(1-a);
                Fill(0,0,1280,33*a,Backing);
                Fill(0,720-33*a,1280,33*a,Backing);
                for(int i=0;i<48;i++)
                    Fill(0,394+i*6.8f,1280,7,new Color(.015f,.04f,.067f,Ease(i/32f)*.83f));
                Fill(x,492,44,3,Warm);
                Text(x+56,474,326,38,"极 性 失 控     /     第 二 关",16,Warm);
                Text(x,501,520,84,"通 天 电 梯",53,Paper);
                Text(x+2,587,646,39,"接通三座桥，和同伴一起回到地面。",20,Chalk);
                Text(1036,637,187,34,"Enter    跳过",15,Paper,TextAnchor.MiddleRight);
                GUI.color=previous;
            }
            void Header()
            {
                string mode=practice>0?"独立练习":trial?"独立试玩档":"通天电梯";
                Nameplate(24,21,231,64,Warm);
                Text(31,23,60,55,"02",27,Warm,TextAnchor.MiddleCenter);
                Fill(97,34,1,37,Stroke);
                Text(110,26,139,19,mode,13,Muted);
                Text(109,43,139,33,titles[stage],21,Paper);
                for(int k=0;k<3;k++)
                {
                    float w=stage>locks[k]?1:Gate==k?Clamp01(sync/SyncTime):0;
                    Fill(24+k*78,87,75,3,new Color(0,0,0,.54f));
                    if(w>0)Fill(24+k*78,87,75*w,3,Cool);
                }
                if(run.ticket)Panel(24,96,123,26,"半张车票",14,Warm);
                if(Gate>=0)return;
                Nameplate(932,21,324,36,Muted);
                Text(937,21,314,36,"V  俯瞰     H  提示     Tab  图纸     F6  重试",15,Chalk,TextAnchor.MiddleCenter);
            }
            void Dispatch()
            {
                if(views==2&&overview<.7f)Fill(639,0,2,720,Backing);
                Header();
                if(opening==0&&overview>.78f&&views==1){MapKey();return;}
                if(overview>.1f)return;
                if(flash>0&&Gate<0&&ask==0&&!diagram)
                {
                    var prev=GUI.color;
                    GUI.color=new Color(1,1,1,Ease(flash/.26f));
                    Panel(347,23,556,36,note,16,Warm);
                    GUI.color=prev;
                }
                bool controls=(station&&station.Travel==0||help)&&Gate<0;
                float y=controls?606:643;
                if(help)Panel(194,y-42,892,35,Hint(),17,Warm);
                string msg=Goal();
                ink.fontSize=19;
                float width=Clamp(ink.CalcSize(new GUIContent(msg)).x+77,310,948);
                float x=640-width*.5f;
                Nameplate(x,y,width,48,Gate>=0?Cool:Warm);
                for(int j=0;j<3;j++)
                    Fill(x+17+j*6,y+19-j*2,3,11+4*j,j+1<=stage/4+1?Warm:Stroke);
                Panel(x+40,y,width-51,48,msg,19,Paper,false);
                if(controls)
                    Panel(257,661,766,33,"A    WASD   ·   Q 切极   ·   空格跳          |          B    方向键   ·   右 Shift 切极   ·   右 Ctrl 跳",16,Muted);
            }
            void MapKey()
            {
                Nameplate(31,212,197,301,Cool);
                Text(52,229,148,24,"桥轨     "+(stage>11?3:stage>6?2:stage>2?1:0)+" / 3",14,Muted);
                for(int k=0;k<3;k++)
                {
                    float y=270+k*73;
                    bool done=stage>locks[k];
                    Fill(51,y-9,154,1,Stroke);
                    Text(50,y,76,28,ringName[k]+"环",19,Paper);
                    Text(112,y,94,28,Compass(directions[k])+"桥",18,done?Cool:Muted,TextAnchor.MiddleRight);
                    Text(50,y+28,151,26,done?"已接通":Gate==k?"正在对接":"等待供电",15,done?Cool:Warm);
                }
                if(stage<14)
                {
                    var mark=ScreenPoint(0,P[stage]);
                    float y=Clamp(mark.y,103,651);
                    Fill(mark.x-5,mark.y-5,10,10,Warm);
                    Fill(mark.x+5,mark.y,1014-mark.x,1,new Color(1,.77f,.27f,.77f));
                    Fill(1019,Min(y,mark.y),1,Abs(y-mark.y)+1,Warm);
                    Fill(1019,y,26,1,Warm);
                    var a=ScreenPoint(0,pos[0]);var z=ScreenPoint(0,pos[1]);
                    if((a-z).sqrMagnitude<210){a.x-=7;z.x+=7;}
                    Fill(a.x-6,a.y-6,12,12,Backing);Fill(a.x-4,a.y-4,8,8,b.red);
                    Fill(z.x-6,z.y-6,12,12,Backing);Fill(z.x-4,z.y-4,8,8,b.blue);
                    Nameplate(1045,y-34,205,68,Warm);
                    Text(1062,y-29,146,25,"当前目标",14,Warm);
                    Text(1062,y-7,164,35,titles[stage],21,Paper);
                }
                Panel(420,670,440,36,"沿金色电缆前进     /     松开 V 返回",17,Paper);
            }
            Rect Badge(int v,int i)
            {
                var xy=ScreenPoint(v,pos[i]+U(.52f));
                var peer=ScreenPoint(v,pos[1-i]+U(.52f));
                if(views==1&&Abs(xy.x-peer.x)<56&&Abs(xy.y-peer.y)<45)
                {
                    float sign=xy.x==peer.x?(i==0?-1:1):Sign(xy.x-peer.x);
                    xy.x=(xy.x+peer.x)*.5f+sign*29;
                }
                float xLeft=v*1280f/views;
                float x=Clamp(xy.x-25,xLeft+4,xLeft+1280f/views-54),y=Clamp(xy.y-37,65,580);
                return new Rect(x,y,50,25);
            }
            void BallMark(int v,int i)
            {
                var box=Badge(v,i);
                float x=box.x,y=box.y;
                Color actor=i==0?new Color32(255,111,99,255):new Color32(103,193,255,255);
                Color magnetic=poles[i]>0?new Color32(255,103,90,255):new Color32(107,196,255,255);
                Fill(x,y,50,24,Backing);
                Fill(x,y+23,23,2,actor);
                Fill(x+23,y+4,1,16,Stroke);
                Text(x,y-1,24,25,Who(i),15,Paper,TextAnchor.MiddleCenter);
                Text(x+24,y-1,26,25,Pole(poles[i]),15,magnetic,TextAnchor.MiddleCenter);
            }
            void SurfaceTitle()
            {
                for(int i=0;i<41;i++)Fill(0,483+i*6,1280,6.5f,new Color(.02f,.05f,.08f,.87f*Ease(i/33f)));
                Fill(66,563,32,3,Warm);
                Text(107,550,259,27,"通 天 电 梯    /    终 站",15,Paper);
                Text(63,577,460,61,"两人同行，抵达地面",33,Paper);
                Text(65,641,735,35,"3   进入第三关          Enter   选关          L   重乘电梯          T   重玩南站补票",16,Chalk);
            }
        }
    }
}
