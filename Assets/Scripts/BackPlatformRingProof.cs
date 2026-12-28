using System;
using System.Collections;
using UnityEngine;
using V=UnityEngine.Vector3;

namespace PolarityFacility
{
    public sealed partial class BackPlatform
    {
        // Test-only continuation across real scene loads. Only BackPlatform.Proof is used.
        static int ringReload;
        IEnumerator RingReview(string path)
        {
            bool hud=Array.IndexOf(Environment.GetCommandLineArgs(),"-ringHud")>=0;
            string prefix=path+"ring-"+Screen.width+"x"+Screen.height+"-";
            IEnumerator Shot(string name)
            {
                yield return null;
                if(hud)yield return ReviewShot(prefix+name+".png");
            }
            bool Heads(int x,int y,int z)=>s.ring[0]==x&&s.ring[1]==y&&s.ring[2]==z;
            void Select(V a,V b,int signA=1,int signB=-1)
            {
                notice=0;pole[0]=signA;pole[1]=signB;
                PutBody(0,a);PutBody(1,b);Physics.SyncTransforms();AtRest(25);
                Debug.Log($"RING-01 A={seat[0]}/{pole[0]} B={seat[1]}/{pole[1]} motion={moving} HUD={(notice>0?message:Objective())}");
            }
            void Reload(int stage)
            {
                ringReload=stage;
                UnityEngine.SceneManagement.SceneManager.LoadScene("BackPlatform");
            }
            Physics.SyncTransforms();
            if(ringReload!=0)
            {
                AtRest(60);
                Check(moving<0&&Done(1)&&Done(2),"RING-01 stable spawn");
                if(ringReload==1)
                {
                    Check(Heads(0,0,0)&&!Open(4),"RING-01 pre-lock reload");
                    Select(Seat(0,1),Seat(0,0));
                    Finish(9);Reload(2);yield break;
                }
                Check(Heads(3,1,0)&&Open(4),"RING-01 post-lock reload");
                Debug.Log("PASS RING-01 reload before and after lock; no half turn or duplicate");
                ringReload=0;PlayerPrefs.DeleteKey(Key);Application.Quit(0);yield break;
            }

            OpenDoors();
            s.step[1]=limits[1];s.step[2]=limits[2];Refresh();yield return null;
            V middle=Seat(0,1),outer=Seat(0,0);
            Select(middle,Seat(0,2));
            Check(seat[1]==2&&moving<0&&Heads(0,0,0),"RING-01 locked ring");
            yield return Shot("locked");
            Select(middle,Seat(2,1));
            Check(seat[0]==1&&seat[1]==1&&moving<0,"RING-01 same ring");
            split=true;yield return Shot("same-ring");
            split=false;Select(middle,outer+V.forward*3);
            Check(seat[0]==1&&seat[1]<0&&moving<0,"RING-01 waiting");
            yield return Shot("single");
            Select(middle,outer,1,1);
            Check(seat[0]==1&&seat[1]==0&&moving<0,"RING-01 same polarity");
            yield return Shot("same-pole");
            pole[1]=-1;resting[1]=-1;AtRest();
            Check(moving==9,"RING-01 correct in place");
            foreach(float phase in new[]{0f,.5f,.98f})
            {
                timer=duration*(1-phase);
                yield return Shot(phase==0?"preview":phase<.9f?"turn":"settle");
                Check(Heads(0,0,0)&&!Open(4),"RING-01 route changed before commit");
            }
            Finish(9);AtRest(120);
            Check(Heads(3,1,0)&&Open(4)&&moving<0,"RING-01 first lock");
            yield return Shot("west");
            pole[0]=-1;pole[1]=1;AtRest(40);
            Check(moving<0&&Heads(3,1,0),"RING-01 retrigger on polarity swap");
            PutBody(1,outer+V.forward*2);AtRest(12);
            Check(moving<0&&seat[1]<0,"RING-01 one off");
            PutBody(1,outer);AtRest();Finish(9);AtRest(40);
            Check(Heads(0,0,0)&&!Open(4)&&moving<0,"RING-01 re-enter reverse");
            Select(Seat(1,0),Seat(3,1),-1,1);
            Check(moving==9,"RING-01 opposite consoles");
            timer=duration*.5f;yield return Shot("swapped");
            Finish(9);AtRest(40);
            Check(Heads(3,1,0)&&Open(4)&&moving<0,"RING-01 swapped positions");
            s.step[4]=limits[4];Refresh();
            Select(outer,middle);Finish(9);AtRest(40);
            Check(Heads(0,0,0)&&Done(4)&&Open(4)&&bridges[0].gameObject.activeSelf,"RING-01 permanent bridge");
            Debug.Log("PASS RING-01 interlocks, two consoles, correction, parked, re-entry, reverse and permanent bridge");
            s.step[4]=0;Refresh();
            Select(Seat(2,1),Seat(2,0));
            Check(moving==9,"RING-01 reload setup");timer=duration*.5f;
            yield return null;Reload(1);
        }
    }
}
