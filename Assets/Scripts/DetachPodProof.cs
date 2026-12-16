using System;
using System.Collections;
using System.IO;
using UnityEngine;

namespace PolarityFacility
{
    // 小关二灰盒的无头规则检查（T2-01 ~ T2-07 + 急转 + 自动通关）与场景内截图验证。
    public sealed partial class DetachPodRun
    {
        private bool proving;

        private IEnumerator Proof(string prefix)
        {
            proving = true;
            state = State.Running;
            yield return null;
            yield return CaptureScreen(prefix, "-hud.png");
            try { VerifyDetachPod(); }
            catch (Exception error)
            {
                Debug.LogError(error.Message);
                Application.Quit(1);
                yield break;
            }

            course.Reset();
            var pilot = new DetachPodPilot();
            bool charged = false, doubleWall = false;
            for (int step = 0; step < 12000 && !course.Finished && course.Fault == null; step++)
            {
                pilot.Next(course, out DetachPodCourse.Input inputA, out DetachPodCourse.Input inputB);
                course.Step(.02f, inputA, inputB);
                if (!charged && course.Charging)
                {
                    charged = true;
                    SyncVisuals();
                    yield return null;
                    CaptureFrame(prefix, "-charge.png");
                }
                if (!doubleWall && course.Walls[2].Open)
                {
                    doubleWall = true;
                    SyncVisuals();
                    yield return null;
                    CaptureFrame(prefix, "-doublewall.png");
                }
            }
            SyncVisuals();
            yield return null;
            CaptureFrame(prefix, "-finish.png");
            if (!course.Finished)
            {
                Debug.LogError("FAIL detach pod proof: auto route stopped at T=" + course.Travel.ToString("F1") +
                    " fault=" + (course.Fault ?? "none"));
                Application.Quit(1);
                yield break;
            }
            Debug.Log("PASS detach pod proof: graybox route finished in " + course.Elapsed.ToString("F1") +
                "s with " + Mathf.CeilToInt(course.Energy) + " energy");
            Application.Quit(0);
        }

