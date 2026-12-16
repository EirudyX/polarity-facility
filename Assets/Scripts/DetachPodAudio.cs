using System.Collections.Generic;
using UnityEngine;

namespace PolarityFacility
{
    // 程序合成音效 + 5 层氛围音乐（按 6 段推进叠层）。无外部音频资源。
    public sealed partial class DetachPodRun
    {
        private AudioSource sfxSource, humSource, bedSource;
        private AudioClip clipSnap, clipRelease, clipFlip, clipShoot, clipBoom, clipHalf, clipFault, clipCheck,
            clipPickup, clipDash, clipNear, clipWin, clipDeny, clipChargeStart, clipSharp, clipShootDeny;
        private bool muteAudio;
        private readonly int[] prevSlots = { -1, -1 };
        private readonly int[] prevCharges = { 1, -1 };
        private bool prevCharging, prevMismatch, prevFinished, prevSharp, prevFaulting;
        private int prevShots, prevOpen, prevHalf, prevCheckpoint, prevBatteries, prevCracks, prevNear, prevFaults, prevDashes;
        private float prevTravel;

        private void InitAudio()
        {
            sfxSource = gameObject.AddComponent<AudioSource>();
            sfxSource.playOnAwake = false;
            sfxSource.spatialBlend = 0f;

            humSource = gameObject.AddComponent<AudioSource>();
            humSource.loop = true;
            humSource.playOnAwake = false;
            humSource.volume = 0f;
            humSource.clip = Hum();
            humSource.Play();

            bedSource = gameObject.AddComponent<AudioSource>();
            bedSource.loop = true;
            bedSource.playOnAwake = false;
            bedSource.volume = .12f;
            bedSource.clip = Bed();
            bedSource.Play();

            clipSnap = Tone(920f, .05f, .5f);
            clipRelease = Tone(420f, .06f, .35f, .4f);
            clipFlip = Tone(660f, .09f, .4f, .6f);
            clipShoot = Tone(160f, .14f, .6f, -.45f, true);
            clipBoom = Tone(90f, .35f, .65f, -.7f, true);
            clipHalf = Tone(520f, .08f, .4f);
            clipCheck = Tone(1040f, .07f, .4f, .25f);
            clipPickup = Tone(780f, .16f, .45f, .7f);
            clipDash = Tone(240f, .22f, .45f, 1.4f, true);
            clipNear = Tone(1320f, .06f, .4f);
            clipWin = Tone(590f, .5f, .5f, .35f);
            clipFault = Tone(300f, .3f, .5f, -.8f);
            clipDeny = Tone(210f, .12f, .35f, -.1f);
            clipShootDeny = Tone(180f, .06f, .25f);
            clipChargeStart = Tone(330f, .25f, .35f, .8f);
            clipSharp = Tone(130f, .3f, .55f, 1.8f, true);
        }

