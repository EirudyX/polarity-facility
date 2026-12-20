using UnityEngine;

namespace PolarityFacility
{
    // 《脱轨舱》小关二模拟层：纯规则，不依赖 Unity 渲染，可无头验证。
    // 舱内局部坐标 (x = 左右、y = 船头方向)；航程 Travel 沿船头方向自动前进。
    // 数值为 v0.3 细化稿初值，集中在本文件顶部。
    internal sealed class DetachPodCourse
    {
        // ── 可调参数 ────────────────────────────────────────────────────
        internal const float MaxEnergy = 100f;
        internal const float ShotCost = 10f;           // 每炮扣最大电量 10%
        internal const float DrainPerSecond = 1.6f;    // 未充电时每秒耗电
        internal const float ChargePerSecond = 24f;    // 双球异号同槽每秒回电
        internal const float LowEnergy = 20f;          // 低电预警阈值
        internal const float DashCost = 15f;           // 过载冲刺耗电
        internal const float DashSpeed = 9f;           // 冲刺时船速
        internal const float DashTime = .4f;           // 冲刺持续
        internal const float DashCooldown = 3f;        // 冲刺冷却
        internal const float BatteryBonus = 50f;       // 电池回电（封顶 100）
        internal const float NearMissEdge = .20f;      // 贴边区间下界（上界 = GateTolerance）
        internal const float NearMissReward = 2f;      // 贴边奖励电量
        internal const float ShipSpeed = 5f;
        internal const float SteerSpeed = 1.6f;
        internal const float LaneSpan = 1f;
        internal const float LaneOffset = 3.9f;        // 一条航道对应的世界横向偏移（航道宽 > 船宽）
        internal const float ShipNose = 3.15f;         // 船头到船体中心的距离：闸/墙/裂纹/急转按船头判定
        internal const float GateTolerance = .45f;
        internal const float SlotSettleTime = .16f;    // 坐稳吸附（缩短死区，配合环进度反馈）
        internal const float SlotReleaseTime = .12f;   // 按住任意方向脱槽
        internal const float BallRadius = .34f;
        internal const float SlotRadius = .38f;
        internal const float BallSpeed = 4.2f;
        internal const float CannonCooldown = .35f;
        internal const float CannonRange = 30f;
        internal const float DoubleWallWindow = 1.5f;
        internal const float ChargePulse = .6f;
        internal const float CabinHalfWidth = 1f;
        internal const float CabinHalfLength = 2.9f;
        internal const float CabinOffset = 1.08f;
        internal const float FinishTravel = 1260f;     // 落地 / 结算
        internal const float DeadEndTravel = 1268f;    // 死路视觉墙
        internal const float SharpTravel = 1180f;      // 急转判定点（船头触到）
        internal const float SharpWarnDistance = 25f;  // 急转提前预警距离
        internal const float AutoResetDelay = 1.1f;
        internal const float CrackHalfWidth = .78f;    // 裂纹障碍挡道半宽（横向单位）
        internal const float DoubleSectionStart = 540f, DoubleSectionEnd = 680f;
        private const double WindowTolerance = .000001d;

        internal const int SlotCharge = 0, SlotSteer = 1, SlotCannon = 2;
        internal static readonly Vector2 ChargeSlot = new Vector2(-.72f, -2.05f);
        internal static readonly Vector2 SteerSlot = new Vector2(.72f, 0f);
        internal static readonly Vector2 CannonSlot = new Vector2(0f, 2.45f);
        internal static readonly Vector2 HomeSlot = new Vector2(0f, -.7f);

        internal static Vector2 SlotCenter(int slot) =>
            slot == SlotCharge ? ChargeSlot : slot == SlotSteer ? SteerSlot :
            slot == SlotCannon ? CannonSlot : HomeSlot;

        internal static Vector2 SlotOutward(int slot)
        {
            Vector2 at = SlotCenter(slot);
            return at.sqrMagnitude > .0001f ? at.normalized : Vector2.up;
        }

        // ── 路线 ────────────────────────────────────────────────────────
        internal readonly struct Gate
        {
            internal readonly float Travel, Lane;
            internal Gate(float travel, float lane) { Travel = travel; Lane = lane; }
        }

