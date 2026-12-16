using UnityEngine;
using UnityEngine.Rendering;

namespace PolarityFacility
{
    // 小关二《脱轨舱》程序化美术与场景：船体 / 槽位 / 闸 / 墙 / 终点门 / 障碍 / 道具 /
    // 背景层 / 6 段环境包（灯、雾、色调、镜头）。全部几何体运行时生成，无外部模型。
    public sealed partial class DetachPodRun
    {
        private static readonly Color InkColor = new Color32(10, 17, 26, 255);
        private static readonly Color PosColor = new Color32(255, 36, 71, 255);
        private static readonly Color NegColor = new Color32(41, 132, 255, 255);
        private static readonly Color ChargeColor = new Color32(73, 210, 255, 255);
        private static readonly Color SteerColor = new Color32(232, 163, 63, 255);
        private static readonly Color CannonColor = new Color32(186, 124, 255, 255);
        private static readonly Color WarnColor = new Color32(255, 86, 102, 255);
        private static readonly Color MintColor = new Color32(93, 237, 188, 255);
        private static readonly Color DeckColor = new Color32(58, 74, 88, 255);
        private static readonly Color EdgeColor = new Color32(96, 118, 132, 255);
        private static readonly Color SpineColor = new Color32(36, 47, 58, 255);

        // 6 段环境包：环境光 / 雾 / 主光颜色 / 主光强度
        private static readonly Color[] ZoneAmbient =
        {
            new Color(.62f, .70f, .82f), new Color(.56f, .76f, .82f), new Color(.78f, .66f, .54f),
            new Color(.68f, .62f, .86f), new Color(.48f, .56f, .70f), new Color(.50f, .54f, .64f)
        };
        private static readonly Color[] ZoneFog =
        {
            new Color(.10f, .15f, .22f), new Color(.08f, .16f, .20f), new Color(.20f, .15f, .11f),
            new Color(.15f, .11f, .22f), new Color(.09f, .11f, .16f), new Color(.07f, .08f, .10f)
        };
        private static readonly Color[] ZoneKeyColor =
        {
            new Color(1f, .95f, .85f), new Color(.76f, .96f, 1f), new Color(1f, .86f, .64f),
            new Color(.92f, .82f, 1f), new Color(.68f, .82f, 1f), new Color(1f, .88f, .74f)
        };
        private static readonly float[] ZoneKeyIntensity = { 1.4f, 1.35f, 1.4f, 1.45f, 1.2f, 1.3f };

        private Camera view;
        private Light keyLight;
        private Transform ship;
        private readonly Transform[] ballBodies = new Transform[2];
        private readonly Renderer[] ballRenderers = new Renderer[2];
        private readonly float[] ballRoll = new float[2];
        private readonly Vector2[] ballPrev = new Vector2[2];
        private readonly Renderer[,] slotPads = new Renderer[2, 3];
        private readonly Renderer[,] slotCores = new Renderer[2, 3];
        private readonly Renderer[,] wallSlabs = new Renderer[WallCount, 2];
        private readonly Renderer[] wallFrames = new Renderer[WallCount];
        private readonly Transform[,] wallLabels = new Transform[WallCount, 2];
        private readonly Transform[] crackBodies = new Transform[CrackCount];
        private readonly Transform[] batteryBodies = new Transform[BatteryCount];
        private Renderer engineGlow;
        private float shipTilt, currentFov = 46f;
        private Color ambientColor, fogColor, keyColor = Color.white;
        private float keyIntensity = 1f, fogEnd = 76f;

        private static int WallCount => DetachPodCourse.WallSpecs.Length;
        private static int CrackCount => DetachPodCourse.CrackSpecs.Length;
        private static int BatteryCount => DetachPodCourse.BatterySpecs.Length;

        private Material matPos, matNeg, matDeck, matEdge, matSpine, matLaneLine, matTrack, matGateBar, matGatePost,
            matOpenLane, matGateLamp, matCheckpoint, matFinish, matDeadEnd, matWallPos, matWallNeg, matWallFrame,
            matCrack, matBattery, matBallPos, matBallNeg, matEngine, matWarm, matFar, matFinPad,
            matPadIdleCharge, matPadIdleSteer, matPadIdleCannon, matPadCharge, matPadSteer, matPadCannon,
            matPadWarn, matPadSharp, matCoreDark, matCorePos, matCoreNeg, matWarmSoft;
        private Material[] matPillar = new Material[6];

