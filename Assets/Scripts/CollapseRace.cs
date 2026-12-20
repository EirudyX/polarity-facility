using System.Collections.Generic;
using UnityEngine;
using static PolarityFacility.CollapseCourse;

namespace PolarityFacility
{
    internal sealed partial class CollapseCourse
    {
        internal float Front;
        internal int Locks, Crown, PaidStations;
        internal float Ceremony;
        internal static readonly float[] Stations = {418.5f,578.5f};
        internal static readonly float[] Lips = {45,196.5f,260.5f,404.5f,529.5f,659.5f,793.5f,879.5f};
        internal static readonly float[] Strings = {5,30,54,112,121,184,204,233,269,319,383,433,449,518,566,637,707,801};
        internal static readonly float[] Prizes = {137.5f,285.5f,494.5f,549.5f,684.5f,795.5f};
        internal static int ParticleCount => Strings.Length*4+Prizes.Length;
        internal static bool Taken(Ball b,int i) =>
            ((i<64 ? b.Collected : b.CollectedHigh) & (1UL<<(i%64)))!=0;

        internal bool Particle(int i,out Vector2 pos,out int sign,out bool big)
        {
            int k=i-Strings.Length*4;
            big=k>=0;
            float x=big?Prizes[k]:Strings[i/4]+i%4;
            float y=big && (k==0 || k==3 || k==5)?2.04f:.52f;
            if(big && k==2)y=Ceiling-.52f;
            pos=new Vector2(x,y);
            sign=big?(k%2==0?-1:1):(i/4) switch
            {
                0 or 1 or 2 or 4 or 6 or 8 or 10 or 12 or 14 or 16 => 1,
                _ => -1
            };
            if(big)foreach(var r in ExtraRams)
                if(r.X==x && (PistonIsExtended(r.Depth(Time)) || PistonIsExtended(r.Depth(Time+.35f))))return false;
            return x>Front;
        }

        private void Collect(Ball b,Vector2 from)
        {
            if(!b.InPlay || b.Protection>0 || Crown!=0)return;
            Vector2 travel=b.Position-from;
            float span=Mathf.Max(.000001f,travel.sqrMagnitude);
            for(int i=0;i<ParticleCount;i++)
            {
                if(Taken(b,i) || !Particle(i,out var p,out int sign,out bool big) || sign!=b.Charge)continue;
                Vector2 nearest=from+travel*Mathf.Clamp01(Vector2.Dot(p-from,travel)/span);
                if((p-nearest).sqrMagnitude>(big?.64f:.5184f))continue;
                if(big && (p.x==137.5f || p.x==549.5f) && nearest.y<=1.595f)continue;
                if(i<64)b.Collected|=1UL<<i;else b.CollectedHigh|=1UL<<(i-64);
                b.Score+=(big?25:5)*(10+b.Chain);
                if(!b.Shield && (b.Cells+=big?3:1)>=12){b.Shield=true;b.Cells=0;}
            }
        }

        private void RaceStep(Ball a,Ball b,float dt)
        {
            foreach(var ball in Balls)
            {
                ball.ChainLeft-=dt;
                if(ball.ChainLeft<=0)ball.Chain=0;
            }
            float rear=a.InPlay && b.InPlay?Mathf.Min(a.Position.x,b.Position.x):a.InPlay?a.Position.x:b.Position.x;
            // Leave room to regroup, including the forced reverse run at the relay.
            float buffer=a.InPlay && b.InPlay?3.35f:6;
            float advance=rear-buffer;
            foreach(var waiting in Balls)if(!waiting.InPlay && waiting.RescueRail>=0)
                advance=Mathf.Min(advance,waiting.RescueX-.75f);
            Front=Mathf.Max(Front,Mathf.Min(advance,a.CrossedRelay && b.CrossedRelay?Exit:GapStart-28));
            for(int j=0;j<Stations.Length;j++)
            {
                float at=Stations[j];
                if((Locks&(1<<j))!=0 || rear>at+7)continue;
                int sign=j==0?1:-1;
                if(a.InPlay && b.InPlay && rear>=at-3 && a.Charge==sign && b.Charge==-sign &&
                    a.RailIndex>=0 && b.RailIndex>=0)
                {
                    Locks|=1<<j;
                    if(Crown==0 && (PaidStations&(1<<j))==0){
                        PaidStations|=1<<j;
                        a.Score+=100;b.Score+=100;
                    }
                    if(j==0)BypassMask=3;
                    continue;
                }
                foreach(var ball in Balls)
                    if(ball.InPlay && ball.Position.x>at+1 && ball.Position.x<at+7)
                    {
                        var partner=ball==a?b:a;
                        ball.Position.x=at+1;
                        if(partner.InPlay && partner.Position.x>=at+.99f)ball.Position.x-=.9f;
                        ball.Velocity.x=0;
                        ball.Held=0;ball.Charging=false;
                    }
            }
            if(Crown==0 && !(a.InPlay && b.InPlay && rear>=844.5f))
                foreach(var runner in Balls)
                    if(runner.InPlay && runner.Position.x>846.5f && runner.Position.x<850){
                        runner.Position.x=846.5f;
                        runner.Velocity.x=0;
                    }
            if(Crown==0 && rear>=844.5f && a.InPlay && b.InPlay){
                Crown=a.Score==b.Score?3:a.Score>b.Score?1:2;
                Ceremony=.85f;
            }
        }
    }