        // 闸：开放道（-1 左 / 0 中 / +1 右）。
        internal static readonly Gate[] Gates =
        {
            new Gate(24f, -1f), new Gate(48f, 1f), new Gate(76f, -1f), new Gate(104f, 1f),
            new Gate(132f, -1f), new Gate(162f, 1f),                                    // 2-1 起飞
            new Gate(706f, -1f),                                                         // 2-5 拍1
            new Gate(806f, 1f), new Gate(832f, 0f),                                      // 2-5 拍2
            new Gate(1006f, -1f),                                                        // 2-5 拍3
            new Gate(1076f, 1f)                                                          // 2-6
        };

        internal enum WallKind { Block, FinalGate }

        // 墙：Parts 位掩码 1 = 正电机关、2 = 负电机关、3 = 双色墙。
        internal static readonly (float Travel, int Parts, WallKind Kind)[] WallSpecs =
        {
            (340f, 1, WallKind.Block), (425f, 2, WallKind.Block),
            (480f, 1, WallKind.Block), (505f, 2, WallKind.Block),
            (600f, 3, WallKind.Block),                                                     // 2-4 双色墙 ★
            (736f, 1, WallKind.Block), (858f, 2, WallKind.Block), (940f, 3, WallKind.Block), // 2-5
            (1106f, 2, WallKind.Block),                                                    // 2-6
            (1225f, 3, WallKind.FinalGate)                                                 // 终点双色门
        };

        // 裂纹障碍（仅冲刺可撞碎；否则须绕开）：2-5 喘息窗前。
        internal static readonly (float Travel, float Lane)[] CrackSpecs =
        {
            (748f, -1f), (872f, 0f), (1016f, -1f)
        };

        internal static readonly float[] BatterySpecs = { 300f, 886f };
        internal static readonly float[] Checkpoints = { 0f, 190f, 310f, 370f, 455f, 540f, 680f, 780f, 910f, 1050f };
        internal static readonly float[] ChargeWindows = { 230f, 280f, 395f, 565f, 760f, 886f, 1030f, 1130f };
        // 场景分段边界：2-1 / 2-2 / 2-3 / 2-4 / 2-5 / 2-6
        internal static readonly float[] ZoneBounds = { 0f, 190f, 310f, 540f, 680f, 1050f, 1260f };
        internal static readonly string[] ZoneNames = { "2-1 起飞", "2-2 首充", "2-3 单色墙", "2-4 双色墙", "2-5 混合压力", "2-6 急转脱出" };

        internal enum FaultKind { None, Energy, Gate, Wall, Sharp, Crack }
        internal enum ActionKind { Shot, Opened, Expired, Passed, Dash, Respawn }
        internal enum ActionResult { Hit, Duplicate, Unlocked, NotSeated, Cooling, LowPower, Miss }

        internal readonly struct ActionEvent
        {
            internal readonly ActionKind Kind;
            internal readonly ActionResult Result;
            internal readonly int Cabins, Wall, Broken, Step;
            internal readonly double Time;
            internal readonly float Before, After;
            internal ActionEvent(ActionKind kind, ActionResult result, int cabins, int wall, int broken,
                int step, double time, float before, float after)
            {
                Kind = kind; Result = result; Cabins = cabins; Wall = wall; Broken = broken;
                Step = step; Time = time; Before = before; After = after;
            }
            internal bool Fired => Kind == ActionKind.Shot &&
                (Result == ActionResult.Hit || Result == ActionResult.Duplicate || Result == ActionResult.Miss);
        }

        internal sealed class Wall
        {
            internal float Travel;
            internal int Parts, Broken;
            internal double FirstHit;
            internal int Owner;
            internal bool Open;
            internal WallKind Kind;
            internal bool HalfOpen => !Open && Broken != 0 && Broken != Parts;
            internal bool WindowExpired(double now) => HalfOpen && now - FirstHit > DoubleWallWindow + WindowTolerance;
            internal float WindowLeft(double now) =>
                HalfOpen ? Mathf.Max(0f, (float)(DoubleWallWindow - (now - FirstHit))) : 0f;
        }

        internal sealed class Crack
        {
            internal float Travel, Lane;
            internal bool Alive = true;
        }

        internal sealed class Battery
        {
            internal float Travel;
            internal bool Taken;
        }

