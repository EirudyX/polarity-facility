using System.Collections.Generic;
using UnityEngine;

namespace PolarityFacility
{
    public sealed partial class CollapseRun
    {
        private static readonly Color Positive = new Color32(255, 36, 71, 255);
        private static readonly Color Negative = new Color32(41, 132, 255, 255);
        private static readonly Color Gold = new Color32(232, 163, 63, 255);
        private static readonly Color Mint = new Color32(93, 237, 188, 255);
        private static readonly Color Ink = new Color32(12, 21, 32, 255);
        private static readonly Color Shell = new Color32(89, 108, 119, 255);
        private static readonly Color Frame = new Color32(44, 61, 70, 255);
        private static readonly Color Ceramic = new Color32(193, 200, 198, 255);
        private static readonly Color Electric = new Color32(73, 210, 255, 255);
        private static readonly Color Magnetic = new Color32(186, 124, 255, 255);
        private enum Surface { Steel, Plate, Glow, Core, Smoke, Backdrop, ShaftLight }
        private readonly Camera[] views = new Camera[2];
        private readonly RenderTexture[] screens = new RenderTexture[2];
        private readonly Transform[] bodies = new Transform[2];
        private readonly Transform[] shells = new Transform[2];
        private readonly Transform[] rolling = new Transform[2];
        private readonly Transform[] contactShadows = new Transform[2];
        private readonly Renderer[] cores = new Renderer[2];
        private readonly Transform[,] sparks = new Transform[2, 32];
        private readonly float[] burst = new float[2];
        private readonly bool[] wasPulsing = new bool[2];
        private readonly Dictionary<(Color, Surface), Material> palette = new Dictionary<(Color, Surface), Material>();
        private readonly Vector3[] lookAt = new Vector3[2];
        private Transform platforms, piston, relayField, door;
        private Renderer receiver;
        private GUIStyle titleStyle, textStyle, bubbleStyle, controlStyle;
        private bool snappedCameras;
        [SerializeField] private Shader geometryShader, workshopShader, coreShader, smokeShader, finishShader;
        [SerializeField] private Shader backdropShader, shaftLightShader;
        [SerializeField] private Texture2D shaftPanorama;

        private void CreatePresentation()
        {
            platforms = Child("Laboratory and broken decks", transform);
            gameObject.AddComponent<AudioListener>();
            LightFoundry();
            for (int i = 0; i < views.Length; i++)
            {
                Camera view = Child(i == 0 ? "A viewpoint" : "B viewpoint", transform).gameObject.AddComponent<Camera>();
                view.clearFlags = CameraClearFlags.SolidColor;
                view.backgroundColor = Ink;
                view.nearClipPlane = .18f;
                view.farClipPlane = 100;
                view.fieldOfView = 40;
                view.allowHDR = true;
                view.rect = new Rect(0, 0, 1, 1);
                view.gameObject.AddComponent<CollapseCameraFinish>().Configure(finishShader);
                views[i] = view;

                bodies[i] = Child(i == 0 ? "Sphere A" : "Sphere B", platforms);
                shells[i] = Child("Deforming shell", bodies[i]);
                rolling[i] = Child("Rolling armored shell", shells[i]);
                cores[i] = Shape(PrimitiveType.Sphere, "Charged core", rolling[i], Vector3.zero,
                    Vector3.one * .84f, i == 0 ? Positive : Negative, Surface.Core).GetComponent<Renderer>();
                BuildCoreBands(rolling[i]);
                contactShadows[i] = Shape(PrimitiveType.Quad, "Ball contact shade", platforms, Vector3.zero,
                    Vector3.one, new Color32(2, 9, 15, 111), Surface.Smoke);
                contactShadows[i].localRotation = Quaternion.Euler(90, 0, 0);
                for (int j = 0; j < sparks.GetLength(1); j++)
                    sparks[i, j] = Shape(PrimitiveType.Sphere, "Charge particle", bodies[i], Vector3.zero,
                        Vector3.one * .09f, Color.white, Surface.Glow);
            }

            BuildExperimentRoom();
            DrawRail(new CollapseCourse.Rail(0, CollapseCourse.Rails[0].End, 0, 0));
            for (int i = 1; i < CollapseCourse.Rails.Length; i++)
            {
                CollapseCourse.Rail rail = CollapseCourse.Rails[i];
                if (rail.End < 0) BuildLabRail(rail);
                else DrawRail(rail);
            }
            BuildFoundryLayers();
            foreach (var guard in CollapseCourse.Guards) BuildGuard(guard.Rail, guard.From, guard.To);
            door = Child("Transition door", platforms);
            door.localPosition = new Vector3(CollapseCourse.LabDoorX, CollapseCourse.LabDoorHeight * .5f);
            BuildLabExit();

            BuildLaserAssembly();
            piston = BuildPistonAssembly();

            DrawField("Practice field", CollapseCourse.LabFieldStart, CollapseCourse.LabFieldEnd, true);
            DrawField("Deflection field", 77.3f, 90.3f, true);
            relayField = DrawField("Receiver lift field", CollapseCourse.GapStart, CollapseCourse.FarBank + 2.5f, false);
            receiver = Tile("Relay receiver", platforms, CollapseCourse.Receiver, .003f, -.32f,
                CollapseCourse.ReceiverWidth, .014f, Gold, 2.5f, Surface.Glow).GetComponent<Renderer>();
            ResizeViews();
        }

