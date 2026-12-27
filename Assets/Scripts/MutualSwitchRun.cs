using System;
using UnityEngine;
using UnityEngine.SceneManagement;
using static PolarityFacility.MutualSwitchCourse;

namespace PolarityFacility
{
    public sealed partial class MutualSwitchRun : MonoBehaviour
    {
        internal const string SceneName = "MutualSwitch";
        internal static bool MenuProofReturned { get; private set; }
        [SerializeField] private Shader surfaceShader;
        [SerializeField] private Shader berthPlateShader, berthSteelShader, berthFinishShader, berthCoreShader, berthSignalShader;

        private readonly MutualSwitchCourse course = new MutualSwitchCourse();
        private readonly bool[] flip = new bool[2], held = new bool[2], releaseCharge = new bool[2], releaseDrive = new bool[2];
        private readonly float[] drive = new float[2];
        private MutualSwitchArt art;
        private AudioSource sound, motor;
        private AudioSource receiverBed, receiverHarmonic;
        private AudioClip press, latch, retract, faultSound, unlock, restoration, servo;
        private AudioClip receiverLoop, harmonicLoop;
        private Font font;
        private GUIStyle title, small, bold, centered, detail;
        private Stage room;
        private bool muted, gentle, proving, hideHud;
        private int lastSignal;

        private void Awake()
        {
            font = LevelNavigation.FindChineseFont();
            Shader shader = surfaceShader != null ? surfaceShader : Shader.Find("Standard");
            bool legacy = Array.IndexOf(Environment.GetCommandLineArgs(), "-mutualLegacy") >= 0;
            art = new MutualSwitchArt(transform, shader, legacy, berthPlateShader, berthSteelShader,
                berthFinishShader, berthCoreShader, berthSignalShader);
            sound = gameObject.AddComponent<AudioSource>();
            motor = gameObject.AddComponent<AudioSource>();
            sound.mute = motor.mute = muted = LevelNavigation.Muted;
            gentle = LevelNavigation.Steady;
            motor.loop = true;
            motor.playOnAwake = false;
            press = CircuitClip("Pressure plate", .105f, 183, 85, .44f);
            latch = CircuitClip("Bridge latch", .19f, 298, 110, .54f);
            retract = CircuitClip("Retracting relay", .19f, 199, 63, .35f);
            faultSound = CircuitClip("Circuit fault", .24f, 172, 48, .48f);
            unlock = CircuitClip("Dual interlock", .51f, 143, 261, .54f);
            restoration = CircuitClip("Power restoration", .46f, 220, 327, .21f);
            servo = CircuitClip("Servo motor", .48f, 93, 93, .17f);
            motor.clip = servo;
            receiverLoop = ScoreLoop("Receiver machine bed", 55f, 82.5f, 110f);
            harmonicLoop = ScoreLoop("Restoration harmonics", 165f, 220f, 247.5f);
            receiverBed = CreateLoop(receiverLoop);
            receiverHarmonic = CreateLoop(harmonicLoop);
            LoadRoom();
        }

        private void Start()
        {
            string[] args = Environment.GetCommandLineArgs();
            if (Array.IndexOf(args, "-detachToMutual") >= 0 || Array.IndexOf(args, "-mutualMenuTest") >= 0)
            {
                if (course.Current != Stage.Exchange || course.Checkpoint != 0 || art.View == null || !LevelNavigation.MenuAvailable)
                {
                    Debug.LogError("FAIL Mutual Switch navigation: new room or menu is unavailable");
                    Application.Quit(1);
                    return;
                }
                Debug.Log("PASS Mutual Switch navigation: entered the first fixed-camera room in local co-op");
                MenuProofReturned = true;
                ReturnToMenu();
                return;
            }
            int proof = LevelNavigation.ChapterProof >= 0 ? LevelNavigation.ChapterProof : Array.IndexOf(args, "-mutualProof");
            int berthProof = Array.IndexOf(args, "-mutualBerthProof");
            if (berthProof >= 0)
            {
                int tape = Array.IndexOf(args, "-mutualTape");
                StartCoroutine(PlayBerthProof(args.Length > berthProof + 1 ? args[berthProof + 1] : "Logs/MutualV2/berth",
                    tape >= 0 && args.Length > tape + 1 ? args[tape + 1] : null));
                return;
            }
            int sample = Array.IndexOf(args, "-mutualG0");
            if (sample >= 0)
            {
                StartCoroutine(PlayG0(args.Length > sample + 1 ? args[sample + 1] : null));
                return;
            }
            if (proof >= 0)
                StartCoroutine(PlayProof(args.Length > proof + 1 ? args[proof + 1] : null));
        }

