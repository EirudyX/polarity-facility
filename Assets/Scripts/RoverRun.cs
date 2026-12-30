using System;
using UnityEngine;
using UnityEngine.SceneManagement;
using static PolarityFacility.RoverCourse;
namespace PolarityFacility
{
    public sealed partial class DetachPodRun
    {
        readonly Command[] controls=new Command[2];
        int seen,shotsHeard;
        bool roadDebug;
        void Awake(){
            muteAudio=LevelNavigation.Muted;reducedMotion=LevelNavigation.Steady;
            soloMode=false;
            EnterWithPairedControls=false;
            font=LevelNavigation.FindChineseFont();
            rover.Begin();
            BuildGraybox();
            InitRoverSound();
            Conform();
        }
        void InitRoverSound(){
            sfxPool=new AudioSource[6];
            for(int i=0;i<6;i++)sfxPool[i]=gameObject.AddComponent<AudioSource>();
            engineSource=gameObject.AddComponent<AudioSource>();
            engineSource.mute=muteAudio;engineSource.loop=true;engineSource.clip=Own(EngineLoop());engineSource.volume=.06f;engineSource.Play();
            clipBoom=Own(Tone(110,.4f,.73f,-.8f,true,.67f));
            clipShoot=Own(Tone(230,.19f,.7f,-.7f,true,.55f));
            clipCheck=Own(Tone(900,.12f,.37f,.37f,false,.36f));
            clipDash=Own(Tone(240,.34f,.52f,.8f,true,.46f));
            clipSnap=Own(Tone(460,.065f,.42f,.15f,true,.31f));
        }
        void Start(){
            var args=Environment.GetCommandLineArgs();
            if(Array.IndexOf(args,"-collapseToDetach")>=0){Debug.Log("PASS paired rover ready");
                if(Array.IndexOf(args,"-pairFull")<0){Application.Quit();return;}
                int capture=Array.IndexOf(args,"-detachProof");
                proving=true;StartCoroutine(RoverPlayback(capture>=0 && capture+1<args.Length?args[capture+1]:null,false));return;}
            int n=LevelNavigation.ChapterProof>=0?LevelNavigation.ChapterProof:Array.IndexOf(args,"-detachProof"),s=Array.IndexOf(args,"-detachSectionProof");
            if(n>=0 || s>=0){
                proving=true;int i=Mathf.Max(n,s);
                StartCoroutine(RoverPlayback(i+1<args.Length?args[i+1]:null,s>=0));
            }
        }
        internal void BeginDrive(bool practice){
            shotsHeard=0;practiceDoor=practice;rover.Solo=soloMode;rover.Begin(practice);
            Array.Clear(controls,0,2);state=State.Running;showControls=false;controlled=0;
        }
        void Update(){
            if(proving)return;
            if(Input.GetKeyDown(KeyCode.Escape) && LevelNavigation.MenuAvailable){LevelNavigation.ReturnToLevels();return;}
            if(Input.GetKeyDown(KeyCode.M))LevelNavigation.Muted=muteAudio=!muteAudio;
            engineSource.mute=muteAudio;
            foreach(var sound in sfxPool)sound.mute=muteAudio;
            if(Input.GetKeyDown(KeyCode.F8))roadDebug=!roadDebug;
            if(Input.GetKeyDown(KeyCode.F3))LevelNavigation.Steady=reducedMotion=!reducedMotion;
            if(Input.GetKeyDown(KeyCode.F2)){soloMode=!soloMode;rover.Solo=soloMode;Array.Clear(controls,0,2);}
            if(Input.GetKeyDown(KeyCode.F1))showControls=!showControls;
            if(Input.GetKeyDown(KeyCode.F4)){BeginDrive(true);return;}
            if(Input.GetKeyDown(KeyCode.R)){BeginDrive(practiceDoor);return;}
            if(Input.GetKeyDown(KeyCode.Return)||Input.GetKeyDown(KeyCode.KeypadEnter)){
                if(state==State.Result && !practiceDoor && TryFinishChapter())return;
                if(state!=State.Running){BeginDrive(false);return;}
                showControls=false;
            }
            if(state!=State.Running || showControls){Array.Clear(controls,0,2);return;}
            if(soloMode && Input.GetKeyDown(KeyCode.Tab)){controlled^=1;Array.Clear(controls,0,2);}
            for(int i=0;i<2;i++){
                if(soloMode && i!=controlled)continue;
                bool left=i==0||soloMode;
                ref Command c=ref controls[i];
                c.move=left?new Vector2(Axis(KeyCode.D,KeyCode.A),Axis(KeyCode.W,KeyCode.S)):
                    new Vector2(Axis(KeyCode.RightArrow,KeyCode.LeftArrow),Axis(KeyCode.UpArrow,KeyCode.DownArrow));
                c.flip|=Input.GetKeyDown(left?KeyCode.Q:KeyCode.RightShift);
                c.aim=left?Axis(KeyCode.E,KeyCode.Q):Mathf.Clamp(Axis(KeyCode.Alpha2,KeyCode.Alpha1)+Axis(KeyCode.Keypad2,KeyCode.Keypad1),-1,1);
                c.fire|=Input.GetKeyDown(left?KeyCode.Space:KeyCode.Slash);
                c.boost|=Input.GetKeyDown(left?KeyCode.LeftShift:KeyCode.RightControl);
            }
        }
        void FixedUpdate(){
            if(proving || state!=State.Running || showControls)return;
            int slotA=rover.P[0].slot,slotB=rover.P[1].slot;
            rover.Step(Time.fixedDeltaTime,controls[0],controls[1]);
            for(int i=0;i<2;i++)controls[i].fire=controls[i].flip=controls[i].boost=false;
            if(slotA!=rover.P[0].slot||slotB!=rover.P[1].slot)Play(clipSnap);
            if(shotsHeard!=rover.Shots){
                shotsHeard=rover.Shots;
                Play(clipShoot,.43f,.83f);
            }
            if(seen!=rover.Seq){
                seen=rover.Seq;Play(rover.EventId switch{1=>clipBoom,2=>clipSnap,5=>clipDash,_=>clipCheck});
            }
            if(rover.Done)state=State.Result;
        }
        void LateUpdate(){if(!proving)Conform();}
        void Conform(){
            DrawTrack();DrawObjects();
            float s=rover.S;
            Place(cart,s,rover.X);
            cart.Rotate(0,rover.Yaw,0);
            TrackCameras();
            engineSource.pitch=.55f+rover.Speed*.044f;
            foreach(var wheel in wheels){
                float steer=wheel.localPosition.z<0?rover.Yaw*3:0;
                wheel.localRotation=Quaternion.Euler(0,steer,0)*Quaternion.Euler(-s/.504f*Mathf.Rad2Deg,0,0);
            }
            float thrust=Mathf.InverseLerp(16,32,rover.Speed);
            for(int k=0;k<slipstream.Length;k++){
                var line=slipstream[k];
                bool active=!reducedMotion && thrust>0 && rover.Miss<0;
                if(line.gameObject.activeSelf!=active)line.gameObject.SetActive(active);
                if(!active)continue;
                float where=Mathf.Repeat(k*8.39f-rover.Clock*(31+k%6),28)-6;
                Place(line,s+where,(k%2==0?-1:1)*(8.4f+k%4*.61f),.8f+k%7*.69f);
                line.localScale=new Vector3(.025f,.025f,thrust*(1.7f+k%5));
            }
            var aimPlane=rover.Target();
            for(int j=0;j<2;j++){
                var b=rover.P[j];
                var ball=actors[j];
                pilotLights[j].color=b.sign>0?ZoneLightPos:ZoneLightNeg;
                var barrel=guns[j];
                var mark=At(b.trace>0?b.shotS:aimPlane?.Face??s+45,b.trace>0?b.impact:b.aim,b.trace>0?b.shotY:aimPlane?.Height??3);
                if((b.slot==2 || b.trace>0) && rover.Miss<0){
                    Vector3 point=cart.InverseTransformDirection(mark-barrel.position);
                    float yaw=Mathf.Clamp(Mathf.Atan2(point.x,point.z)*Mathf.Rad2Deg,-84,84);
                    float pitch=-Mathf.Clamp(Mathf.Atan2(point.y,new Vector2(point.x,point.z).magnitude)*Mathf.Rad2Deg,-8,35);
                    barrel.localRotation=Quaternion.Euler(pitch,yaw,0);
                }else barrel.localRotation=Quaternion.identity;
                muzzles[j].localPosition=Vector3.back*(reducedMotion?0:b.trace*1.45f);
                var jet=driveJets[j];
                jet.gameObject.SetActive(thrust>0 && rover.Miss<0);
                float jetLength=.16f+thrust*(reducedMotion?.5f:1.8f+.18f*Mathf.Sin(rover.Clock*40));
                jet.localPosition=new Vector3(j==0?-1.06f:1.06f,.72f,-3.45f-jetLength*.5f);
                jet.localScale=new Vector3(.75f,.075f,jetLength);
                ball.localPosition=new Vector3((j==0?-1.06f:1.06f)+b.x/Scale,1.54f,b.z/Scale);
                ball.GetComponent<Renderer>().sharedMaterial=b.sign>0?corePos:coreNeg;
                ball.localRotation=Quaternion.Euler(b.z/.34f*Mathf.Rad2Deg,0,-b.x/.34f*Mathf.Rad2Deg);
                for(int k=0;k<3;k++)sockets[j,k].localScale=Vector3.one*(k==b.slot?1.56f:1.04f);
                var bolt=bolts[j];bolt.gameObject.SetActive(b.trace>0);
                if(b.trace>0){
                    Vector3 start=muzzles[j].TransformPoint(0,.14f,.65f);
                    Vector3 end=At(b.shotS,b.impact,b.shotY);
                    bolt.position=(start+end)*.5f;bolt.rotation=Quaternion.LookRotation(end-start);
                    float radius=.035f+b.trace*(reducedMotion?.35f:1.15f);
                    bolt.localScale=new Vector3(radius,radius,(end-start).magnitude);
                }
                for(int k=0;k<12;k++){
                    var spark=arcs[j,k];
                    bool active=b.trace>0 && b.struck && !reducedMotion;
                    if(spark.gameObject.activeSelf!=active)spark.gameObject.SetActive(active);
                    if(!active)continue;
                    float phase=1-b.trace/.14f;
                    float angle=k*Mathf.PI/6;
                    float r=.36f+phase*(.9f+.16f*(k%3));
                    spark.position=At(b.shotS-.14f-phase*.7f,b.impact+r*Mathf.Cos(angle),b.shotY+r*Mathf.Sin(angle));
                    Road(b.shotS,out var face);
                    spark.rotation=face*Quaternion.Euler(0,0,angle*Mathf.Rad2Deg);
                    spark.localScale=new Vector3(.43f,.076f,.08f)*(1-phase);
                }
            }
            fold.gameObject.SetActive(rover.Warp>0);
            if(rover.Warp>0)fold.localScale=new Vector3(6.3f,3.8f,8.5f)*(reducedMotion?1:Mathf.SmoothStep(.05f,1,rover.Warp));
            var center=Road(s,out var rot);
            float delta=Mathf.Clamp(rover.Vx/12,-1,1);
            float lift=rover.Done?1:0;
            var eye=center+rot*new Vector3(rover.X*.73f,8.8f+lift,-12.3f);
            var focus=At(s+6.8f,rover.X*.49f+delta*.45f,1.12f);
            if(!reducedMotion && s<11.25f){
                float opening=1-Mathf.SmoothStep(0,1,s/11.25f);
                eye+=rot*new Vector3(-6,-4,3)*opening;
                focus=Vector3.Lerp(focus,cart.position+Vector3.up,opening);
            }
            view.transform.SetPositionAndRotation(eye,Quaternion.LookRotation(focus-eye));
            view.fieldOfView=Mathf.MoveTowards(view.fieldOfView,reducedMotion?52:52+Mathf.Clamp((rover.Speed-16)*.6f,0,9),Time.unscaledDeltaTime*32);
            bool hole=s>1270 && s<1426;
            DrawWreck();well.gameObject.SetActive(hole);
            lens.center=view.WorldToViewportPoint(well.position);
            // The singularity stretch is straight. Project the left guard rail into UV space.
            if(hole){
                var near=view.WorldToViewportPoint(At(s,-8.95f,.9f));
                var far=view.WorldToViewportPoint(At(s+100,-8.95f,.9f));
                lens.edge=new Vector4(near.x,near.y,far.x,far.y);
            }
            float release=rover.Captured?Mathf.SmoothStep(1,0,(s-1396)/9):1;
            well.localScale=new Vector3(1,Mathf.Max(.035f,release),1);
            lens.power=hole?release*Mathf.SmoothStep(0,1,(s-1300)/74)*(reducedMotion?.2f:1):0;
            if(hole)for(int i=0;i<particles.childCount;i++){
                var p=particles.GetChild(i);float t=Mathf.Repeat(i*.618f-rover.Clock*.33f,1);
                float a=i*3.72f+(1-t)*(1-t)*6.8f; float r=1+5.7f*t;
                p.gameObject.SetActive(!reducedMotion || i%6==0);
                p.localScale=(i%6==0?Vector3.one:new Vector3(.09f,.08f,.34f))*Mathf.SmoothStep(0,1,t/.22f)*Mathf.SmoothStep(0,1,(1-t)/.15f);
                p.localPosition=new Vector3(r*Mathf.Cos(a),r*.52f*Mathf.Sin(a),-1-t*5);
                p.localRotation=Quaternion.Euler(i*61,a*32,a*60);
            }
        }

