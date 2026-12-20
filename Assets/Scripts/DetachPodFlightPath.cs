using UnityEngine;
using static PolarityFacility.DetachPodCourse;

namespace PolarityFacility
{
    public sealed partial class DetachPodRun
    {
        private const float BendLength = 24f;
        private const float BendEnd = SharpTravel + BendLength;
        private const float LandingDuration = 1.5f;
        private const float PadCenter = FinishTravel + 5f;
        private const float GearDown = .52f;
        private const float SettledHeight = .14f;
        private static readonly Vector2[] BendOffsets = BuildBendOffsets();
        private readonly Material[] turnSignals = new Material[2];
        private readonly Transform[] landingFeet = new Transform[4];
        private Transform terminalRoute;
        private float landingProgress, landingLateral;
        private int litBranch = int.MinValue, positionedBranch;

        private static float BendYaw(float u)
        {
            float bell = Mathf.Sin(Mathf.PI * u);
            return 57f * bell * bell;
        }

        private static Vector2[] BuildBendOffsets()
        {
            const int segments = 48;
            const float step = BendLength / segments;
            var points = new Vector2[segments + 1];
            for (int i = 1; i <= segments; i++)
            {
                float angle = BendYaw((i - .5f) / segments) * Mathf.Deg2Rad;
                points[i] = points[i - 1] + new Vector2(Mathf.Sin(angle), Mathf.Cos(angle)) * step;
            }
            return points;
        }

        private static Vector3 FlightPoint(float distance, float x, float y, int side, out Quaternion rotation)
        {
            rotation = Quaternion.identity;
            if (side == 0 || distance <= SharpTravel) return new Vector3(x, y, distance);
            Vector2 end = BendOffsets[BendOffsets.Length - 1];
            if (distance >= BendEnd)
                return new Vector3(x + side * end.x, y, distance + end.y - BendLength);

            float u = (distance - SharpTravel) / BendLength;
            float sample = u * (BendOffsets.Length - 1);
            int index = Mathf.Min(Mathf.FloorToInt(sample), BendOffsets.Length - 2);
            Vector2 local = Vector2.Lerp(BendOffsets[index], BendOffsets[index + 1], sample - index);
            rotation = Quaternion.Euler(0f, side * BendYaw(u), 0f);
            return new Vector3(side * local.x, y, SharpTravel + local.y) + rotation * (Vector3.right * x);
        }

        private Vector3 FlightPoint(float distance, float x = 0f, float y = 0f) =>
            FlightPoint(distance, x, y, course.SharpSide, out _);

        private void BuildBend(Transform parent)
        {
            for (int side = -1; side <= 1; side += 2)
            {
                var branch = Child(side < 0 ? "Positive port bend" : "Negative starboard bend", parent);
                Material arrow = SignalMat(side < 0 ? "turn-port" : "turn-starboard",
                    side < 0 ? ZoneLightPos : ZoneLightNeg, .22f, instance: true);
                turnSignals[(side + 1) / 2] = arrow;
                // The decks overlap near the split. Separate their heights so they never z-fight.
                BendRibbon("Swept deck", branch, side, 0, 5.25f, side < 0 ? -.51f : -.53f, matSteelDark, shadows: true);
                for (int lane = -1; lane <= 1; lane++)
                    BendRibbon("Lane light", branch, side, lane * LaneOffset, .071f,
                        side < 0 ? -.484f : -.495f, arrow);
                BendRibbon("Outer guard rail", branch, side, side * 5.4f, .14f, -.24f, matGold);
                for (float s = SharpTravel + 7f; s <= BendEnd; s += 5f)
                {
                    Vector3 post = FlightPoint(s, side * 5.56f, .16f, side, out Quaternion facing);
                    Solid("Bend edge guard", branch, post, new Vector3(.36f, 1.2f, .55f), matSteelDark, .06f, facing);
                    Solid("Bend guide light", branch, post + Vector3.up * .7f, new Vector3(.34f, .15f, .46f), arrow, .03f, facing);
                }
                foreach (float s in new[] { SharpTravel + 10f, BendEnd - 2f })
                {
                    Vector3 anchor = FlightPoint(s, side * 5.7f, -5.6f, side, out Quaternion facing);
                    Solid("Bend shaft pier", branch, anchor, new Vector3(1.35f, 10.1f, 1.7f),
                        matSteelDark, .15f, facing);
                    Solid("Bend shaft sill", branch, anchor + Vector3.up * 2.2f, new Vector3(2.6f, .3f, 2.5f),
                        matCopper, .07f, facing);
                }
            }
            Solid("False straight route barrier", parent, new Vector3(0, 1.55f, SharpTravel + 15.4f),
                new Vector3(2.95f, 4.2f, .66f), matSteelDark, .13f, shadows: true);
            for (int i = -1; i <= 1; i++)
                Solid("Dead end red strip", parent, new Vector3(0, 1.4f + i * .72f, SharpTravel + 15.03f),
                    new Vector3(2.5f, .15f, .09f), coreRed, .03f, Quaternion.Euler(0, 0, i * 6));

            terminalRoute = Child("Exit branch and receiver", parent);
            for (float s = BendEnd; s < FinishTravel - 1f; s += 5.6f)
            {
                float next = Mathf.Min(s + 5.6f, FinishTravel - 1f);
                Solid("Open-air approach deck", terminalRoute, new Vector3(0, -.63f, (s + next) * .5f),
                    new Vector3(10.5f, .23f, next - s + .02f), matSteelDark, .08f).receiveShadows = true;
            }
            for (int lane = -1; lane <= 1; lane++)
                FlatStrip("Exit lane", terminalRoute, lane * LaneOffset, BendEnd, FinishTravel - 1f, .13f, sigCyan);
            // Bridge the remaining meter to the round deck without covering the landing marks.
            Solid("Landing approach lip", terminalRoute, new Vector3(0, -.65f, FinishTravel + .2f),
                new Vector3(10.5f, .25f, 2.45f), matSpine, .08f);
            Solid("Receiver platform foundation", terminalRoute, new Vector3(0, -2.54f, PadCenter + 6),
                new Vector3(23f, 3.48f, 23f), matSpine, .33f, shadows: true);
            for (int side = -1; side <= 1; side += 2)
            {
                Solid("Landing deck flank", terminalRoute, new Vector3(side * 8.25f, -.65f, PadCenter + 5.8f),
                    new Vector3(5.4f, .24f, 20f), matSteelDark, .08f);
                FlatStrip("Landing deck guide", terminalRoute, side * 5.6f, PadCenter - 2.5f,
                    PadCenter + 15f, .15f, sigWarm);
            }
        }

