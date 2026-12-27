using System;
using System.Collections;
using UnityEngine;
using static PolarityFacility.CollapseCourse;
using RunInput = PolarityFacility.CollapseCourse.Input;

namespace PolarityFacility
{
    public sealed partial class CollapseRun
    {
        private bool collapseStressPassed;

        private IEnumerator StressCollapse()
        {
            phase = Phase.Run;
            // Let the GPU/CPU timing ring discard the previous screenshot and encoder frames.
            for (int warmup = 0; warmup < 16; warmup++) yield return null;
            var trace = new FacilityFrameProbe();
            int maxLoaded = 0;
            for (int i = 0; i < 20; i++)
            {
                course.StartRun();
                ResetAttemptPresentation();
                Ball a = course.Balls[0], b = course.Balls[1];
                var wing = Wings[i % (Wings.Length - 1)];
                a.Position = new Vector2(wing.Start + 10.5f, Rails[wing.Rail].Contact);
                a.RailIndex = wing.Rail;
                if (Rails[wing.Rail].Charge != 0) a.Charge = -Rails[wing.Rail].Charge;
                b.Position = new Vector2(a.Position.x - 1f, -5.6f);
                b.RailIndex = -1;
                course.Step(.02f, false, default, default);
                if (b.InPlay || course.Fault != null)
                {
                    Debug.LogError($"FAIL collapse V02: stress fall {i + 1}");
                    yield break;
                }
                snappedCameras = false;
                for (int step = 0; step < 145 && !b.InPlay && a.InPlay; step++)
                {
                    var revive = step < 42 && step % 7 == 0 ? new RunInput(0, false, false, revive: 1) : default;
                    course.Step(.02f, false, new RunInput(-1, false, false), revive);
                    if (step % 7 != 0) continue;
                    yield return null;
                    trace.Sample();
                    int loaded = 0;
                    foreach (var chunk in trackChunks) if (chunk != null) loaded++;
                    maxLoaded = Mathf.Max(maxLoaded, loaded);
                }
                if (!b.InPlay || b.LastCause != Cause.Fall || !a.InPlay ||
                    Vector2.Distance(a.Position, b.Position) < .84f)
                {
                    Debug.LogError($"FAIL collapse V02: stress revival {i + 1} near {wing.Start:F1}");
                    yield break;
                }
            }
            collapseStressPassed = true;
            trace.Log("Collapse windowed recovery and streaming");
            Debug.Log($"PASS collapse V02: 20 revivals across streamed rooms; {chunkBuildCount} builds, " +
                $"largest single build {chunkBuildPeak:F2} ms; peak {maxLoaded} loaded chunks in stress");
        }

        private static void VerifyUpperInputs(CollapseCourse test)
        {
            var targets = new[] { (162.5f, Cause.Beam), (494.5f, Cause.Ram), (759f, Cause.Discharge) };
            foreach (bool leadA in new[] { true, false })
            foreach (var target in targets)
            {
                test.StartRun(leadA);
                Ball leading = test.Balls[leadA ? 0 : 1];
                Ball partner = test.Balls[leadA ? 1 : 0];
                bool firstLaser = false, secondLaser = false;
                for (int step = 0; step < 10000 && leading.InPlay && partner.InPlay &&
                    leading.Position.x < target.Item1 + 1.25f; step++)
                {
                    leading.Shield=false; // This case verifies unshielded contact.
                    var first = ProofInput(leading, partner, true, ref firstLaser, target.Item1);
                    var second = ProofInput(partner, leading, false, ref secondLaser);
                    if (target.Item2 == Cause.Ram && leading.Position.x >= target.Item1 - 1.2f &&
                        leading.Position.x <= target.Item1 + 1.2f)
                        SetRamPhase(test, retracted: false);
                    if (leadA) test.Step(.02f, false, first, second);
                    else test.Step(.02f, false, second, first);
                }
                if (leading.InPlay || !partner.InPlay || leading.LastCause != target.Item2 ||
                    Mathf.Abs(leading.HitPoint.x - target.Item1) > 1.1f)
                    throw new InvalidOperationException($"FAIL collapse R02: omitted upper jump at {target.Item1}, lead {leadA}, " +
                        $"got {leading.LastCause} at {leading.Position.x:F2}");
            }

            test.StartRun();
            bool chargeA = false, chargeB = false;
            Ball a = test.Balls[0], b = test.Balls[1];
            for (int i = 0; i < 8000 && a.InPlay && b.InPlay && a.Position.x < 497f; i++)
            {
                if (a.Position.x >= 493.3f && a.Position.x <= 496f) SetRamPhase(test, retracted: true);
                test.Step(.02f, false, ProofInput(a, b, true, ref chargeA, 494.5f),
                    ProofInput(b, a, false, ref chargeB));
            }
            if (!a.InPlay || !b.InPlay || a.Position.x < 497 || a.RailIndex < 0 || Rails[a.RailIndex].Normal >= 0)
                throw new InvalidOperationException("FAIL collapse R02: retracted upper ram cannot be rolled under upside down");
            Debug.Log("PASS collapse R02: omitted jump negative controls for both leaders; the retracted ram has a no-jump path");
        }

