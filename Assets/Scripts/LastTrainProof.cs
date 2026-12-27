using System.Collections;
using UnityEngine;

namespace PolarityFacility
{
    public sealed partial class LastTrain
    {
        static int proofPass;
        internal static bool ReplayCheck => proofPass==7;
        static readonly WaitForFixedUpdate Tick = new();

        void Verify(bool ok, string what)
        {
            string stats = $"  room={room} pump={slide:F2}/{rate:F2} sent={sent} A={balls[0].position:F2} B={balls[1].position:F2} rail={slider:F2} brakeOpen={released} time={age:F2} leg={leg} x={axle:F2} v={velocity:F2} seats={seats[0]},{seats[1]}";
            if(ok) { Debug.Log("PASS LastTrain " + what + stats); return; }
            Debug.LogError("FAIL LastTrain " + what + stats);
            Application.Quit(1);
            StopAllCoroutines();
        }

        IEnumerator Snapshot(string id)
        {
            yield return null;
            yield return LevelNavigation.CaptureFrame(ProofPrefix+"-"+id+".png");
        }

        // Steer the actual rigidbodies with the same directional and edge inputs as Update.
        IEnumerator Roll(int i,float x,float z,float tolerance=.19f)
        {
            Vector3 goal=new Vector3(x,0,z);
            float deadline=age+3.5f;
            while(age<deadline && departure==0)
            {
                Rigidbody b=balls[i];
                Vector3 diff=MagnetRules.Planar(goal-b.position);
                if(diff.magnitude<tolerance && MagnetRules.Planar(b.linearVelocity).magnitude<1.3f) break;
                Vector3 error=diff-MagnetRules.Planar(b.linearVelocity)*.078f;
                float Key(float d)=>Mathf.Abs(d)<.088f ? 0 : Mathf.Sign(d);
                drive[i]=new Vector3(Key(error.x),0,Key(error.z)).normalized;
                yield return Tick;
            }
            drive[i]=Vector3.zero;
            Verify(age<deadline,$"roll {i} to {x}, {z}");
        }

        IEnumerator Until(System.Func<bool> condition, float timeout, string what)
        {
            float deadline=age+timeout;
            while(!condition() && age<deadline) yield return Tick;
            Verify(condition(),what);
        }

        IEnumerator BoardTrain()
        {
            yield return Roll(1,4.7f,.02f);
            yield return Roll(1,4.7f,2.8f);
            yield return Roll(1,SeatX,2.93f);
            yield return Roll(1,SeatX,Dock);
            yield return Until(()=>seats[1]==1,1,"first passenger");
            yield return new WaitForSeconds(.7f);
            Verify(departure==0,"single passenger waits");
            yield return Snapshot("one");
            yield return Roll(1,SeatX,3.22f);
            Verify(seats[1]<0,"can disembark");
            yield return Roll(1,SeatX,Dock);
            yield return Roll(0,-4.16f,-.28f);
            yield return Roll(0,-4.16f,2.79f);
            yield return Roll(0,-SeatX,2.92f);
            yield return Roll(0,-SeatX,Dock);
            yield return Until(()=>departure>0,2,"two passengers depart");
            yield return Until(()=>departure>1.15f,2,"leaving");
            yield return Snapshot("leaving");
            yield return Until(()=>leg==Leg.Outbound,4,"arrive in transfer hall");
            Verify(!Cleared && !marks.gameObject.activeSelf && (proofPass!=0 || !Completed),"no early punch");
            yield return Journey(proofPass==4,proofPass==4);
        }

        IEnumerator SetPole(int i,bool n)
        {
            if(north[i]!=n) { flip[i]=true; yield return Tick; }
        }