        private void BendRibbon(string name, Transform parent, int side, float x, float halfWidth,
            float y, Material material, bool shadows = false)
        {
            const int segments = 24;
            var points = new Vector3[(segments + 1) * 2];
            var uv = new Vector2[points.Length];
            var triangles = new int[segments * 6];
            for (int i = 0; i <= segments; i++)
            {
                float s = SharpTravel + BendLength * i / segments;
                int p = i * 2;
                points[p] = FlightPoint(s, x - halfWidth, y, side, out _);
                points[p + 1] = FlightPoint(s, x + halfWidth, y, side, out _);
                uv[p] = new Vector2(0, i / (float)segments);
                uv[p + 1] = new Vector2(1, i / (float)segments);
                if (i == segments) break;
                int t = i * 6;
                triangles[t] = p;
                triangles[t + 1] = p + 2;
                triangles[t + 2] = p + 1;
                triangles[t + 3] = p + 1;
                triangles[t + 4] = p + 2;
                triangles[t + 5] = p + 3;
            }
            var mesh = Own(new Mesh { name = name, vertices = points, uv = uv, triangles = triangles });
            mesh.RecalculateNormals();
            var part = Child(name, parent);
            part.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = part.gameObject.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = shadows;
        }

        private void PrepareFlightPath()
        {
            // Set the terminal transform before consuming any event that uses a gun/door anchor.
            bool chosen = course.SharpSide != 0;
            if (positionedBranch != course.SharpSide)
            {
                positionedBranch = course.SharpSide;
                if (chosen) terminalRoute.localPosition = FlightPoint(BendEnd) - Vector3.forward * BendEnd;
            }
            if (terminalRoute.gameObject.activeSelf != chosen)
                terminalRoute.gameObject.SetActive(chosen);
            int preview = chosen ? course.SharpSide : course.SharpSteer ? (course.Balls[0].Charge > 0 ? -1 : 1) : 0;
            if (preview == litBranch) return;
            litBranch = preview;
            for (int i = 0; i < turnSignals.Length; i++)
            {
                int side = i * 2 - 1;
                Color tint = preview == side ? MintColor : side < 0 ? ZoneLightPos : ZoneLightNeg;
                tint.a = preview == side ? .98f : .27f;
                turnSignals[i].color = tint;
            }
        }

        private void BuildLandingFeet()
        {
            for (int i = 0; i < landingFeet.Length; i++)
            {
                var foot = Child("Landing foot", ship);
                float x = i % 2 == 0 ? -1.42f : 1.42f;
                float z = i < 2 ? -2.15f : 2.15f;
                foot.localPosition = new Vector3(x, -.22f, z);
                Solid("Hydraulic piston", foot, new Vector3(0, .14f, 0), new Vector3(.12f, .4f, .13f), matSteel, .025f);
                Solid("Contact shoe", foot, new Vector3(0, -.02f, 0), new Vector3(.38f, .08f, .46f), matRubber, .045f);
                landingFeet[i] = foot;
            }
        }

        private static Vector3 LandingCoordinates(float startLateral, float progress)
        {
            float slide = Mathf.SmoothStep(0, 1, progress);
            float lead = ShipSpeed * LandingDuration * progress * (1f - progress) * (1f - progress);
            float forward = Mathf.Lerp(FinishTravel, PadCenter, slide) + lead;
            float height = Mathf.Lerp(.37f, SettledHeight, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.38f, .87f, progress)));
            return new Vector3(startLateral * (1f - slide), height, forward);
        }
    }
}
