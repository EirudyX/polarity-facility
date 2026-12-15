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
        private readonly int[] drive = new int[2];
        private readonly int[] depthDrive = new int[2];
        private readonly int[] guidePasses = new int[Guides.Length];
        private readonly bool[] guidedThisAttempt = new bool[Guides.Length];
        private readonly int[] openNotes = { -1, -1 };
        private Phase phase;
        private int guide = -1, speaker;
        private float tremorAt, guideUntil, dialogueUntil;
        private string dialogue, dialogueEnglish;
        private bool labReply, labDoor;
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
            (110f, 120f, "前球靠近边缘时释放，后球靠近借力", "Close the gap. The lead sphere releases at the edge")
        };

        private void Awake()
        {
            font = LevelNavigation.FindChineseFont();
            voice = gameObject.AddComponent<AudioSource>();
            chirp = MakeChirp();
            CreatePresentation();
            EnterLab();
        }

        private void Start()
        {
            string[] args = Environment.GetCommandLineArgs();
            int proof = Array.IndexOf(args, "-collapseProof");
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
            Array.Clear(guidedThisAttempt, 0, guidedThisAttempt.Length);
            guide = -1;
            Speak(0, "这里都没人了，灯还亮着！", "Nobody's here, but the lights are on!", 4);
        }

        private void BeginTremor()
        {
            phase = Phase.Tremor;
            openNotes[0] = openNotes[1] = -1;
            tremorAt = Time.unscaledTime;
            Speak(1, "等等，地板在抖！", "Wait, the floor is shaking!", 2);
        }

        private void BeginCourse()
        {
            phase = Phase.Run;
            platforms.localRotation = Quaternion.Euler(0, 0, -CollapseCourse.Tilt);
            course.StartRun();
            Speak(0, "前面断开了。看上面那块平台！", "The floor is gone. Look at the upper rail!", 3);
        }

        private void Update()
        {
            if (proving) return;
            if (Input.GetKeyDown(KeyCode.Escape) && LevelNavigation.MenuAvailable)
            {
                SceneManager.LoadScene("LevelMenu");
                return;
            }
            if (Input.GetKeyDown(KeyCode.R))
            {
                if (phase == Phase.Lab || course.Finished) EnterLab();
                else if (phase == Phase.Run) Retry();
            }
            drive[0] = Axis(KeyCode.D, KeyCode.A);
            drive[1] = Axis(KeyCode.RightArrow, KeyCode.LeftArrow);
            depthDrive[0] = Axis(KeyCode.W, KeyCode.S);
            depthDrive[1] = Axis(KeyCode.UpArrow, KeyCode.DownArrow);
            flipped[0] |= Input.GetKeyDown(KeyCode.Q);
            flipped[1] |= Input.GetKeyDown(KeyCode.RightShift);
            held[0] = Input.GetKey(KeyCode.Space);
            held[1] = Input.GetKey(KeyCode.RightControl) || Input.GetKey(KeyCode.Keypad0);

            float last = Mathf.Min(course.Balls[0].Position.x, course.Balls[1].Position.x);
            if (phase == Phase.Lab)
            {
                ReadLabStation(0, KeyCode.E);
                ReadLabStation(1, KeyCode.Slash);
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
            else if (phase == Phase.Tremor)
            {
                float t = Mathf.Clamp01((Time.unscaledTime - tremorAt) / 2.6f);
                platforms.localRotation = Quaternion.Euler(0, 0, -CollapseCourse.Tilt * Mathf.SmoothStep(0, 1, t));
                if (t >= 1) BeginCourse();
            }
            else UpdateGuide();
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
            float slow = guide >= 0 ? .48f : 1;
            course.Step(Time.fixedDeltaTime * slow, phase == Phase.Lab,
                new CollapseCourse.Input(drive[0], flipped[0], held[0], depthDrive[0]),
                new CollapseCourse.Input(drive[1], flipped[1], held[1], depthDrive[1]));
            flipped[0] = flipped[1] = false;
        }

        private void Retry()
        {
            course.ResetRun();
            Array.Clear(guidedThisAttempt, 0, guidedThisAttempt.Length);
            guide = -1;
            dialogueUntil = 0;
        }

        private void UpdateGuide()
        {
            float lead = Mathf.Max(course.Balls[0].Position.x, course.Balls[1].Position.x);
            float last = Mathf.Min(course.Balls[0].Position.x, course.Balls[1].Position.x);
            if (guide >= 0)
            {
                if (Time.unscaledTime >= guideUntil || last > Guides[guide].Leave) guide = -1;
                return;
            }
            if (course.Fault != null || course.Finished) return;
            for (int i = 0; i < Guides.Length; i++)
            {
                if (guidePasses[i] >= 2 || guidedThisAttempt[i] ||
                    lead < Guides[i].Enter || last >= Guides[i].Leave) continue;
                guidedThisAttempt[i] = true;
                guidePasses[i]++;
                guide = i;
                guideUntil = Time.unscaledTime + (i == Guides.Length - 1 ? 5.3f : 3.8f);
                break;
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
            DisposePresentation();
        }
    }
}