        IEnumerator Journey(bool reverse,bool badgeRun)
        {
            yield return new WaitForSeconds(1);
            Verify(Home && seats[0]==0 && seats[1]==1,"double load holds at origin");
            yield return Snapshot("transfer");
            int first=reverse?1:0, other=1-first;
            if(reverse)
            {
                ResetTransfer();
                yield return new WaitForSeconds(.6f);
                yield return Roll(1,0,-3.97f);
                yield return Roll(0,0,-2.72f);
                yield return Roll(0,2.1f,-2.65f);
                Verify(Home && rider<0,"both can leave");
                yield return Roll(1,0,-2.89f);
                yield return Roll(1,0,.85f);
            }
            else yield return Roll(1,0,-2.72f);
            yield return Roll(other,3.76f,-2.64f);
            if(reverse)
            {
                yield return Until(()=>axle>1.4f,6,"passes first span");
                jump[first]=true;
                yield return new WaitForSeconds(.31f);
                Verify(velocity==0 && !ground[first],"jump brakes carriage");
            }
            yield return Until(()=>ratcheted && Mathf.Abs(velocity)<.08f,9,"pawl set");
            Verify(axle>3.45f && axle<4.15f,"pull alone insufficient");
            yield return Snapshot("span");
            if(!reverse) yield return SetPole(other,north[first]);
            yield return Roll(other,2.1f,-2.65f);
            if(reverse)
            {
                yield return Until(()=>axle<=3.01f,4,"pawl catches rollback");
                yield return SetPole(first,north[other]);
            }
            yield return Until(()=>leg==Leg.NorthDock,7,"first crossing");
            Verify(pioneer==first && !Cleared,"north opens only for pioneer");
            yield return Roll(first,6,2.86f);
            yield return Until(()=>leg==Leg.Empty,1,"empty N coil");
            if(reverse)
            {
                ResetTransfer();
                yield return new WaitForSeconds(.6f);
                Verify(axle==6 && leg==Leg.Empty && !Door(2),"split checkpoint");
            }
            yield return SetPole(first,true);
            yield return SetPole(other,badgeRun && !reverse);
            if(reverse) yield return Roll(other,.93f,-2.65f);
            yield return Roll(first,6.9f,2.65f);
            if(reverse)
            {
                yield return new WaitForSeconds(5.5f);
                Verify(leg==Leg.Empty && axle>3.68f && axle<4.23f && !unlocked,"north alone runs out of range");
                yield return Roll(other,2.1f,-2.65f);
                yield return Until(()=>leg==Leg.Pickup,8,"catch before retry");
                yield return Roll(other,ReleasePad.x,ReleasePad.z);
                yield return Until(()=>leg==Leg.Empty,2,"release empty again");
                yield return SetPole(other,true);
                yield return Roll(other,2.1f,-2.65f);
            }
            if(badgeRun)
            {
                yield return Until(()=>unlocked && drawer>.9f,10,"balanced drawer");
                yield return Snapshot("balance");
                if(reverse)
                {
                    ResetTransfer();
                    yield return new WaitForSeconds(.45f);
                    Verify(unlocked && !HasPlate,"drawer persists through retry");
                }
                yield return Roll(first,4.75f,3.58f);
                yield return Until(()=>HasPlate,1,"physical badge pickup");
                yield return Roll(first,6.9f,2.65f);
                yield return SetPole(other,false);
            }
            yield return Until(()=>leg==Leg.Pickup,9,"empty return");
            yield return Snapshot("pickup");
            if(reverse) yield return SetPole(other,true);
            yield return Roll(other,3,-2.72f);
            yield return Roll(other,3,-.85f);
            yield return Until(()=>leg==Leg.Inbound,2,"collect passenger");
            if(reverse)
            {
                yield return new WaitForSeconds(.75f);
                Verify(axle==3,"same pole at pickup");
                yield return SetPole(other,false);
            }
            yield return Until(()=>axle>4,5,"inbound");
            yield return Snapshot("inbound");
            yield return Until(()=>leg==Leg.Reunion,6,"north reunion");
            if(reverse)
            {
                ResetTransfer();
                yield return new WaitForSeconds(.6f);
                Verify(leg==Leg.Reunion && seats[1]==other,"reunion retry");
            }
            yield return Roll(first,6,2.84f);
            yield return Roll(first,6,.85f);
            yield return Until(()=>departure>0,2,"final departure");
            yield return Until(()=>departure>1.21f,3,"train through portal");
            yield return Snapshot("depart");
            yield return Until(()=>departure>3.92f,5,"punch");
            string suffix=(Collected?"ticket":"bare")+(HasPlate?"-badge":"");
            yield return Snapshot("punch-"+suffix);
            yield return Until(()=>room==1,4,"letters left behind");
            yield return DepotRoute(reverse,proofPass==7);
            yield return Until(()=>Cleared,8,"return service");
            Verify(Completed && HasPlate==badgeRun && Count==((proofPass>=6?1:0)+(badgeRun?1:0)+(proofPass==7?1:0)),"inventory "+suffix);
            yield return Snapshot("finish-"+suffix);
        }

