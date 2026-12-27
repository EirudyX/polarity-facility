using UnityEngine;

namespace PolarityFacility
{
    internal sealed partial class CollapseCourse
    {
        internal enum Life { Alive, Down, Ready, Protected }
        internal enum Cause { None, Beam, Ram, Fall, Discharge, ReceiverMiss }
        internal const int RequiredTaps = 6;
        internal float WipeLeft { get; private set; }
        internal int WipeSequence { get; private set; }
        internal int BypassMask { get; private set; }
        internal bool BypassOpen => BypassMask == 3;

        private readonly struct Hit
        {
            internal readonly Cause Cause;
            internal readonly int Id;
            internal readonly float Fraction;
            internal Hit(Cause cause, int id, float fraction) { Cause = cause; Id = id; Fraction = fraction; }
        }

        private static bool Intersect(Vector2 from, Vector2 to, float left, float right, float bottom, float top,
            out float entry)
        {
            entry = 0;
            float exit = 1;
            return Clip(from.x, to.x - from.x, left, right, ref entry, ref exit) &&
                Clip(from.y, to.y - from.y, bottom, top, ref entry, ref exit);
        }

        private static bool Clip(float p, float delta, float min, float max, ref float enter, ref float exit)
        {
            if (Mathf.Abs(delta) < .00001f) return p > min && p < max;
            float a = (min - p) / delta, b = (max - p) / delta;
            enter = Mathf.Max(enter, Mathf.Min(a, b));
            exit = Mathf.Min(exit, Mathf.Max(a, b));
            return enter < exit;
        }

        private static void Candidate(ref Hit best, Vector2 from, Vector2 to, float x, float y, float halfWidth,
            float halfHeight, Cause cause, int id)
        {
            if (!Intersect(from, to, x - halfWidth, x + halfWidth, y - halfHeight, y + halfHeight, out float t)) return;
            if (best.Cause == Cause.None || t < best.Fraction) best = new Hit(cause, id, t);
        }

        private Hit FindHazard(Ball ball, Vector2 from, bool ignoreProtection = false, float dt = 0)
        {
            Hit best = default;
            if (!ball.InPlay) return best;
            Vector2 to = ball.Position;
            if (ball.Protection <= 0 || ignoreProtection)
            {
                if(ball.ChargedGuard) best=new Hit(Cause.Discharge,93,0);
                if(ball.Charge>0) Candidate(ref best,from,to,PhaseGate,1, .50f,10,Cause.Discharge,94);
                if(ball.Charge<0) Candidate(ref best,from,to,718.5f,1, .50f,10,Cause.Discharge,95);
                Candidate(ref best, from, to, Laser, LaserHeight, Radius + LaserHalfWidth, Radius + LaserHalfHeight, Cause.Beam, 0);
                SweepHead(ref best,from,to,PistonX,false,0,1,dt);
                for (int i = 0; i < ExtraBeams.Length; i++)
                {
                    BeamGate gate = ExtraBeams[i];
                    if (BypassOpen && gate.X == BypassBeam) continue;
                    if(gate.Height==1.07f){
                        Candidate(ref best,from,to,gate.X,3.02f,Radius+LaserHalfWidth,2+Radius,Cause.Beam,i+2);
                        continue;
                    }
                    Candidate(ref best, from, to, gate.X, gate.Height, Radius + LaserHalfWidth, Radius + LaserHalfHeight,
                        gate.Arc ? Cause.Discharge : Cause.Beam, i + 2);
                }
                for (int i = 0; i < ExtraRams.Length; i++)
                {
                    RamGate ram = ExtraRams[i];
                    SweepHead(ref best,from,to,ram.X,ram.Upper,ram.Phase,i+64,dt);
                }
            }
            if (best.Cause == Cause.None && (to.y < -5 || to.y > 8 || to.x < Front))
                best = new Hit(Cause.Fall, -1, 1);
            if (best.Cause == Cause.None && RelayUsed && !RelayOpen && ball == Balls[RelayLeader] &&
                to.x > Receiver + ReceiverWidth * .5f + .8f)
                best = new Hit(Cause.ReceiverMiss, -1, 1);
            return best;
        }

