using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace PolarityFacility
{
    public static partial class FacilityBuilder
    {
        private const string RampScenePath = "Assets/Scenes/MagneticRamp.unity";
        private const string RampMeshPath = "Assets/Scenes/MagneticRampTrack.asset";
        private const float RampThickness = .23f, ReceiverHalfWidth = 2.55f;
        private const float RampReceiverCenter = 10.54f;

        [MenuItem("Tools/Polarity Facility/Rebuild Magnetic Ramp Scene")]
        public static void CreateMagneticRampScene()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            BuildMaterials();
            detail = new GameObject("Ramp instrumentation").transform;
            Transform decks = new GameObject("Ramp structures").transform;
            var surface = new GameObject("Continuous launch deck", typeof(MeshFilter), typeof(MeshRenderer), typeof(MeshCollider));
            surface.transform.SetParent(decks, false);
            Mesh ramp = BuildRampMesh();
            surface.GetComponent<MeshFilter>().sharedMesh = ramp;
            surface.GetComponent<MeshRenderer>().sharedMaterials = new[] { deck, steel };
            var track = surface.GetComponent<MeshCollider>();
            track.sharedMesh = ramp;

            float near = MagneticRampDemo.ReceiverStart;
            float far = MagneticRampDemo.ReceiverEnd;
            float height = MagneticRampDemo.ReceiverHeight;
            var catchDeck = Box("Receiving deck", new Vector3((near + far) * .5f, height - .21f, 0),
                new Vector3(far - near, .42f, ReceiverHalfWidth * 2), deck, decks, true);
            Box("Receiver end stop", new Vector3(far - .10f, height + .30f, 0),
                new Vector3(.20f, .60f, ReceiverHalfWidth * 2), dark, decks, true);
            var receiverLamp = Socket(new Vector3(RampReceiverCenter, height, 0), .95f, idle, "Ramp landing receiver");

            Vector3 b = MagneticRampDemo.Anchor;
            Box("Magnet cradle", new Vector3(b.x, b.y - .62f, 0),
                new Vector3(1.7f, .27f, 2.55f), steel, decks, true);
            var switchLamps = new Renderer[2];
            for (int side = -1; side <= 1; side += 2)
            {
                float z = side * (MagneticRampDemo.TrackHalfWidth - .17f);
                switchLamps[(side + 1) / 2] = RampPlate("Switch band lamp", MagneticRampDemo.SwitchStart,
                    MagneticRampDemo.SwitchEnd, z, .09f, .035f, idle, detail).GetComponent<Renderer>();
                Box("Magnet clamp", b + new Vector3(0, -.28f, side * .56f),
                    new Vector3(.56f, .43f, .22f), dark, decks, false);
            }
            Renderer meterLamp = RampPlate("Speed meter", MagneticRampDemo.Meter - .022f, MagneticRampDemo.Meter + .022f,
                0, 4.23f, .033f, idle, detail).GetComponent<Renderer>();
            RampPlate("Ramp end marking", MagneticRampDemo.RampLip - .15f, MagneticRampDemo.RampLip,
                0, 4.31f, .024f, stripe, detail);

            Rigidbody runner = Ball("Sphere A", MagneticRampDemo.Spawn, red, out var shell, out var aHalo, out var trail);
            runner.linearDamping = .04f;
            runner.angularDamping = .12f;
            runner.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
            runner.isKinematic = true;
            Rigidbody anchor = Ball("Mounted sphere B", b, blue, out _, out var bHalo, out var bTrail);
            anchor.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
            anchor.isKinematic = true;
            Object.DestroyImmediate(aHalo.gameObject);
            Object.DestroyImmediate(bHalo.gameObject);
            Object.DestroyImmediate(bTrail.gameObject);
            trail.startWidth = .14f;
            trail.time = .46f;

            Camera view = Lighting(false);
            Vector3 focus = new Vector3(4.17f, -.45f, .06f);
            view.orthographicSize = 5.48f;
            view.transform.position = focus + new Vector3(2.15f, 5.25f, -24);
            view.transform.LookAt(focus);

            var demo = new SerializedObject(new GameObject("Magnetic ramp simulation").AddComponent<MagneticRampDemo>());
            Put(demo, "runner", runner);
            Put(demo, "anchor", anchor.transform);
            Put(demo, "track", track);
            Put(demo, "receiver", catchDeck.GetComponent<Collider>());
            Put(demo, "shell", shell);
            Put(demo, "meterLamp", meterLamp);
            Put(demo, "receiverLamp", receiverLamp);
            PutArray(demo, "switchLamps", switchLamps);
            Put(demo, "north", red);
            Put(demo, "south", blue);
            Put(demo, "idle", idle);
            Put(demo, "live", ready);
            Put(demo, "field", Line("Magnetic field", 4, .027f));
            Put(demo, "trail", trail);
            demo.ApplyModifiedPropertiesWithoutUndo();
            SavePlayableScene(scene, RampScenePath);
        }

        private static Transform RampPlate(string label, float from, float to, float z, float width, float lift,
            Material material, Transform parent)
        {
            var start = new Vector3(from, MagneticRampDemo.SurfaceHeight(from), z);
            var end = new Vector3(to, MagneticRampDemo.SurfaceHeight(to), z);
            var plate = Box(label, (start + end) * .5f + Vector3.up * lift,
                new Vector3((end - start).magnitude, .025f, width), material, parent, false);
            plate.rotation = Quaternion.FromToRotation(Vector3.right, end - start);
            return plate;
        }

        private static Mesh BuildRampMesh()
        {
            const int curveSections = 12;
            var stations = new List<float> { MagneticRampDemo.TrackStart };
            for (int i = 0; i <= curveSections; i++)
                stations.Add(MagneticRampDemo.TransitionEnd * i / curveSections);
            stations.Add(MagneticRampDemo.RampLip);

            float halfWidth = MagneticRampDemo.TrackHalfWidth;
            var vertices = new List<Vector3>();
            var surface = new List<int>();
            var shell = new List<int>();
            foreach (float x in stations)
            {
                float y = MagneticRampDemo.SurfaceHeight(x);
                vertices.Add(new Vector3(x, y, -halfWidth));
                vertices.Add(new Vector3(x, y, halfWidth));
                vertices.Add(new Vector3(x, y - RampThickness, halfWidth));
                vertices.Add(new Vector3(x, y - RampThickness, -halfWidth));
            }
            for (int station = 0; station < stations.Count - 1; station++)
            for (int side = 0; side < 4; side++)
            {
                int a = station * 4 + side;
                int b = station * 4 + (side + 1) % 4;
                var triangles = side == 0 ? surface : shell;
                AddRampQuad(triangles, a, b, b + 4, a + 4);
            }
            int last = (stations.Count - 1) * 4;
            AddRampQuad(shell, 0, 3, 2, 1);
            AddRampQuad(shell, last, last + 1, last + 2, last + 3);
            var mesh = new Mesh { name = "Magnetic ramp collision deck", subMeshCount = 2 };
            mesh.SetVertices(vertices);
            mesh.SetTriangles(surface, 0);
            mesh.SetTriangles(shell, 1);
            mesh.RecalculateNormals();

            var previous = AssetDatabase.LoadAssetAtPath<Mesh>(RampMeshPath);
            if (previous == null)
            {
                AssetDatabase.CreateAsset(mesh, RampMeshPath);
                return mesh;
            }
            EditorUtility.CopySerialized(mesh, previous);
            Object.DestroyImmediate(mesh);
            return previous;
        }

        private static void AddRampQuad(List<int> triangles, int a, int b, int c, int d)
        {
            triangles.Add(a);
            triangles.Add(b);
            triangles.Add(d);
            triangles.Add(b);
            triangles.Add(c);
            triangles.Add(d);
        }

        private sealed partial class FoundryArt
        {
            internal void DressMagneticRampScene()
            {
                var root = new GameObject("Foundry finish · magnetic launch bay").transform;
                var demo = new SerializedObject(Object.FindFirstObjectByType<MagneticRampDemo>());
                Transform decks = GameObject.Find("Ramp structures").transform;
                Transform deck = decks.Find("Continuous launch deck");
                deck.GetComponent<Renderer>().sharedMaterials = new[] { top, armor };
                Transform receiver = decks.Find("Receiving deck");
                Refinish(receiver, top, .042f);
                AddTreads(receiver, root, false);
                FrameDeck(decks.Find("Receiver end stop"), root, armor);
                DeckFacade(root, MagneticRampDemo.TrackStart, -.05f, -MagneticRampDemo.TrackHalfWidth,
                    0, 3.24f, "07");
                DeckFacade(root, MagneticRampDemo.ReceiverStart, MagneticRampDemo.ReceiverEnd, -ReceiverHalfWidth,
                    MagneticRampDemo.ReceiverHeight, 3.17f, "F1");
                Hazard(root, MagneticRampDemo.ReceiverStart, MagneticRampDemo.ReceiverHeight,
                    -ReceiverHalfWidth + .19f, ReceiverHalfWidth - .19f, 1);
                DressIncline(root);
                Transform anchor = Find<Transform>(demo, "anchor");
                DressRampMagnet(root, decks, anchor.position);
                DressCore(root, anchor.GetComponent<Rigidbody>(), south);
                DressCore(root, Find<Rigidbody>(demo, "runner"), north);
                BindCoreMaterials(demo, "north", "south");
                Find<LineRenderer>(demo, "field").sharedMaterial = signal;
                Find<TrailRenderer>(demo, "trail").sharedMaterial = signal;
                ReplaceLampAt(demo, "receiverLamp", root, .95f);
                demo.ApplyModifiedPropertiesWithoutUndo();

                SetupRoomCamera(Camera.main, root, new Vector3(4.17f, -.52f, .08f),
                    new Vector3(2.62f, 5.18f, -25f), 5.45f);
                BuildFoundry(root, new Vector3(8.85f, -.48f, 2.0f));
            }

            private void DressIncline(Transform root)
            {
                const float edge = MagneticRampDemo.TrackHalfWidth - .14f;
                float left = MagneticRampDemo.TrackStart;
                float lip = MagneticRampDemo.RampLip;
                for (int i = 0; i < 24; i++)
                {
                    float from = Mathf.Lerp(left, lip, i / 24f);
                    float to = Mathf.Lerp(left, lip, (i + 1) / 24f);
                    RampPlate("Segmented ramp tread", from + .015f, to - .015f, 0, 4.19f, .009f,
                        i % 4 == 0 ? top : lightTop, root);
                }
                for (int side = -1; side <= 1; side += 2)
                {
                    float z = side * edge;
                    RampPlate("Intake guide light", left + .16f, -.22f, z, .049f, .048f, pilot, root);
                    RampPlate("Ramp edge casing", MagneticRampDemo.TransitionEnd, lip - .02f, side * (edge + .12f),
                        .105f, -.079f, armor, root);
                    RampPlate("Ramp edge light", 1.12f, MagneticRampDemo.SwitchStart - .12f, z, .048f, .043f, pilot, root);
                    RampPlate("Ramp edge light", MagneticRampDemo.SwitchEnd + .12f, lip - .20f, z, .048f, .043f, pilot, root);
                    for (int i = 0; i < 4; i++)
                    {
                        float from = MagneticRampDemo.SwitchStart + i * .223f;
                        RampPlate("Switch timing stripe", from, from + .13f, side * 1.75f, .47f, .029f, safety, root);
                    }
                    var beamStart = new Vector3(.05f, -1.13f, side * 1.91f);
                    var beamEnd = new Vector3(lip - .23f, MagneticRampDemo.SurfaceHeight(lip) - .53f, side * 1.91f);
                    if (side > 0)
                        Beam(root, "Rear ramp truss", beamStart, beamEnd, .25f, .24f, shell);
                    else
                    {
                        // The open front bay keeps the mounted sphere visible from the room camera.
                        Beam(root, "Front intake bracket", beamStart, Vector3.Lerp(beamStart, beamEnd, .19f), .25f, .24f, shell);
                        Beam(root, "Front lip bracket", Vector3.Lerp(beamStart, beamEnd, .54f), beamEnd, .25f, .24f, shell);
                    }
                    for (int i = 0; i < 3; i++)
                    {
                        if (side < 0 && i == 1) continue;
                        float x = 1.02f + i * 1.76f;
                        Beam(root, "Triangular ramp brace", new Vector3(x - .85f, -.98f + i * .30f, side * 1.92f),
                            new Vector3(x, MagneticRampDemo.SurfaceHeight(x) - .23f, side * 1.92f), .18f, .20f, armor);
                    }
                }
                RampPlate("Safety yellow ramp lip", lip - .19f, lip - .015f, 0, 4.34f, .036f, safety, root);
            }

            private void DressRampMagnet(Transform root, Transform decks, Vector3 center)
            {
                FrameDeck(decks.Find("Magnet cradle"), root, shell);
                foreach (Transform child in decks)
                    if (child.name == "Magnet clamp") Refinish(child, edge, .039f);
                Vector3 seat = center - Vector3.up * MagnetRules.Radius;
                SocketSkin(root, seat, .63f, pilot, out _);
                for (int side = -1; side <= 1; side += 2)
                {
                    float z = side * 1.05f;
                    Box("Cradle status lamp", new Vector3(center.x, seat.y + .061f, z),
                        new Vector3(.95f, .043f, .075f), live, root, false);
                    Pipe(root, new Vector3(center.x - .63f, seat.y - .54f, z),
                        new Vector3(center.x + .62f, seat.y - .54f, z), .083f, patina);
                }
                var chassis = Box("Suspended magnet chassis", center + new Vector3(0, -1.90f, 0),
                    new Vector3(1.40f, 2.42f, 1.81f), shell, root, false);
                Refinish(chassis, armor, .078f);
                Box("Chassis vent backing", center + new Vector3(0, -1.23f, -.948f),
                    new Vector3(.99f, .51f, .08f), recess, root, false);
                for (int i = 0; i < 4; i++)
                    Box("Chassis grille", center + new Vector3(0, -1.43f + i * .13f, -.994f),
                        new Vector3(.85f, .036f, .036f), i == 0 ? pilot : edge, root, false);
                Beam(root, "Cradle suspension", new Vector3(-.22f, -2.02f, 0),
                    center + new Vector3(-.44f, -1.40f, 0), .35f, .39f, rib);
            }
        }
    }
}
