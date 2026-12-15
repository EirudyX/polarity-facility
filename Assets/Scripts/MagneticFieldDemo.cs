using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace PolarityFacility
{
    public sealed class MagneticFieldDemo : MonoBehaviour
    {
        public const float FieldWidth = 2.22f, FieldHeight = 1.66f;
        public const float DetectorWidth = 4.62f, DetectorHeight = 2.82f;
        public static readonly Vector3 Center = new Vector3(0, 3.48f, 0);
        private const float DefaultSpeed = 5.20f, Frequency = 1.18f, LaunchInset = .30f;
        private const float MaxYaw = 80, MaxPitch = 65, MinSpeed = 1, MaxSpeed = 16;

        private static readonly Vector3[] Axes =
        {
            Vector3.up, Vector3.down, Vector3.forward, Vector3.back, Vector3.right, Vector3.left
        };
        private static readonly string[] AxisLabels = { "+Y ⊙", "−Y ⊗", "+Z", "−Z", "+X", "−X" };
        private static readonly Vector3[] Inward =
        {
            Vector3.right, Vector3.forward, Vector3.left, Vector3.back
        };
        private static readonly string[] SourceLabels = { "−X", "−Z", "+X", "+Z" };
        private static readonly Color Curve = new Color32(91, 237, 255, 250);
        private static readonly Color Exit = new Color32(255, 199, 102, 248);
        private static readonly Bounds Field = new Bounds(Center, new Vector3(FieldWidth, FieldHeight, FieldWidth) * 2);

        [SerializeField] private Transform probe, emitter, straightReference, hitMarker;
        [SerializeField] private Renderer shell, volume, detectorLamp;
        [SerializeField] private Transform[] glyphs;
        [SerializeField] private LineRenderer approachLine, fieldLine, tangentLine;
        [SerializeField] private Material positive, negative, idle, live, fieldOn, fieldOff;
        [SerializeField] private Camera view;

        private enum Stage { Ready, Incoming, InField, Outgoing, Recorded }

        private Stage stage;
        private Vector3 position, previous, velocity, exitPoint, exitVelocity, hitNormal;
        private int axis, source, cameraMode;
        private bool enabledField = true, positiveCharge = true, proof, entersField;
        private float yaw, pitch, speed = DefaultSpeed;
        private float remaining, entrySpeed, exitSpeed, deflection;
        private Font font;
        private FacilityHud hud;
        private GUIStyle controlText;
        private Vector3 originalCameraOffset;
        private float originalCameraSize;
        private readonly float[] arcStops = new float[7];

        private Vector3 Heading
        {
            get
            {
                Vector3 flat = Quaternion.AngleAxis(-yaw, Vector3.up) * Inward[source];
                float elevation = pitch * Mathf.Deg2Rad;
                return flat * Mathf.Cos(elevation) + Vector3.up * Mathf.Sin(elevation);
            }
        }

        private void Awake()
        {
            font = LevelNavigation.FindChineseFont();
            originalCameraOffset = view.transform.position - Center;
            originalCameraSize = view.orthographicSize;
            Arm();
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

        private void Arm()
        {
            stage = Stage.Ready;
            Vector3 direction = Heading;
            position = previous = Center - Inward[source] * (DetectorWidth - LaunchInset);
            velocity = direction * speed;
            float detectorTime = DetectorTime(position - Center, velocity, out hitNormal);
            entersField = GetFieldEntry(position, velocity, out remaining);
            if (!entersField) remaining = detectorTime;
            entrySpeed = exitSpeed = deflection = 0;
            exitPoint = exitVelocity = Vector3.zero;
            probe.position = position;
            emitter.SetPositionAndRotation(position - direction * .50f, Quaternion.LookRotation(direction));
            straightReference.SetPositionAndRotation(position, Quaternion.LookRotation(direction));
            straightReference.localScale = new Vector3(1, 1, detectorTime * speed);
            shell.sharedMaterial = positiveCharge ? positive : negative;
            volume.sharedMaterial = enabledField ? fieldOn : fieldOff;
            detectorLamp.sharedMaterial = idle;
            hitMarker.gameObject.SetActive(false);
            for (int i = 0; i < glyphs.Length; i++) glyphs[i].gameObject.SetActive(enabledField && i == axis);
            approachLine.positionCount = fieldLine.positionCount = tangentLine.positionCount = 0;
            Tint(fieldLine, enabledField ? Curve : new Color32(149, 180, 205, 216));
        }

        private void Launch()
        {
            Arm();
            stage = Stage.Incoming;
            Trace(approachLine, position);
        }

        private void Update()
        {
            if (proof) return;
            if (Input.GetKeyDown(KeyCode.Escape) && LevelNavigation.MenuAvailable)
            {
                LevelNavigation.ReturnToDemoList();
                return;
            }
            if (Input.GetKeyDown(KeyCode.V))
            {
                cameraMode = (cameraMode + 1) % 4;
                UpdateCamera();
            }
            bool rearm = Input.GetKeyDown(KeyCode.R);
            for (int i = 0; i < Axes.Length; i++)
            {
                if (!Input.GetKeyDown(KeyCode.Alpha1 + i) && !Input.GetKeyDown(KeyCode.Keypad1 + i)) continue;
                axis = i;
                enabledField = true;
                rearm = true;
            }
            if (Input.GetKeyDown(KeyCode.Tab))
            {
                source = (source + 1) % Inward.Length;
                rearm = true;
            }
            float time = Time.unscaledDeltaTime;
            float newYaw = Mathf.Clamp(yaw + AxisInput(KeyCode.RightArrow, KeyCode.LeftArrow) * 56 * time, -MaxYaw, MaxYaw);
            float newPitch = Mathf.Clamp(pitch + AxisInput(KeyCode.UpArrow, KeyCode.DownArrow) * 48 * time, -MaxPitch, MaxPitch);
            int throttle = AxisInput(KeyCode.Equals, KeyCode.Minus) + AxisInput(KeyCode.KeypadPlus, KeyCode.KeypadMinus);
            float newSpeed = Mathf.Clamp(speed + Mathf.Clamp(throttle, -1, 1) * 5 * time, MinSpeed, MaxSpeed);
            if (Input.GetKeyDown(KeyCode.Q))
            {
                positiveCharge = !positiveCharge;
                rearm = true;
            }
            if (Input.GetKeyDown(KeyCode.F))
            {
                enabledField = !enabledField;
                rearm = true;
            }
            if (rearm || newYaw != yaw || newPitch != pitch || newSpeed != speed) Aim(newYaw, newPitch, newSpeed);
            if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter) || Input.GetKeyDown(KeyCode.Space))
                Launch();
        }

        private static int AxisInput(KeyCode increase, KeyCode decrease) =>
            (Input.GetKey(increase) ? 1 : 0) - (Input.GetKey(decrease) ? 1 : 0);

        private void Aim(float azimuth, float elevation, float launchSpeed)
        {
            yaw = azimuth;
            pitch = elevation;
            speed = launchSpeed;
            Arm();
        }

        private void UpdateCamera()
        {
            Vector3 offset = originalCameraOffset;
            if (cameraMode == 1)
            {
                view.transform.SetPositionAndRotation(Center + Vector3.up * 24,
                    Quaternion.LookRotation(Vector3.down, Vector3.forward));
                return;
            }
            if (cameraMode == 2) offset = Vector3.back * 24;
            if (cameraMode == 3) offset = Vector3.right * 24;
            view.transform.position = Center + offset;
            view.transform.LookAt(Center);
        }

        private void FixedUpdate()
        {
            previous = position;
            float time = Time.fixedDeltaTime;
            if (stage == Stage.Incoming)
            {
                float travel = Mathf.Min(time, remaining);
                position += velocity * travel;
                remaining -= travel;
                time -= travel;
                Trace(approachLine, position);
                if (remaining > 0) return;
                if (!entersField)
                {
                    RecordHit();
                    return;
                }
                entrySpeed = velocity.magnitude;
                stage = Stage.InField;
                Trace(fieldLine, position);
            }
            if (stage == Stage.InField && time > 0) time = StepField(time);
            if (stage == Stage.Outgoing && time > 0)
            {
                float travel = Mathf.Min(time, remaining);
                position += velocity * travel;
                remaining -= travel;
                Trace(tangentLine, position);
                if (remaining > 0) return;
                RecordHit();
            }
        }

        private void RecordHit()
        {
            stage = Stage.Recorded;
            Vector3 markerUp = Mathf.Abs(hitNormal.y) > .5f ? Vector3.forward : Vector3.up;
            hitMarker.SetPositionAndRotation(position - hitNormal * .021f, Quaternion.LookRotation(hitNormal, markerUp));
            hitMarker.gameObject.SetActive(true);
            detectorLamp.sharedMaterial = live;
        }

        private static bool GetFieldEntry(Vector3 start, Vector3 direction, out float enter)
        {
            enter = 0;
            float leave = float.PositiveInfinity;
            Vector3 lower = Field.min, upper = Field.max;
            for (int i = 0; i < 3; i++)
            {
                if (Mathf.Abs(direction[i]) < .000001f)
                {
                    if (start[i] < lower[i] || start[i] > upper[i]) return false;
                    continue;
                }
                float a = (lower[i] - start[i]) / direction[i];
                float b = (upper[i] - start[i]) / direction[i];
                enter = Mathf.Max(enter, Mathf.Min(a, b));
                leave = Mathf.Min(leave, Mathf.Max(a, b));
                if (leave <= enter) return false;
            }
            return leave - enter > .000001f;
        }

        private float StepField(float time)
        {
            const float boundaryTolerance = .00005f;
            Bounds field = Field;
            field.Expand(boundaryTolerance * 2);
            Vector3 magneticAxis = enabledField ? Axes[axis] * (positiveCharge ? 1 : -1) : Vector3.zero;
            Vector3 parallel = enabledField ? Vector3.Dot(velocity, magneticAxis) * magneticAxis : velocity;
            var arc = new FieldArc(position, parallel, velocity - parallel, Vector3.Cross(velocity, magneticAxis));
            float inside = 0;
            int count = arc.Extrema(time, arcStops);
            arcStops[count++] = time;
            Array.Sort(arcStops, 0, count);
            for (int i = 0; i < count; i++)
            {
                float stop = arcStops[i];
                if (!field.Contains(arc.PositionAt(stop))) return LeaveField(arc, field, inside, stop, time);
                inside = stop;
            }
            position = arc.PositionAt(time);
            velocity = arc.VelocityAt(time);
            Trace(fieldLine, position);
            return 0;
        }

        private float LeaveField(FieldArc arc, Bounds field, float inside, float outside, float time)
        {
            for (int i = 0; i < 15; i++)
            {
                float middle = (inside + outside) * .5f;
                if (field.Contains(arc.PositionAt(middle))) inside = middle;
                else outside = middle;
            }
            exitPoint = position = arc.PositionAt(inside);
            exitVelocity = velocity = arc.VelocityAt(inside);
            exitSpeed = velocity.magnitude;
            deflection = Vector3.Angle(Heading, velocity);
            Trace(fieldLine, position);
            Trace(tangentLine, position);
            remaining = DetectorTime(position - Center, velocity, out hitNormal);
            stage = Stage.Outgoing;
            return time - inside;
        }

        // Exact motion under dv/dt = (q/m) v × B in each uniform-field interval.
        private readonly struct FieldArc
        {
            private readonly Vector3 start, parallel, perpendicular, sideways;

            internal FieldArc(Vector3 start, Vector3 parallel, Vector3 perpendicular, Vector3 sideways)
            {
                this.start = start;
                this.parallel = parallel;
                this.perpendicular = perpendicular;
                this.sideways = sideways;
            }

            internal Vector3 PositionAt(float time)
            {
                float angle = Frequency * time;
                float halfSine = Mathf.Sin(angle * .5f);
                return start + parallel * time +
                    (perpendicular * Mathf.Sin(angle) + sideways * (2 * halfSine * halfSine)) / Frequency;
            }

            internal Vector3 VelocityAt(float time)
            {
                float angle = Frequency * time;
                return parallel + perpendicular * Mathf.Cos(angle) + sideways * Mathf.Sin(angle);
            }

            // Split at coordinate extrema so a grazing exit cannot hide between two inside endpoints.
            internal int Extrema(float time, float[] stops)
            {
                int count = 0;
                for (int i = 0; i < 3; i++)
                {
                    float amplitude = Mathf.Sqrt(perpendicular[i] * perpendicular[i] + sideways[i] * sideways[i]);
                    if (amplitude <= Mathf.Abs(parallel[i])) continue;
                    float phase = Mathf.Atan2(sideways[i], perpendicular[i]);
                    float offset = Mathf.Acos(-parallel[i] / amplitude);
                    float first = Mathf.Repeat(phase - offset, 2 * Mathf.PI) / Frequency;
                    float second = Mathf.Repeat(phase + offset, 2 * Mathf.PI) / Frequency;
                    if (first > 0 && first < time) stops[count++] = first;
                    if (second > 0 && second < time) stops[count++] = second;
                }
                return count;
            }
        }

        private static float DetectorTime(Vector3 from, Vector3 direction, out Vector3 normal)
        {
            float first = float.PositiveInfinity;
            normal = Vector3.zero;
            for (int i = 0; i < 3; i++)
            {
                if (Mathf.Abs(direction[i]) < .00001f) continue;
                float halfExtent = i == 1 ? DetectorHeight : DetectorWidth;
                float sign = Mathf.Sign(direction[i]);
                float candidate = (sign * halfExtent - from[i]) / direction[i];
                if (candidate >= first) continue;
                first = candidate;
                normal = Vector3.zero;
                normal[i] = sign;
            }
            return first;
        }

        private static void Trace(LineRenderer line, Vector3 point)
        {
            int last = line.positionCount++;
            line.SetPosition(last, point);
        }

        private static void Tint(LineRenderer line, Color color) => line.startColor = line.endColor = color;

        private void LateUpdate()
        {
            float fraction = Mathf.Clamp01((Time.time - Time.fixedTime) / Time.fixedDeltaTime);
            probe.position = stage == Stage.Recorded ? position : Vector3.Lerp(previous, position, fraction);
            float aspect = Mathf.Min(view.aspect, 16f / 9);
            view.orthographicSize = originalCameraSize * (16f / 9) / aspect;
        }

        private void OnGUI()
        {
            hud ??= new FacilityHud(font);
            controlText ??= FacilityConsole.TextStyle(font, 15, FacilityConsole.Text);
            Matrix4x4 previousMatrix = LevelNavigation.BeginScaledGUI();
            Color tone = enabledField ? FacilityConsole.Cyan : FacilityConsole.Amber;
            if (Event.current.type == EventType.Repaint) DrawReadouts(tone);
            DrawAimControls(tone);
            GUI.matrix = previousMatrix;
        }

        private void DrawReadouts(Color tone)
        {
            hud.Header(new Rect(34, 28, 267, 73), "08", Local("磁场偏转", "Magnetic deflection"), tone);
            FacilityConsole.Panel(new Rect(319, 28, 767, 73));
            FacilityConsole.Trace(334, 30, 52, tone);
            for (int i = 0; i < 3; i++)
                FacilityConsole.Fill(new Rect(513 + i * 185, 44, 1, 41), FacilityConsole.Line);
            hud.Metric(new Rect(336, 38, 170, 52), Local("磁场", "Field"), enabledField ? AxisLabels[axis] : Local("关闭", "Off"));
            hud.Metric(new Rect(529, 38, 160, 52), Local("发射口 / 电荷", "Emitter / Charge"), SourceLabels[source] + (positiveCharge ? "  q+" : "  q−"));
            hud.Metric(new Rect(714, 38, 160, 52), Local("速率 m/s · 入 / 出", "Speed m/s · In / Out"), SpeedReadout());
            hud.Metric(new Rect(899, 38, 169, 52), Local("出场偏转角", "Exit angle"), exitSpeed > 0 ? $"{deflection:F1}°" : "—");
            hud.Status(new Rect(34, 544, 1052, 59), Prompt(),
                Local("方向键 瞄准   ·   − / + 速率   ·   Tab 换发射口   ·   1–6 场向   ·   F 开关   ·   Q 电荷   ·   V 视角   ·   Esc 返回",
                    "Arrows Aim   ·   − / + Speed   ·   Tab Emitter   ·   1–6 Field   ·   F Toggle   ·   Q Charge   ·   V View   ·   Esc Back"),
                tone, stage == Stage.Ready ? "Enter" : null);
        }

        private void DrawAimControls(Color tone)
        {
            var panel = new Rect(34, 470, 1052, 67);
            FacilityConsole.Panel(panel);
            FacilityConsole.Trace(panel.x + 15, panel.y + 2, 52, tone);
            float newYaw = Slider(52, Local("方位角", "Azimuth"), $"{yaw:+0.0;-0.0;0.0}°", yaw, -MaxYaw, MaxYaw);
            float newPitch = Slider(303, Local("俯仰角", "Elevation"), $"{pitch:+0.0;-0.0;0.0}°", pitch, -MaxPitch, MaxPitch);
            float newSpeed = Slider(554, Local("发射速率", "Launch speed"), $"{speed:F2} m/s", speed, MinSpeed, MaxSpeed);
            if (!proof && (newYaw != yaw || newPitch != pitch || newSpeed != speed)) Aim(newYaw, newPitch, newSpeed);
            if (FacilityConsole.Action(new Rect(823, 484, 243, 39), Local("发射", "Fire"), "Enter", controlText, controlText, true) && !proof)
                Launch();
        }

        private float Slider(float x, string label, string value, float current, float minimum, float maximum)
        {
            GUI.Label(new Rect(x, 480, 231, 22), label + "   " + value, controlText);
            return GUI.HorizontalSlider(new Rect(x, 510, 224, 14), current, minimum, maximum);
        }

        private string SpeedReadout()
        {
            if (entrySpeed == 0) return stage == Stage.Recorded ? "—" : $"{speed:F2}";
            if (exitSpeed == 0) return $"{entrySpeed:F2} / —";
            return $"{entrySpeed:F2} / {exitSpeed:F2}";
        }

        private string Prompt()
        {
            if (stage == Stage.Recorded && !entersField)
                return Local("已命中探测面 · 这次入射没有穿过磁场", "Detector hit. This shot missed the field.");
            switch (stage)
            {
                case Stage.Ready:
                    return Local("拖动滑杆瞄准并设定速率 · 场向 1 / 2  ±Y，3 / 4  ±Z，5 / 6  ±X",
                        "Drag to aim and set speed. Field axes: 1 / 2 ±Y, 3 / 4 ±Z, 5 / 6 ±X.");
                case Stage.Incoming:
                    return Local("直线入场 · 虚线为无磁场路线", "Straight entry. The dashed line shows the field-off route.");
                case Stage.InField:
                    return enabledField ? Local("场内 q(v × B) 改变方向 · 速率保持不变", "In-field q(v × B) changes direction at constant speed.")
                        : Local("磁场关闭 · 小球保持直行", "Field off. The probe continues straight.");
                case Stage.Outgoing:
                    return Local("已出场 · 沿切线直行", "Outside the field. The probe follows its exit tangent.");
                default:
                    return Local($"探测器已记录 · 命中 {FaceName(hitNormal)} 面，可换设置再发射",
                        $"Detector recorded the {FaceName(hitNormal)} face. Change settings and fire again.");
            }
        }

        private static string FaceName(Vector3 normal)
        {
            int direction = Array.IndexOf(Axes, normal);
            return direction < 0 ? "—" : AxisLabels[direction].Split(' ')[0];
        }

        private string Local(string chinese, string english) => font != null ? chinese : english;

        private IEnumerator Prove(string prefix)
        {
            enabledField = false;
            Launch();
            yield return WaitForHit();
            if (!ValidHit() || deflection > .05f || hitNormal != Vector3.right)
            {
                Fail("the field-off shot must remain straight");
                yield break;
            }
            yield return LevelNavigation.CaptureFrame(prefix + "-off.png");
            Debug.Log("PASS field off: straight entry and exit at 5.20 m/s");

            enabledField = true;
            for (axis = 0; axis < Axes.Length; axis++)
            {
                Launch();
                yield return WaitForHit();
                Vector3 expected = Vector3.Cross(Heading, Axes[axis]);
                float lateral = Vector3.Dot(exitVelocity, expected);
                if (!ValidHit() || (expected == Vector3.zero ? deflection > .05f : lateral < 2 || deflection < 30))
                {
                    Fail("axis " + AxisLabels[axis] + " must follow the cross-product direction and keep its speed");
                    yield break;
                }
                Debug.Log($"PASS field {AxisLabels[axis]}: {entrySpeed:F2} to {exitSpeed:F2} m/s, {deflection:F1}°, detector {FaceName(hitNormal)}");
                if (axis == 0)
                {
                    yield return LevelNavigation.CaptureFrame(prefix + "-preview.png");
                    cameraMode = 1;
                    UpdateCamera();
                    yield return LevelNavigation.CaptureFrame(prefix + "-top.png");
                    cameraMode = 0;
                    UpdateCamera();
                }
                if (axis == 1) yield return LevelNavigation.CaptureFrame(prefix + "-mirror.png");
                if (axis == 2)
                {
                    yield return LevelNavigation.CaptureFrame(prefix + "-vertical.png");
                    cameraMode = 2;
                    UpdateCamera();
                    yield return LevelNavigation.CaptureFrame(prefix + "-side.png");
                    cameraMode = 0;
                    UpdateCamera();
                }
            }

            axis = 0;
            positiveCharge = false;
            Launch();
            yield return WaitForHit();
            if (!ValidHit() || exitVelocity.z >= -2)
            {
                Fail("reversing charge must reverse the curve");
                yield break;
            }
            Debug.Log("PASS field charge reversal");

            positiveCharge = true;
            Aim(19.7f, 9.3f, 6.37f);
            axis = 2;
            Launch();
            yield return WaitForHit();
            if (!ValidHit() || exitVelocity.y >= -.4f || Mathf.Abs(exitVelocity.z - Heading.z * speed) > .002f)
            {
                Fail("oblique incidence must preserve the parallel component and curve out of the launch plane");
                yield break;
            }
            Debug.Log("PASS field oblique shot: parallel component preserved, transverse curve measured");
            yield return LevelNavigation.CaptureFrame(prefix + "-oblique.png");
            axis = 0;
            cameraMode = 1;
            UpdateCamera();
            Aim(0, 0, 2.23f);
            if (!CheckRadius(out float slowRadius))
            {
                Fail("the slow shot must follow the radius v/ω");
                yield break;
            }
            yield return LevelNavigation.CaptureFrame(prefix + "-slow.png");
            Aim(0, 0, 11.17f);
            if (!CheckRadius(out float fastRadius) || fastRadius < slowRadius * 4)
            {
                Fail("a faster shot must follow a proportionally larger radius");
                yield break;
            }
            yield return LevelNavigation.CaptureFrame(prefix + "-fast.png");
            Debug.Log($"PASS speed changes the measured orbit radius: 2.23 m/s → {slowRadius:F3} m, 11.17 m/s → {fastRadius:F3} m");
            axis = 2;
            Aim(0, 0, DefaultSpeed);
            yield return LevelNavigation.CaptureFrame(prefix + "-flow-a.png");
            yield return new WaitForSecondsRealtime(.22f);
            yield return LevelNavigation.CaptureFrame(prefix + "-flow-b.png");
            if (!CheckFreeAim()) yield break;
            if (LevelNavigation.DemoTourProof)
            {
                Debug.Log("PASS demo completion " + SceneManager.GetActiveScene().name);
                LevelNavigation.ReturnToDemoList();
            }
            else Application.Quit(0);
        }

        private IEnumerator WaitForHit()
        {
            float until = Time.fixedTime + 20;
            while (stage != Stage.Recorded && Time.fixedTime < until) yield return new WaitForFixedUpdate();
        }

        private void SimulateShot()
        {
            int maxSteps = Mathf.CeilToInt(20 / Time.fixedDeltaTime);
            Launch();
            for (int step = 0; step < maxSteps && stage != Stage.Recorded; step++) FixedUpdate();
        }

        private bool CheckRadius(out float radius)
        {
            SimulateShot();
            radius = 0;
            if (!ValidHit() || fieldLine.positionCount < 4) return false;
            Vector3 a = fieldLine.GetPosition(0);
            Vector3 b = fieldLine.GetPosition(fieldLine.positionCount / 2);
            Vector3 c = fieldLine.GetPosition(fieldLine.positionCount - 1);
            float twiceArea = Vector3.Cross(b - a, c - a).magnitude;
            radius = Vector3.Distance(a, b) * Vector3.Distance(b, c) * Vector3.Distance(a, c) / (2 * twiceArea);
            return Mathf.Abs(radius - speed / Frequency) < .003f;
        }

        private bool CheckFreeAim()
        {
            Vector3[] settings =
            {
                new Vector3(0, 0, MinSpeed), new Vector3(-28.4f, -15.2f, 2.47f),
                new Vector3(23.9f, 17.8f, 7.11f), new Vector3(-9.7f, 4.6f, MaxSpeed)
            };
            for (int fieldIndex = 0; fieldIndex < Axes.Length; fieldIndex++)
            for (int inlet = 0; inlet < Inward.Length; inlet++)
            for (int charge = 0; charge < 2; charge++)
            foreach (Vector3 setting in settings)
            {
                axis = fieldIndex;
                source = inlet;
                positiveCharge = charge == 0;
                Aim(setting.x, setting.y, setting.z);
                Vector3 entering = Heading * speed;
                SimulateShot();
                if (ValidHit() && Mathf.Abs(Vector3.Dot(exitVelocity - entering, Axes[axis])) < .002f) continue;
                Fail($"field {AxisLabels[axis]}, inlet {SourceLabels[source]}, aim {setting}, charge {(positiveCharge ? "+" : "−")}");
                return false;
            }
            Debug.Log($"PASS {Axes.Length * Inward.Length * settings.Length * 2} arbitrary aiming cases retain speed and exit tangent");
            Aim(57.3f, 28.6f, 9.2f);
            SimulateShot();
            if (entersField || stage != Stage.Recorded || fieldLine.positionCount != 0 ||
                Vector3.Angle(Heading, position - approachLine.GetPosition(0)) > .03f)
            {
                Fail("a shot outside the field must continue straight to the detector");
                return false;
            }
            Debug.Log("PASS freely aimed shot can miss the field and keep traveling straight");
            return true;
        }

        private bool ValidHit() => stage == Stage.Recorded && Mathf.Abs(entrySpeed - exitSpeed) < .002f &&
            Mathf.Abs(velocity.magnitude - speed) < .002f &&
            Vector3.Dot((position - exitPoint).normalized, exitVelocity.normalized) > .9999f;

        private void Fail(string reason)
        {
            Debug.LogError($"FAIL magnetic field: {reason}; stage={stage}, position={position}, velocity={velocity}, angle={deflection:F2}");
            Application.Quit(1);
        }
    }
}
