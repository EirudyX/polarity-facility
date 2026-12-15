using System;
using System.Collections;
using System.IO;
using UnityEngine;

namespace PolarityFacility
{
    public sealed partial class CollapseRun
    {
        private bool proving;

        private IEnumerator Proof(string prefix)
        {
            proving = true;
            yield return null;
            CaptureSplitView(prefix, "-experiment.png");
            for (int i = 0; i < 27; i++)
                course.Step(.02f, true, new CollapseCourse.Input(0, false, true), default);
            LateUpdate();
            CaptureSplitView(prefix, "-charge.png");
            if (!ParticlesSurroundSphere())
            {
                Debug.LogError("FAIL collapse: charging particles must surround the sphere in depth");
                Application.Quit(1);
                yield break;
            }
            course.StartLab();

            var walk = new CollapseCourse.Input(1, false, false);
            for (int i = 0; i < 2100 && (!AtDoor(course.Balls[0]) || !AtDoor(course.Balls[1])); i++)
                course.Step(.01f, true, walk, walk);
            if (!AtDoor(course.Balls[0]) || !AtDoor(course.Balls[1]))
            {
                Debug.LogError("FAIL collapse: both spheres must reach the experiment door");
                Application.Quit(1);
                yield break;
            }
            BeginTremor();
            BeginCourse();
            snappedCameras = false;
            yield return null;
            CaptureSplitView(prefix, "-descent.png");

            string result = RunProof(course, suffix =>
            {
                snappedCameras = false;
                LateUpdate();
                CaptureSplitView(prefix, suffix);
            });
            if (result != null)
            {
                Debug.LogError(result);
                Application.Quit(1);
                yield break;
            }
            snappedCameras = false;
            yield return null;
            CaptureSplitView(prefix, "-exit.png");
            Debug.Log("PASS collapse: experiment exit, two-ball descent, field transfer, relay and shared exit");
            Application.Quit(0);
        }

        public static void VerifyCollapse()
        {
            var simulation = new CollapseCourse();
            VerifyPairAndGuard(simulation);
            VerifySolidContacts(simulation);
            simulation.StartRun();
            string result = RunProof(simulation);
            if (result != null) throw new InvalidOperationException(result);
            Debug.Log("PASS collapse course: two-ball descent, field transfer, relay and shared exit");
        }

        private static void VerifyPairAndGuard(CollapseCourse simulation)
        {
            simulation.StartLab();
            var a = simulation.Balls[0];
            var b = simulation.Balls[1];
            var idle = new CollapseCourse.Input(0, false, false);
            float distance = a.Position.x - b.Position.x;
            simulation.Step(.02f, true, idle, idle);
            if (a.Position.x - b.Position.x >= distance)
                throw new InvalidOperationException("FAIL collapse: opposite charges must pull without input");

            b.Charge = a.Charge;
            a.Velocity = b.Velocity = Vector2.zero;
            distance = a.Position.x - b.Position.x;
            simulation.Step(.02f, true, idle, idle);
            if (a.Position.x - b.Position.x <= distance)
                throw new InvalidOperationException("FAIL collapse: matching charges must repel without input");
            b.Position.x -= CollapseCourse.PairRange;
            if (CollapseCourse.PairAcceleration(a, b) != Vector3.zero)
                throw new InvalidOperationException("FAIL collapse: distant charges must be outside the effective field");

            simulation.StartLab();
            for (int i = 0; i < 60; i++)
                simulation.Step(.02f, true, new CollapseCourse.Input(0, false, false, 1),
                    new CollapseCourse.Input(0, false, false, -1));
            if (a.Depth < 3f || b.Depth > -3f)
                throw new InvalidOperationException("FAIL collapse: both experiment spheres need independent depth movement");
            Debug.Log("PASS collapse: independent 3D experiment room movement");

            simulation.StartRun();
            a.RailIndex = 3;
            a.Charge = -1;
            a.Position = new Vector2(19, CollapseCourse.Rails[3].Contact);
            simulation.Step(.02f, false, new CollapseCourse.Input(0, true, false), idle);
            if (a.RailIndex != 3 || a.Velocity.y != 0 || a.Charge != 1)
                throw new InvalidOperationException("FAIL collapse: a guarded flip must stay on the rail");

            a.Position.x = 24.3f;
            simulation.Step(.02f, false, idle, idle);
            if (a.RailIndex >= 0)
                throw new InvalidOperationException("FAIL collapse: the rail transition must stay open");
            Debug.Log("PASS collapse: unforced attraction and repulsion, range cutoff and rail guards");
        }

