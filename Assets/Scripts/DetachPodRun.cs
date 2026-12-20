using System;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace PolarityFacility
{
    // 小关二《脱轨舱》控制器：输入、状态机、HUD、结算。
    // 原型默认单人可测：同一套按键（WASD / Q / E / 左Shift）控当前操控球，Tab 切 A/B；F2 切双人并行键位。
    public sealed partial class DetachPodRun : MonoBehaviour
    {
        internal const string SceneName = "DetachPod";
        internal static bool EnterWithPairedControls { private get; set; }

        private enum State { Ready, Running, Breakout, Result }

        private readonly DetachPodCourse course = new DetachPodCourse();
        private State state = State.Ready;
        private bool soloMode = true;
        private int controlled;
        private bool hasCharged, hasFired;
        private bool showControls;
        private float breakoutUntil;
        private Vector2 moveA, moveB;
        private bool flipA, flipB, fireA, fireB, dashA, dashB;
        private Font font;
        private GUIStyle titleStyle, headingStyle, bodyStyle, smallStyle, hintStyle, bannerStyle, boldStyle,
            labelStyle, cellTextStyle, resultStyle, gradeStyle, bigNumberStyle;
        private Texture2D vignetteTex;
        private float flashAlpha;
        private Color flashColor = Color.white;
        private float hitStop;
        private bool fxInit;
        private int fxNear, fxBatteries, fxDashes, fxCracks, fxCheckpoint;
        private readonly int[] fxSlots = { -1, -1 };
        private readonly int[] fxCharges = { 1, -1 };
        private bool fxSharp, fxFinished;

        private void LegacyAwake()
        {
            soloMode = !EnterWithPairedControls;
            EnterWithPairedControls = false;
            font = LevelNavigation.FindChineseFont();
            BuildGraybox();
            InitAudio();
            vignetteTex = Own(MakeVignette());
            SyncVisuals();
        }

        private static Texture2D MakeVignette()
        {
            const int size = 96;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
                hideFlags = HideFlags.HideAndDontSave
            };
            var pixels = new Color[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float u = Mathf.Abs(x / (size - 1f) * 2f - 1f);
                float v = Mathf.Abs(y / (size - 1f) * 2f - 1f);
                float edge = Mathf.Pow(Mathf.Max(u * .92f, v * .92f), 2.6f);
                float corner = Mathf.Pow(Mathf.Max(0f, u + v - 1.05f), 1.7f) * .6f;
                pixels[y * size + x] = new Color(.01f, .02f, .035f, Mathf.Clamp01(edge * .68f + corner));
            }
            texture.SetPixels(pixels);
            texture.Apply(false, true);
            return texture;
        }

        private void LegacyStart()
        {
            string[] args = Environment.GetCommandLineArgs();
            if (Array.IndexOf(args, "-collapseToDetach") >= 0)
            {
                if (soloMode) Debug.LogError("FAIL campaign: paired controls were lost at the ready screen");
                else Debug.Log("PASS campaign: shared exit loaded Detach Pod at the ready screen with paired controls");
                Application.Quit(soloMode ? 1 : 0);
                return;
            }
            int proof = Array.IndexOf(args, "-detachProof");
            if (proof >= 0)
                StartCoroutine(Proof(proof + 1 < args.Length ? args[proof + 1] : null));
            int section = Array.IndexOf(args, "-detachSectionProof");
            if (section >= 0)
                StartCoroutine(ProofDoubleSection(section + 1 < args.Length ? args[section + 1] : null));
        }

        private void LegacyUpdate()
        {
            flashAlpha = Mathf.Max(0f, flashAlpha - Time.unscaledDeltaTime * 3.4f);
            respawnFade = Mathf.Max(0f, respawnFade - Time.unscaledDeltaTime * 2.2f);
            if (proving) return;
            UpdateAudio();
            if (Input.GetKeyDown(KeyCode.F1)) showControls = !showControls;
            if (Input.GetKeyDown(KeyCode.F3))
            {
                reducedMotion = !reducedMotion;
                if (reducedMotion) flashAlpha = fovKick = camShake = hitStop = 0;
            }
            if (Input.GetKeyDown(KeyCode.Escape) && LevelNavigation.MenuAvailable)
            {
                SceneManager.LoadScene("LevelMenu");
                return;
            }
            if (state == State.Ready)
            {
                if (Input.GetKeyDown(KeyCode.F2)) soloMode = !soloMode;
                if (Input.GetKeyDown(KeyCode.F4))
                {
                    practiceDoor = true;
                    Restart();
                    state = State.Running;
                }
                if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter))
                {
                    practiceDoor = false;
                    Restart();
                    state = State.Running;
                }
                return;
            }
            if (Input.GetKeyDown(KeyCode.R)) { Restart(); state = State.Running; return; }
            if (Input.GetKeyDown(KeyCode.F2))
            {
                soloMode = !soloMode;
                controlled = 0;
                flipA = flipB = fireA = fireB = dashA = dashB = false;
                moveA = moveB = Vector2.zero;
                return;
            }
            if (state == State.Breakout)
            {
                UpdateLanding();
                return;
            }
            if (state == State.Result && practiceDoor && Input.GetKeyDown(KeyCode.Return))
            {
                practiceDoor = false;
                Restart();
                state = State.Ready;
                return;
            }
            if (Input.GetKeyDown(KeyCode.Return) && TryEnterMutualSwitch()) return;
            if (state != State.Running) return;

            if (soloMode)
            {
                if (Input.GetKeyDown(KeyCode.Tab)) controlled ^= 1;
                Vector2 move = new Vector2(Axis(KeyCode.D, KeyCode.A), Axis(KeyCode.W, KeyCode.S));
                bool flip = Input.GetKeyDown(KeyCode.Q);
                bool fire = Input.GetKeyDown(KeyCode.E);
                bool dash = Input.GetKeyDown(KeyCode.LeftShift);
                if (controlled == 0)
                {
                    moveA = move; flipA |= flip; fireA |= fire; dashA |= dash; moveB = Vector2.zero;
                }
                else
                {
                    moveB = move; flipB |= flip; fireB |= fire; dashB |= dash; moveA = Vector2.zero;
                }
            }
            else
            {
                moveA = new Vector2(Axis(KeyCode.D, KeyCode.A), Axis(KeyCode.W, KeyCode.S));
                moveB = new Vector2(Axis(KeyCode.RightArrow, KeyCode.LeftArrow), Axis(KeyCode.UpArrow, KeyCode.DownArrow));
                flipA |= Input.GetKeyDown(KeyCode.Q);
                flipB |= Input.GetKeyDown(KeyCode.RightShift);
                fireA |= Input.GetKeyDown(KeyCode.E);
                fireB |= Input.GetKeyDown(KeyCode.Slash);
                dashA |= Input.GetKeyDown(KeyCode.LeftShift);
                dashB |= Input.GetKeyDown(KeyCode.RightControl);
            }
        }

        private void LegacyFixedUpdate()
        {
            if (proving || state != State.Running) return;
            if (hitStop > 0f)
            {
                hitStop -= Time.fixedDeltaTime;
                return;
            }
            AdvanceFlight(Time.fixedDeltaTime,
                new DetachPodCourse.Input(moveA, flipA, fireA, dashA),
                new DetachPodCourse.Input(moveB, flipB, fireB, dashB));
            flipA = flipB = fireA = fireB = dashA = dashB = false;
        }

        private void AdvanceFlight(float step, DetachPodCourse.Input a, DetachPodCourse.Input b)
        {
            course.Step(step, a, b);
            PrepareFlightPath();
            for (int i = 0; i < course.EventCount; i++)
                if (course.Events[i].Kind == DetachPodCourse.ActionKind.Shot &&
                    course.Events[i].Result == DetachPodCourse.ActionResult.Hit) hasFired = true;
            if (course.Charging) hasCharged = true;
            TriggerFx();
            if (practiceDoor && course.Travel >= DetachPodCourse.DoubleSectionEnd && course.Fault == null)
            {
                state = State.Result;
                return;
            }
            if (course.Finished && state == State.Running)
            {
                state = State.Breakout;
                landingLateral = course.Lateral * DetachPodCourse.LaneOffset;
                breakoutUntil = Time.unscaledTime + LandingDuration;
            }
        }

        private void LegacyLateUpdate()
        {
            SyncVisuals();
        }

        private void Restart()
        {
            if (practiceDoor) course.ResetDoubleSection();
            else course.Reset();
            landingProgress = 0f;
            PrepareFlightPath();
            ResetActionPresentation();
            hasCharged = hasFired = false;
            flipA = flipB = fireA = fireB = dashA = dashB = false;
            moveA = moveB = Vector2.zero;
            flashAlpha = 0f;
            hitStop = 0f;
            SyncAudioBaseline();
            SyncFxBaseline();
        }

        private void UpdateLanding()
        {
            landingProgress = Mathf.Clamp01(1f - (breakoutUntil - Time.unscaledTime) / LandingDuration);
            if (landingProgress >= 1f) state = State.Result;
        }

        private static int Axis(KeyCode positive, KeyCode negative) =>
            (Input.GetKey(positive) ? 1 : 0) - (Input.GetKey(negative) ? 1 : 0);

        private void OnApplicationFocus(bool focused)
        {
            if (focused) return;
            flipA = flipB = fireA = fireB = dashA = dashB = false;
            moveA = moveB = Vector2.zero;
        }

        private bool TryEnterMutualSwitch()
        {
            if (state != State.Result || practiceDoor || !Application.CanStreamedLevelBeLoaded(MutualSwitchRun.SceneName))
                return false;
            SceneManager.LoadScene(MutualSwitchRun.SceneName);
            return true;
        }

        private void OnDestroy()
        {
            if (font != null) Destroy(font);
            foreach (UnityEngine.Object asset in generated)
                Destroy(asset);
        }

        // ── HUD ──────────────────────────────────────────────────────────

        private void EnsureStyles()
        {
            if (titleStyle != null) return;
            titleStyle = FacilityConsole.TextStyle(font, 24, FacilityConsole.Text, FontStyle.Bold);
            headingStyle = FacilityConsole.TextStyle(font, 21, FacilityConsole.Text, FontStyle.Bold);
            bodyStyle = FacilityConsole.TextStyle(font, 15, FacilityConsole.Text);
            boldStyle = FacilityConsole.TextStyle(font, 15, FacilityConsole.Text, FontStyle.Bold);
            smallStyle = FacilityConsole.TextStyle(font, 13, FacilityConsole.Muted);
            hintStyle = FacilityConsole.TextStyle(font, 17, FacilityConsole.Text, FontStyle.Bold, TextAnchor.MiddleCenter);
            bannerStyle = FacilityConsole.TextStyle(font, 20, FacilityConsole.Text, FontStyle.Bold, TextAnchor.MiddleCenter);
            labelStyle = FacilityConsole.TextStyle(font, 13, FacilityConsole.Text, FontStyle.Bold, TextAnchor.MiddleCenter);
            cellTextStyle = FacilityConsole.TextStyle(font, 12, FacilityConsole.Text, FontStyle.Bold, TextAnchor.MiddleCenter);
            resultStyle = FacilityConsole.TextStyle(font, 18, FacilityConsole.Text, FontStyle.Bold);
            gradeStyle = FacilityConsole.TextStyle(font, 96, MintColor, FontStyle.Bold, TextAnchor.MiddleCenter);
            bigNumberStyle = FacilityConsole.TextStyle(font, 26, FacilityConsole.Text, FontStyle.Bold);
        }

        private const float UiWidth = 1280f, UiHeight = 720f;
        private float uiScale = 1f, uiOffsetX, uiOffsetY;

        private void LegacyOnGUI()
        {
            EnsureStyles();
            uiScale = Mathf.Min(Screen.width / UiWidth, Screen.height / UiHeight);
            uiOffsetX = (Screen.width - UiWidth * uiScale) * .5f;
            uiOffsetY = (Screen.height - UiHeight * uiScale) * .5f;
            Matrix4x4 previousMatrix = GUI.matrix;
            GUI.matrix = Matrix4x4.TRS(new Vector3(uiOffsetX, uiOffsetY, 0f), Quaternion.identity,
                new Vector3(uiScale, uiScale, 1f));
            if (state == State.Ready) { DrawReady(); GUI.matrix = previousMatrix; return; }
            if (state == State.Result)
            {
                // 结算态：全屏遮罩 + 结算面板，不再叠画世界标签/局内面板
                FacilityConsole.Fill(new Rect(0, 0, UiWidth, UiHeight), new Color(.01f, .015f, .025f, .76f));
                DrawResult();
                GUI.matrix = previousMatrix;
                return;
            }
            if (respawnFade > .003f)
                FacilityConsole.Fill(new Rect(0, 0, UiWidth, UiHeight), new Color(.02f, .03f, .05f, respawnFade * .85f));
            if (vignetteTex != null)
                GUI.DrawTexture(new Rect(0, 0, UiWidth, UiHeight), vignetteTex, ScaleMode.StretchToFill, true);
            DrawWorldLabels();
            if (flashAlpha > .003f)
                FacilityConsole.Fill(new Rect(0, 0, UiWidth, UiHeight), new Color(flashColor.r, flashColor.g, flashColor.b, flashAlpha));
            DrawFlightTelemetry();
            DrawHintBanners();
            if (showControls) DrawControls();
            GUI.matrix = previousMatrix;
        }

        private void DrawReady()
        {
            FacilityConsole.Fill(new Rect(0, 0, UiWidth, UiHeight), new Color(0f, 0f, 0f, .66f));
            float w = 860f, h = 470f;
            var panel = new Rect((UiWidth - w) * .5f, (UiHeight - h) * .5f, w, h);
            FacilityConsole.Panel(panel);
            FacilityConsole.Trace(panel.x + 26, panel.y + 10, 210, FacilityConsole.Cyan);
            GUI.Label(new Rect(panel.x + 28, panel.y + 20, w - 56, 34), "《极性失控》小关二 · 脱轨舱（原型）", titleStyle);
            GUI.Label(new Rect(panel.x + 28, panel.y + 62, w - 56, 24),
                "6 段 1260m：2-1 起飞 → 2-2 首充 → 2-3 单色墙 → 2-4 双色墙 ★ → 2-5 混合压力 → 2-6 急转脱出", bodyStyle);
            GUI.Label(new Rect(panel.x + 28, panel.y + 94, w - 56, 24),
                "3 槽（青=充能 / 橙=转向 / 紫=炮位）· 电量共同成绩 · 电池 +50% · 裂纹障碍 + 过载冲刺 · 终点双色门", bodyStyle);

            string mode = soloMode
                ? "当前模式：单人可测 —— 一套按键控当前球（WASD/Q/E/左Shift），Tab 切 A/B 球"
                : "当前模式：双人并行 —— A: WASD/Q/E/左Shift，B: 方向键 / 右Shift / 斜杠 / 右Ctrl";
            FacilityConsole.Fill(new Rect(panel.x + 28, panel.y + 132, w - 56, 38), new Color(.05f, .10f, .15f, .9f));
            GUI.Label(new Rect(panel.x + 40, panel.y + 138, w - 80, 26), mode, boldStyle);

            GUI.Label(new Rect(panel.x + 28, panel.y + 186, w - 56, 24),
                $"入槽：滚进带标签的槽位后松开方向键停 {DetachPodCourse.SlotSettleTime:0.00}s 吸附；按住任意方向 {DetachPodCourse.SlotReleaseTime:0.00}s 离开（出圈前不再吸回）", bodyStyle);
            GUI.Label(new Rect(panel.x + 28, panel.y + 216, w - 56, 24),
                "转向槽：正电=左变道、负电=右变道；双球同号坐进 = 急转。充能槽：两球异号同槽才回电。", bodyStyle);
            GUI.Label(new Rect(panel.x + 28, panel.y + 246, w - 56, 24),
                soloMode ? "A 仓正炮，B 仓负炮。Tab 换球，E 发射。每发耗电 10%，在 1.5 秒内补齐双锁。"
                    : "A 仓正炮 E，B 仓负炮 /。每发耗电 10%，在 1.5 秒内补齐双锁。", bodyStyle);
            GUI.Label(new Rect(panel.x + 28, panel.y + 276, w - 56, 24),
                soloMode ? "左 Shift 冲刺，耗电 15%。可撞碎裂纹障碍。电量耗尽或撞上障碍会回到检查点。"
                    : "A 左 Shift、B 右 Ctrl 请求冲刺，耗电 15%。可撞碎裂纹障碍。失控后回到检查点。", bodyStyle);
            GUI.Label(new Rect(panel.x + 28, panel.y + 316, w - 56, 22),
                "R 重开    F2 单人 / 双人    M 静音（若无声卡/介意音效）    Esc 返回选关", smallStyle);
            GUI.Label(new Rect(panel.x + 28, panel.y + 362, w - 56, 24),
                "段目标：转向 → 首充 → 单色墙 → 双色墙（记忆点）→ 三拍混合压力 → 急转 + 终点双色门破门落地", smallStyle);
            GUI.Label(new Rect(panel.x + 28, panel.y + 406, w - 56, 34), "Enter 全程   ·   F4 双色门样段", titleStyle);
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
                    if (!occupied && ball.Candidate != slot) continue;
                    string name = slot == DetachPodCourse.SlotCharge ? "充能槽" :
                        slot == DetachPodCourse.SlotSteer ? "转向槽" : "炮位";
                    Color accent = slot == DetachPodCourse.SlotCharge ? ChargeColor :
                        slot == DetachPodCourse.SlotSteer ? SteerColor : CannonColor;
                    Vector2 at = DetachPodCourse.SlotCenter(slot);
                    Vector3 world = ship.TransformPoint(new Vector3(cx + at.x, .14f, at.y - .68f));
                    string status = occupied && slot == DetachPodCourse.SlotCannon
                        ? course.CannonTarget(cabin) < 0 ? " · 未锁定" : $" · {course.Walls[course.CannonTarget(cabin)].Travel:0} m"
                        : occupied ? " · 已吸附" : "";
                    DrawWorldLabel(world, name + status, accent, occupied);
                }
                Vector3 ballWorld = ship.TransformPoint(new Vector3(cx + ball.Position.x, 1.02f, ball.Position.y));
                string tag = (cabin == 0 ? "A" : "B") + (ball.Charge > 0 ? "+" : "−");
                if (state == State.Running && soloMode && controlled == cabin) tag += " 操控中";
                DrawWorldLabel(ballWorld, tag, ball.Charge > 0 ? new Color(1f, .42f, .48f) : new Color(.48f, .72f, 1f), false);
            }
            foreach (DetachPodCourse.Crack crack in course.Cracks)
            {
                if (!crack.Alive) continue;
                float d = crack.Travel - course.Travel;
                if (d < -2f || d > 42f) continue;
                bool inLane = course.InRange(crack, course.Lateral);
                Vector3 world = new Vector3(crack.Lane * DetachPodCourse.LaneOffset, 1.7f, crack.Travel);
                DrawWorldLabel(world, "裂纹障碍" + (inLane ? " · 当前道" : ""), new Color(1f, .62f, .24f), inLane);
            }
            foreach (DetachPodCourse.Battery battery in course.Batteries)
            {
                if (battery.Taken) continue;
                float d = battery.Travel - course.Travel;
                if (d < -2f || d > 42f) continue;
                DrawWorldLabel(new Vector3(0f, 1.75f, battery.Travel), "电池 +50%", new Color(1f, .84f, .42f), false);
            }
        }

        private void DrawWorldLabel(Vector3 world, string text, Color accent, bool strong)
        {
            Vector3 screen = view.WorldToScreenPoint(world);
            if (screen.z <= 0f) return;
            float lx = (screen.x - uiOffsetX) / uiScale;
            float ly = ((Screen.height - screen.y) - uiOffsetY) / uiScale;
            float width = 18f + text.Length * 14.5f;
            float x = Mathf.Clamp(lx - width * .5f, 4f, UiWidth - width - 4f);
            float y = Mathf.Clamp(ly - 11f, 4f, UiHeight - 26f);
            var rect = new Rect(x, y, width, 22);
            FacilityConsole.Fill(rect, strong ? new Color(.08f, .16f, .24f, .94f) : new Color(.03f, .06f, .10f, .80f));
            FacilityConsole.Fill(new Rect(rect.x, rect.yMax - 2, rect.width, 2), accent);
            GUI.Label(rect, text, labelStyle);
        }

        private void DrawHintBanners()
        {
            float center = UiWidth * .5f;
            float width = 720f;

            if (course.Fault != null)
            {
                var b = new Rect(center - width * .5f, UiHeight * .40f, width, 56);
                FacilityConsole.Fill(b, new Color(.16f, .03f, .05f, .95f));
                FacilityConsole.Fill(new Rect(b.x, b.y, b.width, 2), FacilityConsole.Red);
                GUI.Label(b, $"{course.Fault}  ·  {Mathf.Max(0f, course.ResetTimer):0.0}s 后回到检查点（R 立即重开）", bannerStyle);
                return;
            }
            if (state == State.Breakout)
            {
                var b = new Rect(center - width * .5f, UiHeight * .40f, width, 56);
                FacilityConsole.Fill(b, new Color(.03f, .12f, .11f, .95f));
                FacilityConsole.Fill(new Rect(b.x, b.y, b.width, 2), MintColor);
                GUI.Label(b, "终点双色门已破 · 冲出脱轨舱！", bannerStyle);
                return;
            }

            float travel = course.Travel;
            string guide = null;
            var (hint, hintColor) = NextHint();
            if (state == State.Running && hint == null)
            {
                if (travel < 18f) guide = $"滚进槽位后松开方向键停 {DetachPodCourse.SlotSettleTime:0.00}s 吸附；按住任意方向 {DetachPodCourse.SlotReleaseTime:0.00}s 可离开槽位";
                else if (!hasCharged && travel >= 196f && travel < 246f) guide = "首充：两球同时坐进青色充能槽，一正一负才会持续回电（同号不充）";
                else if (!hasFired && travel >= 310f && travel < 354f) guide = $"进炮位 · A 正炮 {FireKey(0)} · B 负炮 {FireKey(1)}";
                else if (travel >= 706f && travel < 758f) guide = "裂纹障碍：按 左Shift / 右Ctrl 过载冲刺（扣 15%）撞碎，或变道绕开";
                else if (travel >= 1132f && travel < 1186f) guide = "前方无路：两球同号同时坐进转向槽急转；转后打破终点双色门冲出";
            }
            if (guide != null)
            {
                var g = new Rect(center - width * .5f, UiHeight - 146, width, 38);
                FacilityConsole.Panel(g, true);
                FacilityConsole.Fill(new Rect(g.x + 4, g.y + 4, 3, g.height - 8), FacilityConsole.Cyan);
                GUI.Label(g, guide, bodyStyle);
            }

            if (Time.unscaledTime < noticeUntil && actionNotice != null &&
                (hint == null || noticeWall >= 0 && !course.Walls[noticeWall].HalfOpen &&
                    (course.Walls[noticeWall].Open || course.ImpactDistance(course.Walls[noticeWall].Travel) > 3f)))
            {
                hint = actionNotice;
                hintColor = noticeColor;
            }
            if (hint == null) return;
            var hintPanel = new Rect(center - width * .5f, UiHeight - (InDoubleSection ? 70f : 96f), width, 44);
            FacilityConsole.Panel(hintPanel, true);
            FacilityConsole.Trace(hintPanel.x + 14, hintPanel.y + 5, 74, hintColor);
            FacilityConsole.Fill(new Rect(hintPanel.x + 4, hintPanel.y + 4, 3, hintPanel.height - 8), hintColor);
            GUI.Label(hintPanel, hint, hintStyle);
        }

        private (string text, Color color) NextHint()
        {
            float travel = course.Travel;
            float best = float.MaxValue;
            string text = null;
            Color color = FacilityConsole.Muted;

            foreach (DetachPodCourse.Gate gate in DetachPodCourse.Gates)
            {
                float d = course.ImpactDistance(gate.Travel);
                if (d <= 0 || d > 38f || d >= best) continue;
                best = d;
                string edge = Mathf.Abs(course.Lateral - gate.Lane) > DetachPodCourse.GateTolerance ? "移入" :
                    Mathf.Abs(course.Lateral - gate.Lane) >= DetachPodCourse.NearMissEdge ? "贴边可过" : "保持";
                text = $"航道闸 {d:0}m · {edge}{DetachPodCourse.LaneName(gate.Lane)}道 · {course.ImpactTime(gate.Travel):0.0}s";
                if (travel < 24f && course.Balls[0].Slot != DetachPodCourse.SlotSteer &&
                    course.Balls[1].Slot != DetachPodCourse.SlotSteer)
                    text = $"进橙色转向槽 · 保持正电向左 · 撞闸 {course.ImpactTime(gate.Travel):0.0}s";
                color = FacilityConsole.Amber;
            }
            for (int index = 0; index < course.Walls.Length; index++)
            {
                DetachPodCourse.Wall wall = course.Walls[index];
                if (wall.Open) continue;
                float d = course.ImpactDistance(wall.Travel);
                if (d <= 0 || d > 56f || d >= best) continue;
                best = d;
                string name = DetachPodCourse.WallName(wall);
                if (wall.Parts != 3)
                {
                    int cabin = wall.Parts == 1 ? 0 : 1;
                    text = $"{name} {d:0}m · " + (course.Balls[cabin].Slot != DetachPodCourse.SlotCannon
                        ? MoveToCannon(cabin) : course.CannonTarget(cabin) == index
                            ? $"{(cabin == 0 ? "A" : "B")} 开炮 {FireKey(cabin)}" : "尚未进入射程");
                    color = cabin == 0 ? ZoneLightPos : ZoneLightNeg;
                }
                else if (wall.Broken == 0)
                {
                    int missing = course.Balls[0].Slot != DetachPodCourse.SlotCannon ? 0 :
                        course.Balls[1].Slot != DetachPodCourse.SlotCannon ? 1 : -1;
                    text = $"{name} {d:0}m · " + (missing >= 0 ? MoveToCannon(missing) :
                        wall.Travel - travel > DetachPodCourse.CannonRange ? "双炮就绪 · 等待进入射程" :
                        soloMode ? $"{(controlled == 0 ? "A" : "B")} 先开 E · 另一舱在 1.5 秒内补炮" : "双炮就绪 · E 与 / 可同时开火");
                    color = FacilityConsole.Cyan;
                }
                else
                {
                    int need = wall.Broken == 1 ? 1 : 0;
                    string action = course.Balls[need].Slot != DetachPodCourse.SlotCannon ? MoveToCannon(need) :
                        $"{(need == 0 ? "A" : "B")} 补炮 {FireKey(need)}";
                    float window = wall.WindowLeft(course.ActionTime), impact = course.ImpactTime(wall.Travel);
                    text = $"{action}  ·  双锁 {window:0.00}s  /  撞击 {impact:0.00}s";
                    color = Mathf.Min(window, impact) <= .35f ? FacilityConsole.Red : FacilityConsole.Amber;
                }
            }
            foreach (DetachPodCourse.Crack crack in course.Cracks)
            {
                if (!crack.Alive) continue;
                float d = course.ImpactDistance(crack.Travel);
                if (d <= 0 || d > 38f || d >= best) continue;
                bool inLane = course.InRange(crack, course.Lateral);
                if (!inLane) continue;
                best = d;
                float clearLane = crack.Lane < 0 ? 0 : course.Lateral <= 0 ? -1 : 1;
                string dash = course.Energy < DetachPodCourse.DashCost ? "电量不足" :
                    course.DashLeft > 0 ? $"冲刺冷却 {course.DashLeft:0.0}s" :
                    course.Balls[0].Slot >= 0 && course.Balls[1].Slot >= 0 ? "先离槽才能冲刺" :
                    soloMode ? "左 Shift 冲刺" : "A 左 Shift / B 右 Ctrl 冲刺";
                text = $"裂纹 {d:0}m · {dash} · 可绕{DetachPodCourse.LaneName(clearLane)}道";
                color = new Color(1f, .62f, .24f);
            }
            float sharp = course.ImpactDistance(DetachPodCourse.SharpTravel);
            if (!course.SharpTurned && sharp > 0 && sharp <= DetachPodCourse.SharpWarnDistance && sharp < best)
            {
                best = sharp;
                string helm = course.SharpSteer
                    ? (course.Balls[0].Charge > 0 ? "双正 · 左弯已就绪" : "双负 · 右弯已就绪")
                    : course.Balls[0].Slot != DetachPodCourse.SlotSteer ? "A 进舵位" :
                    course.Balls[1].Slot != DetachPodCourse.SlotSteer ? "B 进舵位" :
                    soloMode ? "切成同号 · Q" : "切成同号 · A Q / B 右 Shift";
                text = $"前方断轨 · {helm} · {course.ImpactTime(DetachPodCourse.SharpTravel):0.0}s";
                color = MintColor;
            }
            float finish = DetachPodCourse.FinishTravel - travel;
            if (finish >= -.5f && finish <= 38f && finish < best)
            {
                text = course.SharpTurned ? $"冲向接收台 {finish:0}m · 落地结算" : $"终点双色门 {finish:0}m · 破门后冲出落地";
                color = MintColor;
            }
            if (course.Energy < 21f && best > 15f && travel > 40f && travel < 1125f && !course.OppositeCharge)
            {
                text = course.ChargeMismatch ? "低电量 · 在充能槽切成异号" : "低电量 · 先双充，再进舵";
                color = FacilityConsole.Amber;
            }
            return (text, color);
        }

        private void DrawControls()
        {
            string controls = soloMode
                ? "单人：WASD/方向键 移动 · Q 切极 · E 开火 · 左Shift 冲刺 · Tab 切换 A/B 球 · F2 双人 · R 重开 · Esc 返回"
                : "A: WASD 移动 · Q 切极 · E 开火 · 左Shift 冲刺    B: 方向键 移动 · 右Shift 切极 · / 开火 · 右Ctrl 冲刺 · F2 单人 · R 重开";
            GUI.Label(new Rect(0, UiHeight - 30, UiWidth, 24), controls, smallStyle);
        }

        private void DrawResult()
        {
            if (practiceDoor)
            {
                var result = new Rect(362, 241, 556, 218);
                FacilityConsole.Panel(result);
                FacilityConsole.Trace(result.x + 27, result.y + 12, 174, MintColor);
                GUI.Label(new Rect(result.x + 28, result.y + 32, 500, 41), "双色门样段通过", titleStyle);
                GUI.Label(new Rect(result.x + 28, result.y + 92, 500, 31),
                    $"到达 680 m   ·   开火 {course.ShotsFired} 次   ·   回档 {course.Faults} 次", bodyStyle);
                GUI.Label(new Rect(result.x + 28, result.y + 156, 500, 30),
                    "R 重练样段   ·   Enter 回到准备页", boldStyle);
                return;
            }
            FacilityConsole.Fill(new Rect(0, 0, UiWidth, UiHeight), new Color(0f, 0f, 0f, .18f));
            float w = 780, h = 412;
            var panel = new Rect((UiWidth - w) * .5f, (UiHeight - h) * .5f, w, h);
            FacilityConsole.Panel(panel);
            FacilityConsole.Trace(panel.x + 34, panel.y + 14, 230, FacilityConsole.Cyan);
            GUI.Label(new Rect(panel.x + 34, panel.y + 26, w - 68, 40), "脱轨舱 · 冲出成功", titleStyle);
            GUI.Label(new Rect(panel.x + 34, panel.y + 74, w - 68, 26),
                $"2-1 起飞 → 2-6 急转脱出    用时 {Mathf.FloorToInt(course.TotalTime / 60f):00}:{Mathf.Floor(course.TotalTime % 60f):00}",
                bodyStyle);
            FacilityConsole.Fill(new Rect(panel.x + 34, panel.y + 108, w - 68, 1), FacilityConsole.Line);

            float y = panel.y + 128;
            (string label, string value)[] rows =
            {
                ("剩余电量", $"{Mathf.CeilToInt(course.Energy)} / {DetachPodCourse.MaxEnergy:0}"),
                ("失误", course.Faults == 0 ? "全程无失误" : $"{course.Faults} 次"),
                ("贴边擦过", $"{course.NearMisses} 次（每次 +{DetachPodCourse.NearMissReward:0} 电量）"),
                ("撞碎裂纹", $"{course.CracksSmashed} / {course.Cracks.Length}    过载冲刺 {course.DashesUsed} 次"),
                ("开炮", $"{course.ShotsFired} 发    检查点 {course.CheckpointIndex} / {DetachPodCourse.Checkpoints.Length - 1}")
            };
            foreach (var row in rows)
            {
                GUI.Label(new Rect(panel.x + 36, y, 130, 28), row.label, smallStyle);
                GUI.Label(new Rect(panel.x + 172, y, w - 300, 30), row.value, resultStyle);
                y += 38;
            }
            // 评价徽章
            var badge = new Rect(panel.xMax - 176, panel.y + 132, 136, 136);
            FacilityConsole.Fill(badge, new Color(.05f, .10f, .14f, .95f));
            FacilityConsole.FrameCorners(badge, course.Grade == "S" ? MintColor : course.Grade == "A" ? GoldColor : FacilityConsole.Cyan, 20);
            Color gradeColor = course.Grade == "S" ? MintColor : course.Grade == "A" ? GoldColor : FacilityConsole.Cyan;
            GUI.Label(new Rect(badge.x, badge.y + 2, badge.width, 110), course.Grade, gradeStyle);
            GUI.Label(new Rect(badge.x, badge.yMax - 30, badge.width, 22), "综合评价", smallStyle);
            GUI.Label(new Rect(panel.xMax - 176, panel.y + 274, 136, 22),
                course.Grade == "S" ? "无失误 · 高余电" : course.Grade == "A" ? "稳健通关" : "成功脱出", smallStyle);
            FacilityConsole.Fill(new Rect(panel.x + 34, panel.y + h - 58, w - 68, 1), FacilityConsole.Line);
            string resultControls = Application.CanStreamedLevelBeLoaded(MutualSwitchRun.SceneName)
                ? "Enter 下一关（本地双人）     R 重玩     Esc 返回选关"
                : "R 重玩整关      Esc 返回选关";
            GUI.Label(new Rect(panel.x + 34, panel.y + h - 42, w - 68, 28), resultControls, boldStyle);
        }
    }
}
