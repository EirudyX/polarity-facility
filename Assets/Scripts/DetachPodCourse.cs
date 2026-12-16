using UnityEngine;

namespace PolarityFacility
{
    // 《脱轨舱》小关二灰盒规则模拟：不依赖 Unity 渲染，可无头验证。
    // 局部坐标 (x = 舱内左右、y = 船头方向)；航程 Travel 沿船头方向自动前进。
    // 所有数值均为灰盒初值，待试玩标定（修订稿 §2.7）。
    internal sealed class DetachPodCourse
    {
        // ── 灰盒可调参数 ────────────────────────────────────────────────
        internal const float MaxEnergy = 100f;
        internal const float ShotCost = 10f;          // 开炮扣最大电量 10%
        internal const float DrainPerSecond = 1.6f;   // 未充电时每秒耗电（待标定）
        internal const float ChargePerSecond = 24f;   // 双球异号同槽时每秒回电
        internal const float LowEnergy = 20f;         // 低电预警阈值
        internal const float ShipSpeed = 5f;          // 航线自动前进速度
        internal const float SteerSpeed = 1.6f;       // 转向槽横向变道速度（横向单位/秒）
        internal const float LaneSpan = 1f;           // 横向变道范围 [-1, +1]
        internal const float LaneOffset = 2.2f;       // 一条航道对应的世界横向偏移
        internal const float GateTolerance = .45f;    // 过闸允许的横向偏差
        internal const float SlotSettleTime = .2f;    // 入槽坐稳时间
        internal const float SlotReleaseTime = .2f;   // 按住离槽方向脱槽时间
        internal const float BallRadius = .42f;       // 球半径（灰盒表现用）
        internal const float SlotRadius = .45f;       // 槽心捕获半径
        internal const float BallSpeed = 4.2f;        // 舱内滚动速度
        internal const float CannonCooldown = .35f;   // 开炮冷却
        internal const float CannonRange = 30f;       // 炮可命中的前方墙距
        internal const float DoubleWallWindow = 1.5f; // 双色墙窗口 W
        internal const float ChargePulse = .6f;       // 同号充能失败的短提示时长
        internal const float CabinHalfWidth = 1.15f;  // 舱内横向边界
        internal const float CabinHalfLength = 3.3f;  // 舱内纵向边界
        internal const float CabinOffset = 1.7f;      // 两船仓中心距船体中线的距离
        internal const float FinishTravel = 205f;     // 急转判定点 / 终点
        internal const float DeadEndTravel = 207.5f;  // 死路墙位置（视觉）
        internal const float SharpWarnDistance = 22f; // 急转提前预警距离
        internal const float AutoResetDelay = 1.1f;   // 失败后自动回检查点等待时间

        internal const int SlotCharge = 0, SlotSteer = 1, SlotCannon = 2;
        internal static readonly Vector2 ChargeSlot = new Vector2(-.85f, -2.4f);
        internal static readonly Vector2 SteerSlot = new Vector2(.85f, 0f);
        internal static readonly Vector2 CannonSlot = new Vector2(0f, 2.9f);

        internal static Vector2 SlotCenter(int slot) =>
            slot == SlotCharge ? ChargeSlot : slot == SlotSteer ? SteerSlot : CannonSlot;

        internal static Vector2 SlotOutward(int slot)
        {
            Vector2 at = SlotCenter(slot);
            return at.sqrMagnitude > .0001f ? at.normalized : Vector2.up;
        }

        // 航道闸：通过时横向必须落在 Lane 航道（-1 左 / 0 中 / +1 右）容忍范围内。
        internal readonly struct Gate
        {
            internal readonly float Travel;
            internal readonly float Lane;
            internal Gate(float travel, float lane) { Travel = travel; Lane = lane; }
        }

        internal static readonly Gate[] Gates =
        {
            new Gate(24f, -1f),
            new Gate(44f, 1f),
            new Gate(172f, -1f)
        };

        // 墙：Parts 位掩码 1 = 正电机关、2 = 负电机关、3 = 双色墙。
        internal static readonly (float Travel, int Parts)[] WallSpecs =
        {
            (92f, 1),
            (112f, 2),
            (132f, 3),
            (184f, 2)
        };

