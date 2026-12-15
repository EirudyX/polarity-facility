using UnityEngine;

namespace PolarityFacility
{
    // All route dimensions are in track coordinates: X along the run, Y away from the floor.
    internal sealed partial class CollapseCourse
    {
        internal const float Radius = .42f;
        internal const float Ceiling = 3.5f;
        internal const float GapStart = 119f;
        internal const float FarBank = 141.5f;
        internal const float Receiver = 146f;
        internal const float ReceiverWidth = 9f;
        internal const float Exit = 160f;
        internal const float FullCharge = .9f;
        internal const float Tilt = 23f;
        internal const float LabStart = -76f;
        internal const float LabHalfWidth = 7.1f;
        internal const float LabRailHalfWidth = 1.32f;
        internal const float LabFieldStart = -43f;
        internal const float LabFieldEnd = -31f;
        internal const float PairRange = 4.7f;
        internal const float Laser = 61.7f;
        internal const float PistonX = 70f;

        internal readonly struct Rail
        {
            internal readonly float Start, End, Height;
            internal readonly int Charge, Normal;

            internal Rail(float start, float end, float height, int charge, int normal = 1)
            {
                Start = start;
                End = end;
                Height = height;
                Charge = charge;
                Normal = normal;
            }

            internal float Contact => Height + Normal * Radius;
            internal bool Contains(float x) => x >= Start && x <= End;
            internal bool Holds(int charge) => Charge == 0 || Charge != charge;
        }

        internal static readonly Rail[] Rails =
        {
            new Rail(LabStart - 3, 12, 0, 0),
            new Rail(-71, -63, Ceiling, 1, -1),
            new Rail(-37, -27, Ceiling, -1, -1),
            new Rail(11, 27, Ceiling, 1, -1),
            new Rail(25, 45, 0, -1),
            new Rail(49.4f, 78, 0, -1),
            new Rail(81, 98, Ceiling, -1, -1),
            new Rail(97, GapStart, 0, 1),
            new Rail(FarBank, Exit + 6, 0, 1)
        };

        internal const float GuideClearance = 1.62f;
        internal static readonly (int Rail, float From, float To)[] Guards =
        {
            (3, 17f, 22.6f),
            (4, 29.5f, 40.7f),
            (5, 50f, 54f),
            (6, 85f, 93.6f),
            (7, 101f, 111f)
        };

        internal sealed class Ball
        {
            internal Vector2 Position, Velocity;
            internal int Charge, RailIndex;
            internal float Held, Pulse, Impulse, Boost, Landing, Depth, DepthVelocity;
            internal bool Charging, Locked, Waiting;
            internal Vector2 SurfaceNormal;
            internal Quaternion Roll;

            internal int VisibleCharge => Pulse > 0 ? -Charge : Charge;
            internal float Power => Mathf.Clamp01(Held / FullCharge);
            internal Vector3 Center => new Vector3(Position.x, Position.y, Depth);
        }

        internal readonly struct Input
        {
            internal readonly int Drive, Depth;
            internal readonly bool Flip, Hold;

            internal Input(int drive, bool flip, bool hold, int depth = 0)
            {
                Drive = drive;
                Flip = flip;
                Hold = hold;
                Depth = depth;
            }
        }

        internal readonly Ball[] Balls = { new Ball(), new Ball() };
        internal bool RelayOpen, RelayUsed, Finished;
        internal float Time;
        internal string Fault { get; private set; }
        private int checkpoint;
        private static readonly int[] CheckpointRails = { 0, 4, 5, 7 };
        private static readonly float[] CheckpointPositions = { 1.4f, 31.5f, 51.4f, 104.5f };

        internal void StartLab()
        {
            checkpoint = 0;
            ResetPair(LabStart, 0, 1);
            Balls[1].Charge = -1;
        }

        internal void StartRun()
        {
            checkpoint = 0;
            ResetRun();
        }

        internal void ResetRun()
        {
            int rail = CheckpointRails[checkpoint];
            ResetPair(CheckpointPositions[checkpoint], rail, Rails[rail].Charge == 1 ? -1 : 1);
        }

