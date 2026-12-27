using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using static PolarityFacility.MutualSwitchCourse;

namespace PolarityFacility
{
    internal sealed partial class MutualSwitchArt
    {
        private readonly Light[] coreLights = new Light[2];
        private static readonly Color Positive = new Color32(255, 36, 71, 255);
        private static readonly Color Negative = new Color32(41, 132, 255, 255);
        private static readonly Color ReadyGreen = new Color32(93, 237, 188, 255);
        private static readonly Color ControlAmber = new Color32(232, 163, 63, 255);
        private static readonly Color Danger = new Color32(255, 86, 102, 255);
        private static readonly Color CurrentCyan = new Color32(73, 210, 255, 255);
        private const float BerthDeckDepth = 3.2f;

        private readonly bool legacyPresentation;
        private readonly List<Material> berthMaterials = new List<Material>();
        private readonly Dictionary<(Vector3 Size, float Bevel), Mesh> berthMeshes =
            new Dictionary<(Vector3 Size, float Bevel), Mesh>();
        private readonly Light[] berthFill = new Light[3];
        private readonly Renderer[] berthCore = new Renderer[2];
        private readonly Transform[] berthActors = new Transform[2], berthRoll = new Transform[2], berthTags = new Transform[2];
        private readonly TextMesh[] berthText = new TextMesh[2];
        private readonly BerthLane[] berthLanes = { new BerthLane(), new BerthLane() };
        private Material berthDeck, berthFrame, berthTrim, berthCopper, berthShadow, berthLuminous, berthSignal, berthCoreSkin;
        private Mesh collarMesh;
        private Transform building, paths, machinery, wiring;
        private bool isBerth, inspectBerth;
        private float berthAspect;

        private void BuildBerthMaterials(Shader plate, Shader steel, Shader finish, Shader core, Shader signal)
        {
            if (plate == null || steel == null || finish == null || core == null || signal == null)
                throw new System.InvalidOperationException("Rebuild the Mutual Switch scene to assign its berth shaders.");
            berthDeck = BerthMaterial(plate, new Color(.28f, .39f, .55f), .30f);
            berthFrame = BerthMaterial(steel, new Color(.115f, .20f, .34f), .19f);
            berthTrim = BerthMaterial(finish, new Color(.48f, .63f, .78f), .31f);
            berthCopper = BerthMaterial(plate, new Color(.66f, .43f, .21f), .28f);
            berthShadow = BerthMaterial(finish, new Color(.042f, .079f, .153f), .10f);
            berthLuminous = BerthMaterial(glow.shader, Color.white, .23f);
            berthLuminous.EnableKeyword("_EMISSION");
            berthSignal = BerthMaterial(signal, CurrentCyan, 0);
            berthCoreSkin = new Material(core);
            berthMaterials.Add(berthCoreSkin);
            collarMesh = CollapseRun.MakeBandMesh();
            for (int lane = 0; lane < 2; lane++)
            {
                Transform actor = Node(root, lane == 0 ? "Berth core A" : "Berth core B", Vector3.zero);
                berthActors[lane] = actor;
                coreLights[lane] = CollapseCameraFinish.CoreLight(actor, 2.4f);
                berthRoll[lane] = Node(actor, "Rolling shell", Vector3.zero);
                berthCore[lane] = Shape(berthRoll[lane], "Luminous shell", Vector3.zero,
                    Vector3.one * (Radius * 2), berthCoreSkin, PrimitiveType.Sphere);
                berthCore[lane].receiveShadows = true;
                CollapseRun.AddCoreCollars(berthRoll[lane], collarMesh, berthCopper);
                for (int i = 0; i < 4; i++)
                    Box(berthRoll[lane], "Shell index plate", CollapseRun.CoreIndexPosition(i),
                        new Vector3(.12f, .09f, .08f), berthFrame);

                Transform tag = Node(root, "Camera-facing identity", Vector3.zero);
                berthTags[lane] = tag;
                BeveledPart(tag, "Identity plaque", new Vector3(0, 0, .02f), new Vector3(.91f, .44f, .055f), berthShadow, .018f);
                for (int i = 0; i <= lane; i++)
                    Box(tag, "Identity notch", new Vector3((i - lane * .5f) * .19f, -.19f, -.019f),
                        new Vector3(.115f, .046f, .014f), berthTrim);
                TextMesh text = Node(tag, "Core letter and sign", Vector3.zero).gameObject.AddComponent<TextMesh>();
                text.anchor = TextAnchor.MiddleCenter;
                text.alignment = TextAlignment.Center;
                text.fontSize = 64;
                text.characterSize = .092f;
                text.color = Color.white;
                text.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
                berthText[lane] = text;
            }
        }

