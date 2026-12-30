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
        Sky sky;
        sealed partial class Sky
        {
            readonly BackPlatform b;
            public Sky(BackPlatform host){b=host;}
            [Serializable] sealed class Run
            {
                public int stage,progress;
                public int[] heading={3,3,1};
                public bool ticket;
            }
            Run run=new Run();
            int stage=>run.stage;
            static readonly int[] locks={2,6,11}, directions={2,1,0};
            static readonly int[] practiceIds={1,4,5,10,8,9};
            static readonly KeyCode[] practiceKeys={KeyCode.F2,KeyCode.F3,KeyCode.F4,KeyCode.F9,KeyCode.F10,KeyCode.F11};
            static readonly V C=new V(0,0,134);
            static V At(float radius,float angle)=>C+Quaternion.Euler(0,angle,0)*V.forward*radius;
            static readonly V[] P={
                V.zero,At(108,192),At(108,180),At(77,180),At(77,154),At(77,121),
                At(77,90),At(46,90),At(46,75),At(46,45),At(46,15),At(46,0),C+V.forward*7,C,C};
            static readonly string[] titles={"南站短驳","退信局","南桥对接","南桥","钟摆房","回油塔","东桥对接","东桥","弧轨井","悬钟长桥","逆流渠","北桥对接","北桥","通天电梯","地面"};
            static int practiceRequest;
            int practice,ask;
            bool proof=>b.proof;
            bool trial=>b.trial;
            string key=>proof?"SkyLift.Check":trial?"SkyLift.Trial.2":"SkyLift.Save.1";
            LastTrain station,rooms;
            bool loading,help,won,diagram;
            float opening,overview,wait,elapsed,flash;
            string note="";
            readonly bool[] flips=new bool[2],jumped=new bool[2];
            V[] pos=>b.pos;
            Rigidbody[] rb=>b.bodies;
            int[] poles=>b.pole;
            static V X(float x,float z,float y=0)=>new V(x,y,z);
            static V U(float y)=>V.up*y;
            static float D(V a,V c)=>MagnetRules.Distance(a,c);
            static float Ease(float n)=>SmoothStep(0,1,Clamp01(n));
            int Gate=>Array.IndexOf(locks,stage);
            int Home=>stage==14?13:stage==3||stage==7||stage==12?stage-1:stage;
            bool Paused=>loading||opening>0||ask!=0||overview>0||wait>0||diagram||won;
            void Say(string msg,int frequency=440,float duration=2)
            {note=msg;flash=duration;b.Tone(frequency);}
            void Save()
            {
                if(practice!=0)return;
                PlayerPrefs.SetString(key,JsonUtility.ToJson(run));
                PlayerPrefs.Save();
            }
            void Read()
            {
                if(practice==15){
                    JsonUtility.FromJsonOverwrite(PlayerPrefs.GetString(key,"{}"),run);run.stage=0;return;
                }
                if(practice>0)
                {
                    run.stage=practice;
                    for(int k=0;k<3;k++)if(stage>locks[k])run.heading[k]=directions[k];
                }
                else if(PlayerPrefs.HasKey(key))
                {
                    try{JsonUtility.FromJsonOverwrite(PlayerPrefs.GetString(key),run);}
                    catch(ArgumentException){run=new Run();}
                    if(stage<0||stage>14||run.heading==null||run.heading.Length!=3)run=new Run();
                    if(stage==14){run.stage=13;won=true;}
                }
            }
            public void Boot()
            {
                b.proof=Flag("-platformProof");b.trial=Flag("-platformTrial");
                practice=practiceRequest;practiceRequest=0;
                if(proof&&!resumeCheck)PlayerPrefs.DeleteKey(key);
                Read();
                b.s.step[0]=1;
                b.StationLight(); Enamel(); b.font=LevelNavigation.FindChineseFont();
                b.speaker=b.gameObject.AddComponent<AudioSource>();
                BuildMap();StartSteam();InitMix();
                InitCameras();
                for(int i=0;i<2;i++)b.CreateBody(i);
                loading=true;
                for(int i=0;i<2;i++){b.ball[i].gameObject.SetActive(false);b.halo[i].gameObject.SetActive(false);}
                LastTrain.LiftRequest=()=>run.ticket;
                b.StartCoroutine(LoadStation());
                if(proof)b.StartCoroutine(Checks());
            }
            IEnumerator LoadStation()
            {
                yield return SceneManager.LoadSceneAsync("LastTrain",LoadSceneMode.Additive);
                station=LastTrain.Station;
                if(!station){Debug.LogError("Missing station");yield break;}
                station.PrepareLift(P[1],P[8],Basis(1),Basis(8));
                loading=false;
                if(stage>0)
                {
                    for(int i=0;i<2;i++){b.ball[i].gameObject.SetActive(true);b.halo[i].gameObject.SetActive(true);}
                    Transfer();ResetLocal(true);yield break;
                }
                opening=proof?0:IntroLength;
                Time.timeScale=opening>0?0:1;
                b.Tone(880);
            }
            public void Dispose()
            {
                LastTrain.LiftRequest=null;LastTrain.Station=null;
                if(iron)UnityEngine.Object.Destroy(iron);
                if(vapour)UnityEngine.Object.Destroy(vapour);
                foreach(var m in fields)if(m)UnityEngine.Object.Destroy(m);
                Time.timeScale=1;
            }
            void Transfer()
            {
                rooms=station;station=null;LastTrain.Station=null;
                rooms.TransferRooms(P[1],P[8],Basis(1),Basis(8),rb,stage,run.progress);
            }
            void Dock()
            {
                for(int i=0;i<2;i++)
                {
                    V p=station.StationBall(i);
                    poles[i]=station.StationPole(i);
                    b.ball[i].gameObject.SetActive(true);b.halo[i].gameObject.SetActive(true);
                    Place(i,X(p.x,p.z));
                }
                coachRail=station.ReleaseCoach(dock);
                Transfer();
                Strike(lockBar,.82f);Strike(vent,.52f);
                arrival=0;dock.gameObject.SetActive(true);ArrivalStep(0);
                Say("已靠岸   /   渡板伸出后，沿金色电缆向左走",740,3);
            }
            void Place(int i,V p)
            {
                var body=rb[i]; body.isKinematic=false;
                body.linearVelocity=body.angularVelocity=V.zero;
                body.position=p+U(.5f);pos[i]=body.position;
                b.drive[i]=V.zero;b.grounded[i]=false;
                b.leap[i]=flips[i]=false;
            }
            void Reload(int id=0)
            {
                practiceRequest=id;Time.timeScale=1;
                SceneManager.LoadScene("BackPlatform");
            }
            void ResetLocal(bool first=false)
            {
                if(station){Reload(practice);return;}
                if(!first&&stage==0){Reload();return;}
                int h=Home;
                for(int i=0;i<2;i++)
                {
                    poles[i]=i==0?1:-1;
                    V spawn=P[h]+X(i*3-1.5f,-3.5f);
                    if(h==13)spawn=C+X(i*2-1,6);
                    if(h==11)spawn=P[h]+X(i*3-1.5f,3);
                    if(h==8)spawn=P[8]+X(i*9.34f-4.67f,-3.25f);
                    if(h==1)spawn=P[1]+X(-4,i*6.82f-3.41f);
                    if(h==9)spawn=P[9]+X(i*6-3,-2);
                    Place(i,P[h]+Basis(h)*(spawn-P[h]));
                }
                b.coupled=false;b.surge=b.cooldown=0;
                if(stage==13)descent=0;
                ResetMachines();ResetSpans();ResetCab();
                // BuildMap also resets bridge visuals, before either ball exists.
                if(Gate>=0)BeginConnection();
                if(rooms)rooms.ResetRooms(rb,stage,run.progress);
                SetFields(false);
                if(!first)Say("回到当前检查点，已完成的轮次保留");
            }
            void Next()
            {
                if(stage!=13)
                {
                    Strike(lockBar,.77f);
                    for(int i=0;i<2;i++)Pulse(pos[i],Warm,1.9f,19);
                }
                if(practice!=0){won=true;b.Tone(988);return;}
                run.stage++;run.progress=0;Save();
                Say(titles[stage-1]+"完成    /    前往"+titles[stage],880,2.1f);
                if(stage==13)descent=3;
                if(Gate>=0)BeginConnection();
                if(stage==14)won=true;
                ResetGuide();
            }
            void ProgressMark(int value)
            {
                run.progress=value;Save();b.Tone(784);Strike(latch);
                for(int i=0;i<2;i++)Pulse(pos[i],Warm,1.34f,9);
            }
            public void InputStep()
            {
                if(loading)return;
                float dt=Min(.06f,Time.unscaledDeltaTime);
                bool Key(KeyCode k)=>Input.GetKeyDown(k);
                if(!proof)
                {
                    if(ask!=0)
                    {
                        if(Key(KeyCode.Y))
                        {
                            if(ask==2){PlayerPrefs.DeleteKey(key);PlayerPrefs.Save();Reload();return;}
                            ask=0;ResetLocal();
                        }
                        else if(Key(KeyCode.Escape))ask=0;
                    }
                    else if(Key(KeyCode.Escape))
                    {
                        if(diagram)diagram=false;
                        else if(practice>0)Reload();
                        else {Time.timeScale=1;LevelNavigation.ReturnToLevels();}
                        return;
                    }
                    else if(opening>0){if(LevelNavigation.Confirm)opening=0;}
                    else
                    {
                        for(int i=0;i<6;i++)if(Key(practiceKeys[i])){Reload(practiceIds[i]);return;}
                        if(Key(KeyCode.F6)){if(practice>0){Reload(practice);return;}if(!won)ask=1;}
                        if(Key(KeyCode.F8)&&practice==0)ask=2;
                        if(Key(KeyCode.H))help=!help;
                        if(Key(KeyCode.M))LevelNavigation.Muted=!LevelNavigation.Muted;
                        if(Key(KeyCode.Tab)&&!won&&ride==0)diagram=!diagram;
                        if(won)
                        {
                            if(practice==0&&Key(KeyCode.Alpha3)){Time.timeScale=1;SceneManager.LoadScene("SampleScene");return;}
                            if(LevelNavigation.Confirm){if(practice>0)Reload();else {Time.timeScale=1;LevelNavigation.ReturnToLevels();}return;}
                            if(Key(KeyCode.L)&&practice==0){won=false;ResetLocal();return;}
                            if(Key(KeyCode.T)&&practice==0){Reload(15);return;}
                        }
                        if(Gate<0&&(Key(KeyCode.R)||Key(KeyCode.P))&&!won&&!Paused&&stage>0&&ride==0)ResetLocal();
                        if(stage==10&&Key(KeyCode.G)&&failures>=3)slow=!slow;
                    }
                    opening=Max(0,opening-dt);
                    float prior=overview;
                    bool held=Input.GetKey(KeyCode.V)&&!won&&opening<=0&&!diagram&&ask==0&&ride==0;
                    overview=MoveTowards(overview,held?1:0,dt/(held?.65f:.45f));
                    if(prior>0&&overview==0)wait=.55f;
                    wait=Max(0,wait-dt);
                    Time.timeScale=Paused?0:1;
                    if(Paused||Gate>=0){Array.Clear(flips,0,2);Array.Clear(b.leap,0,2);return;}
                    if(station){station.StationKeys();return;}
                    for(int i=0;i<2;i++)
                    {
                        b.drive[i]=(i==0?X(Axis(KeyCode.D,KeyCode.A),Axis(KeyCode.W,KeyCode.S)):
                            X(Axis(KeyCode.RightArrow,KeyCode.LeftArrow),Axis(KeyCode.UpArrow,KeyCode.DownArrow))).normalized;
                        b.drive[i]=Quaternion.Euler(0,controlYaw,0)*b.drive[i];
                        b.sprint[i]=i==0?Input.GetKey(KeyCode.LeftShift):Input.GetKey(KeyCode.Slash)||Input.GetKey(KeyCode.Keypad1);
                        b.leap[i]|=i==0?Key(KeyCode.Space):Key(KeyCode.RightControl)||Key(KeyCode.Keypad0);
                        flips[i]|=Key(i==0?KeyCode.Q:KeyCode.RightShift);
                    }
                }
            }
            public void PhysicsTick()
            {
                if(Paused)return;
                float dt=Time.fixedDeltaTime;
                elapsed+=dt;flash-=dt;AnimateTransmission(dt);
                if(station)
                {
                    station.StationTick();
                    if(station.HasCopper&&!run.ticket)
                    {
                        run.ticket=true;
                        if(practice==15)
                        {
                            var original=JsonUtility.FromJson<Run>(PlayerPrefs.GetString(key));
                            original.ticket=true;PlayerPrefs.SetString(key,JsonUtility.ToJson(original));PlayerPrefs.Save();
                        }
                        else Save();
                    }
                    if(station.Travel>3.92f){if(practice==15){Reload();return;}Dock();}
                    return;
                }
                for(int i=0;i<2;i++)
                {
                    var body=rb[i];pos[i]=body.position;b.vel[i]=body.linearVelocity;
                    if(pos[i].y< -3|| (ride>0&&pos[i].y<cab.position.y-3)){ResetLocal();return;}
                    b.floorNormal[i]=V.up;
                    b.grounded[i]=!body.isKinematic&&body.linearVelocity.y<.5f&&Physics.SphereCast(pos[i],.39f,V.down,out _, .18f,1,QueryTriggerInteraction.Ignore);
                    if(flips[i]&&(!body.isKinematic||shot==1)){poles[i]*=-1;b.Tone(poles[i]>0?660:440,.12f);
                        Strike(latch,.66f);Pulse(pos[i],poles[i]>0?b.red:b.blue,1.61f,10);}
                    jumped[i]=b.leap[i]&&b.grounded[i];
                    if(jumped[i]){body.linearVelocity=MagnetRules.Planar(body.linearVelocity)+U(4.07f);b.grounded[i]=false;b.Tone(510,.12f);}
                    b.leap[i]=false;
                }
                if(stage==0)ArrivalStep(dt);
                else if(Gate>=0){Connect(dt);return;}
                else if(stage==3||stage==7||stage==12)
                {
                    if(D(pos[0],P[stage])<7&&D(pos[1],P[stage])<7&&b.grounded[0]&&b.grounded[1])Next();
                }
                else if(stage==13)CabStep(dt);
                else MachineStep(dt);
                if(!rb[0].isKinematic&&!rb[1].isKinematic)b.PairDrive(dt);
                flips[0]=flips[1]=false;
            }
        }
    }
}