        private void FinishLifeStep(Ball a, Ball b, Vector2 beforeA, Vector2 beforeB, Input inputA, Input inputB, float dt)
        {
            Hit hitA = FindHazard(a, beforeA,dt:dt), hitB = FindHazard(b, beforeB,dt:dt);
            ApplyDeath(a, hitA, beforeA);
            ApplyDeath(b, hitB, beforeB);
            a.ChargedGuard=b.ChargedGuard=false;
            Collect(a,beforeA); Collect(b,beforeB);
            if (!a.InPlay && !b.InPlay)
            {
                Fault = "双球断线 · 重组检查点";
                WipeLeft = 1.2f;
                return;
            }

            if (!RelayOpen && RelayUsed && !Balls[RelayLeader].InPlay)
            {
                RelayUsed = false;
                RelayLeader = -1;
                Ball survivor = a.InPlay ? a : b;
                survivor.Waiting = false;
                survivor.Returning = true;
            }
            if (RelayUsed && !RelayOpen)
            {
                Ball leader = Balls[RelayLeader];
                RelayOpen = leader.InPlay && leader.RailIndex == FarRail &&
                    Mathf.Abs(leader.Position.x - Receiver) <= ReceiverWidth * .5f;
            }
            if (a.InPlay) UpdateSurvivor(a, beforeA, 0, dt);
            if (b.InPlay) UpdateSurvivor(b, beforeB, 1, dt);
            float last = a.InPlay && b.InPlay ? Mathf.Min(a.Position.x, b.Position.x) : a.InPlay ? a.Position.x : b.Position.x;
            UpdateProgress(last, a, b);

            if (!a.InPlay) Recover(a, b, inputA.Revive, dt);
            if (!b.InPlay) Recover(b, a, inputB.Revive, dt);
        }

        private void ApplyDeath(Ball ball, Hit hit, Vector2 before)
        {
            if (hit.Cause == Cause.None) return;
            if(ball.Shield && hit.Cause!=Cause.Fall && hit.Cause!=Cause.ReceiverMiss){
                ball.Shield=false;ball.Protection=.75f;ball.LifeState=Life.Protected;return;
            }
            bool saved=ball.Shield || ball.Protection>0;
            ball.Shield=false;
            if(!saved && Crown==0){ball.Score=ball.Score*9/10; ball.Cells=Mathf.Max(0,ball.Cells-3);ball.Chain=0;}
            bool protectedFall = saved || ball.LifeState == Life.Protected && hit.Cause == Cause.Fall;
            ball.LifeState = protectedFall ? Life.Ready : Life.Down;
            ball.LastCause = hit.Cause;
            ball.HazardId = hit.Id;
            ball.RescueRail=-1;ball.ExitVelocity=ball.Velocity;
            ball.UpperExit=hit.Cause==Cause.Fall && ball.Position.y>8;
            ball.HitPoint = Vector2.Lerp(before, ball.Position, hit.Fraction);
            ball.DeathSequence++;
            ball.DownAge = ball.ReadyAge = 0;
            ball.ReviveTaps = protectedFall ? RequiredTaps : 0;
            ball.Velocity = Vector2.zero;
            ball.RailIndex = -1;
            ball.Held = ball.Pulse = ball.Impulse = ball.Boost = ball.Landing = 0;
            ball.Protection = ball.ReformDelay = 0;
            ball.Charging = ball.Locked = ball.Waiting = ball.Returning = false;
            ball.EarlyFlipRail = -1;
        }