        private void ResetPair(float start, int rail, int charge)
        {
            Assign(Balls[0], start + .94f, rail, charge);
            Assign(Balls[1], start, rail, charge);
            Fault = null;
            RelayOpen = RelayUsed = Finished = false;
            Time = LabDoorLift = 0;
        }

        private static void Assign(Ball ball, float x, int rail, int charge)
        {
            ball.Position = new Vector2(x, Rails[rail].Contact);
            ball.Velocity = Vector2.zero;
            ball.RailIndex = rail;
            ball.Charge = charge;
            ball.Held = ball.Pulse = ball.Impulse = ball.Boost = ball.Landing = 0;
            ball.Depth = ball.DepthVelocity = 0;
            ball.Roll = Quaternion.identity;
            ball.Charging = ball.Locked = ball.Waiting = false;
            ball.SurfaceNormal = Vector2.up * Rails[rail].Normal;
        }

        internal void Step(float dt, bool lab, Input inputA, Input inputB)
        {
            if (Fault != null || Finished) return;
            Time += dt;
            if (lab && Balls[0].Position.x > -8 && Balls[1].Position.x > -8)
                LabDoorLift = Mathf.MoveTowards(LabDoorLift, 4.7f, dt * 4.7f);
            HandleCharge(Balls[0], Balls[1], inputA, dt, lab);
            HandleCharge(Balls[1], Balls[0], inputB, dt, lab);
            Ball a = Balls[0], b = Balls[1];
            Vector3 pair = PairAcceleration(a, b);
            pair.x += CoilForce(lab);
            Move(a, inputA, dt, lab, pair);
            Move(b, inputB, dt, lab, -pair);
            ResolveShellContact(a, b);
            LimitRoute(a, lab);
            LimitRoute(b, lab);

            if (lab)
            {
                for (int i = 0; i < Balls.Length; i++)
                {
                    Ball ball = Balls[i];
                    if (ball.Position.y < -5 || ball.Position.y > 8)
                        Assign(ball, Mathf.Clamp(ball.Position.x - 3, LabStart, -4), 0, ball.Charge);
                }
                return;
            }

            float last = Mathf.Min(Balls[0].Position.x, Balls[1].Position.x);
            if (last >= 105 && BothAttached(7)) checkpoint = 3;
            else if (last >= 52 && checkpoint < 2 && BothAttached(5)) checkpoint = 2;
            else if (last >= 32 && checkpoint < 1 && BothAttached(4)) checkpoint = 1;

            foreach (Ball ball in Balls)
            {
                if (ball.RailIndex == 8 && Mathf.Abs(ball.Position.x - Receiver) <= ReceiverWidth * .5f && RelayUsed)
                    RelayOpen = true;
                if (ball.Position.y < -5 || ball.Position.y > 8)
                    Fault = "离开通道 · 从最近的平台重试";
                if (Mathf.Abs(ball.Position.x - Laser) < Radius + .04f &&
                    Mathf.Abs(ball.Position.y - .78f) < Radius + .045f)
                    Fault = "碰到激光 · 提前蓄力跳过光束";
                if (Mathf.Abs(ball.Position.x - PistonX) < Radius + .42f && ball.Position.y < .78f + Radius &&
                    PistonDepth < .6f + Radius)
                    Fault = "碰到活塞 · 等它收回或跳过";
            }
            Finished = RelayOpen && last >= Exit && BothAttached(8);
        }

        internal float Piston => .5f + .5f * Mathf.Sin(Time * 2.1f);
        internal float PistonDepth => Mathf.Lerp(2f, -.22f, Piston);

        private bool BothAttached(int rail) => Balls[0].RailIndex == rail && Balls[1].RailIndex == rail;