        private Material BerthMaterial(Shader shader, Color tint, float shine)
        {
            Material material = Material(shader, tint, shine);
            berthMaterials.Add(material);
            return material;
        }

        private Renderer BeveledPart(Transform parent, string name, Vector3 position, Vector3 size, Material material, float bevel = .035f)
        {
            if (!berthMeshes.TryGetValue((size, bevel), out Mesh mesh))
            {
                mesh = DetachPodRun.MakeBevelBox(size, bevel);
                berthMeshes.Add((size, bevel), mesh);
            }
            Transform item = Node(parent, name, position);
            item.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = item.gameObject.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            return renderer;
        }

        internal Vector3 RoomPoint(int lane, float x, float y) => new Vector3(x, y, isBerth ? LaneDepth(lane) : 0);
        internal bool UsesBerth => isBerth;
        private static float LaneDepth(int lane) => lane == 0 ? 2 : -2;

        private void ConfigureRoomCamera()
        {
            View.orthographic = !isBerth;
            View.allowHDR = isBerth;
            View.farClipPlane = isBerth ? 120 : 1000;
            keyLight.color = isBerth ? new Color(.91f, .97f, 1) : new Color(.88f, .97f, 1);
            keyLight.intensity = isBerth ? 1.18f : .93f;
            keyLight.shadowStrength = isBerth ? .86f : .57f;
            keyLight.transform.localRotation = Quaternion.Euler(isBerth ? new Vector3(51, -147, 0) : new Vector3(54, -32, 0));
            rimLight.intensity = isBerth ? .26f : .46f;
            foreach (Transform actor in berthActors)
                if (actor != null) actor.gameObject.SetActive(isBerth);
            foreach (Transform tag in berthTags)
                if (tag != null) tag.gameObject.SetActive(isBerth);
            berthAspect = 0;
            if (isBerth) FrameBerth();
        }

        internal void InspectBerth(bool inspect)
        {
            if (isBerth)
            {
                inspectBerth = inspect;
                FrameBerth();
            }
            else PositionLegacyView(new Vector3(16, 3.43f, 0), inspect);
        }

        private void PositionLegacyView(Vector3 focus, bool inspect)
        {
            View.transform.position = focus + (inspect ? new Vector3(-15, 15, -30) : new Vector3(0, 6.8f, -34));
            View.transform.LookAt(focus + Vector3.forward * 1.2f);
        }

        internal void CaptureBerthLighting(string stem)
        {
            Material[] materials = { berthDeck, berthFrame, berthTrim, berthCopper, berthShadow };
            var saved = new Color[materials.Length];
            Renderer[] all = room.GetComponentsInChildren<Renderer>();
            foreach (Renderer part in all)
                if (part.sharedMaterial == berthLuminous || part.sharedMaterial == berthSignal) part.enabled = false;
            for (int i = 0; i < materials.Length; i++)
            {
                saved[i] = materials[i].color;
                materials[i].color = new Color(.40f, .40f, .40f);
            }
            rimLight.enabled = false;
            foreach (Light lamp in berthFill) lamp.enabled = false;
            LevelNavigation.CaptureSceneCamera(View, stem + "-1-key.png");
            foreach (Light lamp in berthFill) lamp.enabled = true;
            rimLight.enabled = true;
            LevelNavigation.CaptureSceneCamera(View, stem + "-2-fill.png");
            for (int i = 0; i < materials.Length; i++) materials[i].color = saved[i];
            foreach (Renderer part in all)
                if (part.sharedMaterial == berthLuminous || part.sharedMaterial == berthSignal) part.enabled = true;
            LevelNavigation.CaptureSceneCamera(View, stem + "-3-signals.png");
        }

