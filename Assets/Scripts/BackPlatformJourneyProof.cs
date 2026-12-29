using System.Collections;
using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;

namespace PolarityFacility
{
    public sealed partial class BackPlatform
    {
        // Unlike Travel(), this proof never relocates either player between
        // goals. Use discrete keyboard directions, real pressure edges, the
        // same animation clock and two 20 ms PhysX ticks per rendered frame.
        IEnumerator JourneyReview(string path)
        {
            const float dt=.04f;
            int left=Flag("-swapDrivers")?1:0,right=1-left;
            string prefix=path+"journey-"+(left==0?"a":"b")+"-";
            int frames=0,steps=0,offscreen=0,hints=0;
            float biggestMove=0;
            V Here(int i)=>MagnetRules.Planar(bodies[i].position);
            V Keys(int i,V goal)
            {
                V offset=goal-Here(i)-MagnetRules.Planar(bodies[i].linearVelocity)*.10f;
                float threshold=Max(.10f,Max(Abs(offset.x),Abs(offset.z))*.38f);
                return new V(Abs(offset.x)>threshold?Sign(offset.x):0,0,Abs(offset.z)>threshold?Sign(offset.z):0);
            }
            IEnumerator Tick(V l,V r,bool fast=false)
            {
                V a=bodies[0].position,b=bodies[1].position;
                if(left==1&&hint==0&&moving<0&&!ended){CycleHint();hints++;}
                if(ended)AdvanceEnding(dt);
                else if(moving>=0)AdvanceMotion(dt);
                else
                {
                    Drive(left==0?l:r,left==0?r:l,fast,fast,dt);
                    Physics.SyncTransforms();
                    for(int k=0;k<2&&!heldByMachine;k++)
                    {
                        PhysicsStep(.02f);Physics.Simulate(.02f);steps++;
                    }
                }
                yield return null;
                if(southFilm&&southHud)yield return ReviewShot(prefix+frames.ToString("D4")+".png");
                else yield return new WaitForEndOfFrame();
                frames++;
                if(ended)yield break;
                float delta=Max(Dist(a,bodies[0].position),Dist(b,bodies[1].position));
                biggestMove=Max(biggestMove,delta);
                Check(delta<1f,$"QA-01 discontinuity at frame {frames}, step {s.step[8]}, motion {moving}, delta {delta:F3}");
                for(int i=0;i<2;i++)
                {
                    V uv=cams[cams[1].enabled?i:0].WorldToViewportPoint(ball[i].position);
                    if(frames>6&&(uv.y<.095f||uv.y>.92f||uv.x<.025f||uv.x>.975f||uv.z<0))offscreen++;
                }
            }
            IEnumerator Roll(string name,V l,V r,bool fast=false)
            {
                Debug.Log($"JOURNEY {frames} {name} from {Here(left)} / {Here(right)}");
                for(int n=0;n<450;n++)
                {
                    if(heldByMachine)yield break;
                    float error=Max(Dist(Here(left),l),Dist(Here(right),r));
                    if(error<.24f&&Max(bodies[0].linearVelocity.magnitude,bodies[1].linearVelocity.magnitude)<.42f)yield break;
                    yield return Tick(Keys(left,l),Keys(right,r),fast&&error>2.7f);
                }
                Check(false,$"QA-01 stuck at {name} {Here(left)} / {Here(right)} wanted {l} / {r}, {message}");
            }
            IEnumerator Pause(int ticks)
            {
                for(int n=0;n<ticks;n++)yield return Tick(V.zero,V.zero);
            }
            IEnumerator Watch(int id)
            {
                Check(moving==id,$"QA-01 expected motion {id}, got {moving} at {frames}, {Here(left)} / {Here(right)} {Objective()}");
                for(int n=0;n<170&&moving>=0;n++)yield return Tick(V.zero,V.zero);
                Check(moving<0&&!ended,"QA-01 motion timeout "+id);
                yield return Pause(14);
            }
            SouthState(false);
            V c=site[0];
            Stand(c+new V(left==0?-2:2,0,-4),c+new V(left==0?2:-2,0,-4),left==0?-1:1,left==0?1:-1);
            journey=true;Time.captureDeltaTime=dt;
            zoom[0]=0;
            yield return Pause(20);
            Check(hint==left&&grounded[0]&&grounded[1],"QA-01 settled start");
            yield return Roll("locks",c+Current(7).a,c+Current(7).b);
            yield return Watch(7);
            yield return Roll("hinges",c+Current(7).a,c+Current(7).b);
            yield return Watch(7);
            Check(Done(7)&&s.flipLeft==left,"QA-01 crossed station");
            // Pass through the opening between the yellow guard rails before
            // diverging to the left and middle console pads.
            yield return Roll("approach",new V(-1.9f,0,-73),new V(1.9f,0,-73));
            yield return Roll("guard",new V(-1.9f,0,-69.8f),new V(1.9f,0,-69.8f));
            yield return Roll("console",Seat(2,2),Seat(2,1));
            yield return Watch(9);
            Check(Open(8)&&!cams[1].enabled,"QA-01 train available");
            yield return Pause(42);
            Check(turnLatched&&seat[left]==2&&seat[right]==1&&moving<0&&Open(8),"QA-01 south console drift "+Here(left)+" / "+Here(right));
            if(southHud)yield return ReviewShot(prefix+"held.png");
            yield return Roll("leave plates",new V(-2,0,-63),new V(2,0,-63));
            yield return Roll("south grade",new V(-2,0,-11),new V(2,0,-11),true);
            yield return Roll("flank coach",new V(-4,0,-7),new V(4,0,-7));
            yield return Roll("hub",Current(8).a,Current(8).b);
            yield return Watch(8);
            Check(s.step[8]==1&&lane<0&&s.trainLeft==left,"QA-01 middle station stop");
            yield return Roll("middle",MidStop+Current(8).a,MidStop+Current(8).b);
            Check(lane==8,"QA-01 no relay");
            for(int k=0;k<280&&lane>=0;k++)
            {
                V key=leg==0?V.forward:leg==1?V.right:V.back;
                yield return Tick(leg==1?V.zero:key,leg==1?key:V.zero);
            }
            yield return Watch(8);
            Check(s.step[8]==2&&paper==0&&needle==0,"QA-01 return");
            yield return Roll("desk",c+Current(8).a,c+Current(8).b);
            yield return Pause(10);
            Check(paper==1&&needle==0,"QA-01 feed once "+paper);
            leap[left]=true;yield return Pause(21);
            Check(paper==2&&moving<0,"QA-01 second feed "+paper);
            ChangePole(right);yield return Pause(15);
            Check(needle==1,"QA-01 lower row");
            ChangePole(right);yield return Pause(1);
            yield return Watch(8);
            yield return Roll("doors",c+Current(8).a,c+Current(8).b);
            Check(EnteringCar,"QA-01 both doors");
            for(int k=0;k<40&&!ended;k++)yield return Tick(V.zero,V.zero);
            Check(ended&&s.won&&s.items==37&&s.trainLeft==left,"QA-01 journey result");
            yield return Pause(135);
            Check(endTime>5&&s.won&&hint==left,"QA-01 ending");
            Debug.Log($"SOUTH journey {frames} frames, {steps} physics ticks, {hints} hint requests, largest step {biggestMove:F3} m, {offscreen} outside playable view");
            Check(offscreen==0,"QA-01 journey framing");
            if(southHud&&southFilm)System.IO.File.WriteAllText(prefix+"frames.txt",frames.ToString());
            Time.captureDeltaTime=0;
            FinishSouth("QA-01 continuous station to boarding, left driver "+Player(left));
        }
    }
}