        internal static readonly float[] Checkpoints = { 0f, 72f, 116f, 142f };

        internal sealed class Wall
        {
            internal float Travel;
            internal int Parts, Broken;
            internal float FirstHit;
            internal bool Open;
            internal bool HalfOpen => !Open && Broken != 0 && Broken != Parts;
            internal int NeedSecond => Parts == 3 && Broken != 0 && !Open ? 1 : 0;
            internal float WindowLeft(float elapsed) =>
                !Open && Broken != 0 ? Mathf.Max(0f, DoubleWallWindow - (elapsed - FirstHit)) : 0f;
        }

        internal sealed class Ball
        {
            internal Vector2 Position;
            internal int Charge;
            internal int Slot = -1;
            internal int Candidate = -1;
            internal float Dwell, Release, Cooldown;
            internal bool CanSnap = true; // 离开槽位范围后重新允许吸附
            internal bool Snapped => Slot >= 0;
        }

        internal readonly struct Input
        {
            internal readonly Vector2 Move;
            internal readonly bool Flip, Fire;
            internal Input(Vector2 move, bool flip = false, bool fire = false)
            {
                Move = move; Flip = flip; Fire = fire;
            }
        }

        internal enum FaultKind { None, Energy, Gate, Wall, Sharp }

        internal readonly Ball[] Balls = { new Ball(), new Ball() };
        internal Wall[] Walls = new Wall[0];
        internal float Travel, Energy, Lateral, Elapsed;
        internal bool Charging, ChargeMismatch, Finished;
        internal float MismatchPulse;
        internal int SteerDirection;
        internal string Fault;
        internal FaultKind FaultType;
        internal float ResetTimer;
        internal int CheckpointIndex;
        internal float CheckpointEnergy;
        internal int CheckpointWallMask;

        internal DetachPodCourse() => Reset();

        internal bool SharpSteer =>
            Balls[0].Slot == SlotSteer && Balls[1].Slot == SlotSteer && Balls[0].Charge == Balls[1].Charge;

        internal void Reset()
        {
            Travel = 0f; Energy = MaxEnergy; Lateral = 0f; Elapsed = 0f;
            Finished = false; Charging = false; ChargeMismatch = false; MismatchPulse = 0f;
            SteerDirection = 0;
            Fault = null; FaultType = FaultKind.None; ResetTimer = 0f;
            CheckpointIndex = 0; CheckpointEnergy = MaxEnergy; CheckpointWallMask = 0;
            Walls = new Wall[WallSpecs.Length];
            for (int i = 0; i < Walls.Length; i++)
                Walls[i] = new Wall { Travel = WallSpecs[i].Travel, Parts = WallSpecs[i].Parts };
            PlaceBalls();
        }

        internal void ResetToCheckpoint()
        {
            Travel = Checkpoints[CheckpointIndex];
            Energy = Mathf.Max(CheckpointEnergy, 0f);
            Lateral = 0f;
            Elapsed = 0f;
            Finished = false; Charging = false; ChargeMismatch = false; MismatchPulse = 0f;
            SteerDirection = 0;
            Fault = null; FaultType = FaultKind.None; ResetTimer = 0f;
            for (int i = 0; i < Walls.Length; i++)
            {
                // 检查点记录的是“到达检查点那一刻”的墙状态，提前打掉的墙复位后仍保持打开。
                bool open = (CheckpointWallMask & (1 << i)) != 0;
                Walls[i].Open = open;
                Walls[i].Broken = open ? Walls[i].Parts : 0;
                Walls[i].FirstHit = 0f;
            }
            PlaceBalls();
        }

        internal void PlaceBalls()
        {
            Assign(Balls[0], new Vector2(-.45f, -1.3f), 1);
            Assign(Balls[1], new Vector2(.45f, -1.3f), -1);
        }

        private static void Assign(Ball ball, Vector2 position, int charge)
        {
            ball.Position = position;
            ball.Charge = charge;
            ball.Slot = -1;
            ball.Candidate = -1;
            ball.CanSnap = true;
            ball.Dwell = ball.Release = ball.Cooldown = 0f;
        }