        private void DrawRail(CollapseCourse.Rail rail)
        {
            Color charge = PoleColor(rail.Charge);
            Color accent = rail.Start < 42 ? BluedSteel : rail.Start < 77 ? Oxide : Structural;
            float midpoint = (rail.Start + rail.End) * .5f;
            float width = rail.End - rail.Start;
            float y = rail.Height;
            int n = rail.Normal;
            const float depth = 3.35f;
            Tile("Steel deck frame", platforms, midpoint, y - .585f * n, 0, width, 1.08f, Structural, depth);
            Tile("Brushed edge", platforms, midpoint, y - .2f * n, 0, width, .21f, Shell, depth + .1f);
            Tile("Conductive strip", platforms, midpoint, y - .1f * n, -depth * .5f - .07f,
                width - .12f, .075f, charge, .08f, Surface.Glow);
            for (float x = rail.Start; x < rail.End; x += 1.75f)
            {
                float panel = Mathf.Min(1.75f, rail.End - x);
                float center = x + panel * .5f;
                Tile("Ceramic deck panel", platforms, center, y - .042f * n, 0, panel - .035f,
                    .1f, Ceramic, depth - .28f, Surface.Plate);
                Tile("Raised enclosure stiffener", platforms, x + .056f, y - .6f * n, -depth * .5f,
                    .145f, .82f, Shell, .15f);
                Tile("Inset panel surround", platforms, center, y - .65f * n, -depth * .5f - .026f,
                    panel * .76f, .48f, accent, .086f, Surface.Plate);
                Tile("Inspection insert", platforms, center, y - .67f * n, -depth * .5f - .076f,
                    panel * .64f, .31f, Scupper, .055f);
                for (int vent = -1; vent <= 1; vent++)
                    Tile("Inset louver", platforms, center + panel * vent * .15f, y - .65f * n, -depth * .5f - .107f,
                        panel * .063f, .17f, BluedSteel, .035f);
            }
            Tile("Emergency support belt", platforms, midpoint, y - 1.066f * n, -depth * .5f,
                width - .1f, .072f, accent, .19f);
            DrawBrokenEnd(rail, rail.Start + .09f, depth);
            DrawBrokenEnd(rail, rail.End - .09f, depth);
            if (rail.Charge != 0)
                for (float x = rail.Start + 1.3f; x < rail.End - .75f; x += 5.4f)
                    Label("Charge marking", rail.Charge > 0 ? "+" : "-",
                        platforms, new Vector3(x, y - .59f * n, -depth * .5f - .10f), .34f, charge);
        }

        private static Transform Child(string name, Transform parent)
        {
            var child = new GameObject(name).transform;
            child.SetParent(parent, false);
            return child;
        }

