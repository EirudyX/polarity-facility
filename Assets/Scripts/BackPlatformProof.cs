using System;
using System.Collections.Generic;
using System.Collections;
using UnityEngine;
using V=UnityEngine.Vector3;

namespace PolarityFacility
{
    public sealed partial class BackPlatform
    {
        void Check(bool ok,string label)
        {
            if(ok)return;
            Debug.LogError("FAIL platform "+label);Application.Quit(1);throw new Exception(label);
        }
        void Sim(V a,V b,int frames)
        {
            drive[0]=a;drive[1]=b;
            for(int i=0;i<frames&&!heldByMachine;i++)
            {
                PhysicsStep(.02f);Physics.Simulate(.02f);
            }
        }
        void AtRest(int frames=18)=>Sim(V.zero,V.zero,frames);
        void Finish(int id)
        {
            Check(moving==id,"motion "+id+" zone "+zone+" step "+(id<9?s.step[id]:0)+" "+message+" at "+pos[0]+" vs "+pos[1]);
            Commit();Physics.SyncTransforms();
        }
        void OpenDoors()
        {
            AtRest(30);
            leap[0]=true;AtRest(10);Check(bodies[0].position.y>1.2f,"jump");AtRest(43);
            Sim(V.right,V.left,18);AtRest(15);
            Check(coupled&&Dist(pos[0],pos[1])>.89f,"contact and latch "+pos[0]+pos[1]);
            pole[1]=1;AtRest(70);
            Check(s.introLock==1,"split and brake "+pos[0]+pos[1]+" hits="+hits+" surge="+surge);
            Sim(V.zero,V.forward,68);AtRest(100);
            Check(pos[1].z<site[0].z+1.05f&&pos[1].z>site[0].z-.4f,"housing collision "+pos[1]);
            Check(s.introLock==2,"blue shuttle "+slider+" "+pos[0]+pos[1]);
            Sim(V.zero,V.back,53);AtRest(30);
            pole[0]=-1;
            Sim(V.forward,V.zero,68);AtRest(270);Debug.Log("Return interlock "+slider+" / "+s.introLock);
            Finish(0);
            Sim(V.back,V.zero,25);Sim(V.back,V.forward,11);AtRest(10);Sim(V.left,V.right,96);AtRest(10);
            Check(pos[0].x< -10&&pos[1].x>10,"side exits "+pos[0]+pos[1]);Debug.Log("PASS physical opening, latch, opposite impulses, body contact, collision stop and two carriage transfers");
        }
        int walked;
        // Route check around the actual machine envelopes followed by local
        // PhysX pressure tests. Global routing is distinct from keyboard play.
        void Travel(int i,V goal)
        {
            Physics.SyncTransforms();
            Vector2Int Cell(V v)=>new Vector2Int(Mathf.RoundToInt(v.x),Mathf.RoundToInt(v.z));
            V Point(Vector2Int v)=>new V(v.x,0,v.y);
            bool Safe(V p)=>Floor(p)&&Floor(p+V.right*.27f)&&Floor(p-V.right*.27f)&&Floor(p+V.forward*.27f)&&Floor(p-V.forward*.27f)
                &&!Physics.CheckSphere(Deck(p)+V.up*.51f,.48f,Solids);
            var start=Cell(pos[i]);var finish=Cell(goal);
            var prev=new Dictionary<Vector2Int,Vector2Int>{{start,start}};
            var pending=new Queue<Vector2Int>();pending.Enqueue(start);
            var dirs=new[]{Vector2Int.up,Vector2Int.right,Vector2Int.down,Vector2Int.left};
            while(pending.Count>0&&!prev.ContainsKey(finish))
            {
                var p=pending.Dequeue();
                foreach(var d in dirs)
                {
                    var next=p+d;
                    if(prev.ContainsKey(next)||!Safe(Point(next))||!Floor(Point(p)+Point(d)*.5f))continue;
                    prev[next]=p;pending.Enqueue(next);
                }
            }
            Check(prev.ContainsKey(finish),"unreachable "+goal+" from "+pos[i]);
            for(var v=finish;v!=start;v=prev[v])walked++;
            PutBody(i,goal);
        }
        void RotatePair(int a,int b)
        {
            Travel(0,Seat(0,a));Travel(1,Seat(2,b));pole[0]=1;pole[1]=-1;AtRest();Finish(9);
            AtRest(40);Check(moving<0,"repeat rotation while parked");
        }
        void RunInputs(V left,V right,int frames)
        {
            for(int i=0;i<frames&&workshop>=0;i++)
                Operate(operatorA==0?left:right,operatorA==0?right:left,.02f);
        }
        void SolveControls()
        {
            int j=workshop;
            RunInputs(V.zero,V.zero,20);
            if(j==1)
            {
                bool up=s.step[1]==0;
                RunInputs(up?V.forward:V.back,V.zero,110);
                Check(workshop==1,"hoist needs alignment");
                RunInputs(V.zero,up?V.right:V.left,95);
            }
            if(j==2)
            {
                clockPhase=ClockSide==2?0:ClockSide*1.45f;
                RunInputs(ClockSide==-1?V.left:ClockSide==2?V.back:V.zero,ClockSide==1?V.right:V.zero,1);
            }
            if(j==3)
            {
                bool outbound=s.step[3]==0;
                RunInputs(outbound?V.right:V.left,V.zero,60);
                Check(operatorA==s.step[3],"post swapped seats");
                Check(workshop==3&&aimX==0&&aimY!=0,"alignment requires two axes");
                RunInputs(V.zero,outbound?V.forward:V.back,75);
            }
            if(j==4)
            {
                if(s.step[4]==0)
                {
                    RunInputs(V.forward,V.zero,110);
                    Check(gateL<=.28f&&gateR==0,"independent sluice stop");
                    RunInputs(V.forward,V.forward,130);
                }
                else if(s.step[4]==1)
                {
                    RunInputs(V.zero,V.back,1);Check(strokes==0,"reject wrong pump");
                    for(int k=0;k<6;k++)
                    {
                        RunInputs(V.zero,V.zero,2);
                        RunInputs(k%2==0?V.back:V.zero,k%2==1?V.back:V.zero,2);
                    }
                }
                else
                {
                    RunInputs(V.left,V.back,40);Check(lockDepth==0,"premature brake");
                    for(int k=0;k<240&&!BrakeWindow;k++)RunInputs(V.zero,V.zero,1);
                    RunInputs(V.left,V.back,45);
                }
            }
            if(j==5)
            {
                RunInputs(V.right,V.zero,60);Check(travelGold==4,"yard hold");
                RunInputs(V.right,V.forward,32);float stoppedAt=travelGold;
                RunInputs(V.right,V.zero,25);Check(stoppedAt==travelGold,"brake on lever release");
                RunInputs(V.right,V.forward,115);
                Check(Freight==1,"yard stamp");UndoDispatch();Check(Freight==0,"undo");
                RunInputs(V.zero,V.zero,2);RunInputs(V.right,V.forward,115);
                RunInputs(V.zero,V.zero,2);RunInputs(V.back,V.left,210);
                Check(Freight==2&&s.k==2,"yard exchange");
                RunInputs(V.zero,V.zero,2);RunInputs(V.right,V.forward,175);
            }
            if(j==6)
            {
                if(s.step[6]==0)RunInputs(V.forward,V.forward,75);
                else if(s.step[6]==3)RunInputs(V.right,V.left,75);
                else
                {
                    bool heavy=s.step[6]==2;
                    RunInputs(heavy?V.right:V.left,V.zero,heavy?27:47);
                    Check(workshop==6,"trim needs partner");
                    RunInputs(V.zero,heavy?V.right:V.left,heavy?44:47);
                    RunInputs(V.zero,V.zero,150);
                }
            }
            Check(moving==j,"workshop completion "+j+" step "+s.step[j]+" balance "+Torque+" "+tilt);
        }
        void Play(int j)
        {
            Check(Open(j),"open "+j);
            int count=limits[j]-s.step[j];
            for(int k=0;k<count;k++)
            {
                Task t=Current(j);
                int left=(j==3&&s.step[3]==1||j==1&&s.step[1]==2||j==2&&s.step[2]==1)?1:0;
                Travel(left,Center(j)+t.a);Travel(1-left,Center(j)+t.b);
                pole[left]=t.sign==-1?-1:1;pole[1-left]=t.sign==2?1:-pole[left];phase=t.beat==2?0:t.beat*.78f;
                if(j==8&&s.step[8]==2)
                {
                    pole[1]=-1;AtRest();
                    Sim(V.back,V.zero,21);AtRest(16);
                    Sim(V.forward,V.zero,20);AtRest(25);
                    pole[1]=1;resting[1]=-1;
                }
                AtRest(36);
                if(workshop>=0)SolveControls();
                if(lane>=0)
                {
                    pole[0]=pole[1];Tow(V.forward,V.zero,.1f);Check(rail==0,"release");pole[0]=-pole[1];
                    for(int n=0;lane>=0&&n<260;n++)Tow(Leader==0?Tangent:V.zero,Leader==1?Tangent:V.zero,.05f);
                }
                Finish(j);
            }
            Debug.Log("PASS platform "+names[j]);
        }
        // Enumerate orders without moving the players. Each edge uses Open()
        // and the same direction permutation as a confirmed rotation.
        void CheckOrders()
        {
            var current=s;
            var frontier=new Queue<(string sequence,int[] heads,bool flipped)>();
            var seen=new HashSet<string>();
            var wins=new HashSet<string>();
            bool direct=false;
            frontier.Enqueue(("",new int[3],false));
            while(frontier.Count>0)
            {
                var (sequence,heads,flipped)=frontier.Dequeue();
                if(!seen.Add(sequence+":"+string.Join("",heads)+flipped))continue;
                s=new State{ring=heads};
                s.step[0]=1;
                foreach(char ch in sequence)s.step[ch-'0']=limits[ch-'0'];
                if(flipped)s.step[7]=limits[7];
                if(Open(8))wins.Add(sequence);
                if(!flipped&&Open(7))
                {
                    direct|=heads[1]==2&&heads[2]==2;
                    frontier.Enqueue((sequence,new[]{2,heads[1],heads[2]},true));
                }
                for(int i=1;i<=6;i++)if(!Done(i)&&Open(i))frontier.Enqueue((sequence+i,heads,flipped));
                for(int x=0;x<3;x++)for(int y=0;y<3;y++)
                    if(x!=y&&Done(x+1)&&Done(y+1))frontier.Enqueue((sequence,Turned(heads,x,y),flipped));
            }
            s=current;
            Check(wins.Count==48&&direct,"all 48 orderings and direct flip");
            Debug.Log("PASS platform 48 completion orders, including 022 direct flip (logical search)");
        }

