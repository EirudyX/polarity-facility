using System;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace PolarityFacility
{
    public sealed partial class CollapseRun : MonoBehaviour
    {
        internal const string SceneName = "CollapseRun";
        private enum Phase { Lab, Tremor, Run }
        private readonly CollapseCourse course = new CollapseCourse();
        private readonly bool[] flipped = new bool[2];
        private readonly bool[] held = new bool[2];
        private readonly bool[] holdBlocked = new bool[2];
        private readonly bool[] reviveArmed = new bool[2];
        private readonly int[] reviveQueued = new int[2];
        private readonly int[] consumedDeath = new int[2], consumedReform = new int[2];
        private readonly float[] resetConsent = { -1, -1 };
        private readonly int[] drive = new int[2];
        private readonly int[] depthDrive = new int[2];
        private readonly int[,] guidePasses = new int[2, Guides.Length];
        private readonly bool[,] guidedThisAttempt = new bool[2, Guides.Length];
        private readonly int[] guide = { -1, -1 };
        private readonly float[] guideUntil = new float[2];
        private readonly int[] openNotes = { -1, -1 };
        private Phase phase;
        private int speaker;
        private float tremorAt, dialogueUntil;
        private const float TremorDuration = 2.6f;
        private string dialogue, dialogueEnglish;
        private bool labReply, labDoor, reducedShake, quiet;
        private Font font;
        private AudioSource voice;
        private AudioClip chirp;

        private static readonly (float X, string Sign, string Title, string English, string Body, string EnglishBody)[] LabStations =
        {
            (CollapseCourse.LabChargeX, "01  CHARGE", "电荷与吸附", "Charge and adhesion",
                "同号相斥，异号相吸。两球越近，静电力越明显，远处的作用逐渐减弱。试着切换电荷，观察它与另一颗球、上方轨道的相互作用。",
                "Matching charges repel. Opposite charges attract. Coulomb force grows as the spheres get closer and fades over distance. Flip charge and compare the other sphere with the overhead rail."),
            (CollapseCourse.LabImpulseX, "02  IMPULSE", "蓄力与排斥跳", "Charge and impulse",
                "按住蓄力键，松手时短暂切成与轨道同号，靠排斥弹开，随后恢复原电荷。按得越久，向外的冲量越大，蓄满后自动释放。",
                "Hold to charge. Release briefly changes the sphere to the rail's charge, pushing it away before its original charge returns. A longer hold produces more impulse and full charge releases automatically."),
            (CollapseCourse.LabFieldX, "03  FIELD", "电场与磁场", "Electric and magnetic fields",
                "青色箭头指电场方向。正电受力沿箭头，负电反向。紫色箭头表示磁场轴向。磁力取决于电荷和速度方向，只弯转轨迹。青色场可以托住指定电荷。",
                "Cyan arrows show the electric field. Positive charge follows it and negative charge feels the reverse. Violet arrows mark the magnetic axis. Magnetic force turns the path according to charge and velocity. The electric field can balance gravity."),
            (CollapseCourse.LabRelayX, "04  RELAY", "双球牵引与接力", "Pair attraction and relay",
                "让两球先靠近，前球蓄力可把后球拉近。释放后如果两球同号，排斥把前球向前推、后球向后推。距离、位置与松手时机决定借力效果。",
                "Bring the spheres close before the lead sphere charges. Charging draws the rear sphere closer. On release, matching charges push the lead sphere forward and the rear sphere backward. Spacing and timing decide the result.")
        };

        private static readonly (float Enter, float Leave, string Chinese, string English)[] Guides =
        {
            (6f, 14f, "切换电荷，吸住上平台", "Flip to the opposite charge and catch the upper rail"),
            (22f, 27f, "离开上平台前切极，吸向下方", "Flip near the end to catch the lower rail"),
            (39.5f, 50f, "蓄力后松开，跳到同侧平台", "Charge and release to jump to the next rail"),
            (57f, 62.5f, "在光束前起跳", "Jump before reaching the laser"),
            (65f, 71f, "活塞伸出时跳过，收回时滑过", "Jump over the piston or pass while it retracts"),
            (72.5f, 84f, "保持正电，弹入电磁场", "Keep a positive charge and jump into the field"),
            (94f, 99f, "切成负电，落向下方平台", "Flip negative to catch the lower rail"),
            (155f, 164f, "松手，向下弹过上轨光束", "Release to kick down past the ceiling beam"),
            (CollapseCourse.GapStart - 9, CollapseCourse.GapStart + 1, "前球靠近边缘时释放，后球靠近借力",
                "Close the gap. The lead sphere releases at the edge")
        };

        private void Awake()
        {
            font = LevelNavigation.FindChineseFont();
            voice = gameObject.AddComponent<AudioSource>();
            chirp = MakeChirp();
            CreateMechanismAudio();
            voice.mute=mechanismAudio.mute=quiet=LevelNavigation.Muted;
            reducedShake=LevelNavigation.Steady;
            CreatePresentation();
            EnterLab();
        }

        private void Start()
        {
            string[] args = Environment.GetCommandLineArgs();
            int proof = LevelNavigation.ChapterProof >= 0 ? LevelNavigation.ChapterProof : Array.IndexOf(args, "-collapseProof");
            if (proof >= 0) StartCoroutine(Proof(proof + 1 < args.Length ? args[proof + 1] : null));
        }

        private void EnterLab()
        {
            phase = Phase.Lab;
            labReply = labDoor = false;
            course.StartLab();
            openNotes[0] = openNotes[1] = -1;
            if (platforms != null) platforms.localRotation = Quaternion.identity;
            Array.Clear(guidePasses, 0, guidePasses.Length);
            ResetAttemptPresentation();
            Speak(0, "这里都没人了，灯还亮着！", "Nobody's here, but the lights are on!", 4);
        }

        private void BeginTremor()
        {
            phase = Phase.Tremor;
            openNotes[0] = openNotes[1] = -1;
            ClearInputs();
            tremorAt = Time.unscaledTime;
            mechanismAudio.PlayOneShot(actuatorSound, .61f);
            Speak(1, "等等，地板在抖！", "Wait, the floor is shaking!", 2);
        }

        private void BeginCourse()
        {
            phase = Phase.Run;
            platforms.localRotation = Quaternion.Euler(0, 0, -CollapseCourse.Tilt);
            course.StartRun(course.Balls[0].Position.x >= course.Balls[1].Position.x);
            ResetAttemptPresentation();
            Speak(0, "前面断开了。看上面那块平台！", "The floor is gone. Look at the upper rail!", 3);
        }

        private void Update()
        {
            if (proving) return;
            if (Input.GetKeyDown(KeyCode.F3)) LevelNavigation.Steady = reducedShake = !reducedShake;
            if (Input.GetKeyDown(KeyCode.M)) voice.mute = mechanismAudio.mute = LevelNavigation.Muted = quiet = !quiet;
            UpdateSoundscape();
            #if UNITY_EDITOR || DEVELOPMENT_BUILD
            if (Input.GetKeyDown(KeyCode.F8)) showContactRanges = !showContactRanges;
            if (Input.GetKeyDown(KeyCode.F9)) SetInspection(!inspectLuminance);
            #endif
            if (Input.GetKeyDown(KeyCode.Escape) && LevelNavigation.MenuAvailable)
            {
                SceneManager.LoadScene("LevelMenu");
                return;
            }
            if (LevelNavigation.Confirm && TryBoardDetachPod()) return;
            if (Input.GetKeyDown(KeyCode.R))
            {
                if (phase == Phase.Lab || course.Finished) { EnterLab(); return; }
                if (phase == Phase.Run) resetConsent[0] = Time.unscaledTime + 2.5f;
            }
            if (phase == Phase.Run && !course.Finished)
            {
                if (Input.GetKeyDown(KeyCode.P)) resetConsent[1] = Time.unscaledTime + 2.5f;
                if (resetConsent[0] >= Time.unscaledTime && resetConsent[1] >= Time.unscaledTime) { Retry(); return; }
            }
            if (phase == Phase.Tremor)
            {
                AdvanceTremor(Time.unscaledTime - tremorAt);
                return;
            }
            drive[0] = Axis(KeyCode.D, KeyCode.A);
            drive[1] = Axis(KeyCode.RightArrow, KeyCode.LeftArrow);
            depthDrive[0] = Axis(KeyCode.W, KeyCode.S);
            depthDrive[1] = Axis(KeyCode.UpArrow, KeyCode.DownArrow);
            flipped[0] |= Input.GetKeyDown(KeyCode.Q);
            flipped[1] |= Input.GetKeyDown(KeyCode.RightShift);
            ReadCharge(0, Input.GetKey(KeyCode.Space));
            ReadCharge(1, Input.GetKey(KeyCode.RightControl) || Input.GetKey(KeyCode.Keypad0));

            if (phase == Phase.Lab)
            {
                ReadLabStation(0, KeyCode.E);
                ReadLabStation(1, KeyCode.Slash);
                CheckLabProgress();
            }
            else UpdateGuides(Time.unscaledTime);
            if (phase == Phase.Run)
            {
                ReadRevive(0, KeyCode.E);
                ReadRevive(1, KeyCode.Slash);
            }
        }

        private void ReadRevive(int player, KeyCode key)
        {
            if (course.Balls[player].InPlay || course.WipeLeft > 0) return;
            if (!Input.GetKey(key)) reviveArmed[player] = true;
            if (reviveArmed[player] && Input.GetKeyDown(key))
                reviveQueued[player] = Mathf.Min(CollapseCourse.RequiredTaps, reviveQueued[player] + 1);
        }

        private void OnApplicationFocus(bool focused)
        {
            if (!focused) ClearInputs();
        }

        private bool TryBoardDetachPod()
        {
            if (!course.Finished || !Application.CanStreamedLevelBeLoaded(DetachPodRun.SceneName)) return false;
            DetachPodRun.EnterWithPairedControls = true;
            SceneManager.LoadScene(DetachPodRun.SceneName);
            return true;
        }

        private void CheckLabProgress()
        {
            float last = Mathf.Min(course.Balls[0].Position.x, course.Balls[1].Position.x);
            if (!labReply && last > LabStations[0].X - 4)
            {
                labReply = true;
                Speak(1, "试试切换电荷。那块板好像在拉我。", "Try flipping. That rail is pulling me in.", 4);
            }
            if (!labDoor && last > -8)
            {
                labDoor = true;
                Speak(0, "门后还有一条路。走吧！", "There's a passage behind the door. Let's go!", 3);
            }
            if (AtDoor(course.Balls[0]) && AtDoor(course.Balls[1])) BeginTremor();
        }

        private void AdvanceTremor(float elapsed)
        {
            float roll = Mathf.SmoothStep(0, 1, (elapsed - .35f) / 1.26f);
            platforms.localRotation = Quaternion.Euler(0, 0, -CollapseCourse.Tilt * roll);
            if (elapsed >= TremorDuration) BeginCourse();
        }

        private void ReadCharge(int player, bool pressed)
        {
            if (!pressed) holdBlocked[player] = false;
            held[player] = pressed && !holdBlocked[player];
        }

        private void ClearInputs()
        {
            Array.Clear(drive, 0, drive.Length);
            Array.Clear(depthDrive, 0, depthDrive.Length);
            Array.Clear(held, 0, held.Length);
            Array.Clear(flipped, 0, flipped.Length);
            Array.Clear(reviveArmed, 0, reviveArmed.Length);
            Array.Clear(reviveQueued, 0, reviveQueued.Length);
            holdBlocked[0] = holdBlocked[1] = true;
        }

        private static bool AtDoor(CollapseCourse.Ball ball) =>
            ball.Position.x > -1.8f &&
            Mathf.Abs(ball.Depth) < CollapseCourse.LabDoorOpening - CollapseCourse.Radius;

        private static int LabStationAt(CollapseCourse.Ball ball)
        {
            if (ball.Depth < 1.6f || ball.Depth > 5.8f) return -1;
            for (int i = 0; i < LabStations.Length; i++)
                if (Mathf.Abs(ball.Position.x - LabStations[i].X) < 4.4f) return i;
            return -1;
        }

        private void ReadLabStation(int index, KeyCode key)
        {
            int station = LabStationAt(course.Balls[index]);
            if (station != openNotes[index]) openNotes[index] = -1;
            if (station >= 0 && Input.GetKeyDown(key))
                openNotes[index] = openNotes[index] == station ? -1 : station;
        }

        private void FixedUpdate()
        {
            if (proving || phase == Phase.Tremor) return;
            float slow = (course.Balls[0].InPlay && guide[0] >= 0) || (course.Balls[1].InPlay && guide[1] >= 0) ? .48f : 1;
            int wipe = course.WipeSequence;
            course.Step(Time.fixedDeltaTime * slow, phase == Phase.Lab,
                new CollapseCourse.Input(drive[0], flipped[0], held[0], depthDrive[0], reviveQueued[0]),
                new CollapseCourse.Input(drive[1], flipped[1], held[1], depthDrive[1], reviveQueued[1]));
            reviveQueued[0] = reviveQueued[1] = 0;
            if (course.WipeSequence != wipe) ResetAttemptPresentation();
            ConsumeLifeFeedback();
            PlayMechanismEvents();
            flipped[0] = flipped[1] = false;
        }

        private void Retry()
        {
            course.ResetRun();
            ResetAttemptPresentation();
        }

        private void ResetAttemptPresentation()
        {
            ClearLifeFeedback();
            Array.Clear(guidedThisAttempt, 0, guidedThisAttempt.Length);
            Array.Clear(guideUntil, 0, guideUntil.Length);
            Array.Clear(burst, 0, burst.Length);
            Array.Clear(wasPulsing, 0, wasPulsing.Length);
            guide[0] = guide[1] = -1;
            ClearInputs();
            resetConsent[0] = resetConsent[1] = -1;
            Array.Clear(consumedDeath, 0, consumedDeath.Length);
            Array.Clear(consumedReform, 0, consumedReform.Length);
            snappedCameras = false;
            dialogueUntil = 0;
            voice.Stop();
            ClearMechanismAudio();
        }

        private void UpdateGuides(float now) =>
            UpdateGuides(course, now, guide, guideUntil, guidePasses, guidedThisAttempt);

        private static void UpdateGuides(CollapseCourse course, float now, int[] guide, float[] guideUntil,
            int[,] guidePasses, bool[,] guidedThisAttempt)
        {
            if (course.Fault != null || course.Finished) return;
            for (int player = 0; player < guide.Length; player++)
            {
                if (!course.Balls[player].InPlay) { guide[player] = -1; continue; }
                float x = course.Balls[player].Position.x;
                int active = guide[player];
                if (active >= 0 && now < guideUntil[player] && x < Guides[active].Leave) continue;
                guide[player] = -1;
                for (int i = 0; i < Guides.Length; i++)
                {
                    if (guidePasses[player, i] >= 2 || guidedThisAttempt[player, i] ||
                        x < Guides[i].Enter || x >= Guides[i].Leave) continue;
                    guidedThisAttempt[player, i] = true;
                    guidePasses[player, i]++;
                    guide[player] = i;
                    guideUntil[player] = now + (i == Guides.Length - 1 ? 5.3f : 3.8f);
                    break;
                }
            }
        }

        private static int Axis(KeyCode positive, KeyCode negative) =>
            (Input.GetKey(positive) ? 1 : 0) - (Input.GetKey(negative) ? 1 : 0);

        private void Speak(int who, string chinese, string english, float duration)
        {
            speaker = who;
            dialogue = chinese;
            dialogueEnglish = english;
            dialogueUntil = Time.unscaledTime + duration;
            voice.pitch = who == 0 ? 1.1f : .88f;
            voice.PlayOneShot(chirp, .25f);
        }

        private static AudioClip MakeChirp()
        {
            const int rate = 22050;
            var samples = new float[rate / 2];
            for (int i = 0; i < samples.Length; i++)
            {
                float time = i / (float)rate;
                float syllable = time % .115f;
                float envelope = Mathf.Sin(Mathf.PI * Mathf.Clamp01(syllable / .085f));
                float pitch = 510 + 80 * Mathf.Floor(time / .115f) + 800 * syllable;
                samples[i] = envelope * Mathf.Sin(2 * Mathf.PI * pitch * syllable) * .48f;
            }
            var clip = AudioClip.Create("Spheres / radio chirp", samples.Length, 1, rate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        private void OnDestroy()
        {
            if (font != null) Destroy(font);
            if (chirp != null) Destroy(chirp);
            DisposeMechanismAudio();
            DisposePresentation();
        }
    }
}