        private Transform Shape(PrimitiveType primitive, string name, Transform parent, Vector3 at, Vector3 size, Color color,
            Surface surface = Surface.Steel)
        {
            GameObject part = GameObject.CreatePrimitive(primitive);
            part.name = name;
            part.transform.SetParent(parent, false);
            part.transform.localPosition = at;
            part.transform.localScale = size;
            Destroy(part.GetComponent<Collider>());
            Renderer renderer = part.GetComponent<Renderer>();
            renderer.sharedMaterial = Tone(color, surface);
            if (surface == Surface.Glow || surface == Surface.Smoke || surface == Surface.Backdrop || surface == Surface.ShaftLight)
            {
                renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                renderer.receiveShadows = false;
            }
            return part.transform;
        }

        private Transform Tile(string name, Transform parent, float x, float y, float z, float width, float height, Color color,
            float depth = .25f, Surface surface = Surface.Steel) =>
            Shape(PrimitiveType.Cube, name, parent, new Vector3(x, y, z), new Vector3(width, height, depth), color, surface);

        private static void Label(string name, string text, Transform parent, Vector3 at, float size, Color color)
        {
            Transform label = Child(name, parent);
            label.localPosition = at;
            var mesh = label.gameObject.AddComponent<TextMesh>();
            mesh.text = text;
            mesh.fontSize = 42;
            mesh.characterSize = size * .36f;
            mesh.anchor = TextAnchor.MiddleCenter;
            mesh.alignment = TextAlignment.Center;
            mesh.color = color;
        }

        private Material Tone(Color color, Surface surface = Surface.Steel)
        {
            var key = (color, surface);
            if (palette.TryGetValue(key, out Material material)) return material;
            Shader shader = surface == Surface.Core ? coreShader : surface == Surface.Glow ? geometryShader :
                surface == Surface.Smoke ? smokeShader : surface == Surface.Backdrop ? backdropShader :
                surface == Surface.ShaftLight ? shaftLightShader : workshopShader;
            if (shader == null) shader = Shader.Find("Standard");
            material = new Material(shader) { color = color };
            if (surface == Surface.Backdrop) material.mainTexture = shaftPanorama;
            if (surface == Surface.Steel || surface == Surface.Plate)
            {
                material.SetFloat("_Metallic", surface == Surface.Steel ? .18f : .035f);
                material.SetFloat("_Glossiness", surface == Surface.Steel ? .38f : .47f);
            }
            palette.Add(key, material);
            return material;
        }

        private static Color PoleColor(int charge) => charge == 0 ? Gold : charge > 0 ? Positive : Negative;

        private void LateUpdate()
        {
            ResizeViews();
            float side = phase == Phase.Run ? 1 : 0;
            if (phase == Phase.Tremor)
            {
                float t = Time.unscaledTime - tremorAt;
                door.localPosition = new Vector3(CollapseCourse.LabDoorX,
                    CollapseCourse.LabDoorHeight * .5f + Mathf.Max(course.LabDoorLift, Mathf.Min(4.8f, t * 3.1f)));
                side = Mathf.SmoothStep(0, 1, Mathf.Clamp01(t / 2.6f));
            }
            else if (phase == Phase.Lab)
            {
                door.localPosition = new Vector3(CollapseCourse.LabDoorX,
                    CollapseCourse.LabDoorHeight * .5f + course.LabDoorLift);
            }
            piston.localPosition = new Vector3(CollapseCourse.PistonX, .39f, course.PistonDepth);
            relayField.gameObject.SetActive(course.RelayOpen);
            receiver.sharedMaterial = Tone(course.RelayOpen ? Mint : Gold, Surface.Glow);
            for (int i = 0; i < views.Length; i++)
            {
                CollapseCourse.Ball ball = course.Balls[i];
                Vector3 at = ball.Center;
                bodies[i].localPosition = at;
                cores[i].sharedMaterial = Tone(PoleColor(ball.VisibleCharge), Surface.Core);
                float direction = ball.SurfaceNormal.y;
                float squeeze = ball.Power * .19f + ball.Landing * .22f;
                shells[i].localScale = new Vector3(1 + squeeze * .68f, 1 - squeeze, 1);
                shells[i].localPosition = new Vector3(0, -direction * squeeze * .22f);
                rolling[i].localRotation = ball.Roll;
                PlaceContactShadow(contactShadows[i], ball);
                AnimateParticles(i, ball);
                Vector3 aim = platforms.TransformPoint(new Vector3(at.x + Mathf.Lerp(3.45f, 2.68f, side),
                    Mathf.Clamp(at.y, -1, 4) * .4f + Mathf.Lerp(.28f, .91f, side),
                    Mathf.Lerp(Mathf.Clamp(at.z, -4.1f, 4.1f) * .76f, 0, side)));
                if (phase == Phase.Tremor)
                    aim += (Vector3) (new Vector2(Mathf.Sin(Time.unscaledTime * 44), Mathf.Cos(Time.unscaledTime * 53)) * .13f);
                lookAt[i] = snappedCameras
                    ? Vector3.Lerp(lookAt[i], aim, 1 - Mathf.Exp(-8 * Time.unscaledDeltaTime)) : aim;
                AimCamera(views[i], lookAt[i], side);
            }
            snappedCameras = true;
            UpdateElectricalDamage();
            UpdateChamberArt();
        }