        Vector2 Project(Vector3 pos){
            Vector3 p=view.WorldToScreenPoint(pos);
            return new Vector2((p.x-uiOffsetX)/uiScale,(Screen.height-p.y-uiOffsetY)/uiScale);
        }
        void Caption(float x,float y,string text,Color c,float width=155){
            Rect r=new Rect(x-width/2,y-13,width,26);
            FacilityConsole.Fill(r,new Color(.025f,.063f,.105f,.9f));
            FacilityConsole.Fill(new Rect(r.x,r.yMax-2,r.width,2),c);
            GUI.Label(r,text,labelStyle);
        }
        string Guide(){
            if(rover.Wait>0)return rover.Notice;
            if(rover.ReadyTime>0){
                var next=rover.Target();
                string task=rover.S==1294?"黑洞  ·  两球负极进中槽":next==null?"准备变道":next.Door?(next.need==3?"双炮进前槽":next.need==1?"A 炮进前槽":"B 炮进前槽"):"准备避障或开炮";
                if(rover.Zone>=0 && rover.Zone<3)task=rover.Desired<0?"左弯 · 双正进中槽":"右弯 · 双负进中槽";
                return $"恢复行驶  {rover.ReadyTime:F1} s    {task}";
            }
            if(rover.Warp>0 && rover.S>=1860)return $"曲率 {rover.Warp:F1} s  ·  终门双锁   进前槽准备同步开炮";
            
            if(rover.Zone>=0){
                if(rover.Zone==3 && rover.Captured)return "已脱离引力井";
                if(rover.Zone==3 && rover.S>=WellStart)return "引力井   − −    /    双负保持 0.45 秒";
                if(rover.Locked)return "导轨锁定  ·  可以提前换槽";
                string direction=rover.Zone==3?"引力井   − −":rover.Desired<0?"左转   + +":"右转   − −";
                float line=rover.Zone==3?WellStart:Corners[rover.Zone];
                return direction+"    /    "+rover.Missing(rover.Desired)+$"    {Mathf.Max(0,line-rover.S)/16:F1} s";
            }
            if(rover.Charging)return rover.E>=100?"电量已满":"异极接通    +24 / s";
            if(rover.P[0].slot==0 && rover.P[1].slot==0)return "异极充电    任一人切极";
            if(rover.E<8 || rover.Speed==0 && rover.E<rover.Reserve)return "电量不足    双球异极进后槽";
            if(rover.Conflict)return "转向抵消   ·   一人离槽或切极";
            if(rover.Tip>0)return rover.Notice;
            if(rover.P[0].slot==0 || rover.P[1].slot==0)
                return rover.P[0].slot==0?"B 进入后槽  ·  异极充电":"A 进入后槽  ·  异极充电";
            foreach(var o in rover.Items){
                if(o.gone||o.passed || o.s<rover.S || o.s-rover.S>Mathf.Max(o.s==2010?110:84,rover.Speed*5+4))continue;
                if(o.Supply){
                    if(o.s-rover.S>20)continue;
                    return o.kind==Kind.Warp?"曲率扭曲器  ·  2 倍速度撞碎障碍 5 秒":o.kind==Kind.Cell?"电池  ·  回充电量":"维修箱  ·  修复车体";
                }
                if(o.Door){
                    string key=o.need==1?"A 正炮":o.need==2?"B 负炮":"双炮同步";
                    return key+"   ·   进前槽，移准星，开火    "+(o.hit!=0?$"剩余 {o.window:F1} s":$"{Mathf.Max(0,o.s-rover.S-Nose):F0} m");
                }
                if(rover.Warp>0)return $"曲率保护   {rover.Warp:F1} s   ·   可直接撞击";
                return (o.kind==Kind.Falling?"落柱":o.kind==Kind.Rift?"地裂":"路障")+"   ·   "+(o.lo>=3?"避开右道":o.hi<=-3?"避开左道":o.hi>=9?"走左道":o.lo<=-9?"走右道":"避开中道")+" 或击中黄色断销";
            }
            return rover.S<50?"中槽持续转向   ·   正左负右   ·   F1 帮助":"";
        }
        void OnGUI(){
            EnsureStyles();
            uiScale=Mathf.Min(Screen.width/1280f,Screen.height/720f);
            uiOffsetX=(Screen.width-1280*uiScale)/2;uiOffsetY=(Screen.height-720*uiScale)/2;
            var prior=GUI.matrix;
            GUI.matrix=Matrix4x4.TRS(new Vector3(uiOffsetX,uiOffsetY,0),Quaternion.identity,Vector3.one*uiScale);
            try{RoverHud();}finally{GUI.matrix=prior;}
        }
        void DebugLine(Vector3 start,Vector3 end,Color tint){
            Vector2 a=Project(start),b=Project(end);
            var matrix=GUI.matrix;
            GUIUtility.RotateAroundPivot(Mathf.Atan2(b.y-a.y,b.x-a.x)*Mathf.Rad2Deg,a);
            FacilityConsole.Fill(new Rect(a.x,a.y,Vector2.Distance(a,b),2),tint);
            GUI.matrix=matrix;
        }
        void DrawRoadBounds(){
            for(int i=-1;i<=1;i+=2){
                Vector3 corner=cart.TransformPoint(i*2.6f,.1f,i*Nose/Scale);
                DebugLine(corner,cart.TransformPoint(-i*2.6f,.1f,i*Nose/Scale),MintColor);
                DebugLine(corner,cart.TransformPoint(i*2.6f,.1f,-i*Nose/Scale),MintColor);
                for(int k=-4;k<36;k++)
                    DebugLine(At(rover.S+k,9*i,.2f),At(rover.S+k+1,9*i,.2f),ChargeColor);
            }
            foreach(var wheel in wheels){
                var point=Project(wheel.position-Vector3.up*.504f);
                FacilityConsole.Fill(new Rect(point.x-3,point.y-3,6,6),MintColor);
            }
            foreach(var o in rover.Items){
                if(o.Supply || o.gone || o.s<rover.S-4 || o.s>rover.S+42)continue;
                for(int i=-1;i<=1;i+=2){
                    var a=At(o.s+i*o.Half,o.lo,.14f);
                    DebugLine(a,At(o.s+i*o.Half,o.hi,.14f),ZoneLightPos);
                    DebugLine(a,At(o.s-i*o.Half,o.lo,.14f),ZoneLightPos);
                }
                DebugLine(At(o.s-o.Half,o.hi,.14f),At(o.s+o.Half,o.hi,.14f),ZoneLightPos);
            }
        }
        TransitInk instruments;
        void RoverHud(){
            instruments??=new TransitInk(font);
            bool intro=state==State.Ready;
            if(intro || showControls || state==State.Result){
                TransitInk.Shade(new Rect(0,0,1070,720),new Color(.01f,.04f,.08f,1));
                TransitInk.Shade(new Rect(0,0,860,720),new Color(.01f,.04f,.08f,.95f));
                TransitInk.Dial(87,74,37,MintColor,Time.unscaledTime*10);
                TransitInk.Line(116,74,476,74,MintColor);
                TransitInk.Line(476,74,507,105,MintColor);
                TransitInk.Ring(510,108,6,Color.white);
                TransitInk.Hatches(128,61,17,MintColor);
                TransitInk.Line(71,209,71,557,MintColor);
                TransitInk.Hatches(88,507,9,MintColor);
                GUI.Label(new Rect(88,100,460,46),state==State.Result?(practiceDoor?"练习完成":$"靠泊完成     {rover.Grade} 级"):"01 – 03    /    双仓电磁车",bigNumberStyle);
                if(state==State.Result){
                    GUI.Label(new Rect(88,196,465,288),$"耗时   {rover.Clock:F1} s\n\n车体   {rover.Hp:F0}    电量   {rover.E:F0}\n\n擦边   {rover.Nears}    命中   {rover.Accurate}/{rover.Shots}\n\n协作转弯   {rover.Turns}    回档   {rover.Faults}    救援   {rover.Rescues}",resultStyle);
                    GUI.Label(new Rect(88,543,468,48),practiceDoor?"Enter 正式关卡    R 重练    Esc 选关":"Enter 返回选关    R 重试    Esc 选关",headingStyle);return;
                }
                GUI.Label(new Rect(88,162,460,48),soloMode?"单人调试    Tab 切球    F2 双人":"本地双人    F2 切换单人调试",headingStyle);
                GUI.Label(new Rect(88,228,480,286),
                    "A   WASD 移动    Q 切极    左 Shift 推进\nB   方向键移动    右 Shift 切极    右 Ctrl 推进\n\n前槽   A 用 Q / E 瞄准，空格开炮\n           B 用 1 / 2 瞄准，/ 开炮\n中槽   正左负右，持续转向，脱槽制动\n后槽   双球异号共同充电，无自动回电\n\n松开方向键吸附，按住方向键脱槽。\n遇到直角弯和黑洞，两球同号进中槽。",bodyStyle);
                GUI.Label(new Rect(88,522,470,38),intro?"Enter 出发       F4 双锁练习":"F1 继续       R 重开",headingStyle);
                GUI.Label(new Rect(88,572,460,28),"F3 减弱动效      M 静音      Esc 返回",smallStyle);return;
            }
            if(dashTitle==null)InitDash();
            if(roadDebug)DrawRoadBounds();
            if(rover.Miss>=0){
                float elapsed=rover.Fall-rover.ImpactTime;
                if(elapsed>1.65f){
                    FacilityConsole.Fill(new Rect(-640,-640,2560,2000),new Color(.015f,.045f,.07f,.96f*Mathf.Clamp01((elapsed-1.65f)*4)));
                    GUI.Label(new Rect(340,280,600,56),"错过转向",dashTitle);
                    GUI.Label(new Rect(340,344,600,42),rover.Notice,dashHint);
                }
                return;
            }
            DrawInstruments();
            var target=rover.Target();
            for(int i=0;i<2;i++){
                Pilot p=rover.P[i];
                Vector2 q=Project(actors[i].position);
                Color pole=p.sign>0?ZoneLightPos:ZoneLightNeg;
                float tag=q.x+(i==0?-27:27);
                GUI.Label(new Rect(tag-29,q.y-40,58,22),(i==0?"△ A":"□ B")+(p.sign>0?" +":" −"),dashTag);
                FacilityConsole.Fill(new Rect(tag-15,q.y-18,30,2),pole);
                if(p.slot!=2 || target==null || (target.Door && (target.need&(1<<i))==0))continue;
                bool hit=(target.hit&(1<<i))!=0;
                Color color=i==0?ZoneLightPos:ZoneLightNeg;
                bool ready=target.Aligned(i,p.aim) && !hit;
                Vector2 t=Project(At(target.Face,hit?(i==0?target.red:target.blue):p.aim,target.Height));
                if(t.y<80 || t.y>590)continue;
                t.x=Mathf.Clamp(t.x,56,1224);
                if(hit){Caption(t.x,t.y,"已中",MintColor,55);continue;}
                if(target.hit!=0){
                    float f=Mathf.Clamp01(target.window/rover.LockPeriod);
                    for(int n=0;n<40*f;n++){
                        float a=n*Mathf.PI/20;
                        FacilityConsole.Fill(new Rect(t.x+24*Mathf.Sin(a)-1,t.y-24*Mathf.Cos(a)-1,3,3),GoldColor);
                    }
                }
                if(ready){
                    for(int a=-1;a<=1;a+=2)
                    for(int b=-1;b<=1;b+=2){
                        FacilityConsole.Fill(new Rect(t.x+a*15-4,t.y+b*18-1,8,2),MintColor);
                        FacilityConsole.Fill(new Rect(t.x+a*18-1,t.y+b*15-4,2,8),MintColor);
                    }
                }
                for(int k=-1;k<=1;k+=2){
                    FacilityConsole.Fill(new Rect(t.x+6*k-4,t.y-1.5f,8,3),color);
                    FacilityConsole.Fill(new Rect(t.x-1.5f,t.y+6*k-4,3,8),color);
                }
                string key=soloMode||i==0?"空格":"/";
                string tip=(i==0?"A  ":"B  ")+(rover.E<8?"缺电":p.cd>0?"冷却":ready?"开火 "+key:soloMode||i==0?"Q / E":"1 / 2");
                Caption(t.x,t.y+(i==0?-35:35),tip,color,102);
            }
        }