        private IEnumerator CaptureScreen(string prefix, string suffix)
        {
            if (string.IsNullOrEmpty(prefix)) yield break;
            yield return new WaitForEndOfFrame();
            var image = new Texture2D(Screen.width, Screen.height, TextureFormat.RGB24, false);
            image.ReadPixels(new Rect(0, 0, Screen.width, Screen.height), 0, 0);
            image.Apply();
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

        public static void VerifyDetachPod()
        {
            VerifySlots();
            VerifyCharge();
            VerifyWalls();
            VerifyEnergyAndCheckpoint();
            VerifySharpTurn();
            VerifyFullRoute();
            Debug.Log("PASS detach pod: slots, charge, walls, energy, checkpoints, sharp turn and full graybox route");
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

        // T2-01 入槽吸附与转向 / T2-02 路过不误吸、能按约定脱离
        private static void VerifySlots()
        {
            var course = new DetachPodCourse();
            var idle = default(DetachPodCourse.Input);
            var ball = course.Balls[0];

            // 按住方向键滚过转向槽不误吸
            ball.Position = new Vector2(-.7f, 0f);
            for (int i = 0; i < 24; i++)
                course.Step(.02f, new DetachPodCourse.Input(new Vector2(1f, 0f)), idle);
            Require(ball.Slot < 0, "rolling across the steer alcove while holding a direction must not snap");

            // 松开方向键停 0.2 秒坐稳；正电 = 左变道
            course.Reset();
            ball = course.Balls[0];
            ball.Position = DetachPodCourse.SteerSlot;
            Steps(course, 12);
            Require(ball.Slot == DetachPodCourse.SlotSteer, "ball must snap after settling 0.2s in the steer alcove");
            Require(course.Lateral < -.05f, "positive charge in the steer slot must steer left");

            // 脱槽：按住任意方向 0.2 秒即可离开（包括按向想去方向，不要求“向外”）
            Steps(course, 10, new DetachPodCourse.Input(new Vector2(0f, 1f)));
            Require(ball.Slot < 0, "holding any direction 0.2s must release a snapped ball");
            // 刚脱槽停在槽心：松开方向键不会立刻被吸回去
            Steps(course, 30);
            Require(ball.Slot < 0, "a released ball must not snap back while resting inside the alcove");
            // 走出槽位范围后，再回到槽心停住可以重新吸附
            Steps(course, 14, new DetachPodCourse.Input(new Vector2(0f, 1f)));
            Require((ball.Position - DetachPodCourse.SteerSlot).magnitude > DetachPodCourse.SlotRadius,
                "holding the direction must carry a released ball out of the slot radius");
            ball.Position = DetachPodCourse.SteerSlot;
            Steps(course, 14);
            Require(ball.Slot == DetachPodCourse.SlotSteer, "after leaving the alcove the ball must be able to settle again");

            // 负电 = 右变道
            course.Reset();
            ball = course.Balls[0];
            ball.Charge = -1;
            ball.Position = DetachPodCourse.SteerSlot;
            Steps(course, 12);
            Require(ball.Slot == DetachPodCourse.SlotSteer && course.Lateral > .05f,
                "negative charge in the steer slot must steer right");

            // 球被限制在舱内
            course.Reset();
            ball = course.Balls[0];
            for (int i = 0; i < 80; i++)
                course.Step(.02f, new DetachPodCourse.Input(new Vector2(1f, 0f)), idle);
            Require(ball.Position.x <= DetachPodCourse.CabinHalfWidth + .001f, "ball must stay inside its cabin");
            Debug.Log("PASS detach pod T2-01/02: slot settle 0.2s, release 0.2s, no false snap while rolling");
        }

        // T2-03 充能槽：异号才充，同号不充并给微提示，单球不回充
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

            // 翻转 A 球成为同号：不充 + 提示
            Steps(course, 1, new DetachPodCourse.Input(Vector2.zero, true));
            float sameBefore = course.Energy;
            Steps(course, 10);
            Require(!course.Charging && course.ChargeMismatch, "same-charge pair must not charge and must flag mismatch");
            Require(course.ChargeMismatch && course.MismatchPulse > 0f, "mismatch must raise the short pulsing hint");
            Require(course.Energy < sameBefore, "mismatch must keep draining energy");

            // 单球在充能槽不回充
            course.Reset();
            course.Energy = 60f;
            course.Balls[0].Position = DetachPodCourse.ChargeSlot;
            Steps(course, 14);
            Require(course.Balls[0].Slot == DetachPodCourse.SlotCharge && !course.Charging,
                "a single ball in the charge alcove must not charge");

            // 上限封顶
            course.Reset();
            course.Energy = 99f;
            course.Balls[0].Position = DetachPodCourse.ChargeSlot;
            course.Balls[1].Position = DetachPodCourse.ChargeSlot;
            Steps(course, 100);
            Require(course.Energy <= DetachPodCourse.MaxEnergy + .001f &&
                    course.Energy >= DetachPodCourse.MaxEnergy - .01f, "charge must cap at max energy");
            Debug.Log("PASS detach pod T2-03: opposite-only charging, mismatch hint and single-ball no-charge");
        }

        // T2-04 单色墙：固定船仓炮位 / T2-05 双色墙：单边半开、窗口过期复位、窗口内先后命中开门
        private static void VerifyWalls()
        {
            var idle = default(DetachPodCourse.Input);

            // 单色墙：B 的负电炮打不开正电墙，但照扣电量；A 的正电炮才打得开
            var course = new DetachPodCourse();
            course.Travel = 70f;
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
            course.Travel = 84f;
            course.Balls[1].Position = DetachPodCourse.CannonSlot;
            Steps(course, 14);
            Require(course.Balls[1].Slot == DetachPodCourse.SlotCannon, "B must settle in its cannon alcove");
            Steps(course, 1, idle, new DetachPodCourse.Input(Vector2.zero, false, true));
            Require(course.Walls[1].Open, "the negative cannon must open the negative wall");

            // 双色墙：单边只半开，窗口过期复位，窗口内先后命中开门
            course = new DetachPodCourse();
            course.Walls[1].Open = true;      // 前置负电墙 112 视为已通过
            course.Walls[1].Broken = 2;
            course.Travel = 106f;
            course.Balls[0].Position = DetachPodCourse.CannonSlot;
            course.Balls[1].Position = DetachPodCourse.CannonSlot;
            Steps(course, 14);
            DetachPodCourse.Wall wall = course.Walls[2];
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

            // 未打开就撞墙 → 失败（0.8s 越过 132m 撞墙，自动复位前检查）
            course = new DetachPodCourse();
            course.Travel = 128f;
            Steps(course, 46);
            Require(course.FaultType == DetachPodCourse.FaultKind.Wall && !course.Finished,
                "reaching a closed wall must fault");
            Debug.Log("PASS detach pod T2-04/05: cabin-fixed cannons, half-open window, reset and both-parts open");
        }

        // T2-06 电量 0 失败与复位 / T2-07 检查点状态一致、不重复累计
        private static void VerifyEnergyAndCheckpoint()
        {
            var course = new DetachPodCourse();
            var pilot = new DetachPodPilot();
            int guard = 0;
            while (course.CheckpointIndex < 2 && course.Fault == null && guard++ < 6000)
            {
                pilot.Next(course, out DetachPodCourse.Input a, out DetachPodCourse.Input b);
                course.Step(.02f, a, b);
            }
            Require(course.CheckpointIndex == 2, "the auto pilot must reach checkpoint 2");
            float recorded = course.CheckpointEnergy;
            Require(recorded >= DetachPodCourse.LowEnergy - .01f, "checkpoint energy must be recorded above zero");
            Require(course.Walls[0].Open && course.Walls[1].Open && !course.Walls[3].Open,
                $"walls passed or opened before checkpoint 2 must be open and later walls closed (T={course.Travel:F1}, " +
                $"walls={course.Walls[0].Open}/{course.Walls[1].Open}/{course.Walls[2].Open}/{course.Walls[3].Open}, energy={course.Energy:F1})");
            bool[] snapshot = new bool[course.Walls.Length];
            for (int i = 0; i < snapshot.Length; i++) snapshot[i] = course.Walls[i].Open;

            course.Energy = .05f;
            Steps(course, 10);
            Require(course.Fault != null && course.FaultType == DetachPodCourse.FaultKind.Energy,
                "zero energy must trigger an energy fault");
            Require(course.Fault.Contains("电量"), "energy fault must carry a readable hint");
            for (int i = 0; i < 80 && course.Fault != null; i++) course.Step(.02f, default, default);
            Require(course.Fault == null && course.CheckpointIndex == 2, "fault must auto-reset to the last checkpoint");
            Require(Mathf.Abs(course.Travel - DetachPodCourse.Checkpoints[2]) < .001f,
                "reset must restore checkpoint travel");
            Require(Mathf.Abs(course.Energy - recorded) < .01f, "reset must restore the checkpoint energy record");
            for (int i = 0; i < snapshot.Length; i++)
                Require(course.Walls[i].Open == snapshot[i], "reset must restore the wall state recorded at the checkpoint");
            Require(course.Balls[0].Slot < 0 && course.Balls[1].Slot < 0, "reset must clear slot states");

            // 反复失败不改变检查点记录
            course.Energy = .05f;
            Steps(course, 10);
            for (int i = 0; i < 80 && course.Fault != null; i++) course.Step(.02f, default, default);
            Require(course.CheckpointIndex == 2 && Mathf.Abs(course.Energy - recorded) < .01f,
                "repeated faults must not change the checkpoint record");
            Debug.Log("PASS detach pod T2-06/07: energy fault, auto reset to checkpoint and consistent wall/energy state");
        }

        private static void VerifySharpTurn()
        {
            var course = new DetachPodCourse();
            course.Travel = 188f;
            course.Balls[0].Position = DetachPodCourse.SteerSlot;
            course.Balls[1].Position = DetachPodCourse.SteerSlot;
            course.Balls[1].Charge = 1;
            Steps(course, 14);
            Require(course.Balls[0].Slot == DetachPodCourse.SlotSteer &&
                    course.Balls[1].Slot == DetachPodCourse.SlotSteer, "both spheres must settle in their steer alcoves");
            Require(course.SharpSteer, "same-charge pair in steer alcoves must arm the sharp turn");
            Steps(course, 190);
            Require(course.Finished && course.Fault == null,
                "same-charge steer pair must finish the sharp turn at the dead end");

            course = new DetachPodCourse();
            course.Travel = 201f;
            Steps(course, 90);
            Require(course.FaultType == DetachPodCourse.FaultKind.Sharp && !course.Finished,
                "crossing the dead end without a sharp turn must fault");
            Debug.Log("PASS detach pod sharp turn: same-charge steer pair finishes, unprepared fails");
        }

        private static void VerifyFullRoute()
        {
            var course = new DetachPodCourse();
            var pilot = new DetachPodPilot();
            int steps = 0;
            float lowest = DetachPodCourse.MaxEnergy;
            while (!course.Finished && course.Fault == null && steps++ < 12000)
            {
                pilot.Next(course, out DetachPodCourse.Input a, out DetachPodCourse.Input b);
                course.Step(.02f, a, b);
                lowest = Mathf.Min(lowest, course.Energy);
            }
            Require(course.Finished && course.Fault == null,
                $"auto pilot must finish the graybox route (T={course.Travel:F1}, fault={course.Fault ?? "none"}, energy={course.Energy:F1}, " +
                $"lateral={course.Lateral:F2}, A slot={course.Balls[0].Slot} charge={course.Balls[0].Charge} pos={course.Balls[0].Position.x:F1}/{course.Balls[0].Position.y:F1}, " +
                $"B slot={course.Balls[1].Slot} charge={course.Balls[1].Charge} pos={course.Balls[1].Position.x:F1}/{course.Balls[1].Position.y:F1})");
            Require(course.CheckpointIndex == DetachPodCourse.Checkpoints.Length - 1, "full route must pass all checkpoints");
            foreach (DetachPodCourse.Wall wall in course.Walls) Require(wall.Open, "every wall must be opened on the route");
            Require(lowest > 0f, "energy must never reach zero on the full route");
            Debug.Log($"PASS detach pod route: finished at T={course.Travel:F1} in {course.Elapsed:F1}s, " +
                $"energy {course.Energy:F0}, lowest {lowest:F0}");
        }
    }

