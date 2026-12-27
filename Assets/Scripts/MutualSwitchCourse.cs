using System;
using UnityEngine;

namespace PolarityFacility
{
    internal sealed class MutualSwitchCourse
    {
        internal const float Radius = .42f;
        internal const float Upper = 7.95f;
        internal const float Width = 32f;
        internal const float Speed = 5.2f;
        internal const float PadHalfWidth = 1.2f;
        internal const float ChargeTime = .9f;
        internal const float Gravity = 17f, MaxLiftSpeed = 6.9f, FallBelowLane = 1.6f;
        internal const float IntroStep = .16f;
        internal const float FieldStart = 6.2f, FieldEnd = 12.9f;
        internal const float LaserWarning = .38f;
        internal const float RetryTime = 1.05f;
        internal const float PlateTime = .12f, ExtensionTime = .75f, RetractionTime = .62f;
        internal const float DoorTime = 1.50f, RelightTime = 4.15f;
        internal const float FieldRailHeight = 2.85f;
        internal static readonly float[] BankStarts = { .22f, .95f, 1.82f, 2.65f };

        internal enum Stage { Exchange, Alternating, Interlock, Receiver }
        internal enum Fault { None, Fall, PowerLoss, Laser, WithdrawnBridge }
        internal enum SignalKind { PadDown, PadUp, BridgeDocked, ShoreReached, Fault, RoomCompleted, PowerBank, SyncAwarded }

        internal readonly struct Signal
        {
            internal readonly SignalKind Kind;
            internal readonly int Id, Target;
            internal Signal(SignalKind kind, int id, int target)
            {
                Kind = kind;
                Id = id;
                Target = target;
            }
        }

        internal readonly struct Command
        {
            internal readonly float Drive;
            internal readonly bool Flip, Hold;
            internal Command(float drive, bool flip = false, bool hold = false)
            {
                Drive = drive;
                Flip = flip;
                Hold = hold;
            }
        }

        internal readonly struct Surface
        {
            internal readonly float Start, End, Height;
            internal readonly int Lane, Source;
            internal Surface(int lane, float start, float end, float rise = 0, int source = -1)
            {
                Lane = lane;
                Start = start;
                End = end;
                Height = Base(lane) + rise;
                Source = source;
            }

            internal float Tip(float travel) => Mathf.Lerp(Start, End, travel);
        }

        internal readonly struct Position
        {
            internal readonly float X, Y;
            internal Position(float x, float y) { X = x; Y = y; }
        }

        internal sealed class Ball
        {
            internal float X, Y, Vx, Vy, Held, Pulse;
            internal int Charge;
            internal bool Grounded, FixedFloor, ChargeLocked;
            internal bool LostBridge;
            internal float Roll;
            internal int VisibleCharge => Pulse > 0 ? -Charge : Charge;
        }

        internal sealed class Switch
        {
            internal bool Occupied, Powered;
            internal float Travel;
        }

        internal sealed class Room
        {
            internal readonly Surface[] Floors, Bridges;
            internal readonly Position[] Pads;
            internal readonly float[] Lasers;
            internal Room(Surface[] floors, Surface[] bridges, Position[] pads, float laserA, float laserB)
            {
                Floors = floors;
                Bridges = bridges;
                Pads = pads;
                Lasers = new[] { laserA, laserB };
            }
        }

        private static readonly Room[] Rooms =
        {
            new Room(
                new[] { new Surface(0, 0, 8), new Surface(0, 17, Width), new Surface(1, 0, 8),
                    new Surface(1, 17, 18.25f), new Surface(1, 18.25f, 19.25f, IntroStep), new Surface(1, 19.25f, Width) },
                new[] { new Surface(0, 8, 17, source: 1), new Surface(1, 8, 17, source: 0) },
                new[] { new Position(4, Upper), new Position(25.8f, 0) }, -1, 21.6f),
            new Room(
                new[] { new Surface(0, 0, 7.8f), new Surface(0, 12.3f, 21, 1.4f), new Surface(0, 26, Width, 1.4f),
                    new Surface(1, 0, 8), new Surface(1, 17, Width) },
                new[] { new Surface(0, 21, 26, 1.4f, 1), new Surface(1, 8, 17, source: 0) },
                new[] { new Position(28.7f, Upper + 1.4f), new Position(4, 0) }, 17.6f, -1),
            new Room(
                new[] { new Surface(0, 0, Width), new Surface(1, 0, Width) },
                Array.Empty<Surface>(), new[] { new Position(25, Upper), new Position(25, 0) }, 12.5f, 15f),
            new Room(
                new[] { new Surface(0, 0, Width), new Surface(1, 0, Width) },
                Array.Empty<Surface>(), new[] { new Position(21, Upper), new Position(21, 0) }, -1, -1)
        };

