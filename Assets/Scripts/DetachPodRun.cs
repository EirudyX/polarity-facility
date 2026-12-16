using System;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace PolarityFacility
{
    // 小关二《脱轨舱》灰盒控制器：输入、状态、HUD。规则全部在 DetachPodCourse。
    // 默认单人可测：同一套按键（WASD / Q / E）控「当前操控球」，Tab 在 A 球与 B 球之间切换；
    // 按 F2 可切到双人并行键位（A: WASD/Q/E，B: 方向键/右Shift、/）。
    public sealed partial class DetachPodRun : MonoBehaviour
    {
        internal const string SceneName = "DetachPod";

        private enum State { Ready, Running, Finished }

        private readonly DetachPodCourse course = new DetachPodCourse();
        private State state = State.Ready;
        private bool soloMode = true;
        private int controlled;
        private Vector2 moveA, moveB;
        private bool flipA, flipB, fireA, fireB;
        private bool hasCharged, hasFired;
        private Font font;
        private GUIStyle titleStyle, bodyStyle, smallStyle, hintStyle, bannerStyle, boldStyle, labelStyle;

        private void Awake()
        {
            font = LevelNavigation.FindChineseFont();
            BuildGraybox();
            SyncVisuals();
        }

        private void Start()
        {
            string[] args = Environment.GetCommandLineArgs();
            int proof = Array.IndexOf(args, "-detachProof");
            if (proof >= 0)
                StartCoroutine(Proof(proof + 1 < args.Length ? args[proof + 1] : null));
        }

        private void Update()
        {
            if (proving) return;
            if (Input.GetKeyDown(KeyCode.Escape) && LevelNavigation.MenuAvailable)
            {
                SceneManager.LoadScene("LevelMenu");
                return;
            }
            if (state == State.Ready)
            {
                if (Input.GetKeyDown(KeyCode.F2)) soloMode = !soloMode;
                if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter))
                {
                    Restart();
                    state = State.Running;
                }
                return;
            }
            if (Input.GetKeyDown(KeyCode.R)) { Restart(); state = State.Running; return; }
            if (Input.GetKeyDown(KeyCode.F2)) { soloMode = !soloMode; controlled = 0; }

            if (soloMode)
            {
                if (Input.GetKeyDown(KeyCode.Tab)) controlled ^= 1;
                Vector2 move = new Vector2(Axis(KeyCode.D, KeyCode.A), Axis(KeyCode.W, KeyCode.S));
                bool flip = Input.GetKeyDown(KeyCode.Q);
                bool fire = Input.GetKeyDown(KeyCode.E);
                if (controlled == 0) { moveA = move; flipA |= flip; fireA |= fire; moveB = Vector2.zero; }
                else { moveB = move; flipB |= flip; fireB |= fire; moveA = Vector2.zero; }
            }
            else
            {
                moveA = new Vector2(Axis(KeyCode.D, KeyCode.A), Axis(KeyCode.W, KeyCode.S));
                moveB = new Vector2(Axis(KeyCode.RightArrow, KeyCode.LeftArrow), Axis(KeyCode.UpArrow, KeyCode.DownArrow));
                flipA |= Input.GetKeyDown(KeyCode.Q);
                flipB |= Input.GetKeyDown(KeyCode.RightShift);
                fireA |= Input.GetKeyDown(KeyCode.E);
                fireB |= Input.GetKeyDown(KeyCode.Slash);
            }
        }

        private void FixedUpdate()
        {
            if (proving || state != State.Running) return;
            if (fireA || fireB) hasFired = true;
            course.Step(Time.fixedDeltaTime,
                new DetachPodCourse.Input(moveA, flipA, fireA),
                new DetachPodCourse.Input(moveB, flipB, fireB));
            flipA = flipB = fireA = fireB = false;
            if (course.Charging) hasCharged = true;
            if (course.Finished) state = State.Finished;
        }

        private void LateUpdate()
        {
            SyncVisuals();
        }

        private void Restart()
        {
            course.Reset();
            hasCharged = hasFired = false;
            flipA = flipB = fireA = fireB = false;
            moveA = moveB = Vector2.zero;
        }

        private static int Axis(KeyCode positive, KeyCode negative) =>
            (Input.GetKey(positive) ? 1 : 0) - (Input.GetKey(negative) ? 1 : 0);

        private void OnDestroy()
        {
            if (font != null) Destroy(font);
        }

        // ── HUD ──────────────────────────────────────────────────────────

        private void EnsureStyles()
        {
            if (titleStyle != null) return;
            titleStyle = FacilityConsole.TextStyle(font, 24, FacilityConsole.Text, FontStyle.Bold);
            bodyStyle = FacilityConsole.TextStyle(font, 15, FacilityConsole.Text);
            boldStyle = FacilityConsole.TextStyle(font, 16, FacilityConsole.Text, FontStyle.Bold);
            smallStyle = FacilityConsole.TextStyle(font, 12, FacilityConsole.Muted);
            hintStyle = FacilityConsole.TextStyle(font, 17, FacilityConsole.Text, FontStyle.Bold, TextAnchor.MiddleCenter);
            bannerStyle = FacilityConsole.TextStyle(font, 20, FacilityConsole.Text, FontStyle.Bold, TextAnchor.MiddleCenter);
            labelStyle = FacilityConsole.TextStyle(font, 14, FacilityConsole.Text, FontStyle.Bold, TextAnchor.MiddleCenter);
        }

        private void OnGUI()
        {
            EnsureStyles();
            if (state == State.Ready) { DrawReady(); return; }
            DrawWorldLabels();
            DrawEnergyPanel();
            DrawStatusPanel();
            DrawHintBanners();
            DrawControls();
        }

        private void DrawReady()
        {
            FacilityConsole.Fill(new Rect(0, 0, Screen.width, Screen.height), new Color(0f, 0f, 0f, .62f));
            float w = Mathf.Min(760, Screen.width - 60), h = 430;
            var panel = new Rect((Screen.width - w) * .5f, (Screen.height - h) * .5f, w, h);
            FacilityConsole.Fill(panel, new Color(.035f, .065f, .10f, .95f));
            FacilityConsole.Fill(new Rect(panel.x, panel.y, panel.width, 3), FacilityConsole.Cyan);
            GUI.Label(new Rect(panel.x + 28, panel.y + 22, w - 56, 34), "《极性失控》小关二 · 脱轨舱（灰盒原型）", titleStyle);
            GUI.Label(new Rect(panel.x + 28, panel.y + 66, w - 56, 24),
                "灰盒验证：3 槽位（转向 / 充能 / 炮位）· 电量共同成绩 · 单色墙 · 双色墙窗口 · 急转脱出", bodyStyle);
            GUI.Label(new Rect(panel.x + 28, panel.y + 100, w - 56, 24),
                "不含美术、音乐与剧情；数值全部为待标定初值。", smallStyle);

            string mode = soloMode
                ? "当前模式：单人可测 —— 一套按键同时控当前球，Tab 切换 A / B 球"
                : "当前模式：双人并行 —— A: WASD/Q/E，B: 方向键/右 Shift、/";
            FacilityConsole.Fill(new Rect(panel.x + 28, panel.y + 138, w - 56, 38), new Color(.05f, .10f, .15f, .9f));
            GUI.Label(new Rect(panel.x + 40, panel.y + 144, w - 80, 26), mode, boldStyle);

            GUI.Label(new Rect(panel.x + 28, panel.y + 190, w - 56, 24),
                "移动：WASD（或方向键）    切极：Q    开火：E    切换操控球：Tab", bodyStyle);
            GUI.Label(new Rect(panel.x + 28, panel.y + 220, w - 56, 24),
                "滚动球进槽位后松开方向键停 0.2 秒吸附；吸附后按住任意方向 0.2 秒即可离开。", bodyStyle);
            GUI.Label(new Rect(panel.x + 28, panel.y + 250, w - 56, 24),
                "槽位颜色与标签：青色=充能槽（一正一负）  橙色=转向槽（正左负右）  紫色=炮位。", bodyStyle);
            GUI.Label(new Rect(panel.x + 28, panel.y + 280, w - 56, 24),
                "双色墙：正、负两处机关须在 1.5 秒窗口内先后命中，单边只解锁一半。", bodyStyle);
            GUI.Label(new Rect(panel.x + 28, panel.y + 310, w - 56, 24),
                "急转：前方无路时，两球同号坐进转向槽。", bodyStyle);
            GUI.Label(new Rect(panel.x + 28, panel.y + 322, w - 56, 22),
                "R 重开    F2 切换单人 / 双人    Esc 返回选关", smallStyle);
            GUI.Label(new Rect(panel.x + 28, panel.y + 372, w - 56, 34),
                "Enter 开始", titleStyle);
        }

        private void DrawEnergyPanel()
        {
            var panel = new Rect(24, 20, 372, 104);
            FacilityConsole.Fill(panel, new Color(.035f, .065f, .10f, .88f));
            bool low = course.Energy < DetachPodCourse.LowEnergy;
            bool blink = Mathf.PingPong(Time.unscaledTime * 4f, 1f) > .5f;
            Color energyColor = low ? FacilityConsole.Red : course.Charging ? FacilityConsole.Cyan :
                course.Energy >= DetachPodCourse.MaxEnergy - .01f ? MintColor : FacilityConsole.Text;
            FacilityConsole.Fill(new Rect(panel.x, panel.y, panel.width, 2),
                low && blink ? FacilityConsole.Red : energyColor);
            GUI.Label(new Rect(panel.x + 16, panel.y + 10, 160, 26), "电量", boldStyle);
            GUI.Label(new Rect(panel.x + panel.width - 170, panel.y + 8, 154, 28),
                $"{Mathf.CeilToInt(course.Energy)} / {DetachPodCourse.MaxEnergy:0}", titleStyle);
            var bar = new Rect(panel.x + 16, panel.y + 48, panel.width - 32, 16);
            FacilityConsole.Fill(bar, new Color(.12f, .17f, .22f, .95f));
            FacilityConsole.Fill(new Rect(bar.x, bar.y, bar.width * Mathf.Clamp01(course.Energy / DetachPodCourse.MaxEnergy), bar.height),
                low && blink ? new Color(1f, .35f, .37f, 1f) : energyColor);
            string status;
            if (course.Charging) status = $"充电中  +{DetachPodCourse.ChargePerSecond:0}/s（两球异号坐稳充能槽）";
            else if (course.ChargeMismatch) status = "同号不充 · 需要一正一负";
            else if (course.Energy >= DetachPodCourse.MaxEnergy - .01f) status = "满电";
            else if (low) status = $"低电预警 · 去充能槽（每秒 -{DetachPodCourse.DrainPerSecond:0.0}）";
            else status = $"耗电 -{DetachPodCourse.DrainPerSecond:0.0}/s · 等待充电";
            GUI.Label(new Rect(panel.x + 16, panel.y + 70, panel.width - 32, 24), status, smallStyle);
        }

        private void DrawStatusPanel()
        {
            float w = 320, h = 154;
            var panel = new Rect(Screen.width - w - 24, 20, w, h);
            FacilityConsole.Fill(panel, new Color(.035f, .065f, .10f, .88f));
            float y = panel.y + 10;
            string steer;
            Color steerColor = FacilityConsole.Muted;
            if (course.SharpSteer) { steer = "急转就绪（双球同号）"; steerColor = MintColor; }
            else if (course.SteerDirection < 0) { steer = "左变道"; steerColor = FacilityConsole.Amber; }
            else if (course.SteerDirection > 0) { steer = "右变道"; steerColor = FacilityConsole.Amber; }
            else steer = "直行";
            GUI.Label(new Rect(panel.x + 14, y, w - 28, 24),
                $"转向：{steer}   航道：{DetachPodCourse.LaneName(course.Lateral)}", boldStyle);
            y += 28;
            string charge = course.Charging ? "充电中" : course.ChargeMismatch ? "同号不充（需要一正一负）" :
                course.Balls[0].Slot == DetachPodCourse.SlotCharge && course.Balls[1].Slot == DetachPodCourse.SlotCharge
                    ? "两端已就位" : "未就绪（需两球同坐充能槽）";
            GUI.Label(new Rect(panel.x + 14, y, w - 28, 22), "充能：" + charge, bodyStyle);
            y += 26;
            for (int cabin = 0; cabin < 2; cabin++)
            {
                DetachPodCourse.Ball ball = course.Balls[cabin];
                Color pole = ball.Charge > 0 ? new Color(1f, .42f, .48f) : new Color(.48f, .72f, 1f);
                bool active = soloMode && controlled == cabin;
                var row = new Rect(panel.x + 14, y, w - 28, 24);
                if (active) FacilityConsole.Fill(row, new Color(.10f, .22f, .32f, .95f));
                FacilityConsole.Fill(new Rect(row.x + 2, row.y + 4, 5, 16), pole);
                string slot = ball.Slot == DetachPodCourse.SlotCharge ? "充能槽" :
                    ball.Slot == DetachPodCourse.SlotSteer ? "转向槽" :
                    ball.Slot == DetachPodCourse.SlotCannon ? (cabin == 0 ? "炮位 · 正电炮" : "炮位 · 负电炮") : "自由滚动";
                GUI.Label(new Rect(row.x + 14, row.y, row.width - 14, 24),
                    $"{(cabin == 0 ? "A" : "B")} 球  {(ball.Charge > 0 ? "正电 +" : "负电 −")}  ·  {slot}" +
                    (active ? "  ◀ 操控" : ""), bodyStyle);
                y += 26;
            }
            GUI.Label(new Rect(panel.x + 14, panel.y + h - 26, w - 28, 20),
                (soloMode ? "单人：Tab 切球 · F2 双人" : "双人：F2 切回单人") + " · 槽内按住方向 0.2s 脱槽", smallStyle);
        }

        private void DrawWorldLabels()
        {
            if (view == null || ship == null) return;
            for (int cabin = 0; cabin < 2; cabin++)
            {
                float cx = cabin == 0 ? -DetachPodCourse.CabinOffset : DetachPodCourse.CabinOffset;
                DetachPodCourse.Ball ball = course.Balls[cabin];
                for (int slot = 0; slot < 3; slot++)
                {
                    bool occupied = ball.Slot == slot;
                    string name = slot == DetachPodCourse.SlotCharge ? "充能槽" :
                        slot == DetachPodCourse.SlotSteer ? "转向槽" : "炮位";
                    Color accent = slot == DetachPodCourse.SlotCharge ? ChargeColor :
                        slot == DetachPodCourse.SlotSteer ? SteerColor : CannonColor;
                    Vector2 at = DetachPodCourse.SlotCenter(slot);
                    Vector3 world = ship.TransformPoint(new Vector3(cx + at.x, .14f, at.y - .66f));
                    DrawWorldLabel(world, name + (occupied ? " · 已吸附" : ""), accent, occupied);
                }
                Vector3 ballWorld = ship.TransformPoint(new Vector3(cx + ball.Position.x, 1.02f, ball.Position.y));
                string tag = (cabin == 0 ? "A" : "B") + (ball.Charge > 0 ? "+" : "−");
                if (state == State.Running && soloMode && controlled == cabin) tag += " 操控中";
                DrawWorldLabel(ballWorld, tag, ball.Charge > 0 ? new Color(1f, .42f, .48f) : new Color(.48f, .72f, 1f), false);
            }
        }

        private void DrawWorldLabel(Vector3 world, string text, Color accent, bool strong)
        {
            Vector3 screen = view.WorldToScreenPoint(world);
            if (screen.z <= 0f) return;
            float width = 18f + text.Length * 15f;
            float x = Mathf.Clamp(screen.x - width * .5f, 4f, Screen.width - width - 4f);
            float y = Mathf.Clamp(Screen.height - screen.y - 11f, 4f, Screen.height - 26f);
            var rect = new Rect(x, y, width, 22);
            FacilityConsole.Fill(rect, strong ? new Color(.08f, .16f, .24f, .94f) : new Color(.03f, .06f, .10f, .80f));
            FacilityConsole.Fill(new Rect(rect.x, rect.yMax - 2, rect.width, 2), accent);
            GUI.Label(rect, text, labelStyle);
        }

        private void DrawHintBanners()
        {
            float center = Screen.width * .5f;
            float width = Mathf.Min(680, Screen.width - 40);

            string guide = null;
            if (!hasCharged && course.Travel < 22f)
                guide = "滚进带标签的槽位后松开方向键停 0.2 秒吸附；按住任意方向 0.2 秒可离开槽位";
            else if (!hasCharged && course.Travel >= 42f && course.Travel < 76f)
                guide = "首充：两球同时坐进青色充能槽，一正一负才会持续回电（同号不充）";
            else if (!hasFired && course.Travel >= 76f && course.Travel < 104f)
                guide = "进紫色炮位开火：A 仓固定正电炮（E），B 仓固定负电炮（/），每发扣 10% 电量";
            if (guide != null && course.Fault == null && state == State.Running)
            {
                var g = new Rect(center - width * .5f, Screen.height - 140, width, 36);
                FacilityConsole.Fill(g, new Color(.035f, .065f, .10f, .88f));
                FacilityConsole.Fill(new Rect(g.x, g.y, 3, g.height), FacilityConsole.Cyan);
                GUI.Label(g, guide, bodyStyle);
            }

            if (course.Fault != null)
            {
                var b = new Rect(center - width * .5f, Screen.height * .42f, width, 52);
                FacilityConsole.Fill(b, new Color(.16f, .03f, .05f, .95f));
                FacilityConsole.Fill(new Rect(b.x, b.y, b.width, 2), FacilityConsole.Red);
                GUI.Label(b, $"{course.Fault}  ·  {Mathf.Max(0f, course.ResetTimer):0.0}s 后回到检查点（R 立即重开）", bannerStyle);
                return;
            }
            if (state == State.Finished)
            {
                var b = new Rect(center - width * .5f, Screen.height * .42f, width, 52);
                FacilityConsole.Fill(b, new Color(.03f, .12f, .11f, .95f));
                FacilityConsole.Fill(new Rect(b.x, b.y, b.width, 2), MintColor);
                GUI.Label(b, $"灰盒路线完成 · 用时 {course.Elapsed:0.0}s · R 重玩 / Esc 返回", bannerStyle);
                return;
            }

            var (hint, hintColor) = NextHint();
            if (hint == null) return;
            var hintPanel = new Rect(center - width * .5f, Screen.height - 92, width, 40);
            FacilityConsole.Fill(hintPanel, new Color(.035f, .065f, .10f, .9f));
            FacilityConsole.Fill(new Rect(hintPanel.x, hintPanel.y, 3, hintPanel.height), hintColor);
            GUI.Label(hintPanel, hint, hintStyle);
        }

        private (string text, Color color) NextHint()
        {
            float t = course.Travel;
            float best = float.MaxValue;
            string text = null;
            Color color = FacilityConsole.Muted;

            foreach (var gate in DetachPodCourse.Gates)
            {
                float d = gate.Travel - t;
                if (d < -1f || d > 34f || d >= best) continue;
                best = d;
                text = $"航道闸 {d:0}m · 须走{DetachPodCourse.LaneName(gate.Lane)}道（当前：{DetachPodCourse.LaneName(course.Lateral)}）";
                color = FacilityConsole.Amber;
            }
            foreach (DetachPodCourse.Wall wall in course.Walls)
            {
                if (wall.Open) continue;
                float d = wall.Travel - t;
                if (d < -1f || d > 34f || d >= best) continue;
                best = d;
                if (wall.Parts == 1)
                {
                    text = $"正电墙 {d:0}m · 需 A 球进 A 仓炮位按 E（正电炮）";
                    color = PosColor;
                }
                else if (wall.Parts == 2)
                {
                    text = $"负电墙 {d:0}m · 需 B 球进 B 仓炮位按 /（负电炮）";
                    color = NegColor;
                }
                else if (wall.Broken == 0)
                {
                    text = $"双色墙 {d:0}m · 正、负两处机关须在 {DetachPodCourse.DoubleWallWindow:0.0}s 内先后命中";
                    color = FacilityConsole.Cyan;
                }
                else
                {
                    text = $"双色墙 · 已命中 1 处 · 窗口还剩 {wall.WindowLeft(course.Elapsed):0.0}s，另一球补炮";
                    color = FacilityConsole.Red;
                }
            }
            float finish = DetachPodCourse.FinishTravel - t;
            if (finish >= -.5f && finish <= DetachPodCourse.SharpWarnDistance && finish < best)
            {
                text = $"前方无路 {finish:0}m · 两球同号坐进转向槽急转" + (course.SharpSteer ? "（已就绪）" : "");
                color = MintColor;
            }
            return (text, color);
        }

        private void DrawControls()
        {
            string controls = soloMode
                ? "单人：WASD/方向键 移动 · Q 切极 · E 开火 · Tab 切换 A/B 球 · F2 双人 · R 重开 · Esc 返回"
                : "A: WASD 移动 · Q 切极 · E 开火    B: 方向键 移动 · 右Shift 切极 · / 开火 · F2 单人 · R 重开 · Esc 返回";
            GUI.Label(new Rect(0, Screen.height - 30, Screen.width, 24), controls, smallStyle);
        }
    }
}