        private void BuildGraybox()
        {
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = ZoneAmbient[0];
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogStartDistance = 28f;
            RenderSettings.fogEndDistance = 92f;
            RenderSettings.fogColor = ZoneFog[0];
            ambientColor = ZoneAmbient[0]; fogColor = ZoneFog[0];

            var lightObject = Child("Key light", transform);
            lightObject.rotation = Quaternion.Euler(52f, -28f, 0f);
            keyLight = lightObject.gameObject.AddComponent<Light>();
            keyLight.type = LightType.Directional;
            keyLight.color = ZoneKeyColor[0];
            keyLight.intensity = ZoneKeyIntensity[0];
            keyLight.shadows = LightShadows.None;

            view = new GameObject("Detach Pod camera").AddComponent<Camera>();
            view.transform.SetParent(transform, false);
            view.clearFlags = CameraClearFlags.SolidColor;
            view.backgroundColor = InkColor;
            view.fieldOfView = 46f;
            view.nearClipPlane = .1f;
            view.farClipPlane = 140f;
            view.allowHDR = false;
            view.tag = "MainCamera";
            view.gameObject.AddComponent<AudioListener>();

            BuildMaterials();
            BuildShip();
            BuildRoute();
            BuildScenery();
        }

        private void BuildMaterials()
        {
            matPos = Solid(PosColor, true);
            matNeg = Solid(NegColor, true);
            matDeck = Solid(DeckColor);
            matEdge = Solid(EdgeColor);
            matSpine = Solid(SpineColor);
            matTrack = Solid(new Color32(22, 30, 40, 255));
            matLaneLine = Solid(new Color32(46, 66, 84, 255));
            matGateBar = Solid(new Color32(196, 112, 42, 255));
            matGatePost = Solid(new Color32(88, 104, 118, 255));
            matOpenLane = Solid(MintColor, true);
            matGateLamp = Solid(new Color32(255, 190, 96, 255), true);
            matCheckpoint = Solid(new Color32(52, 132, 156, 255), true);
            matFinish = Solid(MintColor, true);
            matDeadEnd = Solid(new Color32(112, 42, 54, 255));
            matWallPos = Solid(new Color32(168, 48, 66, 255));
            matWallNeg = Solid(new Color32(46, 108, 190, 255));
            matWallFrame = Solid(new Color32(58, 72, 86, 255));
            matCrack = Solid(new Color32(84, 82, 88, 255));
            matBattery = Solid(new Color32(228, 176, 78, 255), true);
            matBallPos = Solid(new Color32(255, 72, 98, 255), true);
            matBallNeg = Solid(new Color32(72, 154, 255, 255), true);
            matEngine = Solid(new Color32(255, 150, 70, 255), true);
            matWarm = Solid(new Color32(255, 226, 168, 255), true);
            matWarmSoft = Solid(new Color32(128, 108, 74, 255));
            matFar = Solid(new Color32(44, 62, 84, 255));
            matFinPad = Solid(new Color32(40, 76, 84, 255));
            matPadIdleCharge = Solid(new Color32(36, 104, 132, 255));
            matPadIdleSteer = Solid(new Color32(136, 96, 42, 255));
            matPadIdleCannon = Solid(new Color32(92, 64, 134, 255));
            matPadCharge = Solid(ChargeColor, true);
            matPadSteer = Solid(SteerColor, true);
            matPadCannon = Solid(CannonColor, true);
            matPadWarn = Solid(WarnColor, true);
            matPadSharp = Solid(MintColor, true);
            matCoreDark = Solid(new Color32(30, 40, 50, 255));
            matCorePos = Solid(new Color32(255, 96, 118, 255), true);
            matCoreNeg = Solid(new Color32(96, 168, 255, 255), true);
            float[] lum = { .86f, .88f, .9f, .92f, .82f, .84f };
            for (int i = 0; i < matPillar.Length; i++)
                matPillar[i] = Solid(new Color(ZoneAmbient[i].r * lum[i] * .62f, ZoneAmbient[i].g * lum[i] * .64f,
                    ZoneAmbient[i].b * lum[i] * .70f));
        }

