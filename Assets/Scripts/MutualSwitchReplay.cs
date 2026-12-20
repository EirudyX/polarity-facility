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
        private IEnumerator PlayG0(string prefix)
        {
            proving = true;
            try { VerifyG0(); }
            catch (Exception error)
            {
                Debug.LogException(error);
                Application.Quit(1);
                yield break;
            }
            yield return ReplayRoute(prefix, "g0-success", t => { FirstCrossing(t); FinishExchange(t); });
            yield return ReplayRoute(prefix, "g0-recovery", t => { WithdrawAndRecover(t); FinishRestoredExchange(t); });
            Debug.Log("PASS Windows G0: normal handoff and withdrawal followed by successful handoff from the restored checkpoint");
            Application.Quit(0);
        }

        private IEnumerator ReplayRoute(string prefix, string suffix, Action<Trial> route)
        {
            course.Restart();
            LoadRoom();
            var commands = new List<(Command A, Command B, string Still)>();
            var trial = new Trial((a, b) => commands.Add((a, b, null)),
                tag => commands.Add((default, default, tag)));
            route(trial);

            bool hud = Array.IndexOf(Environment.GetCommandLineArgs(), "-mutualHUD") >= 0;
            bool realTime = Array.IndexOf(Environment.GetCommandLineArgs(), "-mutualRealtime") >= 0;
            string stem = string.IsNullOrEmpty(prefix) ? null : Path.GetFullPath(prefix + "-" + suffix);
            using var record = stem == null ? null : new CameraMovie(art.View, stem + ".mjpg");
            int tick = 0;
            ValidateFraming();
            Stage previousStage = course.Current;
            yield return null;
            foreach (var item in commands)
            {
                if (item.Still != null)
                {
                    art.Draw(course, gentle);
                    if (stem != null) LevelNavigation.CaptureSceneCamera(art.View, stem + "-" + item.Still + ".png");
                    if (hud && stem != null)
                    {
                        yield return new WaitForEndOfFrame();
                        Texture2D frame = ScreenCapture.CaptureScreenshotAsTexture();
                        File.WriteAllBytes(stem + "-" + item.Still + "-hud.png", frame.EncodeToPNG());
                        Destroy(frame);
                    }
                    continue;
                }
                Advance(Tick, item.A, item.B);
                if (course.Current != previousStage)
                {
                    Debug.Log($"Mutual Switch {suffix} leaves {previousStage} at {(tick + 1) * Tick:F2}s simulated");
                    previousStage = course.Current;
                    ValidateFraming();
                }
                if (++tick % 4 != 0) continue;
                art.Draw(course, gentle);
                if (hud)
                {
                    yield return new WaitForEndOfFrame();
                    if (record != null) record.WindowFrame();
                }
                else record?.CameraFrame();
                if (realTime) yield return new WaitForSecondsRealtime(.08f);
                else yield return null;
            }
            Check(course.Current == trial.Board.Current && course.Finished == trial.Board.Finished &&
                course.Checkpoint == trial.Board.Checkpoint && course.Attempts == trial.Board.Attempts &&
                course.Sync == trial.Board.Sync, "rendered playback diverged from its simulated input route");
            Debug.Log($"PASS Mutual Switch Windows {suffix}: {tick * Tick:F2}s simulated, attempts={course.Attempts}, sync={course.Sync}");
        }

        private void ValidateFraming()
        {
            Camera view = art.View;
            try
            {
                foreach (float aspect in new[] { 16f / 9f, 4f / 3f, 21f / 9f })
                {
                    view.aspect = aspect;
                    art.Draw(course, gentle);
                    foreach (Surface surface in course.Layout.Floors)
                    {
                        for (int side = 0; side < 2; side++)
                        {
                            float x = side == 0 ? surface.Start : surface.End;
                            Vector3 p = view.WorldToViewportPoint(art.RoomPoint(surface.Lane, x, surface.Height + Radius * 2f));
                            Check(p.x > .015f && p.x < .985f && p.y > .05f && p.y < .95f &&
                                p.z > 0, $"shared view {aspect:F2} crops {course.Current}/{surface.Lane}");
                        }
                    }
                    if (art.UsesBerth) ValidateBerthAnchors(view);
                }
            }
            finally
            {
                view.ResetAspect();
                art.Draw(course, gentle);
            }
        }

        private void ValidateBerthAnchors(Camera view)
        {
            foreach (Surface track in course.Layout.Floors)
                foreach (float x in new[] { track.Start, (track.Start + track.End) * .5f, track.End })
                    foreach (float z in new[] { -1.6f, 1.6f })
                        foreach (float y in new[] { track.Height, track.Height + 2.42f })
                            CheckVisible(art.RoomPoint(track.Lane, x, y) + Vector3.forward * z);
            for (int lane = 0; lane < 2; lane++)
            {
                Position pad = course.Layout.Pads[lane];
                Surface bridge = course.Layout.Bridges[lane];
                CheckVisible(art.RoomPoint(lane, pad.X - PadHalfWidth, pad.Y));
                CheckVisible(art.RoomPoint(lane, pad.X + PadHalfWidth, pad.Y));
                foreach (float travel in new[] { .1f, .5f, .9f, 1f })
                    CheckVisible(art.RoomPoint(lane, bridge.Tip(travel), bridge.Height));
                CheckVisible(art.RoomPoint(lane, (bridge.Start + bridge.End) * .5f, bridge.Height - FallBelowLane));
                float laser = course.Layout.Lasers[lane];
                if (laser > 0)
                    foreach (float z in new[] { -1.48f, 1.48f })
                        CheckVisible(art.RoomPoint(lane, laser, .46f) + Vector3.forward * z);
            }

            void CheckVisible(Vector3 anchor)
            {
                Vector3 p = view.WorldToViewportPoint(anchor);
                Check(p.x > .025f && p.x < .975f && p.y > .035f && p.y < .968f && p.z > 0,
                    $"3-1 viewport {view.aspect:F2} crops {anchor} ({p.x:F3}, {p.y:F3})");
            }
        }

        private IEnumerator ProfileMutual()
        {
            var commands = new List<(Command A, Command B)>();
            FullRoute(new Trial((a, b) => commands.Add((a, b))));
            var frames = new FacilityFrameProbe();
            course.Restart();
            LoadRoom();
            for (int warmup = 0; warmup < 16; warmup++) yield return null;
            int tick = 0;
            foreach (var pair in commands)
            {
                Advance(Tick, pair.A, pair.B);
                if (++tick % 3 != 0) continue;
                yield return null;
                if (course.Current >= Stage.Interlock) frames.Sample();
            }
            Check(course.Finished, "profiled receiver reaches its result");
            frames.Log("Mutual Switch visible interlock/receiver");

            course.Restart();
            LoadRoom();
            for (int warmup = 0; warmup < 9; warmup++) yield return null;
            long before = UnityEngine.Profiling.Profiler.GetMonoUsedSizeLong();
            int renderers = GetComponentsInChildren<Renderer>(true).Length;
            int initialAttempts = course.Attempts;
            for (int i = 0; i < 20; i++)
            {
                foreach (Ball ball in course.Balls)
                {
                    ball.Y = -2.1f;
                    ball.Grounded = ball.FixedFloor = false;
                }
                Advance(Tick, default, default);
                int reset = course.ResetSerial;
                for (int step = 0; step < 60 && course.Failure != Fault.None; step++)
                    Advance(Tick, default, default);
                Check(course.ResetSerial == reset + 1 && course.Failure == Fault.None, "windowed stress restored both spheres");
                yield return null;
            }
            long after = UnityEngine.Profiling.Profiler.GetMonoUsedSizeLong();
            Check(course.Attempts == initialAttempts + 20 &&
                GetComponentsInChildren<Renderer>(true).Length == renderers, "windowed stress does not grow renderer population");
            Debug.Log($"PASS Mutual Switch stress: 20 automatic double-fall restores, {renderers} renderers, managed bytes {before} → {after}.");
        }

        private sealed class CameraMovie : IDisposable
        {
            private const int Width = 960, Height = 540;
            private readonly Camera camera;
            private readonly FileStream stream;
            private readonly RenderTexture target;
            private RenderTexture windowTarget;
            private readonly Texture2D capture;

            internal CameraMovie(Camera camera, string path)
            {
                this.camera = camera;
                stream = File.Create(path);
                target = RenderTexture.GetTemporary(Width, Height, 24, RenderTextureFormat.ARGB32);
                capture = new Texture2D(Width, Height, TextureFormat.RGB24, false);
            }

            internal void WindowFrame()
            {
                // Unity copies the back buffer at its native size. Scale only after that copy.
                if (windowTarget == null || windowTarget.width != Screen.width || windowTarget.height != Screen.height)
                {
                    if (windowTarget != null) RenderTexture.ReleaseTemporary(windowTarget);
                    windowTarget = RenderTexture.GetTemporary(Screen.width, Screen.height, 0, RenderTextureFormat.ARGB32);
                }
                ScreenCapture.CaptureScreenshotIntoRenderTexture(windowTarget);
                if (SystemInfo.graphicsUVStartsAtTop)
                    Graphics.Blit(windowTarget, target, new Vector2(1, -1), new Vector2(0, 1));
                else Graphics.Blit(windowTarget, target);
                ReadTarget();
            }

            internal void CameraFrame()
            {
                RenderTexture previous = camera.targetTexture;
                try
                {
                    camera.targetTexture = target;
                    camera.Render();
                    ReadTarget();
                }
                finally { camera.targetTexture = previous; }
            }

            private void ReadTarget()
            {
                RenderTexture previous = RenderTexture.active;
                try
                {
                    RenderTexture.active = target;
                    capture.ReadPixels(new Rect(0, 0, Width, Height), 0, 0, false);
                    byte[] jpeg = capture.EncodeToJPG(80);
                    stream.Write(jpeg, 0, jpeg.Length);
                }
                finally { RenderTexture.active = previous; }
            }

            public void Dispose()
            {
                stream.Dispose();
                if (windowTarget != null) RenderTexture.ReleaseTemporary(windowTarget);
                RenderTexture.ReleaseTemporary(target);
                UnityEngine.Object.Destroy(capture);
            }
        }
    }
}