        private void HandleCharge(Ball ball, Ball other, Input input, float dt, bool lab)
        {
            if (ball.Pulse > 0)
            {
                ball.Pulse = Mathf.Max(0, ball.Pulse - dt);
                if (ball.Pulse == 0) ApplyRelayImpulse(ball, other, lab);
            }
            if (input.Flip && ball.Pulse <= 0)
            {
                ball.Charge = -ball.Charge;
                if (ball.RailIndex >= 0 && !Rails[ball.RailIndex].Holds(ball.Charge) &&
                    !IsGuarded(ball.RailIndex, ball.Position.x))
                {
                    ball.Velocity.y = Rails[ball.RailIndex].Normal * 1.8f;
                    ball.RailIndex = -1;
                }
            }

            if (!input.Hold) ball.Locked = false;
            if (input.Hold && !ball.Locked && ball.Pulse <= 0 && ball.RailIndex >= 0 && !ball.Waiting)
            {
                ball.Charging = true;
                ball.Held = Mathf.Min(FullCharge, ball.Held + dt);
                if (ball.Held >= FullCharge)
                {
                    Release(ball);
                    ball.Locked = true;
                }
            }
            else if (ball.Charging)
            {
                if (ball.RailIndex >= 0) Release(ball);
                else { ball.Held = 0; ball.Charging = false; }
            }
        }

        private static void Release(Ball ball)
        {
            int normal = Rails[ball.RailIndex].Normal;
            ball.Impulse = ball.Power;
            ball.Velocity.y = normal * Mathf.Lerp(2.35f, 5.65f, ball.Power);
            ball.Velocity.x += Mathf.Lerp(.35f, 1.45f, ball.Power);
            ball.Pulse = .15f;
            ball.RailIndex = -1;
            ball.Held = 0;
            ball.Charging = false;
        }

        private void ApplyRelayImpulse(Ball ball, Ball other, bool lab)
        {
            float spacing = ball.Position.x - other.Position.x;
            bool nearRelay = ball.Position.x >= GapStart - 2.6f && ball.Position.x <= GapStart + 3f;
            if (!lab && (RelayUsed || RelayOpen || !nearRelay)) return;
            if (ball.Charge != other.Charge || spacing < .4f || spacing > 3.8f ||
                Mathf.Abs(ball.Position.y - other.Position.y) > 1.35f ||
                Mathf.Abs(ball.Depth - other.Depth) > 1f) return;

            float push = Mathf.Lerp(5.8f, 8.4f, ball.Impulse);
            ball.Velocity.x += push;
            other.Velocity.x -= push;
            ball.Boost = 2.65f;
            if (!lab)
            {
                ball.Velocity.y = Mathf.Max(ball.Velocity.y, Mathf.Lerp(8.6f, 10.7f, ball.Impulse));
                RelayUsed = true;
                other.Waiting = true;
            }
        }

        internal static Vector3 PairAcceleration(Ball a, Ball b)
        {
            Vector3 offset = b.Center - a.Center;
            float distance = offset.magnitude;
            if (distance >= PairRange) return Vector3.zero;
            float taper = 1 - distance / PairRange;
            float acceleration = 12f * taper * taper / (distance * distance + .42f);
            Vector3 direction = distance > .001f ? offset / distance : Vector3.left;
            return direction * (a.VisibleCharge == b.VisibleCharge ? -acceleration : acceleration);
        }

        private static void ResolveShellContact(Ball a, Ball b)
        {
            Vector3 offset = a.Center - b.Center;
            float distance = offset.magnitude;
            if (distance >= Radius * 2) return;
            Vector3 away = distance > .001f ? offset / distance : Vector3.right;
            Vector3 tangent = new Vector3(away.x, 0, away.z);
            if (a.RailIndex >= 0 && b.RailIndex >= 0) away = tangent.normalized;
            Vector3 axisA = a.RailIndex >= 0 ? tangent : away;
            Vector3 axisB = b.RailIndex >= 0 ? tangent : away;
            float correction = (Radius * 2 - distance) / (axisA.sqrMagnitude + axisB.sqrMagnitude);
            a.Position += (Vector2)axisA * correction;
            b.Position -= (Vector2)axisB * correction;
            a.Depth += axisA.z * correction;
            b.Depth -= axisB.z * correction;
            float closing = Vector3.Dot(new Vector3(a.Velocity.x - b.Velocity.x,
                a.Velocity.y - b.Velocity.y, a.DepthVelocity - b.DepthVelocity), away);
            if (closing >= 0) return;
            float impulse = closing * .52f;
            a.Velocity -= (Vector2)axisA * impulse;
            b.Velocity += (Vector2)axisB * impulse;
            a.DepthVelocity -= axisA.z * impulse;
            b.DepthVelocity += axisB.z * impulse;
        }