        private void BuildShip()
        {
            ship = Child("Lander", transform);
            for (int cabin = 0; cabin < 2; cabin++)
            {
                float cx = cabin == 0 ? -DetachPodCourse.CabinOffset : DetachPodCourse.CabinOffset;
                Box("Cabin deck", ship, new Vector3(cx, -.1f, 0f),
                    new Vector3(DetachPodCourse.CabinHalfWidth * 2f + .26f, .2f,
                        DetachPodCourse.CabinHalfLength * 2f + .26f), matDeck);
                Box("Cabin front lip", ship, new Vector3(cx, .04f, DetachPodCourse.CabinHalfLength + .12f),
                    new Vector3(DetachPodCourse.CabinHalfWidth * 2f + .4f, .16f, .2f), matEdge);
                Box("Cabin rear lip", ship, new Vector3(cx, .04f, -DetachPodCourse.CabinHalfLength - .12f),
                    new Vector3(DetachPodCourse.CabinHalfWidth * 2f + .4f, .16f, .2f), matEdge);
                Box("Cabin side rail", ship, new Vector3(cx + (cabin == 0 ? -(DetachPodCourse.CabinHalfWidth + .1f) : DetachPodCourse.CabinHalfWidth + .1f),
                    .05f, 0f), new Vector3(.12f, .14f, DetachPodCourse.CabinHalfLength * 2f + .2f), matEdge);
                for (int slot = 0; slot < 3; slot++)
                {
                    Vector2 at = DetachPodCourse.SlotCenter(slot);
                    slotPads[cabin, slot] = Disc("Slot pad", ship, new Vector3(cx + at.x, .055f, at.y), 1.02f,
                        slot == DetachPodCourse.SlotCharge ? matPadIdleCharge :
                        slot == DetachPodCourse.SlotSteer ? matPadIdleSteer : matPadIdleCannon);
                    slotCores[cabin, slot] = Disc("Slot core", ship, new Vector3(cx + at.x, .075f, at.y), .46f, matCoreDark);
                }
                Renderer ball = Sphere("Sphere " + (cabin == 0 ? "A" : "B"), ship,
                    new Vector3(cx, .45f, -1.3f), DetachPodCourse.BallRadius, matBallNeg);
                ballBodies[cabin] = ball.transform;
                ballRenderers[cabin] = ball;
                var belt = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                belt.name = "Ball belt";
                Destroy(belt.GetComponent<Collider>());
                belt.transform.SetParent(ball.transform, false);
                belt.transform.localRotation = Quaternion.Euler(70f, 0f, 0f);
                belt.transform.localScale = new Vector3(.94f, .035f, .94f);
                var beltRenderer = belt.GetComponent<Renderer>();
                beltRenderer.sharedMaterial = matEdge;
                beltRenderer.shadowCastingMode = ShadowCastingMode.Off;
                ballPrev[cabin] = new Vector2(cabin == 0 ? -.45f : .45f, -1.3f);
            }
            Box("Cabin divider", ship, new Vector3(0f, .2f, 0f),
                new Vector3(.18f, .34f, DetachPodCourse.CabinHalfLength * 2f + .7f), matSpine);
            Box("Keel spine", ship, new Vector3(0f, -.06f, 0f),
                new Vector3(.42f, .34f, DetachPodCourse.CabinHalfLength * 2f + 1.6f), matSpine);
            Box("Front bumper", ship, new Vector3(0f, -.04f, DetachPodCourse.CabinHalfLength + .55f),
                new Vector3(4.7f, .3f, .42f), matSpine);
            Box("Rear bumper", ship, new Vector3(0f, -.04f, -DetachPodCourse.CabinHalfLength - .55f),
                new Vector3(4.7f, .3f, .42f), matSpine);
            for (int side = -1; side <= 1; side += 2)
            {
                for (int i = 0; i < 2; i++)
                    Box("Side thruster", ship, new Vector3(side * 2.56f, .0f, i == 0 ? 1.7f : -1.7f),
                        new Vector3(.32f, .5f, .95f), matSpine);
                Box("Side thruster glow", ship, new Vector3(side * 2.74f, .0f, 0f),
                    new Vector3(.06f, .16f, 1.9f), matEngine);
                Box("Engine pod", ship, new Vector3(side * 1.15f, -.28f, -3.86f),
                    new Vector3(.78f, .5f, .9f), matSpine);
            }
            engineGlow = Box("Engine plume", ship, new Vector3(0f, .0f, -4.25f),
                new Vector3(1.15f, .14f, .52f), matEngine);
        }

