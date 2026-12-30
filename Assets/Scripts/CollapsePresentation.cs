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
        private readonly Light[] coreLights = new Light[2];
        private readonly Camera[] views = new Camera[2];
        private readonly CollapseCameraFinish[] cameraFinishes = new CollapseCameraFinish[2];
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
        private bool inspectLuminance;
        [SerializeField] private Shader geometryShader, workshopShader, coreShader, smokeShader, finishShader;
        [SerializeField] private Shader backdropShader, shaftLightShader;
        [SerializeField] private Texture2D shaftPanorama;

        private void CreatePresentation()
        {
            platforms = Child("Laboratory and broken decks", transform);
            gameObject.AddComponent<AudioListener>();
            LoadKit();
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
                cameraFinishes[i] = view.gameObject.AddComponent<CollapseCameraFinish>();
                cameraFinishes[i].Configure(finishShader);
                views[i] = view;

                bodies[i] = Child(i == 0 ? "Sphere A" : "Sphere B", platforms);
                shells[i] = Child("Deforming shell", bodies[i]);
                rolling[i] = Child("Rolling armored shell", shells[i]);
                cores[i] = Shape(PrimitiveType.Sphere, "Charged core", rolling[i], Vector3.zero,
                    Vector3.one * .84f, i == 0 ? Positive : Negative, Surface.Core).GetComponent<Renderer>();
                BuildCoreBands(rolling[i]);
                coreLights[i] = CollapseCameraFinish.CoreLight(bodies[i], 2.35f);
                contactShadows[i] = Shape(PrimitiveType.Quad, "Ball contact shade", platforms, Vector3.zero,
                    Vector3.one, new Color32(2, 9, 15, 111), Surface.Smoke);
                contactShadows[i].localRotation = Quaternion.Euler(90, 0, 0);
                for (int j = 0; j < sparks.GetLength(1); j++)
                    sparks[i, j] = Shape(PrimitiveType.Sphere, "Charge particle", bodies[i], Vector3.zero,
                        Vector3.one * .09f, Color.white, Surface.Glow);
                BuildLifeEffects(i);
            }

            BuildExperimentRoom();
            DrawRail(new CollapseCourse.Rail(0, CollapseCourse.Rails[0].End, 0, 0));
            for (int i = 1; i <= CollapseCourse.FarRail; i++)
            {
                CollapseCourse.Rail rail = CollapseCourse.Rails[i];
                if (rail.End < 0) BuildLabRail(rail);
                else DrawRail(rail);
            }
            DrawRail(CollapseCourse.Rails[CollapseCourse.RelayDeck]);
            BuildFoundryLayers();
            foreach (var guard in CollapseCourse.Guards) BuildGuard(guard.Rail, guard.From, guard.To);
            door = Child("Transition door", platforms);
            door.localPosition = new Vector3(CollapseCourse.LabDoorX, CollapseCourse.LabDoorHeight * .5f);
            BuildLabExit();

            BuildLaserAssembly();
            piston = BuildPistonAssembly();

            DrawField("Practice field", CollapseCourse.LabFieldStart, CollapseCourse.LabFieldEnd, true);
            DrawField("Deflection field", CollapseCourse.TurnFieldStart, CollapseCourse.TurnFieldEnd, true);
            relayField = DrawField("Receiver lift field", CollapseCourse.GapStart - .4f, CollapseCourse.FarBank + 2.5f, false);
            receiver = Tile("Relay receiver", platforms, CollapseCourse.Receiver, .003f, -.32f,
                CollapseCourse.ReceiverWidth, .014f, Gold, 2.5f, Surface.Glow).GetComponent<Renderer>();
            ResizeViews();
        }

        private void DrawRail(CollapseCourse.Rail rail)
        {
            BuildTrackSlice(platforms, rail, rail.Start, rail.End, BluedSteel);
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
            if (surface == Surface.Core)
            {
                material.SetFloat("_EmissionGain", .98f);
                material.SetFloat("_Glossiness", .52f);
            }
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
            UpdateExtendedRoute();
            UpdateExitLights();
            float side = phase == Phase.Run ? 1 : 0;
            if (phase == Phase.Tremor)
            {
                float t = Time.unscaledTime - tremorAt;
                door.localPosition = new Vector3(CollapseCourse.LabDoorX,
                    CollapseCourse.LabDoorHeight * .5f + Mathf.Max(course.LabDoorLift, Mathf.Min(4.8f, t * 3.1f)));
                side = Mathf.SmoothStep(0, 1, (t - .35f) / (TremorDuration - .46f));
            }
            else if (phase == Phase.Lab)
            {
                door.localPosition = new Vector3(CollapseCourse.LabDoorX,
                    CollapseCourse.LabDoorHeight * .5f + course.LabDoorLift);
            }
            piston.localPosition = new Vector3(CollapseCourse.PistonX, .39f, course.PistonDepth);
            UpdateMechanismSignals();
            relayField.gameObject.SetActive(course.RelayOpen);
            receiver.sharedMaterial = Tone(course.RelayOpen ? Mint : Gold, Surface.Glow);
            for (int i = 0; i < views.Length; i++)
            {
                CollapseCourse.Ball ball = course.Balls[i];
                Vector3 at = PlayerFocus(i);
                bodies[i].gameObject.SetActive(ball.InPlay);
                bodies[i].localPosition = ball.Center;

                coreLights[i].color = PoleColor(ball.VisibleCharge);
                cores[i].sharedMaterial = Tone(PoleColor(ball.VisibleCharge), Surface.Core);
                float direction = ball.SurfaceNormal.y;
                float squeeze = ball.Power * .19f + ball.Landing * .22f;
                float spread = 1 + squeeze * .56f;
                shells[i].localScale = new Vector3(spread, 1 - squeeze, spread)*Mathf.SmoothStep(1,.08f,ball.ReformDelay*4);
                shells[i].localPosition = new Vector3(0, -direction * squeeze * CollapseCourse.Radius);
                rolling[i].localRotation = ball.Roll;
                if (ball.InPlay)
                {
                    PlaceContactShadow(contactShadows[i], ball);
                    AnimateParticles(i, ball);
                }
                else contactShadows[i].gameObject.SetActive(false);
                float ahead = Mathf.Lerp(2.5f,3.8f,Mathf.InverseLerp(4,14,at.x)) + Mathf.Clamp((ball.Velocity.x - 5.2f) * .17f, -.30f, .80f);
                Vector3 aim = platforms.TransformPoint(new Vector3(at.x + Mathf.Lerp(3.45f, ahead, side),
                    Mathf.Clamp(at.y, -1, 4) * .4f + Mathf.Lerp(.28f, .91f, side),
                    Mathf.Lerp(Mathf.Clamp(at.z, -4.1f, 4.1f) * .76f, 0, side)));
                if (phase == Phase.Tremor && !reducedShake)
                {
                    float time = Time.unscaledTime - tremorAt;
                    float impact = Mathf.Clamp01((time - .31f) * 5) * Mathf.Clamp01((1.66f - time) * 2);
                    aim += (Vector3)(new Vector2(Mathf.Sin(time * 44), Mathf.Cos(time * 53)) * (.105f * impact));
                }
                lookAt[i] = snappedCameras
                    ? Vector3.Lerp(lookAt[i], aim, 1 - Mathf.Exp(-8 * Time.unscaledDeltaTime)) : aim;
                AimCamera(views[i], lookAt[i], side);
            }
            for(int i=0;i<2;i++)DrawLifeEffects(i,course.Balls[i]);
            snappedCameras = true;
            DrawRace();
            AnimateAssemblies();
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
            halfHeight = Mathf.Lerp(halfHeight,9.8f/aspect,side);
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
                bool visible = !inspectLuminance &&
                    (ball.Charging && i < 9 + ball.Power * (count - 8) || burst[index] > 0);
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

        private void SetInspection(bool enabled)
        {
            inspectLuminance = enabled;
            foreach (CollapseCameraFinish finish in cameraFinishes) finish.InspectLuminance(enabled);
        }

        private string Local(string chinese, string english) => font != null ? chinese : english;

        TransitInk cockpit;
        private void OnGUI()
        {
            if (views[0] == null) return;
            cockpit??=new TransitInk(font);
            if (titleStyle == null)
            {
                titleStyle = FacilityConsole.TextStyle(font, 19, Color.white, FontStyle.Bold);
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
            if (course.WipeLeft > 0)
                Banner(Screen.height * .44f, Local("双球断线 · 恢复至安全轨", "Both spheres offline · Restoring checkpoint"), Positive);
            else if(course.Ceremony>0)
                Banner(Screen.height*.31f,course.Crown==3?"平分 · 双冠":course.Crown==1?"A 获得金冠":"B 获得金冠",Mint);
            else if (course.Finished){
                Banner(Screen.height*.44f-50,Local("02   断层滑行 · 接力完成","02   Relay complete"),Mint);
                Banner(Screen.height*.44f,$"A   {course.Balls[0].Score:D5}          B   {course.Balls[1].Score:D5}",Mint);
                Banner(Screen.height * .44f+50, Application.CanStreamedLevelBeLoaded(DetachPodRun.SceneName)
                    ? Local("Enter 进入双仓电磁车 / R 重玩 / Esc 返回",
                        "Enter Magnet Rover / R Replay / Esc Menu")
                    : Local("两球抵达出口  ·  R 重玩 / Esc 返回", "Both spheres reached the exit  ·  R Replay / Esc Menu"), Mint);
            }
        }

        private void DrawHud(int index, float half)
        {
            float x = half * index;
            CollapseCourse.Ball ball = course.Balls[index];
            Color charge = PoleColor(ball.VisibleCharge);
            string zone = phase == Phase.Lab ? Local("02   断层滑行 · 实验区", "02   Collapse · Lab") :
                phase == Phase.Tremor ? Local("地震", "Earthquake") : Local("断层滑行", "Collapse run");
            if (phase == Phase.Run && wingByCam[index] >= 0)
            {
                var wing = CollapseCourse.Wings[wingByCam[index]];
                zone = Local(wing.Chinese, wing.English);
            }
            var glass=new Color32(2,11,23,252);
            TransitInk.Shade(new Rect(x,0,half,86),glass);
            TransitInk.Disc(x+46,42,23,glass);
            TransitInk.Dial(x+46,42,40,charge,Time.unscaledTime*14);
            cockpit.Type((index==0?"A":"B")+(ball.VisibleCharge>0?" +":" −"),x+22,20,48,44,17,Color.white,1);
            TransitInk.Line(x+79,43,x+half-58,43,Color.white);
            TransitInk.Line(x+half-58,43,x+half-34,67,Color.white);
            TransitInk.Ring(x+half-32,69,6,charge);
            TransitInk.Disc(x+half-32,69,2,Color.white);
            TransitInk.Hatches(x+half-92,34,6,charge);
            cockpit.Type(zone,x+85,10,half-169,32,18,Color.white,0,true,true);
            if (phase == Phase.Run && !ball.InPlay)
            {
                if (course.WipeLeft <= 0) DrawLifeHud(index, ball, x, half);
                DrawIdentity(index, x, half);
                return;
            }
            string controls = index == 0
                ? Local(phase == Phase.Lab ? "WASD 移动    Q 切极    空格 蓄力" : "A / D 移动    Q 切极    空格 蓄力",
                    phase == Phase.Lab ? "WASD Move    Q Flip    Space Charge" : "A / D Move    Q Flip    Space Charge")
                : Local(phase == Phase.Lab ? "方向键移动    右 Shift 切极    右 Ctrl 蓄力" : "← / → 移动    右 Shift 切极    右 Ctrl 蓄力",
                    phase == Phase.Lab ? "Arrows Move    R Shift Flip    R Ctrl Charge" : "← / → Move    R Shift Flip    R Ctrl Charge");
            if(phase==Phase.Run){controls=RaceHud(ball); DrawMeter(index,x,half);}
            cockpit.Type(controls,x+85,45,half-107,24,half<525?11:14,Color.white,0,true,true);
            if (half >= 550)
                GUI.Label(new Rect(x + half - 235, 15, 136, 21),
                    Local(quiet ? "M 已静音" : reducedShake ? "F3 减少晃动" : "F3 减晃 · M 静音",
                        quiet ? "M Muted" : reducedShake ? "F3 Steady camera" : "F3 Steady · M Mute"), controlStyle);
            DrawIdentity(index, x, half);
            if (phase == Phase.Lab) DrawLabNote(index, ball, x, half);
            if (phase == Phase.Run && course.Fault == null && !course.Finished)
            {
                DrawPersonalGuide(index, ball, x, half);
                DrawLifeHud(index, ball, x, half);
            }
            if (ball.Charging)
            {
                int ticks=Mathf.FloorToInt((half-130)/7);
                TransitInk.Hatches(x+83,70,ticks,Frame,7,9);
                TransitInk.Hatches(x+83,70,Mathf.RoundToInt(ticks*ball.Power),PoleColor(-ball.Charge),7,9);
            }
            if (Time.unscaledTime >= dialogueUntil || half < 155) return;
            Vector3 viewport = views[index].WorldToViewportPoint(bodies[speaker].position);
            Vector2 position = new Vector2(x + half * viewport.x, Screen.height * viewport.y);
            float width = Mathf.Min(260, half - 22);
            string line = Local(dialogue, dialogueEnglish);
            if (viewport.z <= 0 || position.x < x || position.x > x + half || position.y < 40 || position.y > Screen.height - 92)
            {
                var edge = new Rect(position.x > x + half / 2 ? x + half - width - 12 : x + 12, 83, width, 43);
                FacilityConsole.Fill(edge, new Color32(224, 240, 244, 255));
                GUI.Label(edge, (speaker == 0 ? "A   " : "B   ") + line, bubbleStyle);
                return;
            }
            var box = new Rect(Mathf.Clamp(position.x - width*.5f, x + 10, x + half - width - 10),
                Mathf.Max(81, Screen.height - position.y - 113),width,40);
            FacilityConsole.Fill(box,new Color32(3,16,23,228));
            bubbleStyle.normal.textColor=Color.white;
            GUI.Label(box,line,bubbleStyle);
            bubbleStyle.normal.textColor=Ink;
            TransitInk.Hatches(box.x,box.y-8,7,charge);
            TransitInk.Line(box.x,box.yMax,box.xMax,box.yMax,Color.white);
            float tx=position.x,ty=Screen.height-position.y-22;
            TransitInk.Line(tx-25,box.yMax,tx,ty,Color.white);
            TransitInk.Ring(tx,ty,5,Color.white);
            TransitInk.Disc(tx,ty,2,charge);
        }

        private void DrawIdentity(int index, float x, float half)
        {
            for (int player = 0; player < bodies.Length; player++)
            {
                if (!course.Balls[player].InPlay) continue;
                Vector3 at = views[index].WorldToViewportPoint(bodies[player].position);
                if (at.z <= 0 || at.x < .06f || at.x > .94f || at.y < .14f || at.y > .86f) continue;
                if((course.Crown & (1<<player))!=0 && phase==Phase.Run) DrawCrown(x+at.x*half,(1-at.y)*Screen.height-64);
                float u=x+at.x*half, v=(1-at.y)*Screen.height+15;
                var other=views[index].WorldToViewportPoint(bodies[1-player].position);
                int side=at.x<other.x || (Mathf.Approximately(at.x,other.x) && player==0)?-1:1;
                if(u+side*96<x || u+side*96>x+half)side*=-1;
                float y=v+28+(player==index?0:23);
                float left=u+side*25-(side<0?58:0);
                var hue=PoleColor(course.Balls[player].VisibleCharge);
                TransitInk.Line(u,v,u+side*25,y,Color.black,2.3f);
                TransitInk.Line(u,v,u+side*25,y,Color.white);
                TransitInk.Disc(u,v,4,hue);
                TransitInk.Box(left,y-12,58,24,new Color32(3,16,25,238));
                TransitInk.Box(left,y+11,58,2,hue);
                cockpit.Type((player==0?"A":"B")+(course.Balls[player].VisibleCharge>0?"   +":"   −"),left,y-12,58,24,15,Color.white,1);
            }
        }

        private void DrawPersonalGuide(int index, CollapseCourse.Ball ball, float x, float half)
        {
            string hint = RelayPrompt(index, ball);
            if (Time.unscaledTime < guardUntil[index])
                hint = Local("挡板内 · 等出口再切极", "Containment guard · Flip after the exit");
            int active = guide[index];
            if (hint == null && active >= 0)
            {
                hint = active switch
                {
                    0 => ball.Charge < 0 ? Local("保持 −，吸住正上轨", "Stay − to catch the positive upper rail")
                        : Local("切成 −，吸住正上轨", "Flip to − to catch the positive upper rail"),
                    1 => ball.Charge > 0 ? Local("保持 +，落到负下轨", "Stay + to land on the negative lower rail")
                        : Local("切成 +，落到负下轨", "Flip to + to land on the negative lower rail"),
                    4 => course.PistonBlocks ? Local("活塞已伸出 · 等它收回或蓄力跳过", "Piston extended · Wait or jump")
                        : Local("活塞已收回 · 可沿轨通过", "Piston retracted · Rail clear"),
                    5 => ball.Charge > 0 ? Local("保持 +，蓄力进入电磁场", "Stay + and launch into the field")
                        : Local("切成 +，蓄力进入电磁场", "Flip to + and launch into the field"),
                    6 => ball.Charge < 0 ? Local("保持 −，落到正下轨", "Stay − to catch the positive lower rail")
                        : Local("切成 −，落到正下轨", "Flip to − to catch the positive lower rail"),
                    _ => Local(Guides[active].Chinese, Guides[active].English)
                };
            }
            if (hint == null && ball.RailIndex >= 0 && CollapseCourse.Rails[ball.RailIndex].Normal < 0)
                foreach (var ram in CollapseCourse.ExtraRams)
                {
                    float distance = ram.X - ball.Position.x;
                    if (!ram.Upper || distance < .2f || distance > 8.8f) continue;
                    float arrival = course.Time + distance / Mathf.Max(3, ball.Velocity.x);
                    hint = CollapseCourse.PistonIsExtended(ram.Depth(arrival))
                        ? Local("预计冲头伸出 · 向下弹开", "Ram extended on arrival · Kick down")
                        : Local("预计冲头收回 · 保持吸附", "Ram retracted on arrival · Stay attached");
                    break;
                }
            hint=RaceHint(ball) ?? hint;
            if (hint == null) return;
            var box = new Rect(x + 14, Screen.height - 64, half - 28, 44);
            FacilityConsole.Panel(box, true);
            FacilityConsole.Fill(new Rect(box.x + 7, box.y + 7, 3, 30), Mint);
            GUI.Label(box, hint, textStyle);
        }

        private string RelayPrompt(int player, CollapseCourse.Ball ball)
        {
            float x = ball.Position.x;
            if (x < CollapseCourse.FinalApproach + 6) return null;
            var partner = course.Balls[1 - player];
            if (ball.Returning) return Local("接力中断 · 返回助跑段", "Relay interrupted · Returning to launch track");
            if (!partner.InPlay && !course.RelayOpen && !course.RelayUsed && x >= CollapseCourse.GapStart - 23)
                return Local("助跑区已制动 · 等队友重组", "Runway brake engaged · Wait for your partner");
            if (ball.Waiting) return Local("制动已闭合 · 等队友落上接收带", "Brake latched · Wait for your partner to land");
            if (course.RelayOpen)
                return x < CollapseCourse.FarBank
                    ? (ball.Charge < 0 ? Local("接收台通电 · 保持 − 横渡", "Receiver online · Stay − to cross")
                        : Local("接收台通电 · 切成 − 横渡", "Receiver online · Flip to − to cross"))
                    : Local("接收台已接通 · 等另一颗球到岸", "Receiver online · Wait for the other sphere");
            if (course.RelayUsed) return Local("借力成功 · 吸附接收带", "Boost confirmed · Catch the receiver rail");
            if (ball.Charge > 0 && x < CollapseCourse.FinalApproach + 14)
                return Local("前方是正轨 · 切成 −", "Positive rail ahead · Flip to −");
            if (x < CollapseCourse.GapStart - 12) return null;
            if (x <= partner.Position.x) return Local("保持 −，跟住前球 · 留出约一球距离",
                "Stay − and follow the lead sphere · Leave about one sphere between you");
            if (ball.Charge != partner.Charge) return Local("先把两球调成同号", "Match your partner's polarity");
            if (!CollapseCourse.RelayAligned(ball, partner)) return Local("调整速度 · 让队友跟近", "Adjust speed to bring your partner closer");
            float predicted = x + .15f * (ball.Velocity.x + Mathf.Lerp(.35f, 1.45f, ball.Power));
            return ball.Charging && predicted >= CollapseCourse.RelayEntry && predicted <= CollapseCourse.RelayExit
                ? Local("距离合适 · 现在松开蓄力键", "Spacing aligned · Release now")
                : Local("临近断层时蓄力 · 对齐边缘释放", "Charge near the fault · Release at the edge");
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
            foreach(var mesh in parts.Values)Destroy(mesh);
            foreach(var material in finishes.Values)Destroy(material);
            foreach(var mat in effects.Values)Destroy(mat);
            if (bandMesh != null) Destroy(bandMesh);
            foreach (Material material in palette.Values) Destroy(material);
        }
    }
}