        private static void PlaceContactShadow(Transform shadow, CollapseCourse.Ball ball)
        {
            if (ball.RailIndex >= 0)
            {
                CollapseCourse.Rail rail = CollapseCourse.Rails[ball.RailIndex];
                shadow.gameObject.SetActive(true);
                shadow.localPosition = new Vector3(ball.Position.x, rail.Height + rail.Normal * .021f, ball.Depth);
                shadow.localScale = new Vector3(1.13f, .99f, 1);
                return;
            }
            shadow.gameObject.SetActive(false);
        }

        private static void AimCamera(Camera view, Vector3 aim, float side)
        {
            // Keep the focus plane at a comparable size as perspective flattens.
            Vector3 lab = new Vector3(3.8f, 11.5f, -13.9f);
            Vector3 sideView = new Vector3(0, 1.34f, -lab.magnitude);
            view.transform.position = aim + Vector3.Lerp(lab, sideView, side);
            view.transform.LookAt(aim);
            float aspect = (float)view.pixelWidth / Mathf.Max(1, view.pixelHeight);
            float halfHeight = Mathf.Tan(view.fieldOfView * Mathf.Deg2Rad * .5f) * lab.magnitude;
            float near = view.nearClipPlane, far = view.farClipPlane;
            Matrix4x4 projection = Matrix4x4.Perspective(view.fieldOfView, aspect, near, far);
            Matrix4x4 parallel = Matrix4x4.Ortho(-halfHeight * aspect, halfHeight * aspect,
                -halfHeight, halfHeight, near, far);
            // Normalize the parallel W so both projections have the same scale at the focal plane.
            for (int i = 0; i < 16; i++)
                projection[i] = Mathf.Lerp(projection[i], parallel[i] * lab.magnitude, side);
            view.projectionMatrix = projection;
        }

        private void ResizeViews()
        {
            int width = Mathf.Max(1, Screen.width / 2), height = Mathf.Max(1, Screen.height);
            if (screens[0] != null && screens[0].width == width && screens[0].height == height) return;
            for (int i = 0; i < views.Length; i++)
            {
                if (screens[i] != null)
                {
                    views[i].targetTexture = null;
                    screens[i].Release();
                    Destroy(screens[i]);
                }
                screens[i] = new RenderTexture(width, height, 24, RenderTextureFormat.DefaultHDR)
                    { name = "Split-screen viewport " + (i + 1) };
                views[i].targetTexture = screens[i];
            }
        }