        IEnumerator Stand(int i,int pad)
        {
            var p=Switches[pad];
            yield return Roll(i,p.x,p.z);
            yield return Until(()=>Here(pad)==i,1,"contact "+pad);
        }

        IEnumerator DepotRoute(bool reverse,bool all)
        {
            yield return new WaitForSeconds(.82f);
            int light=reverse?0:1,anchor=1-light;
            yield return SetPole(light,false);
            yield return SetPole(anchor,true);
            yield return Stand(0,0);
            yield return Stand(1,1);
            yield return Until(()=>heavy==anchor && !spanLock.enabled,2,"load transferred");
            yield return Snapshot("scale");
            for(int i=0;i<2;i++)
            {
                int b=i==0?light:anchor;
                yield return Roll(b,-3.3f,0);
                yield return Roll(b,3.3f,0);
                yield return Stand(b,b+2);
                if(i==0)
                {
                    yield return SetPole(light,true);
                    yield return SetPole(anchor,false);
                    yield return Until(()=>heavy==light,2,"transfer across bridge");
                }
            }
            yield return Until(()=>room==2,4,"mailroom");
            yield return Stand(0,4);
            yield return Stand(1,5);
            if(all)
            {
                yield return Until(()=>mask==4,4,"upper brass");
                yield return SetPole(0,false);
                yield return SetPole(1,true);
                yield return Until(()=>mask==6,4,"lower brass");
            }
            yield return SetPole(0,true);
            yield return SetPole(1,true);
            yield return Until(()=>hits>54 && flyingMail,3,"curving");
            yield return Snapshot("sorter");
            yield return Until(()=>(mask&8)>0,4,"top delivery");
            yield return SetPole(0,false);
            yield return SetPole(1,false);
            yield return Until(()=>Delivered,4,"bottom delivery");
            Verify(!all || Stamped,"postmark");
            yield return Stand(0,6);
            yield return Stand(1,7);
            yield return Until(()=>room==3,4,"arc lift");
            yield return Stand(0,14);
            yield return Stand(1,15);
            if(reverse)
            {
                yield return new WaitForSeconds(5.4f);
                Verify(sent==0,"no static crossing");
                EnterDepot(3);
                yield return new WaitForSeconds(.48f);
                Verify(sent==0 && slide==0 && rate==0,"reset oscillation");
                yield return Stand(0,14);
                yield return Stand(1,15);
            }
            yield return Until(()=>slide>2.68f,4,"first rise");
            if(proofPass==0) yield return Snapshot("pump");
            yield return Until(()=>rate<=0,3,"turning point");
            yield return SetPole(0,false);
            yield return Until(()=>sent==1,5,"left side posted");
            yield return SetPole(0,true);
            yield return Until(()=>sent==3,5,"right side posted");
            yield return Stand(0,16);
            yield return Stand(1,17);
            yield return Until(()=>room==4,4,"signal box");
            yield return new WaitForSeconds(.81f);
            yield return Snapshot("dispatch");
            if(reverse)
            {
                yield return Stand(0,10);
                yield return new WaitForSeconds(.43f);
                Rewind();
                yield return new WaitForSeconds(.42f);
                Verify(Board==6 && Suggest(Board)>=0,"rewind and hint");
                yield return Roll(0,-1.5f,-4);
            }
            int[] route=reverse?new[]{10,11,10,11,10,11,11,9,9,8,9,8}:
                new[]{10,11,11,11,11,11,8,9,9,9,11,11,11,8,8,10,10,10};
            for(int j=0;j<route.Length;j++)
            {
                if(reverse && j==6) yield return Roll(1,4.7f,-4);
                if(reverse && (j==6 || j==10)) yield return Stand(1,13);
                if(reverse && (j==9 || j==11)) yield return Roll(1,4.7f,-4);
                if(standing[0]==route[j])
                {
                    jump[0]=true;
                    yield return new WaitForSeconds(.22f);
                    yield return Until(()=>standing[0]==route[j],1.6f,"repeat pulse");
                }
                else yield return Stand(0,route[j]);
                yield return new WaitForSeconds(.41f);
                Debug.Log($"Shunt {j} cars {location[0]} {location[1]}");
            }
            Verify(aligned,"both letters docked");
            yield return Snapshot("aligned");
            yield return Stand(0,12);
            yield return Stand(1,13);
            yield return Until(()=>departure>5.58f,9,"homecoming");
            yield return Snapshot("home");
        }