        internal sealed class Ball
        {
            internal Vector2 Position;
            internal int Charge;
            internal int Slot = -1;
            internal int Candidate = -1;
            internal float Dwell, Release, Cooldown;
            internal bool CanSnap = true; // 走出槽位范围前不再吸附
            internal bool Snapped => Slot >= 0;
        }

        internal readonly struct Input
        {
            internal readonly Vector2 Move;
            internal readonly bool Flip, Fire, Dash;
            internal Input(Vector2 move, bool flip = false, bool fire = false, bool dash = false)
            {
                Move = move; Flip = flip; Fire = fire; Dash = dash;
            }
        }

        // ── 状态 ────────────────────────────────────────────────────────
        internal readonly Ball[] Balls = { new Ball(), new Ball() };
        internal Wall[] Walls = new Wall[0];
        internal Crack[] Cracks = new Crack[0];
        internal Battery[] Batteries = new Battery[0];
        internal float Travel, Energy, Lateral, Elapsed;
        internal bool Charging, ChargeMismatch, Finished, SharpTurned;
        internal float MismatchPulse, NearMissPulse, BatteryPulse, DashDenyPulse;
        internal float DashTimer, DashLeft;
        internal int SteerDirection;
        internal string Fault;
        internal FaultKind FaultType;
        internal float ResetTimer;
        internal int CheckpointIndex;
        internal float CheckpointEnergy;
        internal int CheckpointWallMask;
        internal int ShotsFired, NearMisses, CracksSmashed, DashesUsed, Faults, DashDeniedCount;
        internal int LastFiredMask; // 本步真正开火的舱位（1=A, 2=B），供特效/音频按舱播放
        internal float SharpTurnedAt = -1f;
        internal int SharpSide;
        internal float LastBatteryGain;
        internal float TotalTime;
        internal double ActionTime { get; private set; }
        internal int StepId { get; private set; }
        internal ActionEvent[] Events { get; } = new ActionEvent[WallSpecs.Length * 2 + 8];
        internal int EventCount { get; private set; }
        internal float Nose => Travel + ShipNose;

        internal float ImpactDistance(float at) => at - Nose;

        internal float ImpactTime(float at)
        {
            float distance = Mathf.Max(0, ImpactDistance(at)), boost = DashTimer * DashSpeed;
            return distance <= boost ? distance / DashSpeed : DashTimer + (distance - boost) / ShipSpeed;
        }

        internal bool OppositeCharge => Balls[0].Slot == SlotCharge && Balls[1].Slot == SlotCharge &&
            Balls[0].Charge != Balls[1].Charge;

        private void Emit(ActionKind kind, ActionResult result, int cabins = 0, int wall = -1,
            int broken = 0, float? before = null)
        {
            Events[EventCount++] = new ActionEvent(kind, result, cabins, wall, broken, StepId, ActionTime, before ?? Energy, Energy);
        }

        internal DetachPodCourse() => Reset();

        internal bool SharpSteer =>
            Balls[0].Slot == SlotSteer && Balls[1].Slot == SlotSteer && Balls[0].Charge == Balls[1].Charge;

        internal bool InRange(Crack crack, float lateral) => Mathf.Abs(lateral - crack.Lane) <= CrackHalfWidth;

        internal bool DashDenied => DashDenyPulse > 0f;

        internal int BatteriesTaken
        {
            get
            {
                int count = 0;
                foreach (Battery battery in Batteries) if (battery.Taken) count++;
                return count;
            }
        }

        internal int ZoneIndex
        {
            get
            {
                for (int i = ZoneBounds.Length - 2; i >= 0; i--)
                    if (Travel >= ZoneBounds[i]) return i;
                return 0;
            }
        }

        internal string Grade
        {
            get
            {
                if (!Finished) return "-";
                if (Energy >= 50f && Faults == 0) return "S";
                if (Energy >= 30f) return "A";
                return "B";
            }
        }

