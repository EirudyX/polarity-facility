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
        IEnumerator TrainReview()
        {
            SouthState(true,1);yield return null;
            V c=Center(8);
            Stand(c+Current(8).a,c+Current(8).b);
            Check(lane==8,"TRAIN-01 engage");
            for(int k=0;k<300&&lane==8;k++)
            {
                Tow(Leader==0?Tangent:V.zero,Leader==1?Tangent:V.zero,.025f);
                if(k%16==0)yield return SouthShot("rail-"+k);
            }
            Check(moving==8,"TRAIN-01 last support");
            yield return SouthShot("exit");
            timer=0;yield return SouthShot("arrival");Finish(8);AtRest(35);
            Debug.Log($"SOUTH automatic contact at station, left polarity {pole[0]}, paper {paper}, needle {needle}");
            Stand(site[0]+V.left*4,site[0]+V.right*4,-1,-1);
            paper=2;needle=1;AtRest();yield return SouthShot("aligned");
            pole[1]=1;AtRest();Check(moving==8,"TRAIN-01 punch");
            timer=duration*.65f;yield return SouthShot("stroke");
            Debug.Log($"SOUTH punch at paper {paper} row {needle}, car z {train.position.z:F2}");
            Finish(8);Stand(site[0]+Current(8).a,site[0]+Current(8).b);Finish(8);
            endTime=3.5f;yield return SouthShot("end");
            Debug.Log($"SOUTH final car z {train.position.z:F2}");
            FinishSouth("TRAIN-01 observations");
        }
    }
}