        private static void VerifySolidContacts(CollapseCourse simulation)
        {
            simulation.StartLab();
            var ball = simulation.Balls[0];
            var idle = new CollapseCourse.Input(0, false, false);
            float benchEdge = CollapseCourse.LabBenchFront - CollapseCourse.Radius;
            ball.Position.x = CollapseCourse.LabChargeX;
            ball.Depth = benchEdge - .03f;
            ball.DepthVelocity = 5.3f;
            simulation.Step(.02f, true, new CollapseCourse.Input(0, false, false, 1), idle);
            if (ball.Depth > benchEdge + .001f)
                throw new InvalidOperationException("FAIL collapse: experiment bench must block the sphere");

            float doorEdge = CollapseCourse.LabDoorX - .265f - CollapseCourse.Radius;
            ball.Position.x = doorEdge - .03f;
            ball.Depth = 0;
            ball.Velocity.x = 5.3f;
            simulation.Step(.02f, true, new CollapseCourse.Input(1, false, false), idle);
            if (ball.Position.x > doorEdge + .001f)
                throw new InvalidOperationException("FAIL collapse: the closed isolation door must block the sphere");

            simulation.StartRun();
            ball.RailIndex = -1;
            ball.Charge = -1;
            ball.Position = new Vector2(33f, CollapseCourse.Radius + .035f);
            ball.Velocity = new Vector2(0, -8);
            simulation.Step(.02f, false, idle, idle);
            if (ball.Position.y < CollapseCourse.Radius - .001f || ball.RailIndex >= 0 || ball.Velocity.y <= 0)
                throw new InvalidOperationException("FAIL collapse: a matching charge must bounce off the solid lower rail");

            ball.Charge = 1;
            float underside = CollapseCourse.Ceiling - CollapseCourse.Radius;
            ball.Position = new Vector2(19f, underside - .035f);
            ball.Velocity = new Vector2(0, 8);
            simulation.Step(.02f, false, idle, idle);
            if (ball.Position.y > underside + .001f || ball.RailIndex >= 0 || ball.Velocity.y >= 0)
                throw new InvalidOperationException("FAIL collapse: a matching charge must bounce off the solid underside");

            float endPlane = CollapseCourse.Rails[4].Start - CollapseCourse.Radius;
            ball.Position = new Vector2(endPlane - .035f, -.48f);
            ball.Velocity = new Vector2(7.1f, 0);
            simulation.Step(.02f, false, idle, idle);
            if (ball.Position.x > endPlane + .001f)
                throw new InvalidOperationException("FAIL collapse: the exposed rail end must remain solid");
            Debug.Log("PASS collapse: lab bench, closed door, lower rail, overhead rail and rail end block penetration");
        }

