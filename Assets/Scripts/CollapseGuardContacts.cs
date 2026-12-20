using UnityEngine;

namespace PolarityFacility
{
    internal sealed partial class CollapseCourse
    {
        internal const float GuardHalfThickness = .06f;
        internal const float GuardDepth = 1.34f;
        private const float GuardSkin = .001f;

        private struct GuardContact
        {
            internal float Time, Push;
            internal Vector2 Normal;
            internal int Rail;
        }

        private static void ConstrainGuard(Ball ball, Vector2 previous)
        {
            Vector2 position = previous, remaining = ball.Position - previous;
            for (int attempt = 0; attempt < 4; attempt++)
            {
                GuardContact closest = new GuardContact { Time = 2, Rail = -1 };
                foreach (var guard in Guards)
                {
                    if (Mathf.Max(position.x, position.x + remaining.x) < guard.From - Radius ||
                        Mathf.Min(position.x, position.x + remaining.x) > guard.To + Radius ||
                        Mathf.Abs(ball.Depth) > GuardDepth + Radius) continue;
                    Rail rail = Rails[guard.Rail];
                    float y = rail.Height + rail.Normal * GuideClearance;
                    SweepGuard(position, remaining, new Vector2(guard.From, y - GuardHalfThickness),
                        new Vector2(guard.To, y + GuardHalfThickness), guard.Rail, ref closest);
                }
                if (closest.Rail < 0)
                {
                    position += remaining;
                    break;
                }
                position += remaining * closest.Time + closest.Normal * (closest.Push + GuardSkin);
                remaining *= 1 - closest.Time;
                float into = Vector2.Dot(remaining, closest.Normal);
                if (into < 0) remaining -= closest.Normal * into;
                float speed = Vector2.Dot(ball.Velocity, closest.Normal);
                if (speed < 0) ball.Velocity -= closest.Normal * (1.13f * speed);
                if(position.x>118 && ball.Protection<=0 && closest.Normal.y * Rails[closest.Rail].Normal < -.8f && ball.Impulse>0 && ball.EarlyFlipRail<0) ball.ChargedGuard=true;
                if (ball.EarlyFlipRail != closest.Rail) continue;
                ball.Charge = -Rails[closest.Rail].Charge;
                ball.EarlyFlipRail = -1;
                ball.GuardSlow = .25f;
                ball.GuardSequence++;
                ball.HitPoint = position;
            }
            ball.Position = position;
        }

        private static void SaveContact(float t, Vector2 normal, float push, int rail, ref GuardContact hit)
        {
            if (t < 0 || t > 1 || t >= hit.Time) return;
            hit = new GuardContact { Time = t, Normal = normal, Rail = rail, Push = push };
        }

        private static void SweepGuard(Vector2 from, Vector2 move, Vector2 low, Vector2 high, int rail, ref GuardContact hit)
        {
            Vector2 nearest = new Vector2(Mathf.Clamp(from.x, low.x, high.x), Mathf.Clamp(from.y, low.y, high.y));
            Vector2 offset = from - nearest;
            float dist2 = offset.sqrMagnitude;
            if (dist2 < Radius * Radius)
            {
                if (dist2 > .00000001f)
                {
                    float distance = Mathf.Sqrt(dist2);
                    SaveContact(0, offset / distance, Radius - distance, rail, ref hit);
                }
                else
                {
                    float middle = (low.y + high.y) / 2;
                    bool upward = from.y > middle || from.y == middle && Rails[rail].Normal < 0;
                    SaveContact(0, upward ? Vector2.up : Vector2.down,
                        Radius + Mathf.Abs(from.y - (upward ? high.y : low.y)), rail, ref hit);
                }
                return;
            }
            Face(from.x, from.y, move.x, move.y, low.x - Radius, low.y, high.y, Vector2.left, rail, ref hit);
            Face(from.x, from.y, move.x, move.y, high.x + Radius, low.y, high.y, Vector2.right, rail, ref hit);
            Face(from.y, from.x, move.y, move.x, low.y - Radius, low.x, high.x, Vector2.down, rail, ref hit);
            Face(from.y, from.x, move.y, move.x, high.y + Radius, low.x, high.x, Vector2.up, rail, ref hit);
            if (move.sqrMagnitude < .00000001f) return;
            Corner(from, move, low, -1, -1, rail, ref hit);
            Corner(from, move, new Vector2(low.x, high.y), -1, 1, rail, ref hit);
            Corner(from, move, new Vector2(high.x, low.y), 1, -1, rail, ref hit);
            Corner(from, move, high, 1, 1, rail, ref hit);
        }

        private static void Face(float pos, float cross, float move, float crossMove, float plane, float low,
            float high, Vector2 normal, int rail, ref GuardContact hit)
        {
            float sign = normal.x + normal.y;
            if (move * sign >= -.000001f) return;
            float t = (plane - pos) / move, along = cross + crossMove * t;
            if (along >= low && along <= high) SaveContact(t, normal, 0, rail, ref hit);
        }

        private static void Corner(Vector2 from, Vector2 move, Vector2 corner, int horizontal, int vertical,
            int rail, ref GuardContact hit)
        {
            Vector2 relative = from - corner;
            float a = move.sqrMagnitude, halfB = Vector2.Dot(relative, move);
            float discriminant = halfB * halfB - a * (relative.sqrMagnitude - Radius * Radius);
            if (discriminant < 0) return;
            float t = (-halfB - Mathf.Sqrt(discriminant)) / a;
            Vector2 normal = (relative + move * t) / Radius;
            if (normal.x * horizontal < 0 || normal.y * vertical < 0 || Vector2.Dot(move, normal) >= 0) return;
            SaveContact(t, normal, 0, rail, ref hit);
        }
    }
}