        private void FrameBerth()
        {
            berthAspect = View.aspect;
            Quaternion rotation = inspectBerth ? Quaternion.Euler(31, 33, 0) : Quaternion.Euler(24, 18, 0);
            var focus = new Vector3(14.5f, 5, 0);
            float tangent = Mathf.Max(Mathf.Tan(20 * Mathf.Deg2Rad), .635f / berthAspect);
            View.fieldOfView = 2 * Mathf.Atan(tangent) * Mathf.Rad2Deg;
            View.transform.SetLocalPositionAndRotation(focus - rotation * Vector3.forward * (inspectBerth ? 34 : 32), rotation);
        }

        private void BuildBerth(Room layout)
        {
            room.name = "3-1 | Twin-deck berth";
            building = Node(room, "Freight shaft and structure", Vector3.zero);
            paths = Node(room, "Physical routes and bridge bays", Vector3.zero);
            machinery = Node(room, "Pressure plates, laser and docking mechanisms", Vector3.zero);
            wiring = Node(room, "Connected control conduits", Vector3.zero);
            BuildFreightShaft();
            BuildParkedLander();
            foreach (Surface floor in layout.Floors) BuildBerthFloor(floor, layout.Pads[floor.Lane]);
            for (int lane = 0; lane < 2; lane++)
            {
                BuildBerthPad(lane, layout.Pads[lane]);
                BuildArrivalGate(lane);
                if (layout.Lasers[lane] >= 0) BuildBerthLaser(lane, layout.Lasers[lane]);
            }
            foreach (Surface bridge in layout.Bridges) BuildBerthBridge(bridge, layout.Pads[bridge.Source]);
        }