        internal readonly Ball[] Balls = { new Ball(), new Ball() };
        internal readonly Switch[] Switches = { new Switch(), new Switch() };
        internal readonly float[] Travel = new float[2];
        internal Stage Current { get; private set; }
        internal Room Layout => Rooms[(int)Current];
        internal Fault Failure { get; private set; }
        internal float FailureTime { get; private set; }
        internal bool Committed { get; private set; }
        internal float Sequence { get; private set; }
        internal bool Finished => Current == Stage.Receiver && Committed && Sequence >= RelightTime;
        internal bool FieldPowered => Current == Stage.Alternating && Switches[1].Powered;
        internal float LaserTime { get; private set; }
        internal bool DynamicLaserLive => LaserTime >= LaserWarning;
        internal int Checkpoint { get; private set; }
        internal int Sync { get; private set; }
        internal int Attempts { get; private set; }
        internal int ResetSerial { get; private set; }
        internal int FailedLane { get; private set; }
        internal readonly Signal[] Signals = new Signal[12];
        internal int SignalCount { get; private set; }
        internal bool Ready(int lane) => Balls[lane].FixedFloor && Balls[lane].X >= 29.2f;

        internal bool OnFarBank(Surface bridge)
        {
            Ball ball = Balls[bridge.Lane];
            return ball.FixedFloor && ball.X >= bridge.End + Radius * .43f;
        }

        internal bool OnExchangeBank(int lane) => OnFarBank(Layout.Bridges[lane]);

        private readonly Position[] saved = new Position[2];
        private readonly int[] savedCharges = new int[2];
        private int resolvedAwards;
        private int signalId;
        private int shoresReached;
        private float fieldPhaseAge;

        internal MutualSwitchCourse() => Restart();
        internal static float Base(int lane) => lane == 0 ? Upper : 0;
        internal bool LaserLive(int lane) => Layout.Lasers[lane] >= 0 &&
            (Current != Stage.Alternating || DynamicLaserLive);

        internal void Restart()
        {
            Sync = resolvedAwards = Attempts = 0;
            Enter(Stage.Exchange);
        }

        private void Enter(Stage stage)
        {
            Current = stage;
            Checkpoint = 0;
            shoresReached = 0;
            for (int lane = 0; lane < 2; lane++)
            {
                saved[lane] = new Position(1.7f, Base(lane));
                savedCharges[lane] = stage == Stage.Exchange ? 1 - 2 * lane : Balls[lane].Charge;
            }
            Restore();
        }

        internal void Retry()
        {
            if (Finished) { Restart(); return; }
            if (Committed) return;
            if (Failure == Fault.None) Attempts++;
            Restore();
        }

        private void Restore()
        {
            ResetSerial++;
            SignalCount = 0;
            Failure = Fault.None;
            FailedLane = -1;
            FailureTime = Sequence = LaserTime = 0;
            fieldPhaseAge = float.PositiveInfinity;
            Committed = false;
            shoresReached = 0;
            for (int lane = 0; lane < 2; lane++)
            {
                Ball ball = Balls[lane];
                ball.X = saved[lane].X;
                ball.Y = saved[lane].Y;
                ball.Charge = savedCharges[lane];
                ball.Vx = ball.Vy = ball.Held = ball.Pulse = ball.Roll = Travel[lane] = 0;
                ball.Grounded = ball.FixedFloor = true;
                ball.ChargeLocked = false;
                ball.LostBridge = false;
                Switches[lane].Occupied = Switches[lane].Powered = false;
                Switches[lane].Travel = 0;
            }
            foreach (Surface bridge in Layout.Bridges)
                if (OnFarBank(bridge)) shoresReached |= 1 << bridge.Lane;
        }