        private void LoadRoom()
        {
            room = course.Current;
            art.Load(course);
            ClearInputs();
            ResetFeedback();
        }

        private void Update()
        {
            if (proving) return;
            if ((Input.GetKeyDown(KeyCode.Escape) || course.Finished && LevelNavigation.Confirm) && LevelNavigation.MenuAvailable)
            {
                ReturnToMenu();
                return;
            }

            if (Input.GetKeyDown(KeyCode.M))
            {
                LevelNavigation.Muted = muted = !muted;
                sound.mute = motor.mute = muted;
            }
            if (Input.GetKeyDown(KeyCode.F3)) LevelNavigation.Steady = gentle = !gentle;
            if (Input.GetKeyDown(KeyCode.F4)) hideHud = !hideHud;
            if (Input.GetKeyDown(KeyCode.R))
            {
                Stage previous = course.Current;
                if (course.Committed && !course.Finished) return;
                course.Retry();
                if (course.Current != previous) LoadRoom();
                else ResetFeedback();
                ClearInputs();
                return;
            }
            if (LevelNavigation.Confirm && course.Committed && !course.Finished)
            {
                course.Skip();
                ClearInputs();
            }
            if (course.Committed || course.Failure != Fault.None) return;

            Read(0, KeyCode.A, KeyCode.D, KeyCode.Q, Input.GetKey(KeyCode.Space));
            Read(1, KeyCode.LeftArrow, KeyCode.RightArrow, KeyCode.RightShift,
                Input.GetKey(KeyCode.RightControl) || Input.GetKey(KeyCode.Keypad0));
        }

        private void Read(int lane, KeyCode left, KeyCode right, KeyCode polarity, bool charge)
        {
            bool leftHeld = Input.GetKey(left), rightHeld = Input.GetKey(right);
            if (!leftHeld && !rightHeld) releaseDrive[lane] = false;
            drive[lane] = releaseDrive[lane] ? 0 : (rightHeld ? 1 : 0) - (leftHeld ? 1 : 0);
            flip[lane] |= Input.GetKeyDown(polarity);
            if (!charge) releaseCharge[lane] = false;
            held[lane] = charge && !releaseCharge[lane];
        }

        private void ClearInputs()
        {
            Array.Clear(drive, 0, drive.Length);
            Array.Clear(flip, 0, flip.Length);
            Array.Clear(held, 0, held.Length);
            for (int lane = 0; lane < 2; lane++) releaseCharge[lane] = releaseDrive[lane] = true;
        }

        private void OnApplicationFocus(bool focused)
        {
            if (!focused) ClearInputs();
        }

        private void FixedUpdate()
        {
            if (proving) return;
            Advance(Time.fixedDeltaTime, new Command(drive[0], flip[0], held[0]), new Command(drive[1], flip[1], held[1]));
            flip[0] = flip[1] = false;
        }

        private void Advance(float dt, Command a, Command b)
        {
            Fault before = course.Failure;
            int reset = course.ResetSerial;
            course.Step(dt, a, b);
            if (course.Current != room) LoadRoom();
            if (reset != course.ResetSerial) ResetFeedback();
            if (before != course.Failure || course.Committed || reset != course.ResetSerial) ClearInputs();
            UpdateSound();
        }

