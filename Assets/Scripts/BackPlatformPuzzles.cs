using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using V = UnityEngine.Vector3;

namespace PolarityFacility
{
    public sealed partial class BackPlatform
    {
        // Each position is a world-space contact, independent of player identity.
        readonly struct Task
        {
            public readonly V a,b;
            public readonly string left,right,clue;
            public readonly int sign, beat;
            public Task(int x,int z,int u,int w,string l,string r,string c,int polarity=1,int timing=0)
            {a=new V(x,0,z);b=new V(u,0,w);left=l;right=r;clue=c;sign=polarity;beat=timing;}
        }
        static readonly Task[][] tasks={
            new Task[0],
            new[]{new Task(-5,-3,4,-3,"左地秤","右吊斗","红球上左盘，蓝球进右边的吊斗。左球管升降，斗里的人管横移。"),
                new Task(-3,0,5,4,"锁销盘","斗内锁","蓝球留在吊斗，红球从地秤往右上滚到锁销盘，扣紧吊斗。"),
                new Task(-4,2,5,4,"左上盘","斗内锁","吊斗里的球换成红色。另一球换蓝，向上滚到左上盘。",-1),
                new Task(-3,4,4,-4,"左上盘","右下盘","一红一蓝，分别压住左上盘和右下盘，放下配重。",0)},
            new[]{new Task(-6,0,6,0,"左盘","右盘","左红右蓝。压住两盘，等左侧亮区，左球敲钟。",1,-1),
                new Task(-6,0,6,0,"左盘","右盘","留在原盘，换成左蓝右红，右球准备敲钟。",-1,1),
                new Task(-5,-3,2,1,"左下盘","中间盘","红球去左下盘，蓝球去中间盘。红球准备在正中接摆锤。",1,2),
                new Task(-5,-3,4,5,"左下盘","右上盘","红球留在左下盘，蓝球去右上盘，左球准备再敲一次。",1,-1),
                new Task(-4,4,5,-3,"左上盘","右下盘","蓝球上左上盘，红球上右下盘，停住摆锤。",-1)},
            new[]{new Task(-3,-4,4,3,"左轨起点","弹簧旁","红球压邮筒下方的左轨起点，蓝球压右上盘，把黄筒送上弹簧。"),
                new Task(1,-4,5,0,"右轨起点","弹簧下","蓝球压右轨起点，红球压弹簧下方的盘，把黄筒送回来。",-1)},
            new[]{new Task(-4,-3,4,-3,"左闸","右闸","一红一蓝，分别上左右两个黄盘。两边的闸门要一起抬。",0),
                new Task(-4,2,4,2,"左泵","右泵","换成同色，滚到水轮两侧的上方圆盘，准备轮流压泵。",2),
                new Task(-4,-3,4,-3,"刹车","插销","一红一蓝回到下方。左盘控制刹车，右盘负责插销。",0)},
            new[]{new Task(-4,-4,4,-4,"左车台","右车台","一红一蓝站在轨道下方的两只黄盘上。一人开车，一人扳道。",0)},
            new[]{new Task(-3,-4,3,-4,"左保险","右保险","蓝球压左盘，红球压右盘，先拔出两端的保险销。",-1),
                new Task(-3,0,3,0,"左配重","右配重","两球都变红，滚到横梁下方的两只盘上。移动左右两块配重。",2),
                new Task(-3,0,3,0,"双配重","单配重","保持左红，右球换蓝。左侧增加一块配重，重新调平。",1),
                new Task(-4,-4,4,-4,"左锁","右锁","一红一蓝，回下方左右两盘，同时锁住横梁。",0)},
            new[]{new Task(-3,-3,3,-3,"左下盘","右下盘","一红一蓝，分别站在站台下方的两个黄盘上，拉开两侧锁扣。",0),
                new Task(-6,0,6,0,"左轴","右轴","沿两侧向上滚到转轴上的黄盘。一红一蓝，翻到 02 面。",0)},
            new[]{new Task(-4,0,4,0,"车左盘","车右盘","一红一蓝，分别压住车身左右的黄盘，让列车开往南侧中环。",0),
                new Task(-4,0,4,0,"左入口","右入口","一红一蓝，各站列车旁一侧的黄盘，升起检修轨。",0),
                new Task(-4,0,4,0,"送纸","打孔","左边蓝球压两次。右边先变蓝，再换红打孔。",-1),
                new Task(-3,-3,3,-3,"左车门","右车门","一红一蓝，分别滚到车尾两侧的黄盘上车。",0)}
        };
        V Center(int j)=>j==8?(s.step[8]==1?MidStop:s.step[8]>=2?site[0]:V.zero):site[j];
        Task Current(int j)=>tasks[j][s.step[j]];
        float Swing=>Sin(phase*2);
        bool Beat(int n)=>n==0||(n==2?Abs(Swing)<.45f:Swing*n>.56f);
        bool Near(int i,V p)=>Rest(i,p);
        V Seat(int d,int k)=>Dir(d)*(d==2?67.5f:69)+Dir(d+1)*(k-1)*4;
        int Locate(V p)
        {
            if(!Done(0))return 0;
            if(Dist(p,Center(8))<10&&Open(8))return 8;
            for(int j=1;j<=6;j++)if(Dist(site[j],p)<10)return j;
            return Dist(site[0],p)<11?7:-1;
        }
        void Interact()
        {
            int old=zone;
            zone=Locate(pos[0]);if(zone<0||Done(zone))zone=Locate(pos[1]);
            // Measure departure from the actual plate center, not from an edge
            // where the ball first triggered. Sliding across a plate is not re-entry.
            if(turnLatched&&(Dist(pos[0],parkedCenters[0])>1.12f||Dist(pos[1],parkedCenters[1])>1.12f))
            {turnLatched=false;notice=0;}
            for(int i=0;i<2;i++)
            {
                int found=-1;
                if(Done(0))for(int d=0;d<4;d++)for(int k=0;k<3;k++)
                {
                    V center=Seat(d,k);
                    if(!Near(i,center))continue;
                    found=k;
                    if(!turnLatched)parkedCenters[i]=center;
                }
                if(found!=seat[i])
                {
                    Cancel();
                    if(found>=0&&!turnLatched)notice=0;
                }
                seat[i]=found;
            }
            if(seat[0]>=0||seat[1]>=0)zone=9;
            if(old!=zone){hint=0;Cancel();}
            if(Collect())return;
            if(zone==0)return;
            if(zone==9){ReadConsole();return;}
            if(zone>=0&&!Done(zone)&&Open(zone))
            {

                if(zone==3){Post();return;}
                if(zone==8&&s.step[8]==2){Punch();return;}
                Task t=Current(zone);V c=Center(zone);
                for(int i=0;i<2;i++)
                {
                    int slot=Near(i,c+t.a)?0:Near(i,c+t.b)?1:-1;
                    ready[i]=slot;
                }
                if(ready[0]>=0&&ready[1]>=0&&ready[0]!=ready[1]&&(press[0]||press[1]))
                {
                    int a=ready[0]==0?0:1;
                    Cancel();
                    if(t.sign==2?Pair:(!Pair||t.sign!=0&&pole[a]!=t.sign))
                    {if(!press[0]&&!press[1])return;Tell(t.sign==2?"两球留在盘上，一人换色，变成同色":t.sign==0?"两球留在黄盘上，换成一红一蓝。":"看盘旁的红蓝文字。A 按 Q，B 按右 Shift 换色。");return;}
                    if((zone==1&&(s.step[1]==0||s.step[1]==2))||(zone==2&&t.beat!=0)||(zone>=4&&zone<=6)){Engage(zone,a);return;}
                    if(!Beat(t.beat)){Tell("两球都压住了。保持原位，等下一次摆到目标位置。");return;}
                    if(zone==8)
                    {
                        if(s.step[8]==0)BeginTrainRide(a);
                        else if(s.step[8]==1)BeginRelay(1-a);
                        else BeginBoarding(a);
                        return;
                    }
                    if(zone==7&&s.step[7]==1){BeginFlip();return;}
                    Motion(zone,1.25f);
                }
                return;
            }

        }
        // The lower detent chooses a tangent. The upper coil sets curvature.
        void Post()
        {
            if(mailTime>0)return;
            int bottom=-1,top=-1;
            for(int i=0;i<2;i++)
            {
                if(Near(i,site[3]+tasks[3][0].a)||Near(i,site[3]+tasks[3][1].a))bottom=i;
                if(Near(i,site[3]+tasks[3][0].b)||Near(i,site[3]+tasks[3][1].b))top=i;
            }
            if(bottom<0||top<0){Cancel();return;}
            int tangent=Near(bottom,site[3]+tasks[3][0].a)?0:1;
            int field=Near(top,site[3]+tasks[3][0].b)?0:1;
            if(ready[bottom]>=0&&ready[bottom]!=tangent||ready[top]>=0&&ready[top]!=field)Cancel();
            ready[bottom]=tangent;ready[top]=field;
            if(!press[0]&&!press[1])return;
            if(ready[bottom]<0||ready[top]<0)return;
            Cancel();int step=s.step[3];
            mailMiss=tangent!=step||field!=step||pole[bottom]!=Current(3).sign||!Pair;
            if(mailMiss)
            {
                mailTime=1.6f;
                Tell(tangent!=step?(step==0?"踩错了。红球去左轨起点，蓝球去弹簧旁":"踩错了。蓝球去右轨起点，红球去弹簧下"):"看盘边的红蓝标记，换成对应颜色再试");
            }
            else Engage(3,bottom);
        }
        int paper,needle;
        int OnPunchPad(bool left)
        {
            Task t=tasks[8][2];
            V p=site[0]+(left?t.a:t.b);
            return Near(0,p)?0:Near(1,p)?1:-1;
        }
        void Punch()
        {
            int feed=OnPunchPad(true),punch=OnPunchPad(false);
            Cancel();
            if(feed>=0&&press[feed])
            {
                notice=0;
                if(pole[feed]>0)Tell("送纸盘需要蓝球。"+Player(feed)+" 原地换成负极。");
                else if(paper<2){paper++;Tone(320+paper*100);}
            }
            bool aligned=feed>=0&&pole[feed]<0&&paper==2;
            if(aligned)ready[feed]=0;
            if(punch<0)return;
            if(press[punch]&&pole[punch]<0)
            {
                notice=0;needle=1;Tone(550);
            }
            if(needle==1&&pole[punch]<0)ready[punch]=1;
            if(!press[punch]||pole[punch]<0)return;
            if(!aligned||needle==0||punch==feed)
            {
                Tell(needle==0?"右盘先换成蓝球，把针移到下排。":paper<2?"双窗未对齐。左盘用蓝球送纸两次。":"左侧蓝球要压住送纸盘，右侧再用红球打孔。");
                return;
            }
            // Keep both detents in place until the punch stroke has finished.
            Cancel();map=book=false;Motion(8,1.4f);
        }
        readonly Stack<State> undo=new Stack<State>();
        string Route()
        {
            if(!Done(0))return "候车厅双人试桥";
            for(int j=4;j<=8;j++)if(!Done(j)&&Open(j))
                return j<=6?bridgeName[j-4]+"已对齐，前往"+names[j]:j==7?"回南站翻面":"到井心接车";
            var q=new Queue<(int[] r,string first,int turns)>();var seen=new HashSet<int>();
            q.Enqueue((s.ring,"",0));
            while(q.Count>0)
            {
                var (r,first,turns)=q.Dequeue();
                if(!seen.Add(16*r[0]+4*r[1]+r[2]))continue;
                for(int j=4;j<=8;j++)if(!Done(j)&&Aligned(j,r))
                    return names[j]+"还需转"+turns+"次，"+(turns>1?"先":"")+first;
                for(int a=0;a<3;a++)for(int b=0;b<3;b++)if(a!=b&&Done(a+1)&&Done(b+1))
                {
                    int[] n=Turned(r,a,b);
                    q.Enqueue((n,first==""?"正极压"+ringName[a]+"环盘，负极压"+ringName[b]+"环盘":first,turns+1));
                }
            }
            return Guidance();
        }
    }
}