        internal void Skip()
        {
            if (!Committed) return;
            if (Current == Stage.Receiver) Sequence = RelightTime;
            else Enter((Stage)((int)Current + 1));
        }

        internal void Step(float dt, Command a, Command b)
        {
            SignalCount = 0;
            if (Failure != Fault.None)
            {
                FailureTime += dt;
                if (FailureTime >= RetryTime) Restore();
                return;
            }

            if (Committed)
            {
                float prior = Sequence;
                Sequence = Mathf.Min(Current == Stage.Receiver ? RelightTime : DoorTime, Sequence + dt);
                if (Current == Stage.Receiver)
                    for (int i = 0; i < BankStarts.Length; i++)
                        if (prior < BankStarts[i] && Sequence >= BankStarts[i]) Emit(SignalKind.PowerBank, i);
                if (Current != Stage.Receiver && Sequence >= (Current == Stage.Interlock ? DoorTime : .68f))
                    Skip();
                return;
            }

            Position oldA = new Position(Balls[0].X, Balls[0].Y), oldB = new Position(Balls[1].X, Balls[1].Y);
            bool previousField = FieldPowered;
            Vector3 force = CollapseCourse.PairAcceleration(new Vector3(oldB.X - oldA.X, oldB.Y - oldA.Y, 0f),
                Balls[0].VisibleCharge, Balls[1].VisibleCharge);
            Move(Balls[0], 0, a, dt, force);
            Move(Balls[1], 1, b, dt, -force);
            UpdateSwitch(0, dt);
            UpdateSwitch(1, dt);
            foreach (Surface bridge in Layout.Bridges)
            {
                bool power = Switches[bridge.Source].Powered;
                float prior = Travel[bridge.Lane];
                Travel[bridge.Lane] = Mathf.MoveTowards(Travel[bridge.Lane], power ? 1 : 0, dt / (power ? ExtensionTime : RetractionTime));
                if (prior < 1 && Travel[bridge.Lane] >= 1) Emit(SignalKind.BridgeDocked, bridge.Lane);
            }
            LaserTime = FieldPowered ? Mathf.Min(LaserWarning, LaserTime + dt) : 0;
            fieldPhaseAge = FieldPowered == previousField ? fieldPhaseAge + dt : 0;

            Fault faultA = Resolve(0, oldA);
            Fault faultB = Resolve(1, oldB);
            Failure = faultA != Fault.None ? faultA : faultB;
            if (Failure != Fault.None)
            {
                FailedLane = faultA != Fault.None && faultB != Fault.None ? -1 : faultA != Fault.None ? 0 : 1;
                Attempts++;
                Emit(SignalKind.Fault, FailedLane);
                return;
            }

            if (Current == Stage.Exchange || Current == Stage.Alternating)
            {
                foreach (Surface bridge in Layout.Bridges)
                {
                    int mask = 1 << bridge.Lane;
                    if (!OnFarBank(bridge))
                    {
                        if (Balls[bridge.Lane].X < bridge.End) shoresReached &= ~mask;
                        continue;
                    }
                    if ((shoresReached & mask) != 0) continue;
                    shoresReached |= mask;
                    Emit(SignalKind.ShoreReached, bridge.Lane);
                }
                CheckProgress();
                Committed = Ready(0) && Ready(1);
            }
            else Committed = Switches[0].Powered && Switches[1].Powered;
            if (Committed) Emit(SignalKind.RoomCompleted, (int)Current);
        }

        private void Emit(SignalKind signal, int target) =>
            Signals[SignalCount++] = new Signal(signal, ++signalId, target);

