using UnityEngine;
using static PolarityFacility.DetachPodCourse;

namespace PolarityFacility
{
    public sealed partial class DetachPodRun
    {
        private bool reducedMotion;
        private bool practiceDoor;
        private bool replayUsesFollowingCamera;
        private string actionNotice;
        private float noticeUntil;
        private Color noticeColor;
        private int noticeWall = -1;
        private int spendStep = -1;
        private float lastSpend, spendUntil;
        private bool InDoubleSection => practiceDoor ||
            course.Travel >= DoubleSectionStart && course.Travel < DoubleSectionEnd;

        private void DrawFlightTelemetry()
        {
            var power = new Rect(52, 30, 244, 84);
            FacilityConsole.Panel(power);
            GUI.Label(new Rect(power.x + 14, power.y + 5, 214, 23),
                $"电量 {Mathf.CeilToInt(course.Energy)}%   " +
                (course.Charging ? "双舱充能" : course.ChargeMismatch ? "同号断路" :
                 course.Energy >= MaxEnergy - .01f ? "已满" : course.Energy < LowEnergy ? "低电" : ""), boldStyle);
            for (int i = 0; i < 12; i++)
                FacilityConsole.Fill(new Rect(power.x + 14 + i * 18, power.y + 39, 14, 11),
                    (i + 1) / 12f <= course.Energy / MaxEnergy + .001f
                        ? (course.Energy < LowEnergy ? FacilityConsole.Red : MintColor)
                        : new Color(.1f, .15f, .18f));
            string dash = course.DashLeft > 0f ? $"冲刺冷却 {course.DashLeft:0.0}s" :
                course.Energy < DashCost ? "冲刺电量不足" : "冲刺就绪";
            string powerChange = Time.unscaledTime < spendUntil ? $"   −{lastSpend:0}%" :
                course.BatteryPulse > 0f ? $"   电池 +{course.LastBatteryGain:0}%" : "";
            GUI.Label(new Rect(power.x + 14, power.y + 55, 214, 23), dash + powerChange, smallStyle);

            var arms = new Rect(914, 30, 314, 94);
            FacilityConsole.Panel(arms);
            string mode = soloMode ? (controlled == 0 ? "单人 A" : "单人 B") : "双人";
            string zone = practiceDoor ? ZoneNames[3] : ZoneNames[course.ZoneIndex];
            GUI.Label(new Rect(arms.x + 15, arms.y + 6, 284, 25), $"{zone}   {course.Travel:0}m    {mode}", boldStyle);
            for (int cabin = 0; cabin < 2; cabin++)
            {
                float x = arms.x + 15 + cabin * 143;
                Ball ball = course.Balls[cabin];
                Color tone = ball.Charge > 0 ? ZoneLightPos : ZoneLightNeg;
                for (int mark = 0; mark <= cabin; mark++)
                    FacilityConsole.Fill(new Rect(x + mark * 5, arms.y + 42, 3, 12), tone);
                string status = ball.Slot == SlotCharge ? "充能槽" : ball.Slot == SlotSteer ? "转向槽" :
                    ball.Slot == SlotCannon
                        ? (course.CannonTarget(cabin) < 0 ? "未锁定" : FireKey(cabin))
                        : "自由滚动";
                GUI.Label(new Rect(x + 15, arms.y + 38, 122, 24),
                    $"{(cabin == 0 ? "A" : "B")}{(ball.Charge > 0 ? "+" : "−")}  {status}", bodyStyle);
            }
            GUI.Label(new Rect(arms.x + 15, arms.y + 67, 284, 18),
                "F1 键位   F2 模式   F3 减少动作   M 静音", smallStyle);
        }

        private void PostAction(string text, Color color, int wall = -1, float lifetime = .95f)
        {
            actionNotice = text;
            noticeColor = color;
            noticeWall = wall;
            noticeUntil = Time.unscaledTime + lifetime;
        }

        private void ResetActionPresentation()
        {
            actionNotice = null;
            noticeWall = -1;
            noticeUntil = 0;
            spendStep = -1;
            spendUntil = 0;
            flashAlpha = fovKick = camShake = hitStop = 0;
            camReady = false;
            for (int cabin = 0; cabin < cannonRecoil.Length; cabin++)
            {
                cannonRecoil[cabin] = 0f;
                ballVisual[cabin] = ballPrev[cabin] = course.Balls[cabin].Position;
                ballSquash[cabin] = 0f;
                ballWasSnapped[cabin] = false;
            }
            for (int i = 0; i < tracerAge.Length; i++) tracerAge[i] = tracerLife[i];
            if (tracerLines != null)
                foreach (LineRenderer line in tracerLines) line.enabled = false;
            foreach (FxSprite sprite in fxSprites) { sprite.Active = false; sprite.R.enabled = false; }
            foreach (FxDebris shard in fxDebris) { shard.Active = false; shard.R.enabled = false; }
            if (dashLines != null)
                foreach (LineRenderer line in dashLines) line.enabled = false;
            dashAge = 1;
        }

        private static string CabinName(int mask) => mask == 1 ? "A" : mask == 2 ? "B" : "A / B";

        private string FireKey(int cabin) => soloMode
            ? (controlled == cabin ? "E" : "Tab → E")
            : cabin == 0 ? "E" : "/";

        private string MoveToCannon(int cabin) => soloMode && controlled != cabin
            ? $"Tab 到 {(cabin == 0 ? "A" : "B")} · 进炮位"
            : $"{(cabin == 0 ? "A" : "B")} 进炮位";