        IEnumerator Start()
        {
            if (ProofIndex<0) yield break;
            Application.runInBackground=true;
            Time.timeScale=3;
            yield return new WaitForSeconds(.45f);
            if(proofPass==7)
            {
                Verify(leg==Leg.Outbound && Completed && Collected && !HasPlate,"chapter select / ticket only");
                yield return Journey(false,true);
                proofPass++;
                Restart();
                yield break;
            }
            Verify(!powered && !released && !Docked && slider==0,"fresh run "+proofPass);
            if(proofPass==0 || proofPass==4)
            {
                if(proofPass==0) yield return Snapshot("start");
                yield return Roll(1,1.15f,-.13f);
                Verify(!issued && slider==0,"closed brake");
                if(proofPass==4)
                {
                    jump[1]=true;
                    drive[1]=Vector3.forward;
                    yield return new WaitForSeconds(.4f);
                    Verify(balls[1].position.y>1.16f && balls[1].position.z<0 && !collected,"jump against glass");
                    jump[1]=true;
                    drive[1]=Vector3.zero;
                    yield return new WaitForSeconds(.56f);
                    Verify(ground[1],"no double jump");
                }
                yield return Roll(0,Pad.x,Pad.z);
                yield return Until(()=>slider>.48f,2,"S pulls");
                if(proofPass==4)
                {
                    jump[0]=true;
                    yield return Tick;
                    yield return Tick;
                    float saved=slider;
                    yield return new WaitForSeconds(.35f);
                    Verify(!released && Mathf.Abs(saved-slider)<.01f,"jump stops slider");
                    yield return Until(()=>released,1.5f,"land and resume");
                }
                yield return Roll(1,2.95f,-.16f);
                yield return Until(()=>powered,2,"attraction supplies power");
                yield return Snapshot("power");
                yield return Until(()=>Docked,4,"car arrives");
                Verify(slider==0 && !barrier.enabled,"latched relay and recentered");
                yield return Snapshot("dock");
                yield return BoardTrain();
            }
            else if(proofPass==1 || proofPass==2)
            {
                Verify(!issued && !collected,"unclaimed ticket resets");
                yield return Roll(1,0,Pad.z);
                yield return Until(()=>released,1,"B operates brake");
                yield return Roll(0,-1.52f,-.22f);
                yield return Roll(0,.92f,-.22f);
                yield return Until(()=>powered,2,"N pushes to white contact");
                yield return Until(()=>Docked,4,"relay remains powered");
                Verify(slider==0 && !issued,"no automatic rewind during arrival");
                yield return Until(()=>slider<-.35f,2,"start pushing left");
                yield return Roll(0,-1.16f,-.15f);
                yield return Roll(0,-2.98f,-.18f);
                yield return Until(()=>issued && issueTime>.8f,3,"ticket after power");
                yield return Snapshot("ticket");
                if(proofPass==2)
                {
                    yield return Roll(0,-5.06f,-.36f);
                    yield return Roll(0,-5.06f,Shelf.z);
                    yield return Roll(0,Shelf.x,Shelf.z);
                    yield return Until(()=>collected && Collected,1,"slope pickup and save");
                }
            }
            else if(proofPass==3)
            {
                Verify(issued && collected && Collected,"owned on retry");
                yield return Roll(0,Pad.x,Pad.z);
                yield return Roll(1,-1.12f,-.22f);
                yield return Roll(1,-3f,-.16f);
                yield return Until(()=>slider < -End+.16f,2,"revisit rewind stop");
                Verify(!ticket.gameObject.activeSelf,"no duplicate ticket");
            }
            else if(proofPass==5)
            {
                yield return Roll(1,-1.2f,-1.6f);
                drive[0]=Vector3.forward;
                yield return Until(()=>latched,2,"opposite poles latch");
                drive[0]=Vector3.zero;
                jump[0]=true;
                yield return new WaitForSeconds(.39f);
                Verify(!latched && balls[0].position.y-balls[1].position.y>.7f,"jump breaks contact");
                yield return new WaitForSeconds(.64f);
                drive[0]=Vector3.forward;
                yield return Until(()=>latched,2,"relatch");
                drive[1]=Vector3.forward;
                yield return Until(()=>balls[1].position.z>-.37f,2,"pair at glass");
                drive[0]=drive[1]=Vector3.zero;
                flip[1]=true;
                yield return new WaitForSeconds(.23f);
                Verify(!latched && surge>0 && balls[0].position.z<0 && balls[1].position.z<0 && !issued,"repulsion blocked by glass");
            }
            else if(proofPass==6)
            {
                yield return Roll(1,-1.13f,-.19f);
                yield return Roll(0,Pad.x,Pad.z);
                yield return Until(()=>slider<-.49f,1,"reverse feed");
                yield return Roll(1,-3.3f,-.15f);
                yield return Until(()=>issued && issueTime>.78f,2,"ticket before power");
                Verify(!powered && !collected,"optional branch");
                yield return Roll(1,-3.52f,-.25f);
                yield return new WaitForSeconds(.4f);
                jump[1]=true;
                drive[1]=Vector3.back;
                yield return new WaitForSeconds(.65f);
                drive[1]=Vector3.zero;
                yield return Until(()=>collected,1,"jump onto tray");
                yield return Roll(1,-3.52f,-.2f);
                yield return Roll(1,2.98f,-.18f);
                yield return Until(()=>powered,2,"power after collection");
                yield return Until(()=>Docked,4,"ready with ticket");
                yield return BoardTrain();
            }
            else
            {
                Verify(Collected && collected && HasPlate && Completed && Stamped && Count==3,"both items saved after completion");
                int unlockedRooms=Access;
                ResetCollectibles();
                Verify(Count==0 && Completed && Access==unlockedRooms && PlayerPrefs.GetInt(DepotKey)==5,"reset removes only collectibles");
                ClearTestSaves();
                PlayerPrefs.Save();
                Time.timeScale=1;
                LevelNavigation.ReturnToLevels();
                yield break;
            }
            if (LevelNavigation.ChapterProof >= 0)
            {
                Verify(Cleared, "chapter 01 train exit");
                Time.timeScale = 1;
                ClearTestSaves();
                PlayerPrefs.Save();
                LevelNavigation.ContinueFromTrain();
                yield break;
            }
            if(proofPass==3 || proofPass==4) PlayerPrefs.DeleteKey(TicketKey);
            if(proofPass==4) PlayerPrefs.DeleteKey(PlateKey);
            proofPass++;
            if(ReplayCheck) LevelNavigation.ReturnToLevels();
            else Restart();
        }
    }
}
