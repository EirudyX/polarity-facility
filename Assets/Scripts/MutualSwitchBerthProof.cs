using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using UnityEngine;
using static PolarityFacility.MutualSwitchCourse;

namespace PolarityFacility
{
    public sealed partial class MutualSwitchRun
    {
        private const int BerthTapeMagic = 0x3142534D;

        private static List<(Command A, Command B)> BerthTape(string path)
        {
            var commands = new List<(Command A, Command B)>();
            if (File.Exists(path))
            {
                using var reader = new BinaryReader(File.OpenRead(path));
                Check(reader.ReadInt32() == BerthTapeMagic, "3-1 tape uses the supported format");
                int length = reader.ReadInt32();
                Check(length > 0 && length < 5000 && reader.BaseStream.Length == 8 + length * 12,
                    "3-1 tape has the expected length");
                for (int i = 0; i < length; i++) commands.Add((ReadCommand(reader), ReadCommand(reader)));
                return commands;
            }

            var trial = new Trial((a, b) => commands.Add((a, b)));
            trial.Wait(.6f);
            WithdrawAndRecover(trial);
            trial.Wait(.65f);
            FinishRestoredExchange(trial);
            using var writer = new BinaryWriter(File.Create(path));
            writer.Write(BerthTapeMagic);
            writer.Write(commands.Count);
            foreach (var item in commands)
            {
                WriteCommand(writer, item.A);
                WriteCommand(writer, item.B);
            }
            return commands;
        }

        private static Command ReadCommand(BinaryReader reader) =>
            new Command(reader.ReadSingle(), reader.ReadBoolean(), reader.ReadBoolean());

        private static void WriteCommand(BinaryWriter writer, Command command)
        {
            writer.Write(command.Drive);
            writer.Write(command.Flip);
            writer.Write(command.Hold);
        }

        private IEnumerator PlayBerthProof(string prefix, string tape)
        {
            proving = true;
            string stem = Path.GetFullPath(prefix);
            Directory.CreateDirectory(Path.GetDirectoryName(stem));
            string tapePath = Path.GetFullPath(tape ?? stem + ".msb");
            List<(Command A, Command B)> commands = BerthTape(tapePath);
            using (var sha = SHA256.Create())
                Debug.Log($"Mutual 3-1 tape SHA-256 {BitConverter.ToString(sha.ComputeHash(File.ReadAllBytes(tapePath))).Replace("-", "")}");
            bool hud = Array.IndexOf(Environment.GetCommandLineArgs(), "-mutualHUD") >= 0;
            var markers = new HashSet<string>();
            using var timeline = File.CreateText(stem + "-states.tsv");
            timeline.WriteLine("state\ttick\tseconds\txA\tyA\txB\tyB\tA_power\tB_power\tupper\tlower\tfault\tcheckpoint");
            using var scene = new CameraMovie(art.View, stem + "-clean.mjpg");
            using var window = hud ? new CameraMovie(art.View, stem + "-hud.mjpg") : null;
            ValidateFraming();
            yield return null;
            int tick = 0;
            foreach (var input in commands)
            {
                Advance(Tick, input.A, input.B);
                tick++;
                if (course.Current != Stage.Exchange) break;
                string marker = BerthMarker(tick, markers);
                if (marker != null && markers.Add(marker))
                {
                    art.Draw(course, gentle);
                    art.InspectBerth(false);
                    LevelNavigation.CaptureSceneCamera(art.View, stem + "-" + marker + "-clean.png");
                    art.InspectBerth(true);
                    art.Draw(course, gentle);
                    if (!art.UsesBerth) art.InspectBerth(true);
                    LevelNavigation.CaptureSceneCamera(art.View, stem + "-" + marker + "-side.png");
                    art.InspectBerth(false);
                    if (marker == "02-lower-half" && art.UsesBerth)
                        art.CaptureBerthLighting(stem + "-lighting");
                    Ball a = course.Balls[0], b = course.Balls[1];
                    timeline.WriteLine(FormattableString.Invariant($"{marker}\t{tick}\t{tick * Tick:F2}\t{a.X:F4}\t{a.Y:F4}\t{b.X:F4}\t{b.Y:F4}\t{course.Switches[0].Powered}\t{course.Switches[1].Powered}\t{course.Travel[0]:F4}\t{course.Travel[1]:F4}\t{course.Failure}\t{course.Checkpoint}"));
                    timeline.Flush();
                    if (hud)
                    {
                        yield return new WaitForEndOfFrame();
                        Texture2D frame = ScreenCapture.CaptureScreenshotAsTexture();
                        File.WriteAllBytes(stem + "-" + marker + "-hud.png", frame.EncodeToPNG());
                        Destroy(frame);
                    }
                }
                if (tick % 2 != 0) continue;
                art.Draw(course, gentle);
                scene.CameraFrame();
                yield return new WaitForEndOfFrame();
                window?.WindowFrame();
                yield return null;
            }
            Check(markers.Count == 11 && course.Current == Stage.Alternating && course.Attempts == 1,
                $"3-1 comparison reaches all marks, restores once and exits (marks={markers.Count})");
            Debug.Log($"PASS Mutual 3-1 Windows: {tick * Tick:F2}s, captured {markers.Count} shared states, with one withdrawal and recovery.");
            Application.Quit(0);
        }

        private string BerthMarker(int tick, HashSet<string> marks)
        {
            if (tick == 1) return "00-entry";
            if (!marks.Contains("01-a-press") && course.Switches[0].Occupied) return "01-a-press";
            if (!marks.Contains("02-lower-half") && course.Travel[1] >= .5f) return "02-lower-half";
            if (!marks.Contains("03-b-bank") && course.OnExchangeBank(1)) return "03-b-bank";
            if (!marks.Contains("04-b-return") && course.Travel[0] >= 1) return "04-b-return";
            if (marks.Contains("04-b-return") && !marks.Contains("05-withdraw") && !course.Switches[1].Powered &&
                course.Travel[0] <= .5f && course.Travel[0] > 0) return "05-withdraw";
            if (!marks.Contains("06-fall") && course.Failure == Fault.WithdrawnBridge) return "06-fall";
            if (marks.Contains("06-fall") && !marks.Contains("07-restore") && course.Failure == Fault.None) return "07-restore";
            if (!marks.Contains("08-a-bank") && course.OnExchangeBank(0)) return "08-a-bank";
            if (!marks.Contains("09-arrival") && course.Committed) return "09-arrival";
            if (!marks.Contains("10-transfer") && course.Committed && course.Sequence >= .58f) return "10-transfer";
            return null;
        }
    }
}
