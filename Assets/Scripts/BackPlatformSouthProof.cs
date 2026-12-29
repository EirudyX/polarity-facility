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
        IEnumerator FlipReview()
        {
            SouthState(false);
            V c=site[0];
            yield return null;
            Stand(c+Current(7).a,c+Current(7).b);
            Finish(7);yield return SouthShot("unlocked");
            Stand(c+Current(7).a+V.right*.48f,c+Current(7).b+V.back*.44f);
            Check(moving==7,"FLIP-01 axis trigger");
            V start=bodies[0].position;
            float worst=0;
            for(int k=0;k<=96;k++)
            {
                timer=duration*(1-k/96f);
                yield return SouthShot(southFilm||k%12==0?"frame-"+k.ToString("D3"):null);
                V p=ball[0].position;
                if(k==0)Debug.Log($"SOUTH axis entry displacement {Dist(start,p):F3}m");
                if(Abs(p.x)<10&&(k<25||k>71))worst=Max(worst,DeckY(MagnetRules.Planar(p))+MagnetRules.Radius-p.y);
            }
            V last=ball[0].position;V cameraEnd=cams[0].transform.position;
            Finish(7);yield return SouthShot("released");
            Debug.Log($"SOUTH measured deck intrusion {worst:F3}m, release displacement {Dist(last,ball[0].position):F3}m, camera {Dist(cameraEnd,cams[0].transform.position):F3}m");
            FinishSouth("FLIP-01 observations");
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