        internal void Reset()
        {
            Travel = 0f; Energy = MaxEnergy; Lateral = 0f; Elapsed = 0f; TotalTime = 0f;
            Finished = false; SharpTurned = false; SharpTurnedAt = -1f; SharpSide = 0;
            Charging = false; ChargeMismatch = false;
            MismatchPulse = NearMissPulse = BatteryPulse = DashDenyPulse = LastBatteryGain = 0f;
            DashTimer = 0f; DashLeft = 0f;
            SteerDirection = 0;
            Fault = null; FaultType = FaultKind.None; ResetTimer = 0f;
            CheckpointIndex = 0; CheckpointEnergy = MaxEnergy; CheckpointWallMask = 0;
            ShotsFired = NearMisses = CracksSmashed = DashesUsed = Faults = DashDeniedCount = 0;
            ActionTime = 0; StepId = EventCount = LastFiredMask = 0;
            Walls = new Wall[WallSpecs.Length];
            for (int i = 0; i < Walls.Length; i++)
                Walls[i] = new Wall { Travel = WallSpecs[i].Travel, Parts = WallSpecs[i].Parts, Kind = WallSpecs[i].Kind };
            Cracks = new Crack[CrackSpecs.Length];
            for (int i = 0; i < Cracks.Length; i++)
                Cracks[i] = new Crack { Travel = CrackSpecs[i].Travel, Lane = CrackSpecs[i].Lane };
            Batteries = new Battery[BatterySpecs.Length];
            for (int i = 0; i < Batteries.Length; i++)
                Batteries[i] = new Battery { Travel = BatterySpecs[i] };
            PlaceBalls();
        }

        internal void ResetDoubleSection()
        {
            Reset();
            CheckpointIndex = System.Array.IndexOf(Checkpoints, DoubleSectionStart);
            for (int i = 0; i < Walls.Length; i++)
                if (Walls[i].Travel < DoubleSectionStart) CheckpointWallMask |= 1 << i;
            ResetToCheckpoint();
        }

        internal void ResetToCheckpoint()
        {
            Travel = Checkpoints[CheckpointIndex];
            Energy = Mathf.Max(CheckpointEnergy, 0f);
            Lateral = 0f;
            Elapsed = 0f;
            ActionTime = 0; EventCount = LastFiredMask = 0;
            Finished = false; SharpTurned = false; SharpTurnedAt = -1f; SharpSide = 0;
            Charging = false; ChargeMismatch = false;
            MismatchPulse = NearMissPulse = BatteryPulse = DashDenyPulse = LastBatteryGain = 0f;
            DashTimer = 0f; DashLeft = 0f;
            SteerDirection = 0;
            Fault = null; FaultType = FaultKind.None; ResetTimer = 0f;
            // 检查点记录“到达那一刻”的墙状态；提前打掉的墙保持打开。
            for (int i = 0; i < Walls.Length; i++)
            {
                bool open = (CheckpointWallMask & (1 << i)) != 0;
                Walls[i].Open = open;
                Walls[i].Broken = open ? Walls[i].Parts : 0;
                Walls[i].FirstHit = 0f;
                Walls[i].Owner = 0;
            }
            for (int i = 0; i < Cracks.Length; i++)
                Cracks[i].Alive = Cracks[i].Travel > Travel;
            for (int i = 0; i < Batteries.Length; i++)
                Batteries[i].Taken = Batteries[i].Travel < Travel;
            PlaceBalls();
        }

