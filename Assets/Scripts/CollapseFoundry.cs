using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace PolarityFacility
{
    public sealed partial class CollapseRun
    {
        private sealed class FaultRig
        {
            internal Transform Root, Arc;
            internal Transform[] Sparks, Plumes, Debris;
            internal float Offset;
        }

        private readonly Transform[] backgroundLayers = new Transform[3];
        private readonly List<FaultRig> faultRigs = new List<FaultRig>();
        private MaterialPropertyBlock smokeTint;
        private Mesh bandMesh;

        private void LightFoundry()
        {
            smokeTint = new MaterialPropertyBlock();
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(.24f, .29f, .37f);
            RenderSettings.ambientEquatorColor = new Color(.14f, .19f, .25f);
            RenderSettings.ambientGroundColor = new Color(.10f, .14f, .21f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = new Color(.045f, .095f, .19f);
            RenderSettings.fogStartDistance = 18;
            RenderSettings.fogEndDistance = 53;
            MakeLight("Foundry overhead", new Vector3(58, -32), new Color(1, .93f, .83f), .94f, true);
            MakeLight("Residual blue bounce", new Vector3(19, 148), new Color(.26f, .52f, 1), .54f);
            CourseSpot(9.4f, new Color(.58f, .83f, 1), 3.1f);
            CourseSpot(28f, new Color(.48f, .75f, 1), 2.7f);
            CourseSpot(48f, new Color(1, .73f, .41f), 2.6f);
            CourseSpot(65.5f, new Color(1, .59f, .26f), 3.25f);
            CourseSpot(83.1f, new Color(.36f, .89f, 1), 3.15f);
            CourseSpot(98.1f, new Color(.66f, .56f, 1), 2.5f);
            CourseSpot(117.2f, new Color(1, .72f, .38f), 2.35f);
            CourseSpot(142.2f, new Color(.37f, .96f, .9f), 3.4f);
        }

        private void CourseSpot(float x, Color color, float intensity) =>
            WorkshopSpot(platforms, new Vector3(x, 5.7f, -3.4f), new Vector3(x + 1.2f, .2f, 0),
                color, intensity, 15, 89);

        private void MakeLight(string name, Vector3 angles, Color color, float intensity, bool castsShadow = false)
        {
            var light = Child(name, transform).gameObject.AddComponent<Light>();
            light.type = LightType.Directional;
            light.color = color;
            light.intensity = intensity;
            light.shadows = castsShadow ? LightShadows.Soft : LightShadows.None;
            light.shadowBias = .024f;
            light.shadowNormalBias = .34f;
            light.shadowStrength = .83f;
            light.transform.rotation = Quaternion.Euler(angles);
        }

        private static Light WorkshopSpot(Transform parent, Vector3 position, Vector3 target, Color color, float intensity,
            float range, float angle)
        {
            var lamp = Child("Spot lamp", parent);
            lamp.localPosition = position;
            lamp.localRotation = Quaternion.LookRotation(target - position);
            var light = lamp.gameObject.AddComponent<Light>();
            light.type = LightType.Spot;
            light.color = color;
            light.intensity = intensity;
            light.range = range;
            light.spotAngle = angle;
            light.innerSpotAngle = angle * .62f;
            return light;
        }

        private void BuildCoreBands(Transform parent)
        {
            if (bandMesh == null) bandMesh = MakeBandMesh();
            AddCoreCollars(parent, bandMesh, Tone(new Color32(184, 129, 62, 255)));
            for (int i = 0; i < 4; i++)
                Shape(PrimitiveType.Cube, "Shell index plate", parent, CoreIndexPosition(i),
                    new Vector3(.12f, .09f, .08f), Frame);
        }

        internal static void AddCoreCollars(Transform parent, Mesh mesh, Material material)
        {
            for (int i = 0; i < 2; i++)
            {
                var band = Child("Machined brass collar", parent);
                band.localRotation = Quaternion.Euler(i == 0 ? 65 : 8, i == 0 ? 18 : 78, 27);
                band.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
                band.gameObject.AddComponent<MeshRenderer>().sharedMaterial = material;
            }
        }

        internal static Vector3 CoreIndexPosition(int i)
        {
            float angle = i * Mathf.PI * .5f + .46f;
            return new Vector3(Mathf.Cos(angle) * .31f, Mathf.Sin(angle) * .31f, -.28f);
        }

        internal static Mesh MakeBandMesh()
        {
            const int ring = 40, sides = 8;
            var vertices = new Vector3[(ring + 1) * (sides + 1)];
            var indices = new int[ring * sides * 6];
            for (int i = 0; i <= ring; i++)
            {
                float angle = 2 * Mathf.PI * i / ring;
                var radial = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0);
                for (int j = 0; j <= sides; j++)
                {
                    float section = 2 * Mathf.PI * j / sides;
                    int a = i * (sides + 1) + j;
                    vertices[a] = radial * (.412f + .018f * Mathf.Cos(section)) + Vector3.forward * (.025f * Mathf.Sin(section));
                    if (i == ring || j == sides) continue;
                    int cursor = (i * sides + j) * 6;
                    int b = a + sides + 1;
                    indices[cursor] = a; indices[cursor + 1] = b; indices[cursor + 2] = a + 1;
                    indices[cursor + 3] = a + 1; indices[cursor + 4] = b; indices[cursor + 5] = b + 1;
                }
            }
            var mesh = new Mesh { name = "Ballast collar", vertices = vertices, triangles = indices };
            mesh.RecalculateNormals();
            return mesh;
        }

        private void DrawBrokenEnd(CollapseCourse.Rail rail, float x, float depth)
        {
            for (float z = -depth * .46f; z < depth * .46f; z += .42f)
            {
                var stripe = Tile("Safety chevron", platforms, x, rail.Height + rail.Normal * .008f,
                    z, .15f, .02f, Gold, .29f, Surface.Plate);
                stripe.localRotation = Quaternion.Euler(0, 31, 0);
            }
            Tile("Broken frame cap", platforms, x, rail.Height - rail.Normal * .53f, 0, .12f, .81f, Shell, depth);
            float direction = x < (rail.Start + rail.End) * .5f ? -1 : 1;
            for (int i = 0; i < 2; i++)
            {
                float height = rail.Height - rail.Normal * (.43f + .21f * i);
                var tear = Tile("Torn outside flange", platforms, x + direction * .22f, height, -depth * .48f,
                    .51f - i * .08f, .1f, i == 0 ? Shell : Structural, .15f);
                tear.localRotation = Quaternion.Euler(0, 0, rail.Normal * direction * (i == 0 ? -18 : 17));
            }
        }

        private void BuildGuard(int railIndex, float from, float to)
        {
            CollapseCourse.Rail rail = CollapseCourse.Rails[railIndex];
            float y = rail.Height + rail.Normal * CollapseCourse.GuideClearance;
            var holder=Mount(platforms,to);
            float middle = (from + to) * .5f;
            Tile("Charge containment beam", holder, middle, y, 0, to - from,
                CollapseCourse.GuardHalfThickness * 2, Frame, 2 * CollapseCourse.GuardDepth);
            Tile("Containment guard status", holder, middle, y, -1.31f, to - from, .048f, from>118 ? Positive : Gold, .05f, Surface.Glow);
            foreach (float edge in new[] { from, to })
                Tile("Guard end shoe", holder, edge == from ? edge + .105f : edge - .105f, y, -1.36f,
                    .21f, .116f, Gold, .06f, Surface.Plate);
            for (float x = from; x <= to; x += 2.3f)
                Tile("Guard rear linkage", holder, x, (y + rail.Height) * .5f, 1.39f, .14f,
                    CollapseCourse.GuideClearance, Shell, .2f);
        }

        private Transform DrawField(string name, float start, float end, bool turning)
        {
            Transform root = Child(name, turning && start>0 ? Mount(platforms,end) : platforms);
            Quaternion gravityFrame = Quaternion.Euler(0, 0, start < 0 ? 0 : CollapseCourse.Tilt);
            Vector3 electricDirection = gravityFrame * (turning ? Vector3.up : Vector3.down);
            if (turning && start >= 0)
            {
                Tile("Rear field drive bus", root, (start + end) * .5f, -.86f, 2.17f,
                    end - start - .12f, .26f, Structural, .42f);
                foreach (float edge in new[] { start, end })
                {
                    Tile("Field edge frame", root, edge, 1.72f, 2.22f, .13f, 3.94f, BluedSteel, .22f);
                    for (int i = 0; i < 6; i++)
                        Tile("Field boundary tick", root, edge, .05f + i * .63f, 2.085f,
                            .084f, .29f, Electric, .026f, Surface.Glow);
                }
                Tile("Field entrance legend backing", root, start + 1.07f, 2.98f, 1.95f,
                    1.72f, .54f, Scupper, .16f);
                Label("Electric field label", "E", root, new Vector3(start + .68f, 2.98f, 1.83f), .36f, Electric);
                Arrow(root, "Lift vector", new Vector3(start + 1.21f, 2.96f, 1.81f), electricDirection, Electric)
                    .localScale = Vector3.one * .49f;
            }
            for (float x = start + .78f; x < end; x += 2.05f)
            {
                Tile("Field emitter housing", root, x, -.78f, 1.86f, .67f, .37f, Frame, .69f);
                Tile("Emitter status", root, x, -.81f, 1.49f, .47f, .075f, Electric, .08f, Surface.Glow);
                Arrow(root, "Electric field arrow", new Vector3(x, 1.47f, 1.94f), electricDirection, Electric)
                    .localScale = Vector3.one * (start < 0 ? 1 : .73f);
                if (!turning) continue;
                var face = Child("Magnetic field end-on symbol", root);
                face.localPosition = new Vector3(x, 2.73f, 1.89f);
                Shape(PrimitiveType.Cylinder, "Magnetic field symbol bezel", face, new Vector3(0, 0, .056f),
                    new Vector3(.42f, .06f, .42f), Scupper).localRotation = Quaternion.Euler(90, 0, 0);
                Tile("Cross", face, 0, 0, 0, .27f, .05f, Magnetic, .06f, Surface.Glow)
                    .localRotation = Quaternion.Euler(0, 0, 45);
                Tile("Cross", face, 0, 0, 0, .27f, .05f, Magnetic, .06f, Surface.Glow)
                    .localRotation = Quaternion.Euler(0, 0, -45);
            }
            return root;
        }

        private Transform Arrow(Transform root, string name, Vector3 center, Vector3 direction, Color color)
        {
            Transform arrow = Child(name, root);
            arrow.localPosition = center;
            arrow.localRotation = Quaternion.FromToRotation(Vector3.up, direction);
            Tile("Arrow shaft", arrow, 0, -.12f, 0, .055f, .59f, color, .07f, Surface.Glow);
            Tile("Arrow head half", arrow, -.115f, .14f, 0, .06f, .32f, color, .07f, Surface.Glow)
                .localRotation = Quaternion.Euler(0, 0, -43);
            Tile("Arrow head half", arrow, .115f, .14f, 0, .06f, .32f, color, .07f, Surface.Glow)
                .localRotation = Quaternion.Euler(0, 0, 43);
            return arrow;
        }

        private void BuildFoundryLayers()
        {
            backgroundLayers[0] = Child("Foreground frames", platforms);
            backgroundLayers[1] = Child("Mid-ground service structures", platforms);
            backgroundLayers[2] = Child("Far foundry shaft", transform);
            BuildShaftRooms();
            for (float x = 9; x < CollapseCourse.ExtensionStart; x += 14.7f) AddFaultRig(x);
            AddFaultRig(CollapseCourse.GapStart - 17f);
            AddFaultRig(CollapseCourse.Receiver + 6f);
            Camera.onPreCull += OffsetBackground;
            Camera.onPostRender += ResetBackground;
        }

        private void OffsetBackground(Camera view)
        {
            int index = view == views[0] ? 0 : view == views[1] ? 1 : -1;
            if (index < 0 || phase == Phase.Lab) return;
            Vector3 focus = platforms.InverseTransformPoint(lookAt[index]);
            float blend = phase == Phase.Run ? 1 : Mathf.SmoothStep(0, 1,
                Mathf.Clamp01((Time.unscaledTime - tremorAt) / 2.6f));
            float offset = Mathf.Sin(focus.x * .043f) * 3.1f;
            backgroundLayers[0].localPosition = new Vector3(-offset * .46f, 0) * blend;
            backgroundLayers[2].localPosition = new Vector3(offset, -.35f * offset) * blend;
        }

        private void ResetBackground(Camera view)
        {
            if (view != views[0] && view != views[1]) return;
            foreach (Transform layer in backgroundLayers) layer.localPosition = Vector3.zero;
        }

        private void AddFaultRig(float x)
        {
            var rig = new FaultRig
            {
                Root = Child("Damaged service line", platforms), Offset = x * .173f,
                Sparks = new Transform[8], Plumes = new Transform[5], Debris = new Transform[3]
            };
            rig.Root.localPosition = new Vector3(x, 4.35f, 3.07f);
            Tile("Broken breaker box", rig.Root, 0, 0, .25f, .66f, .43f, Frame, .45f);
            rig.Arc = Child("Fault arc", rig.Root);
            Vector3[] zig = { new(-.33f, -.06f, 0), new(-.21f, -.31f, -.1f), new(.0f, -.12f, -.17f),
                new(.16f, -.41f, -.21f), new(.28f, -.26f, -.25f) };
            for (int i = 0; i < zig.Length - 1; i++)
            {
                Vector3 delta = zig[i + 1] - zig[i];
                Shape(PrimitiveType.Cube, "Arc filament", rig.Arc, (zig[i] + zig[i + 1]) * .5f,
                    new Vector3(.022f, delta.magnitude, .022f), Electric, Surface.Glow).localRotation =
                    Quaternion.FromToRotation(Vector3.up, delta);
            }
            for (int i = 0; i < rig.Sparks.Length; i++)
                rig.Sparks[i] = Shape(PrimitiveType.Cube, "Fault spark", rig.Root, Vector3.zero, Vector3.one,
                    i % 2 == 0 ? new Color32(255, 193, 79, 255) : Electric, Surface.Glow);
            for (int i = 0; i < rig.Plumes.Length; i++)
                rig.Plumes[i] = Shape(PrimitiveType.Quad, "Smoke plume", rig.Root, Vector3.zero, Vector3.one,
                    new Color32(123, 139, 164, 98), Surface.Smoke);
            for (int i = 0; i < rig.Debris.Length; i++)
                rig.Debris[i] = Shape(PrimitiveType.Cube, "Falling debris", rig.Root, Vector3.zero, Vector3.one, Shell);
            faultRigs.Add(rig);
        }

        private void UpdateElectricalDamage()
        {
            float now = Time.unscaledTime;
            Vector3 gravity = platforms.InverseTransformDirection(Vector3.down);
            foreach (FaultRig rig in faultRigs)
            {
                float x = rig.Root.localPosition.x;
                bool visible = Mathf.Abs(course.Balls[0].Position.x - x) < 18 ||
                    Mathf.Abs(course.Balls[1].Position.x - x) < 18;
                rig.Root.gameObject.SetActive(visible);
                if (!visible) continue;
                float cycle = (now + rig.Offset) % 3.9f;
                rig.Arc.gameObject.SetActive(cycle < .26f && Mathf.Sin(cycle * 88f) > -.2f);
                for (int i = 0; i < rig.Sparks.Length; i++)
                {
                    Transform spark = rig.Sparks[i];
                    float t = cycle - i * .025f;
                    spark.gameObject.SetActive(t > 0 && t < .66f);
                    if (!spark.gameObject.activeSelf) continue;
                    Vector3 velocity = new Vector3(Mathf.Sin(i * 5.027f) * 2.6f, 1.1f, -.25f);
                    spark.localPosition = velocity * t + gravity * (3.9f * t * t);
                    spark.localRotation = Quaternion.FromToRotation(Vector3.up, velocity + gravity * (7.8f * t));
                    spark.localScale = new Vector3(.028f, Mathf.Lerp(.33f, .045f, t / .66f), .025f);
                }
                for (int i = 0; i < rig.Plumes.Length; i++)
                {
                    Transform plume = rig.Plumes[i];
                    float t = ((now + rig.Offset + i * .65f) % 3.25f) / 3.25f;
                    plume.localPosition = new Vector3(t * 1.4f + Mathf.Sin(i * 1.9f) * .35f, 0, i * .08f) - gravity * (t * 3.2f);
                    plume.localRotation = Quaternion.Euler(0, 0, t * 40 + i * 39);
                    plume.localScale = Vector3.one * Mathf.Lerp(.39f, 2.52f, t);
                    smokeTint.SetColor("_Color", new Color(.53f, .61f, .74f, Mathf.Sin(Mathf.PI * t) * .29f));
                    plume.GetComponent<Renderer>().SetPropertyBlock(smokeTint);
                }
                for (int i = 0; i < rig.Debris.Length; i++)
                {
                    Transform debris = rig.Debris[i];
                    float t = (now + rig.Offset * 2 + i * .14f) % 10.8f;
                    debris.gameObject.SetActive(t < 1.9f);
                    if (!debris.gameObject.activeSelf) continue;
                    debris.localPosition = new Vector3(i * .37f - .31f, 2.3f, .82f) + gravity * (4.7f * t * t);
                    debris.localRotation = Quaternion.Euler(t * 115, t * 91, t * (90 + i * 46));
                    debris.localScale = new Vector3(.24f + i * .078f, .17f, .19f + i * .044f);
                }
            }
        }
    }
}