        private void BuildRoute()
        {
            var route = Child("Route", transform);
            float length = DetachPodCourse.FinishTravel + 34f;
            Box("Track bed", route, new Vector3(0f, -.66f, length * .5f), new Vector3(9.6f, .14f, length), matTrack);
            for (int lane = -1; lane <= 1; lane++)
                Box("Lane guide", route, new Vector3(lane * DetachPodCourse.LaneOffset, -.56f, length * .5f),
                    new Vector3(.1f, .04f, length), matLaneLine);

            foreach (var gate in DetachPodCourse.Gates)
            {
                for (int side = -1; side <= 1; side += 2)
                    Box("Gate post", route, new Vector3(side * 3.55f, 1.05f, gate.Travel),
                        new Vector3(.34f, 2.2f, .55f), matGatePost);
                Box("Gate beam", route, new Vector3(0f, 2.28f, gate.Travel), new Vector3(7.5f, .28f, .5f), matGatePost);
                Box("Gate lamp", route, new Vector3(gate.Lane * DetachPodCourse.LaneOffset, 2.36f, gate.Travel),
                    new Vector3(1.1f, .1f, .24f), matGateLamp);
                for (int lane = -1; lane <= 1; lane++)
                {
                    float x = lane * DetachPodCourse.LaneOffset;
                    if (Mathf.Abs(lane - gate.Lane) < .5f)
                    {
                        Box("Open lane strip", route, new Vector3(x, -.47f, gate.Travel),
                            new Vector3(1.36f, .04f, 1.35f), matOpenLane);
                        continue;
                    }
                    Box("Gate bar", route, new Vector3(x, 1.05f, gate.Travel),
                        new Vector3(1.38f, 2.1f, .34f), matGateBar);
                }
            }

            for (int i = 0; i < DetachPodCourse.WallSpecs.Length; i++)
            {
                var spec = DetachPodCourse.WallSpecs[i];
                bool final = spec.Kind == DetachPodCourse.WallKind.FinalGate;
                float halfW = final ? 3.5f : 2.5f;
                float height = final ? 3.5f : 2.6f;
                float centerX = final ? 1.95f : DetachPodCourse.CabinOffset;
                float depth = final ? .55f : .46f;
                wallFrames[i] = Box("Wall frame", route, new Vector3(0f, height * .5f + .02f, spec.Travel + .34f),
                    new Vector3(halfW * 2f + .7f, height + .3f, .16f), matWallFrame);
                for (int part = 0; part < 2; part++)
                {
                    int bit = part == 0 ? 1 : 2;
                    if ((spec.Parts & bit) == 0) continue;
                    float x = part == 0 ? -centerX : centerX;
                    Renderer slab = Box("Wall slab", route, new Vector3(x, height * .5f + .05f, spec.Travel),
                        new Vector3(halfW, height, depth), part == 0 ? matWallPos : matWallNeg);
                    wallSlabs[i, part] = slab;
                    wallLabels[i, part] = Label(part == 0 ? "+" : "-", route,
                        new Vector3(x, height * .55f, spec.Travel - depth * .5f - .06f), final ? .85f : .62f, Color.white);
                }
            }

            for (int i = 0; i < DetachPodCourse.CrackSpecs.Length; i++)
            {
                var spec = DetachPodCourse.CrackSpecs[i];
                var crack = new GameObject("Cracked blocker " + i).transform;
                crack.SetParent(route, false);
                crack.localPosition = new Vector3(spec.Lane * DetachPodCourse.LaneOffset, .32f, spec.Travel);
                Box("Cracked crate", crack, Vector3.zero, new Vector3(1.24f, 1.25f, .72f), matCrack);
                Box("Crack glow", crack, new Vector3(0f, .12f, -.38f), new Vector3(.7f, .76f, .05f), matGateBar);
                Box("Crack glow top", crack, new Vector3(0f, .64f, 0f), new Vector3(.5f, .05f, .5f), matGateBar);
                crackBodies[i] = crack;
            }

            for (int i = 0; i < DetachPodCourse.BatterySpecs.Length; i++)
            {
                var battery = new GameObject("Battery " + i).transform;
                battery.SetParent(route, false);
                battery.localPosition = new Vector3(0f, .95f, DetachPodCourse.BatterySpecs[i]);
                var cell = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                cell.name = "Battery cell";
                Destroy(cell.GetComponent<Collider>());
                cell.transform.SetParent(battery, false);
                cell.transform.localScale = new Vector3(.42f, .5f, .42f);
                var renderer = cell.GetComponent<Renderer>();
                renderer.sharedMaterial = matBattery;
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                Box("Battery cap", battery, new Vector3(0f, .3f, 0f), new Vector3(.16f, .1f, .16f), matWarm);
                Box("Battery halo", battery, new Vector3(0f, -.02f, 0f), new Vector3(.86f, .03f, .86f), matBattery);
                batteryBodies[i] = battery;
            }

            for (int i = 1; i < DetachPodCourse.Checkpoints.Length; i++)
            {
                float z = DetachPodCourse.Checkpoints[i];
                Box("Checkpoint strip", route, new Vector3(0f, -.5f, z), new Vector3(7.8f, .04f, .18f), matCheckpoint);
                for (int side = -1; side <= 1; side += 2)
                    Box("Checkpoint marker", route, new Vector3(side * 3.9f, .35f, z),
                        new Vector3(.22f, 1.0f, .22f), matCheckpoint);
            }
            for (int i = 0; i < DetachPodCourse.ChargeWindows.Length; i++)
                Box("Charge window glow", route, new Vector3(0f, -.52f, DetachPodCourse.ChargeWindows[i]),
                    new Vector3(7.0f, .03f, 7.5f), matWarmSoft);
            Box("Finish line", route, new Vector3(0f, -.5f, DetachPodCourse.FinishTravel),
                new Vector3(8f, .05f, .24f), matFinish);
            Disc("Landing pad", route, new Vector3(0f, -.58f, DetachPodCourse.FinishTravel + 5f), 7.6f, matFinPad);
            Box("Dead end wall", route, new Vector3(0f, 1.6f, DetachPodCourse.DeadEndTravel),
                new Vector3(9.6f, 3.6f, .6f), matDeadEnd);
        }