    public sealed partial class CollapseRun
    {
        private readonly List<(Transform root,float end,float y,float start)> plates=new List<(Transform,float,float,float)>();
        private readonly Transform[] motes=new Transform[ParticleCount];
        private readonly Transform[] gates=new Transform[4];
        private readonly int[] oldScores=new int[2];
        private int priorCrown;

        private void DrawRace()
        {
            bool run=phase==Phase.Run;
            if(gates[0]==null)
            {
                for(int i=0;i<4;i++)
                {
                    float x=i<2?Stations[i]+3:i==2?PhaseGate:718.5f;
                    var g=gates[i]=Child("Interlock",platforms);
                    g.localPosition=Vector3.right*x;
                    Color color=i<2?Gold:PoleColor(i==2?-1:1);
                    if(i<2)BuildStation(i,g);
                    if(i<2)GateFrame(g,i,color);
                    if(i>=2){
                        var socket=Part(g,"phase",Vector3.zero,color);
                        socket.localScale=new Vector3(.82f,1,.92f);
                        if(i==3)Tile("Plus",g,0,3.7f,-.61f,.064f,.42f,Ceramic,.04f,Surface.Glow);
                    }
                    for(int j=0;j<(i<2?13:11);j++)
                        Tile("Flux",i<2?curtains[i]:g,0,.16f+.32f*j,0,.07f,.23f,color,2.85f,Surface.Glow);
                    if(i<2)Tile("Crossbar",g,0,4.35f,0,1.84f,.65f,Structural,3.3f);
                    else LightCard(g,new Vector3(0,1.74f,-.84f),3.6f,.65f,color,3)
                            .localRotation=Quaternion.Euler(0,0,90);
                    if(i<2)Label("Gate key",i==0?"A+ B-":i==1?"A- B+":i==2?"-":"+",g,new Vector3(0,4.35f,-1.71f),.45f,color);
                }
                foreach(float x in Lips)
                {
                    var lip=Mount(platforms,x);
                    for(int k=0;k<3;k++)
                        Tile("Jump chevron",lip,x-.5f-k*.37f,-.38f,-1.87f,.14f,.53f,Amber,.05f,Surface.Glow)
                            .localRotation=Quaternion.Euler(0,0,-24);
                    Label("Jump",x==GapStart?"A + B":"!",lip,new Vector3(x-.5f,1.65f,-1.85f),.68f,Amber);
                }
            }
            for(int i=0;i<4;i++)
            {
                bool open=i<2 && (course.Locks&(1<<i))!=0;
                gates[i].gameObject.SetActive(run && gates[i].localPosition.x>course.Front);
                if(i>=2)continue;
                for(int j=0;j<2;j++)
                {
                    var b=course.Balls[j];
                    bool ready=open || b.InPlay && b.RailIndex>=0 && b.Position.x>=Stations[i]-3 && b.Charge==(i==j?1:-1);
                    gateContacts[i,j].GetComponent<Renderer>().sharedMaterial=Tone(ready?Mint:Gold,Surface.Glow);
                }
            }
            DrawDeckMotion(run);
            DrawRadiance(run);
            DrawFractureFront(run);
            for(int i=0;i<motes.Length;i++)
            {
                bool active=course.Particle(i,out var p,out int sign,out bool big) && run;
                int mask=0;
                for(int j=0;j<2;j++)
                    if(!Taken(course.Balls[j],i) && Mathf.Abs(PlayerFocus(j).x-p.x)<23)mask|=1<<j;
                if(!active || mask==0){
                    if(motes[i]){motes[i].gameObject.SetActive(false);ionRings[i].gameObject.SetActive(false);}
                    continue;
                }
                if(!motes[i])
                {
                    var m=motes[i]=Shape(PrimitiveType.Cube,"Ion",platforms,new Vector3(p.x,p.y,-.3f),
                        Vector3.one*(big?.36f:.19f),PoleColor(sign),Surface.Glow);
                    float size=big?1.52f:.86f;
                    ionRings[i]=LightCard(platforms,new Vector3(p.x,p.y,-.53f),size,size,PoleColor(sign),1);
                    m.localRotation=Quaternion.Euler(0,0,45+Tilt);
                }
                motes[i].gameObject.SetActive(true);
                motes[i].gameObject.layer=mask==3?0:mask==1?28:29;
                ionRings[i].gameObject.SetActive(true);
                ionRings[i].gameObject.layer=motes[i].gameObject.layer;
                motes[i].localRotation=Quaternion.Euler(0,course.Time*120,45+Tilt);
            }
            for(int i=0;i<2;i++)
            {
                views[i].cullingMask &= ~(1<<(29-i));
                int score=course.Balls[i].Score;
                DrawRaceFeedback(i,run,score-oldScores[i]);
                if(run && score!=oldScores[i]){
                    deltaScore[i]=score-oldScores[i];
                    gainedAt[i]=course.Time;
                }
                if(run && score>oldScores[i] && !quiet)mechanismAudio.PlayOneShot(pulseSound,.13f);
                oldScores[i]=score;
            }
            if(run && course.Crown!=0 && priorCrown==0 && !quiet)mechanismAudio.PlayOneShot(receiverSound,.68f);
            priorCrown=run?course.Crown:0;
        }