        GUIStyle dashTitle,dashHint,dashTag,dashSpeed,dashRead;
        static readonly float[] RouteTicks={240,752,904,1374,1600,2010};
        void InitDash(){
            dashTitle=FacilityConsole.TextStyle(font,36,Color.white,FontStyle.Bold,TextAnchor.MiddleCenter);
            dashHint=FacilityConsole.TextStyle(font,18,Color.white,FontStyle.Bold,TextAnchor.MiddleCenter);
            dashTag=FacilityConsole.TextStyle(font,14,Color.white,FontStyle.Bold,TextAnchor.MiddleCenter);
            dashSpeed=FacilityConsole.TextStyle(font,49,Color.white,FontStyle.Bold,TextAnchor.MiddleRight);
            dashRead=FacilityConsole.TextStyle(font,15,Color.white,FontStyle.Bold,TextAnchor.MiddleLeft);
        }
        void DrawInstruments(){
            Color slate=new Color(.018f,.065f,.10f,.91f);
            Color empty=new Color(.14f,.24f,.29f);
            Color energy=rover.E<16?GoldColor:ChargeColor;
            TransitInk.Shade(new Rect(0,527,429,193),slate);
            TransitInk.Line(46,584,263,584,Color.white);
            TransitInk.Line(263,584,307,540,Color.white);
            TransitInk.Ring(310,537,6,Color.white);
            TransitInk.Disc(310,537,2,MintColor);
            instruments.Type($"车体    {rover.Hp:0}%",46,540,206,42,22,Color.white,0,true,true);
            TransitInk.Hatches(46,590,30,empty,7,9);
            TransitInk.Hatches(46,590,Mathf.RoundToInt(rover.Hp*.3f),MintColor,7,9);
            instruments.Type($"电量    {rover.E:0}%      /      {Mathf.FloorToInt(rover.E/8)} 炮",46,604,230,33,18,Color.white,0,true,true);
            for(int i=0;i<25;i++)TransitInk.Box(46+i*8.5f,641,6,11,i*4<rover.E?energy:empty);
            instruments.Type(rover.Charging && rover.E<100?"后槽接通   /   +24 电量每秒":soloMode?"单人   /   "+(controlled==0?"A":"B")+"    Tab 切换":"双人   /   F1 帮助",46,658,270,28,14,Color.white,0,true,true);
            TransitInk.Disc(1153,594,91,slate);
            TransitInk.Dial(1153,594,101,MintColor);
            for(int j=0;j<Mathf.Clamp(rover.Speed*3.6f/4,0,55);j++)
            {
                float a=(132+5*j)*Mathf.Deg2Rad;
                float x=Mathf.Cos(a),y=Mathf.Sin(a);
                TransitInk.Line(1153+81*x,594+81*y,1153+95*x,594+95*y,Color.white,2);
            }
            instruments.Type($"{rover.Speed*3.6f:0}",1091,545,124,65,44,Color.white,1);
            instruments.Type("km/h",1100,605,106,24,13,MintColor,1);
            string boost=rover.Warp>0?$"曲率 ×2   {rover.Warp:F1} s":rover.Boost>0?$"推进 ×1.5   {rover.Boost:F1} s":rover.Recharge>0?$"冷却   {rover.Recharge:F1} s":rover.E<18+rover.Reserve?"推进电量不足":rover.Zone>=0?"协作限速":"推进就绪";
            instruments.Type(boost,855,637,190,31,16,Color.white,2,true,true);
            TransitInk.Line(954,670,1045,670,MintColor);
            TransitInk.Line(1045,670,1075,640,MintColor);
            float start=practiceDoor?814:0,len=practiceDoor?186:Finish;
            TransitInk.Hatches(335,21,6,MintColor);
            GUI.Label(new Rect(240,14,92,27),"01 / 03",dashTag);
            FacilityConsole.Fill(new Rect(380,28,520,4),empty);
            FacilityConsole.Fill(new Rect(380,28,520*Mathf.Clamp01((rover.S-start)/len),4),MintColor);
            foreach(float at in RouteTicks)if(at>=start && at<=start+len)
                FacilityConsole.Fill(new Rect(377+520*(at-start)/len,24,7,12),at<rover.S?MintColor:GoldColor);
            GUI.Label(new Rect(908,16,100,28),$"{rover.S:0000} m",dashRead);
            if(rover.Charging){
                var left=Project(actors[0].position);
                var right=Project(actors[1].position);
                float linkWidth=right.x-left.x;
                if(linkWidth>12){
                    FacilityConsole.Fill(new Rect(left.x+6,left.y,linkWidth-12,2),MintColor);
                    float pos=(reducedMotion?.5f:Mathf.Repeat(rover.Clock*2,1))*(linkWidth*.5f-6);
                    FacilityConsole.Fill(new Rect(left.x+3+pos,left.y-2,6,6),Color.white);
                    FacilityConsole.Fill(new Rect(right.x-9-pos,left.y-2,6,6),Color.white);
                }
            }
            string hint=Guide();
            if(hint.Length==0){RearHud();return;}
            float w=Mathf.Clamp(dashHint.CalcSize(new GUIContent(hint)).x+50,210,720);
            FacilityConsole.Fill(new Rect(640-w/2,47,w,37),slate);
            FacilityConsole.Fill(new Rect(640-w/2,47,w,2),rover.Charging?MintColor:GoldColor);
            GUI.Label(new Rect(640-w/2,47,w,37),hint,dashHint);
        }
    }
}