        private float CoilForce(bool lab)
        {
            Ball a = Balls[0], b = Balls[1];
            float spacing = a.Position.x - b.Position.x;
            if (Mathf.Abs(spacing) > 5.5f || Mathf.Abs(a.Position.y - b.Position.y) > 1.3f ||
                Mathf.Abs(a.Depth - b.Depth) > 1f)
                return 0;
            if (!lab && Mathf.Max(a.Position.x, b.Position.x) < GapStart - 12)
                return 0;
            bool coil = spacing > 0 ? a.Charging : b.Charging;
            if (!coil || Mathf.Abs(spacing) < 1.05f) return 0;
            return -Mathf.Sign(spacing) * 5.3f;
        }

        private void Move(Ball ball, Input input, float dt, bool lab, Vector3 pair)
        {
            ball.Boost = Mathf.Max(0, ball.Boost - dt);
            ball.Landing = Mathf.Max(0, ball.Landing - dt * 4.7f);
            if (ball.Waiting && RelayOpen) ball.Waiting = false;
            Vector2 walk = Vector2.ClampMagnitude(new Vector2(input.Drive, input.Depth), 1) * 5.3f;
            float driveSpeed = lab ? walk.x : 5.2f + input.Drive * 2.2f;
            float target = ball.Waiting ? 0 : driveSpeed;
            Vector2 previous = ball.Position;
            float previousDepth = ball.Depth;
            if (lab)
            {
                ball.DepthVelocity = Mathf.MoveTowards(ball.DepthVelocity, walk.y, 12 * dt) + pair.z * dt;
                ball.Depth += ball.DepthVelocity * dt;
            }
            if (ball.RailIndex >= 0)
            {
                Rail rail = Rails[ball.RailIndex];
                ball.Velocity.x = Mathf.MoveTowards(ball.Velocity.x, target, (lab ? 12 : 5.8f) * dt);
                ball.Velocity.x += pair.x * dt;
                ball.Position.x += ball.Velocity.x * dt;
                if (!rail.Contains(ball.Position.x) || lab && rail.Normal < 0 && Mathf.Abs(ball.Depth) > LabRailHalfWidth ||
                    !rail.Holds(ball.Charge) &&
                    !IsGuarded(ball.RailIndex, ball.Position.x))
                    ball.RailIndex = -1;
            }
            else
            {
                Vector2 gravity = lab ? Vector2.down * 9.81f :
                    new Vector2(Mathf.Sin(Tilt * Mathf.Deg2Rad), -Mathf.Cos(Tilt * Mathf.Deg2Rad)) * 9.81f;
                Vector2 acceleration = gravity + Field(ball, gravity, lab) + (Vector2)pair;
                AccumulateRailForces(ball, ref acceleration);
                acceleration.x += input.Drive * 2.2f;
                ball.Velocity += acceleration * dt;
                ball.Velocity.x = Mathf.Clamp(ball.Velocity.x, -6.8f, ball.Boost > 0 ? 10.2f : 7.8f);
                ball.Position += ball.Velocity * dt;
            }

            if (ball.RailIndex < 0)
            {
                ConstrainGuard(ball, previous);
                FindContact(ball, previous, lab);
                if (ball.RailIndex < 0) BlockSolidRail(ball, previous, lab);
            }
            if (lab) BlockLabFixtures(ball, previous, previousDepth);
            if (ball.RailIndex >= 0)
            {
                Vector3 travel = new Vector3(ball.Position.x - previous.x, 0, ball.Depth - previousDepth);
                if (travel.sqrMagnitude > .000001f)
                {
                    Vector3 axis = Vector3.Cross(Vector3.up * ball.SurfaceNormal.y, travel).normalized;
                    ball.Roll = Quaternion.AngleAxis(travel.magnitude / Radius * Mathf.Rad2Deg, axis) * ball.Roll;
                }
            }
        }

