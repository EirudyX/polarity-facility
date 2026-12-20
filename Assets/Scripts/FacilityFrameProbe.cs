using System.Collections.Generic;
using UnityEngine;

namespace PolarityFacility
{
    internal sealed class FacilityFrameProbe
    {
        private readonly FrameTiming[] buffer = new FrameTiming[8];
        private readonly List<double> cpu = new List<double>();
        private readonly List<double> gpu = new List<double>();
        private readonly List<double> intervals = new List<double>();
        private ulong lastTimestamp;

        internal void Sample()
        {
            FrameTimingManager.CaptureFrameTimings();
            uint count = FrameTimingManager.GetLatestTimings((uint)buffer.Length, buffer);
            ulong newest = lastTimestamp;
            for (int i = 0; i < count; i++)
            {
                var frame = buffer[i];
                if (frame.frameStartTimestamp <= lastTimestamp) continue;
                if (frame.frameStartTimestamp > newest) newest = frame.frameStartTimestamp;
                if (frame.cpuFrameTime > 0) cpu.Add(frame.cpuFrameTime);
                if (frame.gpuFrameTime > 0) gpu.Add(frame.gpuFrameTime);
            }
            lastTimestamp = newest;
            intervals.Add(Time.unscaledDeltaTime * 1000d);
        }

        private static string Describe(List<double> samples)
        {
            if (samples.Count == 0) return "unavailable (0 samples)";
            samples.Sort();
            int p95 = Mathf.CeilToInt(samples.Count * .95f) - 1;
            int p99 = Mathf.CeilToInt(samples.Count * .99f) - 1;
            return $"P95 {samples[p95]:F2} ms, P99 {samples[p99]:F2} ms, peak {samples[samples.Count - 1]:F2} ms ({samples.Count} samples)";
        }

        internal void Log(string title)
        {
            Debug.Log($"{title} on {SystemInfo.graphicsDeviceName}, {SystemInfo.graphicsDeviceType}, {Screen.width}x{Screen.height}: " +
                $"frame interval {Describe(intervals)}; CPU frame {Describe(cpu)}; GPU frame {Describe(gpu)}");
        }
    }
}
