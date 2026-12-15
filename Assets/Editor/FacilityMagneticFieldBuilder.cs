using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace PolarityFacility
{
    public static partial class FacilityBuilder
    {
        private const string FieldScenePath = "Assets/Scenes/MagneticField.unity";
        private static readonly Color FieldEdge = new Color32(104, 217, 255, 174);
        private static readonly Color DetectorEdge = new Color32(123, 177, 216, 58);
        private static readonly Color NeutralTrace = new Color32(203, 229, 249, 181);
        private static readonly Color TangentTrace = new Color32(255, 199, 102, 248);

        [MenuItem("Tools/Polarity Facility/Rebuild Magnetic Field Scene")]
        public static void CreateMagneticFieldScene()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            BuildMaterials();
            Transform room = new GameObject("Deflection test chamber").transform;
            Transform guides = new GameObject("Field and detector boundaries").transform;
            Vector3 center = MagneticFieldDemo.Center;
            var fieldExtents = new Vector3(MagneticFieldDemo.FieldWidth, MagneticFieldDemo.FieldHeight, MagneticFieldDemo.FieldWidth);
            var detectorExtents = new Vector3(MagneticFieldDemo.DetectorWidth, MagneticFieldDemo.DetectorHeight, MagneticFieldDemo.DetectorWidth);
            Box("Instrument deck", new Vector3(0, -.19f, 0), new Vector3(10.2f, .38f, 10.2f), deck, room, false);
            Renderer volume = Box("Transparent field limits", center, fieldExtents * 2, ready, guides, false).GetComponent<Renderer>();
            volume.enabled = false;
            Box("Field base", new Vector3(0, .021f, 0), new Vector3(4.65f, .06f, 4.65f), dark, room, false);
            BoundsFrame(guides, "Field boundary", center, fieldExtents, .061f, FieldEdge, false);
            BoundsFrame(guides, "Detector limits", center, detectorExtents, .023f, DetectorEdge, true);

            var markings = new Transform[6];
            var axes = new[] { Vector3.up, Vector3.down, Vector3.forward, Vector3.back, Vector3.right, Vector3.left };
            for (int i = 0; i < axes.Length; i++) markings[i] = FieldGlyphs(guides, axes[i], i % 2 == 0);

            var source = new GameObject("Adjustable probe emitter").transform;
            Circle(source, "Emitter sight", Vector3.zero, .61f, .038f, FieldEdge);
            Circle(source, "Emitter pilot ring", Vector3.back * .13f, .66f, .025f, TangentTrace);
            Transform baseline = new GameObject("Straight reference").transform;
            for (int i = 0; i < 23; i++)
            {
                float start = (i + .10f) / 23;
                Guide(baseline, "Unpowered reference dash", .028f, new Color32(183, 205, 223, 141),
                    Vector3.forward * start, Vector3.forward * (start + .024f));
            }
            Transform hit = new GameObject("Detector hit").transform;
            Circle(hit, "Detected hit ring", Vector3.zero, .61f, .052f, TangentTrace);
            Circle(hit, "Detected hit outer ring", Vector3.zero, .81f, .025f, TangentTrace);
            for (int i = 0; i < 4; i++)
            {
                Vector3 ray = Quaternion.Euler(0, 0, i * 90) * Vector3.up;
                Guide(hit, "Target crosshair", .028f, TangentTrace, ray * .73f, ray * .96f);
            }
            Renderer status = Box("Detector status strip", new Vector3(0, .128f, -4.91f),
                new Vector3(1.32f, .054f, .042f), idle, room, false).GetComponent<Renderer>();

            Rigidbody body = Ball("Charged probe", center + Vector3.left * 4.32f, red, out var core, out var halo, out var tail);
            body.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
            body.isKinematic = true;
            body.GetComponent<Collider>().enabled = false;
            Object.DestroyImmediate(halo.gameObject);
            Object.DestroyImmediate(tail.gameObject);
            var approach = TraceLine("Straight entry", .090f, NeutralTrace);
            var bend = TraceLine("In-field trajectory", .156f, FieldEdge);
            var exit = TraceLine("Exit tangent", .125f, TangentTrace);
            Camera view = Lighting(false);
            view.orthographicSize = 6.58f;
            view.transform.position = center + new Vector3(6.3f, 10.8f, -19.8f);
            view.transform.LookAt(center);

            var setup = new SerializedObject(new GameObject("Uniform field experiment").AddComponent<MagneticFieldDemo>());
            Put(setup, "probe", body.transform);
            Put(setup, "emitter", source);
            Put(setup, "straightReference", baseline);
            Put(setup, "hitMarker", hit);
            Put(setup, "shell", core);
            Put(setup, "volume", volume);
            Put(setup, "detectorLamp", status);
            PutArray(setup, "glyphs", markings);
            Put(setup, "approachLine", approach);
            Put(setup, "fieldLine", bend);
            Put(setup, "tangentLine", exit);
            Put(setup, "positive", red);
            Put(setup, "negative", blue);
            Put(setup, "idle", idle);
            Put(setup, "live", ready);
            Put(setup, "fieldOn", ready);
            Put(setup, "fieldOff", idle);
            Put(setup, "view", view);
            setup.ApplyModifiedPropertiesWithoutUndo();
            SavePlayableScene(scene, FieldScenePath);
        }

        private static LineRenderer TraceLine(string name, float width, Color tint)
        {
            var line = Line(name, 0, width);
            line.startColor = line.endColor = tint;
            line.numCapVertices = 4;
            return line;
        }

        private static void BoundsFrame(Transform parent, string name, Vector3 center, Vector3 extents,
            float width, Color tint, bool cornersOnly)
        {
            for (int dimension = 0; dimension < 3; dimension++)
            for (int first = -1; first <= 1; first += 2)
            for (int second = -1; second <= 1; second += 2)
            {
                Vector3 offset = Vector3.zero;
                offset[(dimension + 1) % 3] = first * extents[(dimension + 1) % 3];
                offset[(dimension + 2) % 3] = second * extents[(dimension + 2) % 3];
                Vector3 halfSide = Vector3.zero;
                halfSide[dimension] = extents[dimension];
                Vector3 start = center + offset - halfSide;
                Vector3 end = center + offset + halfSide;
                if (cornersOnly)
                {
                    Guide(parent, name, width, tint, start, Vector3.Lerp(start, end, .15f));
                    Guide(parent, name, width, tint, Vector3.Lerp(start, end, .85f), end);
                }
                else Guide(parent, name, width, tint, start, end);
            }
        }

        private static Transform FieldGlyphs(Transform parent, Vector3 axis, bool positive)
        {
            var group = new GameObject("Field direction " + axis).transform;
            group.SetParent(parent, false);
            Color pulseColor = positive ? new Color32(104, 219, 255, 251) : new Color32(255, 183, 103, 251);
            Color color = pulseColor;
            color.a = .55f;
            var pulses = new LineRenderer[9];
            Vector3 basePosition = MagneticFieldDemo.Center + Vector3.down * (MagneticFieldDemo.FieldHeight - .06f);
            for (int x = -1; x <= 1; x++)
            for (int z = -1; z <= 1; z++)
            {
                Vector3 origin = basePosition + new Vector3(x * 1.30f, 0, z * 1.30f);
                int index = (x + 1) * 3 + z + 1;
                if (axis.y != 0)
                {
                    var mark = new GameObject(positive ? "Out-of-plane dot" : "Into-plane cross").transform;
                    mark.SetParent(group, false);
                    mark.SetPositionAndRotation(origin, Quaternion.LookRotation(Vector3.up, Vector3.forward));
                    Circle(mark, "Field glyph outline", Vector3.zero, .23f, .048f, color);
                    pulses[index] = Circle(mark, "Field ring pulse", Vector3.zero, .23f, .076f, pulseColor);
                    if (positive) Circle(mark, "Field glyph dot", Vector3.zero, .039f, .066f, color);
                    else
                    {
                        Guide(mark, "Cross stroke", .041f, color, new Vector3(-.09f, -.09f, 0), new Vector3(.09f, .09f, 0));
                        Guide(mark, "Cross stroke", .041f, color, new Vector3(-.09f, .09f, 0), new Vector3(.09f, -.09f, 0));
                    }
                }
                else
                {
                    var mark = new GameObject("Flowing field arrow").transform;
                    mark.SetParent(group, false);
                    mark.SetPositionAndRotation(origin, Quaternion.LookRotation(axis));
                    Guide(mark, "Field arrow shaft", .051f, color, new Vector3(0, 0, -.32f), new Vector3(0, 0, .33f));
                    Guide(mark, "Field arrow head", .060f, pulseColor,
                        new Vector3(.16f, 0, .12f), new Vector3(0, 0, .33f), new Vector3(-.16f, 0, .12f));
                    pulses[index] = Guide(mark, "Traveling shaft pulse", .108f, pulseColor,
                        new Vector3(0, 0, -.32f), new Vector3(0, 0, -.14f));
                }
            }
            var animation = new SerializedObject(group.gameObject.AddComponent<MagneticFieldGlyphFlow>());
            PutArray(animation, "pulses", pulses);
            animation.FindProperty("rings").boolValue = axis.y != 0;
            animation.FindProperty("outward").boolValue = positive;
            animation.FindProperty("tint").colorValue = pulseColor;
            animation.ApplyModifiedPropertiesWithoutUndo();
            return group;
        }

        private static LineRenderer Circle(Transform parent, string label, Vector3 center, float radius, float width, Color tint)
        {
            var points = new Vector3[49];
            for (int i = 0; i < points.Length; i++)
            {
                float angle = i * 2 * Mathf.PI / (points.Length - 1);
                points[i] = center + new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0) * radius;
            }
            return Guide(parent, label, width, tint, points);
        }

        private static LineRenderer Guide(Transform parent, string label, float width, Color tint, params Vector3[] points)
        {
            var line = Line(label, points.Length, width);
            line.transform.SetParent(parent, false);
            line.useWorldSpace = false;
            line.startColor = line.endColor = tint;
            line.SetPositions(points);
            return line;
        }

        private sealed partial class FoundryArt
        {
            internal void DressMagneticFieldScene()
            {
                var root = new GameObject("Foundry finish · beam chamber").transform;
                var demo = new SerializedObject(Object.FindFirstObjectByType<MagneticFieldDemo>());
                Transform room = GameObject.Find("Deflection test chamber").transform;
                Transform deck = room.Find("Instrument deck");
                Refinish(deck, shell, .11f);
                DeckFacade(root, -5.10f, 5.10f, -5.10f, 0, 3.02f, "08");
                DressFieldInstruments(root, room.Find("Field base"));
                Rigidbody core = Find<Transform>(demo, "probe").GetComponent<Rigidbody>();
                DressCore(root, core, north);
                BindCoreMaterials(demo, "positive", "negative");
                var volume = Find<Renderer>(demo, "volume");
                Material activeVolume = ArtMaterial("Energized field envelope", "Polarity/Field Volume", 38, 146, 215);
                activeVolume.color = new Color(.13f, .57f, .85f, .063f);
                Material inactiveVolume = ArtMaterial("Unpowered field envelope", "Polarity/Field Volume", 105, 138, 162);
                inactiveVolume.color = new Color(.45f, .57f, .68f, .023f);
                Put(demo, "fieldOn", activeVolume);
                Put(demo, "fieldOff", inactiveVolume);
                volume.enabled = true;
                volume.sharedMaterial = activeVolume;
                volume.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                volume.receiveShadows = false;
                foreach (var line in Object.FindObjectsByType<LineRenderer>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                    line.sharedMaterial = signal;

                Transform emitter = Find<Transform>(demo, "emitter");
                Disc(emitter, "Calibrated launch collar", emitter.position, 1.21f, .18f, edge, collar).transform.localRotation =
                    Quaternion.Euler(90, 0, 0);
                Disc(emitter, "Collar seal", emitter.position, 1.18f, .048f, rib, lampCollar).transform.localRotation =
                    Quaternion.Euler(90, 0, 0);
                demo.ApplyModifiedPropertiesWithoutUndo();
                SetupRoomCamera(Camera.main, root, MagneticFieldDemo.Center, new Vector3(6.3f, 10.8f, -19.8f), 6.58f);
                BuildFoundry(root, new Vector3(1.3f, -.75f, 4.8f));
            }

            private void DressFieldInstruments(Transform root, Transform fieldBase)
            {
                Refinish(fieldBase, recess, .045f);
                for (int row = -4; row <= 4; row++)
                for (int column = -4; column <= 4; column++)
                {
                    bool underField = Mathf.Abs(row) <= 2 && Mathf.Abs(column) <= 2;
                    Box("Beam chamber tread", new Vector3(column * 1.08f, underField ? .052f : .020f, row * 1.08f),
                        new Vector3(1.054f, .037f, 1.054f), underField ? armor : (row + column) % 3 == 0 ? top : lightTop, root, false);
                }
                for (int side = -1; side <= 1; side += 2)
                {
                    Box("Front and rear sill", new Vector3(0, .05f, side * 4.98f), new Vector3(9.84f, .12f, .17f), edge, root, false);
                    Box("Side sill", new Vector3(side * 4.98f, .05f, 0), new Vector3(.17f, .12f, 9.84f), edge, root, false);
                    Box("Field supply seam", new Vector3(0, .081f, side * 2.39f), new Vector3(4.73f, .038f, .064f), tracer, root, false);
                    Box("Field supply seam", new Vector3(side * 2.39f, .081f, 0), new Vector3(.064f, .038f, 4.73f), tracer, root, false);
                    for (int corner = -1; corner <= 1; corner += 2)
                    {
                        Vector3 foundation = new Vector3(side * 2.62f, 0, corner * 2.62f);
                        Refinish(Box("Field coil plinth", foundation + Vector3.up * .13f, new Vector3(.80f, .26f, .81f),
                            armor, root, false), armor, .055f);
                        Disc(root, "Induction coil housing", foundation + Vector3.up * .50f, .66f, .71f, shell);
                        for (int ring = 0; ring < 3; ring++)
                            Disc(root, "Wound conductor", foundation + Vector3.up * (.34f + ring * .18f), .69f, .059f,
                                ring == 1 ? brass : edge, collar);
                        SocketSkin(root, foundation + Vector3.up * .86f, .35f, pilot, out _);
                        Pipe(root, foundation + new Vector3(side * .31f, .17f, 0),
                            new Vector3(side * 4.88f, .17f, corner * 2.62f), .062f, patina);
                        Vector3 cornerFoot = new Vector3(side * 4.82f, .09f, corner * 4.82f);
                        Refinish(Box("Detector mount", cornerFoot + Vector3.up * .38f,
                            new Vector3(.44f, .77f, .46f), shell, root, false), shell, .057f);
                        Box("Detector status lens", cornerFoot + Vector3.up * .78f,
                            new Vector3(.27f, .074f, .25f), pilot, root, false);
                    }
                }
            }
        }
    }
}