        private void BuildFreightShaft()
        {
            for (int side = 0; side < 2; side++)
            {
                float x = side == 0 ? -2.75f : 34.8f;
                BeveledPart(building, "Foreground corner girder", new Vector3(x, 3, -6.1f), new Vector3(.82f, 28, 1.30f), berthFrame);
                BeveledPart(building, "Pier running down to foundation", new Vector3(x, .8f, 7.8f), new Vector3(2.5f, 30, 3.4f), berthFrame);
                Brace(building, "Side portal raker", new Vector3(x, 14.2f, -6.1f), new Vector3(x, 20.0f, 9.6f), .62f, berthFrame);
            }

            foreach (float x in new[] { 7.75f, 17.45f, 30.8f })
            {
                BeveledPart(building, "Mid-depth stanchion", new Vector3(x, .1f, 7.2f), new Vector3(.73f, 23, 1.03f), berthFrame);
                foreach (float z in new[] { 1.02f, 3.37f })
                {
                    Brace(building, "Cantilever compression strut", new Vector3(x, Upper - .52f, z),
                        new Vector3(x, Upper - 3.05f, 7.21f), .39f, berthFrame);
                    Brace(building, "Cantilever upper chord", new Vector3(x, Upper - .55f, z),
                        new Vector3(x, Upper - .55f, 7.18f), .26f, berthTrim);
                }
                BeveledPart(building, "Lower concourse foundation", new Vector3(x, -4.1f, -2), new Vector3(.67f, 7.1f, 2.85f), berthFrame);
                Brace(building, "Plinth tie", new Vector3(x, -3.5f, -2.2f), new Vector3(x, -6.5f, 7.2f), .45f, berthFrame);
            }

            BeveledPart(building, "Far wall base", new Vector3(14, -8.7f, 25), new Vector3(64, 10.4f, 1.5f), berthFrame);
            BeveledPart(building, "Left utility bay return", new Vector3(-5.0f, 4.0f, 20.7f), new Vector3(13.0f, 15f, 1.4f), berthFrame);
            BeveledPart(building, "Elevator bay return", new Vector3(33.4f, 4.0f, 21.8f), new Vector3(12.4f, 16f, 1.42f), berthFrame);
            BeveledPart(building, "Shaft right side return", new Vector3(38.9f, 1, 11.8f), new Vector3(1.20f, 26f, 24.3f), berthFrame);
            BeveledPart(building, "Lower room behind opening", new Vector3(12, -6.6f, 34.5f), new Vector3(53, 23, .8f), berthShadow);
            BeveledPart(building, "Receding rear walkway", new Vector3(11, 2.65f, 23.75f), new Vector3(43, .47f, 2.35f), berthFrame);
            BeveledPart(building, "Rear walkway edge", new Vector3(11, 2.89f, 22.61f), new Vector3(43, .10f, .13f), berthTrim);
            for (int i = 0; i < 4; i++)
            {
                float x = 3.6f + i * 6.3f;
                PacedDeepSupport(x);
            }
            BeveledPart(building, "Far wall over clerestory", new Vector3(12, 17.7f, 26.6f), new Vector3(63, 7.3f, 1.6f), berthFrame);
            BeveledPart(building, "Window recess sill", new Vector3(12, 10.23f, 25.0f), new Vector3(60, .55f, 4.3f), berthTrim);
            BeveledPart(building, "Window recess lintel", new Vector3(12, 13.9f, 25.0f), new Vector3(60, .70f, 4.3f), berthFrame);
            for (int i = 0; i < 6; i++)
            {
                float x = -8 + i * 7;
                Fixture(building, "Deep clerestory glass", new Vector3(x + 3.49f, 12.06f, 29.4f),
                    new Vector3(6.72f, 3.35f, .12f), new Color(.37f, .63f, .76f), .21f);
                BeveledPart(building, "Recess mullion", new Vector3(x, 12.05f, 26.1f), new Vector3(.31f, 4.26f, 1.46f), berthShadow);
            }

            BeveledPart(building, "Lower plant mezzanine", new Vector3(17, -5.95f, 9.1f), new Vector3(32, .7f, 6.1f), berthFrame);
            for (int i = 0; i < 4; i++)
            {
                float x = 8 + i * 5.8f;
                Fixture(building, "Shielded inspection light", new Vector3(x, -4.42f, 6.13f),
                    new Vector3(.92f, .115f, .125f), ControlAmber, .9f);
            }

            float towerX = 27.9f;
            foreach (float x in new[] { towerX - 2.48f, towerX + 2.48f })
            {
                BeveledPart(building, "Freight elevator rail", new Vector3(x, 3.5f, 15.9f), new Vector3(.42f, 25, .6f), berthTrim);
                for (int i = 0; i < 7; i++)
                    BeveledPart(building, "Elevator rail tie", new Vector3(x, -6 + i * 3.12f, 17.0f),
                        new Vector3(.75f, .24f, 2.53f), berthFrame);
            }
            BeveledPart(building, "Bent berth mast lower section", new Vector3(33.2f, 0, 11.5f), new Vector3(1.32f, 15, 1.65f), berthFrame)
                .transform.localRotation = Quaternion.Euler(0, 0, -4);
            BeveledPart(building, "Bent berth mast upper section", new Vector3(32.4f, 11.1f, 11.48f), new Vector3(1.28f, 8.6f, 1.67f), berthFrame)
                .transform.localRotation = Quaternion.Euler(0, 0, 13);
            Brace(building, "Torn mast gantry", new Vector3(33.03f, 8.2f, 11.5f), new Vector3(28.4f, 10.98f, 11.5f), .58f, berthCopper);
            var broken = Node(building, "Disabled freight platform", new Vector3(24.25f, -3.15f, 12.9f));
            broken.localRotation = Quaternion.Euler(2, -8, -12);
            BeveledPart(broken, "Freight lift cage", Vector3.zero, new Vector3(4.75f, .54f, 3.72f), berthFrame);
            BeveledPart(broken, "Freight deck plating", new Vector3(0, .29f, 0), new Vector3(4.64f, .12f, 3.53f), berthDeck);
            foreach (float x in new[] { -1.97f, 1.97f })
            {
                Brace(building, "Steel hoist cable", new Vector3(towerX + x, 17.6f, 14.1f),
                    new Vector3(24.25f + x, -3.13f, 13.4f), .064f, berthTrim);
                BeveledPart(broken, "Lift hoist lug", new Vector3(x, .54f, .54f), new Vector3(.33f, .55f, .45f), berthCopper);
            }

            berthFill[0] = BerthSpot("Cold clerestory fill", new Vector3(9, 17, -5), new Vector3(15, 4, 1),
                new Color(.65f, .81f, 1), 1.72f, 46, 83);
            berthFill[1] = BerthSpot("Warm maintenance rail", new Vector3(12, -2.8f, 5.8f), new Vector3(15, -7, -1),
                new Color(1, .57f, .32f), 4.2f, 23, 97);
            berthFill[2] = BerthSpot("Parked craft work light", new Vector3(.2f, 3.7f, 6.7f), new Vector3(1, -.8f, 3.5f),
                new Color(1, .81f, .56f), 2.6f, 13, 76);
        }

