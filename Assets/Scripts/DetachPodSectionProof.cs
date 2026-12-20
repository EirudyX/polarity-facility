using System.Collections;
using System.IO;
using UnityEngine;
using static PolarityFacility.DetachPodCourse;
using Input = PolarityFacility.DetachPodCourse.Input;

namespace PolarityFacility
{
    public sealed partial class DetachPodRun
    {
        private static readonly Input FireTest = new Input(Vector2.zero, fire: true);
        private bool detachStressPassed;

        private IEnumerator StressDetachPod()
        {
            for (int warmup = 0; warmup < 16; warmup++) yield return null;
            var trace = new FacilityFrameProbe();
            int initialObjects = GetComponentsInChildren<Renderer>(true).Length;
            for (int run = 0; run < 20; run++)
            {
                practiceDoor = true;
                Restart();
                state = State.Running;
                course.Travel = 600f - ShipNose - .12f;
                course.Balls[0].Slot = SlotCannon;
                course.Balls[0].Position = CannonSlot;
                camReady = false;
                SyncVisuals();
                AdvanceFlight(.02f, FireTest, default);
                for (int step = 0; step < 72 && course.Travel > DoubleSectionStart + 1f; step++)
                {
                    AdvanceFlight(.02f, default, default);
                    if (step % 5 != 0) continue;
                    yield return null;
                    trace.Sample();
                }
                if (course.Travel != DoubleSectionStart || course.Fault != null || course.Walls[4].Broken != 0 ||
                    course.Balls[0].Slot >= 0 || course.Faults != 1)
                {
                    Debug.LogError($"FAIL detach stress reset {run + 1}");
                    yield break;
                }
            }
            if (GetComponentsInChildren<Renderer>(true).Length != initialObjects)
            {
                Debug.LogError("FAIL detach stress: renderer population changed");
                yield break;
            }
            detachStressPassed = true;
            trace.Log("Detach Pod windowed firing, impact and reset");
            Debug.Log($"PASS detach stress: 20 recoils, impacts and checkpoint resets; renderer count {initialObjects} unchanged");
        }

        private static void VerifyDoorEventContracts()
        {
            foreach (int index in new[] { 4, 7, 9 })
            foreach (int first in new[] { 0, 1 })
            foreach (int interval in new[] { 74, 75, 76 })
            {
                var test = new DetachPodCourse();
                ArmTestWall(test, index);
                test.Step(.02f, first == 0 ? FireTest : default, first == 1 ? FireTest : default);
                Require(test.Events[0].Wall == index && test.Events[0].Cabins == (1 << first) &&
                    test.Events[0].Result == ActionResult.Hit, "first lock event must identify the real target");
                Steps(test, interval - 1);
                test.Step(.02f, first == 1 ? FireTest : default, first == 0 ? FireTest : default);
                Require(test.Walls[index].Open == (interval <= 75), $"window boundary wall={index}, first={first}, steps={interval}");
                Require(CountEvents(test, interval <= 75 ? ActionKind.Opened : ActionKind.Expired) == 1,
                    "opening or expiration must be emitted exactly once");
            }

            var course = new DetachPodCourse();
            ArmTestWall(course, 4);
            course.Step(.02f, FireTest, FireTest);
            Require(course.Walls[4].Open && course.LastFiredMask == 3 && CountEvents(course, ActionKind.Shot) == 2 &&
                CountEvents(course, ActionKind.Opened) == 1 && course.Events[0].Wall == 4 && course.Events[1].Wall == 4,
                "same-step double shot needs two real endpoints and one opening");

            ArmTestWall(course, 4);
            course.Step(.02f, FireTest, default);
            double start = course.Walls[4].FirstHit;
            Steps(course, 22);
            course.Step(.02f, FireTest, default);
            Require(course.Events[0].Result == ActionResult.Duplicate && course.Walls[4].FirstHit == start &&
                Mathf.Abs(course.Events[0].Before - course.Events[0].After - ShotCost) < .0001f,
                "duplicate must cost energy without extending the window");

            ArmTestWall(course, 4);
            course.Travel = 475.5f;
            course.Step(.02f, default, FireTest);
            Require(!course.Walls[2].Open && course.Walls[3].Open && course.Events[0].Wall == 3,
                "older cross-wall targeting still resolves to the true polarity-compatible wall");
            course.Reset();
            course.Balls[0].Slot = SlotCannon;
            course.Step(.02f, FireTest, default);
            Require(course.Events[0].Result == ActionResult.Miss && course.Events[0].Wall == -1 &&
                Mathf.Abs(course.Events[0].Before - course.Events[0].After - ShotCost) < .0001f,
                "unlocked fire consumes one shot without a fabricated target");

            Input dash = new Input(Vector2.zero, dash: true);
            course.Reset();
            course.Step(.02f, dash, dash);
            Require(course.DashesUsed == 1 && course.DashDeniedCount == 0 && course.EventCount == 1 &&
                course.Events[0].Cabins == 3 && Mathf.Abs(course.Events[0].Before - course.Events[0].After - DashCost) < .001f,
                "same-step dash requests must spend one engine charge without a contradictory denial");
            course.Reset();
            course.Balls[0].Slot = SlotCharge;
            course.Step(.02f, dash, default);
            Require(course.Events[0].Kind == ActionKind.Dash && course.Events[0].Result == ActionResult.NotSeated &&
                course.Events[0].Cabins == 1 && course.DashesUsed == 0, "seated dash must identify the requesting cabin");
            Debug.Log("PASS T2-04/05/09: exact shot endpoints, 74/75/76 steps in both orders on three walls, same-tick double hit, duplicate, empty shot and shared dash");
        }

