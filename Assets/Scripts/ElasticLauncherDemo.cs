using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace PolarityFacility
{
    public sealed class ElasticLauncherDemo : MonoBehaviour
    {
        public const float IntakeStart = -3.25f, IntakeEnd = -.70f;
        public const float ReceiverStart = 2.90f, ReceiverEnd = 6.55f, ReceiverHeight = .78f;
        public const float Stroke = .64f, SpringLength = 1.03f, PlateHalfWidth = .39f;
        public static readonly Vector3 Seat = new Vector3(.45f, .54f, 0);
        public static readonly Vector3 LaunchAxis = new Vector3(.76f, .65f, 0).normalized;
        private static readonly Vector3 DownPlate = new Vector3(LaunchAxis.y, -LaunchAxis.x, 0);
        public static readonly Vector3 PlateEntry = Seat - DownPlate * PlateHalfWidth - LaunchAxis * MagnetRules.Radius;
        public static readonly Vector3 Spawn = new Vector3(-2.45f, PlateEntry.y + MagnetRules.Radius, 0);

        private const float RollSpeed = 1.95f;
        private const float ChargeSpeed = .62f, ChargedStroke = .54f;
        private const float Stiffness = 208f, Damping = 2.5f;

        [SerializeField] private Rigidbody runner;
        [SerializeField] private Transform carriage, springPack;
        [SerializeField] private Collider receiverDeck;
        [SerializeField] private Renderer launcherLamp, receiverLamp;
        [SerializeField] private Renderer[] chargeLamps;
        [SerializeField] private Material idle, live;
        [SerializeField] private TrailRenderer trail;

        private enum Stage { Ready, Approach, Docked, Charging, Rebounding, Airborne, Missed, Complete }

        private Stage stage;
        private Vector3 carriageRest;
        private float approachX, compression, peakCompression, springSpeed, launchSpeed;
        private bool rolling, charging, pendingRoll, proof;
        private Font font;
        private FacilityHud hud;
        private readonly FacilityCompletionMenu completionMenu = new FacilityCompletionMenu();

        private void Awake()
        {
            carriageRest = carriage.position;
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
            StopBall();
            runner.position = Spawn;
            runner.rotation = Quaternion.identity;
            stage = next;
            approachX = Spawn.x;
            compression = peakCompression = springSpeed = launchSpeed = 0;
            rolling = charging = pendingRoll = false;
            trail.Clear();
            UpdateDevice();
        }

        private void StopBall()
        {
            if (runner.isKinematic) return;
            runner.linearVelocity = runner.angularVelocity = Vector3.zero;
            runner.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
            runner.isKinematic = true;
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
                ResetRun(stage == Stage.Ready ? Stage.Ready : Stage.Approach);
                return;
            }
            if (Input.GetKeyDown(KeyCode.Return))
            {
                if (stage == Stage.Ready || stage == Stage.Missed) ResetRun(Stage.Approach);
                else if (stage == Stage.Complete && LevelNavigation.MenuAvailable)
                    LevelNavigation.ReturnToDemoList();
            }
            rolling = Input.GetKey(KeyCode.RightArrow) || Input.GetKey(KeyCode.D);
            charging = Input.GetKey(KeyCode.Space);
            if (stage == Stage.Docked)
                pendingRoll |= Input.GetKeyDown(KeyCode.RightArrow) || Input.GetKeyDown(KeyCode.D);
        }

        private void FixedUpdate()
        {
            float step = Time.fixedDeltaTime;
            switch (stage)
            {
                case Stage.Approach:
                    if (rolling) RollIntoSeat(step);
                    break;
                case Stage.Docked:
                    if (charging)
                    {
                        pendingRoll = false;
                        stage = Stage.Charging;
                        Compress(step);
                    }
                    else if (pendingRoll)
                        Depart(Vector3.right * RollSpeed, true);
                    break;
                case Stage.Charging:
                    if (charging) Compress(step);
                    else stage = Stage.Rebounding;
                    break;
                case Stage.Rebounding:
                    Rebound(step);
                    break;
                case Stage.Airborne:
                    CheckLanding();
                    break;
            }
        }

        private void RollIntoSeat(float step)
        {
            float previousX = approachX;
            approachX = Mathf.MoveTowards(approachX, Seat.x, RollSpeed * step);
            Vector3 position = new Vector3(approachX, ApproachHeight(approachX), 0);
            Vector3 previous = new Vector3(previousX, ApproachHeight(previousX), 0);
            runner.MovePosition(position);
            float degrees = -Vector3.Distance(position, previous) / MagnetRules.Radius * Mathf.Rad2Deg;
            runner.MoveRotation(Quaternion.AngleAxis(degrees, Vector3.forward) * runner.rotation);
            if (approachX >= Seat.x) stage = Stage.Docked;
        }

        private static float ApproachHeight(float x)
        {
            float offset = x - PlateEntry.x;
            if (offset <= 0) return Spawn.y;
            // Roll over the upper edge before following the angled plate into the seat.
            float radius = MagnetRules.Radius;
            if (offset < radius * LaunchAxis.x)
                return PlateEntry.y + Mathf.Sqrt(radius * radius - offset * offset);
            return Seat.y + (Seat.x - x) * LaunchAxis.x / LaunchAxis.y;
        }

        private void Compress(float step)
        {
            compression = Mathf.Min(Stroke, compression + ChargeSpeed * step);
            peakCompression = compression;
            runner.MovePosition(Seat - LaunchAxis * compression);
        }

        private void Rebound(float step)
        {
            // The loaded carriage is counterbalanced. Only spring force and axial damping drive its return.
            springSpeed += (Stiffness * compression - Damping * springSpeed) * step;
            compression = Mathf.Max(0, compression - springSpeed * step);
            if (compression <= 0) Depart(LaunchAxis * springSpeed, false);
            else runner.MovePosition(Seat - LaunchAxis * compression);
        }

        private void Depart(Vector3 velocity, bool ordinaryRoll)
        {
            pendingRoll = false;
            runner.position = Seat;
            runner.isKinematic = false;
            runner.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            runner.linearVelocity = velocity;
            runner.angularVelocity = ordinaryRoll ? Vector3.back * (RollSpeed / MagnetRules.Radius) : Vector3.zero;
            launchSpeed = velocity.magnitude;
            stage = Stage.Airborne;
        }

        private void CheckLanding()
        {
            if (runner.position.y < -1.50f)
            {
                StopBall();
                stage = Stage.Missed;
            }
            else if (runner.position.x >= ReceiverStart && Mathf.Abs(runner.linearVelocity.y) < .65f &&
                receiverDeck.Raycast(new Ray(runner.position, Vector3.down), out _, MagnetRules.Radius + .07f))
            {
                StopBall();
                stage = Stage.Complete;
            }
        }

        private void LateUpdate() => UpdateDevice();

        private void UpdateDevice()
        {
            // Follow the rendered ball while it is seated so interpolation cannot separate it from the pad.
            float visibleCompression = stage == Stage.Charging || stage == Stage.Rebounding
                ? Mathf.Clamp(Vector3.Dot(Seat - runner.transform.position, LaunchAxis), 0, Stroke) : 0;
            carriage.position = carriageRest - LaunchAxis * visibleCompression;
            springPack.localScale = new Vector3(1, 1 - visibleCompression / SpringLength, 1);
            for (int i = 0; i < chargeLamps.Length; i++)
                chargeLamps[i].sharedMaterial = visibleCompression >= ChargedStroke * (i + 1) / chargeLamps.Length ? live : idle;
            launcherLamp.sharedMaterial = stage == Stage.Docked || compression >= ChargedStroke ? live : idle;
            receiverLamp.sharedMaterial = stage == Stage.Complete ? live : idle;
            trail.emitting = stage == Stage.Airborne && launchSpeed > RollSpeed;
        }

        private void OnGUI()
        {
            if (stage == Stage.Complete && LevelNavigation.MenuAvailable)
            {
                var action = completionMenu.Draw(font, Local(
                    $"最大压缩 {peakCompression:F2} m   ·   出射 {launchSpeed:F2} m/s",
                    $"Peak stroke {peakCompression:F2} m   ·   Release {launchSpeed:F2} m/s"));
                if (!proof && action == FacilityCompletionMenu.Action.Return) LevelNavigation.ReturnToDemoList();
                if (!proof && action == FacilityCompletionMenu.Action.Retry) ResetRun(Stage.Approach);
                return;
            }
            if (Event.current.type != EventType.Repaint) return;
            hud ??= new FacilityHud(font);
            Matrix4x4 previous = LevelNavigation.BeginScaledGUI();
            hud.Header(new Rect(34, 28, 267, 73), "06", Local("弹性装置", "Spring launcher"), FacilityConsole.Cyan);
            FacilityConsole.Panel(new Rect(319, 28, 767, 73));
            FacilityConsole.Trace(334, 30, 52, FacilityConsole.Cyan);
            for (int i = 0; i < 3; i++)
                FacilityConsole.Fill(new Rect(513 + i * 185, 44, 1, 41), FacilityConsole.Line);
            hud.Metric(new Rect(336, 38, 170, 52), Local("当前压缩", "Compression"), $"{compression:F2} / {Stroke:F2} m");
            hud.Metric(new Rect(529, 38, 160, 52), Local("最大压缩", "Peak stroke"), $"{peakCompression:F2} m");
            hud.Metric(new Rect(714, 38, 160, 52), Local("出射速度", "Release speed"), launchSpeed > 0 ? $"{launchSpeed:F2} m/s" : "—");
            hud.Metric(new Rect(899, 38, 169, 52), Local("接收台", "Receiver"),
                stage == Stage.Complete ? Local("已启动", "Online") : Local("待接收", "Standby"));

            Color tone = stage == Stage.Missed ? FacilityConsole.Red
                : stage == Stage.Ready || stage == Stage.Charging && compression < ChargedStroke ? FacilityConsole.Amber : FacilityConsole.Cyan;
            bool enter = stage == Stage.Ready || stage == Stage.Missed;
            hud.Status(new Rect(34, 540, 695, 63), Prompt(), Controls(), tone, enter ? "Enter" : null);
            GUI.matrix = previous;
        }

        private string Prompt()
        {
            switch (stage)
            {
                case Stage.Ready: return Local("用弹簧把 B 球送上对岸接收台。", "Launch sphere B onto the raised receiver.");
                case Stage.Approach: return Local("向右滚动，让 B 球进入发射座。", "Roll right into the launch seat.");
                case Stage.Docked: return Local("B 球已就位 · 按住空格压缩弹簧", "Sphere seated. Hold Space to compress the spring.");
                case Stage.Charging: return compression >= ChargedStroke
                    ? Local("蓄力完成 · 松开空格弹射", "Spring charged. Release Space to launch.")
                    : Local("弹簧压缩中", "Compressing the spring");
                case Stage.Rebounding: return Local("弹簧回弹", "Spring rebounding");
                case Stage.Missed: return Local("B 球未到达接收台，试试蓄足弹簧行程。", "B missed the receiver. Try a longer compression.");
                case Stage.Complete: return Local("B 球已落台 · 接收台启动", "Sphere received. Receiver online.");
                default: return Local("B 球已离开发射座", "Sphere in flight");
            }
        }

        private string Controls()
        {
            if (stage == Stage.Ready) return Local("Enter 开始   ·   Esc 返回", "Enter Start   ·   Esc Back");
            if (stage == Stage.Approach) return Local("→ / D 滚动   ·   R 重开   ·   Esc 返回", "→ / D Roll   ·   R Retry   ·   Esc Back");
            if (stage == Stage.Docked)
                return Local("按住 / 松开空格 蓄力 / 弹射   ·   再按 → / D 普通滚动   ·   R 重开   ·   Esc 返回",
                    "Hold / release Space to launch   ·   Press → / D again to roll   ·   R Retry   ·   Esc Back");
            if (stage == Stage.Missed) return Local("Enter / R 重试   ·   Esc 返回", "Enter / R Retry   ·   Esc Back");
            return Local("按住 / 松开空格 蓄力 / 弹射   ·   R 重开   ·   Esc 返回",
                "Hold / release Space to launch   ·   R Retry   ·   Esc Back");
        }

        private string Local(string chinese, string english) => font != null ? chinese : english;

        private IEnumerator Prove(string prefix)
        {
            yield return LevelNavigation.CaptureFrame(prefix + "-preview.png");
            ResetRun(Stage.Approach);
            yield return RollForProof();
            if (stage != Stage.Docked)
            {
                Fail("sphere must roll into the seat");
                yield break;
            }
            pendingRoll = true;
            yield return WaitFor(() => stage == Stage.Missed || stage == Stage.Complete, 3);
            if (stage != Stage.Missed || peakCompression != 0 || !Mathf.Approximately(launchSpeed, RollSpeed))
            {
                Fail("ordinary rolling must miss the elevated receiver");
                yield break;
            }
            Debug.Log($"PASS ordinary roll misses: {launchSpeed:F2} m/s, x={runner.position.x:F2}");
            yield return LevelNavigation.CaptureFrame(prefix + "-missed.png");

            ResetRun(Stage.Approach);
            if (compression != 0 || peakCompression != 0 || launchSpeed != 0 ||
                runner.position != Spawn || !runner.isKinematic || carriage.position != carriageRest)
            {
                Fail("retry must restore the ball, carriage and readouts");
                yield break;
            }
            Debug.Log("PASS spring retry: ball, carriage and readouts reset");
            yield return RollForProof();
            charging = true;
            yield return WaitFor(() => compression >= .15f, 2);
            charging = false;
            yield return WaitFor(() => stage == Stage.Missed || stage == Stage.Complete, 3);
            if (stage != Stage.Missed || peakCompression < .15f || launchSpeed <= 0)
            {
                Fail("a short press must rebound without reaching the receiver");
                yield break;
            }
            float lightLaunch = launchSpeed;
            Debug.Log($"PASS light compression misses: {peakCompression:F2} m, {lightLaunch:F2} m/s");

            ResetRun(Stage.Approach);
            yield return RollForProof();
            charging = true;
            yield return WaitFor(() => compression >= ChargedStroke, 2);
            charging = false;
            yield return WaitFor(() => stage == Stage.Missed || stage == Stage.Complete, 3);
            if (stage != Stage.Complete || peakCompression < ChargedStroke || peakCompression >= Stroke ||
                launchSpeed <= lightLaunch * 2 || compression != 0)
            {
                Fail("release at the charge indicator must return the spring and land the sphere");
                yield break;
            }
            Debug.Log($"PASS release at charge indicator: {peakCompression:F2} m, {launchSpeed:F2} m/s, x={runner.position.x:F2}");

            ResetRun(Stage.Approach);
            yield return RollForProof();
            charging = true;
            yield return WaitFor(() => compression >= Stroke, 2);
            yield return new WaitForSeconds(.20f);
            if (stage != Stage.Charging || compression != Stroke)
            {
                Fail("holding charge must stop at the travel limit without launching");
                yield break;
            }
            yield return LevelNavigation.CaptureFrame(prefix + "-charged.png");
            charging = false;
            yield return WaitFor(() => stage == Stage.Airborne || stage == Stage.Missed, 2);
            if (stage != Stage.Airborne || compression != 0)
            {
                Fail("release must restore the spring and produce a stronger launch");
                yield break;
            }
            yield return WaitFor(() => runner.position.x >= 1.95f || stage != Stage.Airborne, 2);
            yield return LevelNavigation.CaptureFrame(prefix + "-flight.png");
            yield return WaitFor(() => stage != Stage.Airborne, 3);
            if (stage != Stage.Complete)
            {
                Fail("a charged spring must land the sphere on the receiver");
                yield break;
            }
            Debug.Log($"PASS charged launch: {peakCompression:F2} m, {launchSpeed:F2} m/s, x={runner.position.x:F2}, y={runner.position.y:F2}");
            yield return LevelNavigation.CaptureFrame(prefix + "-complete.png");
            if (LevelNavigation.DemoTourProof)
            {
                Debug.Log("PASS demo completion " + SceneManager.GetActiveScene().name);
                LevelNavigation.ReturnToDemoList();
            }
            else Application.Quit(0);
        }

        private IEnumerator RollForProof()
        {
            rolling = true;
            yield return WaitFor(() => stage == Stage.Docked, 4);
            rolling = false;
        }

        private static IEnumerator WaitFor(Func<bool> condition, float seconds)
        {
            float until = Time.fixedTime + seconds;
            while (!condition() && Time.fixedTime < until) yield return new WaitForFixedUpdate();
        }

        private void Fail(string message)
        {
            Debug.LogError($"FAIL spring launcher: {message}; stage={stage}, compression={compression:F2}, " +
                $"launch={launchSpeed:F2}, position={runner.position}");
            Application.Quit(1);
        }
    }
}
