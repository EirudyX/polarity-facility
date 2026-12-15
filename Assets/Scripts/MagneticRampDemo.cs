using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace PolarityFacility
{
    public sealed class MagneticRampDemo : MonoBehaviour
    {
        public const float TrackStart = -4.5f, TrackHalfWidth = 2.25f;
        public const float TransitionEnd = 1f, Grade = .335f, RampLip = 5.65f;
        public const float SwitchStart = 2.85f, SwitchEnd = 3.75f, Meter = 4.65f;
        public const float ReceiverStart = 8.80f, ReceiverEnd = 13.15f, ReceiverHeight = .48f;
        public static readonly Vector3 Spawn = new Vector3(-3.1f, MagnetRules.Radius + .015f, 0);
        public static readonly Vector3 Anchor = new Vector3(2.05f, -.32f, 0);

        [SerializeField] private Rigidbody runner;
        [SerializeField] private Transform anchor;
        [SerializeField] private Collider track, receiver;
        [SerializeField] private Renderer shell, meterLamp, receiverLamp;
        [SerializeField] private Renderer[] switchLamps;
        [SerializeField] private Material north, south, idle, live;
        [SerializeField] private LineRenderer field;
        [SerializeField] private TrailRenderer trail;
        [SerializeField, Min(0)] private float attraction = 40, repulsion = 141;
        [SerializeField, Min(.1f)] private float fieldSoftening = 2;
        [SerializeField, Min(0)] private float groundDrive = 11, airDrive = 1.45f;
        [SerializeField, Min(.1f)] private float driveSpeed = 4.4f;

        private enum Stage { Ready, Running, Fell, Complete }

        private static readonly Color Cyan = new Color32(109, 220, 255, 235);
        private static readonly Color Red = new Color32(255, 107, 113, 204);
        private static readonly Color Gold = new Color32(255, 174, 76, 207);

        private Stage stage;
        private Vector3 drive, previousPosition, previousVelocity, landingPoint;
        private bool repelling, pendingFlip, proof, hasFlipped;
        private float flipSpeed, meterSpeed, launchSpeed, maxX;
        private Font font;
        private FacilityHud hud;
        private readonly FacilityCompletionMenu completionMenu = new FacilityCompletionMenu();

        public static float SurfaceHeight(float x)
        {
            float slopeX = Mathf.Max(x, 0);
            float transition = Mathf.Min(slopeX, TransitionEnd);
            return Grade * (transition * transition / (2 * TransitionEnd) + slopeX - transition);
        }

        private bool AtSwitchBand => runner.position.x >= SwitchStart && runner.position.x <= SwitchEnd &&
            Mathf.Abs(runner.position.z) < TrackHalfWidth &&
            Mathf.Abs(runner.position.y - SurfaceHeight(runner.position.x) - MagnetRules.Radius) < .24f;

        private void Awake()
        {
            font = LevelNavigation.FindChineseFont();
            ResetRun(Stage.Ready);
        }

        private void Start()
        {
            string[] args = Environment.GetCommandLineArgs();
            int option = Array.IndexOf(args, "-facilityProof");
            if (option < 0 || option + 1 >= args.Length) return;
            proof = true;
            string prefix = args[option + 1];
            if (LevelNavigation.DemoTourProof)
            {
                string scene = SceneManager.GetActiveScene().name;
                Debug.Log("DEMO ENTER " + scene);
                prefix += "-" + scene;
            }
            StartCoroutine(Prove(prefix));
        }

        private void OnDestroy()
        {
            if (font != null) Destroy(font);
        }

        private void ResetRun(Stage next)
        {
            completionMenu.Reset();
            stage = next;
            runner.isKinematic = false;
            runner.position = Spawn;
            runner.rotation = Quaternion.identity;
            runner.linearVelocity = runner.angularVelocity = Vector3.zero;
            runner.collisionDetectionMode = next == Stage.Ready
                ? CollisionDetectionMode.ContinuousSpeculative : CollisionDetectionMode.ContinuousDynamic;
            runner.isKinematic = next == Stage.Ready;
            previousPosition = Spawn;
            previousVelocity = landingPoint = drive = Vector3.zero;
            repelling = pendingFlip = hasFlipped = false;
            flipSpeed = meterSpeed = launchSpeed = 0;
            maxX = Spawn.x;
            shell.sharedMaterial = north;
            trail.Clear();
            trail.emitting = false;
        }

        private void Update()
        {
            if (proof) return;
            if (Input.GetKeyDown(KeyCode.Escape) && LevelNavigation.MenuAvailable)
            {
                LevelNavigation.ReturnToDemoList();
                return;
            }
            if (Input.GetKeyDown(KeyCode.R))
            {
                ResetRun(stage == Stage.Ready ? Stage.Ready : Stage.Running);
                return;
            }
            if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter))
            {
                if (stage == Stage.Ready || stage == Stage.Fell) ResetRun(Stage.Running);
                else if (stage == Stage.Complete && LevelNavigation.MenuAvailable) LevelNavigation.ReturnToDemoList();
            }
            if (stage != Stage.Running) return;
            int x = Pressed(KeyCode.D, KeyCode.RightArrow) - Pressed(KeyCode.A, KeyCode.LeftArrow);
            int z = Pressed(KeyCode.W, KeyCode.UpArrow) - Pressed(KeyCode.S, KeyCode.DownArrow);
            drive = Vector3.ClampMagnitude(new Vector3(x, 0, z), 1);
            if (Input.GetKeyDown(KeyCode.Q) || Input.GetKeyDown(KeyCode.Space)) pendingFlip = !pendingFlip;
        }

        private static int Pressed(KeyCode main, KeyCode alternate) =>
            Input.GetKey(main) || Input.GetKey(alternate) ? 1 : 0;

        private void FixedUpdate()
        {
            if (stage != Stage.Running) return;
            Vector3 position = runner.position;
            Vector3 velocity = runner.linearVelocity;
            if (pendingFlip)
            {
                pendingFlip = false;
                hasFlipped = true;
                flipSpeed = velocity.magnitude;
                repelling = !repelling;
                shell.sharedMaterial = repelling ? south : north;
            }

            maxX = Mathf.Max(maxX, position.x);
            if (Mathf.Abs(position.z) <= TrackHalfWidth && position.y >= SurfaceHeight(position.x))
            {
                if (meterSpeed == 0) meterSpeed = CrossingSpeed(Meter, position, velocity);
                if (launchSpeed == 0) launchSpeed = CrossingSpeed(RampLip, position, velocity);
            }
            previousPosition = position;
            previousVelocity = velocity;
            if (position.y < -3.7f)
            {
                stage = Stage.Fell;
                return;
            }

            var down = new Ray(position, Vector3.down);
            const float contactDistance = MagnetRules.Radius + .085f;
            bool onReceiver = receiver.Raycast(down, out var hit, contactDistance);
            if (onReceiver && Mathf.Abs(velocity.y) < .65f)
            {
                landingPoint = hit.point;
                stage = Stage.Complete;
                return;
            }
            bool onTrack = track.Raycast(down, out _, contactDistance);
            Vector3 separation = position - anchor.position;
            float strength = (repelling ? repulsion : -attraction) /
                (separation.sqrMagnitude + fieldSoftening * fieldSoftening);
            runner.AddForce(separation.normalized * strength, ForceMode.Acceleration);

            // Drive fades as the ball reaches rolling pace in the input direction. The field can carry it faster.
            float effort = Mathf.Clamp01(1 - Vector3.Dot(velocity, drive) / driveSpeed);
            runner.AddForce(drive * ((onTrack || onReceiver ? groundDrive : airDrive) * effort), ForceMode.Acceleration);
        }

        private float CrossingSpeed(float line, Vector3 position, Vector3 velocity)
        {
            if (previousPosition.x >= line || position.x < line) return 0;
            float fraction = Mathf.InverseLerp(previousPosition.x, position.x, line);
            return Vector3.Lerp(previousVelocity, velocity, fraction).magnitude;
        }

        private void LateUpdate()
        {
            bool band = AtSwitchBand;
            foreach (Renderer lamp in switchLamps) lamp.sharedMaterial = band ? live : idle;
            meterLamp.sharedMaterial = meterSpeed > 0 ? live : idle;
            receiverLamp.sharedMaterial = stage == Stage.Complete ? live : idle;
            field.enabled = stage == Stage.Ready || stage == Stage.Running;
            Vector3 a = runner.transform.position + Vector3.back * .12f;
            Vector3 b = anchor.position + Vector3.back * .12f;
            field.SetPosition(0, b);
            field.SetPosition(1, Vector3.Lerp(b, a, .33f) + Vector3.back * .14f);
            field.SetPosition(2, Vector3.Lerp(b, a, .67f) + Vector3.back * .14f);
            field.SetPosition(3, a);
            field.startColor = Cyan;
            field.endColor = repelling ? Gold : Red;
            field.widthMultiplier = repelling ? .048f : .027f;
            trail.emitting = stage == Stage.Running && runner.linearVelocity.sqrMagnitude > 9;
            trail.startColor = repelling ? Cyan : Red;
            Color fade = trail.startColor;
            fade.a = 0;
            trail.endColor = fade;
        }

        private void OnGUI()
        {
            if (stage == Stage.Complete && LevelNavigation.MenuAvailable)
            {
                var action = completionMenu.Draw(font, Local(
                    $"测速线 {meterSpeed:F2} m/s   ·   离坡 {launchSpeed:F2} m/s",
                    $"Meter {meterSpeed:F2} m/s   ·   Lip {launchSpeed:F2} m/s"));
                if (!proof && action == FacilityCompletionMenu.Action.Return) LevelNavigation.ReturnToDemoList();
                if (!proof && action == FacilityCompletionMenu.Action.Retry) ResetRun(Stage.Running);
                return;
            }
            if (Event.current.type != EventType.Repaint) return;
            hud ??= new FacilityHud(font);
            Matrix4x4 previous = LevelNavigation.BeginScaledGUI();
            hud.Header(new Rect(34, 28, 267, 73), "07", Local("磁力爬坡弹射", "Magnetic ramp"),
                repelling ? FacilityConsole.Amber : FacilityConsole.Cyan);
            FacilityConsole.Panel(new Rect(319, 28, 767, 73));
            FacilityConsole.Trace(334, 30, 52, FacilityConsole.Cyan);
            for (int i = 0; i < 3; i++)
                FacilityConsole.Fill(new Rect(513 + i * 185, 44, 1, 41), FacilityConsole.Line);
            hud.Metric(new Rect(336, 38, 170, 52), Local("A 与 B", "A and B"),
                repelling ? Local("同极排斥", "Repulsion") : Local("异极吸引", "Attraction"));
            hud.Metric(new Rect(529, 38, 160, 52), Local("切极前", "Before flip"), hasFlipped ? Speed(flipSpeed) : "—");
            hud.Metric(new Rect(714, 38, 160, 52), Local("测速线", "At meter"), Speed(meterSpeed));
            hud.Metric(new Rect(899, 38, 169, 52), Local("坡缘", "At lip"), Speed(launchSpeed));

            bool enter = stage == Stage.Ready || stage == Stage.Fell;
            Color tone = stage == Stage.Fell ? FacilityConsole.Red
                : AtSwitchBand || repelling ? FacilityConsole.Cyan : FacilityConsole.Amber;
            hud.Status(new Rect(34, 540, 725, 63), Prompt(), enter
                ? Local("Enter 开始 / 重试   ·   Esc 返回", "Enter Start / Retry   ·   Esc Back")
                : Local("WASD / 方向键 移动   ·   Q / 空格 切换 A 极性   ·   R 重开   ·   Esc 返回",
                    "WASD / Arrows Move   ·   Q / Space Flip A   ·   R Retry   ·   Esc Back"),
                tone, enter ? "Enter" : null);
            GUI.matrix = previous;
        }

        private string Prompt()
        {
            if (stage == Stage.Ready) return Local("借坡下 B 球的磁力，让 A 球飞上对岸。", "Use B's magnetic field to launch A across the gap.");
            if (stage == Stage.Fell) return Local("A 球落空。试试进入坡面灯带时切极。", "A missed. Try flipping at the illuminated band.");
            if (stage == Stage.Complete) return Local("A 已落台 · 接收台启动", "A received. Receiver online.");
            if (launchSpeed > 0) return Local("A 球已离坡 · 对岸接收台待启动", "A left the ramp. Reach the receiver.");
            if (AtSwitchBand && !repelling) return Local("A 已越过坡下磁源 · 按 Q 切极加速", "A is past B. Press Q to accelerate uphill.");
            Vector3 separation = runner.position - anchor.position;
            if (repelling && separation.x + Grade * separation.y < 0)
                return Local("排斥力正把 A 推回 · 可再次切回吸引", "Repulsion pushes A back. Flip again to attract.");
            if (repelling) return Local("同极排斥 · 控制 A 球对准对岸", "Repulsion active. Aim A toward the receiver.");
            return Local("按 D / → 助跑上坡，坡面灯带提示切极时机。", "Roll right up the ramp. The lights cue the flip.");
        }

        private string Local(string chinese, string english) => font != null ? chinese : english;
        private static string Speed(float value) => value > 0 ? $"{value:F2} m/s" : "—";

        private IEnumerator Prove(string prefix)
        {
            const float timedFlipX = 3.18f;
            yield return LevelNavigation.CaptureFrame(prefix + "-preview.png");
            ResetRun(Stage.Running);
            drive = Vector3.forward;
            yield return WaitFor(() => runner.position.z > .65f, 2);
            if (runner.position.z <= .65f || runner.constraints != RigidbodyConstraints.None)
            {
                Fail("A must be free to move sideways");
                yield break;
            }
            drive = Vector3.back;
            yield return WaitFor(() => runner.position.z < .25f, 2);
            if (runner.position.z >= .25f)
            {
                Fail("A must be able to reverse lateral travel");
                yield break;
            }
            drive = Vector3.left;
            yield return WaitFor(() => runner.position.x < Spawn.x - .35f, 3);
            if (runner.position.x >= Spawn.x - .35f)
            {
                Fail("A must be able to roll backwards past the starting point");
                yield break;
            }
            Debug.Log("PASS ramp freedom: sideways and backwards travel under player drive");

            ResetRun(Stage.Running);
            if (runner.position != Spawn || repelling || meterSpeed != 0 || runner.linearVelocity != Vector3.zero)
            {
                Fail("retry must restore spawn, poles and measurements");
                yield break;
            }
            drive = Vector3.right;
            yield return WaitFor(() => stage != Stage.Running, 9);
            if (stage != Stage.Fell || launchSpeed <= 0 || meterSpeed <= 0)
            {
                Fail("holding forward without flipping must reach the meter and miss the far deck");
                yield break;
            }
            float baseline = meterSpeed;
            Debug.Log($"PASS ramp attraction only: {baseline:F2} m/s at meter, {launchSpeed:F2} m/s at lip, falls at x={runner.position.x:F2}");

            ResetRun(Stage.Running);
            drive = Vector3.right;
            yield return WaitFor(() => runner.position.x >= -1.0f, 4);
            pendingFlip = true;
            yield return WaitFor(() => (repelling && runner.linearVelocity.x < -.25f) || stage != Stage.Running, 5);
            if (!repelling || runner.linearVelocity.x >= -.25f || maxX >= SwitchStart || meterSpeed > 0)
            {
                Fail("an early flip must send A back before the switch band");
                yield break;
            }
            Debug.Log($"PASS ramp early flip: {flipSpeed:F2} m/s before flip, turns back at x={maxX:F2}");

            ResetRun(Stage.Running);
            drive = Vector3.right;
            yield return WaitFor(() => AtSwitchBand && runner.position.x >= timedFlipX, 5);
            if (!AtSwitchBand)
            {
                Fail("A must roll into the switch band");
                yield break;
            }
            pendingFlip = true;
            yield return WaitFor(() => runner.position.x > RampLip + 1.55f || stage != Stage.Running, 4);
            yield return LevelNavigation.CaptureFrame(prefix + "-flight.png");
            yield return WaitFor(() => stage != Stage.Running, 5);
            if (stage != Stage.Complete || meterSpeed < baseline * 1.8f || launchSpeed <= meterSpeed || flipSpeed <= 0)
            {
                Fail($"the band flip must gain speed uphill, beat the {baseline:F2} m/s control and land");
                yield break;
            }
            Debug.Log($"PASS ramp timed flip: {flipSpeed:F2} m/s before flip, {meterSpeed:F2} m/s at meter ({meterSpeed / baseline:F2}x), " +
                $"{launchSpeed:F2} m/s at lip, lands at {landingPoint}");
            yield return LevelNavigation.CaptureFrame(prefix + "-complete.png");

            ResetRun(Stage.Running);
            drive = Vector3.right;
            yield return WaitFor(() => AtSwitchBand && runner.position.x >= timedFlipX, 5);
            if (!AtSwitchBand)
            {
                Fail("A must reach the band in the magnet-only launch control");
                yield break;
            }
            drive = Vector3.zero;
            pendingFlip = true;
            yield return WaitFor(() => stage != Stage.Running, 5);
            if (stage != Stage.Complete || launchSpeed <= flipSpeed)
            {
                Fail("repulsion alone after switching must accelerate A and carry it to the receiver");
                yield break;
            }
            Debug.Log($"PASS ramp without drive after flip: {flipSpeed:F2} to {launchSpeed:F2} m/s, lands at {landingPoint}");
            if (LevelNavigation.DemoTourProof)
            {
                Debug.Log("PASS demo completion " + SceneManager.GetActiveScene().name);
                LevelNavigation.ReturnToDemoList();
            }
            else Application.Quit(0);
        }

        private static IEnumerator WaitFor(Func<bool> condition, float seconds)
        {
            float until = Time.fixedTime + seconds;
            while (!condition() && Time.fixedTime < until) yield return new WaitForFixedUpdate();
        }

        private void Fail(string reason)
        {
            Debug.LogError($"FAIL magnetic ramp: {reason}; {stage}, position={runner.position}, velocity={runner.linearVelocity}, " +
                $"flip={flipSpeed:F2}, meter={meterSpeed:F2}, lip={launchSpeed:F2}, furthest x={maxX:F2}");
            Application.Quit(1);
        }
    }
}