        private static AudioClip Tone(float freq, float duration, float volume, float slide = 0f, bool noise = false)
        {
            const int rate = 22050;
            int count = Mathf.Max(16, Mathf.RoundToInt(rate * Mathf.Max(.02f, duration)));
            var samples = new float[count];
            float phase = 0f;
            uint seed = 2166136261u ^ (uint)(freq * 31f + count * 17);
            for (int i = 0; i < count; i++)
            {
                float t = i / (float)count;
                float f = Mathf.Max(30f, freq * (1f + slide * t));
                phase += 2f * Mathf.PI * f / rate;
                float env = Mathf.Sin(Mathf.PI * Mathf.Clamp01(t)) * (1f - t * .4f);
                float s = Mathf.Sin(phase);
                if (noise)
                {
                    seed = seed * 1664525u + 1013904223u;
                    s = ((seed >> 9) & 0xFFFF) / 32768f - 1f;
                }
                samples[i] = s * env * volume;
            }
            var clip = AudioClip.Create("sfx", count, 1, rate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        private static AudioClip Hum()
        {
            const int rate = 22050, count = rate;
            var samples = new float[count];
            for (int i = 0; i < count; i++)
            {
                float t = i / (float)rate;
                float wobble = 1f + .06f * Mathf.Sin(2f * Mathf.PI * 5f * t);
                samples[i] = (Mathf.Sin(2f * Mathf.PI * 120f * t) * .5f +
                              Mathf.Sin(2f * Mathf.PI * 181f * t) * .3f * wobble) * .5f;
            }
            var clip = AudioClip.Create("charge hum", count, 1, rate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        // 4 秒循环底乐：低音脉冲 + 4 音琶音，音量/音高随段推进叠层
        private static AudioClip Bed()
        {
            const int rate = 22050, count = rate * 4;
            var samples = new float[count];
            float[] bass = { 55f, 55f, 65.4f, 73.4f };
            float[] arp = { 220f, 261.6f, 329.6f, 392f, 329.6f, 261.6f, 293.7f, 220f };
            for (int i = 0; i < count; i++)
            {
                float t = i / (float)rate;
                float beat = t % .5f;
                float env = Mathf.Exp(-beat * 9f);
                int bar = (int)(t / 1f) % 4;
                float s = Mathf.Sin(2f * Mathf.PI * bass[bar] * t) * env * .6f;
                int step = (int)(t / .25f) % arp.Length;
                float arpEnv = Mathf.Exp(-(t % .25f) * 12f);
                s += Mathf.Sin(2f * Mathf.PI * arp[step] * t) * arpEnv * .16f;
                samples[i] = s * .5f;
            }
            var clip = AudioClip.Create("ambient bed", count, 1, rate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        private void Play(AudioClip clip, float volume = .5f, float pitch = 1f)
        {
            if (muteAudio || clip == null || sfxSource == null) return;
            sfxSource.pitch = pitch;
            sfxSource.PlayOneShot(clip, volume);
        }

        private void UpdateAudio()
        {
            if (sfxSource == null) return;
            if (Input.GetKeyDown(KeyCode.M)) muteAudio = !muteAudio;

            // 重置/回检查点：静默同步基线，不播旧事件
            if (course.Travel < prevTravel - .5f)
            {
                SyncAudioBaseline();
            }
            else
            {
                for (int i = 0; i < 2; i++)
                {
                    if (course.Balls[i].Slot >= 0 && course.Balls[i].Slot != prevSlots[i]) Play(clipSnap, .45f, i == 0 ? 1.08f : .92f);
                    else if (course.Balls[i].Slot < 0 && prevSlots[i] >= 0) Play(clipRelease, .3f, i == 0 ? 1.1f : .9f);
                    if (course.Balls[i].Charge != prevCharges[i]) Play(clipFlip, .35f, i == 0 ? 1.15f : .85f);
                    prevSlots[i] = course.Balls[i].Slot;
                    prevCharges[i] = course.Balls[i].Charge;
                }
                if (course.Charging && !prevCharging) Play(clipChargeStart, .4f);
                if (course.ChargeMismatch && !prevMismatch) Play(clipDeny, .45f);
                if (course.ShotsFired > prevShots) Play(clipShoot, .5f, Random.Range(.94f, 1.06f));
                if (course.NearMisses > prevNear) Play(clipNear, .35f);
                if (course.BatteriesTaken > prevBatteries) Play(clipPickup, .5f);
                if (course.DashesUsed > prevDashes) Play(clipDash, .45f);
                if (course.DashDenyPulse > .45f && course.DashTimer <= 0f) Play(clipDeny, .25f, 1.3f);
                if (course.CracksSmashed > prevCracks) Play(clipBoom, .55f, 1.25f);
                if (course.SharpTurned && !prevSharp) Play(clipSharp, .6f);
                if (course.CheckpointIndex > prevCheckpoint) Play(clipCheck, .35f);
                if (course.Finished && !prevFinished) Play(clipWin, .55f);
                if (course.Faults > prevFaults) Play(clipFault, .5f);
                else if (course.Fault != null && !prevFaulting) Play(clipFault, .5f);

                int open = 0, half = 0;
                foreach (DetachPodCourse.Wall wall in course.Walls)
                {
                    if (wall.Open) open++;
                    if (wall.HalfOpen) half++;
                }
                if (open > prevOpen) Play(clipBoom, .55f, 1f + .06f * (open - prevOpen));
                else if (half > prevHalf) Play(clipHalf, .38f);
                prevShots = course.ShotsFired; prevNear = course.NearMisses; prevBatteries = course.BatteriesTaken;
                prevDashes = course.DashesUsed; prevCracks = course.CracksSmashed; prevSharp = course.SharpTurned;
                prevCheckpoint = course.CheckpointIndex; prevFinished = course.Finished; prevFaults = course.Faults;
                prevOpen = open; prevHalf = half;
            }
            prevTravel = course.Travel;
            prevCharging = course.Charging;
            prevMismatch = course.ChargeMismatch;
            prevFaulting = course.Fault != null;

            float humTarget = muteAudio ? 0f : course.Charging ? .16f : 0f;
            humSource.volume = Mathf.MoveTowards(humSource.volume, humTarget, Time.unscaledDeltaTime * .8f);
            if (bedSource != null)
            {
                int zone = course.ZoneIndex;
                bedSource.volume = muteAudio ? 0f : Mathf.MoveTowards(bedSource.volume, .10f + zone * .035f, Time.unscaledDeltaTime * .15f);
                bedSource.pitch = .94f + zone * .03f + (course.DashTimer > 0f ? .05f : 0f);
            }
        }

        private void SyncAudioBaseline()
        {
            for (int i = 0; i < 2; i++)
            {
                prevSlots[i] = course.Balls[i].Slot;
                prevCharges[i] = course.Balls[i].Charge;
            }
            prevCharging = course.Charging;
            prevMismatch = course.ChargeMismatch;
            prevShots = course.ShotsFired;
            prevNear = course.NearMisses;
            prevBatteries = course.BatteriesTaken;
            prevDashes = course.DashesUsed;
            prevCracks = course.CracksSmashed;
            prevSharp = course.SharpTurned;
            prevCheckpoint = course.CheckpointIndex;
            prevFinished = course.Finished;
            prevFaults = course.Faults;
            prevFaulting = course.Fault != null;
            prevOpen = prevHalf = 0;
            foreach (DetachPodCourse.Wall wall in course.Walls)
            {
                if (wall.Open) prevOpen++;
                if (wall.HalfOpen) prevHalf++;
            }
        }
    }
}