        private void LateUpdate()
        {
            art.Draw(course, gentle);
            float open = room == Stage.Receiver && course.Committed && !muted
                ? Mathf.SmoothStep(0, 1, course.Sequence / RelightTime) : 0f;
            receiverBed.volume = .15f * open;
            receiverHarmonic.volume = (.025f + course.Sync * .031f) * open;
        }

        private void UpdateSound()
        {
            bool moving = false;
            foreach (Surface bridge in course.Layout.Bridges)
            {
                float travel = course.Travel[bridge.Lane];
                moving |= travel > 0 && travel < 1;
            }
            if (moving && course.Failure == Fault.None && !motor.isPlaying && !muted) motor.Play();
            if ((!moving || course.Failure != Fault.None || muted) && motor.isPlaying) motor.Stop();

            for (int i = 0; i < course.SignalCount; i++)
            {
                Signal signal = course.Signals[i];
                if (signal.Id <= lastSignal) continue;
                lastSignal = signal.Id;
                switch (signal.Kind)
                {
                    case SignalKind.PadDown: PlayCue(press, .48f); break;
                    case SignalKind.PadUp: PlayCue(retract, .31f); break;
                    case SignalKind.BridgeDocked: PlayCue(latch, .61f); break;
                    case SignalKind.ShoreReached: PlayCue(latch, .40f, 1.29f); break;
                    case SignalKind.Fault: PlayCue(faultSound, .58f); break;
                    case SignalKind.RoomCompleted: PlayCue(room >= Stage.Interlock ? unlock : latch, .75f); break;
                    case SignalKind.PowerBank: PlayCue(restoration, .48f + course.Sync * .07f, 1f + signal.Target * .13f); break;
                    case SignalKind.SyncAwarded: PlayCue(restoration, .3f, 1f + signal.Target * .10f); break;
                }
            }
        }

        private void PlayCue(AudioClip clip, float volume, float pitch = 1f)
        {
            if (muted) return;
            sound.pitch = pitch;
            sound.PlayOneShot(clip, volume);
        }

        private void ResetFeedback()
        {
            sound.Stop();
            motor.Stop();
            sound.pitch = 1;
        }

        private AudioSource CreateLoop(AudioClip clip)
        {
            var source = gameObject.AddComponent<AudioSource>();
            source.loop = true;
            source.clip = clip;
            source.volume = 0;
            source.Play();
            return source;
        }

