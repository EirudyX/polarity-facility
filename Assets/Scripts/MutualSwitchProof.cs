using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using static PolarityFacility.MutualSwitchCourse;

namespace PolarityFacility
{
    public sealed partial class MutualSwitchRun
    {
        private const float Tick = .02f;

        private sealed class Trial
        {
            internal readonly MutualSwitchCourse Board = new MutualSwitchCourse();
            private readonly Action<Command, Command> step;
            private readonly Action<string> mark;
            internal Trial(Action<Command, Command> step = null, Action<string> mark = null)
            {
                this.step = step;
                this.mark = mark;
            }

            internal void Step(Command a = default, Command b = default)
            {
                Board.Step(Tick, a, b);
                step?.Invoke(a, b);
            }

            internal void Wait(float seconds, Command a = default, Command b = default)
            {
                for (int i = 0; i < Mathf.CeilToInt(seconds / Tick); i++) Step(a, b);
            }

            internal void Walk(int lane, float x, bool charge = false)
            {
                for (int i = 0; i < 420; i++)
                {
                    Ball ball = Board.Balls[lane];
                    float dx = x - ball.X;
                    if (Board.Committed || (Mathf.Abs(dx) < .12f && Mathf.Abs(ball.Vx) < .45f && ball.Grounded)) return;
                    Check(Board.Failure == Fault.None, $"lane {lane} toward {x}: {Board.Failure} at {ball.X:F2},{ball.Y:F2}");
                    float drive = Mathf.Clamp((dx - ball.Vx * .10f) * 2f, -1, 1);
                    Command command = new Command(drive, hold: charge);
                    Step(lane == 0 ? command : default, lane == 1 ? command : default);
                }
                throw new InvalidOperationException($"Could not reach {x} in {Board.Current}; lane {lane} at {Board.Balls[lane].X:F2},{Board.Balls[lane].Y:F2}");
            }

            internal void Leap(int lane, float charge, float x)
            {
                Command hold = new Command(0, hold: true);
                Wait(charge, lane == 0 ? hold : default, lane == 1 ? hold : default);
                Walk(lane, x);
            }

            internal void Mark(string name) => mark?.Invoke(name);
        }

        public static void VerifyMutualSwitch()
        {
            VerifyG0();
            VerifyAlternatingTiming(new Trial());
            VerifyInterlock();
            VerifyAllCheckpoints();
            var t = new Trial();
            FullRoute(t);
            Check(t.Board.Finished && t.Board.Sync == 3 && t.Board.Attempts == 0, "whole route and every sync event");
            Debug.Log("PASS T3-01/T3-03/T3-04/T3-07: full input route, reversed roles, three sync events and restored receiver");
            var unhurried = new Trial();
            FullRoute(unhurried, true);
            Check(unhurried.Board.Finished && unhurried.Board.Sync == 0, "all rooms and ending with zero sync");
            Debug.Log("PASS T3-07: unhurried input route finishes with zero sync");

        }