        private void UpdateSurvivor(Ball ball, Vector2 before, int player, float dt)
        {
            if (RelayOpen && ball.RailIndex == FarRail) ball.CrossedRelay = true;
            if (ball.Protection > 0)
            {
                ball.ReformDelay = Mathf.Max(0, ball.ReformDelay - dt);
                ball.Protection = Mathf.Max(0, ball.Protection - dt);
                if (ball.Protection == 0)
                {
                    if (FindHazard(ball, ball.Position, ignoreProtection: true).Cause != Cause.None)
                        ball.Protection = dt;
                    else ball.LifeState = Life.Alive;
                }
                return;
            }
            if (before.x < BypassContact && ball.Position.x >= BypassContact && ball.RailIndex >= 0)
                BypassMask |= 1 << player;
            
            CountPass(ball, before, Laser, LaserHeight, Radius + LaserHalfWidth, Radius + LaserHalfHeight, 0, true);
            CountPass(ball, before, PistonX, .39f, PistonHalfWidth + Radius, .39f + Radius, 1, PistonBlocks);
            for (int i = 0; i < ExtraBeams.Length; i++)
            {
                BeamGate beam = ExtraBeams[i];
                if (BypassOpen && beam.X == BypassBeam) continue;
                CountPass(ball, before, beam.X, beam.Height, Radius + LaserHalfWidth, Radius + LaserHalfHeight, i + 2, true);
            }
            for (int i = 0; i < ExtraRams.Length; i++)
            {
                RamGate ram = ExtraRams[i];
                CountPass(ball, before, ram.X, ram.Upper ? Ceiling - .39f : .39f,
                    PistonHalfWidth + Radius, .39f + Radius, i + 64, PistonIsExtended(ram.Depth(Time)));
            }
        }

        private void CountPass(Ball ball, Vector2 before, float x, float y, float halfWidth,
            float halfHeight, int id, bool active)
        {
            if(ball.Passed[id] || before.x>=x+halfWidth || ball.Position.x<x-halfWidth)return;
            if(ball.Protection>0)ball.Clearance[id]=0;
            else if(active){
                float dx=ball.Position.x-before.x;
                float u=dx>0?Mathf.Clamp01((x-halfWidth-before.x)/dx):0;
                float v=dx>0?Mathf.Clamp01((x+halfWidth-before.x)/dx):1;
                float low=Mathf.Lerp(before.y,ball.Position.y,u)-y;
                float high=Mathf.Lerp(before.y,ball.Position.y,v)-y;
                float distance=low*high<=0?0:Mathf.Min(Mathf.Abs(low),Mathf.Abs(high));
                ball.Clearance[id]=Mathf.Min(ball.Clearance[id],distance-halfHeight);
            }
            if(ball.Position.x<x+halfWidth)return;
            ball.Passed[id] = true;
            ball.PassSequence++;
            float margin=ball.Clearance[id];
            ball.NearPass=ball.Protection<=0 && margin>0 && margin<=.16f;
            int bit=id>=64?id-32:id;
            if(ball.NearPass && Crown==0 && (ball.Bonus & (1UL<<bit))==0){
                ball.Bonus |= 1UL<<bit;ball.Score+=80;ball.Chain=Mathf.Min(5,ball.Chain+1);ball.ChainLeft=5;
            }
        }