        private void ConsumeActionEvents()
        {
            for (int i = 0; i < course.EventCount; i++)
            {
                ActionEvent evt = course.Events[i];
                if (evt.After < evt.Before)
                {
                    if (spendStep != evt.Step) lastSpend = 0;
                    spendStep = evt.Step;
                    lastSpend += evt.Before - evt.After;
                    spendUntil = Time.unscaledTime + .35f;
                }
                if (evt.Kind == ActionKind.Shot)
                {
                    HandleShot(evt);
                    continue;
                }
                switch (evt.Kind)
                {
                    case ActionKind.Opened:
                        ShowDoorOpened(evt.Wall);
                        break;
                    case ActionKind.Expired:
                        PostAction("双锁超时 · 两侧已复位", FacilityConsole.Amber, evt.Wall, 1.4f);
                        DuckAmbience();
                        Play(clipHalf, .37f, .71f);
                        break;
                    case ActionKind.Passed:
                        if (course.Walls[evt.Wall].Parts != 3) break;
                        PostAction("双舱通过 · 航道已清空", MintColor, lifetime: 1.1f);
                        FxRing(ship.position + ship.forward * ShipNose, MintColor, .52f, 2.35f, .31f, true);
                        Play(clipCheck, .37f, 1.2f);
                        break;
                    case ActionKind.Dash:
                        if (evt.Result == ActionResult.Unlocked) Play(clipDash, .45f);
                        else
                        {
                            string reason = evt.Result == ActionResult.NotSeated ? "先离开槽位" :
                                evt.Result == ActionResult.LowPower ? "冲刺需要 15% 电量" : $"冲刺冷却 {course.DashLeft:0.0}s";
                            PostAction($"{CabinName(evt.Cabins)} · {reason}", FacilityConsole.Amber);
                            Play(clipShootDeny, .28f, 1.12f);
                        }
                        break;
                }
            }
        }

        private void HandleShot(ActionEvent evt)
        {
            int cabin = evt.Cabins == 1 ? 0 : 1;
            if (!evt.Fired)
            {
                string reason = evt.Result == ActionResult.NotSeated ? MoveToCannon(cabin) :
                    evt.Result == ActionResult.Cooling ? $"{CabinName(evt.Cabins)} 炮口冷却" : "开炮需要 10% 电量";
                PostAction(reason, FacilityConsole.Amber);
                Play(clipShootDeny, .26f, 1.18f);
                return;
            }

            Vector3 muzzle = cannonMuzzles[cabin].position;
            cannonRecoil[cabin] = 1f;
            Vector3 end = evt.Wall >= 0 && wallLockAnchors[evt.Wall, cabin] != null
                ? wallLockAnchors[evt.Wall, cabin].position : muzzle + ship.forward * 13f;
            Color color = cabin == 0 ? ZoneLightPos : ZoneLightNeg;
            FxFlash(muzzle + ship.forward * .24f, color, new Vector2(.72f, .72f), .075f);
            FxShotTracer(muzzle, end, color);
            Play(clipShoot, .47f, cabin == 0 ? 1.03f : .94f);
            Shake(.12f);
            if (evt.Result == ActionResult.Miss)
            {
                PostAction($"{CabinName(evt.Cabins)} 空射 · −{evt.Before - evt.After:0} 电量 · 未锁定", FacilityConsole.Amber);
                return;
            }
            if (evt.Result == ActionResult.Duplicate)
            {
                FxPulse(end, color, .8f, .16f);
                PostAction("这侧已击中 · 补另一侧", FacilityConsole.Amber, evt.Wall);
                return;
            }
            FxFlash(end, color, new Vector2(1.23f, 1.13f), .10f);
            FxDebrisBurst(end, matFxShard, 4, 1.9f, Vector3.back * .18f);
            if (course.Walls[evt.Wall].HalfOpen)
            {
                FxRing(end, color, .43f, 1.27f, .21f, true);
                DuckAmbience();
                Play(clipHalf, .39f);
            }
        }

        private void ShowDoorOpened(int index)
        {
            Wall wall = course.Walls[index];
            bool final = wall.Kind == WallKind.FinalGate, pair = wall.Parts == 3;
            Vector3 center = FlightPoint(wall.Travel - .4f, 0f, (final ? 4.3f : 2.9f) * .5f);
            FxRing(center, MintColor, .85f, final ? 7.6f : 5f, .41f, true);
            FxFlash(center, new Color(1f, .87f, .68f, .8f), new Vector2(final ? 8f : 4.8f, 2.7f), .15f);
            for (int sign = -1; sign <= 1; sign += 2)
                FxDebrisBurst(center + Vector3.right * (sign * 3.5f), matFxShard, pair ? 6 : 3,
                    3.0f, Vector3.right * (sign * 2.9f) + Vector3.down * .9f);
            if (!reducedMotion) fovKick = Mathf.Max(fovKick, final ? 1.1f : .44f);
            Shake(final ? .78f : .32f);
            Flash(MintColor, final ? .26f : .13f);
            hitStop = reducedMotion ? 0 : final ? .10f : .065f;
            DuckAmbience();
            Play(clipBoom, .60f);
            if (final) Play(clipFinalOpen, .61f);
            PostAction(pair ? "双锁解除 · 整门已开" : "锁芯解除 · 航道开放", MintColor, index, 1.4f);
        }
    }
}
