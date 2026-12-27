using UnityEngine;

namespace PolarityFacility
{
    internal sealed partial class CollapseCourse
    {
        internal const float LabChargeX = -69f;
        internal const float LabImpulseX = -54f;
        internal const float LabFieldX = -37f;
        internal const float LabRelayX = -16f;
        internal const float LabBenchDepth = 6.57f;
        internal const float LabBenchWidth = 5.57f;
        internal const float LabBenchTop = 1.075f;
        internal const float LabBenchFront = LabBenchDepth - .505f;
        internal const float LabDoorX = -1.12f;
        internal const float LabDoorOpening = 2.64f;
        internal const float LabDoorFrameThickness = .73f;
        internal const float LabDoorHeight = 4.8f;
        internal float LabDoorLift { get; private set; }
        private static readonly float[] Benches = { LabChargeX, LabImpulseX, LabFieldX, LabRelayX };

        private static void BlockSolidRail(Ball ball, Vector2 previous, bool lab)
        {
            Vector2 current = ball.Position;
            foreach (Rail rail in Rails)
            {
                if (lab && rail.Normal < 0 && Mathf.Abs(ball.Depth) > LabRailHalfWidth + Radius) continue;
                float thickness = rail.End < 0 ? .28f : 1.125f;
                float back = rail.Height - rail.Normal * thickness;
                float top = Mathf.Max(rail.Height, back), bottom = Mathf.Min(rail.Height, back);
                if (current.x < rail.Start - Radius || current.x > rail.End + Radius) continue;
                if (BlockRailFace(ball, previous, rail, top + Radius, 1) ||
                    BlockRailFace(ball, previous, rail, bottom - Radius, -1))
                    return;

                float left = rail.Start - Radius, right = rail.End + Radius;
                int side = previous.x <= left && current.x > left ? -1 :
                    previous.x >= right && current.x < right ? 1 : 0;
                if (side == 0) continue;
                float edge = side < 0 ? left : right;
                float at = Mathf.InverseLerp(previous.x, current.x, edge);
                float height = Mathf.Lerp(previous.y, current.y, at);
                if (height < bottom || height > top) continue;
                ball.Position.x = edge;
                ball.Velocity.x = side * Mathf.Abs(ball.Velocity.x) * .22f;
                return;
            }
        }

        private static bool BlockRailFace(Ball ball, Vector2 previous, Rail rail, float surface, int normal)
        {
            if ((previous.y - surface) * normal < -.001f ||
                (ball.Position.y - surface) * normal >= 0) return false;
            float at = Mathf.InverseLerp(previous.y, ball.Position.y, surface);
            float x = Mathf.Lerp(previous.x, ball.Position.x, at);
            if (!rail.Contains(x)) return false;
            ball.Position.y = surface;
            ball.Velocity.y = normal * Mathf.Abs(ball.Velocity.y) * .18f;
            return true;
        }

        private void BlockLabFixtures(Ball ball, Vector2 previous, float previousDepth)
        {
            Vector2 from = new Vector2(previous.x, previousDepth);
            float halfWidth = LabBenchWidth * .5f;
            float worktop = LabBenchTop + Radius;
            foreach (float station in Benches)
            {
                if (Mathf.Abs(ball.Position.x - station) > halfWidth + Radius) continue;
                if (ball.Position.y >= worktop) continue;
                if (previous.y >= worktop && ball.Depth >= LabBenchFront && ball.Depth <= LabHalfWidth)
                {
                    ball.Position.y = worktop;
                    ball.Velocity.y = Mathf.Abs(ball.Velocity.y) * .18f;
                    break;
                }
                BlockLabBox(ball, from, station - halfWidth, station + halfWidth, LabBenchFront, LabHalfWidth);
                break;
            }

            float doorHalf = LabDoorFrameThickness * .5f;
            BlockLabBox(ball, from, LabDoorX - doorHalf, LabDoorX + doorHalf, LabDoorOpening, LabHalfWidth);
            BlockLabBox(ball, from, LabDoorX - doorHalf, LabDoorX + doorHalf, -LabHalfWidth, -LabDoorOpening);
            if (ball.Position.y + Radius >= LabDoorLift && ball.Position.y - Radius <= LabDoorLift + LabDoorHeight)
                BlockLabBox(ball, from, LabDoorX - .265f, LabDoorX + .265f, -LabDoorOpening, LabDoorOpening);
        }

        private static void BlockLabBox(Ball ball, Vector2 from, float left, float right, float front, float back)
        {
            float minX = left - Radius, maxX = right + Radius;
            float minZ = front - Radius, maxZ = back + Radius;
            float x = ball.Position.x, z = ball.Depth;
            if (x <= minX || x >= maxX || z <= minZ || z >= maxZ) return;

            bool enteredX = from.x <= minX || from.x >= maxX;
            bool enteredZ = from.y <= minZ || from.y >= maxZ;
            float edgeX = from.x <= minX ? minX : from.x >= maxX ? maxX : x - minX < maxX - x ? minX : maxX;
            float edgeZ = from.y <= minZ ? minZ : from.y >= maxZ ? maxZ : z - minZ < maxZ - z ? minZ : maxZ;
            // At a corner the later face crossing is where the sphere first entered the solid bounds.
            bool blockX = enteredX && enteredZ
                ? Mathf.InverseLerp(from.x, x, edgeX) >= Mathf.InverseLerp(from.y, z, edgeZ)
                : enteredX || !enteredZ && Mathf.Abs(x - edgeX) <= Mathf.Abs(z - edgeZ);
            if (blockX)
            {
                ball.Position.x = edgeX;
                ball.Velocity.x = 0;
            }
            else
            {
                ball.Depth = edgeZ;
                ball.DepthVelocity = 0;
            }
        }
    }
}