    // 自动试玩脚本：按灰盒路线既定目标驱动两球，仅用于无头验证与截图。
    internal sealed class DetachPodPilot
    {
        private sealed class PilotBall
        {
            internal int Phase;
            internal int SlotToLeave = -1;
            internal Vector2 Move;
            internal bool Flip, Fire;
        }

        private static readonly Vector2 HomeA = new Vector2(-.45f, -.8f);
        private static readonly Vector2 HomeB = new Vector2(.45f, -.8f);
        private readonly PilotBall a = new PilotBall();
        private readonly PilotBall b = new PilotBall();

        internal void Next(DetachPodCourse course, out DetachPodCourse.Input inputA, out DetachPodCourse.Input inputB)
        {
            Drive(course, a, 0);
            Drive(course, b, 1);
            inputA = new DetachPodCourse.Input(a.Move, a.Flip, a.Fire);
            inputB = new DetachPodCourse.Input(b.Move, b.Flip, b.Fire);
        }

        private static void Drive(DetachPodCourse course, PilotBall pilot, int cabin)
        {
            DetachPodCourse.Ball ball = course.Balls[cabin];
            pilot.Move = Vector2.zero;
            pilot.Flip = false;
            pilot.Fire = false;

            if (pilot.SlotToLeave >= 0)
            {
                if (ball.Slot == pilot.SlotToLeave)
                {
                    pilot.Move = DetachPodCourse.SlotOutward(ball.Slot);
                    return;
                }
                pilot.Phase++;
                pilot.SlotToLeave = -1;
            }

            if (cabin == 0) DriveA(course, pilot, ball, course.Travel);
            else DriveB(course, pilot, ball, course.Travel);
        }