        private void BuildScenery()
        {
            var scenery = Child("Scenery", transform);
            float length = DetachPodCourse.FinishTravel + 30f;
            for (float z = 18f; z < length; z += 42f)
            {
                int zone = ZoneFor(z);
                float height = 4.2f + (Mathf.FloorToInt(z / 42f) % 3) * .9f;
                for (int side = -1; side <= 1; side += 2)
                {
                    float x = side * (7.4f + (Mathf.FloorToInt(z / 42f) % 2) * 1.3f);
                    Box("Pillar", scenery, new Vector3(x, height * .5f - .5f, z),
                        new Vector3(1.1f, height, 1.1f), matPillar[zone]);
                    Box("Pillar cap", scenery, new Vector3(x, height - .5f, z),
                        new Vector3(1.5f, .28f, 1.5f), matPillar[zone]);
                }
            }
            for (float z = 26f; z < length; z += 58f)
            {
                int index = Mathf.FloorToInt(z / 58f);
                for (int side = -1; side <= 1; side += 2)
                {
                    float x = side * (17f + (index % 3) * 3.2f);
                    float h = 9f + (index % 4) * 1.7f;
                    Box("Far silhouette", scenery, new Vector3(x, h * .5f - 2.2f, z),
                        new Vector3(4.6f, h, 6.4f), matFar);
                }
            }
        }

        private static int ZoneFor(float z)
        {
            for (int i = DetachPodCourse.ZoneBounds.Length - 2; i >= 0; i--)
                if (z >= DetachPodCourse.ZoneBounds[i]) return i;
            return 0;
        }

        private void SyncVisuals()
        {
            if (view == null) return;
            float realDt = Time.unscaledDeltaTime > 0f ? Mathf.Min(.05f, Time.unscaledDeltaTime) : .016f;
            int zone = course.ZoneIndex;

            // 环境包（6 段）：2-6 末段由暗窄转亮阔
            Color ambient = ZoneAmbient[zone], fog = ZoneFog[zone], key = ZoneKeyColor[zone];
            float intensity = ZoneKeyIntensity[zone], targetFogEnd = 92f;
            if (zone == 5)
            {
                float t = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(1186f, 1248f, course.Travel));
                ambient = Color.Lerp(ambient, new Color(.92f, .86f, .74f), t);
                fog = Color.Lerp(fog, new Color(.86f, .74f, .58f), t * .8f);
                key = Color.Lerp(key, new Color(1f, .93f, .82f), t);
                intensity = Mathf.Lerp(intensity, 1.7f, t);
                targetFogEnd = Mathf.Lerp(74f, 130f, t);
            }
            float blend = 1f - Mathf.Exp(-2.2f * realDt);
            ambientColor = Color.Lerp(ambientColor, ambient, blend);
            fogColor = Color.Lerp(fogColor, fog, blend);
            keyColor = Color.Lerp(keyColor, key, blend);
            keyIntensity = Mathf.Lerp(keyIntensity, intensity, blend);
            fogEnd = Mathf.Lerp(fogEnd, targetFogEnd, blend);
            RenderSettings.ambientLight = ambientColor;
            RenderSettings.fogColor = fogColor;
            RenderSettings.fogEndDistance = fogEnd;
            if (keyLight != null)
            {
                keyLight.color = keyColor;
                keyLight.intensity = keyIntensity;
            }