        private static void ArmTestWall(DetachPodCourse course, int index)
        {
            course.Reset();
            course.Travel = course.Walls[index].Travel - 29f;
            course.Elapsed = index == 4 ? 114f : index == 7 ? 186f : 240f;
            for (int player = 0; player < 2; player++) course.Balls[player].Slot = SlotCannon;
        }

        private static int CountEvents(DetachPodCourse course, ActionKind kind)
        {
            int count = 0;
            for (int i = 0; i < course.EventCount; i++) if (course.Events[i].Kind == kind) count++;
            return count;
        }

        private static void VerifyGateEdges()
        {
            foreach (bool dash in new[] { false, true })
            foreach (float deviation in new[] { .19f, .20f, .45f, .46f })
            {
                var test = new DetachPodCourse();
                test.Travel = Gates[0].Travel - ShipNose - .06f;
                test.Lateral = Gates[0].Lane + deviation;
                if (dash) test.DashTimer = .27f;
                bool pass = deviation <= GateTolerance;
                Require(test.ImpactDistance(Gates[0].Travel) > 0 && test.ImpactTime(Gates[0].Travel) < .02f,
                    "gate warning and collision must use the same nose distance and speed");
                test.Step(.02f, default, default);
                Require((test.Fault == null) == pass &&
                    test.NearMisses == (pass && deviation >= NearMissEdge ? 1 : 0) &&
                    test.ImpactDistance(Gates[0].Travel) < 0, $"T2-11 nose or inclusive edge {deviation}, dash={dash}");
            }
            Debug.Log("PASS T2-11: inclusive gate clearance and near-miss boundaries at normal and dash speed");
        }

        private static void VerifyTerminalFlight()
        {
            foreach (int charge in new[] { 1, -1 })
            foreach (int lane in new[] { -1, 0, 1 })
            {
                var test = new DetachPodCourse
                {
                    Travel = SharpTravel - ShipNose - .09f,
                    Lateral = lane
                };
                foreach (Ball ball in test.Balls)
                {
                    ball.Slot = SlotSteer;
                    ball.Position = SteerSlot;
                    ball.Charge = charge;
                }
                test.Step(.02f, default, default);
                Require(test.SharpSide == -charge && test.Fault == null, "matching helm pair must latch the mirrored bend");
                int side = test.SharpSide;
                test.Step(.02f, new Input(Vector2.zero, flip: true), new Input(Vector2.zero, flip: true));
                Require(test.SharpSide == side, "later polarity changes must not reverse the latched branch");
                var pilot = new DetachPodPilot();
                for (int i = 0; i < 1000 && !test.Finished && test.Fault == null; i++)
                {
                    pilot.Next(test, out Input a, out Input b);
                    test.Step(.02f, a, b);
                }
                Require(test.Finished && test.Walls[9].Open, $"terminal route from branch {side}, lane {lane}");

                Vector3 end = FlightPoint(BendEnd, 0, 0, side, out Quaternion rotation);
                Vector3 before = FlightPoint(BendEnd - .02f, 0, 0, side, out _);
                Vector3 after = FlightPoint(BendEnd + .02f, 0, 0, side, out _);
                Require(rotation == Quaternion.identity && Vector3.Distance(end - before, after - end) < .001f,
                    "mirrored bend must be tangent continuous at the straight section");
                Vector3 landing = LandingCoordinates(lane * LaneOffset, 1f);
                Require(landing.x == 0f && landing.z == PadCenter && landing.y == SettledHeight,
                    "finished craft must settle over the pad center independent of initial lane");
            }
            Debug.Log("PASS T2-10: both mirrored exits, three approaches each, latched heading, continuous tangent and centered landing");
        }

