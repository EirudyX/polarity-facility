using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace PolarityFacility
{
    public static partial class FacilityBuilder
    {
        private const string ElasticScenePath = "Assets/Scenes/ElasticLauncher.unity";
        private const float CoilSeparation = .49f;
        private const float CoilRadius = .165f;
        private const float ReceiverCenter = 4.63f;
        private const int CoilTurns = 5, CoilSteps = 100;

        [MenuItem("Tools/Polarity Facility/Rebuild Elastic Launcher Scene")]
        public static void CreateElasticLauncherScene()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            BuildMaterials();
            Transform decks = new GameObject("Elastic launcher decks").transform;
            detail = new GameObject("Elastic launcher hardware").transform;
            float intakeHeight = ElasticLauncherDemo.PlateEntry.y;
            BuildElasticDeck("Intake deck", ElasticLauncherDemo.IntakeStart, ElasticLauncherDemo.IntakeEnd, intakeHeight, decks);
            Transform receiver = BuildElasticDeck("Elevated receiver", ElasticLauncherDemo.ReceiverStart,
                ElasticLauncherDemo.ReceiverEnd, ElasticLauncherDemo.ReceiverHeight, decks);
            var receiverPosition = new Vector3(ReceiverCenter, ElasticLauncherDemo.ReceiverHeight, 0);
            Renderer receiverLamp = Socket(receiverPosition, .77f, idle, "Spring landing receiver");
            Box("Receiver end stop", new Vector3(6.48f, ElasticLauncherDemo.ReceiverHeight + .25f, 0),
                new Vector3(.14f, .50f, 2.62f), dark, decks, true);
            Box("Launcher base", new Vector3(.12f, -1.30f, 0), new Vector3(2.15f, .40f, 2.62f), dark, decks, false);
            for (int side = -1; side <= 1; side += 2)
            {
                float guideEnd = ElasticLauncherDemo.PlateEntry.x - .03f;
                float guideWidth = guideEnd - ElasticLauncherDemo.IntakeEnd;
                Box("Cradle guide", new Vector3(guideEnd - guideWidth * .5f, intakeHeight + .113f, side * .455f),
                    new Vector3(guideWidth + .07f, .14f, .14f), steel, detail, false);
                Box("Receiver shoulder", new Vector3(4.75f, ElasticLauncherDemo.ReceiverHeight + .055f, side * 1.23f),
                    new Vector3(3.53f, .11f, .11f), pale, decks, false);
            }

            Vector3 face = ElasticLauncherDemo.Seat - ElasticLauncherDemo.LaunchAxis * MagnetRules.Radius;
            Vector3 foundation = face - ElasticLauncherDemo.LaunchAxis * ElasticLauncherDemo.SpringLength;
            Quaternion axisRotation = Quaternion.FromToRotation(Vector3.up, ElasticLauncherDemo.LaunchAxis);
            var pack = new GameObject("Compression pack").transform;
            pack.SetParent(detail);
            pack.SetPositionAndRotation(foundation, axisRotation);
            var carriage = new GameObject("Moving carriage").transform;
            carriage.SetParent(detail);
            carriage.SetPositionAndRotation(face, axisRotation);
            ElasticPart("Strike plate", carriage, new Vector3(0, -.055f, 0),
                new Vector3(ElasticLauncherDemo.PlateHalfWidth * 2, .11f, 1.36f), pale);
            ElasticPart("Strike grip", carriage, new Vector3(0, -.017f, 0), new Vector3(.43f, .04f, .69f), dark);
            Renderer launcherLamp = ElasticPart("Launch indicator", carriage, new Vector3(0, -.058f, -.70f),
                new Vector3(.59f, .061f, .035f), idle).GetComponent<Renderer>();
            var housing = new GameObject("Fixed spring housing").transform;
            housing.SetParent(detail);
            housing.SetPositionAndRotation(foundation, axisRotation);
            ElasticPart("Spring bed", housing, new Vector3(0, -.10f, 0), new Vector3(.68f, .20f, 1.53f), steel);
            for (int side = -1; side <= 1; side += 2)
            {
                float z = side * CoilSeparation;
                ElasticPart("Spring footing", housing, new Vector3(0, -.24f, z), new Vector3(.33f, .37f, .34f), dark);
                var coil = Line("Spring coil", CoilSteps + 1, .045f);
                coil.transform.SetParent(pack, false);
                coil.useWorldSpace = false;
                coil.startColor = coil.endColor = new Color32(242, 170, 68, 255);
                for (int i = 0; i <= CoilSteps; i++)
                    coil.SetPosition(i, ElasticCoilPoint((float)i / CoilSteps) + Vector3.forward * z);
            }
            ElasticPart("Gauge backing", detail, new Vector3(.29f, -.94f, -1.31f),
                new Vector3(1.06f, .18f, .07f), dark);
            var gauge = new Renderer[6];
            for (int i = 0; i < gauge.Length; i++)
                gauge[i] = ElasticPart("Stroke segment", detail, new Vector3(-.111f + i * .16f, -.94f, -1.355f),
                    new Vector3(.116f, .055f, .027f), idle).GetComponent<Renderer>();

            Rigidbody runner = Ball("Sphere B", ElasticLauncherDemo.Spawn, blue, out _, out var halo, out var trail);
            runner.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
            runner.isKinematic = true;
            runner.constraints = RigidbodyConstraints.FreezePositionZ;
            Object.DestroyImmediate(halo.gameObject);
            trail.startColor = new Color32(112, 223, 255, 226);
            trail.endColor = new Color32(74, 151, 255, 0);
            trail.startWidth = .16f;
            trail.time = .48f;

            Camera view = Lighting(false);
            view.orthographicSize = 4.11f;
            view.transform.position = new Vector3(4.02f, 8.35f, -17.9f);
            view.transform.LookAt(new Vector3(1.65f, -.30f, 0));
            RenderSettings.fogColor = view.backgroundColor;

            var demo = new SerializedObject(new GameObject("Elastic launcher simulation").AddComponent<ElasticLauncherDemo>());
            Put(demo, "runner", runner);
            Put(demo, "carriage", carriage);
            Put(demo, "springPack", pack);
            Put(demo, "receiverDeck", receiver.GetComponent<Collider>());
            Put(demo, "launcherLamp", launcherLamp);
            Put(demo, "receiverLamp", receiverLamp);
            PutArray(demo, "chargeLamps", gauge);
            Put(demo, "idle", idle);
            Put(demo, "live", ready);
            Put(demo, "trail", trail);
            demo.ApplyModifiedPropertiesWithoutUndo();
            SavePlayableScene(scene, ElasticScenePath);
        }

        private static Transform BuildElasticDeck(string name, float from, float to, float height, Transform parent) =>
            Box(name, new Vector3((from + to) * .5f, height - .19f, 0),
                new Vector3(to - from, .38f, 2.62f), steel, parent, true);

        private static Transform ElasticPart(string name, Transform parent, Vector3 position, Vector3 scale, Material finish)
        {
            Transform part = Box(name, Vector3.zero, scale, finish, parent, false);
            part.localPosition = position;
            part.localRotation = Quaternion.identity;
            return part;
        }

        private static Vector3 ElasticCoilPoint(float t)
        {
            float angle = t * (2 * Mathf.PI * CoilTurns);
            return new Vector3(CoilRadius * Mathf.Cos(angle), ElasticLauncherDemo.SpringLength * t,
                CoilRadius * Mathf.Sin(angle));
        }

        private sealed partial class FoundryArt
        {
            internal void DressElasticScene()
            {
                var root = new GameObject("Foundry finish · spring test bay").transform;
                var demo = new SerializedObject(Object.FindFirstObjectByType<ElasticLauncherDemo>());
                Transform decks = GameObject.Find("Elastic launcher decks").transform;
                Transform fittings = GameObject.Find("Elastic launcher hardware").transform;
                foreach (string name in new[] { "Intake deck", "Elevated receiver" })
                {
                    Transform platform = decks.Find(name);
                    Refinish(platform, top, .035f);
                    AddTreads(platform, root, false);
                }
                FrameDeck(decks.Find("Receiver end stop"), root, armor);
                FrameDeck(decks.Find("Launcher base"), root, shell);
                float intakeHeight = ElasticLauncherDemo.PlateEntry.y;
                DeckFacade(root, ElasticLauncherDemo.IntakeStart, ElasticLauncherDemo.IntakeEnd, -1.31f, intakeHeight, 2.85f, "06");
                DeckFacade(root, ElasticLauncherDemo.ReceiverStart, ElasticLauncherDemo.ReceiverEnd, -1.31f,
                    ElasticLauncherDemo.ReceiverHeight, 3.25f, "E1");
                Hazard(root, ElasticLauncherDemo.ReceiverStart, ElasticLauncherDemo.ReceiverHeight, -1.19f, 1.19f, 1);
                for (int side = -1; side <= 1; side += 2)
                {
                    float edgeZ = side * 1.24f;
                    Box("Approach rail", new Vector3(-2.02f, intakeHeight + .054f, edgeZ),
                        new Vector3(2.36f, .11f, .12f), shell, root, false);
                    Box("Approach rail light", new Vector3(-2.02f, intakeHeight + .114f, edgeZ),
                        new Vector3(2.34f, .016f, .037f), pilot, root, false);
                    Box("Receiver rail light", new Vector3(4.75f, ElasticLauncherDemo.ReceiverHeight + .113f, edgeZ),
                        new Vector3(3.45f, .016f, .037f), pilot, root, false);
                    Box("Launcher chassis support", new Vector3(-.29f, -2.24f, side * .90f),
                        new Vector3(.42f, 1.89f, .33f), shell, root, false);
                    Pipe(root, new Vector3(-.91f, -1.88f, side * .87f),
                        new Vector3(.47f, -1.43f, side * .87f), .079f, patina);
                }
                for (int i = 0; i < 3; i++)
                for (int side = -1; side <= 1; side += 2)
                {
                    Transform arrow = Box("Approach chevron", new Vector3(-1.69f + .25f * i, intakeHeight + .026f, side * .16f),
                        new Vector3(.055f, .014f, .35f), safety, root, false);
                    arrow.rotation = Quaternion.Euler(0, side * -40, 0);
                }
                foreach (Transform part in fittings)
                    if (part.name == "Cradle guide") Refinish(part, edge, .018f);
                    else if (part.name == "Gauge backing") Refinish(part, armor, .025f);

                DressSpringMechanism(Find<Transform>(demo, "carriage"), Find<Transform>(demo, "springPack"),
                    fittings.Find("Fixed spring housing"));
                DressCore(root, Find<Rigidbody>(demo, "runner"), south);
                Find<TrailRenderer>(demo, "trail").sharedMaterial = signal;
                Put(demo, "idle", idle);
                Put(demo, "live", live);
                ReplaceLampAt(demo, "receiverLamp", root, .77f);
                demo.ApplyModifiedPropertiesWithoutUndo();
                SetupRoomCamera(Camera.main, root, new Vector3(1.61f, -.37f, .08f),
                    new Vector3(1.32f, 8.25f, -18.6f), 3.80f);
                BuildFoundry(root, new Vector3(4.5f, -.40f, 2.4f));
            }

            private void DressSpringMechanism(Transform carriage, Transform pack, Transform housing)
            {
                Refinish(carriage.Find("Strike plate"), edge, .045f);
                Refinish(carriage.Find("Strike grip"), recess, .016f);
                Refinish(housing.Find("Spring bed"), armor, .035f);
                foreach (Transform part in housing)
                    if (part.name == "Spring footing") Refinish(part, shell, .029f);
                foreach (LineRenderer placeholder in pack.GetComponentsInChildren<LineRenderer>())
                    Object.DestroyImmediate(placeholder.gameObject);

                Mesh coil = SaveMesh("Launcher coil", MakeElasticCoil());
                Material temperedSteel = ArtMaterial("Tempered spring steel", "Standard", 201, 134, 56, .44f, .54f,
                    new Color(.13f, .049f, .009f));
                for (int side = -1; side <= 1; side += 2)
                {
                    float z = side * CoilSeparation;
                    var spring = new GameObject("Tempered spring", typeof(MeshFilter), typeof(MeshRenderer));
                    spring.transform.SetParent(pack, false);
                    spring.transform.localPosition = Vector3.forward * z;
                    spring.GetComponent<MeshFilter>().sharedMesh = coil;
                    spring.GetComponent<MeshRenderer>().sharedMaterial = temperedSteel;
                    ElasticPart("Spring retaining cap", carriage, new Vector3(0, -.14f, z),
                        new Vector3(.31f, .08f, .33f), shell);
                    ElasticPart("Slide bearing", housing, new Vector3(.22f, .34f, side * .80f),
                        new Vector3(.14f, .91f, .11f), armor);
                    ElasticPart("Slide rail", housing, new Vector3(.22f, .49f, side * .86f),
                        new Vector3(.061f, .97f, .045f), edge);
                    ElasticPart("Slide shoe", carriage, new Vector3(.22f, -.12f, side * .80f),
                        new Vector3(.26f, .21f, .14f), safety);
                }
                ElasticPart("Piston sleeve", housing, new Vector3(0, .15f, 0), new Vector3(.24f, .43f, .25f), rib);
                ElasticPart("Piston rod", pack, new Vector3(0, .54f, 0), new Vector3(.11f, .89f, .13f), edge);
            }

            private static Mesh MakeElasticCoil()
            {
                const int sides = 10;
                const float wireRadius = .037f;
                var vertices = new Vector3[(CoilSteps + 1) * sides];
                var triangles = new int[CoilSteps * sides * 6];
                for (int step = 0; step <= CoilSteps; step++)
                {
                    float t = (float)step / CoilSteps;
                    Vector3 center = ElasticCoilPoint(t);
                    Vector3 radial = new Vector3(center.x, 0, center.z).normalized;
                    Vector3 tangent = (ElasticCoilPoint(t + .001f) - ElasticCoilPoint(t - .001f)).normalized;
                    Vector3 binormal = Vector3.Cross(tangent, radial);
                    for (int side = 0; side < sides; side++)
                    {
                        float angle = side * (2 * Mathf.PI / sides);
                        int vertex = step * sides + side;
                        int next = step * sides + (side + 1) % sides;
                        vertices[vertex] = center + wireRadius * (Mathf.Cos(angle) * radial + Mathf.Sin(angle) * binormal);
                        if (step == CoilSteps) continue;
                        int index = vertex * 6;
                        triangles[index] = vertex;
                        triangles[index + 1] = next;
                        triangles[index + 2] = vertex + sides;
                        triangles[index + 3] = next;
                        triangles[index + 4] = next + sides;
                        triangles[index + 5] = vertex + sides;
                    }
                }
                var mesh = new Mesh { vertices = vertices, triangles = triangles };
                mesh.RecalculateNormals();
                return mesh;
            }
        }
    }
}