        IEnumerator ReviewShot(string file)
        {
            yield return new WaitForEndOfFrame();
            var frame=ScreenCapture.CaptureScreenshotAsTexture();
            Check(frame!=null,"missing frame "+file);
            try
            {
                bool visible=false;
                for(int y=8;y<frame.height&&!visible;y+=32)
                    for(int x=8;x<frame.width;x+=32)
                        if(frame.GetPixel(x,y).maxColorComponent>.1f){visible=true;break;}
                Check(visible,"blank frame "+file+"; keep the game window visible");
                System.IO.File.WriteAllBytes(file,frame.EncodeToPNG());
            }
            finally { Destroy(frame); }
        }

        void CheckMapOverlap(string label)
        {
            // The 28px badges have separate 34px exclusion zones for labels.
            Check(!mapBadges[0].Overlaps(mapBadges[1]),label+" player badges");
            for(int k=2;k<captions.Count;k++)for(int j=0;j<k;j++)
                Check(!captions[k].Overlaps(captions[j]),label+" overlap "+k+"/"+j);
        }

        IEnumerator MapReview(string path)
        {
            string prefix=path+"north-"+Screen.width+"x"+Screen.height+"-";
            IEnumerator Shot(string name)=>ReviewShot(prefix+name+".png");
            PutBody(0,site[6]-V.right*2);PutBody(1,site[6]+V.right*2);
            map=true;yield return null;
            yield return Shot("map");
            measuringLabels=true;
            int missing=0;
            for(int n=0;n<64;n++)
            {
                for(int k=0;k<3;k++)s.ring[k]=(n>>(2*k))&3;
                ReservePlayers();MapCaptions();
                CheckMapOverlap("north "+n);
                if(captions.Count!=13)missing++;
            }
            measuringLabels=false;
            Array.Clear(s.ring,0,3);
            Check(missing==0,"MAP-01 missing layouts "+missing+"/64");
            Debug.Log("PASS MAP-01 north bridge, 64 orientations at "+Screen.width+"x"+Screen.height);
            int savedHint=hint;
            hint=1;
            PutBody(0,site[6]+V.right*2);PutBody(1,site[6]-V.right*2);
            yield return Shot("swap-help");
            Check(mapBadges[0].x>mapBadges[1].x,"MAP-01 badge order after swap");
            hint=savedHint;map=false;yield return null;
            yield return Shot("near");
            PutBody(0,Seat(0,0));PutBody(1,site[2]+new V(8,0,-2));
            Check(Floor(pos[0])&&Floor(pos[1]),"MAP-01 split positions on deck");
            splitTime=.71f;
            yield return Shot("split");
            Check(cams[1].enabled,"MAP-01 enter split");
            PutBody(1,Seat(0,2));
            splitTime=0;
            yield return Shot("return");
            Check(cams[1].enabled,"MAP-01 split held during approach");
            foreach(var panel in labelPanels)
                Check(panel.box.xMax<=638||panel.box.xMin>=642,"MAP-01 split divider");
            splitTime=1.01f;
            yield return Shot("joined");
            Check(!cams[1].enabled,"MAP-01 leave split");
        }

