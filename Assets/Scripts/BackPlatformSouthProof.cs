using System;
using System.Collections;
using UnityEngine;
using V=UnityEngine.Vector3;
using static UnityEngine.Mathf;

namespace PolarityFacility
{
    public sealed partial class BackPlatform
    {
        string southPath;
        static bool Flag(string flag)=>Array.IndexOf(Environment.GetCommandLineArgs(),flag)>=0;
        readonly bool southHud=Flag("-southHud"),southFilm=Flag("-southFilm");
        IEnumerator SouthShot(string name)
        {
            yield return null;
            if(southHud&&name!=null)yield return ReviewShot(southPath+name+".png");
            else yield return new WaitForEndOfFrame();
        }
        void SouthState(bool flipped,int trainStep=0)
        {
            for(int i=0;i<=6;i++)s.step[i]=limits[i];
            s.step[7]=flipped?2:0;
            s.step[8]=trainStep;
            s.ring=flipped?new[]{2,2,2}:new[]{0,1,3};
            s.items=flipped?0:37;
            s.home[0]=s.home[1]=flipped?8:7;
            Save();Refresh();TickMachinery();DrawEntrance();
        }
        void Stand(V a,V b,int signA=1,int signB=-1)
        {
            notice=0;pole[0]=signA;pole[1]=signB;
            PutBody(0,a);PutBody(1,b);Physics.SyncTransforms();AtRest(30);
        }
        void FinishSouth(string test)
        {
            Debug.Log("PASS "+test+" "+Screen.width+"x"+Screen.height);
            proofReload=0;PlayerPrefs.DeleteKey(Key);PlayerPrefs.Save();Application.Quit(0);
        }
        void CheckSouthLoad(int step)
        {
            Physics.SyncTransforms();AtRest(25);
            Check(s.items==37&&Done(4)&&Done(5)&&Done(6),"FLIP-01 kept bridges and tickets");
            Check(moving<0&&!heldByMachine&&s.step[7]==step&&s.ring[0]==(step==2?2:0)&&s.ring[1]==1&&s.ring[2]==3,"FLIP-01 stable progress "+step);
            for(int i=0;i<2;i++)
                Check(grounded[i]&&Floor(pos[i])&&Dist(pos[i],site[0])<6&&!Physics.CheckSphere(bodies[i].position,.46f,Solids),"FLIP-01 safe reload "+step+"/"+i);
        }
        IEnumerator FlipReview()
        {
            V c=site[0];
            if(proofReload==0)
            {
                SouthState(false);
                s.ring=new[]{3,1,0};Refresh();yield return null;
                Stand(c+Current(7).a,c+Current(7).b);
                Check(!Open(7)&&moving<0&&Objective().Contains("外环"),"FLIP-01 require north");
                yield return SouthShot("need-north");
                RotatePair(0,2);
                Check(Open(7)&&s.ring[0]==0,"FLIP-01 approach");
                Stand(c+V.left*2+V.back*4,c+V.right*2+V.back*4);
                Check(moving<0,"FLIP-01 before latch");Save();Reload(1);yield break;
            }
            if(proofReload==3)
            {
                CheckSouthLoad(2);
                Check(Dist(pos[0],FlipLanding(0,1))<.12f&&Dist(pos[1],FlipLanding(1,1))<.12f,"FLIP-01 preserve swapped sides");
                Check(!Open(8)&&Objective().Contains("朝南"),"FLIP-01 south hint");
                yield return SouthShot("resumed");
                RotatePair(1,2);Check(Open(8)&&Guidance().Contains("圆心"),"FLIP-01 reach train");
                // A second valid route (022) directly opens the train.
                s.step[7]=1;s.ring=new[]{0,2,2};Refresh();yield return null;
                Stand(c+Current(7).a,c+Current(7).b);
                Finish(7);AtRest(15);
                Check(Open(8)&&message.Contains("井心")&&s.ring[0]==2&&s.flipLeft==0,"FLIP-01 direct 022");
                FinishSouth("FLIP-01 before, mid-flip and after reload, reversed sides, direct 022");yield break;
            }
            if(proofReload==1)
            {
                CheckSouthLoad(0);
                Stand(c+Current(7).a,c+Current(7).b,1,1);
                Check(moving<0&&s.step[7]==0,"FLIP-01 same pole rejected");
                pole[1]=-1;AtRest();Finish(7);
                yield return SouthShot("unlocked");
                Stand(c+Current(7).a,c+Current(7).b);
                Check(Flipping,"FLIP-01 start");timer=duration*.51f;
                yield return SouthShot("interrupt");Reload(2);yield break;
            }
            CheckSouthLoad(1);
            Stand(c+Current(7).b+V.back*.44f,c+Current(7).a+V.right*.48f,-1,1);
            Check(Flipping,"FLIP-01 swapped axis trigger");
            V startA=bodies[0].position,startB=bodies[1].position;
            float worst=0,maxEntry=0,maxGap=0;
            for(int k=0;k<=96;k++)
            {
                timer=duration*(1-k/96f);
                yield return SouthShot(southFilm||k%12==0?"frame-"+k.ToString("D3"):null);
                Check(!cams[1].enabled&&s.ring[0]==0&&!Done(7)&&heldByMachine,"FLIP-01 premature release");
                Check(Quaternion.Angle(rings[0].rotation,Quaternion.Euler(0,FlipTurn*180,0))<.08f,"FLIP-01 coupled outer ring");
                if(FlipTurn>0&&FlipTurn<1)
                {
                    Check(!plungers.Exists(p=>p.station==7&&p.hub.gameObject.activeInHierarchy),"FLIP-01 exposed plate");
                    Check(!locks[0].gameObject.activeSelf&&!locks[1].gameObject.activeSelf,"FLIP-01 exposed latch");
                }
                for(int i=0;i<2;i++)
                {
                    V p=ball[i].position;
                    if(k==0)maxEntry=Max(maxEntry,Dist(i==0?startA:startB,p));
                    V uv=cams[0].WorldToViewportPoint(p);
                    Check(uv.x>.04f&&uv.x<.96f&&uv.y>.16f&&uv.y<.84f&&uv.z>0,"FLIP-01 viewport "+k);
                    if(FlipTurn>0&&FlipTurn<1)Check(Abs(p.x)>10+MagnetRules.Radius,"FLIP-01 sweep "+k);
                    if(Abs(p.x)<10)worst=Max(worst,DeckY(MagnetRules.Planar(p))+MagnetRules.Radius-p.y);
                    if(k==96)maxGap=Max(maxGap,Dist(p,BallRest(FlipLanding(i,1))));
                }
            }
            Check(BoltExtension==1&&Vector3.Dot(platform.up,V.down)>.999f,"FLIP-01 lock before handoff");
            V lastA=ball[0].position,lastB=ball[1].position;
            float size=cams[0].orthographicSize;V cameraEnd=cams[0].transform.position;
            Finish(7);yield return SouthShot("released");
            float release=Max(Dist(lastA,bodies[0].position),Dist(lastB,bodies[1].position));
            float camera=Dist(cameraEnd,cams[0].transform.position);
            Debug.Log($"SOUTH flip entry {maxEntry:F4} m, deck intrusion {worst:F4} m, landing {maxGap:F4} m, release {release:F4} m, camera {camera:F4} m");
            Check(maxEntry<.005f&&worst<.005f&&maxGap<.005f&&release<.005f,"FLIP-01 position continuity");
            Check(camera<.02f&&Abs(size-cams[0].orthographicSize)<.01f,"FLIP-01 camera continuity");
            AtRest(45);
            Check(s.ring[0]==2&&Done(7)&&!heldByMachine&&moving<0&&grounded[0]&&grounded[1],"FLIP-01 single commit");
            Debug.Log("PASS FLIP-01 97 poses, safe sweep, lock and release");
            Reload(3);
        }
        const int FilmFps=24;
        bool ClearOfCoach(V p)
        {
            // Test the center and outer rim of the projected sphere against
            // the wall and roof. A label alone does not mean the ball is visible.
            Transform cam=cams[0].transform;
            var body=new Bounds(new V(0,1.43f,0),new V(3.66f,2.76f,11.2f));
            V sight=train.InverseTransformDirection(-cam.forward);
            for(int n=0;n<9;n++)
            {
                V edge=n==0?V.zero:Quaternion.AngleAxis(45*n,cam.forward)*cam.right*MagnetRules.Radius;
                V from=train.InverseTransformPoint(p+edge);
                if(body.IntersectRay(new Ray(from,sight)))return false;
            }
            return true;
        }
        IEnumerator RideReview(string name,int left)
        {
            int start=s.step[8];
            Check(Travelling&&rideLeft==left,"TRAIN-01 board "+name);
            float minGap=float.MaxValue;int blocked=0;
            const int frames=6*FilmFps;
            for(int n=0;n<=frames;n++)
            {
                timer=duration*(1-n/(float)frames);
                yield return SouthShot(southFilm||n%24==0?name+"-"+n.ToString("D3"):null);
                Check(s.step[8]==start&&heldByMachine,"TRAIN-01 early stop");
                minGap=Min(minGap,Dist(ball[0].position,ball[1].position));
                for(int i=0;i<2;i++)
                {
                    V uv=cams[0].WorldToViewportPoint(ball[i].position);
                    Check(uv.y>.14f&&uv.y<.85f&&uv.x>.06f&&uv.x<.94f,"TRAIN-01 ride camera "+n);
                    V local=train.InverseTransformPoint(ball[i].position);
                    Check(Abs(local.x)>2.2f||local.y>3.75f,"TRAIN-01 roof "+name+"/"+n+" "+local);
                    if(!ClearOfCoach(ball[i].position))blocked++;
                }
            }
            V p=ball[0].position,q=ball[1].position;
            Finish(8);
            float gap=Max(Dist(p,bodies[0].position),Dist(q,bodies[1].position));
            Debug.Log($"SOUTH {name} minimum separation {minGap:F3} m, release {gap:F4} m, obstructed samples {blocked}/290");
            Check(blocked==0,"TRAIN-01 obstructed passenger "+name);
            Check(minGap>MagnetRules.Radius*2&&gap<.005f,"TRAIN-01 handoff "+name);
            AtRest(45);
            Check(grounded[0]&&grounded[1]&&lane<0&&moving<0&&paper==0&&needle==0,"TRAIN-01 unintended contact "+name);
            Check(s.trainLeft==left&&s.step[8]==start+1,"TRAIN-01 saved stop "+name);
            yield return SouthShot(name+"-stop");
        }
        int railFrame;
        IEnumerator RailTick(V direction)
        {
            int i=Leader;
            Tow(i==0?direction:V.zero,i==1?direction:V.zero,1f/FilmFps);
            if(!southFilm)yield break;
            yield return SouthShot("tow-"+(railFrame++).ToString("D3"));
            if(lane<0)yield break;
            Check(Dist(ball[0].position,ball[1].position)>.96f,"TRAIN-01 relay clearance "+railFrame);
            if(southHud&&entry<=0&&leg>=0)
            {
                Check(labelPanels.Count>0,"TRAIN-01 missing rail signal "+railFrame);
                foreach(var label in labelPanels)
                {
                    Check(label.box.yMin>=66&&label.box.yMax<=helpTop+17,"TRAIN-01 signal bounds "+railFrame);
                    Check(!label.box.Overlaps(captions[0])&&!label.box.Overlaps(captions[1]),"TRAIN-01 signal overlap "+railFrame);
                }
            }
        }
        IEnumerator RailReview(int left)
        {
            Check(lane==8&&Leader==left&&leg==0,"TRAIN-01 enter rail");
            while(entry>0)yield return RailTick(V.zero);
            for(int j=0;j<3;j++)
            {
                int guide=j==1?1-left:left;
                Check(leg==j&&Leader==guide&&rail==0,"TRAIN-01 handover "+j);
                for(int n=0;n<9;n++)yield return RailTick(-Tangent);
                Check(wrongDirection>.25f&&rail==0&&TowPrompt().Contains(KeyFor(guide,j)),"TRAIN-01 wrong key "+j);
                for(int n=0;n<12;n++)yield return RailTick(Tangent);
                yield return SouthShot("lead-"+j);
                Check(rail>1&&leg==j&&stopLight.forward==Tangent,$"TRAIN-01 signal {j}, leg {leg}, distance {rail:F3}, arrow {stopLight.forward}, expected {Tangent}");
                Check(signalLamps[j,0].sharedMaterial==Mat(gold,true),"TRAIN-01 support lamp "+j);
                pole[1]=-pole[1];
                for(int n=0;n<16;n++)yield return RailTick(Tangent);
                yield return SouthShot("break-"+j);
                Check(leg==j&&rail==0&&!Pair&&!rod.gameObject.activeSelf&&TowPrompt().Contains("断磁"),"TRAIN-01 restore support "+j);
                Check(signalLamps[j,0].sharedMaterial==Mat(red,true)&&pos[0]==MidStop+PathNodes[j]&&pos[1]==pos[0],"TRAIN-01 lost signal "+j);
                pole[1]=-pole[1];
                for(int n=0;n<90&&lane>=0&&leg==j;n++)yield return RailTick(Tangent);
                Check(j==2?Travelling:leg==j+1,"TRAIN-01 stuck at support "+j);
            }
            if(southHud&&southFilm)System.IO.File.WriteAllText(southPath+"tow-frames.txt",railFrame.ToString());
            Debug.Log("PASS TRAIN-01 three legs, wrong direction, polarity loss and support returns, frames "+railFrame);
        }
        void JumpAtDesk(int i)
        {
            leap[i]=true;AtRest(7);
            Check(!grounded[i],"TRAIN-01 jump starts "+i);
            AtRest(55);
        }
        IEnumerator TrainReview()
        {
            V left=site[0]+V.left*4,right=site[0]+V.right*4;
            if(proofReload==0)
            {
                SouthState(true);yield return null;
                Stand(V.right*4,V.left*4,1,1);
                Check(moving<0,"TRAIN-01 both positive at departure");
                pole[1]=-1;AtRest();
                yield return RideReview("hub",1);
                Stand(MidStop+V.right*4,MidStop+V.left*4);
                yield return RailReview(1);
                yield return RideReview("south",1);
                Stand(left,right,1,1);
                Check(paper==0&&needle==0&&moving<0,"TRAIN-01 reject red feed");
                pole[0]=-1;AtRest();
                Check(paper==1&&needle==0,"TRAIN-01 first feed");
                JumpAtDesk(0);
                Check(paper==2&&needle==0&&moving<0,"TRAIN-01 double window");
                JumpAtDesk(1);
                Check(moving<0&&needle==0,"TRAIN-01 upper row rejected");
                pole[1]=-1;AtRest();pole[1]=1;AtRest();
                Check(Punching&&paper==2&&needle==1,"TRAIN-01 punch setup");
                timer=duration*.6f;yield return SouthShot("interrupt");Reload(1);yield break;
            }
            Physics.SyncTransforms();AtRest(42);
            if(proofReload==2)
            {
                Check(s.won&&s.items==0&&s.step[8]==0&&lane<0&&moving<0&&!ended,"TRAIN-01 stable win");
                Check(Dist(pos[0],TrainLanding(0,0,1))<.12f&&Dist(pos[1],TrainLanding(0,1,1))<.12f,"TRAIN-01 swapped reload");
                FinishSouth("TRAIN-01 stable reload, empty collection and resume");yield break;
            }
            Check(s.step[8]==2&&moving<0&&paper==0&&needle==0&&Open(8),"TRAIN-01 resume before punch");
            Check(grounded[0]&&grounded[1]&&s.trainLeft==1&&pos[1].x<0,"TRAIN-01 swapped station reload");
            Stand(right,left,1,1);
            Check(paper==0&&needle==0,"TRAIN-01 wrong desk colors");
            yield return SouthShot("wrong");
            pole[1]=-1;AtRest();yield return SouthShot("first");
            JumpAtDesk(1);
            Check(paper==2&&needle==0,"TRAIN-01 two blue inputs");
            JumpAtDesk(1);
            Check(paper==2&&moving<0,"TRAIN-01 retained alignment");
            yield return SouthShot("windows");
            pole[0]=-1;AtRest();
            yield return SouthShot("row");
            Check(paper==2&&needle==1,"TRAIN-01 select row");
            PutBody(1,left+V.left*2);AtRest(20);
            pole[0]=1;AtRest();
            Check(moving<0,"TRAIN-01 solo punch denied");
            Stand(right,left,-1,-1);
            yield return SouthShot("aligned");
            pole[0]=1;AtRest();Check(Punching,"TRAIN-01 punch");
            for(int n=0;n<=34;n++)
            {
                timer=duration*(1-n/34f);
                yield return SouthShot(southFilm||n%8==0?"punch-"+n.ToString("D3"):null);
                Check(paper==2&&needle==1,"TRAIN-01 lost row during punch");
                if(n==13)
                {
                    V head=needleHead.localPosition;
                    Check(Abs(head.x-.8f)<.01f&&head.z<-.27f&&head.y<-.2f,"TRAIN-01 needle alignment");
                }
                if(n<18)Check(Abs(shutters[1].localPosition.x-.82f)<.001f,"TRAIN-01 early door");
            }
            Check(shutters[1].localPosition.x>2.28f&&!pressDesk.gameObject.activeSelf,"TRAIN-01 shutter open");
            Finish(8);AtRest();
            Stand(site[0]+Current(8).b,left);
            Check(!ended&&moving<0,"TRAIN-01 one passenger");yield return SouthShot("solo");
            Stand(site[0]+Current(8).b,site[0]+Current(8).a,-1,-1);
            Check(!ended&&moving<0,"TRAIN-01 same pole at door");
            pole[1]=1;AtRest();Check(EnteringCar,"TRAIN-01 boarding");
            for(int n=0;n<=30;n++)
            {
                timer=duration*(1-n/30f);
                yield return SouthShot(southFilm||n%10==0?"door-"+n.ToString("D3"):null);
                Check(!ended&&!s.won&&Dist(ball[0].position,ball[1].position)>.96f,"TRAIN-01 early ending");
            }
            Finish(8);
            Check(ended&&s.won&&s.items==0,"TRAIN-01 zero items");
            for(int n=0;n<=108;n++)
            {
                endTime=n/(float)FilmFps;
                if(southFilm||n%24==0)yield return SouthShot("end-"+n.ToString("D3"));
            }
            Check(Abs(shutters[0].localPosition.x+.82f)<.01f,"TRAIN-01 close after entry");
            ExploreAgain();AtRest(40);
            Check(!ended&&moving<0&&!heldByMachine&&grounded[0]&&grounded[1]&&s.won,"TRAIN-01 continue exploration");
            yield return SouthShot("explore");
            Debug.Log("PASS TRAIN-01 blue feed, row, stroke, doors, two passengers and exploration");
            Reload(2);
        }
    }
}