        private static AudioClip ScoreLoop(string name, float low, float middle, float high)
        {
            const int rate = 22050;
            var data = new float[rate * 2];
            for (int i = 0; i < data.Length; i++)
            {
                float time = i * 2f * Mathf.PI / rate;
                float pulse = .75f - .25f * Mathf.Cos(time);
                data[i] = pulse * (Mathf.Sin(time * low) * .36f + Mathf.Sin(time * middle) * .29f +
                    Mathf.Sin(time * high) * .19f);
            }
            var clip = AudioClip.Create(name, data.Length, 1, rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip CircuitClip(string name, float length, float from, float to, float weight)
        {
            const int rate = 22050;
            float[] data = new float[Mathf.CeilToInt(rate * length)];
            float phase = 0;
            for (int i = 0; i < data.Length; i++)
            {
                float t = i / (float)(data.Length - 1);
                phase += Mathf.Lerp(from, to, t) * Mathf.PI * 2 / rate;
                float envelope = Mathf.Min(1, t * 28) * (1 - t) * (1 - t);
                data[i] = (Mathf.Sin(phase) + .21f * Mathf.Sin(phase * 2.03f) + .15f * Mathf.Sin(phase * 4.11f))
                    * envelope * weight;
            }
            var clip = AudioClip.Create(name, data.Length, 1, rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private string L(string zh, string en) => font != null ? zh : en;

        private void OnGUI()
        {
            if (hideHud && !course.Finished) return;
            if (title == null)
            {
                title = FacilityConsole.TextStyle(font, 25, FacilityConsole.Text, FontStyle.Bold);
                small = FacilityConsole.TextStyle(font, 14, FacilityConsole.Muted);
                bold = FacilityConsole.TextStyle(font, 19, FacilityConsole.Text, FontStyle.Bold);
                centered = FacilityConsole.TextStyle(font, 15, FacilityConsole.Text, FontStyle.Bold, TextAnchor.MiddleCenter);
                detail = FacilityConsole.TextStyle(font, 16, FacilityConsole.Text);
            }

            Matrix4x4 previous = GUI.matrix;
            float scale = Mathf.Min(Screen.width / 1120f, Screen.height / 630f);
            GUI.matrix = Matrix4x4.TRS(new Vector3((Screen.width - 1120 * scale) / 2, (Screen.height - 630 * scale) / 2, 0),
                Quaternion.identity, new Vector3(scale, scale, 1));
            FacilityConsole.Panel(new Rect(19, 19, 350, 64));
            GUI.Label(new Rect(35, 22, 312, 32), room switch
            {
                Stage.Exchange => L("4–1  第一次接应", "4–1  First relay"),
                Stage.Alternating => L("4–2  交替值守", "4–2  Alternating current"),
                Stage.Interlock => L("4–3  双端合闸", "4–3  Dual interlock"),
                _ => L("4–4  主接收台", "4–4  Main receiver")
            }, title);
            GUI.Label(new Rect(36, 52, 310, 22), L("互为开关 · 本地双人", "Mutual Switch · Local co-op"), small);
            FacilityConsole.Panel(new Rect(19, 562, 1082, 50));
            GUI.Label(new Rect(35, 567, 500, 21), L("A  A/D 移动 · Q 切极 · 空格蓄力", "A  A/D Move · Q Flip · Space Charge"), detail);
            GUI.Label(new Rect(35, 588, 500, 21), L("B  ←/→ 移动 · 右 Shift 切极 · 右 Ctrl / 小键盘 0 蓄力",
                "B  ←/→ Move · Right Shift Flip · Right Ctrl / Numpad 0 Charge"), detail);
            GUI.Label(new Rect(644, 567, 444, 21), L("R 重试   M 静音   F3 弱闪   F4 界面   Esc 选关",
                "R Retry   M Mute   F3 Steady   F4 HUD   Esc Menu"), detail);
            GUI.Label(new Rect(644, 587, 444, 20), L($"同步 {course.Sync}   ·   检查点 {course.Checkpoint}",
                $"Sync {course.Sync}   ·   Checkpoint {course.Checkpoint}") + (muted ? L("   ·   已静音", "   ·   Muted") : ""), small);

            if (!course.Committed && course.Failure == Fault.None)
            {
                var prompt = new Rect(567, 19, 534, 54);
                FacilityConsole.Panel(prompt, true);
                GUI.Label(prompt, NextAction(), centered);
            }

            if (course.Failure != Fault.None)
            {
                FacilityConsole.Panel(new Rect(376, 484, 368, 54));
                GUI.Label(new Rect(376, 485, 368, 51), course.Failure switch
                {
                    Fault.PowerLoss => L("线圈未托住球体 · 正在复位", "The field lost the sphere · Resetting"),
                    Fault.Laser => L("触及通电光束 · 正在复位", "Live beam contact · Resetting"),
                    Fault.WithdrawnBridge => L("收桥时尚未上岸 · 正在复位", "Bridge retracted before landing · Resetting"),
                    _ => L("失去地面支撑 · 正在复位", "Lost floor support · Resetting")
                }, centered);
            }
            else if (course.Finished)
            {
                FacilityConsole.Panel(new Rect(389, 238, 342, 133));
                GUI.Label(new Rect(410, 250, 307, 35), L("第一关完成 · 设施已复电", "Level 01 complete"), title);
                GUI.Label(new Rect(411, 288, 300, 22), L($"重试 {course.Attempts} 次   ·   同步 {course.Sync}",
                    $"Retries {course.Attempts}   ·   Sync {course.Sync}"), small);
                if (FacilityConsole.Action(new Rect(410, 318, 298, 40), L("返回选关", "Level selection"), "Enter", bold, centered, false)
                    && LevelNavigation.MenuAvailable && !proving)
                    ReturnToMenu();
            }
            else if (course.Committed && room >= Stage.Interlock)
            {
                FacilityConsole.Panel(new Rect(451, 504, 218, 34));
                GUI.Label(new Rect(451, 504, 218, 34), L("Enter 跳过演出", "Enter  Skip sequence"), centered);
            }

            GUI.matrix = previous;
        }

        private string NextAction()
        {
            Ball a = course.Balls[0], b = course.Balls[1];
            switch (room)
            {
                case Stage.Exchange:
                    if (course.Ready(0)) return L("A 已到出口 · B 可以离台", "A has reached the exit · B may leave the pad");
                    if (course.OnExchangeBank(0))
                        return L("A 已上岸 · B 可以离台，两球去出口", "A is ashore · B can leave; both go to the exit");
                    if (course.Switches[1].Powered)
                        return course.Travel[0] >= 1
                            ? L("B 保持踩住 · A 过上桥", "B hold the pad · A cross the upper bridge")
                            : L("上桥正在伸出 · A 等插销到位", "Upper bridge extending · A wait for the latch");
                    if (b.X > course.Layout.Lasers[1] + Radius)
                        return L("B 踩住远台 · 接 A 过桥", "B hold the far pad · Bring A across");
                    if (course.OnExchangeBank(1))
                        return L("B 已上岸 · A 可离台，B 跳过低光束", "B is ashore · A can leave; B jump the beam");
                    return course.Switches[0].Powered
                        ? (course.Travel[1] >= 1 ? L("A 保持踩住 · B 过下桥", "A hold the pad · B cross the lower bridge")
                            : L("下桥正在伸出 · B 等插销到位", "Lower bridge extending · B wait for the latch"))
                        : L("A 踩近台 · B 在下桥前等候", "A take the near pad · B wait at the lower bridge");
                case Stage.Alternating:
                    if (a.X >= 26 && a.FixedFloor)
                        return course.Ready(1) ? L("B 已到出口 · A 可以离台", "B reached the exit · A may leave the pad")
                            : L("A 踩远台 · 接 B 过下桥", "A hold the far pad · B cross the lower bridge");
                    if (a.X >= 18.25f && a.FixedFloor)
                        return course.Travel[0] >= 1 ? L("B 保持踩住 · A 过桥", "B hold the pad · A cross")
                            : L("A 已过光束 · B 再踩近台，等上桥到位", "A is past the beam · B press again and wait for the latch");
                    if (a.X >= 12.3f && a.FixedFloor)
                        return course.FieldPowered ? L("A 到白线 · B 离台断电", "A stop at the line · B step off to cut power")
                            : L("光束已熄灭 · A 通过后通知 B", "Beam is off · A pass and signal B");
                    if (!course.FieldPowered) return L("换 B 守台 · 给 A 的线圈供电", "B take the pad · Power A's field");
                    return a.Charge > 0 ? L("A 保持正电 · 蓄力进入电磁场", "A stay positive · Charge and enter the field")
                        : L("A 按 Q 切成正电，再蓄力进场", "A use Q to flip positive, then charge into the field");
                default:
                    if (course.Switches[0].Occupied && !course.Switches[1].Occupied)
                        return L("A 已就位 · 等 B", "A in place · Wait for B");
                    if (course.Switches[1].Occupied && !course.Switches[0].Occupied)
                        return L("B 已就位 · 等 A", "B in place · Wait for A");
                    return room == Stage.Interlock ? L("分别越过低光束 · 两人都踩住终端台", "Jump the low beams · Hold both terminal pads")
                        : L("两球分别进入接收位", "Bring each sphere onto its receiver");
            }
        }

        private void OnDestroy()
        {
            if (font != null) Destroy(font);
            foreach (AudioClip clip in new[] { press, latch, retract, faultSound, unlock, restoration, servo, receiverLoop, harmonicLoop })
                if (clip != null) Destroy(clip);
            art?.Dispose();
        }

        private static void ReturnToMenu() => SceneManager.LoadScene("LevelMenu");
    }
}
