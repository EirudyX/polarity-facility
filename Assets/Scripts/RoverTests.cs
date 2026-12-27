using System;
using System.Collections;
using UnityEngine;
using static PolarityFacility.RoverCourse;

namespace PolarityFacility
{
    internal static class RoverTests
    {
        static void Check(bool value,string message){
            if(!value)throw new InvalidOperationException("FAIL Rover "+message);
        }
        internal static Command Drive(RoverCourse r,int i){
            var b=r.P[i];
            var c=new Command();
            int slot=2,sign=b.sign;
            if(r.Zone>=0 && !r.Locked && (r.Zone!=3 || !r.Captured)){slot=1;sign=-r.Desired;}
            else if(r.S<82 && i==0){slot=1;sign=1;}
            else if((r.S>274 && r.S<318)||(r.S>787 && r.S<858)||(r.S>1430 && r.S<1515)){
                slot=0;sign=i==0?1:-1;
            }
            if(slot!=b.slot){
                float dist=Sockets[slot]-b.z;
                if(Mathf.Abs(dist)>.12f)c.move.y=Mathf.Sign(dist);
            }
            if(slot!=2 && b.slot!=2 && b.sign!=sign)c.flip=true;
            var o=r.Target();
            if(slot==2 && b.slot==2 && o!=null && (!o.Door?i==0 && o.s>100 && o.s<1740 && o.s!=1496:
                (o.need&(1<<i))!=0 && (o.hit&(1<<i))==0)){
                float dx=(o.Door?(i==0?o.red:o.blue):o.Mid)-b.aim;
                if(Mathf.Abs(dx)>.25f)c.aim=dx>0?1:-1;
                else if(o.s-r.S<(i==1?24:33) && b.cd<=0)c.fire=true;
            }
            if(i==0 && r.S>30 && r.S<31)c.boost=true;
            return c;
        }
        internal static void Verify(){
            var r=new RoverCourse();
            r.Begin();r.P[0].slot=1;
            for(int n=0;n<75;n++)r.Step(.02f,default,default);
            Check(r.X<=-6.81f,"reach left rail");
            r.Step(.02f,new Command{flip=true},default);
            for(int n=0;n<115;n++){
                r.Step(.02f,default,default);
                Check(Mathf.Abs(r.X)+r.HalfSpan<8.901f,"projected corners");
            }
            Check(r.X>=6.81f && r.Vx==0,"continuous steering across all lanes");
            r.Begin();r.S=239.9f;r.Clock=10;
            foreach(var o in r.Items)if(o.s<240)o.passed=true;
            r.Step(.02f,default,default);
            Check(r.Miss==0 && r.Faults==1 && r.Hp==100,"wrong turn at full health");
            for(int n=0;n<150;n++)r.Step(.02f,default,default);
            Check(r.Miss<0 && r.ReadyTime>0 && r.Turns==0,"impact recovery");
            foreach(int steps in new[]{0,74,75,76}){
                r.Begin(true);
                var gate=r.Target();
                r.P[0].slot=r.P[1].slot=2;
                r.P[0].aim=gate.red;r.P[1].aim=gate.blue;
                var shot=new Command{fire=true};
                r.Step(.02f,shot,steps==0?shot:default);
                for(int k=1;k<=steps;k++)r.Step(.02f,default,k==steps?shot:default);
                Check(gate.gone==(steps<=75),"lock timing "+steps);
            }
            foreach(int dir in new[]{-1,1}){
                r.Begin();r.P[0].sign=dir;r.P[0].slot=1;
                foreach(var obstacle in r.Items)obstacle.passed=true;
                r.Step(.02f,new Command{flip=true},default);
                for(int n=0;n<500;n++)r.Step(.02f,default,default);
                Check(Mathf.Abs(r.X-dir*Limit)<.005f && Mathf.Abs(r.Vx)<.01f,"10 second hold");
            }
            r.Begin(true);r.E=33;
            r.Step(.02f,new Command{boost=true},default);
            Check(r.Boost==0 && r.E>=33,"dual gate reserve");

            r.Begin(true);
            r.P[0].slot=2;r.P[0].aim=0;
            r.Step(.02f,new Command{aim=1},default);
            Check(Mathf.Abs(r.P[0].aim-.32f)<.001f,"tap aim");
            r.Step(.02f,default,default);
            Check(Mathf.Abs(r.P[0].aim-.32f)<.001f,"release aim");
            r.Step(.02f,new Command{fire=true},default);
            Check(r.Target().hit==0,"off target");
            r.P[0].aim=-4.7f;
            for(int j=0;j<20;j++)r.Step(.02f,default,default);
            r.Step(.02f,new Command{fire=true},default);
            Check(r.Target().hit==1,"manual hit");
            for(int j=0;j<76;j++)r.Step(.02f,default,default);
            Check(r.Target().hit==0,"expired lock");
            r.Begin();r.S=1211.7f;
            foreach(var old in r.Items)if(old.s<1211)old.passed=true;
            r.P[0].slot=2;r.P[0].aim=-3;
            r.Step(.02f,new Command{fire=true},default);
            Check(r.Speed==0 && r.Hp==100,"late bridge shot");
            for(int j=0;j<18;j++)r.Step(.02f,default,default);
            Check(r.S>1211.8f && r.Hp==100,"bridge release");
            r.Begin();r.S=1373;foreach(var old in r.Items)if(old.s<1373)old.passed=true;r.P[0].slot=1;r.P[0].sign=-1;
            for(int j=0;j<200 && r.Faults==0;j++)r.Step(.02f,default,default);
            Check(r.Faults==1,"single pilot escaped gravity");
            r.Begin(true);
            for(int j=0;j<650;j++)r.Step(.02f,default,default);
            Check(r.Hp==75 && r.Speed==0 && r.S<904,"closed door must brake and damage once");
            r.E=0;
            for(int j=0;j<150;j++)r.Step(.02f,default,default);
            Check(r.E==0 && r.Hp==75,"energy recovery");
            r.Begin();
            r.Step(.02f,new Command{boost=true},new Command{boost=true});
            Check(r.Speed==24 && r.E==62,"paired boost charged twice");
            r.Begin();
            for(int j=0;j<260;j++)r.Step(.02f,Drive(r,0),default);
            Check(r.Nears==0 && r.Hp==100,"edge pass");
            r.Begin(true);r.S=840;r.E=0;foreach(var cell in r.Items)if(cell.s<840)cell.passed=true;
            r.P[0].slot=0;
            for(int j=0;j<50;j++)r.Step(.02f,default,default);
            Check(r.E==0,"single pilot charged");
            r.P[1].slot=0;r.P[1].sign=1;
            for(int j=0;j<50;j++)r.Step(.02f,default,default);
            Check(r.E==0,"like signs charged");
            r.P[1].sign=-1;
            for(int j=0;j<63;j++)r.Step(.02f,default,default);
            Check(Mathf.Abs(r.E-24.24f)<.02f,"pair charge");
            foreach(float offset in new[]{.12f,.19f,0f}){
                r.Begin();r.S=66;r.X=-3-Width-offset;
                r.Items[0].approach=.01f;r.Items[0].narrow=.5f;
                for(int j=0;j<55;j++)r.Step(.02f,default,default);
                Check(r.Nears==(offset==.12f?1:0),"clearance "+offset);
            }
            foreach(float bend in Corners){
                foreach(int frames in new[]{14,15}){
                    r.Begin();r.Clock=4;r.S=bend-frames*.32f;
                    foreach(var obstacle in r.Items)if(obstacle.s<bend)obstacle.passed=true;
                    foreach(var pilot in r.P){pilot.slot=1;pilot.sign=-r.Desired;}
                    for(int j=0;j<=frames;j++)r.Step(.02f,default,default);
                    Check((r.Miss>=0)==(frames==14),"bend timing "+bend+" "+frames);
                }
                Road(bend,out var before);Road(bend+Arc,out var after);
                Check(Mathf.Abs(Quaternion.Angle(before,after)-90)<.01f,"bend angle");
            }
            r.Begin();
            int warpSteps=0;
            for(int j=0;j<13000 && !r.Done;j++){
                r.Step(.02f,Drive(r,0),Drive(r,1));
                Check(r.Faults==0 && r.Hp==100,$"route damage at {r.S} {r.Notice} energy {r.E}");
                if(r.Speed==32)warpSteps++;
                Check(Mathf.Abs(r.X)<=Limit+.001f,"outside deck");
            }
            Check(r.Done && r.Turns==3 && r.Faults==0 && r.Captured,"route at "+r.S+" turns "+r.Turns+" faults "+r.Faults+" E "+r.E+" hp "+r.Hp+" "+r.Notice);
            Check(warpSteps>=249 && warpSteps<=251 && r.Hp==100,"warp duration or impact");
            Debug.Log("PASS Rover: steering, aim, lock timeout, solo gravity failure, three 90 degree bends, full run "+r.Clock+" hp "+r.Hp);
        }
    }

