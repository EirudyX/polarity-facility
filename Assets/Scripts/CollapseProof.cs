using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace PolarityFacility
{
    internal sealed class RouteMovie : IDisposable
    {
        readonly Texture2D texture;
        readonly string prefix;
        internal int Count {get;private set;}
        internal readonly WaitForEndOfFrame EndFrame=new WaitForEndOfFrame();
        internal RouteMovie(string prefix){
            this.prefix=prefix;
            Application.runInBackground=true;
            QualitySettings.vSyncCount=0;
            Application.targetFrameRate=-1;
            Time.captureFramerate=50;
            texture=new Texture2D(Screen.width,Screen.height,TextureFormat.RGB24,false);
        }
        internal void Write(){
            texture.ReadPixels(new Rect(0,0,texture.width,texture.height),0,0,false);
            File.WriteAllBytes(prefix+Count.ToString("D05")+".jpg",texture.EncodeToJPG(90));
            Count++;
        }
        public void Dispose(){UnityEngine.Object.Destroy(texture);Time.captureFramerate=0;}
    }

    public sealed partial class CollapseRun
    {
        private bool proving;

        // Frame-accurate capture uses the normal presentation and both camera viewports.
        private IEnumerator FullCollapseFilm(string prefix)
        {
            using var movie=new RouteMovie(prefix);
            var walk=new CollapseCourse.Input(1,false,false);
            for(int i=0;i<525 && phase==Phase.Lab;i++){
                for(int sub=0;sub<4 && phase==Phase.Lab;sub++){
                    course.Step(.01f,true,walk,walk);
                    CheckLabProgress();
                }
                yield return movie.EndFrame;
                movie.Write();
                yield return null;
            }
            if(phase!=Phase.Tremor){Debug.LogError("FAIL film lab");Application.Quit(1);yield break;}
            for(int i=0;i<65;i++){
                tremorAt=Time.unscaledTime-i*.04f;
                AdvanceTremor(i*.04f);
                yield return movie.EndFrame;
                movie.Write();
                yield return null;
            }
            AdvanceTremor(TremorDuration);
            string result=null;
            bool lead=course.Balls[0].Position.x>=course.Balls[1].Position.x;
            foreach(int step in PlaybackProof(course,v=>result=v,leadA:lead,adjustStep:elapsed=>{
                UpdateGuides(elapsed);
                return guide[0]>=0 || guide[1]>=0?.0096f:.02f;
            },film:true)){
                ConsumeLifeFeedback();
                PlayMechanismEvents();
                yield return movie.EndFrame;
                movie.Write();
                yield return null;
            }
            if(result!=null || !course.Finished){Debug.LogError("FAIL film "+result);Application.Quit(1);yield break;}
            for(int i=0;i<55;i++){yield return movie.EndFrame;movie.Write();yield return null;}
            Debug.Log("PASS collapse film frames "+movie.Count);
            Application.Quit();
        }

        private IEnumerator Proof(string prefix)
        {
            proving = true;
            if(Array.IndexOf(Environment.GetCommandLineArgs(),"-fullFilm")>=0 && !string.IsNullOrEmpty(prefix)){
                yield return FullCollapseFilm(prefix);yield break;
            }
            yield return null;
            string[] arguments = Environment.GetCommandLineArgs();
            bool record = !string.IsNullOrEmpty(prefix) && Array.IndexOf(arguments, "-collapseRecord") >= 0;
            using var replay = record ? new ProofVideo(views, prefix + "-route.mjpg") : null;
            CaptureSplitView(prefix, "-experiment.png");
            for (int i = 0; i < 27; i++)
                course.Step(.02f, true, new CollapseCourse.Input(0, false, true), default);
            LateUpdate();
            CaptureSplitView(prefix, "-charge.png");
            if (!ParticlesSurroundSphere())
            {
                Debug.LogError("FAIL collapse: charging particles must surround the sphere in depth");
                Application.Quit(1);
                yield break;
            }
            course.StartLab();

            var walk = new CollapseCourse.Input(1, false, false);
            for (int i = 0; i < 2100 && phase == Phase.Lab; i++)
            {
                course.Step(.01f, true, walk, walk);
                CheckLabProgress();
                if (replay != null && i % 12 == 0) RenderProofFrame(replay);
            }
            if (phase != Phase.Tremor)
            {
                Debug.LogError("FAIL collapse: both spheres must reach the experiment door");
                Application.Quit(1);
                yield break;
            }
            // Read the charge binds as if both players held them through the transition.
            foreach (float elapsed in new[] { .35f, 1.30f, 2.58f })
            {
                tremorAt = Time.unscaledTime - elapsed;
                AdvanceTremor(elapsed);
                snappedCameras = false;
                LateUpdate();
                CaptureSplitView(prefix, $"-transition-{Mathf.RoundToInt(elapsed * 100):000}.png");
            }
            if (replay != null)
                for (float elapsed = 0; elapsed < TremorDuration; elapsed += .12f)
                {
                    tremorAt = Time.unscaledTime - elapsed;
                    AdvanceTremor(elapsed);
                    RenderProofFrame(replay);
                }
            AdvanceTremor(TremorDuration);
            ReadCharge(0, true);
            ReadCharge(1, true);
            if (phase != Phase.Run || held[0] || held[1] || flipped[0] || flipped[1])
            {
                Debug.LogError("FAIL collapse: stale charge or flip at the end of the normal transition");
                Application.Quit(1);
                yield break;
            }
            Debug.Log("PASS collapse: normal lab door and 2.6 s transition with held inputs cleared");
            snappedCameras = false;
            yield return null;
            CaptureSplitView(prefix, "-descent.png");

            bool benchmark = Array.IndexOf(arguments, "-collapseMetrics") >= 0;
            bool leadA = course.Balls[0].Position.x >= course.Balls[1].Position.x;
            string result = null;
            foreach (int unused in PlaybackProof(course, verdict => result = verdict, suffix =>
            {
                snappedCameras = false;
                LateUpdate();
                CaptureSplitView(prefix, suffix);
                if (suffix == "-machinery.png" || suffix == "-field.png" || suffix.StartsWith("-upper-"))
                {
                    SetInspection(true);
                    LateUpdate();
                    CaptureSplitView(prefix, Path.GetFileNameWithoutExtension(suffix) + "-mono.png");
                    SetInspection(false);
                }
                if (benchmark && (suffix == "-machinery.png" || suffix == "-wing-07.png" || suffix == "-relay.png"))
                    MeasureSplitView(suffix);
            }, leadA, adjustStep: elapsed =>
            {
                UpdateGuides(elapsed);
                return guide[0] >= 0 || guide[1] >= 0 ? .0096f : .02f;
            }, replayFrame: replay == null ? null : _ => RenderProofFrame(replay)))
                yield return null;
            if (result != null)
            {
                Debug.LogError(result);
                Application.Quit(1);
                yield break;
            }
            snappedCameras = false;
            if (replay == null) yield return new WaitForSecondsRealtime(.78f);
            else for (int i = 0; i < 17; i++)
            {
                RenderProofFrame(replay);
                yield return new WaitForSecondsRealtime(.12f);
            }
            CaptureSplitView(prefix, "-exit.png");
            Debug.Log("PASS collapse: experiment exit, two-ball descent, field transfer, relay and shared exit");
            if (LevelNavigation.ChapterProof >= 0 || Array.IndexOf(arguments, "-collapseToDetach") >= 0)
            {
                if (!TryBoardDetachPod())
                {
                    Debug.LogError("FAIL campaign: completed collapse could not enter Detach Pod");
                    Application.Quit(1);
                }
                yield break;
            }
            if (!VerifyGuideAndRecovery(prefix, record))
            {
                Application.Quit(1);
                yield break;
            }
            if (benchmark)
            {
                yield return StressCollapse();
                if (!collapseStressPassed) { Application.Quit(1); yield break; }
            }
            Application.Quit(0);
        }

        public static void VerifyCollapse()
        {
            VerifyRace();
            var simulation = new CollapseCourse();
            VerifyPairAndGuard(simulation);
            VerifySolidContacts(simulation);
            VerifyMechanismThresholds(simulation);
            VerifyUpperAndLife(simulation);
            VerifyGuardSweep(simulation);
            VerifyEveryCheckpoint(simulation);
            VerifyUpperInputs(simulation);
            VerifyRelayRecovery(simulation);
            simulation.StartRun();
            string result = RunProof(simulation);
            if (result != null) throw new InvalidOperationException(result);
            simulation.StartRun(leadA: false);
            result = RunProof(simulation, leadA: false);
            if (result != null) throw new InvalidOperationException("B-led replay: " + result);
            foreach (bool leadA in new[] { true, false })
            {
                simulation.StartRun(leadA);
                int[] current = { -1, -1 };
                var until = new float[2];
                var seen = new int[2, Guides.Length];
                var visited = new bool[2, Guides.Length];
                float seconds = 0;
                result = null;
                foreach (int step in PlaybackProof(simulation, verdict => result = verdict, leadA: leadA,
                    adjustStep: elapsed =>
                    {
                        seconds = elapsed + .02f;
                        UpdateGuides(simulation, elapsed, current, until, seen, visited);
                        return current[0] >= 0 || current[1] >= 0 ? .0096f : .02f;
                    })) { }
                if (result != null || seconds < 165 || seconds > 195)
                    throw new InvalidOperationException($"Guided lead {(leadA ? "A" : "B")} {seconds:F2}s: {result ?? "timing outside V2 target"}");
            }
            Debug.Log("PASS collapse course: two-ball descent, field transfer, relay and shared exit");
        }

        private static void VerifyRace()
        {
            var game=new CollapseCourse();
            game.StartRun();
            var a=game.Balls[0];
            var b=game.Balls[1];
            a.Position.x=5;
            game.Step(.02f,false,default,default);
            if(a.Score!=50 || b.Score!=0)throw new InvalidOperationException("Independent pickup failed");
            a.Chain=4;a.ChainLeft=4;game.ResetRun();
            a.Position.x=5;
            game.Step(.02f,false,default,default);
            if(a.Chain!=0 || a.Score!=50)throw new InvalidOperationException("Pickup duplicated on rewind");
            a.Position=new Vector2(308.48f,2.4f);
            a.RailIndex=-1;
            a.Shield=true;
            game.Step(.02f,false,default,default);
            if(!a.InPlay || a.Shield || a.Protection<=0)throw new InvalidOperationException("Shield failed");
            game.ResetRun();
            a.Position=new Vector2(308.48f,2.4f);
            a.RailIndex=-1;
            game.Step(.02f,false,default,default);
            if(a.InPlay || a.Score!=45)throw new InvalidOperationException("Gate bypass or score penalty failed");
            for(int j=0;j<2;j++)
            {
                game.StartRun();
                float station=CollapseCourse.Stations[j];
                int rail=Array.FindIndex(CollapseCourse.Rails,r=>r.Contains(station) && r.Normal>0);
                a.Position=new Vector2(station+.94f,CollapseCourse.Radius);
                b.Position=new Vector2(station,CollapseCourse.Radius);
                a.RailIndex=b.RailIndex=rail;
                a.Charge=b.Charge=j==0?1:-1;
                for(int k=0;k<90;k++)game.Step(.02f,false,default,default);
                if(game.Locks!=0 || !a.InPlay || !b.InPlay || Mathf.Max(a.Position.x,b.Position.x)>station+1.01f)
                    throw new InvalidOperationException("Unpaired interlock passed "+j);
                game.Step(.02f,false,default,new CollapseCourse.Input(0,true,false));
                if(a.Score!=100 || b.Score!=100)throw new InvalidOperationException("Station payout "+j);
                if((game.Locks & (1<<j))==0)throw new InvalidOperationException("Interlock did not release "+j);
                for(int k=0;k<75;k++)game.Step(.02f,false,default,default);
                if(Mathf.Min(a.Position.x,b.Position.x)<station+3)throw new InvalidOperationException("Stuck after release "+j);
            }
            Debug.Log("PASS both interlocks: hold mismatched players, release after flip and roll clear");
            Debug.Log("PASS collapse race: personal pickups, rewind, shield, airborne gate and penalty");
        }

        private static void VerifyGuardSweep(CollapseCourse simulation)
        {
            float worst = 0;
            foreach (float dt in new[] { .0096f, .02f, .08f })
                foreach (var start in new[] { new Vector2(29.45f, 1.15f), new Vector2(29.45f, 1.10f), new Vector2(33, 1.15f) })
                {
                    simulation.StartRun();
                    var ball = simulation.Balls[0];
                    ball.RailIndex = -1;
                    ball.Charge = -1;
                    ball.Position = start;
                    ball.Velocity = new Vector2(5.2f, 6);
                    for (int step = 0; step < 10; step++)
                    {
                        simulation.Step(dt, false, default, default);
                        Vector2 p = ball.Position;
                        Vector2 nearest = new Vector2(Mathf.Clamp(p.x, 29.5f, 40.7f),
                            Mathf.Clamp(p.y, 1.56f, 1.68f));
                        worst = Mathf.Max(worst, CollapseCourse.Radius - (nearest - p).magnitude);
                    }
                }
            if (worst > .002f) throw new InvalidOperationException($"FAIL collapse: guard residual {worst:F5}");
            Debug.Log($"PASS collapse V2: swept guard ends, inner face and overlap at three step sizes; residual {worst:F5}");
        }

        private static void VerifyUpperAndLife(CollapseCourse simulation)
        {
            foreach (var gate in CollapseCourse.ExtraBeams)
            {
                if (!gate.Upper) continue;
                simulation.StartRun();
                var ball = simulation.Balls[0];
                ball.RailIndex = -1;
                ball.Position = new Vector2(gate.X - .62f, gate.Height);
                ball.Velocity = Vector2.right * 7.8f;
                ball.Pulse = .10f;
                simulation.Step(.04f, false, default, default);
                if (ball.LastCause != (gate.Arc ? CollapseCourse.Cause.Discharge : CollapseCourse.Cause.Beam) ||
                    !simulation.Balls[1].InPlay)
                    throw new InvalidOperationException($"FAIL collapse: upper hazard {gate.X} did not isolate the hit");
            }
            foreach (bool open in new[] { true, false })
            {
                simulation.StartRun();
                var ram = System.Array.Find(CollapseCourse.ExtraRams, x => x.Upper);
                var ball = simulation.Balls[0];
                ball.RailIndex = -1;
                ball.Position = new Vector2(ram.X, CollapseCourse.Ceiling - CollapseCourse.Radius);
                simulation.Time = ((open ? 1.5f : .5f) * Mathf.PI - ram.Phase + 2 * Mathf.PI) / 2.1f;
                simulation.Step(.02f, false, default, default);
                if (ball.InPlay != open)
                    throw new InvalidOperationException($"FAIL collapse: upper ram real phase {open}");
            }
            simulation.StartRun();
            var a = simulation.Balls[0];
            var b = simulation.Balls[1];
            a.RailIndex = -1;
            a.Position = new Vector2(8, -5.3f);
            b.Position.x = 8;
            simulation.Step(.02f, false, default, default);
            float initial = b.Position.x;
            simulation.Step(.02f, false, default, new CollapseCourse.Input(1, false, false, revive: 6));
            if (a.ReviveTaps != 0 || b.Position.x <= initial || CollapseCourse.PairAcceleration(a, b) != Vector3.zero)
                throw new InvalidOperationException("FAIL collapse: wrong player can revive or dead sphere still affects survivor");
            for (int i = 0; i < 5; i++)
                simulation.Step(.02f, false, new CollapseCourse.Input(0, false, false, revive: 1), default);
            if (a.LifeState != CollapseCourse.Life.Down || a.ReviveTaps != 5)
                throw new InvalidOperationException("FAIL collapse: early revival");
            simulation.Step(.02f, false, new CollapseCourse.Input(0, false, false, revive: 1), default);
            if (a.LifeState != CollapseCourse.Life.Ready)
                throw new InvalidOperationException("FAIL collapse: sixth tap must arm safe-track search");
            for (int i = 0; i < 90 && !a.InPlay; i++) simulation.Step(.02f, false, default, default);
            if (a.LifeState != CollapseCourse.Life.Protected || Vector2.Distance(a.Position, b.Position) < .85f)
                throw new InvalidOperationException($"FAIL collapse: revive {a.LifeState} at {a.Position} survivor {b.Position} age {a.DownAge} front {simulation.Front}");
            Debug.Log("PASS collapse V2: upper laser, energized break, ram open/closed, independent hit, six-tap safe revival");
        }

        private static void VerifyEveryCheckpoint(CollapseCourse simulation)
        {
            for (int checkpoint = 0; checkpoint < 4 + CollapseCourse.Wings.Length; checkpoint++)
            {
                simulation.StartRun();
                int rail = checkpoint switch { 0 => 0, 1 => 4, 2 => 5, 3 => 7,
                    _ => CollapseCourse.Wings[checkpoint - 4].Rail };
                float reached = checkpoint switch { 0 => 2.4f, 1 => 32.5f, 2 => 52.5f, 3 => 105.5f,
                    _ => CollapseCourse.Wings[checkpoint - 4].Start + 3.2f };
                float expected = checkpoint switch { 0 => 1.4f, 1 => 31.5f, 2 => 51.4f, 3 => 104.5f,
                    _ => CollapseCourse.Wings[checkpoint - 4].Start + 1.6f };

                for (int i = 0; i < simulation.Balls.Length; i++)
                {
                    var ball = simulation.Balls[i];
                    var surface = CollapseCourse.Rails[rail];
                    ball.Position = new Vector2(reached + i, surface.Contact);
                    ball.RailIndex = rail;
                    ball.Charge = surface.Charge == 1 ? -1 : 1;
                }
                simulation.Step(.02f, false, default, default);
                var fallen = simulation.Balls[1];
                fallen.RailIndex = -1;
                fallen.Position.y = -5.5f;
                simulation.Step(.02f, false, default, default);
                var survivor = simulation.Balls[0];
                if (fallen.InPlay || !survivor.InPlay || simulation.Fault != null || simulation.Checkpoint != checkpoint)
                    throw new InvalidOperationException($"FAIL collapse: checkpoint {checkpoint} did not observe the staged fall");
                survivor.RailIndex = -1;
                survivor.Position.y = -5.5f;
                simulation.Step(.02f, false, default, new CollapseCourse.Input(0, false, false, revive: 6));
                if (simulation.WipeLeft <= 0 || fallen.InPlay)
                    throw new InvalidOperationException($"FAIL collapse: checkpoint {checkpoint} did not prioritize team wipe");
                for (int step = 0; step < 70 && simulation.WipeLeft > 0; step++)
                    simulation.Step(.02f, false, default, default);
                if (simulation.Fault != null || simulation.RelayUsed || simulation.RelayOpen || simulation.Time != 0 ||
                    fallen.RailIndex != rail ||
                    Mathf.Abs(Mathf.Min(simulation.Balls[0].Position.x, fallen.Position.x) - expected) > .001f ||
                    simulation.Balls[0].Velocity != Vector2.zero)
                    throw new InvalidOperationException($"FAIL collapse: checkpoint {checkpoint} restored an invalid state");
                bool aLaser = false, bLaser = false;
                var a = simulation.Balls[0];
                bool leadA = a.Position.x > fallen.Position.x;
                for (int step = 0; step < 1600 && simulation.Checkpoint == checkpoint && !simulation.Finished &&
                    a.InPlay && fallen.InPlay; step++)
                    simulation.Step(.02f, false, ProofInput(a, fallen, leadA, ref aLaser),
                        ProofInput(fallen, a, !leadA, ref bLaser));
                if (!simulation.Finished && simulation.Checkpoint <= checkpoint)
                    throw new InvalidOperationException($"FAIL collapse: resume from checkpoint {checkpoint} stuck at " +
                        $"{a.Position.x:F1}/{fallen.Position.x:F1}, {a.LastCause}/{fallen.LastCause}");
            }
            Debug.Log($"PASS collapse D05: all {4 + CollapseCourse.Wings.Length} checkpoints reset and resume to the next checkpoint or exit");
        }

        private static void VerifyMechanismThresholds(CollapseCourse simulation)
        {
            float height = CollapseCourse.LaserHeight;
            float limit = CollapseCourse.Radius + CollapseCourse.LaserHalfHeight;
            if (!CollapseCourse.LaserHits(new Vector2(CollapseCourse.Laser, height + limit - .001f)) ||
                CollapseCourse.LaserHits(new Vector2(CollapseCourse.Laser, height + limit + .001f)))
                throw new InvalidOperationException("FAIL collapse: laser vertical edge");
            float reach = CollapseCourse.PistonReach + CollapseCourse.Radius;
            Vector2 center = new Vector2(CollapseCourse.PistonX, CollapseCourse.PistonHeight + CollapseCourse.Radius - .001f);
            if (!CollapseCourse.PistonHits(center, reach - .001f) || CollapseCourse.PistonHits(center, reach + .001f) ||
                CollapseCourse.PistonHits(center + Vector2.up * .002f, reach - .001f))
                throw new InvalidOperationException("FAIL collapse: piston travel and height limits");

            simulation.StartRun();
            var sample = simulation.Balls[0];
            sample.Position = new Vector2(CollapseCourse.TurnFieldStart, 1.7f);
            sample.Velocity = new Vector2(5, 0);
            var gravity = Vector2.down * 10;
            Vector2 positive = simulation.Field(sample, gravity, false);
            sample.Charge = -1;
            Vector2 negative = simulation.Field(sample, gravity, false);
            sample.Position.x = CollapseCourse.TurnFieldEnd;
            if (positive.y <= 10 || (positive + negative).sqrMagnitude > .0001f ||
                simulation.Field(sample, gravity, false) != Vector2.zero)
                throw new InvalidOperationException("FAIL collapse: field boundary and polarity");
            Debug.Log("PASS collapse: laser clearance, piston travel and height, field boundaries and opposite charges");
        }

        private bool VerifyGuideAndRecovery(string prefix, bool record)
        {
            course.StartRun();
            ResetAttemptPresentation();
            course.Balls[0].Position.x = 72.6f;
            course.Balls[1].Position.x = 58f;
            UpdateGuides(100);
            if (guide[0] != 5 || guide[1] != 3)
            {
                Debug.LogError("FAIL collapse: staggered players need separate field and laser prompts");
                return false;
            }
            UpdateGuides(104);
            if (guide[0] != -1 || guide[1] != -1)
            {
                Debug.LogError("FAIL collapse: expired guidance replayed in the same attempt");
                return false;
            }

            course.StartRun();
            ResetAttemptPresentation();
            bool aLaser = true, bLaser = false;
            var a = course.Balls[0];
            var b = course.Balls[1];
            using var failure = record ? new ProofVideo(views, prefix + "-recovery.mjpg") : null;
            for (int step = 0; step < 2200 && a.InPlay && b.InPlay && a.Position.x < 65; step++)
            {
                a.Shield=false; // Force an unshielded laser hit for the recovery scenario.
                course.Step(.02f, false, ProofInput(a, b, true, ref aLaser), ProofInput(b, a, false, ref bLaser));
                if (failure != null && a.Position.x > 49.4f && step % 6 == 0) RenderProofFrame(failure);
            }
            if (a.InPlay || a.LastCause != CollapseCourse.Cause.Beam || !b.InPlay || course.Fault != null)
            {
                Debug.LogError("FAIL collapse: skipped laser jumps must hit the laser");
                return false;
            }
            showContactRanges = true;
            snappedCameras = false;
            LateUpdate();
            CaptureSplitView(prefix, "-laser-fault.png");
            showContactRanges = false;
            for (int step = 0; step < 260 && b.InPlay && b.Position.x < 72; step++)
            {
                course.Step(.02f, false, default, ProofInput(b, a, false, ref bLaser));
                if (failure != null && step % 6 == 0) RenderProofFrame(failure);
            }
            if (!b.InPlay || b.Position.x < 72 || a.InPlay || a.ReviveTaps != 0)
            {
                Debug.LogError("FAIL collapse: the surviving sphere could not cross both original obstacles");
                return false;
            }
            for (int step = 0; step < 180 && b.InPlay && !a.InPlay; step++)
            {
                int taps = step < 48 && step % 8 == 0 ? 1 : 0;
                var input = ProofInput(b, a, false, ref bLaser);
                course.Step(.02f, false, new CollapseCourse.Input(0, false, false, revive: taps), input);
                if (step == 16)
                {
                    LateUpdate();
                    CaptureSplitView(prefix, "-revive-three.png");
                }
                if (failure != null && step % 6 == 0) RenderProofFrame(failure);
            }
            snappedCameras=false;
            LateUpdate();
            CaptureSplitView(prefix, "-reformed.png");
            if (failure != null)
                for (int i = 0; i < 12; i++) RenderProofFrame(failure);
            if (course.Fault != null || a.LifeState != CollapseCourse.Life.Protected || !b.InPlay ||
                a.ReviveTaps != 6 || Vector2.Distance(a.Position, b.Position) < .85f)
            {
                Debug.LogError("FAIL collapse: laser retry left stale state or missed the fallback platform");
                return false;
            }
            Debug.Log("PASS collapse: independent guidance, A laser death, B crosses laser and ram, A uses six taps to reform");
            return true;
        }

        private static void VerifyPairAndGuard(CollapseCourse simulation)
        {
            simulation.StartLab();
            var a = simulation.Balls[0];
            var b = simulation.Balls[1];
            var idle = new CollapseCourse.Input(0, false, false);
            float distance = a.Position.x - b.Position.x;
            simulation.Step(.02f, true, idle, idle);
            if (a.Position.x - b.Position.x >= distance)
                throw new InvalidOperationException("FAIL collapse: opposite charges must pull without input");

            b.Charge = a.Charge;
            a.Velocity = b.Velocity = Vector2.zero;
            distance = a.Position.x - b.Position.x;
            simulation.Step(.02f, true, idle, idle);
            if (a.Position.x - b.Position.x <= distance)
                throw new InvalidOperationException("FAIL collapse: matching charges must repel without input");
            b.Position.x -= CollapseCourse.PairRange;
            if (CollapseCourse.PairAcceleration(a, b) != Vector3.zero)
                throw new InvalidOperationException("FAIL collapse: distant charges must be outside the effective field");

            simulation.StartLab();
            for (int i = 0; i < 60; i++)
                simulation.Step(.02f, true, new CollapseCourse.Input(0, false, false, 1),
                    new CollapseCourse.Input(0, false, false, -1));
            if (a.Depth < 3f || b.Depth > -3f)
                throw new InvalidOperationException("FAIL collapse: both experiment spheres need independent depth movement");
            Debug.Log("PASS collapse: independent 3D experiment room movement");

            simulation.StartRun();
            a.RailIndex = 3;
            a.Charge = -1;
            a.Position = new Vector2(19, CollapseCourse.Rails[3].Contact);
            simulation.Step(.02f, false, new CollapseCourse.Input(0, true, false), idle);
            if (a.RailIndex >= 0 || a.Charge != 1)
                throw new InvalidOperationException("FAIL collapse: early flip must physically leave its rail");
            for (int i = 0; i < 42; i++) simulation.Step(.02f, false, idle, idle);
            if (a.GuardSequence != 1 || a.Charge != -1 || a.Position.y < 2.358f || !a.InPlay)
                throw new InvalidOperationException($"FAIL collapse: real guard impact and polarity recovery {a.GuardSequence}, {a.Position}");

            a.Position.x = 24.3f;
            a.Position.y = CollapseCourse.Rails[3].Contact;
            a.RailIndex = 3;
            simulation.Step(.02f, false, new CollapseCourse.Input(0, true, false), idle);
            if (a.RailIndex >= 0 || a.Charge != 1 || a.GuardSequence != 1)
                throw new InvalidOperationException("FAIL collapse: the rail transition must stay open");
            Debug.Log("PASS collapse: unforced attraction and repulsion, range cutoff and rail guards");
        }

        private static void VerifySolidContacts(CollapseCourse simulation)
        {
            simulation.StartLab();
            var ball = simulation.Balls[0];
            var idle = new CollapseCourse.Input(0, false, false);
            float benchEdge = CollapseCourse.LabBenchFront - CollapseCourse.Radius;
            ball.Position.x = CollapseCourse.LabChargeX;
            ball.Depth = benchEdge - .03f;
            ball.DepthVelocity = 5.3f;
            simulation.Step(.02f, true, new CollapseCourse.Input(0, false, false, 1), idle);
            if (ball.Depth > benchEdge + .001f)
                throw new InvalidOperationException("FAIL collapse: experiment bench must block the sphere");

            float doorEdge = CollapseCourse.LabDoorX - .265f - CollapseCourse.Radius;
            ball.Position.x = doorEdge - .03f;
            ball.Depth = 0;
            ball.Velocity.x = 5.3f;
            simulation.Step(.02f, true, new CollapseCourse.Input(1, false, false), idle);
            if (ball.Position.x > doorEdge + .001f)
                throw new InvalidOperationException("FAIL collapse: the closed isolation door must block the sphere");

            simulation.StartRun();
            ball.RailIndex = -1;
            ball.Charge = -1;
            ball.Position = new Vector2(33f, CollapseCourse.Radius + .035f);
            ball.Velocity = new Vector2(0, -8);
            simulation.Step(.02f, false, idle, idle);
            if (ball.Position.y < CollapseCourse.Radius - .001f || ball.RailIndex >= 0 || ball.Velocity.y <= 0)
                throw new InvalidOperationException("FAIL collapse: a matching charge must bounce off the solid lower rail");

            ball.Charge = 1;
            float underside = CollapseCourse.Ceiling - CollapseCourse.Radius;
            ball.Position = new Vector2(19f, underside - .035f);
            ball.Velocity = new Vector2(0, 8);
            simulation.Step(.02f, false, idle, idle);
            if (ball.Position.y > underside + .001f || ball.RailIndex >= 0 || ball.Velocity.y >= 0)
                throw new InvalidOperationException("FAIL collapse: a matching charge must bounce off the solid underside");

            float endPlane = CollapseCourse.Rails[4].Start - CollapseCourse.Radius;
            ball.Position = new Vector2(endPlane - .035f, -.48f);
            ball.Velocity = new Vector2(7.1f, 0);
            simulation.Step(.02f, false, idle, idle);
            if (ball.Position.x > endPlane + .001f)
                throw new InvalidOperationException("FAIL collapse: the exposed rail end must remain solid");
            Debug.Log("PASS collapse: lab bench, closed door, lower rail, overhead rail and rail end block penetration");
        }

        private static string RunProof(CollapseCourse simulation, bool leadA = true)
        {
            string result = null;
            foreach (int unused in PlaybackProof(simulation, verdict => result = verdict, leadA: leadA)) { }
            return result;
        }

        private static IEnumerable<int> PlaybackProof(CollapseCourse simulation, Action<string> finish,
            Action<string> capture = null, bool leadA = true,
            Func<float, float> adjustStep = null, Action<int> replayFrame = null, bool film=false)
        {
            var relayTrace = new System.Text.StringBuilder();
            int visitedA = 0, visitedB = 0;
            int scenes = 0;
            bool aLaser = false, bLaser = false;
            var a = simulation.Balls[0];
            var b = simulation.Balls[1];
            int room = -1, step = 0;
            int detail=0;
            float[] marks={42,66,141,304,417,579,685,850};
            int upperShots = 0;
            var upperHazards = new[] { 162.5f, 494.5f, 759f };
            for (; step < 16000 && !simulation.Finished && simulation.Fault == null && a.InPlay && b.InPlay; step++)
            {
                float dt = adjustStep?.Invoke(step * .02f) ?? .02f;
                simulation.Step(dt, false, ProofInput(a, b, leadA, ref aLaser),
                    ProofInput(b, a, !leadA, ref bLaser));
                if(capture!=null && detail<marks.Length && a.Position.x>=marks[detail])
                    capture($"-detail-{detail++:00}.png");
                if (step % 6 == 0) replayFrame?.Invoke(step);
                if (a.RailIndex >= 0 && a.RailIndex <= CollapseCourse.FarRail) visitedA |= 1 << a.RailIndex;
                if (b.RailIndex >= 0 && b.RailIndex <= CollapseCourse.FarRail) visitedB |= 1 << b.RailIndex;
                if (step % 8 == 0 && Mathf.Max(a.Position.x, b.Position.x) > CollapseCourse.GapStart - 10 &&
                    Mathf.Min(a.Position.x, b.Position.x) < CollapseCourse.GapStart + 2)
                    relayTrace.Append($" [{simulation.Time:F2} A {a.Position.x - CollapseCourse.GapStart:F2}/{a.Position.y:F2}/p{a.Pulse:F2}/h{a.Held:F2} " +
                        $" B {b.Position.x - CollapseCourse.GapStart:F2}/{b.Position.y:F2}/p{b.Pulse:F2}/h{b.Held:F2}]");
                if (capture != null && room + 1 < CollapseCourse.Wings.Length &&
                    Mathf.Min(a.Position.x, b.Position.x) > CollapseCourse.Wings[room + 1].Start + 14)
                    capture($"-wing-{++room + 1:00}.png");
                if (capture != null && upperShots < upperHazards.Length &&
                    Mathf.Max(a.Position.x, b.Position.x) >= upperHazards[upperShots] - 5.5f)
                    capture($"-upper-{++upperShots}.png");
                if (capture != null && scenes == 0 && b.Position.x >= 56)
                {
                    capture("-machinery.png");
                    scenes++;
                }
                else if (capture != null && scenes == 1 && a.RailIndex == 6 && b.RailIndex == 6)
                {
                    capture("-field.png");
                    scenes++;
                }
                else if (capture != null && scenes == 2 && simulation.RelayUsed &&
                    Mathf.Max(a.Position.x, b.Position.x) >= CollapseCourse.GapStart + 13)
                {
                    capture("-relay.png");
                    scenes++;
                }
                if(film){
                    if(step%2==1)yield return step;
                }else if (step % (replayFrame != null ? 30 : 140) == 0) yield return step;
            }

            const int transfers = (1 << 3) | (1 << 4) | (1 << 5) | (1 << 6) | (1 << 7) | (1 << 8);
            if (simulation.Finished && simulation.BypassOpen && simulation.Locks==3 && simulation.Crown!=0 && simulation.RelayLeader == (leadA ? 0 : 1) &&
                (visitedA & transfers) == transfers && (visitedB & transfers) == transfers)
            {
                Debug.Log($"PASS collapse full route: {step * .02f:F1}s replay time, {simulation.Time:F1}s simulated, " +
                    $"{CollapseCourse.Exit:F1} m, checkpoint {simulation.Checkpoint}, lead {(leadA ? "A" : "B")}");
                finish(null);
                yield break;
            }
            finish($"FAIL collapse: {simulation.Fault ?? "course or transfers incomplete"} at {simulation.Time:F2}s. " +
                $"A=({a.Position.x:F2},{a.Position.y:F2}) rail {a.RailIndex} charge {a.Charge} visited {visitedA}; " +
                $"B=({b.Position.x:F2},{b.Position.y:F2}) rail {b.RailIndex} charge {b.Charge} visited {visitedB}; " +
                $"relay {simulation.RelayUsed}/{simulation.RelayOpen}. Death A={a.LastCause}@{a.HazardId}, B={b.LastCause}@{b.HazardId}. {relayTrace}");
        }

        private void MeasureSplitView(string label)
        {
            const int count = 32;
            double[] elapsed = new double[count];
            var targets = new[] { views[0].targetTexture, views[1].targetTexture };
            RenderTexture unit = RenderTexture.GetTemporary(960, 1080, 24, RenderTextureFormat.DefaultHDR);
            var clock = new System.Diagnostics.Stopwatch();
            long allocated = 0;
            try
            {
                foreach (Camera view in views) view.targetTexture = unit;
                for (int i = -4; i < count; i++)
                {
                    long at = GC.GetAllocatedBytesForCurrentThread();
                    clock.Restart();
                    foreach (Camera view in views) view.Render();
                    clock.Stop();
                    if (i < 0) continue;
                    elapsed[i] = clock.Elapsed.TotalMilliseconds;
                    allocated += GC.GetAllocatedBytesForCurrentThread() - at;
                }
                Array.Sort(elapsed);
                Debug.Log($"Collapse 1080p offscreen split {label}: CPU render submission P95 " +
                    $"{elapsed[Mathf.CeilToInt(count * .95f) - 1]:F2} ms, managed {allocated / count} B per render pair");
            }
            finally
            {
                for (int i = 0; i < views.Length; i++) views[i].targetTexture = targets[i];
                RenderTexture.ReleaseTemporary(unit);
            }
        }

        private static CollapseCourse.Input ProofInput(CollapseCourse.Ball ball, CollapseCourse.Ball other,
            bool lead, ref bool laserJump, float skipUpperAt = -1f)
        {
            float x = ball.Position.x;
            if (x >= CollapseCourse.ExtensionStart)
            {
                bool turn = false, charge = false;
                if(x>412 && x<424)turn=ball.Charge!=(ball.Player==0?1:-1);
                if(x>570 && x<585)turn=ball.Charge!=(ball.Player==0?-1:1);
                if(x>709 && x<718)turn=ball.Charge<0;
                foreach (var cue in CollapseCourse.RouteCharges)
                    if (x >= cue.Start && x < cue.End && ball.RailIndex == cue.Rail && ball.Charge != cue.Target)
                        turn = true;
                if (ball.RailIndex >= 0)
                    foreach (var jump in CollapseCourse.RouteJumps)
                        if (x >= jump.Begin && x < jump.Release &&
                            Mathf.Abs(CollapseCourse.Rails[ball.RailIndex].Height - jump.Height) < .01f &&
                            !(jump.Height > 0 && skipUpperAt > jump.Release && skipUpperAt - jump.Release < 3f))
                            charge = true;
                float gap = CollapseCourse.GapStart;
                charge |= lead && x >= gap - 5.3f && x < gap - .8f;
                int pace = !lead && x > gap - 9 && x < gap && x - other.Position.x > -.65f ? -1 : 0;
                if (x >= CollapseCourse.FinalApproach + 2 && x < gap - 11)
                {
                    float spacing = lead ? x - other.Position.x : other.Position.x - x;
                    if (spacing > 1.9f) pace = lead ? -1 : 1;
                    else if (spacing < .65f) pace = lead ? 1 : -1;
                }
                return new CollapseCourse.Input(pace, turn, charge);
            }
            bool flip = x >= 7.7f && x < 11 && ball.Charge > 0 ||
                ball.RailIndex == 3 && x >= 24.3f && ball.Charge < 0 ||
                ball.RailIndex == 6 && x >= 95.5f && ball.Charge > 0;
            bool laser = !laserJump && x >= 57.3f && x < 59.82f && ball.RailIndex == 5;
            if (laser && x > 59.59f) laserJump = true;
            bool hold = x >= 40.35f && x < 44.36f || laser ||
                x >= 65.6f && x < 67.3f || x >= 76f && x < 77.55f;
            return new CollapseCourse.Input(0, flip, hold);
        }

        private void CaptureSplitView(string prefix, string suffix)
        {
            if (string.IsNullOrEmpty(prefix)) return;
            const int width = 640, height = 720;
            var image = new Texture2D(width * 2, height, TextureFormat.RGB24, false);
            RenderTexture target = RenderTexture.GetTemporary(width, height, 24);
            RenderTexture previous = RenderTexture.active;
            try
            {
                for (int i = 0; i < views.Length; i++)
                {
                    Camera view = views[i];
                    Rect viewport = view.rect;
                    RenderTexture activeTarget = view.targetTexture;
                    try
                    {
                        view.rect = new Rect(0, 0, 1, 1);
                        view.targetTexture = target;
                        view.Render();
                        RenderTexture.active = target;
                        image.ReadPixels(new Rect(0, 0, width, height), i * width, 0);
                    }
                    finally
                    {
                        view.targetTexture = activeTarget;
                        view.rect = viewport;
                    }
                }
                File.WriteAllBytes(prefix + suffix, image.EncodeToPNG());
            }
            finally
            {
                RenderTexture.active = previous;
                RenderTexture.ReleaseTemporary(target);
                Destroy(image);
            }
        }

        private bool ParticlesSurroundSphere()
        {
            bool front = false, back = false, above = false, below = false;
            for (int i = 0; i < sparks.GetLength(1); i++)
            {
                Transform particle = sparks[0, i];
                if (!particle.gameObject.activeSelf) continue;
                Vector3 p = particle.localPosition;
                front |= p.z < -.22f;
                back |= p.z > .22f;
                above |= p.y > .22f;
                below |= p.y < -.22f;
            }
            return front && back && above && below;
        }
    }
}