        private void PacedDeepSupport(float x)
        {
            BeveledPart(building, "Back gallery pier", new Vector3(x, 1.7f, 22.2f), new Vector3(.58f, 19, 1.19f), berthFrame);
            Brace(building, "Back gallery cross-bracing", new Vector3(x, -6.2f, 22.2f),
                new Vector3(x + 5.8f, 2.48f, 22.2f), .21f, berthFrame);
            Fixture(building, "Distant inspection lantern", new Vector3(x + 1.8f, 2.55f, 22.48f),
                new Vector3(.61f, .074f, .069f), new Color(.66f, .51f, .33f), .41f);
        }

        private Light BerthSpot(string name, Vector3 position, Vector3 target, Color color, float intensity, float range, float angle)
        {
            Transform lamp = Node(building, name, position);
            lamp.localRotation = Quaternion.LookRotation(target - position);
            var light = lamp.gameObject.AddComponent<Light>();
            light.type = LightType.Spot;
            light.color = color;
            light.intensity = intensity;
            light.range = range;
            light.spotAngle = angle;
            return light;
        }

        private Renderer Fixture(Transform parent, string name, Vector3 at, Vector3 size, Color tint, float strength)
        {
            Renderer renderer = Box(parent, name, at, size, berthLuminous);
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            Paint(renderer, tint, strength);
            return renderer;
        }