        private static void VerifyG0()
        {
            float closest = Upper - FallBelowLane - IntroStep - MaxLiftSpeed * MaxLiftSpeed / (2f * Gravity);
            Check(closest > CollapseCourse.PairRange, "opposite routes stay out of the shared magnetic force range, even at the fall cut and full jump");
            var idle = new Trial();
            idle.Wait(5);
            Check(idle.Board.Travel[0] == 0 && idle.Board.Travel[1] == 0 && idle.Board.Checkpoint == 0, "idle players leave both circuits off");
            foreach (float travel in new[] { .10f, .50f, .90f, 1f })
            {
                var interrupted = new Trial();
                interrupted.Walk(0, 4);
                while (!interrupted.Board.Switches[0].Powered) interrupted.Step();
                interrupted.Board.Balls[0].X = 4 + PadHalfWidth - .005f;
                interrupted.Board.Balls[0].Vx = 1;
                while (interrupted.Board.Travel[1] < travel)
                {
                    interrupted.Board.Balls[0].Vx = 0;
                    interrupted.Step();
                }
                interrupted.Board.Balls[0].Vx = 1;
                float before = interrupted.Board.Travel[1];
                interrupted.Step(new Command(1));
                Check(!interrupted.Board.Switches[0].Powered && interrupted.Board.Travel[1] < before &&
                    interrupted.Board.Travel[0] == 0, $"immediate withdrawal at {travel:P0}");
                for (int i = 0; i < 3; i++)
                {
                    interrupted.Walk(0, 6);
                    Check(!interrupted.Board.Switches[0].Powered && interrupted.Board.Travel[0] == 0, "released switch and no self-power");
                    interrupted.Walk(0, 4);
                }
            }

            var restored = new Trial();
            WithdrawAndRecover(restored);
            FinishRestoredExchange(restored);
            var success = new Trial();
            FirstCrossing(success);
            FinishExchange(success);
            Debug.Log("PASS T3-01/02/05: idle, timed releases, opposite-only, unbroken handoff, withdrawal, safe checkpoint and resumed handoff");

            foreach (int lane in new[] { 0, 1 })
            {
                var noBridge = new Trial();
                noBridge.Walk(lane, 6.6f);
                Command hold = new Command(0, hold: true);
                Command drive = new Command(1);
                noBridge.Wait(.76f, lane == 0 ? hold : default, lane == 1 ? hold : default);
                noBridge.Wait(.12f, lane == 0 ? new Command(1, hold: true) : default,
                    lane == 1 ? new Command(1, hold: true) : default);
                noBridge.Wait(1.24f, lane == 0 ? drive : default, lane == 1 ? drive : default);
                Check(noBridge.Board.Failure == Fault.Fall, "nearly full running jump cannot clear either disabled bridge");
            }
            Debug.Log("PASS T3-06: charged jump cannot bypass bridge");
        }

        private static void WithdrawAndRecover(Trial loss)
        {
            FirstCrossing(loss);
            loss.Wait(.95f);
            loss.Walk(0, 11);
            loss.Step(default, new Command(1));
            // Drive B fully off its pad while A remains over the open gap.
            loss.Wait(.46f, default, new Command(1));
            Check(!loss.Board.Switches[1].Powered && !loss.Board.Balls[0].FixedFloor, "switch releases before recovery");
            loss.Mark("retract");
            for (int i = 0; i < 70 && loss.Board.Failure == Fault.None; i++) loss.Step();
            Check(loss.Board.Failure == Fault.WithdrawnBridge, "withdrawn bridge removes support");
            loss.Mark("fall");
            loss.Wait(RetryTime);
            Check(loss.Board.Checkpoint == 1 && loss.Board.Balls[0].X < 4 &&
                loss.Board.Balls[1].X > 23 && loss.Board.Travel[0] == 0 && loss.Board.Travel[1] == 0, "safe two-sphere checkpoint");
            loss.Mark("recovered");
        }

        private static void FinishRestoredExchange(Trial t)
        {
            t.Walk(1, 25.8f);
            FinishExchange(t);
        }

        private static void FinishExchange(Trial t)
        {
            t.Wait(1);
            Check(t.Board.Travel[0] == 1, "B powers A's bridge");
            t.Mark("return-bridge");
            t.Walk(0, 29.65f);
            Check(t.Board.Balls[0].FixedFloor && t.Board.Balls[0].X >= 29.2f, "A is safely ashore before B releases");
            t.Walk(1, 29.65f);
            t.Wait(.98f);
            Check(t.Board.Current == Stage.Alternating, "first exchange completed by both players");
        }

        private static void FirstCrossing(Trial t)
        {
            t.Walk(0, 4);
            t.Wait(1);
            Check(t.Board.Travel[1] == 1 && t.Board.Travel[0] == 0, "A only powers B's bridge");
            t.Mark("first-bridge");
            t.Walk(1, 19.9f);
            t.Leap(1, .78f, 25.8f);
            Check(t.Board.Checkpoint == 1, "first safe checkpoint reached");
        }