        private void AnimateParticles(int index, CollapseCourse.Ball ball)
        {
            bool pulsing = ball.Pulse > 0;
            if (pulsing && !wasPulsing[index]) burst[index] = .36f;
            wasPulsing[index] = pulsing;
            burst[index] = Mathf.Max(0, burst[index] - Time.unscaledDeltaTime);
            float discharge = 1 - burst[index] / .36f;
            int count = sparks.GetLength(1);
            Quaternion swirl = Quaternion.AngleAxis(Time.unscaledTime * 148f + index * 33f, new Vector3(.38f, .74f, .55f));
            for (int i = 0; i < count; i++)
            {
                Transform spark = sparks[index, i];
                bool visible = ball.Charging && i < 9 + ball.Power * (count - 8) || burst[index] > 0;
                spark.gameObject.SetActive(visible);
                if (!visible) continue;
                int slot = i * 11 % count;
                float latitude = (slot + .5f) * 2 / count - 1;
                float horizontal = Mathf.Sqrt(1 - latitude * latitude);
                float orbit = slot * 2.39996f;
                Vector3 direction = new Vector3(Mathf.Cos(orbit) * horizontal, latitude, Mathf.Sin(orbit) * horizontal);
                float variation = .89f + .19f * Mathf.Sin(slot * 8.9f + Time.unscaledTime * 7.2f);
                float radius = ball.Charging ? Mathf.Lerp(1.18f, .64f, ball.Power) :
                    discharge < .25f ? Mathf.Lerp(.67f, .16f, discharge / .25f) : .24f + discharge * 1.47f;
                spark.localPosition = swirl * direction * (radius * variation);
                spark.localScale = Vector3.one * (ball.Charging ? .047f + ball.Power * .061f : .13f * (1 - discharge));
                spark.GetComponent<Renderer>().sharedMaterial = Tone(PoleColor(pulsing ? ball.VisibleCharge : -ball.Charge), Surface.Glow);
            }
        }

        private string Local(string chinese, string english) => font != null ? chinese : english;

        private void OnGUI()
        {
            if (views[0] == null) return;
            if (titleStyle == null)
            {
                titleStyle = FacilityConsole.TextStyle(font, 24, Color.white, FontStyle.Bold);
                textStyle = FacilityConsole.TextStyle(font, 17, Color.white, FontStyle.Bold, TextAnchor.MiddleCenter);
                controlStyle = FacilityConsole.TextStyle(font, 13, new Color32(180, 209, 221, 255));
                bubbleStyle = FacilityConsole.TextStyle(font, 15, Ink, FontStyle.Bold, TextAnchor.MiddleCenter);
                bubbleStyle.wordWrap = true;
            }
            float half = Screen.width / 2f;
            for (int i = 0; i < screens.Length; i++)
                if (screens[i] != null)
                    GUI.DrawTexture(new Rect(half * i, 0, half, Screen.height), screens[i], ScaleMode.StretchToFill, false);
            FacilityConsole.Fill(new Rect(half - 2, 0, 4, Screen.height), Ink);
            for (int i = 0; i < 2; i++) DrawHud(i, half);
            if (guide >= 0 && course.Fault == null)
                Banner(Screen.height - 101, Local(Guides[guide].Chinese, Guides[guide].English), Mint);
            else if (course.Fault != null)
                Banner(Screen.height * .44f, Local(course.Fault + "  [R]", "Rail lost. Press R to retry"), Positive);
            else if (course.Finished)
                Banner(Screen.height * .44f, Local("两球抵达出口  ·  R 重玩 / Esc 返回", "Both spheres reached the exit  ·  R Replay / Esc Menu"), Mint);
        }

