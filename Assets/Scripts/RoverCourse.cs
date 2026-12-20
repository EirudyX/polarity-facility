using UnityEngine;
using System;

namespace PolarityFacility
{
    internal sealed class RoverCourse
    {
        internal const float Scale=.8f,Width=2.08f,Nose=2.744f,Limit=6.82f,Radius=22f,Arc=Radius*Mathf.PI*.5f;
        internal const float Rift=1218,WellStart=1374,WellEnd=1430,Finish=2058;
        internal static readonly float[] Corners={240,752,1600};
        internal static readonly int[] Sides={-1,1,1};
        internal static readonly float[] Saves={0,166,282,550,670,814,1000,1294,1440,1510,1724,1910};
        internal static readonly float[] Sockets={-1.64f,0,1.72f};
        internal enum Kind { Gate, Barrier, Console, Post, Falling, Wreck, Rift, Cell, Repair, Warp }
        internal class Item
        {
            internal readonly float s,lo,hi,red,blue;
            internal readonly Kind kind;
            internal readonly int need;
            internal int hit;
            internal float window,age,gap=100;
            internal bool gone,passed,saved,earned;
            internal float approach,narrow;
            internal bool Door=>kind==Kind.Gate;
            internal bool Supply=>kind>=Kind.Cell;
            internal float Mid=>(lo+hi)*.5f;
            internal float Face=>s-(Door?1.72f:Half+.41f);
            internal float Height=>Door?3:kind==Kind.Rift?1.6f:2.6f;
            internal bool Aligned(int i,float x)=>Door?
                (need&(1<<i))!=0 && Mathf.Abs(x-(i==0?red:blue))<=.72f:
                Mathf.Abs(x-Mid)<=1.12f;
            internal float Half=>kind==Kind.Rift?3.5f:kind==Kind.Wreck?2.5f:1;
            internal Item(float at,Kind type,float low,float high){s=at;kind=type;lo=low;hi=high;}
            internal Item(float at,float a,float b):this(at,Kind.Gate,-9,9){
                red=a;blue=b;need=(a!=0?1:0)|(b!=0?2:0);
            }
            internal void Reset(bool restore){
                if(!restore)saved=earned=false;approach=narrow=0;
                gone=saved;passed=false;hit=gone?need:0;window=0;age=5;gap=100;
            }
        }
        internal readonly Item[] Items={
            new(72,Kind.Barrier,-3,9),new(134,Kind.Post,-9,-3),new(162,Kind.Cell,-1,1),
            new(378,-3.8f,0),new(418,Kind.Console,3,9),new(458,4.2f,0),
            new(498,Kind.Post,-3,9),new(538,-1.7f,0),new(566,Kind.Repair,-7,-5),
            new(622,0,3.2f),new(658,Kind.Cell,-1,1),new(814,Kind.Cell,-1,1),
            new(904,-4.7f,2.9f),new(984,Kind.Falling,-9,3),new(1020,Kind.Repair,5,7),
            new(1094,0,-4.5f),new(1130,Kind.Wreck,3,9),new(1174,0,1.8f),
            new(1218,Kind.Rift,-9,3),new(1254,0,5.2f),new(1290,Kind.Cell,-1,1),
            new(1460,Kind.Repair,-1,1),new(1496,Kind.Post,-9,-3),new(1716,4.8f,0),
            new(1740,Kind.Warp,-9,9),new(1770,Kind.Console,-9,3),new(1820,Kind.Wreck,-3,9),
            new(1870,Kind.Post,-3,3),new(2010,3.6f,-4.1f)
        };
        internal struct Command { internal Vector2 move; internal int aim;internal bool flip,fire,boost; }
        internal sealed class Pilot
        {
            internal int sign,slot=-1;
            internal float z,x,dwell,leave,aim,cd,trace,shotS,shotY,impact,aimTime;
            internal int lastAim;
            internal bool struck;
            internal bool armed=true;
            internal void Init(int i){
                sign=i==0?1:-1;slot=-1;z=-.832f;aim=-1.1f*sign;
                lastAim=0;aimTime=x=dwell=leave=cd=trace=0;armed=true;
            }
            internal int Drive(Command c,float dt)
            {

                trace=Mathf.Max(0,trace-dt);cd=Mathf.Max(0,cd-dt);
                if(slot!=2 && c.flip){sign=-sign;}
                if(slot!=2 || c.aim==0){lastAim=0;aimTime=0;}
                if(slot>=0){
                    if(slot==2 && c.aim!=0){
                        bool tap=c.aim!=lastAim;
                        if(tap)aimTime=0;
                        float travel=tap?.32f:dt*(aimTime<.15f?4:10);
                        aim=Mathf.Clamp(aim+c.aim*travel,-7.7f,7.7f);
                        lastAim=c.aim;aimTime+=dt;
                    }
                    leave=c.move.sqrMagnitude>.01f?leave+dt:0;
                    if(leave>=.119f){slot=-1;armed=false;leave=0;}
                }
                if(slot<0){
                    var m=Vector2.ClampMagnitude(c.move,1);
                    z=Mathf.Clamp(z+m.y*dt*3.36f,-2.024f,2.024f);
                    x=Mathf.Clamp(x+m.x*dt*3.36f,-.384f,.384f);
                    int near=-1;
                    for(int k=0;k<3;k++)if(new Vector2(x,z-Sockets[k]).sqrMagnitude<=.304f*.304f)near=k;
                    if(near<0)armed=true;
                    dwell=near>=0 && armed && m.sqrMagnitude<.01f?dwell+dt:0;
                    if(dwell>=.159f){
                        slot=near;z=Sockets[near];x=0;dwell=0;

                    }
                }
                return slot==1 && leave==0?-sign:0;
            }
        }
        internal readonly Pilot[] P={new(),new()};
        internal float S,X,Vx,Hp,E,Clock,Speed,Boost,Warp,Recharge,Slow,Wait,Tip,Invul,Gravity,Hold;
        internal int Accurate,Rescues;
        internal string Grade=>Faults==0 && Hp>=65?"S":Faults<=2?"A":"B";
        internal float ChargeTime,ReadyTime,NearCooldown,LockPeriod;
        internal int Reserve {
            get{
                foreach(var o in Items)if(o.Door && !o.gone && !o.passed && o.s>=S)
                    return o.need==3?16:8;
                return 0;
            }
        }
        internal int Checkpoint,Hits,Nears,Shots,Turns,Faults,Seq,EventId;
        internal bool Done,Practice,Solo,Captured,Locked;
        internal string Notice="";
        float savedHp,savedE,pullX,turnHold;
        int inputZone=-1;
        internal int Miss=-1;
        internal float Yaw=>Mathf.Clamp(Vx/3,-3,3)*Mathf.Clamp01((Limit-Mathf.Abs(X))/.55f);
        internal float HalfSpan=>Width*Mathf.Cos(Yaw*Mathf.Deg2Rad)+Nose*Mathf.Abs(Mathf.Sin(Yaw*Mathf.Deg2Rad));
        internal float Fall,ImpactTime= (12-Nose)/16;
        internal bool Charging=>ChargeTime>=.25f;
        internal bool Conflict=>P[0].slot==1 && P[1].slot==1 && P[0].sign!=P[1].sign;
        internal int Zone {
            get{
                for(int i=0;i<3;i++)if(S>=Corners[i]-80-Mathf.Min(5,Boost)*8 && S<Corners[i]+Arc)return i;
                return S>=1294 && S<1430?3:-1;
            }
        }
        internal int Desired=>Zone==3?1:Zone>=0?Sides[Zone]:0;
        internal bool Together=>P[0].slot==1 && P[1].slot==1 && P[0].sign==P[1].sign;
        internal static Vector3 Road(float at,out Quaternion heading)
        {
            Vector3 pos=Vector3.zero;
            heading=Quaternion.identity;
            float last=0;
            for(int i=0;i<3;i++){
                float s=Corners[i];
                if(at<=s)break;
                float a=Mathf.Min(Arc,at-s)/Radius;
                pos+=heading*new Vector3(Sides[i]*Radius*(1-Mathf.Cos(a)),0,s-last+Radius*Mathf.Sin(a));
                heading*=Quaternion.Euler(0,Sides[i]*a*Mathf.Rad2Deg,0);
                last=Mathf.Min(at,s+Arc);
            }
            return pos+heading*Vector3.forward*(at-last);
        }
        internal void Begin(bool shortRun=false){
            Practice=shortRun;Checkpoint=shortRun?5:0;Clock=0;
            Accurate=Rescues=Shots=Turns=Hits=Nears=Faults=0;savedHp=100;savedE=80;
            foreach(var item in Items)item.Reset(false);
            Restore();
        }
        void Restore(){
            ChargeTime=0;ReadyTime=Faults>0?1.8f:0;NearCooldown=0;S=Saves[Checkpoint];Hp=Mathf.Max(savedHp,60);E=savedE;
            X=Vx=Boost=Warp=Slow=Wait=Tip=Invul=Gravity=Hold=Recharge=turnHold=0;
            inputZone=-1;Miss=-1;Fall=0;Captured=Locked=Done=false;Speed=Practice?16:12;
            for(int i=0;i<2;i++)P[i].Init(i);
            foreach(var item in Items){item.Reset(true);if(item.s<S){item.passed=item.gone=true;}}
            Seq++;
        }
        void Signal(string status,int id){
            Notice=status;EventId=id;Tip=1.05f;Seq++;
        }
        void Damage(int amount){
            if(Invul>0)return;
            Hp=Mathf.Max(0,Hp-amount);Invul=.85f;Slow=.65f;Hits++;
            Signal("车体受损   −"+amount,1);
            if(Hp<=0)Crash("车体失效");
        }
        void Crash(string reason){Wait=1.2f;Faults++;Speed=0;Signal(reason+"   ·   回到检查点",1);}
        internal Item Target(){
            foreach(var item in Items){
                if((Warp>0 && !item.Door) || item.gone || item.Supply || item.passed || item.s<S)continue;
                foreach(float bend in Corners)if(S<bend+Arc && item.s>bend)return null;
                return item.s-S-Nose<=120?item:null;
            }
            return null;
        }
        void Shoot(int i,Item item){
            Pilot p=P[i];if(p.slot!=2 || p.cd>0)return;
            if(item!=null && (item.hit&(1<<i))!=0){Signal("此侧已锁定  ·  等待队友",3);return;}
            if(E<8){Signal("电量不足  ·  异极进后槽",0);return;}
            E-=8;Shots++;p.cd=.35f;p.trace=.14f;
            if(item!=null && item.gone)return;
            p.shotS=item==null?S+50:item.Face;p.shotY=item==null?3:item.Height;
            p.impact=p.aim;p.struck=item!=null && item.Aligned(i,p.aim);
            if(item==null){Signal("未命中  ·  射程 120 m",2);return;}
            if(item.Door){
                int bit=1<<i;
                if(!p.struck){
                    Signal("偏离对应锁芯",2);return;
                }
                if(item.hit==0)item.window=LockPeriod=Solo?2.4f:1.5f;
                item.hit|=bit;Accurate++;
                if(item.hit!=item.need){Signal("半锁  ·  队友补炮",3);return;}
            }else if(!p.struck){Signal("瞄准黄色断销",2);return;}
            if(!item.Door)Accurate++;
            if(item.kind==Kind.Rift)Rescues++;
            item.gone=true;item.age=0;
            Signal(item.Door?"双仓通道已解锁":item.kind==Kind.Rift?"救援板展开":"障碍击碎",4);
        }
        void Steer(float dt,int input){
            float desired=input==0?0:Mathf.Sign(input)*(Mathf.Abs(input)==2?9:7);
            float margin=Limit-X*Mathf.Sign(desired);
            desired=Mathf.Clamp(desired,-Mathf.Sqrt(112*Mathf.Max(0,margin)),Mathf.Sqrt(112*Mathf.Max(0,margin)));
            if(Vx*desired<0){
                float brake=Mathf.Min(dt,Mathf.Abs(Vx)/56);
                float v=Mathf.MoveTowards(Vx,0,56*brake);
                X+=(Vx+v)*.5f*brake;Vx=v;dt-=brake;
            }
            float end=Mathf.MoveTowards(Vx,desired,(Mathf.Abs(desired)>Mathf.Abs(Vx)?35:56)*dt);
            X=Mathf.Clamp(X+(Vx+end)*.5f*dt,-Limit,Limit);
            Vx=Mathf.Abs(X)>=Limit && X*end>0?0:end;
        }
        internal string Missing(int dir){
            for(int i=0;i<2;i++){
                var p=P[i];string who=i==0?"A":"B";
                if(p.slot!=1 || p.leave>0)return who+" 未进中槽";
                if(p.sign!=-dir)return who+(dir<0?" 切正":" 切负");
            }
            return "保持到转弯线";
        }
        internal void Step(float dt,Command a,Command b)
        {
            if(Done)return;
            Clock+=dt;
            if(Miss>=0){
                float prior=Fall;Fall+=dt;
                if(prior<ImpactTime && Fall>=ImpactTime){Speed=0;Signal(Notice,1);}
                if(Fall>=ImpactTime+2.35f)Restore();
                return;
            }
            if(Wait>0){Wait-=dt;if(Wait<=0)Restore();return;}
            if(ReadyTime>0){
                ReadyTime=Mathf.Max(0,ReadyTime-dt);Speed=0;
                P[0].Drive(a,dt);P[1].Drive(b,dt);return;
            }
            NearCooldown-=dt;Tip-=dt;Invul-=dt;Slow-=dt;Recharge-=dt;
            Boost=Mathf.Max(0,Boost-dt);Warp=Mathf.Max(0,Warp-dt);
            int ra=P[0].Drive(a,dt),rb=P[1].Drive(b,dt);
            bool charging=P[0].slot==0 && P[1].slot==0 && P[0].leave==0 && P[1].leave==0 && P[0].sign!=P[1].sign;
            ChargeTime=charging?ChargeTime+dt:0;
            if(Charging)E=Mathf.Min(100,E+24*Mathf.Min(dt,ChargeTime-.25f));
            int zone=Zone;
            if(zone!=inputZone){inputZone=zone;Locked=false;turnHold=Gravity=Hold=0;}
            float oldX=X,oldSpan=HalfSpan;
            bool curve=zone>=0 && zone<3 && S>=Corners[zone];
            bool gravity=S>=WellStart && S<WellEnd;
            bool correct=zone>=0 && ra==Desired && rb==Desired;
            if(gravity){
                turnHold=correct?turnHold+dt:0;
                if(!Captured){
                    Gravity=Mathf.Clamp(Gravity+dt*(-8+7*(ra+rb)-.9f*Gravity),-7,7);
                    X=Mathf.Clamp(X+Gravity*dt,-Limit,Limit);
                    Hold=X<=-Limit && Gravity<0?Hold+dt:0;
                    if(Hold>=.25f || S>WellEnd-12.8f){Crash("被奇点捕获");return;}
                    if(turnHold>=.44999f){Captured=true;pullX=X;Hold=0;Signal("引力脱离",4);}
                }
                if(Captured){Hold+=dt;X=Mathf.SmoothStep(pullX,6,Hold/.8f);}
                Vx=(X-oldX)/dt;
            }else if(curve)Vx=0;
            else Steer(dt,zone==3 && S>=WellStart-16?0:ra+rb);
            foreach(var item in Items){
                item.age+=dt;
                if(!item.gone && item.hit!=0 && (item.window-=dt)<-.00001f){
                    item.hit=0;Signal("同步超时  ·  重新击中双锁",0);
                }
            }
            if(a.fire || b.fire){
                var plane=Target();
                if(a.fire)Shoot(0,plane);
                if(b.fire && (plane==null || !plane.gone))Shoot(1,plane);
            }
            if((a.boost||b.boost) && Recharge<=0 && Warp<=0 && zone<0 && !(S>=1280 && S<1430)){
                if(E<18+Reserve)Signal("保留开门电量  ·  先到后槽充能",0);
                else {
                E-=18;Boost=1.8f;Recharge=4;Signal("电磁推进  ×1.5",5);}
            }
            Speed=Slow>0?9.6f:Warp>0?32:Boost>0?24:Mathf.SmoothStep(12,16,Clock/2);
            if(zone>=0){
                float remain=(zone==3?WellStart:Corners[zone])-S;
                Speed=Mathf.Min(Speed,Mathf.SmoothStep(16,24,(remain-48)/32));
            }
            if(gravity)Speed=16;
            float next=S+Speed*dt*(curve?Radius/(Radius-Sides[zone]*X):1);
            if(zone>=0 && zone<3 && !curve){
                float line=Corners[zone];
                float step=Mathf.Max(.00001f,next-S);
                float sample=Mathf.Max(0,Mathf.Min(line,next)-Mathf.Max(S,line-40));
                turnHold=correct?turnHold+dt*sample/step:0;
                if(next>=line){
                    if(turnHold<.2999f){
                        Miss=zone;S=line;Vx=0;Faults++;Fall=0;
                        Notice=(Desired<0?"左弯需要双正":"右弯需要双负")+"  ·  "+(correct?"保持不足 0.30 秒":Missing(Desired));
                        return;
                    }
                    Locked=true;Turns++;Signal("双人锁轨",4);
                }
            }
            foreach(var o in Items){
                if(o.passed)continue;
                if(o.Supply){
                    if(next>=o.s && !o.gone && X>=o.lo-Width && X<=o.hi+Width){
                        o.gone=true;o.age=0;
                        if(o.kind==Kind.Cell){Signal(E>=100?"电量已满":"电芯  +30",6);E=Mathf.Min(100,E+30);}
                        if(o.kind==Kind.Repair){Signal(Hp>=100?"车体完好":"修复  +25",6);Hp=Mathf.Min(100,Hp+25);}
                        if(o.kind==Kind.Warp){Warp=5;Boost=0;Signal("曲率扭曲  ×2   /   5 s",5);}
                    }
                    if(next>o.s+1)o.passed=true;
                    continue;
                }
                float stop=o.s-Nose-o.Half;
                if(!o.Door && !o.gone && !gravity && !curve && Warp<=0){
                    float side=Mathf.Sign(o.Mid-oldX);
                    if((ra+rb)*side>0 && (X-oldX)*side>0){
                        if(Clock-o.approach>1.2f)o.narrow=0;
                        o.narrow+=Mathf.Abs(X-oldX);o.approach=Clock;
                    }
                }
                if(next<stop)continue;
                if(o.Door){
                    if(!o.gone || o.age<.25f){
                        next=stop;Speed=0;
                        if(!o.gone && o.gap>90){Damage(25);o.gap=0;}
                        break;
                    }
                    o.passed=true;continue;
                }
                if(!o.gone){
                    float gap=Mathf.Max(o.lo-Mathf.Max(oldX,X),Mathf.Min(oldX,X)-o.hi)-Mathf.Max(oldSpan,HalfSpan);
                    o.gap=Mathf.Min(o.gap,gap);
                    if(gap<=0){
                        o.gone=true;o.age=0;

                        if(Warp<=0)Damage(o.kind==Kind.Console?15:o.kind==Kind.Rift||o.kind==Kind.Falling?30:25);
                        else Signal("曲率粉碎",4);
                    }
                }
                if(o.kind==Kind.Rift && o.gone && o.age<.30f && X-Width<o.hi){
                    next=Mathf.Max(S,stop);Speed=0;break;
                }
                if(next>o.s+Nose+o.Half){
                    if(!o.gone && !o.earned && o.kind!=Kind.Rift && o.gap>0 && o.gap<=.18001f &&
                        Warp<=0 && Invul<=0 && NearCooldown<=0 && o.approach>0 && Clock-o.approach<=1.2f && o.narrow>=.35f){
                        o.earned=true;if(zone<0)Boost=Mathf.Max(1,Boost);NearCooldown=1.5f;Nears++;
                        Signal("擦边   ×1.5",6);
                    }
                    o.passed=true;
                }
            }
            if(Wait>0)return;
            S=Mathf.Min(next,Practice?1000:Finish);
            if(!Practice && Checkpoint+1<Saves.Length && S>=Saves[Checkpoint+1]){
                Checkpoint++;savedHp=Hp;savedE=E;
                foreach(var o in Items)o.saved=o.gone;
            }
            if(S>=(Practice?1000:Finish)){Speed=0;Done=true;Signal("靠泊完成",4);}
        }
    }
}