        private static void SetRamPhase(CollapseCourse test, bool retracted)
        {
            var ram = Array.Find(ExtraRams, r => r.Upper);
            float time = ((retracted ? 1.5f : .5f) * Mathf.PI - ram.Phase) / 2.1f;
            float period = 2f * Mathf.PI / 2.1f;
            test.Time = time + Mathf.Round((test.Time - time) / period) * period;
        }

        private static void VerifyRelayRecovery(CollapseCourse test)
        {
            var tap = new RunInput(0, false, false, revive: 1);
            for (int failure = 0; failure < 4; failure++)
            {
                test.StartRun();
                Ball a = test.Balls[0], b = test.Balls[1];
                PlaceRelayPair(a, b, GapStart - 33);
                bool aLaser = false, bLaser = false;
                bool leadA = true, started = false;
                float deathAt = 0;
                Ball victim = failure == 1 || failure == 2 ? a : b;
                Ball survivor = victim == a ? b : a;
                for (int step = 0; step < 5200 && !test.Finished && test.Fault == null; step++)
                {
                    if (!started && (failure == 0 && a.Position.x >= GapStart - 24 ||
                        failure == 1 && test.RelayUsed && !test.RelayOpen ||
                        failure == 2 && test.RelayOpen && a.CrossedRelay ||
                        failure == 3 && test.RelayUsed && !test.RelayOpen))
                    {
                        started = true;
                        deathAt = step * .02f;
                        victim.RailIndex = -1;
                        if (failure == 1) victim.Position = new Vector2(Receiver + ReceiverWidth, .8f);
                        else victim.Position.y = -5.6f;
                    }
                    float age = step * .02f - deathAt;
                    bool press = started && age >= (failure == 0 ? 3.5f : .48f) && step % 7 == 0;
                    if (started && a.InPlay && b.InPlay && a.ReformDelay + b.ReformDelay > 0)
                        leadA = a.Position.x > b.Position.x;
                    RunInput ia = a.InPlay ? ProofInput(a, b, leadA, ref aLaser) : press ? tap : default;
                    RunInput ib = b.InPlay ? ProofInput(b, a, !leadA, ref bLaser) : press ? tap : default;
                    test.Step(.02f, false, ia, ib);
                    if (started && !survivor.InPlay) break;
                }
                if (!started || !survivor.InPlay || victim.ReformSequence == 0 || !test.Finished ||
                    failure == 1 && victim.LastCause != Cause.ReceiverMiss)
                    throw new InvalidOperationException($"FAIL collapse D06 case {failure}: staged {started}, reform {victim.ReformSequence}, " +
                        $"relay {test.RelayUsed}/{test.RelayOpen}; A {a.Position.x:F1} {a.LastCause}, B {b.Position.x:F1} {b.LastCause}");
            }
            Debug.Log("PASS collapse D06: safe solo braking, missed receiver, powered far-shore loss and waiting partner loss all recover to exit");
        }

        private static void PlaceRelayPair(Ball a, Ball b, float x)
        {
            a.RailIndex = b.RailIndex = RelayDeck;
            a.Charge = b.Charge = -Rails[RelayDeck].Charge;
            a.Position = new Vector2(x + .95f, Rails[RelayDeck].Contact);
            b.Position = new Vector2(x, Rails[RelayDeck].Contact);
        }
    }
}