    public sealed partial class DetachPodRun
    {
        IEnumerator Showcase(string prefix){
            // Record the actual rendered frame including the two-player HUD.
            var frame=new Texture2D(Screen.width,Screen.height,TextureFormat.RGB24,false);
            var endFrame=new WaitForEndOfFrame();
            int index=0;
            BeginDrive(false);
            for(int step=0;step<9000 && !rover.Done;step++){
                var a=RoverTests.Drive(rover,0);var b=RoverTests.Drive(rover,1);
                if(rover.Faults==0 && rover.S>165 && rover.S<241)b=default;
                rover.Step(.02f,a,b);
                float s=rover.S;
                bool keep=(s>=26 && s<86) || (rover.Faults==0 && s>=212) || rover.Miss>=0 ||
                    (rover.Faults>0 && s>=218 && s<316) || (s>=854 && s<919) ||
                    (s>=1340 && s<1415) || (s>=1740 && s<1894);
                if(step%2!=0)continue;
                if(!keep){if(step%128==0)yield return null;continue;}
                Conform();yield return endFrame;
                frame.ReadPixels(new Rect(0,0,Screen.width,Screen.height),0,0,false);
                System.IO.File.WriteAllBytes(prefix+index.ToString("D05")+".jpg",frame.EncodeToJPG(91));
                index++;
                yield return null;
            }
            Destroy(frame);
            Debug.Log("Showcase frames "+index+" finish "+rover.S+" retries "+rover.Faults);
            Application.Quit(rover.Done?0:1);
        }
        IEnumerator RoverPlayback(string prefix,bool practice){
            if(Array.IndexOf(Environment.GetCommandLineArgs(),"-fullFilm")>=0 && !string.IsNullOrEmpty(prefix)){
                using var movie=new RouteMovie(prefix);
                BeginDrive(practice);
                for(int step=0;step<13000 && !rover.Done;step++){
                    rover.Step(.02f,RoverTests.Drive(rover,0),RoverTests.Drive(rover,1));
                    if(step%2==0)continue;
                    Conform();
                    yield return movie.EndFrame;
                    movie.Write();
                    yield return null;
                }
                if(!rover.Done || rover.Faults!=0){Debug.LogError("FAIL rover film "+rover.S);Application.Quit(1);yield break;}
                state=State.Result;
                Conform();
                for(int i=0;i<55;i++){yield return movie.EndFrame;movie.Write();yield return null;}
                Debug.Log($"PASS rover film frames {movie.Count} time {rover.Clock} hits {rover.Hits} turns {rover.Turns}");
                Application.Quit();yield break;
            }
            if(Array.IndexOf(Environment.GetCommandLineArgs(),"-roverFilm")>=0){
                yield return Showcase(prefix);yield break;
            }
            BeginDrive(practice);
            yield return null;
            int index=0;
            float[] samples=practice?new float[]{814,876,920,965,1000}:new float[]{4,52,221,255,310,600,875,900,1200,1388,1398,1616,1810,2000,2058};
            for(int k=0;k<13000 && !rover.Done;k++){
                rover.Step(.02f,RoverTests.Drive(rover,0),RoverTests.Drive(rover,1));
                if(index<samples.Length && rover.S>=samples[index]){
                    Conform();
                    if(!string.IsNullOrEmpty(prefix)){
                        LevelNavigation.CaptureSceneCamera(view,prefix+"-"+samples[index]+".png");
                        ScreenCapture.CaptureScreenshot(prefix+"-hud-"+samples[index]+".png");
                    }
                    index++;
                    yield return null;
                }
                if(k%125==0){Conform();yield return null;}
            }
            if(rover.Done && rover.Faults==0)Debug.Log("PASS Rover player "+rover.S+" time "+rover.Clock+" hits "+rover.Hits+" turns "+rover.Turns);
            else Debug.LogError("FAIL Rover player at "+rover.S);
            if (LevelNavigation.ChapterProof >= 0 || Array.IndexOf(Environment.GetCommandLineArgs(), "-detachToMutual") >= 0)
            {
                if (rover.Done && rover.Faults == 0)
                {
                    state = State.Result;
                    if (TryEnterMutualSwitch()) yield break;
                }
                Debug.LogError("FAIL rover to mutual switch");
                Application.Quit(1);
                yield break;
            }
            Application.Quit(rover.Done?0:1);
        }
    }
}



