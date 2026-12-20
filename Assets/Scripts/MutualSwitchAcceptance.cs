using UnityEngine;
using static PolarityFacility.MutualSwitchCourse;

namespace PolarityFacility
{
    public sealed partial class MutualSwitchRun
    {
        private static void VerifyAlternatingTiming(Trial t)
        {
            FirstCrossing(t);
            FinishExchange(t);
            t.Walk(0, 5.72f);
            t.Wait(.32f);
            Check(!t.Board.FieldPowered && !t.Board.DynamicLaserLive && t.Board.Balls[0].FixedFloor,
                "late supply leaves the launch waiting line safe");
            t.Walk(1, 4);
            t.Step(new Command(0, flip: true));
            Check(t.Board.Balls[0].Charge < 0, "field must leave the player's chosen polarity intact");
            t.Wait(.62f, new Command(0, hold: true));
            t.Wait(1.2f, new Command(1));
            Check(t.Board.Failure == Fault.PowerLoss, "negative charge cannot be carried over the first gap");
            t.Mark("wrong-charge");
            t.Wait(RetryTime + .06f);
            t.Walk(1, 4);
            t.Walk(0, 5.72f);
            t.Wait(.62f, new Command(0, hold: true));
            t.Wait(.61f, new Command(1));
            t.Wait(.45f, default, new Command(-1));
            Check(!t.Board.FieldPowered, "off-axis operator can withdraw the field");
            for (int step = 0; step < 110 && t.Board.Failure == Fault.None; step++) t.Step();
            Check(t.Board.Failure == Fault.PowerLoss, "withdrawal during field crossing falls and can be retried");
            t.Mark("field-loss");

            t.Wait(RetryTime + .06f);
            t.Walk(1, 4);
            t.Walk(0, 5.72f);
            t.Leap(0, .61f, 14.85f);
            t.Walk(1, 2.4f);
            t.Walk(0, 17.6f);
            // A waits in the dark beam plane while B runs through the switch.
            Command right = new Command(1);
            t.Wait(.38f, default, right);
            Check(t.Board.LaserTime > 0 && !t.Board.DynamicLaserLive && t.Board.Failure == Fault.None,
                "beam warning is visible and harmless");
            t.Mark("warning");
            t.Wait(.36f, default, right);
            Check(t.Board.LaserTime == 0 && !t.Board.DynamicLaserLive && t.Board.Failure == Fault.None,
                "early release cancels the warming laser without a damage frame");
            t.Wait(.72f, default, new Command(-1));
            t.Wait(.55f);
            Check(t.Board.Failure == Fault.Laser && t.Board.Checkpoint == 1,
                "early re-energizing after the warning hits the correct sphere and restores the prior station");
            t.Mark("live-laser");
            Debug.Log("PASS T3-03: late supply, wrong charge, pulled supply, harmless warning, canceled warning and live early return");
        }

        private static void VerifyInterlock()
        {
            foreach (int first in new[] { -1, 0, 1 })
            {
                var t = new Trial();
                ReachInterlock(t);
                if (first >= 0)
                {
                    PlaceOnPad(t.Board, first);
                    t.Wait(5.02f);
                    Check(!t.Board.Committed, "5 s of one-pad occupancy must not commit");
                    t.Board.Balls[first].X -= 2f;
                    PlaceOnPad(t.Board, 1 - first);
                    t.Wait(.18f);
                    Check(!t.Board.Committed, "outgoing and incoming non-overlapping pads must not commit");
                    PlaceOnPad(t.Board, first);
                }
                else
                {
                    PlaceOnPad(t.Board, 0);
                    PlaceOnPad(t.Board, 1);
                }
                int commits = 0;
                for (int i = 0; i < 16; i++)
                {
                    t.Step();
                    for (int j = 0; j < t.Board.SignalCount; j++)
                        if (t.Board.Signals[j].Kind == SignalKind.RoomCompleted) commits++;
                }
                int serial = t.Board.ResetSerial;
                t.Board.Retry();
                Check(t.Board.Committed && commits == 1 && t.Board.ResetSerial == serial, "exactly one committed set of door cues and no R interruption");
                t.Board.Skip();
                Check(t.Board.Current == Stage.Receiver && !t.Board.Committed, "skip lands on the next room's starting area");
                PlaceOnPad(t.Board, 0);
                PlaceOnPad(t.Board, 1);
                t.Wait(.21f);
                t.Board.Skip();
                Check(t.Board.Finished, "skip reaches the receiver result after both committed");
            }
            Debug.Log("PASS T3-04/07: A first, B first, same step, 5 s wait, non-overlap, one commit, retry blocked and both skips");
        }