        private void DrawHud(int index, float half)
        {
            float x = half * index;
            CollapseCourse.Ball ball = course.Balls[index];
            Color charge = PoleColor(ball.VisibleCharge);
            string zone = phase == Phase.Lab ? Local("实验区", "Experiment zone") :
                phase == Phase.Tremor ? Local("地震", "Earthquake") : Local("断层滑行", "Collapse run");
            FacilityConsole.Fill(new Rect(x, 0, half, 71), new Color(.035f, .065f, .10f, .88f));
            FacilityConsole.Fill(new Rect(x + 14, 15, 4, 43), charge);
            GUI.Label(new Rect(x + 25, 12, half - 46, 28),
                (index == 0 ? "A  " : "B  ") + zone + (ball.VisibleCharge > 0 ? "   +" : "   −"), titleStyle);
            string controls = index == 0
                ? Local(phase == Phase.Lab ? "WASD 移动    Q 切极    空格 蓄力" : "A / D 移动    Q 切极    空格 蓄力",
                    phase == Phase.Lab ? "WASD Move    Q Flip    Space Charge" : "A / D Move    Q Flip    Space Charge")
                : Local(phase == Phase.Lab ? "方向键移动    右 Shift 切极    右 Ctrl 蓄力" : "← / → 移动    右 Shift 切极    右 Ctrl 蓄力",
                    phase == Phase.Lab ? "Arrows Move    R Shift Flip    R Ctrl Charge" : "← / → Move    R Shift Flip    R Ctrl Charge");
            GUI.Label(new Rect(x + 25, 44, half - 36, 20), controls, controlStyle);
            if (phase == Phase.Lab) DrawLabNote(index, ball, x, half);
            if (ball.Charging)
            {
                FacilityConsole.Fill(new Rect(x + 15, 71, half - 30, 3), Frame);
                FacilityConsole.Fill(new Rect(x + 15, 71, (half - 30) * ball.Power, 3), PoleColor(-ball.Charge));
            }
            if (Time.unscaledTime >= dialogueUntil || half < 155) return;
            Vector3 viewport = views[index].WorldToViewportPoint(bodies[speaker].position);
            if (viewport.z <= 0) return;
            Vector2 position = new Vector2(x + half * viewport.x, Screen.height * viewport.y);
            if (position.x < x || position.x > x + half || position.y < 40 || position.y > Screen.height - 92) return;
            float width = Mathf.Min(310, half - 22);
            var box = new Rect(Mathf.Clamp(position.x - width * .5f, x + 10, x + half - width - 10),
                Mathf.Max(75, Screen.height - position.y - 89), width, 52);
            FacilityConsole.Fill(box, new Color32(224, 240, 244, 255));
            FacilityConsole.Fill(new Rect(Mathf.Clamp(position.x, box.x + 4, box.xMax - 13), box.yMax - 1, 8, 9),
                new Color32(224, 240, 244, 255));
            GUI.Label(box, Local(dialogue, dialogueEnglish), bubbleStyle);
        }

        private void DrawLabNote(int index, CollapseCourse.Ball ball, float x, float half)
        {
            int slot = LabStationAt(ball);
            if (slot < 0)
            {
                if (ball.Position.x > -5 && !AtDoor(ball))
                {
                    var exit = new Rect(x + 13, Screen.height - 54, Mathf.Min(half - 26, 334), 33);
                    FacilityConsole.Fill(exit, new Color(.035f, .07f, .115f, .93f));
                    GUI.Label(new Rect(exit.x + 11, exit.y + 6, exit.width - 20, 23),
                        Local("往中间走，两球在门口汇合", "Meet the other sphere in the center doorway"), controlStyle);
                }
                return;
            }
            var station = LabStations[slot];
            string key = index == 0 ? "E" : "/";
            bool expanded = openNotes[index] == slot;
            float width = Mathf.Min(half - 26, 438);
            float height = expanded ? 138 : 34;
            var card = new Rect(x + 13, Screen.height - height - 21, width, height);
            FacilityConsole.Fill(card, new Color(.035f, .07f, .115f, .95f));
            FacilityConsole.Fill(new Rect(card.x, card.y, card.width, 2), Electric);
            GUI.Label(new Rect(card.x + 12, card.y + 6, width - 20, 25),
                Local(station.Title, station.English) +
                (expanded ? Local("  ·  关闭 ", "  ·  Close ") : Local("  ·  查看 ", "  ·  Read ")) + key,
                controlStyle);
            if (!expanded) return;
            var copy = new Rect(card.x + 12, card.y + 34, width - 24, height - 43);
            GUIStyle style = noteStyle ??= new GUIStyle(controlStyle) { wordWrap = true };
            GUI.Label(copy, Local(station.Body, station.EnglishBody), style);
        }

        private GUIStyle noteStyle;

        private void Banner(float y, string label, Color mark)
        {
            float width = Mathf.Min(Screen.width - 30, 575);
            var panel = new Rect((Screen.width - width) * .5f, y, width, 45);
            FacilityConsole.Fill(panel, Ink);
            FacilityConsole.Fill(new Rect(panel.x, panel.y, panel.width, 2), mark);
            GUI.Label(panel, label, textStyle);
        }

        private void DisposePresentation()
        {
            Camera.onPreCull -= OffsetBackground;
            Camera.onPostRender -= ResetBackground;
            foreach (RenderTexture screen in screens)
            {
                if (screen == null) continue;
                screen.Release();
                Destroy(screen);
            }
            if (bandMesh != null) Destroy(bandMesh);
            foreach (Material material in palette.Values) Destroy(material);
        }
    }
}
