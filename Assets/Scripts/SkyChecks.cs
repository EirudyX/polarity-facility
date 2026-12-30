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
        sealed partial class Sky
        {
            IEnumerator Snap(string name)
            {
                if(!Flag("-liftShots"))yield break;
                Texture2D image;
                if(Flag("-liftPlates"))
                {
                    yield return null;
                    var cam=b.cams[0];
                    int w=1920,h=1080;
                    var dest=RenderTexture.GetTemporary(w,h,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.Default,4);
                    var previous=RenderTexture.active;
                    var target=cam.targetTexture;
                    try
                    {
                        cam.targetTexture=dest;
                        cam.Render();
                        RenderTexture.active=dest;
                        image=new Texture2D(w,h,TextureFormat.RGB24,false);
                        image.ReadPixels(new Rect(0,0,w,h),0,0,false);
                        if(opening==0&&overview==0&&Gate<0&&ride==0)
                        {
                            var a=Badge(0,0);var z=Badge(0,1);
                            Check(!a.Overlaps(z)&&a.xMin>=0&&z.xMax<=1280,"badge separation "+name);
                        }
                    }
                    finally
                    {
                        cam.targetTexture=target;
                        RenderTexture.active=previous;
                        RenderTexture.ReleaseTemporary(dest);
                    }
                }
                else
                {
                    yield return new WaitForEndOfFrame();
                    image=ScreenCapture.CaptureScreenshotAsTexture();
                }
                if(!image){Check(false,"capture "+name+" unavailable, use -liftPlates for offscreen rendering");yield break;}
                var logPath=System.IO.Path.GetFullPath(System.IO.Path.Combine(Application.dataPath,"../../../Logs"));
                System.IO.Directory.CreateDirectory(logPath);
                System.IO.File.WriteAllBytes(System.IO.Path.Combine(logPath,"sky-"+name+".png"),image.EncodeToPNG());
                UnityEngine.Object.Destroy(image);
            }
            readonly WaitForFixedUpdate tick=new WaitForFixedUpdate();
            void Check(bool value,string label)
            {
                string row=label+"  stage="+stage+" progress="+run.progress+" A="+pos[0]+" B="+pos[1];
                if(value)Debug.Log("PASS Sky "+row);
                else{Debug.LogError("FAIL Sky "+row);Application.Quit(2);b.StopAllCoroutines();}
            }
            IEnumerator Until(Func<bool> f,float seconds,string label)
            {
                float limit=elapsed+seconds;
                while(!f()&&elapsed<limit)yield return tick;
                Check(f(),label);
            }
            IEnumerator Polarity(int a,int z)
            {
                flips[0]=poles[0]!=a;flips[1]=poles[1]!=z;
                yield return tick;
            }
            bool continuous=>Flag("-liftWalk");
            IEnumerator Walk(V a,V z,float tolerance=.24f)
            {
                float limit=elapsed+13;
                while(elapsed<limit)
                {
                    bool arrive=true;
                    for(int i=0;i<2;i++)
                    {
                        V diff=MagnetRules.Planar((i==0?a:z)-pos[i]);
                        V velocity=MagnetRules.Planar(rb[i].linearVelocity);
                        bool near=diff.magnitude<tolerance&&velocity.magnitude<1.35f;
                        arrive&=near;
                        V error=diff-velocity*.095f;
                        float Button(float n)=>Abs(n)<.11f?0:Sign(n);
                        b.sprint[i]=diff.magnitude>4;
                        b.drive[i]=near?V.zero:X(Button(error.x),Button(error.z)).normalized;
                    }
                    if(arrive||shot==1)break;
                    yield return tick;
                }
                b.drive[0]=b.drive[1]=V.zero;b.sprint[0]=b.sprint[1]=false;
                Check(elapsed<limit,"walk to "+a+" and "+z);
            }
            IEnumerator StationAt(V a,V z)
            {
                if(continuous)yield return Walk(a,z);
                else {Place(0,a);Place(1,z);b.coupled=false;}
                yield return new WaitForSeconds(.37f);
            }
            IEnumerator TurnCheck(int k)
            {
                Check(Gate==k&&!span[k].enabled,"gap "+k);
                V p=P[locks[k]];
                yield return new WaitForSeconds(2.12f);
                Check(!span[k].enabled&&stop[k].gameObject.activeSelf,"turn clearance");
                yield return Snap("lock"+k);
                yield return Until(()=>stage==locks[k]+1,4,"automatic coupling");
                Check(span[k].enabled&&!stop[k].gameObject.activeSelf,"open bridge");
                if(continuous)
                {
                    if(k==0)
                    {
                        yield return Walk(Site(1,X(6.9f,-3.46f)),Site(1,X(6.7f,3.35f)));
                        yield return Walk(X(-10,24.8f),X(-10,31.2f));
                    }
                    if(k==1)
                    {
                        flips[0]=true;yield return tick;
                        yield return Walk(Site(5,X(-5,-4)),Site(5,X(-3,-4)));
                        yield return Walk(Site(5,X(-1,-7)),Site(5,X(1,-7)));
                        yield return Walk(Site(5,X(6,-7)),Site(5,X(8,-7)));
                        yield return Walk(At(78,106),At(76,101));
                    }
                    if(k==2)yield return Walk(P[11]+X(5,-4),P[11]+X(3,-2));
                }
                yield return Polarity(1,-1);
                V dir=Dir(directions[k]),side=k==1?V.back:V.right;
                if(continuous)yield return Walk(p+side,p-side,.55f);else yield return StationAt(p+side,p-side);
                b.drive[0]=b.drive[1]=-dir;b.sprint[0]=b.sprint[1]=true;
                yield return Until(()=>stage==locks[k]+2,8,"both cross bridge "+k);
                b.drive[0]=b.drive[1]=V.zero;b.sprint[0]=b.sprint[1]=false;
            }
            static bool resumeCheck;
            IEnumerator Checks()
            {
                Application.runInBackground=true;
                yield return new WaitUntil(()=>!loading);
                if(Flag("-liftBridgeResume"))
                {
                    Time.captureDeltaTime=.02f;
                    int k=Gate;
                    if(k>=0)
                    {
                        Check(run.ticket&&rb[0].isKinematic&&rb[1].isKinematic&&!span[k].enabled,"resume bridge "+k);
                        yield return Snap("resume"+k);
                        yield return Until(()=>stage==locks[k]+1,6,"resume coupling "+k);
                        Check(span[k].enabled&&!rb[0].isKinematic&&!rb[1].isKinematic,"release balls "+k);
                    }
                    else Check(stage==0&&!resumeCheck,"fresh bridge test");
                    if(++k==locks.Length){Debug.Log("PASS Sky bridge resumes");Application.Quit();yield break;}
                    run.stage=locks[k];run.ticket=true;Save();
                    resumeCheck=true;Reload();yield break;
                }
                if(resumeCheck)
                {
                    Check(won&&stage==13&&span[0].enabled&&span[1].enabled&&span[2].enabled,"reload completed run");
                    won=false;ResetLocal();
                    yield return new WaitForSeconds(.25f);
                    Check(!won&&stage==13&&b.grounded[0]&&b.grounded[1],"return to elevator");
                    Debug.Log("PASS Sky complete");Application.Quit();yield break;
                }
                yield return new WaitUntil(()=>station!=null);
                Physics.SyncTransforms();
                foreach(int h in practiceIds)
                {
                    var axis=Basis(h);
                    bool flush=Abs(V.Dot(axis*V.right,(P[h]-C).normalized))<.0001f;
                    foreach(int x in new[]{-1,1})foreach(int z in new[]{-1,1})
                    {
                        V edge=Site(h,X(x*(BayX-.38f),z*(BayZ-.42f),.45f));
                        flush&=Physics.Raycast(edge,V.down,out var floor,.55f,1)&&Abs(floor.point.y)<.02f;
                    }
                    Check(flush,"tangent and four corners "+h);
                }
                Time.timeScale=3;
                if(Application.isBatchMode||Flag("-liftShots"))Time.captureDeltaTime=.02f;
                if(Flag("-liftPlates"))
                {
                    Check(score&&score.clip&&score.clip.length>82&&draught&&draught.clip&&latch&&lockBar&&vent,
                        "music, air, pressure and lock samples");
                    Check(vapour.shader.isSupported&&iron.shader.isSupported&&b.Mat(b.deck).shader.isSupported,
                        "lift materials supported");
                    opening=IntroLength-.68f;
                    yield return Snap("well");
                    opening=IntroLength-3.43f;
                    yield return Snap("prologue");
                    opening=0;
                }
                yield return new WaitForSeconds(.55f);
                yield return Snap("station");
                if(Flag("-liftTicket"))
                {
                    bool old=LastTrain.Collected;
                    yield return station.CopperCheck();
                    Check(run.ticket&&JsonUtility.FromJson<Run>(PlayerPrefs.GetString(key)).ticket&&old==LastTrain.Collected,"ticket isolated");
                    Application.Quit();yield break;
                }
                if(Flag("-skipRide")&&!continuous){station.enabled=false;Dock();Place(0,X(-1,20));Place(1,X(1,20));}
                else
                {
                    yield return station.RideCheck();
                    yield return new WaitUntil(()=>!station);
                    yield return new WaitForSeconds(1.3f);
                    yield return Snap("dock");
                    b.drive[0]=b.drive[1]=V.forward;
                }
                yield return Until(()=>stage==1,4,"station");
                overview=1;yield return null;yield return Snap("map");overview=0;
                yield return Polarity(1,1);
                if(continuous)yield return Walk(Site(1,X(7,-3.41f)),Site(1,X(7,3.41f)));
                yield return StationAt(Port(1,0),Port(1,1));yield return Snap("mail");
                Check(fields[0].GetFloat("_Flow")==1&&fields[1].GetFloat("_Flow")==1,"N field directions");
                yield return Until(()=>run.progress==8,4,"north letter");
                flips[0]=flips[1]=true;
                yield return new WaitForSeconds(.08f);
                for(int i=0;i<2;i++)
                    Check(poles[i]<0&&b.ball[i].GetComponent<Renderer>().sharedMaterial==b.Mat(b.blue,true),"S tint "+i);
                Check(fields[0].GetFloat("_Flow")==-1&&fields[1].GetFloat("_Flow")==-1,"S field directions");
                yield return Snap("south");
                yield return Until(()=>stage==2,4,"south letter");
                yield return TurnCheck(0);
                if(continuous)
                {
                    yield return Polarity(1,1);
                    yield return Walk(X(10,55),X(13,59));
                    yield return Walk(X(26,60),X(30,61));
                }
                yield return StationAt(Foot(0),Foot(1));yield return Snap("clock");
                for(int n=0;n<4;n++)
                {
                    int hit=n;
                    yield return Until(()=>clockLive&&beat>0&&!attempt&&Error>=-.81f&&Error<0,5,"takeoff "+n);
                    b.leap[n%2]=true;
                    yield return Until(()=>stage==5||run.progress>hit,2,"landing");
                }
                if(continuous)
                {
                    yield return Walk(Site(4,X(7,-2)),Site(4,X(9,-2)));
                    yield return Walk(At(79,137),At(76,135));
                    yield return Walk(Muzzle+Basis(5)*X(0,-2),Muzzle+Basis(5)*X(2,-2));
                }
                yield return Polarity(1,-1);
                yield return StationAt(Muzzle-U(.49f),Muzzle-U(.49f)+Axis5);yield return Snap("launch");
                if(!continuous&&!Flag("-liftShots"))
                {
                    yield return Until(()=>shot==1&&shotTime>.32f&&D(Target(rigTime+.76f),Site(5,X(3.18f,-1)))>1.32f,6,"deliberate miss");
                    flips[0]=true;
                    yield return Until(()=>shot==3&&!clean,3,"reject branch");
                    yield return Until(()=>shot==1&&run.progress==0&&boreLock.enabled,3,"rearmed");
                }
                for(int n=0;n<3;n++)
                {
                    int hit=n;
                    yield return Until(()=>shot==1&&shotTime>.32f&&InWindow&&V.Distance(Target(rigTime+.76f),Site(5,X(3.18f,-1,2.44f)))<Hole-.596f,9,"launch "+n);
                    flips[0]=true;
                    if(hit==0&&Flag("-liftPlates"))
                    {
                        yield return new WaitForSeconds(.54f);yield return Snap("flight");
                    }
                    if(hit==1&&Flag("-liftShots"))
                    {
                        yield return new WaitForSeconds(1.65f);yield return Snap("return");
                    }
                    yield return Until(()=>stage==8||stage==6||run.progress>hit,4,"ring contact");
                }
                yield return TurnCheck(1);
                yield return Polarity(1,-1);
                yield return StationAt(Port(8,0),Port(8,1));yield return Snap("arc");
                Physics.SyncTransforms();
                foreach(float x in new[]{-5f,0f,5f})
                {
                    V approach=Site(8,X(x,-2.07f,.5f));
                    Check(Physics.SphereCast(approach,.47f,Basis(8)*V.forward,out var hit,3.3f,1)
                        &&hit.distance>.72f&&hit.distance<1.1f,"arc guard "+x);
                    Check(Physics.Raycast(approach,V.down,out var floor,1f,1)&&Abs(floor.point.y)<.04f,"arc floor "+x);
                }
                for(int n=0;n<600&&stage==8;n++)
                {
                    if(rooms.CartVelocity*poles[0]<-.12f)flips[0]=true;
                    yield return tick;
                }
                Check(stage==9,"both bearings");
                if(continuous)
                {
                    yield return Walk(At(43,60),At(44,60));
                }
                yield return StationAt(Site(9,X(-4,-3)),Site(9,X(4,-3)));yield return Snap("ore");
                for(int n=0;n<3;n++)
                {
                    int hit=n;
                    yield return Polarity(-1,-1);
                    yield return StationAt(Site(9,X(n==1?-2:-3,-1.07f)),Site(9,X(n==0?3:n==1?4:2,-1.07f)));
                    yield return Until(()=>stage==10||run.progress>hit,9,"magnetic balance "+n);
                }
                if(continuous)
                {
                    yield return new WaitForSeconds(1.3f);
                    yield return Walk(At(43,30),At(44,30));
                    yield return Walk(At(43,23),At(44,23));
                }
                yield return StationAt(Port(10,0),Port(10,1));yield return Snap("wheel");
                yield return new WaitForSeconds(2);
                flips[1]=true;yield return new WaitForSeconds(.15f);
                Check(failures>0&&waterValue==0,"wrong order");
                yield return new WaitForSeconds(2.9f);
                flips[0]=true;yield return new WaitForSeconds(1.05f);
                Check(failures==2&&waterValue==0,"slow release");
                yield return new WaitForSeconds(2.9f);
                for(int n=0;n<22&&stage==10;n++){flips[n%2]=true;yield return new WaitForSeconds(.31f);}
                Check(stage==11,"ratchet");
                yield return TurnCheck(2);
                yield return new WaitForSeconds(3.25f);
                yield return Snap("lift");
                b.drive[0]=b.drive[1]=V.back;
                yield return Until(()=>D(pos[0],C)<1.42f&&D(pos[1],C)<1.42f,7,"enter on foot");
                b.drive[0]=b.drive[1]=V.zero;
                yield return Until(()=>ride>0,2,"boarding");
                yield return new WaitForSeconds(3.4f);yield return Snap("ascending");
                yield return Until(()=>stage==14,6,"summit");
                yield return Snap("exit");
                var saved=JsonUtility.FromJson<Run>(PlayerPrefs.GetString(key));
                Check(saved.stage==14&&!saved.ticket&&saved.heading[0]==2&&saved.heading[1]==1&&saved.heading[2]==0,"final save");
                resumeCheck=true;Reload();
            }
        }
    }
}
