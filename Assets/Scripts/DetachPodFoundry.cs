using UnityEngine;
using UnityEngine.Rendering;

namespace PolarityFacility
{
    // 小关二《脱轨舱》灰盒场景：全部用基础几何体与纯色材质，不做美术。
    public sealed partial class DetachPodRun
    {
        private static readonly Color InkColor = new Color32(12, 21, 32, 255);
        private static readonly Color PosColor = new Color32(255, 36, 71, 255);
        private static readonly Color NegColor = new Color32(41, 132, 255, 255);
        private static readonly Color DeckColor = new Color32(58, 74, 88, 255);
        private static readonly Color DeckEdge = new Color32(96, 118, 132, 255);
        private static readonly Color DividerColor = new Color32(36, 48, 58, 255);
        private static readonly Color ChargeColor = new Color32(73, 210, 255, 255);
        private static readonly Color SteerColor = new Color32(232, 163, 63, 255);
        private static readonly Color CannonColor = new Color32(186, 124, 255, 255);
        private static readonly Color WarnColor = new Color32(255, 86, 68, 255);
        private static readonly Color MintColor = new Color32(93, 237, 188, 255);

        private Camera view;
        private Transform ship;
        private readonly Transform[] ballBodies = new Transform[2];
        private readonly Renderer[] ballRenderers = new Renderer[2];
        private readonly Renderer[,] slotPads = new Renderer[2, 3];
        private readonly Renderer[,] wallSlabs = new Renderer[4, 2];

        private Material matPos, matNeg, matDeck, matEdge, matDivider, matLaneLine, matGate, matOpenLane,
            matCheckpoint, matFinish, matDeadEnd, matPadIdleCharge, matPadIdleSteer, matPadIdleCannon,
            matPadCharge, matPadSteer, matPadCannon, matPadWarn, matPadSharp,
            matBallPos, matBallNeg, matWallPos, matWallNeg;

        private void BuildGraybox()
        {
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(.58f, .64f, .72f);
            RenderSettings.fog = false;

            var lightObject = Child("Key light", transform);
            lightObject.rotation = Quaternion.Euler(52f, -28f, 0f);
            var key = lightObject.gameObject.AddComponent<Light>();
            key.type = LightType.Directional;
            key.color = new Color(1f, .96f, .88f);
            key.intensity = 1.15f;
            key.shadows = LightShadows.None;

            view = new GameObject("Detach Pod camera").AddComponent<Camera>();
            view.transform.SetParent(transform, false);
            view.clearFlags = CameraClearFlags.SolidColor;
            view.backgroundColor = InkColor;
            view.fieldOfView = 46f;
            view.nearClipPlane = .1f;
            view.farClipPlane = 120f;
            view.allowHDR = false;
            view.tag = "MainCamera";

            matPos = Solid(PosColor);
            matNeg = Solid(NegColor);
            matDeck = Solid(DeckColor);
            matEdge = Solid(DeckEdge);
            matDivider = Solid(DividerColor);
            matLaneLine = Solid(new Color32(30, 44, 56, 255));
            matGate = Solid(new Color32(196, 112, 42, 255));
            matOpenLane = Solid(MintColor, true);
            matCheckpoint = Solid(new Color32(52, 132, 156, 255), true);
            matFinish = Solid(MintColor, true);
            matDeadEnd = Solid(new Color32(120, 44, 56, 255));
            matPadIdleCharge = Solid(new Color32(28, 82, 104, 255));
            matPadIdleSteer = Solid(new Color32(102, 72, 30, 255));
            matPadIdleCannon = Solid(new Color32(68, 46, 100, 255));
            matPadCharge = Solid(ChargeColor, true);
            matPadSteer = Solid(SteerColor, true);
            matPadCannon = Solid(CannonColor, true);
            matPadWarn = Solid(WarnColor, true);
            matPadSharp = Solid(MintColor, true);
            matBallPos = Solid(new Color32(255, 72, 98, 255), true);
            matBallNeg = Solid(new Color32(72, 154, 255, 255), true);
            matWallPos = Solid(new Color32(168, 48, 66, 255));
            matWallNeg = Solid(new Color32(46, 108, 190, 255));

            BuildShip();
            BuildRoute();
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
                for (int slot = 0; slot < 3; slot++)
                {
                    Vector2 at = DetachPodCourse.SlotCenter(slot);
                    slotPads[cabin, slot] = Disc("Slot " + (cabin == 0 ? "A" : "B") + " " + slot, ship,
                        new Vector3(cx + at.x, .055f, at.y), 1.02f,
                        slot == DetachPodCourse.SlotCharge ? matPadIdleCharge :
                        slot == DetachPodCourse.SlotSteer ? matPadIdleSteer : matPadIdleCannon);
                }
                Renderer ball = Sphere("Sphere " + (cabin == 0 ? "A" : "B"), ship,
                    new Vector3(cx, .45f, -1.3f), DetachPodCourse.BallRadius, matBallNeg);
                ballBodies[cabin] = ball.transform;
                ballRenderers[cabin] = ball;
            }
            Box("Cabin divider", ship, new Vector3(0f, .2f, 0f),
                new Vector3(.18f, .34f, DetachPodCourse.CabinHalfLength * 2f + .7f), matDivider);
        }

