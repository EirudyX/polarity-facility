using System;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using V = UnityEngine.Vector3;

namespace PolarityFacility
{
    public sealed partial class BackPlatform : MonoBehaviour
    {
        [Serializable] class State
        {
            public int[] ring=new int[3], step=new int[9], home=new int[2];
            public int introLock,first=-1,flipLeft,trainLeft;
            public int items, k=1, p=4, driver=-1;
            public bool stamp, won;
        }
        State s=new State();
        static readonly V[] site={new V(0,0,-80),new V(-80,0,0),new V(0,0,80),new V(80,0,0),
            new V(-52,0,0),new V(34,0,0),new V(0,0,43),new V(0,0,-80),V.zero};
        static readonly string[] names={"候车厅","吊秤坞","摆钟房","回邮塔","逆流渠","无字编组场","悬钟长桥","南站翻面","接车"};
        static readonly string[] ringName={"外","中","内"};
        static readonly int[] limits={1,4,5,2,3,1,4,2,4};
        static readonly int[] radius={61,43,25};
        readonly V[] pos=new V[2], vel=new V[2];
        readonly int[] pole={1,-1}, seat={-1,-1}, ready={-1,-1};
        readonly bool[] press=new bool[2], retry=new bool[2];

        int zone=-1, hint, moving=-1, lower=-1, lane=-1, pick=-1;
        float mailTime, timer, duration, phase, notice, splitTime, rail, endTime, intro;
        string message="";
        bool mailMiss,split, proof, ended, resetAsk, map, book;
        static int nextPractice;
        int practice;
        void SwitchPractice(int id)
        {
            nextPractice=id;
            UnityEngine.SceneManagement.SceneManager.LoadScene("BackPlatform");
        }
        // Manual playtests may be resumed without touching either the campaign
        // or the disposable automated replay. Practice scenes still skip Save.
        bool trial;
        static string SaveSlot(bool automated,bool playtest)=>
            automated?"BackPlatform.Proof":playtest?"BackPlatform.Trial.1":"BackPlatform.Save.1";
        string Key=>SaveSlot(proof,trial);
        bool Done(int i)=>s.step[i]>=limits[i];
        bool Pair=>pole[0]!=pole[1];
        static float Dist(V a,V b)=>V.Distance(a,b);
        static V Dir(int i)=>Quaternion.Euler(0,i*90,0)*V.forward;
        static float Height(V v)
        {
            float r=v.magnitude;
            // The four control decks are planar across the slope.
            float across=Min(Abs(v.x),Abs(v.z));
            float along=Max(Abs(v.x),Abs(v.z));
            if(v.z< -64&&Abs(v.x)<9)return Clamp01((71+v.z)/7)*8;
            if(r>=64)
            {
                float run=Lerp(along,r,SmoothStep(0,1,InverseLerp(7,10,across)));
                return Clamp01((75-run)/11)*8;
            }
            if(r>22)r=Lerp(along,r,SmoothStep(0,1,InverseLerp(9.5f,12,across)));
            if(r>=58)return 8;
            if(r>=46)return 8+(58-r)/2;
            if(r>=40)return 14;
            if(r>=28)return 14+(40-r)/2;
            if(r>=22)return 20;
            return 20+Clamp01((22-r)/10)*2;
        }
        static V Ground(V v)=>v+V.up*Height(v);
        bool Aligned(int i,int[] r)
        {
            switch(i)
            {
                case 4:return Done(1)&&Done(2)&&r[0]==3&&r[1]==1;
                case 5:return Done(2)&&Done(3)&&r[1]==1&&r[2]==3;
                case 6:return Done(1)&&Done(3)&&r[0]==2&&r[2]==2;
                case 7:return Done(4)&&Done(5)&&Done(6)&&r[0]==0;
                case 8:return Done(7)&&r[0]==2&&r[1]==2&&r[2]==2;
                default:return true;
            }
        }
        bool Open(int i)=>Done(i)||Aligned(i,s.ring);
        void Save()
        {
            if(practice!=0)return;
            PlayerPrefs.SetString(Key,JsonUtility.ToJson(s));
            PlayerPrefs.Save();
        }
        void Load()
        {
            s=new State();
            if(practice>0)
            {
                s.step[0]=1;
                s.home[0]=s.home[1]=practice;
                if(practice>=4)
                {
                    for(int j=1;j<=3;j++)s.step[j]=limits[j];
                    s.ring=practice==4?new[]{3,1,0}:practice==5?new[]{0,1,3}:new[]{2,0,2};
                }
            }
            else if(PlayerPrefs.HasKey(Key))
            {
                try{JsonUtility.FromJsonOverwrite(PlayerPrefs.GetString(Key),s);}
                catch(ArgumentException){s=new State();Debug.LogWarning("BackPlatform save could not be loaded.");}
            }
            if(s.step==null||s.step.Length!=9||s.ring==null||s.ring.Length!=3||s.home==null||s.home.Length!=2)s=new State();
            for(int j=0;j<9;j++)s.step[j]=Clamp(s.step[j],0,limits[j]-(j==8?1:0));
            for(int j=0;j<3;j++)s.ring[j]=Clamp(s.ring[j],0,3);
            if(s.k>=5&&!Done(5))s.k=4;
            for(int i=0;i<2;i++) Respawn(i);
            intro=0;firstHolder=s.first;slider=s.introLock==2?2.65f:0;
        }
        void Respawn(int i)
        {
            int h=Clamp(s.home[i],0,8);
            V spot=Center(Open(h)?h:0)+V.right*(i*4-2);
            if(!Done(0))spot=LineCenter+new V(i==0?-1.39f:1.39f,0,0);
            else if(h==8&&Open(8))spot=TrainLanding(s.step[8],i,s.trainLeft==1?1:0);
            else if(h==7&&Done(7))spot=FlipLanding(i,s.flipLeft==1?1:0);
            else if(h==0||h==7)spot+=V.back*4;
            else if(h>=4&&h<=6)spot+=V.back*3;
            if(bodies[0])spot=ClearSpawn(i,spot);
            PutBody(i,spot);
        }
        void Awake()
        {
            if(!Flag("-legacyPlatform")){sky=new Sky(this);sky.Boot();return;}
            proof=Flag("-platformProof");
            trial=Flag("-platformTrial");
            if(proof&&proofReload==0)PlayerPrefs.DeleteKey(Key);
            practice=nextPractice;nextPractice=0;
            Load(); Build(); Refresh();
            for(int i=0;i<2;i++)PutBody(i,pos[i]);
            if(proof)StartCoroutine(Proof());
        }
        void Tell(string text){message=text;notice=3;Tone(330);}
        void Cancel(){ready[0]=ready[1]=-1;}
        void Motion(int id,float time)
        {
            if(id!=5)Save(); // The final yard stroke is tentative until the car is secured.
            notice=0;moving=id;MachineControl(true);duration=timer=id>=4&&id<=6&&s.step[id]+1==limits[id]?Max(2.1f,time):time;Tone(147,.65f);
        }
        float Progress=>SmoothStep(0,1,1-timer/duration);
        static int[] Turned(int[] heads,int clockwise,int reverse)
        {
            int[] next=(int[])heads.Clone();
            next[clockwise]=(heads[clockwise]+1)%4;
            next[reverse]=(heads[reverse]+3)%4;
            return next;
        }
        void Commit()
        {
            int j=moving; moving=-1;
            if(relay&&j==8)ExitRail();
            if(j==9)
            {
                s.ring=turnHeads;turnHeads=null;
                // Release at the center of the bevel. On the south grade an
                // edge contact otherwise slides off even with both keys up.
                for(int i=0;i<2;i++)pos[i]=parkedCenters[i];
                turnRoute=Route();
                Cancel();Tell("转环停稳   /   "+turnRoute);
            }
            else
            {
                if(j==1&&s.step[1]==0){int rider=pole[0]<0?0:1;pos[rider]=site[1]+new V(5,0,4);vel[rider]=V.zero;}
                if(j==1&&s.step[1]==2){int rider=pole[0]>0?0:1;pos[rider]=site[1]+new V(4,0,-3);}
                if(j==7&&s.step[7]==1)SeatFlip();
                if(j==8)
                {
                    if(s.step[8]<2||s.step[8]==3)s.trainLeft=rideLeft;
                    if(s.step[8]>=2)paper=needle=0;
                }
                if(j==8&&s.step[8]==3)
                {
                    ended=s.won=true;endTime=0;s.step[8]=0;
                    s.home[0]=s.home[1]=8;
                }
                else
                {
                    s.step[j]++;
                    if(Done(j))Tell(names[j]+"   /   "+(j<4&&j>0?ringName[j-1]+"环已释放":j==7?"02 站台已升起":j==0?"环廊开放":"桥已接通"));
                }
                for(int i=0;i<2;i++)
                {
                    s.home[i]=j;
                    if(j==8&&!ended&&s.step[8]<3)pos[i]=TrainLanding(s.step[8],i,rideLeft);
                }
                lower=lane=-1;rail=0;Cancel();
            }
            Save();Refresh();TickMachinery();DrawEntrance();
            if(j==7&&Done(7))Tell(Open(8)?"02 面已锁定。穿过上方护栏中间的缺口，沿直轨到井心接车。":"02 面已锁定。从上方护栏中间穿过，再分开压盘，让三环都朝南。");
            if(!ended)MachineControl(false);
            Tone(784);
        }
        static bool Down(KeyCode key)=>Input.GetKeyDown(key);
        static float Axis(KeyCode a,KeyCode b)=>(Input.GetKey(a)?1:0)-(Input.GetKey(b)?1:0);
        int localReset=-1;
        float restartFade;
        void RestartPuzzle(int j)
        {
            if(j<0||j>8||Done(j)||!Open(j))return;
            ExitRail();StopExperiment();Cancel();
            EndControls();s.step[j]=0;mailTime=0;paper=needle=0;
            if(j==6)ResetTrim();
            if(j==0){hits=s.introLock=0;firstHolder=s.first=-1;slider=sliderRate=impulseTime=0;}
            if(j==5){s.k=1;s.p=4;s.driver=-1;s.stamp=false;undo.Clear();}
            MachineControl(false);Refresh();TickMachinery();DrawEntrance();
            Physics.SyncTransforms();
            for(int i=0;i<2;i++)
            {
                pole[i]=i==0?1:-1;retry[i]=leap[i]=false;drive[i]=V.zero;
                s.home[i]=j;Respawn(i);
            }
            hint=0;zone=j;Save();Tell(names[j]+" 已重新开始。其他地点和收藏保留。");
        }
        // The navigation proof supplies key edges here and follows the very
        // same scene transitions. Movement still uses Unity's live axes.
        static readonly Func<KeyCode,bool> pressed=Down;
        bool Navigation(Func<KeyCode,bool> down)
        {
            if(resetAsk)
            {
                if(down(KeyCode.Y)&&localReset>=0)
                {
                    resetAsk=false;restartFade=1;RestartPuzzle(localReset);localReset=-1;
                }
                else if(down(KeyCode.Y)){PlayerPrefs.DeleteKey(Key);UnityEngine.SceneManagement.SceneManager.LoadScene("BackPlatform");}
                else if(down(KeyCode.Escape))resetAsk=false;
                return true;
            }
            if(down(KeyCode.Escape))
            {
                if(practice>0)SwitchPractice(0);else LevelNavigation.ReturnToLevels();
                return true;
            }
            if(down(KeyCode.F9)||down(KeyCode.F10)||down(KeyCode.F11))
            {SwitchPractice(down(KeyCode.F9)?4:down(KeyCode.F10)?5:6);return true;}
            if(down(KeyCode.F2)||down(KeyCode.F3)||down(KeyCode.F4))
            {SwitchPractice(down(KeyCode.F2)?1:down(KeyCode.F3)?2:3);return true;}
            if(ended||moving>=0)return false;
            if(down(KeyCode.M))LevelNavigation.Muted=!LevelNavigation.Muted;
            if(practice==0&&down(KeyCode.F8)){localReset=-1;resetAsk=true;return true;}
            if(!down(KeyCode.F6))return false;
            if(practice>0)SwitchPractice(practice);
            else if(zone<0||zone>8||Done(zone)||!Open(zone))Tell("先滚到一个还没完成的机关附近，再按 F6。");
            else {localReset=zone;resetAsk=true;}
            return true;
        }
        bool Regroup(bool a,bool b)
        {
            if(a)retry[0]=!retry[0];
            if(b)retry[1]=!retry[1];
            if(!retry[0]||!retry[1])return false;
            int h=zone>=0&&zone<9&&Open(zone)?zone:s.home[0];
            for(int i=0;i<2;i++){retry[i]=false;s.home[i]=h;Respawn(i);}
            EndControls();StopExperiment();ExitRail();MachineControl(false);Tell("已回到 "+names[h]);return true;
        }
        void Update()
        {
            if(sky!=null){sky.InputStep();return;}
            float dt=Min(Time.deltaTime,.05f);
            if(!resetAsk)clockPhase+=dt*1.53f;
            phase+=dt;mailTime=Max(0,mailTime-dt);notice-=dt;intro-=dt;
            if(proof)return;
            if(restartFade>0){restartFade=Max(0,restartFade-dt*1.7f);return;}
            if(Navigation(pressed))return;
            if(ended)
            {
                AdvanceEnding(dt);
                if(endTime>3 && Down(KeyCode.Alpha3)) UnityEngine.SceneManagement.SceneManager.LoadScene("SampleScene");
                else if(endTime>3&&LevelNavigation.Confirm)ExploreAgain();
                return;
            }
            if(moving>=0){AdvanceMotion(dt);return;}
            map=Input.GetKey(KeyCode.V);book=Input.GetKey(KeyCode.Tab);
            if(Down(KeyCode.Backspace)&&zone==5&&undo.Count>0)UndoDispatch();
            if(Down(KeyCode.H))CycleHint();
            if(Regroup(Down(KeyCode.R),Down(KeyCode.P)))return;
            if(workshop>=0)
            {
                Operate(new V(Axis(KeyCode.D,KeyCode.A),0,Axis(KeyCode.W,KeyCode.S)),
                    new V(Axis(KeyCode.RightArrow,KeyCode.LeftArrow),0,Axis(KeyCode.UpArrow,KeyCode.DownArrow)),dt);
                return;
            }
            leap[0]|=Down(KeyCode.Space);leap[1]|=Down(KeyCode.RightControl)||Down(KeyCode.Keypad0);
            for(int i=0;i<2;i++)
                if(Down(i==0?KeyCode.Q:KeyCode.RightShift))ChangePole(i);
            V a=new V(Axis(KeyCode.D,KeyCode.A),0,Axis(KeyCode.W,KeyCode.S));
            V b=new V(Axis(KeyCode.RightArrow,KeyCode.LeftArrow),0,Axis(KeyCode.UpArrow,KeyCode.DownArrow));
            Drive(a,b,Input.GetKey(KeyCode.LeftShift),Input.GetKey(KeyCode.Slash)||Input.GetKey(KeyCode.Keypad1),dt);
        }
        void CycleHint()=>hint=(hint+1)%4;
        void AdvanceMotion(float dt)
        {
            if((timer-=dt)<=0)Commit();
        }
        void ChangePole(int i)
        {
            pole[i]*=-1;resting[i]=-1;Cancel();Tone(pole[i]>0?660:440);
        }
        void Drive(V a,V b,bool fastA,bool fastB,float dt)
        {
            sprint[0]=fastA;sprint[1]=fastB;
            drive[0]=a.normalized;drive[1]=b.normalized;
            if(lane>=0)Tow(a,b,dt);
        }
        bool Floor(V v)
        {
            float r=v.magnitude;
            if(!Done(0))return Abs(v.x)<=9&&Abs(v.z+80)<=9;
            if(Abs(r-80)<5||r<10||OnExtension(v))return true;
            foreach(int n in radius)if(Abs(r-n)<3)return true;
            for(int j=0;j<=6;j++)if(Abs(v.x-site[j].x)<(j<4?10:8)&&Abs(v.z-site[j].z)<(j<4?10:8))return true;
            if(Min(Abs(v.x),Abs(v.z))<=3.2f&&r<=80)
            {
                if(v.z< -10)return true;
                int w=Abs(v.x)>Abs(v.z)?(v.x<0?1:3):2;
                int bridge=w==1?4:w==2?6:5;
                return r>61||Done(w)||Open(bridge);
            }
            for(int d=0;d<4;d++)if(Abs(V.Dot(v,Dir(d+1)))<=7&&Abs(V.Dot(v,Dir(d))-69)<=7)return true;
            return false;
        }
        void Checkpoint(int i)
        {
            for(int j=0;j<=6;j++)if(Dist(pos[i],site[j])<6&&!(j==0&&Open(8)&&s.step[8]>=2)&&Open(j)&&s.home[i]!=j)
            {
                if(j==0&&s.home[i]==7&&Open(7))continue;
                s.home[i]=j;Save();
            }
            if(Dist(pos[i],Center(8))<7&&Open(8)&&s.home[i]!=8){s.home[i]=8;Save();}
        }
    }
}