        private void Move(Ball ball, int lane, Command input, float dt, Vector3 pair)
        {
            if (input.Flip) ball.Charge = -ball.Charge;
            ball.Pulse = Mathf.Max(0, ball.Pulse - dt);
            if (!input.Hold) ball.ChargeLocked = false;
            if (ball.Grounded && !ball.ChargeLocked)
            {
                if (input.Hold) ball.Held += dt;
                if (ball.Held >= ChargeTime || (!input.Hold && ball.Held > 0))
                {
                    ball.Vy = Mathf.Lerp(3.3f, MaxLiftSpeed, Mathf.Clamp01(ball.Held / ChargeTime));
                    ball.ChargeLocked = input.Hold;
                    ball.Held = 0;
                    ball.Pulse = .15f;
                    ball.Grounded = ball.FixedFloor = false;
                }
            }

            ball.Vx = Mathf.MoveTowards(ball.Vx, input.Drive * Speed,
                dt * (Mathf.Abs(input.Drive) < .01f ? 33f : 22f));
            ball.Vx += pair.x * dt;
            float previousX = ball.X;
            ball.X = Mathf.Clamp(ball.X + ball.Vx * dt, Radius, Width - Radius);
            ball.Roll -= (ball.X - previousX) / Radius * Mathf.Rad2Deg;
            if (ball.Grounded && HasSupport(lane, ball.X, ball.Y, out bool permanent))
            {
                ball.FixedFloor = permanent;
                return;
            }
            if (ball.FixedFloor && TryRollOverStep(ball, lane)) return;

            if (ball.Grounded && !ball.FixedFloor)
                foreach (Surface bridge in Layout.Bridges)
                    if (bridge.Lane == lane && !Switches[bridge.Source].Powered) ball.LostBridge = true;
            ball.Grounded = ball.FixedFloor = false;
            ball.Held = 0;
            float oldY = ball.Y;
            bool inField = lane == 0 && FieldPowered && ball.X >= FieldStart && ball.X <= FieldEnd &&
                ball.Y > Upper + .12f;
            // Upward E and into-screen B. Rightward velocity bends a positive charge upward.
            float field = inField ? ball.Charge * (19f + 1.8f * ball.Vx) : 0;
            ball.Vy += (field - Gravity + pair.y) * dt;
            ball.Y += ball.Vy * dt;
            if (inField && ball.Y > Upper + FieldRailHeight)
            {
                ball.Y = Upper + FieldRailHeight;
                ball.Vy = Mathf.Min(0, ball.Vy);
            }

            foreach (Surface floor in Layout.Floors) Land(ball, lane, floor, floor.End, oldY, true);
            foreach (Surface bridge in Layout.Bridges)
                if (Travel[lane] > 0) Land(ball, lane, bridge, bridge.Tip(Travel[lane]), oldY, false);
        }

        private static void Land(Ball ball, int lane, Surface surface, float end, float oldY, bool permanent)
        {
            if (lane != surface.Lane || ball.X < surface.Start || ball.X > end ||
                oldY < surface.Height || ball.Y > surface.Height || ball.Vy > 0) return;
            ball.Y = surface.Height;
            ball.Vy = 0;
            ball.Grounded = true;
            ball.FixedFloor = permanent;
            ball.LostBridge = false;
        }

        private bool TryRollOverStep(Ball ball, int lane)
        {
            foreach (Surface floor in Layout.Floors)
            {
                if (floor.Lane != lane || ball.X < floor.Start || ball.X > floor.End ||
                    Mathf.Abs(floor.Height - ball.Y) > .17f) continue;
                ball.Y = floor.Height;
                return true;
            }
            return false;
        }

        private bool HasSupport(int lane, float x, float y, out bool permanent)
        {
            foreach (Surface floor in Layout.Floors)
            {
                if (!Contains(floor, lane, x, y, floor.End)) continue;
                permanent = true;
                return true;
            }
            permanent = false;
            foreach (Surface bridge in Layout.Bridges)
                if (Travel[lane] > 0 && Contains(bridge, lane, x, y, bridge.Tip(Travel[lane]))) return true;
            return false;
        }

        private static bool Contains(Surface surface, int lane, float x, float y, float end) =>
            surface.Lane == lane && x >= surface.Start && x <= end && Mathf.Abs(surface.Height - y) < .001f;

