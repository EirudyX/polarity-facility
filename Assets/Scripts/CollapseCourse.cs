using UnityEngine;

namespace PolarityFacility
{
    // All route dimensions are in track coordinates: X along the run, Y away from the floor.
    internal sealed partial class CollapseCourse
    {
        internal const float Radius = .42f;
        internal const float Ceiling = 3.5f;
        internal const float GapStart = FinalApproach + 54;
        internal const float FarBank = GapStart + 22.5f;
        internal const float Receiver = FarBank + 4.5f;
        internal const float ReceiverWidth = 9f;
        internal const float Exit = Receiver + 14;
        internal const float FullCharge = .9f;
        internal const float Tilt = 23f;
        internal const float LabStart = -76f;
        internal const float LabHalfWidth = 7.1f;
        internal const float LabRailHalfWidth = 1.32f;
        internal const float LabFieldStart = -43f;
        internal const float LabFieldEnd = -31f;
        internal const float PairRange = 4.7f;
        internal const float Laser = 61.7f;
        internal const float LaserHeight = .78f;
        internal const float LaserHalfWidth = .04f, LaserHalfHeight = .045f;
        internal const float PistonX = 70f;
        internal const float PistonHalfWidth = .42f, PistonHeight = .78f, PistonReach = .6f;
        internal const float TurnFieldStart = 77.3f, TurnFieldEnd = 90.3f;
        internal const float RelayEntry = GapStart - 2.6f, RelayExit = GapStart + 3f;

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

        private static readonly Rail[] OpeningRails =
        {
            new Rail(LabStart - 3, 12, 0, 0),
            new Rail(-71, -63, Ceiling, 1, -1),
            new Rail(-37, -27, Ceiling, -1, -1),
            new Rail(11, 27, Ceiling, 1, -1),
            new Rail(25, 45, 0, -1),
            new Rail(49.4f, 78, 0, -1),
            new Rail(81, 98, Ceiling, -1, -1),
            new Rail(97, 119, 0, 1),
            new Rail(FarBank, Exit + 6, 0, 1)
        };

        internal const float GuideClearance = 1.62f;
        internal static readonly (int Rail, float From, float To)[] Guards;
        private static readonly (int Rail, float From, float To)[] OpeningGuards =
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
            internal Life LifeState;
            internal Cause LastCause;
            internal int ReviveTaps, DeathSequence, ReformSequence, GuardSequence, PassSequence;
            internal int HazardId;
            internal bool Returning, CrossedRelay, NearPass;
            internal float Protection, ReformDelay, DownAge, ReadyAge, GuardSlow;
            internal int Player, Score, Cells, Chain;
            internal bool Shield, ChargedGuard;
            internal float ChainLeft;
            internal readonly float[] Clearance=new float[96];
            internal ulong Collected, Bonus;
            internal ulong CollectedHigh;
            internal int EarlyFlipRail = -1;
            internal Vector2 HitPoint,ExitVelocity;
            internal int RescueRail=-1;
            internal float RescueX;
            internal float FlightTime=>LastCause==Cause.Ram?.52f:LastCause==Cause.Fall?.40f:0;
            internal bool UpperExit;
            internal readonly bool[] Passed = new bool[96];
            internal bool InPlay => LifeState == Life.Alive || LifeState == Life.Protected;
            internal Vector2 SurfaceNormal;
            internal Quaternion Roll;

            internal int VisibleCharge => Pulse > 0 ? -Charge : Charge;
            internal float Power => Mathf.Clamp01(Held / FullCharge);
            internal Vector3 Center => new Vector3(Position.x, Position.y, Depth);
        }

        internal readonly struct Input
        {
            internal readonly int Drive, Depth, Revive;
            internal readonly bool Flip, Hold;

            internal Input(int drive, bool flip, bool hold, int depth = 0, int revive = 0)
            {
                Drive = drive;
                Flip = flip;
                Hold = hold;
                Depth = depth;
                Revive = revive;
            }
        }

