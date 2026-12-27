using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace PolarityFacility
{
    // 小关二无头规则检查（T2-01~T2-10 + 急转 + 自动通关）与自动试玩 / 截图。
    public sealed partial class DetachPodRun
    {
        private bool proving;

        private IEnumerator Proof(string prefix)
        {
            proving = replayUsesFollowingCamera = true;
            state = State.Running;
            yield return null;
            try { VerifyDetachPod(); }
            catch (Exception error)
            {
                Debug.LogError(error.Message);
                Application.Quit(1);
                yield break;
            }

            Restart();
            bool useRightBend = Array.IndexOf(Environment.GetCommandLineArgs(), "-detachRightBend") >= 0;
            var pilot = new DetachPodPilot(useRightBend ? -1 : 0);
            var captured = new HashSet<string>();
            bool record = !string.IsNullOrEmpty(prefix) &&
                Array.IndexOf(Environment.GetCommandLineArgs(), "-detachRecord") >= 0;
            using var terminalFilm = record ? new SectionVideo(view, prefix + "-bend-landing.mjpg") : null;
            for (int step = 0; step < 40000 && !course.Finished && course.Fault == null; step++)
            {
                if (hitStop > 0f) hitStop -= .02f;
                else
                {
                    pilot.Next(course, out DetachPodCourse.Input inputA, out DetachPodCourse.Input inputB);
                    AdvanceFlight(.02f, inputA, inputB);
                }
                string tag = null;
                if (course.Charging && course.Travel > 215f) tag = "charge";
                else if (course.Walls[4].Open && course.Travel < 640f) tag = "doublewall";
                else if (course.Travel >= 1189f && course.Travel < 1208f) tag = "sharpturn";
                else if (course.Walls[9].Open) tag = "finalgate";
                if (tag != null && captured.Add(tag))
                {
                    if (terminalFilm == null || course.Travel < 1156f) camReady = false;
                    SyncVisuals();
                    yield return null;
                    CaptureFrame(prefix, "-" + tag + ".png");
                    if (tag == "charge" || tag == "sharpturn")
                        yield return CaptureScreen(prefix, "-" + tag + "-hud.png");
                }
                if (course.Travel > 1156f && terminalFilm != null && step % 6 == 0)
                {
                    SyncVisuals();
                    terminalFilm.Write();
                    yield return null;
                }
                else if (step % 250 == 0) yield return null;
            }
            if (!course.Finished || useRightBend && course.SharpSide != 1)
            {
                Debug.LogError("FAIL detach pod proof: auto route stopped at T=" + course.Travel.ToString("F1") +
                    " fault=" + (course.Fault ?? "none") + " energy=" + course.Energy.ToString("F1"));
                Application.Quit(1);
                yield break;
            }
            for (int frame = 0; frame <= 13; frame++)
            {
                landingProgress = Mathf.Clamp01(frame * .12f / LandingDuration);
                SyncVisuals();
                terminalFilm?.Write();
                yield return null;
            }
            state = State.Result;
            CaptureFrame(prefix, "-finish.png");
            yield return CaptureScreen(prefix, "-hud.png");
            Debug.Log("PASS detach pod proof: route finished in " + course.TotalTime.ToString("F1") + "s, energy " +
                Mathf.CeilToInt(course.Energy) + ", grade " + course.Grade + ", shots " + course.ShotsFired +
                ", near " + course.NearMisses + ", cracks " + course.CracksSmashed + $", branch {course.SharpSide:+0;-0;0}");
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-detachToMutual") >= 0)
            {
                if (!TryEnterMutualSwitch())
                {
                    Debug.LogError("FAIL campaign: Detach Pod result cannot enter Mutual Switch");
                    Application.Quit(1);
                }
                yield break;
            }
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-detachMetrics") >= 0)
            {
                yield return StressDetachPod();
                if (!detachStressPassed) { Application.Quit(1); yield break; }
            }
            Application.Quit(0);
        }

        private IEnumerator CaptureScreen(string prefix, string suffix)
        {
            if (string.IsNullOrEmpty(prefix)) yield break;
            yield return new WaitForEndOfFrame();
            Texture2D image = ScreenCapture.CaptureScreenshotAsTexture();
            if (image == null) yield break;
            File.WriteAllBytes(prefix + suffix, image.EncodeToPNG());
            Destroy(image);
        }

        private void CaptureFrame(string prefix, string suffix)
        {
            if (string.IsNullOrEmpty(prefix) || view == null) return;
            const int width = 1280, height = 720;
            RenderTexture target = RenderTexture.GetTemporary(width, height, 24);
            RenderTexture previous = RenderTexture.active;
            var image = new Texture2D(width, height, TextureFormat.RGB24, false);
            try
            {
                view.targetTexture = target;
                view.Render();
                RenderTexture.active = target;
                image.ReadPixels(new Rect(0, 0, width, height), 0, 0);
                image.Apply();
                File.WriteAllBytes(prefix + suffix, image.EncodeToPNG());
            }
            finally
            {
                view.targetTexture = null;
                RenderTexture.active = previous;
                RenderTexture.ReleaseTemporary(target);
                Destroy(image);
            }
        }

        // ── 无头规则检查 ────────────────────────────────────────────────

        public static void VerifyDetachPod() => RoverTests.Verify();
        private static void VerifyLegacyPod()
        {
            VerifySlots();
            VerifyCharge();
            VerifyWalls();
            VerifyDoorEventContracts();
            VerifyCrackDash();
            VerifyBattery();
            VerifyNearMiss();
            VerifyGateEdges();
            VerifySharpTurn();
            VerifyTerminalFlight();
            VerifyLowPowerRecovery();
            VerifyCheckpoint();
            VerifyFullRoute();
            Debug.Log("PASS detach pod: slots, charge, walls, dash, battery, near-miss, sharp turn, checkpoint and full route");
        }

        private static void Require(bool condition, string message)
        {
            if (!condition) throw new InvalidOperationException("FAIL detach pod: " + message);
        }

        private static void Steps(DetachPodCourse course, int count,
            DetachPodCourse.Input a = default, DetachPodCourse.Input b = default)
        {
            for (int i = 0; i < count; i++) course.Step(.02f, a, b);
        }

        private static void VerifySlots()
        {
            var course = new DetachPodCourse();
            var idle = default(DetachPodCourse.Input);
            var ball = course.Balls[0];

            ball.Position = new Vector2(-.7f, 0f);
            for (int i = 0; i < 24; i++)
                course.Step(.02f, new DetachPodCourse.Input(new Vector2(1f, 0f)), idle);
            Require(ball.Slot < 0, "rolling across the steer alcove must not snap");

            course.Reset();
            ball = course.Balls[0];
            ball.Position = DetachPodCourse.SteerSlot;
            Steps(course, 12);
            Require(ball.Slot == DetachPodCourse.SlotSteer, "ball must snap after settling 0.2s in the steer alcove");
            Require(course.Lateral < -.05f, "positive charge in the steer slot must steer left");

            Steps(course, 10, new DetachPodCourse.Input(new Vector2(0f, 1f)));
            Require(ball.Slot < 0, "holding any direction 0.2s must release a snapped ball");
            Steps(course, 30);
            Require(ball.Slot < 0, "a released ball must not snap back while resting inside the alcove");
            Steps(course, 14, new DetachPodCourse.Input(new Vector2(0f, 1f)));
            Require((ball.Position - DetachPodCourse.SteerSlot).magnitude > DetachPodCourse.SlotRadius,
                "holding the direction must carry a released ball out of the slot radius");
            ball.Position = DetachPodCourse.SteerSlot;
            Steps(course, 14);
            Require(ball.Slot == DetachPodCourse.SlotSteer, "after leaving the alcove the ball must be able to settle again");

            course.Reset();
            ball = course.Balls[0];
            ball.Charge = -1;
            ball.Position = DetachPodCourse.SteerSlot;
            Steps(course, 12);
            Require(ball.Slot == DetachPodCourse.SlotSteer && course.Lateral > .05f,
                "negative charge in the steer slot must steer right");

            course.Reset();
            ball = course.Balls[0];
            for (int i = 0; i < 80; i++)
                course.Step(.02f, new DetachPodCourse.Input(new Vector2(1f, 0f)), idle);
            Require(ball.Position.x <= DetachPodCourse.CabinHalfWidth + .001f, "ball must stay inside its cabin");
            Debug.Log("PASS detach pod T2-01/02: slot settle 0.2s, release 0.2s, no false snap while rolling");
        }

        private static void VerifyCharge()
        {
            var course = new DetachPodCourse();
            var idle = default(DetachPodCourse.Input);
            course.Energy = 60f;
            course.Balls[0].Position = DetachPodCourse.ChargeSlot;
            course.Balls[1].Position = DetachPodCourse.ChargeSlot;
            Steps(course, 14);
            Require(course.Balls[0].Slot == DetachPodCourse.SlotCharge &&
                    course.Balls[1].Slot == DetachPodCourse.SlotCharge, "both spheres must settle in their charge alcoves");
            Require(course.Charging, "opposite charges in the charge slots must charge");
            float before = course.Energy;
            Steps(course, 20);
            Require(course.Energy > before + 3f, "charging must raise energy");

            Steps(course, 1, new DetachPodCourse.Input(Vector2.zero, true));
            float sameBefore = course.Energy;
            Steps(course, 10);
            Require(!course.Charging && course.ChargeMismatch, "same-charge pair must not charge and must flag mismatch");
            Require(course.MismatchPulse > 0f, "mismatch must raise the short pulsing hint");
            Require(course.Energy < sameBefore, "mismatch must keep draining energy");

            course.Reset();
            course.Energy = 60f;
            course.Balls[0].Position = DetachPodCourse.ChargeSlot;
            Steps(course, 14);
            Require(course.Balls[0].Slot == DetachPodCourse.SlotCharge && !course.Charging,
                "a single ball in the charge alcove must not charge");

            course.Reset();
            course.Energy = 99f;
            course.Balls[0].Position = DetachPodCourse.ChargeSlot;
            course.Balls[1].Position = DetachPodCourse.ChargeSlot;
            Steps(course, 100);
            Require(course.Energy <= DetachPodCourse.MaxEnergy + .001f &&
                    course.Energy >= DetachPodCourse.MaxEnergy - .01f, "charge must cap at max energy");
            Debug.Log("PASS detach pod T2-03: opposite-only charging, mismatch hint and single-ball no-charge");
        }

        private static void VerifyWalls()
        {
            var idle = default(DetachPodCourse.Input);

            // 单色墙 +：B 的负电炮打不开且照扣电；A 的正电炮才打得开
            var course = new DetachPodCourse();
            course.Travel = 318f;
            course.Balls[0].Position = DetachPodCourse.CannonSlot;
            course.Balls[1].Position = DetachPodCourse.CannonSlot;
            Steps(course, 14);
            Require(course.Balls[0].Slot == DetachPodCourse.SlotCannon &&
                    course.Balls[1].Slot == DetachPodCourse.SlotCannon, "both spheres must settle in the cannon alcoves");
            float energy = course.Energy;
            Steps(course, 1, idle, new DetachPodCourse.Input(Vector2.zero, false, true));
            Require(!course.Walls[0].Open, "the negative cannon must not open the positive wall");
            Require(Mathf.Abs(energy - course.Energy - DetachPodCourse.ShotCost) < .3f, "firing must cost 10% energy");
            Steps(course, 20);
            Steps(course, 1, new DetachPodCourse.Input(Vector2.zero, false, true), idle);
            Require(course.Walls[0].Open, "the positive cannon must open the positive wall");

            // 负电墙：B 仓负电炮打开
            course = new DetachPodCourse();
            course.Travel = 403f;
            course.Balls[1].Position = DetachPodCourse.CannonSlot;
            Steps(course, 14);
            Steps(course, 1, idle, new DetachPodCourse.Input(Vector2.zero, false, true));
            Require(course.Walls[1].Open, "the negative cannon must open the negative wall");

            // 双色墙（600m）：单边半开、窗口过期复位、窗口内先后命中开门
            course = new DetachPodCourse();
            for (int i = 0; i < 4; i++) { course.Walls[i].Open = true; course.Walls[i].Broken = course.Walls[i].Parts; }
            course.Travel = 574f;
            course.Balls[0].Position = DetachPodCourse.CannonSlot;
            course.Balls[1].Position = DetachPodCourse.CannonSlot;
            Steps(course, 14);
            DetachPodCourse.Wall wall = course.Walls[4];
            Require(wall.Travel - course.Travel <= DetachPodCourse.CannonRange, "the double wall must be within cannon range");
            Steps(course, 1, new DetachPodCourse.Input(Vector2.zero, false, true), idle);
            Require(!wall.Open && wall.Broken == 1 && wall.HalfOpen, "one part hit must only half-open the double wall");
            Steps(course, 80);
            Require(!wall.Open && wall.Broken == 0, "the half-open window must reset after the window expires");
            Steps(course, 20);
            float before = course.Energy;
            Steps(course, 1, new DetachPodCourse.Input(Vector2.zero, false, true), idle);
            Steps(course, 25);
            Steps(course, 1, idle, new DetachPodCourse.Input(Vector2.zero, false, true));
            Require(wall.Open, "both parts hit inside the window must open the double wall");
            Require(before - course.Energy > DetachPodCourse.ShotCost * 1.5f, "both parts must be charged");
            Steps(course, 140);
            Require(course.Fault == null && course.FaultType == DetachPodCourse.FaultKind.None,
                "passing an opened wall must not fault");

            // 未打开就撞墙 → 失败
            course = new DetachPodCourse();
            course.Travel = 595f;
            Steps(course, 20);
            Require(course.FaultType == DetachPodCourse.FaultKind.Wall && !course.Finished,
                "reaching a closed wall must fault");

            // 终点双色门（1225m）：两球各打一处 → 破门 → 冲线完成
            course = new DetachPodCourse();
            for (int i = 0; i < 9; i++) { course.Walls[i].Open = true; course.Walls[i].Broken = course.Walls[i].Parts; }
            course.Travel = 1203f;
            course.CheckpointIndex = 9;
            course.Balls[0].Position = DetachPodCourse.CannonSlot;
            course.Balls[1].Position = DetachPodCourse.CannonSlot;
            Steps(course, 14);
            DetachPodCourse.Wall gate = course.Walls[9];
            Require(gate.Kind == DetachPodCourse.WallKind.FinalGate, "the last wall must be the final gate");
            Steps(course, 1, new DetachPodCourse.Input(Vector2.zero, false, true), idle);
            Require(!gate.Open && gate.HalfOpen, "one cannon must only half-open the final gate");
            Steps(course, 1, idle, new DetachPodCourse.Input(Vector2.zero, false, true));
            Require(gate.Open, "both cannons must open the final gate");
            Steps(course, 600);
            Require(course.Finished && course.Fault == null, "breaking the final gate and reaching 1260m must finish the run");
            Debug.Log("PASS detach pod T2-04/05/10: cabin-fixed cannons, half-open window, final double gate and finish");
        }

        private static void VerifyCrackDash()
        {
            var idle = default(DetachPodCourse.Input);
            var dash = new DetachPodCourse.Input(Vector2.zero, false, false, true);

            // 冲刺撞碎裂纹障碍
            var course = new DetachPodCourse();
            course.Travel = 742f;
            course.Lateral = -1f;
            course.Energy = 100f;
            Steps(course, 1, dash);
            Require(course.DashTimer > 0f && course.DashesUsed == 1, "dash must engage outside slots with enough energy");
            int guard = 0;
            while (course.Travel <= 748.3f && course.Fault == null && guard++ < 100) Steps(course, 1);
            Require(course.Cracks[0].Alive == false && course.CracksSmashed == 1 && course.Fault == null,
                "dashing through the crack must smash it");
            Require(course.Energy < 86f && course.Energy > 80f, "dash must cost 15% energy");

            // 不冲刺撞上 → 失败
            course = new DetachPodCourse();
            course.Travel = 742f;
            course.Lateral = -1f;
            Steps(course, 40);
            Require(course.FaultType == DetachPodCourse.FaultKind.Crack, "hitting the crack without dashing must fault");

            // 变道绕开
            course = new DetachPodCourse();
            course.Travel = 742f;
            course.Lateral = 0f;
            Steps(course, 40);
            Require(course.Fault == null && course.Cracks[0].Alive, "staying out of the blocked lane must pass safely");

            // 电量不足 / 槽内 → 冲刺无效
            course = new DetachPodCourse();
            course.Travel = 742f;
            course.Lateral = -1f;
            course.Energy = 10f;
            Steps(course, 1, dash);
            Require(course.DashTimer <= 0f && course.DashDenied, "dash must be denied below 15% energy");
            Require(course.Energy > 9.5f, "denied dash must not deduct 15%");
            course = new DetachPodCourse();
            course.Balls[0].Position = DetachPodCourse.CannonSlot;
            Steps(course, 14);
            Require(course.Balls[0].Slot == DetachPodCourse.SlotCannon, "ball snapped in cannon slot");
            course.Energy = 100f;
            Steps(course, 1, dash);
            Require(course.DashTimer <= 0f && course.DashesUsed == 0, "dash must be ignored while snapped in a slot");

            // 冷却：3 秒内不可再次冲刺
            course = new DetachPodCourse();
            course.Travel = 700f;
            course.Energy = 100f;
            Steps(course, 1, dash);
            Require(course.DashesUsed == 1, "first dash engages");
            Steps(course, 30);
            Steps(course, 1, dash);
            Require(course.DashesUsed == 1, "dash must respect its cooldown");
            Steps(course, 180);
            Steps(course, 1, dash);
            Require(course.DashesUsed == 2, "dash must be ready after cooldown");
            Debug.Log("PASS detach pod T2-09: dash cost, cooldown, slot lock, crack smash and dodge");
        }

        private static void VerifyBattery()
        {
            var course = new DetachPodCourse();
            course.Travel = 298f;
            course.Energy = 40f;
            int guard = 0;
            while (course.Travel <= 300.3f && guard++ < 60) Steps(course, 1);
            Require(course.Batteries[0].Taken && course.Energy > 85f, "passing the battery must add 50% energy");
            float afterPickup = course.Energy;
            Steps(course, 30);
            Require(course.Batteries[0].Taken && course.Energy < afterPickup, "a battery must only be collected once");

            course = new DetachPodCourse();
            course.Travel = 298f;
            course.Energy = 80f;
            Steps(course, 40);
            Require(course.Batteries[0].Taken && course.Energy <= DetachPodCourse.MaxEnergy + .01f &&
                    course.Energy > 95f, "battery bonus must cap at max energy");
            Debug.Log("PASS detach pod T2-08: battery +50%, cap 100 and single pickup");
        }

        private static void VerifyNearMiss()
        {
            var course = new DetachPodCourse();
            course.Travel = 20f;
            course.Lateral = -.6f;
            course.Energy = 50f;
            Steps(course, 50);
            Require(course.Fault == null && course.NearMisses == 1, "passing a gate 0.2-0.45 off the lane must count a near miss");
            Require(course.Energy > 50.1f, "near miss must reward +2 energy");

            course = new DetachPodCourse();
            course.Travel = 20f;
            course.Lateral = -.5f;
            Steps(course, 50);
            Require(course.FaultType == DetachPodCourse.FaultKind.Gate, "0.5 off the open lane must scrape the gate");

            course = new DetachPodCourse();
            course.Travel = 20f;
            course.Lateral = -1f;
            Steps(course, 50);
            Require(course.NearMisses == 0 && course.Fault == null, "dead-center lane must pass without near miss");
            Debug.Log("PASS detach pod near-miss: +2 energy inside 0.20-0.45 edge band");
        }

        private static void VerifySharpTurn()
        {
            var course = new DetachPodCourse();
            course.Travel = 1160f;
            course.Balls[0].Position = DetachPodCourse.SteerSlot;
            course.Balls[1].Position = DetachPodCourse.SteerSlot;
            course.Balls[1].Charge = 1;
            Steps(course, 14);
            Require(course.Balls[0].Slot == DetachPodCourse.SlotSteer &&
                    course.Balls[1].Slot == DetachPodCourse.SlotSteer, "both spheres must settle in their steer alcoves");
            Require(course.SharpSteer, "same-charge pair in steer alcoves must arm the sharp turn");
            Steps(course, 400);
            Require(course.SharpTurned && course.Fault == null, "same-charge steer pair must pass the sharp turn");
            Require(!course.Finished, "the sharp turn alone must not finish the run (final gate comes later)");

            course = new DetachPodCourse();
            course.Travel = 1176f;
            Steps(course, 60);
            Require(course.FaultType == DetachPodCourse.FaultKind.Sharp && !course.SharpTurned,
                "reaching the dead end without a sharp turn must fault");
            Debug.Log("PASS detach pod sharp turn: same-charge steer pair passes, unprepared fails");
        }

        private static void VerifyCheckpoint()
        {
            var course = new DetachPodCourse();
            var pilot = new DetachPodPilot();
            int guard = 0;
            while (course.CheckpointIndex < 5 && course.Fault == null && guard++ < 16000)
            {
                pilot.Next(course, out DetachPodCourse.Input a, out DetachPodCourse.Input b);
                course.Step(.02f, a, b);
            }
            Require(course.CheckpointIndex == 5,
                $"the auto pilot must reach checkpoint 5 (T={course.Travel:F1}, fault={course.Fault ?? "none"}, E={course.Energy:F1})");
            float recorded = course.CheckpointEnergy;
            Require(recorded >= DetachPodCourse.LowEnergy - .01f, "checkpoint energy must record above zero");
            bool[] snapshot = new bool[course.Walls.Length];
            for (int i = 0; i < snapshot.Length; i++) snapshot[i] = course.Walls[i].Open;

            course.Energy = .05f;
            for (int i = 0; i < 2; i++)
            {
                course.Balls[i].Slot = -1;
                course.Balls[i].Position = DetachPodCourse.HomeSlot;
            }
            Steps(course, 10);
            Require(course.Fault != null && course.FaultType == DetachPodCourse.FaultKind.Energy,
                "zero energy must trigger an energy fault");
            for (int i = 0; i < 80 && course.Fault != null; i++) course.Step(.02f, default, default);
            Require(course.Fault == null && course.CheckpointIndex == 5, "fault must auto-reset to the last checkpoint");
            Require(Mathf.Abs(course.Travel - DetachPodCourse.Checkpoints[5]) < .001f, "reset must restore checkpoint travel");
            Require(Mathf.Abs(course.Energy - recorded) < .01f, "reset must restore the checkpoint energy record");
            for (int i = 0; i < snapshot.Length; i++)
                Require(course.Walls[i].Open == snapshot[i], "reset must restore the wall state recorded at the checkpoint");
            Require(course.Balls[0].Slot < 0 && course.Balls[1].Slot < 0, "reset must clear slot states");

            course.Energy = .05f;
            Steps(course, 10);
            for (int i = 0; i < 80 && course.Fault != null; i++) course.Step(.02f, default, default);
            Require(course.CheckpointIndex == 5 && Mathf.Abs(course.Energy - recorded) < .01f,
                "repeated faults must not change the checkpoint record");
            Debug.Log("PASS detach pod T2-06/07: energy fault, auto reset to checkpoint and consistent state");
        }

        private static void VerifyFullRoute()
        {
            var course = new DetachPodCourse();
            var pilot = new DetachPodPilot();
            int steps = 0;
            float lowest = DetachPodCourse.MaxEnergy;
            string trace = "";
            int lastCp = -1;
            while (!course.Finished && course.Fault == null && steps++ < 40000)
            {
                pilot.Next(course, out DetachPodCourse.Input a, out DetachPodCourse.Input b);
                course.Step(.02f, a, b);
                lowest = Mathf.Min(lowest, course.Energy);
                if (course.CheckpointIndex != lastCp)
                {
                    lastCp = course.CheckpointIndex;
                    trace += $" cp{lastCp}@{course.Travel:F0}/E{course.Energy:F0}";
                }
            }
            Require(course.Finished && course.Fault == null,
                $"auto pilot must finish the full route (T={course.Travel:F1}, fault={course.Fault ?? "none"}, " +
                $"energy={course.Energy:F1}, lateral={course.Lateral:F2}, A slot={course.Balls[0].Slot} charge={course.Balls[0].Charge} " +
                $"pos={course.Balls[0].Position.x:F1}/{course.Balls[0].Position.y:F1}, B slot={course.Balls[1].Slot} " +
                $"charge={course.Balls[1].Charge} pos={course.Balls[1].Position.x:F1}/{course.Balls[1].Position.y:F1}, trace:{trace})");
            Require(course.SharpTurned, "full route must pass the sharp turn");
            Require(course.CheckpointIndex == DetachPodCourse.Checkpoints.Length - 1, "full route must pass all checkpoints");
            foreach (DetachPodCourse.Wall wall in course.Walls) Require(wall.Open, "every wall must be opened on the route");
            foreach (DetachPodCourse.Crack crack in course.Cracks) Require(!crack.Alive, "every crack must be smashed on the route");
            foreach (DetachPodCourse.Battery battery in course.Batteries) Require(battery.Taken, "every battery must be collected");
            Require(lowest > 0f, "energy must never reach zero on the full route");
            Require(course.Faults == 0, "the auto route must not fault");
            Debug.Log($"PASS detach pod route: finished at T={course.Travel:F0} in {course.TotalTime:F1}s, energy {course.Energy:F0} " +
                $"(lowest {lowest:F0}), grade {course.Grade}, shots {course.ShotsFired}, dashes {course.DashesUsed}, " +
                $"near {course.NearMisses}, cracks {course.CracksSmashed}; trace:{trace}");
        }
    }

    // 自动试玩脚本：事件驱动（下一个闸/墙/急转 + 闲窗滞回充电 + 冲刺撞裂纹）。
    internal sealed class DetachPodPilot
    {
        private readonly struct Task
        {
            internal readonly int Kind; // 0 none, 1 gate steer, 2 cannon, 3 sharp steer
            internal readonly float Start, Travel, Lane;
            internal readonly int Index;
            internal Task(int kind, float start, float travel, float lane, int index)
            {
                Kind = kind; Start = start; Travel = travel; Lane = lane; Index = index;
            }
        }

        private sealed class PilotBall
        {
            internal Vector2 Move;
            internal bool Flip, Fire, Dash;
        }

        private readonly PilotBall a = new PilotBall(), b = new PilotBall();
        private readonly int terminalCharge;
        private bool charging;
        private const float Lead = 16f;
        private const float ChargeReserve = 9f;
        private const float ChargeStartEnergy = 96f;
        private const float ChargeStopEnergy = 100f;

        internal bool Charging => charging;

        internal DetachPodPilot(int terminalCharge = 0)
        {
            this.terminalCharge = terminalCharge;
        }

        internal void Next(DetachPodCourse c, out DetachPodCourse.Input inputA, out DetachPodCourse.Input inputB)
        {
            float travel = c.Travel;
            float lat = c.Lateral;
            Task ta = NextTask(c, 0, travel, lat);
            Task tb = NextTask(c, 1, travel, lat);
            float minStart = Mathf.Min(ta.Start, tb.Start);
            float chargeStopAt = minStart - ChargeReserve;

            if (charging)
            {
                if (c.Energy >= ChargeStopEnergy || travel >= chargeStopAt || c.Fault != null) charging = false;
            }
            else if (c.Fault == null && c.Energy < ChargeStartEnergy && chargeStopAt - travel >= 4f)
            {
                charging = true;
            }

            Drive(c, a, 0, ta, travel, lat);
            Drive(c, b, 1, tb, travel, lat);

            // 冲刺撞碎当前道上的裂纹障碍（由 A 球发起，因为冲刺是飞船级动作）
            if (c.Fault == null && !charging && c.DashLeft <= 0f && c.DashTimer <= 0f &&
                c.Energy >= DetachPodCourse.DashCost && c.Balls[0].Slot < 0)
            {
                DetachPodCourse.Crack crack = NextCrackInLane(c, travel, lat);
                if (crack != null)
                {
                    float d = crack.Travel - (travel + DetachPodCourse.ShipNose);
                    if (d > 2.6f && d <= 3.25f) a.Dash = true;
                }
            }

            inputA = new DetachPodCourse.Input(a.Move, a.Flip, a.Fire, a.Dash);
            inputB = new DetachPodCourse.Input(b.Move, b.Flip, b.Fire, b.Dash);
        }

        private static Task NextTask(DetachPodCourse c, int cabin, float travel, float lat)
        {
            var best = new Task(0, float.MaxValue, 0f, 0f, -1);
            int bit = cabin == 0 ? 1 : 2;
            if (cabin == 1)
            {
                for (int i = 0; i < DetachPodCourse.Gates.Length; i++)
                {
                    DetachPodCourse.Gate gate = DetachPodCourse.Gates[i];
                    if (travel > gate.Travel + .3f) continue;
                    float s = gate.Travel - Lead;
                    if (s < best.Start) best = new Task(1, s, gate.Travel, gate.Lane, i);
                }
            }
            if (cabin == 0)
            {
                // 当前道上的裂纹障碍：提前占用 A 球“保持自由”，避免此时进充能槽
                for (int i = 0; i < c.Cracks.Length; i++)
                {
                    DetachPodCourse.Crack crack = c.Cracks[i];
                    if (!crack.Alive || travel + DetachPodCourse.ShipNose > crack.Travel + .5f) continue;
                    if (Mathf.Abs(lat - crack.Lane) > DetachPodCourse.CrackHalfWidth) continue;
                    float s = crack.Travel - 12f;
                    if (s < best.Start) best = new Task(4, s, crack.Travel, crack.Lane, i);
                }
            }
            for (int i = 0; i < c.Walls.Length; i++)
            {
                DetachPodCourse.Wall wall = c.Walls[i];
                if (wall.Open || travel > wall.Travel + .5f || (wall.Parts & bit) == 0) continue;
                float s = wall.Travel - Lead;
                if (s < best.Start) best = new Task(2, s, wall.Travel, 0f, i);
            }
            if (!c.SharpTurned && travel <= DetachPodCourse.SharpTravel + 2f)
            {
                float s = DetachPodCourse.SharpTravel - Lead;
                if (s < best.Start) best = new Task(3, s, DetachPodCourse.SharpTravel, 0f, -1);
            }
            return best;
        }

        private void Drive(DetachPodCourse c, PilotBall pb, int cabin, Task task, float travel, float lat)
        {
            pb.Move = Vector2.zero;
            pb.Flip = pb.Fire = pb.Dash = false;
            if (c.Fault != null) return;
            DetachPodCourse.Ball ball = c.Balls[cabin];

            if (charging)
            {
                if (ball.Slot == DetachPodCourse.SlotCharge)
                {
                    // 同号不充：由 B 球切极配成一正一负
                    if (cabin == 1 && ball.Charge == c.Balls[0].Charge && c.Balls[0].Slot == DetachPodCourse.SlotCharge)
                        pb.Flip = true;
                    return;
                }
                if (ball.Slot >= 0) { pb.Move = DetachPodCourse.SlotOutward(ball.Slot); return; }
                SeekSlot(ball, DetachPodCourse.ChargeSlot, pb);
                return;
            }

            if (task.Kind == 0 || travel < task.Start)
            {
                if (ball.Slot >= 0) { pb.Move = DetachPodCourse.SlotOutward(ball.Slot); return; }
                Seek(ball, DetachPodCourse.HomeSlot, pb);
                return;
            }

            if (task.Kind == 1)
            {
                float err = task.Lane - lat;
                if (ball.Slot == DetachPodCourse.SlotSteer)
                {
                    float dir = ball.Charge > 0 ? -1f : 1f;
                    if (Mathf.Abs(err) <= .26f && err * dir > 0f)
                    {
                        pb.Move = new Vector2(dir, 0f); // 按住任意方向 0.2s 脱槽，期间继续滑 0.32
                        return;
                    }
                    if (err * dir < 0f) { pb.Flip = true; return; }
                    return;
                }
                if (ball.Slot >= 0) { pb.Move = DetachPodCourse.SlotOutward(ball.Slot); return; }
                if (Mathf.Abs(err) > .34f) SeekSlot(ball, DetachPodCourse.SteerSlot, pb);
                else Seek(ball, DetachPodCourse.HomeSlot, pb);
                return;
            }
            if (task.Kind == 2)
            {
                DetachPodCourse.Wall wall = c.Walls[task.Index];
                if (ball.Slot == DetachPodCourse.SlotCannon)
                {
                    if (wall.Open || wall.Travel < travel - 1f) { pb.Move = DetachPodCourse.SlotOutward(ball.Slot); return; }
                    if (ShouldFire(c, cabin, cabin == 0 ? 1 : 2)) pb.Fire = true;
                    return;
                }
                if (ball.Slot >= 0) { pb.Move = DetachPodCourse.SlotOutward(ball.Slot); return; }
                SeekSlot(ball, DetachPodCourse.CannonSlot, pb);
                return;
            }
            if (task.Kind == 4)
            {
                // 裂纹障碍：A 球保持自由，等冲刺窗口
                if (ball.Slot >= 0) { pb.Move = DetachPodCourse.SlotOutward(ball.Slot); return; }
                Seek(ball, DetachPodCourse.HomeSlot, pb);
                return;
            }
            // 急转
            if (ball.Slot == DetachPodCourse.SlotSteer)
            {
                if (travel >= DetachPodCourse.SharpTravel - 12f)
                {
                    if (terminalCharge != 0) pb.Flip = ball.Charge != terminalCharge;
                    else if (cabin == 1) pb.Flip = ball.Charge != c.Balls[0].Charge;
                }
                return;
            }
            if (ball.Slot >= 0) { pb.Move = DetachPodCourse.SlotOutward(ball.Slot); return; }
            SeekSlot(ball, DetachPodCourse.SteerSlot, pb);
        }

        private static void Seek(DetachPodCourse.Ball ball, Vector2 target, PilotBall pb)
        {
            if (ball.Slot >= 0) { pb.Move = DetachPodCourse.SlotOutward(ball.Slot); return; }
            Vector2 delta = target - ball.Position;
            pb.Move = delta.magnitude <= .07f ? Vector2.zero : delta.normalized;
        }

        private static void SeekSlot(DetachPodCourse.Ball ball, Vector2 target, PilotBall pb)
        {
            if (ball.Slot >= 0) { pb.Move = DetachPodCourse.SlotOutward(ball.Slot); return; }
            Vector2 delta = target - ball.Position;
            if (!ball.CanSnap && delta.magnitude <= DetachPodCourse.SlotRadius + .08f)
            {
                pb.Move = delta.sqrMagnitude > .001f ? -delta.normalized : Vector2.up;
                return;
            }
            pb.Move = delta.magnitude <= .07f ? Vector2.zero : delta.normalized;
        }

        private static DetachPodCourse.Crack NextCrackInLane(DetachPodCourse c, float travel, float lat)
        {
            foreach (DetachPodCourse.Crack crack in c.Cracks)
            {
                if (!crack.Alive || crack.Travel < travel - .5f) continue;
                if (Mathf.Abs(lat - crack.Lane) <= DetachPodCourse.CrackHalfWidth) return crack;
            }
            return null;
        }

        private static bool ShouldFire(DetachPodCourse c, int cabin, int bit)
        {
            foreach (DetachPodCourse.Wall wall in c.Walls)
            {
                if (wall.Open || (wall.Parts & bit) == 0) continue;
                float distance = wall.Travel - c.Travel;
                if (distance < -1f || distance > DetachPodCourse.CannonRange) continue;
                if ((wall.Broken & bit) != 0) continue;
                if (wall.Parts == bit) return true;
                if (wall.Broken != 0) return true;
                return cabin == 0 || distance <= 24f;
            }
            return false;
        }
    }
}