            // 船体：横向变道侧倾 + 悬停起伏 + 急转甩身 + 冲刺拉长
            float shipX = course.Lateral * DetachPodCourse.LaneOffset;
            float steering = course.SteerDirection;
            if (course.SharpSteer) steering = course.Balls[0].Charge > 0 ? -1f : 1f;
            float targetTilt = -steering * 9f;
            if (course.DashTimer > 0f) targetTilt *= .3f;
            shipTilt = Mathf.Lerp(shipTilt, targetTilt, 1f - Mathf.Exp(-8f * realDt));
            float yaw = steering * 4f;
            if (course.SharpTurned && course.SharpTurnedAt >= 0f)
            {
                float since = course.Elapsed - course.SharpTurnedAt;
                if (since >= 0f && since < .45f)
                {
                    float k = 1f - since / .45f;
                    yaw += 42f * k * k;
                }
            }
            if (ship != null)
            {
                float bob = Mathf.Sin(course.Elapsed * 2.2f) * .05f;
                ship.localPosition = new Vector3(shipX, bob, course.Travel);
                ship.localRotation = Quaternion.Euler(0f, yaw, shipTilt);
            }
            if (engineGlow != null)
            {
                bool dashing = course.DashTimer > 0f;
                engineGlow.transform.localScale = new Vector3(dashing ? 2.2f : 1.7f, .26f, dashing ? 2.3f : .6f);
                engineGlow.sharedMaterial = dashing ? matWarm : matEngine;
            }

            for (int cabin = 0; cabin < 2; cabin++)
            {
                DetachPodCourse.Ball ball = course.Balls[cabin];
                float cx = cabin == 0 ? -DetachPodCourse.CabinOffset : DetachPodCourse.CabinOffset;
                Vector2 delta = ball.Position - ballPrev[cabin];
                ballPrev[cabin] = ball.Position;
                if (!ball.Snapped && delta.sqrMagnitude > .0000001f)
                {
                    // 沿滚动方向的视觉自转（球壳带金属腰带，可看出在滚）
                    ballRoll[cabin] = Mathf.Repeat(ballRoll[cabin] + delta.magnitude / DetachPodCourse.BallRadius * Mathf.Rad2Deg, 360f);
                }
                ballBodies[cabin].localPosition = new Vector3(cx + ball.Position.x, .46f, ball.Position.y);
                ballBodies[cabin].localRotation = Quaternion.Euler(0f, 0f, -ballRoll[cabin] * Mathf.Sign(delta.x == 0f ? 1f : delta.x));
                ballRenderers[cabin].sharedMaterial = ball.Charge > 0 ? matBallPos : matBallNeg;
                for (int slot = 0; slot < 3; slot++)
                {
                    Material material = slot == DetachPodCourse.SlotCharge ? matPadIdleCharge :
                        slot == DetachPodCourse.SlotSteer ? matPadIdleSteer : matPadIdleCannon;
                    if (ball.Slot == slot)
                        material = slot == DetachPodCourse.SlotCharge ? matPadCharge :
                            slot == DetachPodCourse.SlotSteer ? matPadSteer : matPadCannon;
                    slotPads[cabin, slot].sharedMaterial = material;
                    slotCores[cabin, slot].sharedMaterial =
                        ball.Slot == slot ? (ball.Charge > 0 ? matCorePos : matCoreNeg) : matCoreDark;
                }
            }
            if (course.ChargeMismatch)
                for (int cabin = 0; cabin < 2; cabin++)
                    slotPads[cabin, DetachPodCourse.SlotCharge].sharedMaterial = matPadWarn;
            if (course.SharpSteer)
                for (int cabin = 0; cabin < 2; cabin++)
                    slotPads[cabin, DetachPodCourse.SlotSteer].sharedMaterial = matPadSharp;