        private static void PlaceOnPad(MutualSwitchCourse board, int lane)
        {
            Position pad = board.Layout.Pads[lane];
            Ball ball = board.Balls[lane];
            ball.X = pad.X;
            ball.Y = pad.Y;
            ball.Vx = ball.Vy = ball.Held = ball.Pulse = 0;
            ball.Grounded = ball.FixedFloor = true;
        }

        private static void VerifyAllCheckpoints()
        {
            var t = new Trial();
            VerifyRestoreCycles(t, Stage.Exchange, 0);
            FirstCrossing(t);
            VerifyRestoreCycles(t, Stage.Exchange, 1);
            FinishRestoredExchange(t);
            VerifyRestoreCycles(t, Stage.Alternating, 0);
            t.Walk(1, 4);
            t.Walk(0, 5.72f);
            t.Leap(0, .61f, 14.85f);
            VerifyRestoreCycles(t, Stage.Alternating, 1);
            t.Walk(0, 19.6f);
            VerifyRestoreCycles(t, Stage.Alternating, 2);
            t.Walk(1, 4);
            t.Wait(1);
            t.Walk(0, 28.7f);
            VerifyRestoreCycles(t, Stage.Alternating, 3);
            t.Walk(0, 28.7f);
            t.Walk(1, 29.65f);
            t.Walk(0, 29.65f);
            t.Wait(.98f);
            VerifyRestoreCycles(t, Stage.Interlock, 0);
            PlaceOnPad(t.Board, 0);
            PlaceOnPad(t.Board, 1);
            t.Wait(.20f);
            t.Board.Skip();
            VerifyRestoreCycles(t, Stage.Receiver, 0);
            Debug.Log("PASS T3-05: 8 safe snapshots, 10 two-sphere falls each, continuation through all rooms");
        }

        private static void VerifyRestoreCycles(Trial t, Stage stage, int checkpoint)
        {
            Check(t.Board.Current == stage && t.Board.Checkpoint == checkpoint, $"checkpoint setup {stage}/{checkpoint}");
            for (int attempt = 0; attempt < 10; attempt++)
            {
                int before = t.Board.Attempts;
                int sync = t.Board.Sync;
                int reset = t.Board.ResetSerial;
                for (int lane = 0; lane < 2; lane++)
                {
                    Ball ball = t.Board.Balls[lane];
                    ball.Y = Base(lane) - 1.75f;
                    ball.Grounded = ball.FixedFloor = false;
                }
                t.Step();
                Check(t.Board.Failure != Fault.None && t.Board.FailedLane == -1 && t.Board.Attempts == before + 1,
                    "two simultaneous falls produce only one retry");
                t.Wait(RetryTime + .05f);
                Check(t.Board.Failure == Fault.None && t.Board.Checkpoint == checkpoint &&
                    t.Board.ResetSerial == reset + 1 && t.Board.Sync == sync &&
                    t.Board.Travel[0] == 0 && t.Board.Travel[1] == 0, $"stable reset {stage}/{checkpoint}");
                foreach (Ball ball in t.Board.Balls)
                    Check(ball.FixedFloor && ball.Held == 0 && ball.Vx == 0, "respawn grounded without movement or carried charge");
            }
        }
    }
}