        internal readonly Ball[] Balls = { new Ball(), new Ball() };
        internal bool RelayOpen, RelayUsed, Finished;
        internal int RelayLeader { get; private set; } = -1;
        internal float Time;
        internal string Fault { get; private set; }
        private int checkpoint;
        private bool checkpointLeadA = true;
        internal int Checkpoint => checkpoint;
        private static readonly int[] CheckpointRails = { 0, 4, 5, 7 };
        private static readonly float[] CheckpointPositions = { 1.4f, 31.5f, 51.4f, 104.5f };

        internal void StartLab()
        {
            checkpoint = 0;
            ResetPair(LabStart, 0, 1);
            Balls[1].Charge = -1;
        }

        internal void StartRun(bool leadA = true)
        {
            checkpoint = 0;
            checkpointLeadA = leadA;
            Crown = PaidStations = 0;
            foreach(var b in Balls){
                b.Score=b.Cells=b.Chain=0; b.Shield=false; b.ChainLeft=0;
                b.Collected=b.CollectedHigh=b.Bonus=0;
            }
            ResetRun();
        }

        internal void ResetRun()
        {
            int rail = checkpoint < CheckpointRails.Length ? CheckpointRails[checkpoint] : Wings[checkpoint - CheckpointRails.Length].Rail;
            float start = checkpoint < CheckpointPositions.Length ? CheckpointPositions[checkpoint] :
                Wings[checkpoint - CheckpointPositions.Length].Start + 1.6f;
            ResetPair(start, rail, Rails[rail].Charge == 1 ? -1 : 1);
            if (!checkpointLeadA) (Balls[0].Position, Balls[1].Position) = (Balls[1].Position, Balls[0].Position);
        }

        private void ResetPair(float start, int rail, int charge)
        {
            Assign(Balls[0], start + .94f, rail, charge);
            Assign(Balls[1], start, rail, charge);
            Fault = null;
            WipeLeft = 0;
            BypassMask = 0;
            Front = start - 5;
            Ceremony=0;
            foreach(var ball in Balls){
                ball.Chain=0;ball.ChainLeft=0;ball.NearPass=false;
                System.Array.Fill(ball.Clearance,float.PositiveInfinity);
            }
            Locks = (start>424 ? 1:0) | (start>585 ? 2:0);
            for(int i=0;i<2;i++){ Balls[i].Player=i; Balls[i].ChargedGuard=false; }
            RelayOpen = RelayUsed = Finished = false;
            RelayLeader = -1;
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
            ball.Returning = ball.CrossedRelay = false;
            ball.EarlyFlipRail = -1;
            ball.GuardSlow = 0;
            ball.RescueRail=-1;
            ball.LifeState = Life.Alive;
            ball.LastCause = Cause.None;
            ball.ReviveTaps = ball.DeathSequence = ball.ReformSequence = ball.GuardSequence = ball.PassSequence = 0;
            ball.DownAge = ball.ReadyAge = ball.Protection = ball.ReformDelay = 0;
            System.Array.Clear(ball.Passed, 0, ball.Passed.Length);
            ball.SurfaceNormal = Vector2.up * Rails[rail].Normal;
        }