            for (int i = 0; i < course.Walls.Length; i++)
            {
                DetachPodCourse.Wall wall = course.Walls[i];
                if (wallFrames[i] != null) wallFrames[i].enabled = !wall.Open;
                for (int part = 0; part < 2; part++)
                {
                    Renderer slab = wallSlabs[i, part];
                    if (slab == null) continue;
                    int bit = part == 0 ? 1 : 2;
                    bool visible = !wall.Open && (wall.Broken & bit) == 0;
                    slab.enabled = visible;
                    if (wallLabels[i, part] != null) wallLabels[i, part].gameObject.SetActive(visible);
                }
            }
            for (int i = 0; i < course.Cracks.Length; i++)
                if (crackBodies[i] != null) crackBodies[i].gameObject.SetActive(course.Cracks[i].Alive);
            for (int i = 0; i < course.Batteries.Length; i++)
            {
                if (batteryBodies[i] == null) continue;
                bool active = !course.Batteries[i].Taken;
                batteryBodies[i].gameObject.SetActive(active);
                if (!active) continue;
                batteryBodies[i].localPosition = new Vector3(0f,
                    .95f + Mathf.Sin(course.Elapsed * 2.6f + i * 1.3f) * .12f, course.Batteries[i].Travel);
                batteryBodies[i].localRotation = Quaternion.Euler(0f, course.Elapsed * 95f, 0f);
            }

            // 镜头：第三人称 45° 俯视；冲刺与出口拉阔
            float targetFov = 46f + (course.DashTimer > 0f ? 4f : 0f);
            if (course.SharpTurned) targetFov += 2f;
            currentFov = Mathf.Lerp(currentFov, targetFov, 1f - Mathf.Exp(-6f * realDt));
            view.fieldOfView = currentFov;
            Vector3 focus = new Vector3(shipX * .55f, 0f, course.Travel + 2.4f);
            view.transform.position = focus + new Vector3(0f, 16.5f, -10.5f);
            view.transform.LookAt(focus);
        }

        private Material Solid(Color color, bool emissive = false)
        {
            Shader shader = Shader.Find("Standard");
            if (shader == null) shader = Shader.Find("Diffuse");
            var material = new Material(shader) { color = color };
            material.SetFloat("_Glossiness", .12f);
            material.SetFloat("_Metallic", 0f);
            if (emissive)
            {
                material.EnableKeyword("_EMISSION");
                material.SetColor("_EmissionColor", color * .55f);
            }
            return material;
        }

        private static Transform Child(string name, Transform parent)
        {
            var child = new GameObject(name).transform;
            child.SetParent(parent, false);
            return child;
        }

        private Renderer Box(string name, Transform parent, Vector3 localPosition, Vector3 size, Material material)
        {
            GameObject part = GameObject.CreatePrimitive(PrimitiveType.Cube);
            part.name = name;
            Destroy(part.GetComponent<Collider>());
            part.transform.SetParent(parent, false);
            part.transform.localPosition = localPosition;
            part.transform.localScale = size;
            Renderer renderer = part.GetComponent<Renderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            return renderer;
        }

        private Renderer Disc(string name, Transform parent, Vector3 localPosition, float diameter, Material material)
        {
            GameObject part = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            part.name = name;
            Destroy(part.GetComponent<Collider>());
            part.transform.SetParent(parent, false);
            part.transform.localPosition = localPosition;
            part.transform.localScale = new Vector3(diameter, .016f, diameter);
            Renderer renderer = part.GetComponent<Renderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            return renderer;
        }

        private Renderer Sphere(string name, Transform parent, Vector3 localPosition, float radius, Material material)
        {
            GameObject part = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            part.name = name;
            Destroy(part.GetComponent<Collider>());
            part.transform.SetParent(parent, false);
            part.transform.localPosition = localPosition;
            part.transform.localScale = Vector3.one * (radius * 2f);
            Renderer renderer = part.GetComponent<Renderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            return renderer;
        }

        private static Transform Label(string text, Transform parent, Vector3 position, float size, Color color)
        {
            var label = new GameObject("Sign " + text).AddComponent<TextMesh>();
            label.transform.SetParent(parent, false);
            label.transform.localPosition = position;
            label.text = text;
            label.fontSize = 64;
            label.characterSize = size * .12f;
            label.anchor = TextAnchor.MiddleCenter;
            label.alignment = TextAlignment.Center;
            label.color = color;
            return label.transform;
        }
    }
}