        private void Recover(Ball dead, Ball live, int taps, float dt)
        {
            dead.DownAge += dt;
            if (dead.LifeState == Life.Down)
            {
                dead.ReviveTaps = Mathf.Min(RequiredTaps, dead.ReviveTaps + Mathf.Max(0, taps));
                if (dead.ReviveTaps == RequiredTaps) dead.LifeState = Life.Ready;
            }
            if(dead.LifeState!=Life.Ready)return;
            // Keep the first safe landing until the old sphere has fully dispersed.
            if(dead.RescueRail<0 && live.RailIndex>=0 && !live.Returning && !RelayUsed && !RelayOpen){
                for(float distance=2.4f;distance<=5.2f;distance+=.4f){
                    float candidate=live.Position.x-distance;
                    if(!SafeCandidate(live.RailIndex,candidate))continue;
                    dead.RescueRail=live.RailIndex;dead.RescueX=candidate;break;
                }
            }
            if(dead.DownAge<dead.FlightTime+.45f)return;
            if(dead.RescueRail>=0){
                int index=dead.RescueRail;
                dead.RescueRail=-1;
                if(!RelayUsed && !RelayOpen && !live.Returning && live.Position.x-dead.RescueX>=1.1f &&
                    SafeCandidate(index,dead.RescueX)){
                    Reform(dead,dead.RescueX,index,Mathf.Clamp(live.Velocity.x,0,5.2f));return;
                }
            }
            dead.ReadyAge += dt;
            // Regroup after the surviving partner has returned to the takeoff side.
            // Spawning while that partner is rolling backwards splits the pair again.
            if (live.Returning) return;

            bool sameSide = !RelayOpen || live.CrossedRelay == dead.CrossedRelay;
            if (live.RailIndex >= 0 && sameSide)
                for (float distance = live.RailIndex==6 ? 1.6f : 2.4f; distance <= 4.01f; distance += .8f)
                {
                    float x = live.Position.x - distance;
                    if (!SafeCandidate(live.RailIndex, x)) continue;
                    Reform(dead, x, live.RailIndex, Mathf.Clamp(live.Velocity.x, 0, 5.2f));
                    return;
                }

            if (dead.ReadyAge < .85f) return;
            if (RelayOpen && dead.CrossedRelay)
            {
                if (SafeCandidate(FarRail, Receiver + 5.5f)) Reform(dead, Receiver + 5.5f, FarRail, 3);
                return;
            }
            float lastSafe = RelayOpen && !dead.CrossedRelay && live.CrossedRelay
                ? GapStart - 24 : live.Position.x - 2.4f;
            if ((!RelayUsed || RelayOpen) && lastSafe > GapStart - 42 && lastSafe < GapStart - 9 &&
                SafeCandidate(RelayDeck, Mathf.Min(lastSafe, GapStart - 17f)))
            {
                Reform(dead, Mathf.Min(lastSafe, GapStart - 17f), RelayDeck, 3);
                return;
            }
            if (lastSafe < GapStart - 9)
                for (float back = 0; back <= 22; back += 1.15f)
                {
                    float candidate = lastSafe - back;
                    for (int index = 0; index < Rails.Length; index++)
                    {
                        if (Rails[index].End <= 0 || !SafeCandidate(index, candidate)) continue;
                        Reform(dead, candidate, index, 3);
                        return;
                    }
                }
            for (int i = Wings.Length - 1; i >= 0; i--)
                if (Wings[i].Start + 2 <= lastSafe && SafeCandidate(Wings[i].Rail, Wings[i].Start + 2))
                {
                    Reform(dead, Wings[i].Start + 2, Wings[i].Rail, 3);
                    return;
                }
            for (int i = CheckpointPositions.Length - 1; i >= 0; i--)
                if (CheckpointPositions[i] <= lastSafe && SafeCandidate(CheckpointRails[i], CheckpointPositions[i]))
                {
                    Reform(dead, CheckpointPositions[i], CheckpointRails[i], 3);
                    return;
                }
        }

        private bool SafeCandidate(int index, float x)
        {
            Rail rail = Rails[index];
            if(x<Front+.6f || x<719.5f && x+5.4f>717.5f)return false;
            float end = x + 5.4f;
            if (x < rail.Start + .65f || end > rail.End - .6f) return false;
            if (x < Laser + 1 && end > Laser - 1 || x < PistonX + 1 && end > PistonX - 1 ||
                x < TurnFieldEnd && end > TurnFieldStart || x < PhaseGate + 1 && end > PhaseGate - 1) return false;
            foreach (var guard in Guards)
                if (index != 6 && guard.Rail == index && x < guard.To + Radius && end > guard.From - Radius) return false;
            foreach (var beam in ExtraBeams)
                if (beam.Upper == (rail.Normal < 0) && x < beam.X + 1 && end > beam.X - 1) return false;
            foreach (var ram in ExtraRams)
                if (ram.Upper == (rail.Normal < 0) && x < ram.X + 1.6f && end > ram.X - 1.6f) return false;
            foreach (var field in ExtraFields)
                if (x < field.End && end > field.Start) return false;
            return true;
        }

        private static void Reform(Ball ball, float x, int index, float speed)
        {
            Rail rail = Rails[index];
            ball.Position = new Vector2(x, rail.Contact);
            ball.Depth = ball.DepthVelocity = 0;
            ball.Velocity = new Vector2(speed, 0);
            ball.SurfaceNormal = Vector2.up * rail.Normal;
            ball.RailIndex = index;
            if (rail.Charge != 0) ball.Charge = -rail.Charge;
            ball.LifeState = Life.Protected;
            ball.Protection = 1;
            ball.ReformDelay = .32f;
            ball.ReformSequence++;
            ball.GuardSlow = 0;
            ball.Roll = Quaternion.identity;
        }
    }
}