        internal void Step(float dt, bool lab, Input inputA, Input inputB)
        {
            if (Finished) return;
            if(!lab && Ceremony>0){Ceremony=Mathf.Max(0,Ceremony-dt);return;}
            if (WipeLeft > 0)
            {
                foreach(var dead in Balls) dead.DownAge+=dt;
                WipeLeft = Mathf.Max(0, WipeLeft - dt);
                if (WipeLeft <= 0)
                {
                    ResetRun();
                    WipeSequence++;
                }
                return;
            }
            Time += dt;
            if (lab && Balls[0].Position.x > -8 && Balls[1].Position.x > -8)
                LabDoorLift = Mathf.MoveTowards(LabDoorLift, 4.7f, dt * 4.7f);
            Ball a = Balls[0], b = Balls[1];
            Vector2 beforeA = a.Position, beforeB = b.Position;
            if (a.InPlay && a.ReformDelay <= 0) HandleCharge(a, b, inputA, dt, lab);
            if (b.InPlay && b.ReformDelay <= 0) HandleCharge(b, a, inputB, dt, lab);
            Vector3 pair = a.InPlay && b.InPlay ? PairAcceleration(a, b) *
                (1 - Mathf.Max(a.Protection, b.Protection) * .96f) : Vector3.zero;
            if (a.InPlay && b.InPlay && a.Protection <= 0 && b.Protection <= 0) pair.x += CoilForce(lab);
            if (a.InPlay) Move(a, a.ReformDelay > 0 ? default : inputA, dt, lab, pair);
            if (b.InPlay) Move(b, b.ReformDelay > 0 ? default : inputB, dt, lab, -pair);
            if (a.InPlay && b.InPlay)
            {
                Vector2 afterA = a.Position, afterB = b.Position;
                ResolveShellContact(a, b);
                ConstrainGuard(a, afterA);
                ConstrainGuard(b, afterB);
            }
            if (a.InPlay) LimitRoute(a, lab);
            if (b.InPlay) LimitRoute(b, lab);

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

            RaceStep(a,b,dt);
            FinishLifeStep(a, b, beforeA, beforeB, inputA, inputB, dt);
        }

        private void UpdateProgress(float last, Ball a, Ball b)
        {
            if (last >= 105 && checkpoint < 3 && BothAttached(7)) SaveCheckpoint(3);
            else if (last >= 52 && checkpoint < 2 && BothAttached(5)) SaveCheckpoint(2);
            else if (last >= 32 && checkpoint < 1 && BothAttached(4)) SaveCheckpoint(1);
            if (last >= ExtensionStart + 2 &&
                (!a.InPlay || a.RailIndex >= 0) && (!b.InPlay || b.RailIndex >= 0))
                for (int i = Wings.Length - 1; i >= 0 && i + CheckpointRails.Length > checkpoint; i--)
                {
                    if (last < Wings[i].Start + 2.6f) continue;
                    SaveCheckpoint(i + CheckpointRails.Length);
                    break;
                }

            Finished = a.InPlay && b.InPlay && RelayOpen && last >= Exit &&
                Mathf.Min(a.Position.x, b.Position.x) >= Exit && BothAttached(FarRail);
        }

        private void SaveCheckpoint(int id)
        {
            checkpoint = id;
            checkpointLeadA = Balls[0].InPlay && (!Balls[1].InPlay || Balls[0].Position.x >= Balls[1].Position.x);
        }

        internal float Piston => Stroke(Time);
        internal float PistonDepth => Mathf.Lerp(2f, -.22f, Piston);
        internal bool PistonBlocks => PistonIsExtended(PistonDepth);

        internal static bool LaserHits(Vector2 center) =>
            Mathf.Abs(center.x - Laser) < Radius + LaserHalfWidth &&
            Mathf.Abs(center.y - LaserHeight) < Radius + LaserHalfHeight;

        internal static bool PistonIsExtended(float depth) => depth < PistonReach + Radius;

        internal static bool PistonHits(Vector2 center, float depth) =>
            Mathf.Abs(center.x - PistonX) < Radius + PistonHalfWidth && center.y < PistonHeight + Radius &&
            PistonIsExtended(depth);