        internal void PlaceBalls()
        {
            Assign(Balls[0], new Vector2(-.38f, -1.15f), 1);
            Assign(Balls[1], new Vector2(.38f, -1.15f), -1);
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
            EventCount = LastFiredMask = 0;
            if (Fault != null)
            {
                ResetTimer -= dt;
                if (ResetTimer <= 0f)
                {
                    ResetToCheckpoint();
                    Emit(ActionKind.Respawn, ActionResult.Unlocked);
                }
                return;
            }
            if (Finished) return;

            float previousTravel = Travel;
            StepId++;
            Elapsed += dt;
            ActionTime += dt;
            TotalTime += dt;
            MismatchPulse = Mathf.Max(0f, MismatchPulse - dt);
            NearMissPulse = Mathf.Max(0f, NearMissPulse - dt);
            BatteryPulse = Mathf.Max(0f, BatteryPulse - dt);
            DashDenyPulse = Mathf.Max(0f, DashDenyPulse - dt);
            DashLeft = Mathf.Max(0f, DashLeft - dt);
            DashTimer = Mathf.Max(0f, DashTimer - dt);
            for (int i = 0; i < Balls.Length; i++)
                Balls[i].Cooldown = Mathf.Max(0f, Balls[i].Cooldown - dt);

            // 切极
            if (inputA.Flip) Balls[0].Charge = -Balls[0].Charge;
            if (inputB.Flip) Balls[1].Charge = -Balls[1].Charge;

            // 舱内滚动 / 进出槽
            MoveBall(Balls[0], inputA, dt);
            MoveBall(Balls[1], inputB, dt);

            // 充能槽：位置激活，双球异号同槽才回电
            bool bothCharge = Balls[0].Slot == SlotCharge && Balls[1].Slot == SlotCharge;
            bool oppositePair = OppositeCharge;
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

            // 过载冲刺（槽外按冲刺键；扣 15%，0.4s 提速，3s 冷却）
            int dashMask = (inputA.Dash ? 1 : 0) | (inputB.Dash ? 2 : 0);
            if (dashMask != 0) TryDash(dashMask);

            // 转向槽：正 = 左变道、负 = 右变道；双球同号 = 急转；异号或无球 = 直行
            SteerDirection = SteerDirectionNow();
            Lateral = Mathf.Clamp(Lateral + SteerDirection * SteerSpeed * dt, -LaneSpan, LaneSpan);

            // 双色墙窗口过期复位
            for (int i = 0; i < Walls.Length; i++)
                if (Walls[i].WindowExpired(ActionTime))
                {
                    Wall wall = Walls[i];
                    Emit(ActionKind.Expired, ActionResult.Unlocked, wall.Owner, i, wall.Broken);
                    wall.Broken = 0;
                    wall.FirstHit = 0f;
                    wall.Owner = 0;
                }

            // 炮位开火（A 仓固定正电炮，B 仓固定负电炮）
            if (inputA.Fire) Fire(Balls[0], 0);
            if (inputB.Fire) Fire(Balls[1], 1);

            bool dashing = DashTimer > 0f;
            Travel += (dashing ? DashSpeed : ShipSpeed) * dt;
            float prevNose = previousTravel + ShipNose, nose = Travel + ShipNose;

            // 过闸：偏差 > 0.45 擦闸；0.20–0.45 贴边擦过 +2 电量（按船头触碰判定，船身不穿闸）
            foreach (Gate gate in Gates)
            {
                if (prevNose >= gate.Travel || nose < gate.Travel) continue;
                float diff = Mathf.Abs(Lateral - gate.Lane);
                if (diff > GateTolerance + .000001f)
                {
                    Fail(FaultKind.Gate, $"擦到航道闸 · 须在{LaneName(gate.Lane)}道");
                    return;
                }
                if (diff >= NearMissEdge - .000001f)
                {
                    Energy = Mathf.Min(MaxEnergy, Energy + NearMissReward);
                    NearMisses++;
                    NearMissPulse = .5f;
                }
            }

            // 撞墙 / 终点门
            for (int i = 0; i < Walls.Length; i++)
            {
                Wall wall = Walls[i];
                if (prevNose >= wall.Travel || nose < wall.Travel) continue;
                if (!wall.Open)
                {
                    Fail(FaultKind.Wall, $"撞上{WallName(wall)} · 用对应船仓开炮");
                    return;
                }
                Emit(ActionKind.Passed, ActionResult.Unlocked, wall.Owner, i, wall.Broken);
            }

            // 裂纹障碍：冲刺中撞碎，否则撞上失败
            foreach (Crack crack in Cracks)
            {
                if (!crack.Alive || prevNose >= crack.Travel || nose < crack.Travel) continue;
                if (!InRange(crack, Lateral)) continue;
                if (dashing)
                {
                    crack.Alive = false;
                    CracksSmashed++;
                }
                else
                {
                    Fail(FaultKind.Crack, "撞上裂纹障碍 · 用冲刺撞碎或变道绕开");
                    return;
                }
            }

            // 电池：经过即拾取
            foreach (Battery battery in Batteries)
            {
                if (battery.Taken || previousTravel >= battery.Travel || Travel < battery.Travel) continue;
                battery.Taken = true;
                LastBatteryGain = Mathf.Min(BatteryBonus, MaxEnergy - Energy);
                Energy += LastBatteryGain;
                BatteryPulse = .7f;
            }

            // 急转判定：两球同号坐进转向槽（船头触到无路判定线）
            if (!SharpTurned && prevNose < SharpTravel && nose >= SharpTravel)
            {
                if (!SharpSteer)
                {
                    Fail(FaultKind.Sharp, "前方无路 · 两球同号进入转向槽急转");
                    return;
                }
                SharpTurned = true;
                SharpTurnedAt = Elapsed;
                SharpSide = Balls[0].Charge > 0 ? -1 : 1;
            }

            // 检查点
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

            if (Travel >= FinishTravel) Finished = true;
        }