        private static void VerifyLowPowerRecovery()
        {
            foreach (int index in new[] { 6, 7, 8 })
            {
                var test = new DetachPodCourse { CheckpointIndex = index, CheckpointEnergy = 20 };
                test.ResetToCheckpoint();
                int chargeSteps = index == 6 ? 50 : 90;
                for (int i = 0; i < chargeSteps; i++)
                {
                    test.Step(.02f, SeekCharge(test.Balls[0]), SeekCharge(test.Balls[1]));
                }
                var pilot = new DetachPodPilot();
                for (int i = 0; i < 12000 && !test.Finished && test.Fault == null; i++)
                {
                    pilot.Next(test, out Input a, out Input b);
                    test.Step(.02f, a, b);
                }
                Require(test.Finished, $"low-power checkpoint {Checkpoints[index]} could not resume after charging: {test.Fault}");
            }
            Debug.Log("PASS T2-06/07: 680, 780 and 910 m at 20 energy have continuing routes after early paired charging");
        }

        private static Input SeekCharge(Ball ball)
        {
            Vector2 delta = ChargeSlot - ball.Position;
            return new Input(delta.sqrMagnitude > .15f * .15f ? delta.normalized : Vector2.zero);
        }

        private IEnumerator ProofDoubleSection(string prefix)
        {
            proving = replayUsesFollowingCamera = true;
            practiceDoor = true;
            yield return null;
            for (int attempt = 0; attempt < 2; attempt++)
            {
                bool succeed = attempt == 0;
                Restart();
                state = State.Running;
                float fireTime = -1f;
                bool firedB = false, sawHalf = false, sawExpired = false, sawCrash = false, reset = false;
                bool readyFrame = false, rangeFrame = false, openFrame = false, passFrame = false;
                using var film = string.IsNullOrEmpty(prefix) ? null : new SectionVideo(view,
                    prefix + (succeed ? "-success.mjpg" : "-timeout.mjpg"));
                for (int tick = 0; tick < 1500 && state == State.Running && !reset; tick++)
                {
                    bool shootA = fireTime < 0 && course.Travel >= 576f && course.Balls[0].Slot == SlotCannon;
                    if (shootA) fireTime = course.Elapsed;
                    bool shootB = succeed && !firedB && fireTime >= 0f && course.Elapsed - fireTime >= .65f;
                    if (shootB) firedB = true;
                    if (hitStop > 0f) hitStop -= .02f;
                    else AdvanceFlight(.02f, SectionInput(0, shootA), SectionInput(1, shootB));
                    if (!readyFrame && succeed && course.Travel >= 565f)
                    {
                        readyFrame = true;
                        SyncVisuals();
                        CaptureFrame(prefix, "-01-closed.png");
                        yield return CaptureScreen(prefix, "-01-closed-hud.png");
                    }
                    if (!rangeFrame && succeed && course.Travel >= 571f)
                    {
                        rangeFrame = true;
                        SyncVisuals();
                        CaptureFrame(prefix, "-02-both-ready.png");
                        yield return CaptureScreen(prefix, "-02-both-ready-hud.png");
                    }
                    if (!sawHalf && course.Walls[4].HalfOpen)
                    {
                        sawHalf = true;
                        SyncVisuals();
                        if (succeed)
                        {
                            CaptureFrame(prefix, "-03-first-lock.png");
                            yield return CaptureScreen(prefix, "-03-first-lock-hud.png");
                        }
                    }
                    if (!openFrame && course.Walls[4].Open && succeed)
                    {
                        openFrame = true;
                        SyncVisuals();
                        CaptureFrame(prefix, "-05-open.png");
                        yield return CaptureScreen(prefix, "-05-open-hud.png");
                    }
                    if (succeed && !passFrame && course.ImpactDistance(600f) <= -.5f)
                    {
                        passFrame = true;
                        SyncVisuals();
                        CaptureFrame(prefix, "-06-through.png");
                        yield return CaptureScreen(prefix, "-06-through-hud.png");
                    }
                    if (!succeed && !sawExpired && CountEvents(course, ActionKind.Expired) > 0)
                    {
                        sawExpired = true;
                        SyncVisuals();
                        CaptureFrame(prefix, "-04-expired.png");
                        yield return CaptureScreen(prefix, "-04-expired-hud.png");
                    }
                    if (!succeed && !sawCrash && course.FaultType == FaultKind.Wall)
                    {
                        sawCrash = true;
                        SyncVisuals();
                        CaptureFrame(prefix, "-07-crash.png");
                        yield return CaptureScreen(prefix, "-07-crash-hud.png");
                    }
                    if (!succeed && sawCrash && course.Fault == null)
                    {
                        reset = true;
                        SyncVisuals();
                        CaptureFrame(prefix, "-08-recovered.png");
                        yield return CaptureScreen(prefix, "-08-recovered-hud.png");
                    }
                    if (tick % 6 == 0)
                    {
                        SyncVisuals();
                        film?.Write();
                        yield return null;
                    }
                }
                if (succeed && (!sawHalf || !openFrame || !passFrame || state != State.Result ||
                    course.Faults != 0 || course.Travel < DoubleSectionEnd) ||
                    !succeed && (!sawHalf || !sawExpired || !sawCrash || !reset ||
                    course.Walls[4].Broken != 0 || Mathf.Abs(course.Travel - DoubleSectionStart) > .001f))
                {
                    Debug.LogError($"FAIL 600 m section {succeed}: half={sawHalf} open={openFrame} expired={sawExpired} crash={sawCrash} reset={reset} at {course.Travel:F1}");
                    Application.Quit(1);
                    yield break;
                }
                Debug.Log(succeed
                    ? "PASS Windows 540–680 m: both seats, first lock, A then B, entire door open, passed and completed"
                    : "PASS Windows 540–680 m: single lock expired, impact stopped flight, restored 540 m without stale lock");
            }
            Application.Quit(0);
        }