        private static void DriveA(DetachPodCourse course, PilotBall pilot, DetachPodCourse.Ball ball, float travel)
        {
            switch (pilot.Phase)
            {
                case 0: // 闸 1：正电左变道到左道
                    if (ball.Slot == DetachPodCourse.SlotSteer)
                    {
                        if (course.Lateral <= -.96f) Leave(pilot, DetachPodCourse.SlotSteer);
                        return;
                    }
                    Seek(ball, DetachPodCourse.SteerSlot, pilot);
                    return;
                case 1: // 回中区待命
                    if (travel >= 46f) { pilot.Phase = 2; DriveA(course, pilot, ball, travel); return; }
                    Seek(ball, HomeA, pilot);
                    return;
                case 2: // 首充
                    if (ball.Slot == DetachPodCourse.SlotCharge)
                    {
                        if (course.Energy >= 96f || travel >= 68f) Leave(pilot, DetachPodCourse.SlotCharge);
                        return;
                    }
                    Seek(ball, DetachPodCourse.ChargeSlot, pilot);
                    return;
                case 3: // 炮位：正电墙 92、双色墙 132
                    if (ball.Slot == DetachPodCourse.SlotCannon)
                    {
                        if (ShouldFire(course, 0, 1)) pilot.Fire = true;
                        if (travel >= 138f) Leave(pilot, DetachPodCourse.SlotCannon);
                        return;
                    }
                    Seek(ball, DetachPodCourse.CannonSlot, pilot);
                    return;
                case 4: // 第二充能窗
                    if (ball.Slot == DetachPodCourse.SlotCharge)
                    {
                        if (course.Energy >= 85f || travel >= 158f) Leave(pilot, DetachPodCourse.SlotCharge);
                        return;
                    }
                    Seek(ball, DetachPodCourse.ChargeSlot, pilot);
                    return;
                default: // 末段：留在转向槽供急转
                    if (ball.Slot != DetachPodCourse.SlotSteer) Seek(ball, DetachPodCourse.SteerSlot, pilot);
                    return;
            }
        }