        private void UpdateSwitch(int lane, float dt)
        {
            Ball ball = Balls[lane];
            Switch state = Switches[lane];
            Position pad = Layout.Pads[lane];
            float edge = PadHalfWidth - (state.Occupied ? 0 : .07f);
            bool wasOccupied = state.Occupied;
            state.Occupied = ball.FixedFloor && Mathf.Abs(ball.X - pad.X) <= edge && Mathf.Abs(ball.Y - pad.Y) < .01f;
            if (wasOccupied != state.Occupied) Emit(state.Occupied ? SignalKind.PadDown : SignalKind.PadUp, lane);
            state.Travel = Mathf.MoveTowards(state.Travel, state.Occupied ? 1 : 0, dt / PlateTime);
            state.Powered = state.Occupied && state.Travel >= 1;
        }

        private Fault Resolve(int lane, Position from)
        {
            Ball ball = Balls[lane];
            if (ball.Grounded && !HasSupport(lane, ball.X, ball.Y, out _))
            {
                ball.LostBridge = !ball.FixedFloor;
                ball.Grounded = ball.FixedFloor = false;
            }
            if (ball.Y < Base(lane) - FallBelowLane)
                return ball.LostBridge ? Fault.WithdrawnBridge :
                    lane == 0 && Current == Stage.Alternating && ball.X < 14 ? Fault.PowerLoss : Fault.Fall;

            if (!LaserLive(lane)) return Fault.None;
            float laser = Layout.Lasers[lane];
            if (Mathf.Min(ball.X, from.X) > laser + Radius || Mathf.Max(ball.X, from.X) < laser - Radius)
                return Fault.None;
            float dx = ball.X - from.X;
            float low = Mathf.Min(from.Y, ball.Y);
            if (Mathf.Abs(dx) > .0001f)
            {
                float enter = Mathf.Clamp01((laser - Mathf.Sign(dx) * Radius - from.X) / dx);
                float leave = Mathf.Clamp01((laser + Mathf.Sign(dx) * Radius - from.X) / dx);
                low = Mathf.Min(Mathf.Lerp(from.Y, ball.Y, enter), Mathf.Lerp(from.Y, ball.Y, leave));
            }
            float safeHeight = Base(lane) + (Current == Stage.Alternating ? 3.88f : .46f);
            return low < safeHeight ? Fault.Laser : Fault.None;
        }

        private void CheckProgress()
        {
            if (!Balls[0].FixedFloor || !Balls[1].FixedFloor) return;
            if (Current == Stage.Exchange)
            {
                if (Checkpoint == 0 && Balls[0].X < 7.1f && Balls[1].X > 22.3f)
                    Save(1, 2.45f, 24.2f);
                return;
            }

            if (Balls[0].X >= 13.1f)
            {
                Reward(1, FieldPowered && fieldPhaseAge <= 4.2f);
                if (Checkpoint < 1 && Balls[1].X < 7.1f) Save(1, 13.4f, 2.45f);
            }
            if (Balls[0].X >= 18.25f)
            {
                Reward(2, !FieldPowered && fieldPhaseAge <= 2.4f);
                if (Checkpoint < 2 && Balls[1].X < 7.1f) Save(2, 19.45f, 2.45f);
            }
            if (Balls[0].X >= 26.6f)
            {
                Reward(4, FieldPowered && fieldPhaseAge <= 4.2f);
                if (Checkpoint < 3 && Balls[1].X < 7.1f) Save(3, 27.1f, 2.45f);
            }
        }

        private void Save(int id, float xA, float xB)
        {
            Checkpoint = id;
            SaveLane(0, xA);
            SaveLane(1, xB);
        }

        private void SaveLane(int lane, float x)
        {
            foreach (Surface surface in Layout.Floors)
            {
                if (surface.Lane != lane || x <= surface.Start + Radius || x >= surface.End - Radius) continue;
                saved[lane] = new Position(x, surface.Height);
                savedCharges[lane] = Balls[lane].Charge;
                return;
            }
            throw new InvalidOperationException($"Unsafe Mutual Switch checkpoint {Current}/{Checkpoint}/{lane} at {x}");
        }

        private void Reward(int flag, bool timely)
        {
            if ((resolvedAwards & flag) != 0) return;
            resolvedAwards |= flag;
            if (timely)
            {
                Sync++;
                Emit(SignalKind.SyncAwarded, Sync);
            }
        }
    }
}