        private static void FullRoute(Trial t, bool unhurried = false)
        {
            ReachInterlock(t, unhurried);

            t.Walk(0, 10.8f);
            t.Leap(0, .76f, 25);
            t.Wait(5);
            Check(!t.Board.Committed, "individual interlock cannot commit");
            t.Walk(0, 23.4f);
            t.Walk(1, 13.3f);
            t.Leap(1, .76f, 25);
            Check(!t.Board.Committed, "non-overlapping occupancy cannot commit");
            t.Mark("interlock-one");
            t.Walk(0, 25);
            t.Wait(.42f);
            Check(t.Board.Committed, "overlapping occupancy commits");
            t.Mark("interlock");
            t.Wait(1.6f);
            Check(t.Board.Current == Stage.Receiver, "door transition");

            t.Walk(1, 21);
            Check(!t.Board.Committed, "one seat cannot restore power");
            t.Mark("receiver-one");
            t.Walk(0, 21);
            t.Wait(.29f);
            t.Mark("receiver-near");
            t.Wait(1.17f);
            t.Mark("receiver-shaft");
            t.Wait(3f);
            Check(t.Board.Finished, "receiver sequence completed");
            t.Mark("receiver");
        }

        private static void ReachInterlock(Trial t, bool unhurried = false)
        {
            FirstCrossing(t);
            FinishExchange(t);
            Check(t.Board.Current == Stage.Alternating, "reached alternating room");

            t.Walk(1, 4);
            t.Walk(0, 5.72f);
            Check(t.Board.FieldPowered && t.Board.DynamicLaserLive, "field and laser share supply");
            t.Mark("field");
            if (unhurried) t.Wait(5);
            t.Leap(0, .61f, 14.85f);
            Check(t.Board.Checkpoint == 1, "field checkpoint");
            t.Mark("field-safe");
            t.Walk(1, 2.4f);
            Check(!t.Board.FieldPowered && !t.Board.DynamicLaserLive, "laser goes dark with supply");
            t.Mark("laser-off");
            if (unhurried) t.Wait(3);
            t.Walk(0, 19.6f);
            Check(t.Board.Checkpoint == 2, "laser checkpoint");
            t.Walk(1, 4);
            t.Wait(1);
            if (unhurried) t.Wait(5);
            t.Walk(0, 28.7f);
            Check(t.Board.Checkpoint == 3, "third work station checkpoint");
            t.Wait(1);
            t.Mark("alternating");
            t.Walk(1, 29.65f);
            t.Walk(0, 29.65f);
            t.Wait(1);
            Check(t.Board.Current == Stage.Interlock, "reached interlock");
        }

        private static void Check(bool condition, string message)
        {
            if (!condition) throw new InvalidOperationException("Mutual Switch: " + message);
        }

        private IEnumerator PlayProof(string prefix)
        {
            proving = true;
            try
            {
                VerifyMutualSwitch();
            }
            catch (Exception error)
            {
                Debug.LogException(error);
                Application.Quit(1);
                yield break;
            }

            string[] args = Environment.GetCommandLineArgs();
            bool zero = Array.IndexOf(args, "-mutualZero") >= 0;
            yield return ReplayRoute(prefix, zero ? "zero-sync" : "whole-route", t => FullRoute(t, zero));
            Check(course.Finished && (zero ? course.Sync == 0 : course.Sync == 3), "Windows player input playback completed");
            if (Array.IndexOf(args, "-mutualTiming") >= 0)
                yield return ReplayRoute(prefix, "g1-timing", VerifyAlternatingTiming);
            if (Array.IndexOf(args, "-mutualMetrics") >= 0)
                yield return ProfileMutual();
            Debug.Log("PASS Mutual Switch Windows player input playback");
            if (LevelNavigation.ChapterProof >= 0)
            {
                MenuProofReturned = true;
                ReturnToMenu();
                yield break;
            }
            Application.Quit(0);
        }
    }
}