        // Only used by -platformProof. The live campaign key is never selected here.
        static int proofReload;
        bool journey;
        bool InstantProof=>proof&&!journey;
        readonly bool checkText=Flag("-layoutReview");
        readonly HashSet<(string,int,float)> measuredText=new HashSet<(string,int,float)>();
        void MeasureHudText(string text,float width)
        {
            if(!measuredText.Add((text,style.fontSize,width)))return;
            float actual=style.CalcSize(new GUIContent(text)).x;
            Check(actual<=width+.5f,$"QA-01 text {actual:F1}/{width} [{text}]");
        }
        void Reload(int stage)
        {
            proofReload=stage;
            UnityEngine.SceneManagement.SceneManager.LoadScene("BackPlatform");
        }
        IEnumerator Proof()
        {
            Physics.simulationMode=SimulationMode.Script;
            if(proofReload==0)CheckOrders();
            yield return null;intro=0;zone=0;yield return null;
            string path=System.IO.Path.GetDirectoryName(Application.dataPath)+"/../../Logs/";
            System.IO.Directory.CreateDirectory(path);
            if(Flag("-navigationReview"))
            {
                yield return NavigationReview(path);yield break;
            }
            if(Flag("-journeyReview"))
            {
                yield return JourneyReview(path);yield break;
            }
            if(Flag("-flipReview")||Flag("-trainReview"))
            {
                southPath=path+(Flag("-flipReview")?"flip":"train")+"-"+Screen.width+"x"+Screen.height+"-";
                yield return Flag("-flipReview")?FlipReview():TrainReview();
                yield break;
            }
            if(Array.IndexOf(Environment.GetCommandLineArgs(),"-ringReview")>=0)
            {
                yield return RingReview(path);
                yield break;
            }
            LevelNavigation.CaptureSceneCamera(cams[0],path+"platform-start.png");
            if(Array.IndexOf(Environment.GetCommandLineArgs(),"-captureHud")>=0)yield return LevelNavigation.CaptureFrame(path+"platform-hud.png");
            yield return new WaitForSeconds(.4f);
            Physics.SyncTransforms();OpenDoors();
            if(Array.IndexOf(Environment.GetCommandLineArgs(),"-surfaceReview")>=0)
            {
                yield return SurfaceReview(path);
                yield break;
            }
            map=true;notice=0;yield return null;measuringLabels=true;ReservePlayers();MapCaptions();measuringLabels=false;
            Check(captions.Count==13,"map labels "+captions.Count);
            for(int k=2;k<captions.Count;k++)for(int j=0;j<k;j++)Check(!captions[k].Overlaps(captions[j]),"map overlap");
            Debug.Log("PASS all map labels including north bridge and three ring pointers");map=false;
            if(Array.IndexOf(Environment.GetCommandLineArgs(),"-mapReview")>=0)yield return MapReview(path);
            PutBody(0,Spot(0,-1));PutBody(1,Spot(0,1));pole[0]=1;pole[1]=-1;AtRest(35);
            Check(experiment==1&&pick==0,"first ticket");
            yield return new WaitForSeconds(.8f);
            Check(plungers.Exists(p=>p.small&&p.point==Spot(0,1)&&p.face.enabled&&p.stroke>.9f),"real key depression");
            LevelNavigation.CaptureSceneCamera(cams[0],path+"platform-ticket.png");
            StopExperiment();
            PutBody(0,new V(-16,0,-78));PutBody(1,new V(16,0,-78));AtRest();
            sprint[0]=true;Sim(V.left,V.right,40);
            float fast=vel[0].magnitude,slow=vel[1].magnitude;
            Check(fast>slow*1.65f&&slow>3,"independent sprint "+fast+" / "+slow);
            sprint[0]=false;AtRest(24);Check(vel[0].magnitude<.4f,"sprint braking");
            Debug.Log("PASS sprint "+fast+" / "+slow);
            PutBody(0,new V(-18,0,-78));PutBody(1,new V(-13,0,-79));AtRest();
            yield return null;
            LevelNavigation.CaptureSceneCamera(cams[0],path+"platform-arc.png");
            PutBody(0,new V(73,0,-2));PutBody(1,new V(81,0,-.3f));AtRest();
            sprint[0]=sprint[1]=true;Sim(V.left,V.forward,62);
            Check(pos[0].x<68&&bodies[0].position.y>5,"sprint ascent "+bodies[0].position);
            Check(pos[1].z>2&&pos[1].z<2.8f,"sprint port collision "+bodies[1].position);
            sprint[0]=sprint[1]=false;
            Debug.Log("PASS sprint ascent and return port stop");
            PutBody(0,new V(71,0,-2));PutBody(1,new V(75,0,1));AtRest(15);Interact();yield return null;
            LevelNavigation.CaptureSceneCamera(cams[0],path+"platform-slope.png");
            Travel(0,site[1]+tasks[1][0].a);Travel(1,site[1]+tasks[1][0].b);Interact();yield return null;
            LevelNavigation.CaptureSceneCamera(cams[0],path+"platform-west.png");
            pole[0]=1;pole[1]=-1;AtRest(35);Check(workshop==1,"hoist start");
            RunInputs(V.zero,V.zero,20);RunInputs(V.forward,V.right,45);yield return null;
            Check(lift.position.y>1&&lift.position.y<2&&bodies[1].position.y>2,"lift motion");
            LevelNavigation.CaptureSceneCamera(cams[0],path+"platform-lift.png");
            RestartPuzzle(1);
            Check(workshop<0&&moving<0&&!heldByMachine&&LoadHeight==0,"stop and restore hoist");
            Check(s.step[1]==0&&Done(0)&&s.home[0]==1&&s.home[1]==1,"local reset");
            Debug.Log("PASS hoist in motion and local restart");
            Play(1);
            Travel(0,site[2]+tasks[2][0].a);Travel(1,site[2]+tasks[2][0].b);Interact();yield return null;
            LevelNavigation.CaptureSceneCamera(cams[0],path+"platform-clock.png");
            pole[0]=1;pole[1]=-1;AtRest(25);Check(workshop==2,"clock engagement");
            RunInputs(V.zero,V.zero,20);clockPhase=1.57f;RunInputs(V.left,V.zero,1);
            Check(moving<0&&miss>0,"early stroke rejected");
            clockPhase=-1.45f;yield return null;
            LevelNavigation.CaptureSceneCamera(cams[0],path+"platform-strike.png");
            SolveControls();Finish(2);
            Debug.Log("PASS clock early stroke rejected, retry on left swing");
            Play(2);RotatePair(1,0);
            Travel(0,site[4]+tasks[4][0].a);Travel(1,site[4]+tasks[4][0].b);Interact();yield return null;
            LevelNavigation.CaptureSceneCamera(cams[0],path+"platform-channel.png");
            pole[0]=1;pole[1]=-1;AtRest(30);Check(workshop==4,"canal start");
            RunInputs(V.zero,V.zero,18);RunInputs(V.forward,V.forward,72);
            yield return new WaitForSeconds(.75f);
            LevelNavigation.CaptureSceneCamera(cams[0],path+"platform-gate.png");
            RestartPuzzle(4);Play(4);
            Travel(0,site[3]+tasks[3][0].a);Travel(1,site[3]+tasks[3][0].b);Interact();yield return null;
            LevelNavigation.CaptureSceneCamera(cams[0],path+"platform-post.png");
            pole[0]=1;pole[1]=-1;AtRest(30);Check(workshop==3,"post engagement");
            RunInputs(V.zero,V.zero,20);yield return new WaitForSeconds(.5f);
            LevelNavigation.CaptureSceneCamera(cams[0],path+"platform-aim.png");
            SolveControls();timer=duration*.536f;yield return new WaitForSeconds(.5f);
            Check(Dist(parcel.position,ports[0].position)<.25f,"tube through ring "+parcel.position+" "+ports[0].position);
            LevelNavigation.CaptureSceneCamera(cams[0],path+"platform-send.png");
            Finish(3);Play(3);Debug.Log("PASS post ring clearance and swapped roles");
            RotatePair(2,0);RotatePair(2,1);Travel(0,site[6]+Current(6).a);Travel(1,site[6]+Current(6).b);
            pole[0]=-1;pole[1]=1;AtRest(24);Check(workshop==6,"trim start");SolveControls();Finish(6);
            yield return new WaitForSeconds(.65f);
            LevelNavigation.CaptureSceneCamera(cams[0],path+"platform-beam.png");
            Play(6);RotatePair(1,0);RotatePair(2,0);
            Check(Open(5),"yard");
            Travel(1,site[5]+Current(5).a);Travel(0,site[5]+Current(5).b);
            pole[0]=1;pole[1]=-1;AtRest(32);
            Check(workshop==5&&operatorA==1,"yard roles");RunInputs(V.zero,V.zero,18);
            RunInputs(V.right,V.forward,63);
            yield return new WaitForSeconds(.8f);
            LevelNavigation.CaptureSceneCamera(cams[0],path+"platform-freight.png");
            StartBridge(5);SolveControls();
            Check(JsonUtility.FromJson<State>(PlayerPrefs.GetString(Key)).k==2,"stable yard before bridge");
            Finish(5);
            for(int j=4;j<=6;j++)for(int side=-1;side<=1;side+=2)
            {
                V at=site[j]+V.Cross(V.up,site[j].normalized)*side*8.75f;
                Check(Floor(at)&&Physics.Raycast(Deck(at)+V.up,V.down,1.15f,1),"bridge deck "+j);
            }
            Debug.Log("PASS both new walkways on all three bridges");Debug.Log("PASS platform 无字编组场 switch, brake, undo, handoff");map=true;yield return null;
            LevelNavigation.CaptureSceneCamera(cams[0],path+"platform-map.png");
            yield return new WaitForSeconds(.4f);map=false;
            Play(7);Load();Check(Done(7)&&s.ring[0]==2,"reload");yield return null;
            LevelNavigation.CaptureSceneCamera(cams[0],path+"platform-flipped.png");RotatePair(1,2);Travel(0,V.left*4);Travel(1,V.right*4);Interact();yield return null;
            LevelNavigation.CaptureSceneCamera(cams[0],path+"platform-train.png");Play(8);
            Check(ended&&s.won&&s.items==0,"finish");yield return null;
            LevelNavigation.CaptureSceneCamera(cams[0],path+"platform-end.png");
            ExploreAgain();AtRest(40);
            Check(!ended&&moving<0&&s.won,"resume exploration after first ending");
            for(int i=0;i<7;i++)
            {
                Travel(0,Spot(i,-1));Travel(1,Spot(i,1));pole[0]=1;pole[1]=i%2==0?-1:1;AtRest(42);
                Check(pick==i&&experiment==1,"start keepsake "+i+" experiment "+experiment+" active "+pick+" pos "+pos[0]+pos[1]+" body "+bodies[0].position+bodies[1].position+" rests "+resting[0]+"/"+resting[1]+" zone "+zone+" states "+grounded[0]+grounded[1]+" hint "+message);
                switch(i)
                {
                    case 0:Travel(0,Spot(i,1));Travel(1,Spot(i,-1));AtRest();break;
                    case 1:pole[1]=-1;resting[1]=-1;AtRest();break;
                    case 2:phase=1.57f;resting[1]=-1;AtRest();break;
                    case 3:resting[1]=-1;AtRest();pole[0]=-1;resting[0]=-1;AtRest();break;
                    case 4:Travel(1,Gauge);resting[1]=-1;AtRest();break;
                    case 5:resting[0]=-1;AtRest();resting[1]=-1;AtRest();break;
                    case 6:pole[0]=-1;pole[1]=1;resting[1]=-1;AtRest();break;
                }
                Check((s.items&(1<<i))!=0,"keepsake "+i);
            }
            Load();Check(s.items==127&&s.won,"collectibles");
            Refresh();yield return null;
            Play(8);
            Check(ended&&s.items==127&&s.won,"return to train with all seven items");
            endTime=4.5f;yield return null;
            if(Flag("-mapReview"))yield return ReviewShot(path+"platform-full-ending.png");
            ExploreAgain();AtRest(25);Load();
            Check(!ended&&s.items==127&&s.won&&s.step[8]==0,"full ending saved");
            Debug.Log("PASS TRAIN-01 collect seven, reload, board again and resume");
            string saved=PlayerPrefs.GetString(Key);
            for(int demo=1;demo<=6;demo++)
            {
                practice=demo;Load();
                Check(s.home[0]==demo&&s.home[1]==demo&&Done(0)&&Open(demo)&&!Done(demo)&&s.items==0,"practice start");
                s.step[demo]=limits[demo];Save();
                Check(PlayerPrefs.GetString(Key)==saved,"practice save isolation");
            }
            for(int stage=0;stage<3;stage++)
            {
                practice=5;Load();undo.Clear();
                s.k=stage==0?0:stage==1?2:4;s.p=stage==0?5:stage==1?3:1;
                s.stamp=stage>0;s.driver=stage==0?-1:1;
                s=JsonUtility.FromJson<State>(JsonUtility.ToJson(s));
                Engage(5,stage%2);RunInputs(V.zero,V.zero,22);
                Check(Freight==stage,"legacy freight stage");
                if(stage==0){RunInputs(V.right,V.forward,90);RunInputs(V.zero,V.zero,42);}
                if(stage<2){RunInputs(V.back,V.left,190);RunInputs(V.zero,V.zero,42);}
                RunInputs(V.right,V.forward,140);Finish(5);
                Check(Done(5)&&s.k==5&&s.p==1&&PlayerPrefs.GetString(Key)==saved,"legacy dispatch");
            }
            Debug.Log("PASS resumed three legacy freight states");
            practice=0;Load();Check(s.items==127&&s.won,"campaign resume");
            Debug.Log("PASS six practice entries and campaign isolation");
            Debug.Log("PASS platform campaign, save, seven items, route search "+walked+" grid edges");PlayerPrefs.DeleteKey(Key);Application.Quit(0);
        }
    }
}
