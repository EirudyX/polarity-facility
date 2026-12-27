using System;
using System.Collections.Generic;
using UnityEngine;

namespace PolarityFacility
{
    internal sealed partial class CollapseCourse
    {
        internal const float ExtensionStart = 118.5f;
        internal const float FinalApproach = 825.5f;
        internal const float PhaseGate = 308.5f, BypassContact = 418.5f, BypassBeam = 424.5f;
        internal const int FarRail = 8;
        internal static readonly Rail[] Rails;
        internal static readonly Wing[] Wings;
        internal static readonly BeamGate[] ExtraBeams;
        internal static readonly RamGate[] ExtraRams;
        internal static readonly InductionZone[] ExtraFields;
        internal static readonly JumpCue[] RouteJumps;
        internal static readonly ChargeCue[] RouteCharges;
        internal static readonly int RelayDeck;

        static CollapseCourse()
        {
            WingBuilder data = BuildExpansion(OpeningRails);
            Rails = data.Rails.ToArray();
            Wings = data.Wings.ToArray();
            ExtraBeams = data.Beams.ToArray();
            ExtraRams = data.Rams.ToArray();
            ExtraFields = data.Zones.ToArray();
            RouteJumps = data.Jumps.ToArray();
            RouteCharges = data.Charges.ToArray();
            RelayDeck = data.RelayDeck;
            Guards = data.Guards.ToArray();
        }

        private static bool InExtraField(float x)
        {
            foreach (InductionZone zone in ExtraFields)
                if (zone.Contains(x)) return true;
            return false;
        }

        internal enum WingKind { Switchback, Service, Induction, Relay }
        private enum Overhead { Laser, Ram, Arc }

        internal readonly struct Wing
        {
            internal readonly float Start, End;
            internal readonly string Chinese, English;
            internal readonly WingKind Kind;
            internal readonly int Rail;

            internal Wing(float start, float end, string chinese, string english, WingKind kind, int rail)
            {
                Start = start; End = end; Chinese = chinese; English = english; Kind = kind; Rail = rail;
            }
        }

        internal readonly struct JumpCue
        {
            internal readonly float Begin, Release, Height;
            internal JumpCue(float begin, float release, float height)
            {
                Begin = begin; Release = release; Height = height;
            }
        }

        internal readonly struct ChargeCue
        {
            internal readonly float Start, End;
            internal readonly int Target, Rail;
            internal ChargeCue(float start, float end, int target, int rail)
            {
                Start = start; End = end; Target = target; Rail = rail;
            }
        }

        internal readonly struct BeamGate
        {
            internal readonly float X, Height;
            internal readonly bool Upper, Arc;
            internal BeamGate(float x, float height, bool upper = false, bool arc = false)
            { X = x; Height = height; Upper = upper; Arc = arc; }
            internal bool Hits(Vector2 ball) =>
                Mathf.Abs(ball.x - X) < Radius + LaserHalfWidth &&
                Mathf.Abs(ball.y - Height) < Radius + LaserHalfHeight;
        }

        internal readonly struct RamGate
        {
            internal readonly float X, Phase;
            internal readonly bool Upper;
            internal RamGate(float x, float phase, bool upper = false) { X = x; Phase = phase; Upper = upper; }
            internal float Travel(float time) => Stroke(time,Phase);
            internal float Depth(float time) => Mathf.Lerp(2, -.22f, Travel(time));
            internal bool Hits(Vector2 ball, float time) =>
                Mathf.Abs(ball.x - X) < Radius + PistonHalfWidth &&
                (Upper ? Ceiling - ball.y : ball.y) < PistonHeight + Radius &&
                (Upper ? ball.y <= Ceiling + Radius : ball.y >= -Radius) &&
                PistonIsExtended(Depth(time));
        }

        internal readonly struct InductionZone
        {
            internal readonly float Start, End;
            internal InductionZone(float from, float to) { Start = from; End = to; }
            internal bool Contains(float x) => x >= Start && x < End;
        }

        private sealed class WingBuilder
        {
            internal readonly List<Rail> Rails;
            internal readonly List<Wing> Wings = new List<Wing>();
            internal readonly List<JumpCue> Jumps = new List<JumpCue>();
            internal readonly List<ChargeCue> Charges = new List<ChargeCue>();
            internal readonly List<BeamGate> Beams = new List<BeamGate>();
            internal readonly List<RamGate> Rams = new List<RamGate>();
            internal readonly List<InductionZone> Zones = new List<InductionZone>();
            internal readonly List<(int Rail, float From, float To)> Guards =
                new List<(int, float, float)>(OpeningGuards);
            internal float X = ExtensionStart;

            internal WingBuilder(Rail[] beginning) => Rails = new List<Rail>(beginning);

            private int Add(float from, float to, int charge = 0, bool ceiling = false)
            {
                int index = Rails.Count;
                Rails.Add(new Rail(X + from, X + to, ceiling ? Ceiling : 0, charge, ceiling ? -1 : 1));
                return index;
            }

            private void Jump(float begin, float release, float height = 0) =>
                Jumps.Add(new JumpCue(X + begin, X + release, height));

            private void Flip(float from, float to, int target, int rail = -1) =>
                Charges.Add(new ChargeCue(X + from, X + to, target, rail));

            private void Finish(float length, string chinese, string english, WingKind kind, int rail)
            {
                Wings.Add(new Wing(X, X + length, chinese, english, kind, rail));
                X += length;
            }