        internal void Step(float dt, Input inputA, Input inputB)
        {
            if (Fault != null)
            {
                ResetTimer -= dt;
                if (ResetTimer <= 0f) ResetToCheckpoint();
                return;
            }
            if (Finished) return;

            float previousTravel = Travel;
            Elapsed += dt;
            MismatchPulse = Mathf.Max(0f, MismatchPulse - dt);
            for (int i = 0; i < Balls.Length; i++)
                Balls[i].Cooldown = Mathf.Max(0f, Balls[i].Cooldown - dt);

            // 切极
            if (inputA.Flip) Balls[0].Charge = -Balls[0].Charge;
            if (inputB.Flip) Balls[1].Charge = -Balls[1].Charge;

            // 球在舱内滚动 / 进出槽
            MoveBall(Balls[0], inputA, dt);
            MoveBall(Balls[1], inputB, dt);

            // 充能槽：持续状态，位置激活；必须双球异号
            bool bothCharge = Balls[0].Slot == SlotCharge && Balls[1].Slot == SlotCharge;
            bool oppositePair = bothCharge && Balls[0].Charge != Balls[1].Charge;
            ChargeMismatch = bothCharge && Balls[0].Charge == Balls[1].Charge;
            Charging = oppositePair && Energy < MaxEnergy - .0001f;
            if (ChargeMismatch) MismatchPulse = ChargePulse;

            if (oppositePair) Energy = Mathf.Min(MaxEnergy, Energy + ChargePerSecond * dt);
            else Energy = Mathf.Max(0f, Energy - DrainPerSecond * dt);
            if (Energy <= 0f)
            {
                Fail(FaultKind.Energy, "电量耗尽 · 失控坠落");
                return;
            }

            // 转向槽：正 = 左变道、负 = 右变道；双球同号 = 急转；异号或无球 = 直行
            SteerDirection = SteerDirectionNow();
            Lateral = Mathf.Clamp(Lateral + SteerDirection * SteerSpeed * dt, -LaneSpan, LaneSpan);

            // 双色墙窗口过期复位
            foreach (Wall wall in Walls)
                if (!wall.Open && wall.Broken != 0 && Elapsed - wall.FirstHit > DoubleWallWindow)
                {
                    wall.Broken = 0;
                    wall.FirstHit = 0f;
                }

            // 炮位开火（A 仓固定正电炮，B 仓固定负电炮）
            if (inputA.Fire) Fire(Balls[0], 0);
            if (inputB.Fire) Fire(Balls[1], 1);

            Travel += ShipSpeed * dt;

            // 过闸
            foreach (Gate gate in Gates)
            {
                if (previousTravel < gate.Travel && Travel >= gate.Travel &&
                    Mathf.Abs(Lateral - gate.Lane) > GateTolerance)
                {
                    Fail(FaultKind.Gate, $"擦到航道闸 · 须在{LaneName(gate.Lane)}道");
                    return;
                }
            }

            // 撞墙
            foreach (Wall wall in Walls)
            {
                if (previousTravel < wall.Travel && Travel >= wall.Travel && !wall.Open)
                {
                    Fail(FaultKind.Wall, $"撞上{WallName(wall)} · 用对应船仓开炮");
                    return;
                }
            }

            if (!Finished)
            {
                for (int i = Checkpoints.Length - 1; i >= 0; i--)
                {
                    if (i <= CheckpointIndex || Travel < Checkpoints[i]) continue;
                    CheckpointIndex = i;
                    CheckpointEnergy = Mathf.Max(Energy, LowEnergy);
                    int mask = 0;
                    for (int w = 0; w < Walls.Length; w++)
                        if (Walls[w].Open) mask |= 1 << w;
                    CheckpointWallMask = mask;
                    break;
                }
            }

            if (Travel >= FinishTravel)
            {
                if (SharpSteer) Finished = true;
                else Fail(FaultKind.Sharp, "前方无路 · 两球同号进入转向槽急转");
            }
        }

        internal static string LaneName(float lane) =>
            lane < -.5f ? "左" : lane > .5f ? "右" : "中";

        internal static string WallName(Wall wall) =>
            wall.Parts == 1 ? "正电墙" : wall.Parts == 2 ? "负电墙" : "双色墙";