        private static string RunProof(CollapseCourse simulation, Action<string> capture = null)
        {
            int visitedA = 0, visitedB = 0;
            int scenes = 0;
            bool aLaser = false, bLaser = false;
            var a = simulation.Balls[0];
            var b = simulation.Balls[1];
            for (int step = 0; step < 8000 && !simulation.Finished && simulation.Fault == null; step++)
            {
                simulation.Step(.02f, false, ProofInput(a, b, true, ref aLaser),
                    ProofInput(b, a, false, ref bLaser));
                if (a.RailIndex >= 0) visitedA |= 1 << a.RailIndex;
                if (b.RailIndex >= 0) visitedB |= 1 << b.RailIndex;
                if (capture != null && scenes == 0 && b.Position.x >= 56)
                {
                    capture("-machinery.png");
                    scenes++;
                }
                else if (capture != null && scenes == 1 && a.RailIndex == 6 && b.RailIndex == 6)
                {
                    capture("-field.png");
                    scenes++;
                }
                else if (capture != null && scenes == 2 && simulation.RelayUsed && a.Position.x >= 132)
                {
                    capture("-relay.png");
                    scenes++;
                }
            }

            const int transfers = (1 << 3) | (1 << 4) | (1 << 5) | (1 << 6) | (1 << 7) | (1 << 8);
            if (simulation.Finished && (visitedA & transfers) == transfers && (visitedB & transfers) == transfers)
                return null;
            return $"FAIL collapse: {simulation.Fault ?? "course or transfers incomplete"} at {simulation.Time:F2}s. " +
                $"A=({a.Position.x:F2},{a.Position.y:F2}) rail {a.RailIndex} charge {a.Charge} visited {visitedA}; " +
                $"B=({b.Position.x:F2},{b.Position.y:F2}) rail {b.RailIndex} charge {b.Charge} visited {visitedB}; " +
                $"relay {simulation.RelayUsed}/{simulation.RelayOpen}";
        }

        private static CollapseCourse.Input ProofInput(CollapseCourse.Ball ball, CollapseCourse.Ball other,
            bool a, ref bool laserJump)
        {
            float x = ball.Position.x;
            bool flip = x >= 7.7f && x < 11 && ball.Charge > 0 ||
                ball.RailIndex == 3 && x >= 24.3f && ball.Charge < 0 ||
                ball.RailIndex == 6 && x >= 95.5f && ball.Charge > 0;
            bool laser = !laserJump && x >= 57.7f && x < 60.18f && ball.RailIndex == 5;
            if (laser && x > 59.96f) laserJump = true;
            bool hold = x >= 41.2f && x < 44.2f || laser ||
                x >= 65.6f && x < 67.3f || x >= 76f && x < 77.55f ||
                a && x >= 113.7f && x < 118.2f;
            int drive = !a && x > 110 && x < 119 && ball.Position.x - other.Position.x > -.65f ? -1 : 0;
            return new CollapseCourse.Input(drive, flip, hold);
        }

        private void CaptureSplitView(string prefix, string suffix)
        {
            if (string.IsNullOrEmpty(prefix)) return;
            const int width = 640, height = 720;
            var image = new Texture2D(width * 2, height, TextureFormat.RGB24, false);
            RenderTexture target = RenderTexture.GetTemporary(width, height, 24);
            RenderTexture previous = RenderTexture.active;
            try
            {
                for (int i = 0; i < views.Length; i++)
                {
                    Camera view = views[i];
                    Rect viewport = view.rect;
                    RenderTexture activeTarget = view.targetTexture;
                    try
                    {
                        view.rect = new Rect(0, 0, 1, 1);
                        view.targetTexture = target;
                        view.Render();
                        RenderTexture.active = target;
                        image.ReadPixels(new Rect(0, 0, width, height), i * width, 0);
                    }
                    finally
                    {
                        view.targetTexture = activeTarget;
                        view.rect = viewport;
                    }
                }
                File.WriteAllBytes(prefix + suffix, image.EncodeToPNG());
            }
            finally
            {
                RenderTexture.active = previous;
                RenderTexture.ReleaseTemporary(target);
                Destroy(image);
            }
        }

        private bool ParticlesSurroundSphere()
        {
            bool front = false, back = false, above = false, below = false;
            for (int i = 0; i < sparks.GetLength(1); i++)
            {
                Transform particle = sparks[0, i];
                if (!particle.gameObject.activeSelf) continue;
                Vector3 p = particle.localPosition;
                front |= p.z < -.22f;
                back |= p.z > .22f;
                above |= p.y > .22f;
                below |= p.y < -.22f;
            }
            return front && back && above && below;
        }
    }
}