            private void Beam(float at, float height)
            {
                float x=X+at;
                if(x==137.5f || x==549.5f){Beams.Add(new BeamGate(x,1.13f));return;}
                if(x==218.5f || x==735.5f){Beams.Add(new BeamGate(x,1.07f));return;}
                Beams.Add(new BeamGate(x, height));
                Jump(at - 6.9f, at - 2.75f);
            }

            private void Ram(float at, float phase)
            {
                Rams.Add(new RamGate(X + at, phase));
                Jump(at - 6.7f, at - 2.65f);
            }

            internal void Switchback(float length, string chinese, string english, float lip, float upperEnd,
                float beamBefore, float beamAfter, float returnGap, Overhead obstacle)
            {
                int rail = Add(0, lip);
                float middle = (lip + upperEnd) * .5f;
                int upper = Add(lip - 1, obstacle == Overhead.Arc ? middle - 1 : upperEnd, 1, true);
                int landing = obstacle == Overhead.Arc ? Add(middle + 1, upperEnd, 1, true) : upper;
                if (obstacle == Overhead.Ram) Rams.Add(new RamGate(X + middle, 2.85f, true));
                else Beams.Add(new BeamGate(X + middle, Ceiling - (obstacle == Overhead.Arc ? .36f : .64f),
                    true, obstacle == Overhead.Arc));
                if (obstacle != Overhead.Ram) Guards.Add((upper, X + lip + 2, X + middle - 6.3f));
                Guards.Add((landing, X + middle + 7.4f, X + upperEnd - 3.5f));
                if (obstacle == Overhead.Ram) Jump(middle - 5.83f, middle - 2.83f, Ceiling);
                else Jump(middle - 5.25f, middle - 2.35f, Ceiling);
                Add(upperEnd - 3, returnGap);
                Add(returnGap + 4.0f, length + .03f);
                Flip(lip - 4.4f, lip - .4f, -1, rail);
                Flip(upperEnd - 2.7f, upperEnd - .35f, 1, landing);
                Beam(beamBefore, .68f);
                Jump(returnGap - 4.0f, returnGap - .55f);
                Beam(beamAfter, .86f);
                Finish(length, chinese, english, WingKind.Switchback, rail);
            }

            internal void Service(float length, string chinese, string english, (float Lip, float Span)[] gaps,
                (float X, float Height)[] beams, (float X, float Phase)[] rams, float phaseGate)
            {
                int rail = Rails.Count;
                float from = 0;
                foreach (var gap in gaps)
                {
                    Add(from, gap.Lip);
                    Jump(gap.Lip - 4.14f, gap.Lip - .52f);
                    from = gap.Lip + gap.Span;
                }
                Add(from, length + .03f);
                foreach (var beam in beams) Beam(beam.X, beam.Height);
                foreach (var ram in rams) Ram(ram.X, ram.Phase);
                Flip(phaseGate - 6, phaseGate - 1, -1, Rails.Count - 1);
                Finish(length, chinese, english, WingKind.Service, rail);
            }

            internal void Induction(float length, string chinese, string english, float lip, float exitGap, float beam, float phase)
            {
                int rail = Add(0, lip - 20);
                int launch = Add(lip - 20, lip, -1);
                int upper = Add(lip + 3, lip + 20, -1, true);
                Add(lip + 19, exitGap, 1);
                Add(exitGap + 4.0f, length + .03f);
                Zones.Add(new InductionZone(X + lip - .7f, X + lip + 12.3f));
                Flip(lip - 25, lip - 20.5f, 1, rail);
                Jump(lip - 2.0f, lip - .45f);
                Flip(lip + 17.5f, lip + 19.7f, -1, upper);
                Jump(exitGap - 4.0f, exitGap - .50f);
                if (phase < 0) Beam(beam, .8f);
                else Ram(beam, phase);
                Finish(length, chinese, english, WingKind.Induction, rail);
            }

            internal void Relay()
            {
                if (Mathf.Abs(X - FinalApproach) > .001f)
                    throw new InvalidOperationException("Relay runway is disconnected from the extended route.");
                int rail = Add(0, 13);
                int deck = Add(13, GapStart - X, 1);
                Flip(8, 12, -1, rail);
                Finish(Exit + 6 - X, "主线接力井", "Main relay shaft", WingKind.Relay, rail);
                RelayDeck = deck;
            }

            internal int RelayDeck { get; private set; }
        }

        private static WingBuilder BuildExpansion(Rail[] beginning)
        {
            var route = new WingBuilder(beginning);
            route.Switchback(112, "回流栈桥", "Return gantry", 32, 56, 19, 100, 78, Overhead.Laser);
            route.Service(85, "卸压隔舱", "Pressure bulkheads",
                new[] { (30f, 4.4f) }, new[] { (17f, .64f) }, new[] { (55f, 1.25f) }, 78);
            route.Induction(129, "辅线感应站", "Auxiliary induction", 39, 89, 109, -1);
            route.Switchback(117, "配重吊廊", "Counterweight gallery", 35, 65, 20, 105, 85, Overhead.Ram);
            route.Induction(141, "磁极检定室", "Pole calibration", 53, 98, 123, 2.47f);
            route.Switchback(123, "变配电跨桥", "Distribution crossing", 44, 69, 33, 111, 91, Overhead.Arc);
            route.Relay();
            return route;
        }
    }
}