        private int SteerDirectionNow()
        {
            Ball a = Balls[0], b = Balls[1];
            bool aSteer = a.Slot == SlotSteer, bSteer = b.Slot == SlotSteer;
            if (aSteer && bSteer)
                return a.Charge == b.Charge ? (a.Charge > 0 ? -1 : 1) : 0;
            if (aSteer) return a.Charge > 0 ? -1 : 1;
            if (bSteer) return b.Charge > 0 ? -1 : 1;
            return 0;
        }

        private void MoveBall(Ball ball, Input input, float dt)
        {
            Vector2 direction = input.Move;
            if (direction.sqrMagnitude > 1f) direction.Normalize();
            bool halted = direction.sqrMagnitude < .01f;

            if (ball.Slot >= 0)
            {
                ball.Position = SlotCenter(ball.Slot);
                ball.Dwell = 0f;
                ball.Candidate = -1;
                // 脱槽：按住任意方向 0.2 秒即可离开（不限定“向外”方向，避免按想去方向反而出不来）
                if (!halted)
                {
                    ball.Release += dt;
                    if (ball.Release >= SlotReleaseTime - .0005f)
                    {
                        ball.Slot = -1;
                        ball.Release = 0f;
                        ball.CanSnap = false; // 走出槽位范围前不会再被吸回
                    }
                }
                else ball.Release = 0f;
                return;
            }

            ball.Position += direction * (BallSpeed * dt);
            ball.Position.x = Mathf.Clamp(ball.Position.x, -CabinHalfWidth, CabinHalfWidth);
            ball.Position.y = Mathf.Clamp(ball.Position.y, -CabinHalfLength, CabinHalfLength);

            int candidate = -1;
            for (int s = 0; s < 3; s++)
                if ((ball.Position - SlotCenter(s)).sqrMagnitude <= SlotRadius * SlotRadius)
                {
                    candidate = s;
                    break;
                }
            if (candidate < 0)
            {
                ball.CanSnap = true; // 离开所有槽位范围后重新武装
                ball.Candidate = -1;
                ball.Dwell = 0f;
                return;
            }
            if (!ball.CanSnap)
            {
                ball.Candidate = -1;
                ball.Dwell = 0f;
                return;
            }
            if (candidate == ball.Candidate)
            {
                // 只有松开方向键（稳定停驻）时才开始累计坐稳时间，路过不触发。
                if (halted) ball.Dwell += dt;
                if (ball.Dwell >= SlotSettleTime - .0005f)
                {
                    ball.Slot = candidate;
                    ball.Position = SlotCenter(candidate);
                    ball.Dwell = 0f;
                    ball.Release = 0f;
                    ball.CanSnap = false;
                }
            }
            else
            {
                ball.Candidate = candidate;
                ball.Dwell = 0f;
            }
        }

        private void Fire(Ball ball, int cabin)
        {
            if (ball.Slot != SlotCannon || ball.Cooldown > 0f) return;
            if (Energy < ShotCost) return;
            Energy -= ShotCost;
            ball.Cooldown = CannonCooldown;
            int bit = cabin == 0 ? 1 : 2;
            Wall target = null;
            float nearest = float.MaxValue;
            foreach (Wall wall in Walls)
            {
                if (wall.Open || (wall.Parts & bit) == 0) continue;
                float distance = wall.Travel - Travel;
                if (distance < -1f || distance > CannonRange) continue;
                if (distance < nearest) { nearest = distance; target = wall; }
            }
            if (target == null || (target.Broken & bit) != 0) return;
            if (target.Broken == 0)
            {
                target.Broken = bit;
                target.FirstHit = Elapsed;
                if (target.Broken == target.Parts) target.Open = true;
                return;
            }
            if (Elapsed - target.FirstHit <= DoubleWallWindow + .0001f)
            {
                target.Broken |= bit;
                if (target.Broken == target.Parts) target.Open = true;
            }
        }

        private void Fail(FaultKind kind, string message)
        {
            Fault = message;
            FaultType = kind;
            ResetTimer = AutoResetDelay;
            Charging = false;
            ChargeMismatch = false;
            SteerDirection = 0;
        }
    }
}