        private bool BothAttached(int rail) =>
            (Balls[0].InPlay || Balls[1].InPlay) &&
            (!Balls[0].InPlay || Balls[0].RailIndex == rail) && (!Balls[1].InPlay || Balls[1].RailIndex == rail);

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
                if (ball.RailIndex >= 0 && !Rails[ball.RailIndex].Holds(ball.Charge))
                {
                    ball.EarlyFlipRail = IsGuarded(ball.RailIndex, ball.Position.x) ? ball.RailIndex : -1;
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
            ball.EarlyFlipRail = -1;
            ball.Impulse = ball.Power;
            ball.Velocity.y = normal * Mathf.Lerp(2.35f, 5.65f, ball.Power);
            ball.Velocity.x += Mathf.Lerp(.35f, 1.45f, ball.Power);
            ball.Pulse = normal < 0 && ball.Position.x >= ExtensionStart ? .06f : .15f;
            ball.RailIndex = -1;
            ball.Held = 0;
            ball.Charging = false;
        }

        private void ApplyRelayImpulse(Ball ball, Ball other, bool lab)
        {
            bool nearRelay = ball.Position.x >= RelayEntry && ball.Position.x <= RelayExit;
            if (!lab && (RelayUsed || RelayOpen || !nearRelay || !ball.InPlay || !other.InPlay ||
                ball.Protection > 0 || other.Protection > 0)) return;
            if (!RelayAligned(ball, other)) return;

            float push = Mathf.Lerp(5.8f, 8.4f, ball.Impulse);
            ball.Velocity.x += push;
            other.Velocity.x -= push;
            ball.Boost = 2.65f;
            if (!lab)
            {
                ball.Velocity.y = Mathf.Max(ball.Velocity.y, Mathf.Lerp(8.6f, 10.7f, ball.Impulse));
                RelayUsed = true;
                RelayLeader = ball == Balls[0] ? 0 : 1;
                other.Waiting = true;
            }
        }

        internal static bool RelayAligned(Ball lead, Ball partner)
        {
            float spacing = lead.Position.x - partner.Position.x;
            return lead.InPlay && partner.InPlay && lead.Charge == partner.Charge && spacing >= .4f && spacing <= 3.8f &&
                Mathf.Abs(lead.Position.y - partner.Position.y) <= 1.35f &&
                Mathf.Abs(lead.Depth - partner.Depth) <= 1f;
        }

        internal static Vector3 PairAcceleration(Ball a, Ball b)
        {
            if (!a.InPlay || !b.InPlay) return Vector3.zero;
            return PairAcceleration(b.Center - a.Center, a.VisibleCharge, b.VisibleCharge);
        }

        internal static Vector3 PairAcceleration(Vector3 offset, int chargeA, int chargeB)
        {
            float distance = offset.magnitude;
            if (distance >= PairRange) return Vector3.zero;
            float taper = 1 - distance / PairRange;
            float acceleration = 12f * taper * taper / (distance * distance + .42f);
            Vector3 direction = distance > .001f ? offset / distance : Vector3.left;
            return direction * (chargeA == chargeB ? -acceleration : acceleration);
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
            ball.GuardSlow = Mathf.Max(0, ball.GuardSlow - dt);
            Vector2 walk = Vector2.ClampMagnitude(new Vector2(input.Drive, input.Depth), 1) * 5.3f;
            float driveSpeed = lab ? walk.x : 5.2f + input.Drive * 2.2f;
            float x = ball.Position.x;
            bool alone = !lab && (!Balls[0].InPlay || !Balls[1].InPlay);
            bool relayHold = alone && !RelayOpen && !RelayUsed && x >= GapStart - 21;
            bool exitHold = !lab && RelayOpen && x >= Exit + .16f;
            float target = ball.Waiting || exitHold ? 0 : relayHold ? Mathf.Clamp((GapStart - 15 - x) * 2, -2, 3) : driveSpeed;
            if (ball.Returning)
            {
                if (x <= GapStart - 21 && ball.RailIndex == RelayDeck)
                {
                    ball.Returning = false;
                    ball.Velocity.x = 0f;
                }
                else target = -5.5f;
            }
            if (ball.GuardSlow > 0) target *= .65f;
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
                    !rail.Holds(ball.Charge))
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
                (x >= TurnFieldStart && x < TurnFieldEnd || InExtraField(x));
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