        private void BuildParkedLander()
        {
            var berth = Node(building, "Lander parking cradle", new Vector3(1.4f, -.83f, 3.75f));
            berth.localRotation = Quaternion.Euler(0, 66, 0);
            BeveledPart(berth, "Cradle floor", new Vector3(0, -.48f, 0), new Vector3(6, .40f, 8.2f), berthFrame);
            BeveledPart(building, "Equipment ramp to Lander", new Vector3(1.3f, -.63f, .65f), new Vector3(1.51f, .27f, 2.46f), berthFrame)
                .transform.localRotation = Quaternion.Euler(14, 0, 0);
            foreach (float x in new[] { -.8f, 3.55f })
                Brace(building, "Cradle lateral tie", new Vector3(x, -1.10f, 2.58f), new Vector3(x, -4.2f, 7.2f), .43f, berthFrame);
            var ship = Node(berth, "Parked Detach Pod Lander", Vector3.zero);
            for (int cabin = 0; cabin < 2; cabin++)
            {
                float cx = (cabin == 0 ? -1 : 1) * DetachPodCourse.CabinOffset;
                float length = DetachPodCourse.CabinHalfLength * 2;
                float width = DetachPodCourse.CabinHalfWidth * 2;
                BeveledPart(ship, "Twin-cabin hull", new Vector3(cx, -.08f, 0), new Vector3(width + .14f, .23f, length + .2f), berthFrame, .06f);
                BeveledPart(ship, "Cabin deck inlay", new Vector3(cx, .045f, .1f), new Vector3(width * .78f, .045f, length * .81f), berthDeck, .018f);
                foreach (float side in new[] { -1f, 1f })
                {
                    float edge = cx + side * (width * .5f + .08f);
                    BeveledPart(ship, "Gunwale", new Vector3(edge, .05f, 0), new Vector3(.13f, .21f, length + .13f), berthTrim);
                    Fixture(ship, "Cyan running light", new Vector3(edge, .167f, .10f),
                        new Vector3(.041f, .032f, length * .78f), CurrentCyan, .47f);
                }
                for (int slot = 0; slot < 3; slot++)
                {
                    Vector2 p = DetachPodCourse.SlotCenter(slot);
                    Vector3 center = new Vector3(cx + p.x, .071f, p.y);
                    Shape(ship, "Module socket", center, new Vector3(.89f, .019f, .89f), berthShadow, PrimitiveType.Cylinder);
                    Shape(ship, "Socket collar", center - Vector3.up * .008f, new Vector3(.95f, .020f, .95f), berthCopper, PrimitiveType.Cylinder);
                    Fixture(ship, "Module pilot", center + Vector3.up * .022f, new Vector3(.15f, .019f, .15f),
                        slot == 0 ? CurrentCyan : slot == 1 ? ControlAmber : new Color32(186, 124, 255, 255), .4f);
                }
                float clampX = (cabin == 0 ? -1 : 1) * 2.6f;
                BeveledPart(berth, "Dock clamp pedestal", new Vector3(clampX, -.15f, -1.42f), new Vector3(.6f, .71f, 1.05f), berthFrame);
                BeveledPart(berth, "Dock clamp closed jaw", new Vector3(clampX * .87f, .24f, -1.42f), new Vector3(.89f, .24f, .64f), berthCopper);
                Fixture(berth, "Clamp locked lamp", new Vector3(clampX, .233f, -1.91f), new Vector3(.25f, .13f, .045f), ReadyGreen, .75f);
                Shape(ship, "Aft engine nozzle", new Vector3(cx, -.11f, -3.52f), new Vector3(.62f, .31f, .62f), berthTrim,
                    PrimitiveType.Cylinder).transform.localRotation = Quaternion.Euler(90, 0, 0);
                Shape(ship, "Dark nozzle bore", new Vector3(cx, -.11f, -3.836f), new Vector3(.45f, .018f, .45f),
                    berthShadow, PrimitiveType.Cylinder).transform.localRotation = Quaternion.Euler(90, 0, 0);
            }
            BeveledPart(ship, "Center spine", DetachPodRun.LanderSpine.Center, DetachPodRun.LanderSpine.Size,
                berthShadow, DetachPodRun.LanderSpine.Bevel);
            BeveledPart(ship, "Keel", DetachPodRun.LanderKeel.Center, DetachPodRun.LanderKeel.Size,
                berthShadow, DetachPodRun.LanderKeel.Bevel);
            BeveledPart(ship, "Prow", DetachPodRun.LanderProw.Center, DetachPodRun.LanderProw.Size,
                berthCopper, DetachPodRun.LanderProw.Bevel).transform.localRotation = Quaternion.Euler(-7f, 0f, 0f);
            BeveledPart(ship, "Aft engine block", DetachPodRun.LanderEngineBlock.Center, DetachPodRun.LanderEngineBlock.Size,
                berthFrame, DetachPodRun.LanderEngineBlock.Bevel);
        }
    }
}