        private static void DriveB(DetachPodCourse course, PilotBall pilot, DetachPodCourse.Ball ball, float travel)
        {
            switch (pilot.Phase)
            {
                case 0: // 过闸 1 之后再去转向槽，避免提前变道
                    if (travel >= 26f) { pilot.Phase = 1; DriveB(course, pilot, ball, travel); return; }
                    Seek(ball, HomeB, pilot);
                    return;
                case 1: // 闸 2：负电右变道到右道
                    if (ball.Slot == DetachPodCourse.SlotSteer)
                    {
                        if (course.Lateral >= .96f) Leave(pilot, DetachPodCourse.SlotSteer);
                        return;
                    }
                    Seek(ball, DetachPodCourse.SteerSlot, pilot);
                    return;
                case 2: // 首充（提前坐进充能槽等 A 球）
                    if (ball.Slot == DetachPodCourse.SlotCharge)
                    {
                        if (course.Energy >= 96f || travel >= 68f) Leave(pilot, DetachPodCourse.SlotCharge);
                        return;
                    }
                    Seek(ball, DetachPodCourse.ChargeSlot, pilot);
                    return;
                case 3: // 炮位：负电墙 112、双色墙 132
                    if (ball.Slot == DetachPodCourse.SlotCannon)
                    {
                        if (ShouldFire(course, 1, 2)) pilot.Fire = true;
                        if (travel >= 138f) Leave(pilot, DetachPodCourse.SlotCannon);
                        return;
                    }
                    Seek(ball, DetachPodCourse.CannonSlot, pilot);
                    return;
                case 4: // 第二充能窗
                    if (ball.Slot == DetachPodCourse.SlotCharge)
                    {
                        if (course.Energy >= 85f || travel >= 158f) Leave(pilot, DetachPodCourse.SlotCharge);
                        return;
                    }
                    Seek(ball, DetachPodCourse.ChargeSlot, pilot);
                    return;
                case 5: // 炮位：负电墙 184
                    if (ball.Slot == DetachPodCourse.SlotCannon)
                    {
                        if (ShouldFire(course, 1, 2)) pilot.Fire = true;
                        if (travel >= 164f) Leave(pilot, DetachPodCourse.SlotCannon);
                        return;
                    }
                    Seek(ball, DetachPodCourse.CannonSlot, pilot);
                    return;
                default: // 末段：进转向槽，接近死路前切成同号
                    if (ball.Slot == DetachPodCourse.SlotSteer)
                    {
                        if (ball.Charge < 0 && travel >= 180f) pilot.Flip = true;
                        return;
                    }
                    Seek(ball, DetachPodCourse.SteerSlot, pilot);
                    return;
            }
        }

        private static void Leave(PilotBall pilot, int slot)
        {
            pilot.SlotToLeave = slot;
            pilot.Move = DetachPodCourse.SlotOutward(slot);
        }

        private static void Seek(DetachPodCourse.Ball ball, Vector2 target, PilotBall pilot)
        {
            if (ball.Slot >= 0)
            {
                pilot.Move = DetachPodCourse.SlotOutward(ball.Slot);
                return;
            }
            Vector2 delta = target - ball.Position;
            pilot.Move = delta.magnitude <= .07f ? Vector2.zero : delta.normalized;
        }

        private static bool ShouldFire(DetachPodCourse course, int cabin, int bit)
        {
            foreach (DetachPodCourse.Wall wall in course.Walls)
            {
                if (wall.Open || (wall.Parts & bit) == 0) continue;
                float distance = wall.Travel - course.Travel;
                if (distance < -1f || distance > 26f) continue;
                if ((wall.Broken & bit) != 0) continue;
                if (wall.Parts == bit) return true;
                if (wall.Broken != 0) return true;
                return cabin == 0 || distance <= 24f;
            }
            return false;
        }
    }
}