        private void BuildRoute()
        {
            var route = Child("Route", transform);
            float length = DetachPodCourse.FinishTravel + 12f;
            for (int lane = -1; lane <= 1; lane++)
                Box("Lane guide", route, new Vector3(lane * DetachPodCourse.LaneOffset, -.55f, length * .5f),
                    new Vector3(.09f, .02f, length), matLaneLine);

            foreach (var gate in DetachPodCourse.Gates)
            {
                for (int lane = -1; lane <= 1; lane++)
                {
                    float x = lane * DetachPodCourse.LaneOffset;
                    if (Mathf.Abs(lane - gate.Lane) < .5f)
                    {
                        Box("Open lane strip", route, new Vector3(x, -.52f, gate.Travel),
                            new Vector3(1.3f, .03f, 1.25f), matOpenLane);
                        continue;
                    }
                    Box("Gate bar", route, new Vector3(x, 1.05f, gate.Travel),
                        new Vector3(1.4f, 2.1f, .34f), matGate);
                }
            }

            for (int i = 0; i < DetachPodCourse.WallSpecs.Length; i++)
            {
                var spec = DetachPodCourse.WallSpecs[i];
                for (int part = 0; part < 2; part++)
                {
                    int bit = part == 0 ? 1 : 2;
                    if ((spec.Parts & bit) == 0) continue;
                    float x = part == 0 ? -DetachPodCourse.CabinOffset : DetachPodCourse.CabinOffset;
                    Renderer slab = Box("Wall " + i + " " + (part == 0 ? "+" : "-"), route,
                        new Vector3(x, 1.3f, spec.Travel), new Vector3(2.5f, 2.6f, .46f),
                        part == 0 ? matWallPos : matWallNeg);
                    wallSlabs[i, part] = slab;
                    Label(part == 0 ? "+" : "-", route, new Vector3(x, 1.42f, spec.Travel - .26f), .62f, Color.white);
                }
            }

            for (int i = 1; i < DetachPodCourse.Checkpoints.Length; i++)
                Box("Checkpoint strip", route, new Vector3(0f, -.53f, DetachPodCourse.Checkpoints[i]),
                    new Vector3(7f, .03f, .16f), matCheckpoint);

            Box("Sharp turn finish line", route, new Vector3(0f, -.52f, DetachPodCourse.FinishTravel),
                new Vector3(7f, .04f, .18f), matFinish);
            Box("Dead end wall", route, new Vector3(0f, 1.6f, DetachPodCourse.DeadEndTravel),
                new Vector3(7.4f, 3.4f, .5f), matDeadEnd);
        }

        private void SyncVisuals()
        {
            if (view == null) return;
            float shipX = course.Lateral * DetachPodCourse.LaneOffset;
            if (ship != null) ship.localPosition = new Vector3(shipX, 0f, course.Travel);
            Vector3 focus = new Vector3(shipX * .55f, 0f, course.Travel + 2.4f);
            view.transform.position = focus + new Vector3(0f, 16.5f, -10.5f);
            view.transform.LookAt(focus);

            for (int cabin = 0; cabin < 2; cabin++)
            {
                DetachPodCourse.Ball ball = course.Balls[cabin];
                float cx = cabin == 0 ? -DetachPodCourse.CabinOffset : DetachPodCourse.CabinOffset;
                ballBodies[cabin].localPosition = new Vector3(cx + ball.Position.x, .46f, ball.Position.y);
                ballRenderers[cabin].sharedMaterial = ball.Charge > 0 ? matBallPos : matBallNeg;
                for (int slot = 0; slot < 3; slot++)
                {
                    Material material = slot == DetachPodCourse.SlotCharge ? matPadIdleCharge :
                        slot == DetachPodCourse.SlotSteer ? matPadIdleSteer : matPadIdleCannon;
                    if (ball.Slot == slot)
                        material = slot == DetachPodCourse.SlotCharge ? matPadCharge :
                            slot == DetachPodCourse.SlotSteer ? matPadSteer : matPadCannon;
                    slotPads[cabin, slot].sharedMaterial = material;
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
                for (int part = 0; part < 2; part++)
                {
                    Renderer slab = wallSlabs[i, part];
                    if (slab == null) continue;
                    int bit = part == 0 ? 1 : 2;
                    slab.enabled = !wall.Open && (wall.Broken & bit) == 0;
                }
            }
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

        private static void Label(string text, Transform parent, Vector3 position, float size, Color color)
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
        }
    }
}