        internal static string LaneName(float lane) =>
            lane < -.5f ? "左" : lane > .5f ? "右" : "中";

        internal static string WallName(Wall wall)
        {
            if (wall.Kind == WallKind.FinalGate) return "终点双色门";
            return wall.Parts == 1 ? "正电墙" : wall.Parts == 2 ? "负电墙" : "双色墙";
        }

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
                // 脱槽：按住任意方向 SlotReleaseTime 即可离开（不限定“向外”方向）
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
                else ball.Release = Mathf.Max(0f, ball.Release - dt * 2.5f); // 松手回落而不是瞬间清零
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
                // 只有松开方向键（稳定停驻）时才开始累计坐稳时间，路过不触发；滑走时进度回落。
                if (halted) ball.Dwell += dt;
                else ball.Dwell = Mathf.Max(0f, ball.Dwell - dt * 2.5f);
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

        private void TryDash(int requested)
        {
            int available = requested & ((Balls[0].Snapped ? 0 : 1) | (Balls[1].Snapped ? 0 : 2));
            ActionResult result = available == 0 ? ActionResult.NotSeated :
                DashLeft > 0f || DashTimer > 0f ? ActionResult.Cooling :
                Energy < DashCost ? ActionResult.LowPower : ActionResult.Unlocked;
            if (result != ActionResult.Unlocked)
            {
                DashDenyPulse = .3f;
                DashDeniedCount++;
                Emit(ActionKind.Dash, result, requested);
                return;
            }
            float before = Energy;
            Energy -= DashCost;
            DashTimer = DashTime;
            DashLeft = DashCooldown;
            DashesUsed++;
            Emit(ActionKind.Dash, ActionResult.Unlocked, available, before: before);
        }

        // Targeting stays polarity-filtered. A nearer opposite-color wall does not block this cannon.
        internal int CannonTarget(int cabin)
        {
            int bit = 1 << cabin, target = -1;
            float nearest = float.MaxValue;
            for (int i = 0; i < Walls.Length; i++)
            {
                Wall wall = Walls[i];
                if (wall.Open || (wall.Parts & bit) == 0) continue;
                float distance = wall.Travel - Travel;
                if (distance < -1f || distance > CannonRange) continue;
                if (distance < nearest) { nearest = distance; target = i; }
            }
            return target;
        }

        private void Fire(Ball ball, int cabin)
        {
            int bit = 1 << cabin;
            ActionResult result = ball.Slot != SlotCannon ? ActionResult.NotSeated :
                ball.Cooldown > 0f ? ActionResult.Cooling :
                Energy < ShotCost ? ActionResult.LowPower : ActionResult.Unlocked;
            if (result != ActionResult.Unlocked)
            {
                Emit(ActionKind.Shot, result, bit);
                return;
            }
            float before = Energy;
            int index = CannonTarget(cabin);
            Energy -= ShotCost;
            ball.Cooldown = CannonCooldown;
            ShotsFired++;
            LastFiredMask |= bit;
            if (index < 0)
            {
                Emit(ActionKind.Shot, ActionResult.Miss, bit, before: before);
                return;
            }
            Wall wall = Walls[index];
            if ((wall.Broken & bit) != 0)
            {
                Emit(ActionKind.Shot, ActionResult.Duplicate, bit, index, wall.Broken, before);
                return;
            }
            if (wall.Broken == 0) wall.FirstHit = ActionTime;
            wall.Broken |= bit;
            wall.Owner |= bit;
            wall.Open = wall.Broken == wall.Parts;
            Emit(ActionKind.Shot, ActionResult.Hit, bit, index, wall.Broken, before);
            if (wall.Open) Emit(ActionKind.Opened, ActionResult.Unlocked, wall.Owner, index, wall.Broken);
        }

        private void Fail(FaultKind kind, string message)
        {
            Fault = message;
            FaultType = kind;
            ResetTimer = AutoResetDelay;
            Faults++;
            Charging = false;
            ChargeMismatch = false;
            SteerDirection = 0;
            DashTimer = 0f;
        }
    }
}