        private Input SectionInput(int player, bool fire)
        {
            int slot = course.Travel < 553f ? SlotCharge : SlotCannon;
            Vector2 delta = SlotCenter(slot) - course.Balls[player].Position;
            return new Input(delta.sqrMagnitude < .12f * .12f ? Vector2.zero : delta.normalized, fire: fire);
        }

        private sealed class SectionVideo : System.IDisposable
        {
            private const int Width = 960, Height = 540;
            private readonly Camera camera;
            private readonly FileStream file;
            private readonly Texture2D frame;
            private readonly RenderTexture buffer;

            internal SectionVideo(Camera camera, string path)
            {
                this.camera = camera;
                file = File.Create(path);
                buffer = RenderTexture.GetTemporary(Width, Height, 24);
                frame = new Texture2D(Width, Height, TextureFormat.RGB24, false);
            }

            internal void Write()
            {
                RenderTexture previous = RenderTexture.active, target = camera.targetTexture;
                try
                {
                    camera.targetTexture = buffer;
                    camera.Render();
                    RenderTexture.active = buffer;
                    frame.ReadPixels(new Rect(0, 0, Width, Height), 0, 0, false);
                    byte[] jpeg = frame.EncodeToJPG(78);
                    file.Write(jpeg, 0, jpeg.Length);
                }
                finally
                {
                    camera.targetTexture = target;
                    RenderTexture.active = previous;
                }
            }

            public void Dispose()
            {
                file.Dispose();
                RenderTexture.ReleaseTemporary(buffer);
                Destroy(frame);
            }
        }
    }
}