        private string RaceHud(Ball b) => $"{b.Score:D5}   ×{1+b.Chain*.1f:F1}    "+
            (b.Shield?Local("护盾就绪","Shield ready"):$"{b.Cells}/12")+
            (course.Crown==0?"":course.Crown==3?"   A = B":course.Crown==1?"   A ★":"   B ★");

        private void DrawCrown(float x,float y)
        {
            Color gold=new Color32(255,196,52,255);
            float burstTime=(.85f-course.Ceremony)/.85f;
            if(!reducedShake && course.Ceremony>0){
                for(int k=0;k<16;k++){
                    float angle=k*2.39996f;
                    float spread=13+burstTime*(24+k%4*7);
                    float size=4*(1-burstTime);
                    FacilityConsole.Fill(new Rect(x+Mathf.Cos(angle)*spread,y+Mathf.Sin(angle)*spread-16*burstTime+24*burstTime*burstTime,size,size*1.8f),gold);
                }
            }
            float scale=course.Ceremony<=0?.68f:reducedShake?1:Mathf.SmoothStep(.32f,1,(.85f-course.Ceremony)/.22f);
            for(int i=-12;i<=12;i++){
                float h=Mathf.Abs(i)<6?16-1.6f*Mathf.Abs(i):6+(Mathf.Abs(i)-6)*1.2f;
                FacilityConsole.Fill(new Rect(x+i*scale,y+(16-h)*scale,scale+1,3*scale),gold);
            }
            FacilityConsole.Fill(new Rect(x-12*scale,y+15*scale,25*scale,3*scale),gold);
            for(int side=-1;side<=1;side+=2)
                FacilityConsole.Fill(new Rect(x+side*11*scale,y+4*scale,2*scale,12*scale),gold);
        }

        private string RaceHint(Ball b)
        {
            float x=b.Position.x;
            for(int i=0;i<2;i++)
                if((course.Locks&(1<<i))==0 && x>Stations[i]-15 && x<Stations[i]+5)
                    {
                    var partner=course.Balls[1-b.Player];
                    if(b.Charge!=(b.Player==i?1:-1))
                        return (b.Player==0?"Q":"右 Shift")+(b.Player==i?"  切到 +":"  切到 −");
                    if(!partner.InPlay)return "保持极性  ·  等待队友重组";
                    if(partner.Position.x<Stations[i]-3)return "已对极  ·  队友距接头 "+Mathf.CeilToInt(Stations[i]-3-partner.Position.x)+" m";
                    if(partner.Charge!=(partner.Player==i?1:-1))return partner.Player==i?"等待队友切到 +":"等待队友切到 −";
                    return "双极就绪  ·  保持贴轨";
                }
            if(x>=844 && x<849 && course.Crown==0)return "等待队友 · 双人到齐后封分";
            if(x>294 && x<309)return "−   负极通行";
            if(x>704 && x<719)return "+   正极通行";
            if(x>125 && x<138 || x>537 && x<550)return "中束 · 贴轨通过或满蓄争夺大微粒";
            if(x>206 && x<219 || x>723 && x<736)return "高栅 · 保持贴轨";
            foreach(float lip in Lips)
                if(x>lip-11 && x<lip && lip!=GapStart)return "裂口 · 蓄力后在边缘松开";
            if(x>0 && x<6)return Local("同色微粒 +50  ·  集齐 12 格护盾","Match ions +50   /   12 cells = shield");
            return ArrivalHint(b);
        }
    }
}