        private static bool IsGuarded(int rail, float x)
        {
            foreach (var guard in Guards)
                if (guard.Rail == rail && x >= guard.From && x <= guard.To) return true;
            return false;
        }

        private static void ConstrainGuard(Ball ball, Vector2 previous)
        {
            foreach (var guard in Guards)
            {
                if (previous.x < guard.From || previous.x > guard.To ||
                    ball.Position.x < guard.From || ball.Position.x > guard.To) continue;
                Rail rail = Rails[guard.Rail];
                float limit = GuideClearance - Radius;
                if ((previous.y - rail.Height) * rail.Normal > limit ||
                    (ball.Position.y - rail.Height) * rail.Normal <= limit) continue;
                ball.Position.y = rail.Height + limit * rail.Normal;
                ball.Velocity.y = -ball.Velocity.y * .15f;
            }
        }

        private static void LimitRoute(Ball ball, bool lab)
        {
            float x = Mathf.Clamp(ball.Position.x, lab ? LabStart - 1.8f : .15f, lab ? -.7f : Exit + 1.5f);
            if (x != ball.Position.x) ball.Velocity.x = 0;
            ball.Position.x = x;
            if (!lab) return;
            float edge = LabHalfWidth - Radius - .28f;
            float depth = Mathf.Clamp(ball.Depth, -edge, edge);
            if (depth != ball.Depth) ball.DepthVelocity = 0;
            ball.Depth = depth;
        }

        internal Vector2 Field(Ball ball, Vector2 gravity, bool lab)
        {
            float x = ball.Position.x;
            if (ball.Position.y < -.15f || ball.Position.y > 4.7f) return Vector2.zero;
            bool turn = lab ? x > LabFieldStart && x < LabFieldEnd && Mathf.Abs(ball.Depth) < 2.6f :
                x >= 77.3f && x < 90.3f;
            float electric = turn ? 1 : RelayOpen && x >= GapStart - .4f && x < FarBank + 2.5f ? -1 : 0;
            Vector2 magnetic = turn ? new Vector2(-ball.Velocity.y, ball.Velocity.x) * .48f : Vector2.zero;
            return ball.VisibleCharge * (-gravity * electric + magnetic);
        }

        private void AccumulateRailForces(Ball ball, ref Vector2 acceleration)
        {
            foreach (Rail rail in Rails)
            {
                if (rail.Charge == 0) continue;
                if (rail.End < 0 && Mathf.Abs(ball.Depth) > LabRailHalfWidth) continue;
                // The receiver's energized guard screens the takeoff rail beyond its lip.
                if (RelayOpen && rail.End == GapStart && ball.Position.x > GapStart) continue;
                float side = (ball.Position.y - rail.Height) * rail.Normal;
                if (side < -.25f || side > 3.8f) continue;
                var offset = new Vector2(Mathf.Clamp(ball.Position.x, rail.Start, rail.End), rail.Height) - ball.Position;
                float reach = rail.Normal < 0 ? .65f : 2.4f;
                if (Mathf.Abs(offset.x) > reach || offset.sqrMagnitude < .02f) continue;
                float strength = rail.Normal < 0 ? 208f : 34f;
                float force = Mathf.Min(25, strength / (offset.sqrMagnitude + 1.8f));
                acceleration += offset.normalized * (rail.Charge == ball.VisibleCharge ? -force : force);
            }
        }

        private static void FindContact(Ball ball, Vector2 previous, bool lab)
        {
            if (ball.Pulse > 0) return;
            for (int i = 0; i < Rails.Length; i++)
            {
                Rail rail = Rails[i];
                if (!rail.Contains(ball.Position.x) || !rail.Holds(ball.Charge)) continue;
                if (lab && rail.Normal < 0 && Mathf.Abs(ball.Depth) > LabRailHalfWidth) continue;
                if ((previous.y - rail.Height) * rail.Normal < -.18f) continue;
                if ((ball.Position.y - rail.Contact) * rail.Normal > .045f) continue;
                ball.RailIndex = i;
                ball.SurfaceNormal = Vector2.up * rail.Normal;
                ball.Position.y = rail.Contact;
                ball.Velocity.y = 0;
                ball.Landing = 1;
                return;
            }
        }
    }
}
