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
            bool film=hud&&Array.IndexOf(Environment.GetCommandLineArgs(),"-ringFilm")>=0;
            string prefix=path+"ring-"+Screen.width+"x"+Screen.height+"-";
            IEnumerator Shot(string name)
            {
                yield return null;
                if(hud)yield return ReviewShot(prefix+name+".png");
                else yield return new WaitForEndOfFrame();
            }
            void Signal(int bridge,int lit,Material light)
            {
                int i=bridge-4;
                for(int n=0;n<Lamps;n++)
                for(int side=0;side<2;side++)
                {
                    var lamp=approach[i,side,n];
                    Check(lamp.gameObject.activeInHierarchy&&lamp.enabled,"RING-01 hidden approach "+bridge);
                    Check(lamp.sharedMaterial==(n<lit?light:Mat(navy)),"RING-01 approach "+bridge+"/"+n);
                }
                Check(socketsLight[i].sharedMaterial==(lit==Lamps?light:Mat(navy)),"RING-01 pier "+bridge);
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
            Select(Seat(0,1),Seat(0,2));
            Check(moving<0&&RingSelection()==Selection.Locked&&RingPrompt().Contains(names[2]),"RING-01 no workshops");
            s.step[1]=limits[1];Refresh();
            Select(Seat(0,0),Seat(1,0));
            Check(moving<0&&RingPrompt().Contains(names[2])&&!RingDirection(0).Contains("→"),"RING-01 one workshop");
            s.step[1]=limits[1];s.step[2]=limits[2];Refresh();yield return null;
            V middle=Seat(0,1),outer=Seat(0,0);
            Select(middle,Seat(0,2));
            Check(seat[1]==2&&moving<0&&Heads(0,0,0),"RING-01 locked ring");
            Check(RingPrompt().Contains("B")&&RingPrompt().Contains(names[3]),"RING-01 identify locked workshop");
            yield return Shot("locked");
            Select(middle,Seat(2,1));
            Check(seat[0]==1&&seat[1]==1&&moving<0,"RING-01 same ring");
            Check(RingBadge(0)=="同环"&&RingPrompt().Contains("外环盘")&&!RingDirection(1).Contains("→"),"RING-01 alternate ring");
            split=true;yield return Shot("same-ring");
            split=false;Select(middle,outer+V.forward*3);
            Check(seat[0]==1&&seat[1]<0&&moving<0,"RING-01 waiting");
            Check(RingDirection(1)=="北→东"&&RingPrompt().Contains("负极"),"RING-01 first preview");
            yield return Shot("single");
            Select(middle,outer,1,1);
            Check(seat[0]==1&&seat[1]==0&&moving<0,"RING-01 same polarity");
            Check(RingBadge(1)=="同极"&&RingPrompt().Contains("右 Shift"),"RING-01 correction key");
            yield return Shot("same-pole");
            pole[1]=-1;resting[1]=-1;AtRest();
            Check(moving==9,"RING-01 correct in place");
            int samples=film?64:3;
            var anchors=new System.Collections.Generic.Dictionary<string,Rect>();
            for(int frame=0;frame<samples;frame++)
            {
                float phase=film?frame/64f:frame*.5f;
                timer=duration*(1-phase);
                yield return Shot(film?"frame-"+frame.ToString("D2"):frame==0?"preview":frame==1?"turn":"settle");
                if(hud)
                {
                    Check(captions.Count==13&&labelPanels.Count==11,"RING-01 missing map labels "+frame);
                    CheckMapOverlap("RING-01 frame "+frame);
                    foreach(var label in labelPanels)
                    {
                        var box=label.box;
                        Check(box.xMin>=0&&box.xMax<=1280&&box.yMin>=66&&box.yMax<=helpTop+17,"RING-01 bounds "+label.text);
                        // The seven stations and the ticket must stay put through the sweep.
                        if(label.text.Contains("环 "))continue;
                        if(frame==0)anchors.Add(label.text,box);
                        Check(anchors.TryGetValue(label.text,out var start)&&start==box,"RING-01 shifted "+label.text+" "+frame);
                    }
                    Check(anchors.Count==8,"RING-01 stationary landmarks");
                }
                float expected=Mathf.SmoothStep(0,1,Mathf.Clamp01((phase*3.2f-.6f)/2));
                for(int k=0;k<3;k++)
                {
                    float angle=expected*(k==0?-90:k==1?90:0);
                    Check(Mathf.Abs(Mathf.DeltaAngle(rings[k].eulerAngles.y,angle))<.02f,"RING-01 pointer "+k);
                }
                Signal(4,Mathf.RoundToInt(expected*Lamps),Mat(white,true));
                Check(BridgeStatus(4)=="对位中"&&!Objective().Contains("前往"),"RING-01 no early guidance");
                Check(Heads(0,0,0)&&!Open(4),"RING-01 route changed before commit");
            }
            if(hud)Debug.Log($"PASS RING-01 {samples} samples of map labels, pointers and lamps at {Screen.width}x{Screen.height}");
            Finish(9);AtRest(120);
            Check(Heads(3,1,0)&&Open(4)&&moving<0,"RING-01 first lock");
            Signal(4,Lamps,Mat(gold,true));
            Check(turnRoute.Contains("西桥")&&!RingDirection(1).Contains("→"),"RING-01 stable direction");
            yield return Shot("west");
            pole[0]=-1;pole[1]=1;AtRest(40);
            Check(moving<0&&Heads(3,1,0),"RING-01 retrigger on polarity swap");
            PutBody(1,outer+V.forward*2);AtRest(12);
            Check(moving<0&&seat[1]<0,"RING-01 one off");
            PutBody(1,outer);AtRest();
            Check(moving==9&&BridgeStatus(4)=="转离中","RING-01 leaving west");
            timer=duration*.5f;yield return Shot("reverse");
            Signal(4,4,Mat(white,true));
            Finish(9);AtRest(40);
            Check(Heads(0,0,0)&&!Open(4)&&moving<0,"RING-01 re-enter reverse");
            Select(Seat(1,0)+V.forward*.65f,Seat(3,1),-1,1);
            Check(moving==9,"RING-01 opposite consoles");
            timer=duration*.5f;yield return Shot("swapped");
            Finish(9);AtRest(40);
            Check(Heads(3,1,0)&&Open(4)&&moving<0,"RING-01 swapped positions");
            PutBody(0,Seat(1,0)-V.forward*.65f);AtRest(25);
            Check(moving<0&&turnLatched&&seat[0]==0,"RING-01 crossing a single plate");
            s.step[4]=limits[4];Refresh();
            Select(outer,middle);
            timer=duration*.5f;yield return Shot("permanent");
            Signal(4,Lamps,Mat(ice,true));
            Finish(9);AtRest(40);
            Check(Heads(0,0,0)&&Done(4)&&Open(4)&&bridges[0].gameObject.activeSelf,"RING-01 permanent bridge");
            Check(turnRoute.Contains(names[3]),"RING-01 remaining workshop");
            Debug.Log("PASS RING-01 interlocks, two consoles, correction, parked, re-entry, reverse and permanent bridge");
            // Exercise each remaining pair without relying on a third workshop.
            s.step[4]=s.step[1]=0;s.step[3]=limits[3];Refresh();
            Select(Seat(1,1),Seat(1,2));
            timer=duration*.5f;yield return Shot("east-turn");
            Signal(5,4,Mat(white,true));Finish(9);
            Check(Heads(0,1,3)&&Open(5)&&!Done(1),"RING-01 east");
            Signal(5,Lamps,Mat(gold,true));yield return Shot("east");
            Select(Seat(2,2),Seat(2,1));Finish(9);
            s.step[1]=limits[1];s.step[2]=0;Refresh();
            Select(Seat(0,0),Seat(0,2));Finish(9);
            Check(Heads(1,0,3)&&!Open(6),"RING-01 north halfway");
            Select(Seat(3,0),Seat(3,2));
            timer=duration*.5f;yield return Shot("north-turn");
            Check(!links[2].gameObject.activeSelf&&!Open(6),"RING-01 north track before lock");
            Signal(6,4,Mat(white,true));Finish(9);
            Check(Heads(2,0,2)&&Open(6),"RING-01 north");
            Signal(6,Lamps,Mat(gold,true));yield return Shot("north");
            Select(V.forward*62-V.right*3,V.forward*62+V.right*3);
            split=false;splitTime=0;yield return Shot("north-lamps");
            Signal(6,Lamps,Mat(gold,true));
            Debug.Log("PASS RING-01 west, east and north, direction markers and lamp synchronization");
            s.step[2]=limits[2];s.step[3]=0;s.ring=new int[3];Refresh();
            Select(Seat(2,1),Seat(2,0));
            Check(moving==9,"RING-01 reload setup");timer=duration*.5f;
            yield return null;Reload(1);
        }
    }
}
