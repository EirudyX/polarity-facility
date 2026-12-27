using System.Collections.Generic;
using UnityEngine;

namespace PolarityFacility
{
    // 程序合成音效（6 路音源轮询 + 多段包络/低通噪声）与分层氛围底乐（8s 整周期无缝循环）+ 引擎底噪。
    public sealed partial class DetachPodRun
    {
        private AudioSource[] sfxPool;
        private AudioSource humSource, bedSource, engineSource, rumbleSource;
        private float alarmTimer;
        private int sfxCursor;
        private AudioClip clipSnap, clipRelease, clipFlip, clipShoot, clipBoom, clipHalf, clipFault, clipCheck,
            clipPickup, clipDash, clipNear, clipWin, clipDeny, clipChargeStart, clipSharp, clipShootDeny, clipFinalOpen, clipAlarm;
        private bool muteAudio;
        private readonly int[] prevSlots = { -1, -1 };
        private readonly int[] prevCharges = { 1, -1 };
        private bool prevCharging, prevMismatch, prevFinished, prevSharp, prevFaulting, prevFinalOpen;
        private int prevDashDenied;
        private int prevShots, prevOpen, prevHalf, prevCheckpoint, prevBatteries, prevCracks, prevNear, prevFaults, prevDashes;
        private float prevTravel;

        private void InitAudio()
        {
            sfxPool = new AudioSource[6];
            for (int i = 0; i < sfxPool.Length; i++)
            {
                sfxPool[i] = gameObject.AddComponent<AudioSource>();
                sfxPool[i].playOnAwake = false;
                sfxPool[i].spatialBlend = 0f;
            }

            humSource = gameObject.AddComponent<AudioSource>();
            humSource.loop = true;
            humSource.playOnAwake = false;
            humSource.volume = 0f;
            humSource.clip = Hum();
            humSource.Play();

            engineSource = gameObject.AddComponent<AudioSource>();
            engineSource.loop = true;
            engineSource.playOnAwake = false;
            engineSource.volume = .05f;
            engineSource.clip = EngineLoop();
            engineSource.Play();

            rumbleSource = gameObject.AddComponent<AudioSource>();
            rumbleSource.loop = true;
            rumbleSource.playOnAwake = false;
            rumbleSource.volume = .045f;
            rumbleSource.clip = Rumble();
            rumbleSource.Play();

            bedSource = gameObject.AddComponent<AudioSource>();
            bedSource.loop = true;
            bedSource.playOnAwake = false;
            bedSource.volume = .11f;
            bedSource.clip = Bed();
            bedSource.Play();

            clipSnap = Tone(1500f, .045f, .55f, -.35f, false, .7f);
            clipRelease = Tone(520f, .06f, .32f, .5f, false, .2f);
            clipFlip = Tone(700f, .08f, .4f, .65f, false, .25f);
            clipShoot = Tone(200f, .17f, .72f, -.68f, true, .55f, .45f);
            clipBoom = Tone(120f, .42f, .82f, -.74f, true, .7f, .5f);
            clipHalf = Tone(560f, .09f, .4f, .2f, false, .35f);
            clipCheck = Tone(1040f, .08f, .4f, .25f, false, .3f);
            clipPickup = Tone(760f, .18f, .5f, .75f, false, .3f);
            clipDash = Tone(300f, .3f, .45f, .4f, true, .25f, .7f);
            clipNear = Tone(1480f, .06f, .4f, -.2f, false, .4f);
            clipWin = Tone(600f, .55f, .55f, .4f, false, .4f);
            clipFault = Tone(280f, .34f, .5f, -.8f, true, .6f, .3f);
            clipDeny = Tone(190f, .14f, .35f, -.15f, false, .5f);
            clipShootDeny = Tone(160f, .06f, .25f);
            clipChargeStart = Tone(360f, .24f, .36f, .8f, false, .25f);
            clipSharp = Tone(150f, .32f, .58f, 1.8f, true, .4f, .55f);
            clipFinalOpen = Tone(260f, .55f, .6f, 1.1f, false, .5f);
            clipAlarm = AlarmClip();
        }

        // freq 基频；slide 频率斜率（负=下坠）；noiseTone>0 混入一阶低通噪声；sub 叠加低八度
        private static AudioClip Tone(float freq, float duration, float volume, float slide = 0f, bool noise = false,
            float sub = 0f, float noiseTone = .55f)
        {
            const int rate = 22050;
            int count = Mathf.Max(16, Mathf.RoundToInt(rate * Mathf.Max(.02f, duration)));
            var samples = new float[count];
            float phase = 0f, low = 0f;
            uint seed = 2166136261u ^ (uint)(freq * 31f + count * 17);
            float attack = Mathf.Min(1f, rate * .004f);
            for (int i = 0; i < count; i++)
            {
                float t = i / (float)count;
                float f = Mathf.Max(30f, freq * (1f + slide * t));
                phase += 2f * Mathf.PI * f / rate;
                float s = Mathf.Sin(phase);
                if (sub > 0f) s = s * .7f + Mathf.Sin(phase * .5f) * sub * .55f;
                if (noise)
                {
                    seed = seed * 1664525u + 1013904223u;
                    float rnd = ((seed >> 9) & 0xFFFF) / 32768f - 1f;
                    low += (rnd - low) * (.16f + t * .22f);
                    s = s * (1f - noiseTone) + low * noiseTone * 1.9f;
                }
                float env = Mathf.Pow(1f - t, 1.75f) * Mathf.Min(1f, i / attack);
                samples[i] = Mathf.Clamp(s * env * volume, -1f, 1f);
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
                samples[i] = (Mathf.Sin(2f * Mathf.PI * 120f * t) * .45f +
                              Mathf.Sin(2f * Mathf.PI * 181f * t) * .3f * wobble +
                              Mathf.Sin(2f * Mathf.PI * 240f * t) * .12f) * .52f;
            }
            var clip = AudioClip.Create("charge hum", count, 1, rate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        // 引擎底噪：1s 循环的低频 + 滤波噪声（音量/音高随冲刺变化）
        private static AudioClip EngineLoop()
        {
            const int rate = 22050, count = rate;
            var samples = new float[count];
            float low = 0f;
            uint seed = 12345u;
            for (int i = 0; i < count; i++)
            {
                float t = i / (float)rate;
                seed = seed * 1664525u + 1013904223u;
                float rnd = ((seed >> 9) & 0xFFFF) / 32768f - 1f;
                low += (rnd - low) * .03f;
                float drone = Mathf.Sin(2f * Mathf.PI * 58f * t) * .35f + Mathf.Sin(2f * Mathf.PI * 87f * t) * .18f;
                samples[i] = (drone + low * 1.4f) * .5f;
            }
            var clip = AudioClip.Create("engine loop", count, 1, rate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        // 大厅低频隆隆：42Hz 基频 + 低通棕噪（1s 循环）
        private static AudioClip Rumble()
        {
            const int rate = 22050, count = rate;
            var samples = new float[count];
            float low = 0f;
            uint seed = 987654321u;
            for (int i = 0; i < count; i++)
            {
                float t = i / (float)rate;
                seed = seed * 1664525u + 1013904223u;
                float rnd = ((seed >> 9) & 0xFFFF) / 32768f - 1f;
                low += (rnd - low) * .015f;
                samples[i] = (Mathf.Sin(2f * Mathf.PI * 42f * t) * .5f + low * 2.2f) * .5f;
            }
            var clip = AudioClip.Create("rumble", count, 1, rate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        // 应急警报：双音（392/294Hz）方波感，短促两声 + 间隔（1.0s）
        private static AudioClip AlarmClip()
        {
            const int rate = 22050, count = rate;
            var samples = new float[count];
            for (int i = 0; i < count; i++)
            {
                float t = i / (float)rate;
                float f = (t < .3f || (t >= .42f && t < .72f)) ? 392f : 0f;
                float env = 0f;
                if (t < .3f) env = Mathf.Min(1f, t * 40f) * (1f - Mathf.Clamp01((t - .24f) / .06f));
                else if (t >= .42f && t < .72f) env = Mathf.Min(1f, (t - .42f) * 40f) * (1f - Mathf.Clamp01((t - .66f) / .06f));
                float s = f > 0f ? Mathf.Sign(Mathf.Sin(2f * Mathf.PI * f * t)) * .45f + Mathf.Sin(2f * Mathf.PI * f * t) * .4f : 0f;
                samples[i] = s * env * .55f;
            }
            var clip = AudioClip.Create("alarm", count, 1, rate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        // 8 秒整周期分层底乐：低音脉冲 + 琶音（所有频率取 1/8Hz 整数倍，首尾无缝）
        private static AudioClip Bed()
        {
            const int rate = 22050, seconds = 8, count = rate * seconds;
            const float unit = 1f / seconds;
            var samples = new float[count];
            float[] bass = { 55f, 55f, 65.5f, 73.5f };
            float[] arp = { 220f, 261.5f, 329.5f, 392f, 329.5f, 261.5f, 293.5f, 220f };
            for (int i = 0; i < count; i++)
            {
                float t = i / (float)rate;
                float beat = (t % .5f);
                float bassEnv = Mathf.Exp(-beat * 8.5f);
                int bar = (int)(t / 1f) % bass.Length;
                float bf = Mathf.Round(bass[bar] / unit) * unit;
                float s = Mathf.Sin(2f * Mathf.PI * bf * t) * bassEnv * .55f;
                float stepT = t % .25f;
                int step = (int)(t / .25f) % arp.Length;
                float af = Mathf.Round(arp[step] / unit) * unit;
                float arpEnv = Mathf.Exp(-stepT * 10f);
                s += Mathf.Sin(2f * Mathf.PI * af * t) * arpEnv * .17f;
                // 高频铺底：缓慢起伏的整周期正弦
                s += Mathf.Sin(2f * Mathf.PI * 110f * t) * (.04f + .03f * Mathf.Sin(2f * Mathf.PI * (2f * unit) * t));
                samples[i] = s * .5f;
            }
            var clip = AudioClip.Create("ambient bed", count, 1, rate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        private void Play(AudioClip clip, float volume = .5f, float pitch = 1f)
        {
            if (muteAudio || clip == null || sfxPool == null) return;
            sfxCursor = (sfxCursor + 1) % sfxPool.Length;
            AudioSource source = sfxPool[sfxCursor];
            source.pitch = Mathf.Clamp(pitch, .5f, 1.6f);
            source.PlayOneShot(clip, Mathf.Clamp01(volume));
        }

        private void UpdateAudio()
        {
            if (sfxPool == null) return;
            if (Input.GetKeyDown(KeyCode.M)) muteAudio = !muteAudio;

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
                if (course.ShotsFired > prevShots)
                {
                    int shots = course.ShotsFired - prevShots;
                    for (int k = 0; k < shots; k++) Play(clipShoot, .5f, k == 0 ? 1.02f : .93f);
                }
                if (course.NearMisses > prevNear) Play(clipNear, .35f);
                if (course.BatteriesTaken > prevBatteries) Play(clipPickup, .5f);
                if (course.DashesUsed > prevDashes) Play(clipDash, .45f);
                if (course.DashDeniedCount > prevDashDenied)
                {
                    prevDashDenied = course.DashDeniedCount;
                    Play(clipShootDeny, .32f, 1.32f);
                }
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
                if (open > prevOpen)
                {
                    int walls = open - prevOpen;
                    for (int k = 0; k < walls; k++) Play(clipBoom, .55f, 1f + .06f * k);
                }
                else if (half > prevHalf) Play(clipHalf, .38f);
                bool finalOpen = course.Walls[course.Walls.Length - 1].Open;
                if (finalOpen && !prevFinalOpen) Play(clipFinalOpen, .7f);
                prevFinalOpen = finalOpen;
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
            bool dashing = course.DashTimer > 0f;
            if (engineSource != null)
            {
                engineSource.volume = muteAudio ? 0f : Mathf.MoveTowards(engineSource.volume, dashing ? .22f : .06f, Time.unscaledDeltaTime * 1.4f);
                engineSource.pitch = Mathf.MoveTowards(engineSource.pitch, dashing ? 1.42f : .92f, Time.unscaledDeltaTime * 2.4f);
            }
            if (rumbleSource != null)
            {
                float rumbleTarget = muteAudio ? 0f : course.Finished ? .02f : .045f + course.ZoneIndex * .008f;
                rumbleSource.volume = Mathf.MoveTowards(rumbleSource.volume, rumbleTarget, Time.unscaledDeltaTime * .1f);
                rumbleSource.pitch = .92f + course.ZoneIndex * .025f;
            }
            if (!muteAudio && state == State.Running)
            {
                alarmTimer += Time.unscaledDeltaTime;
                if (alarmTimer >= 2.1f) { alarmTimer = 0f; Play(clipAlarm, .34f, 1f); }
            }
            if (bedSource != null)
            {
                int zone = course.ZoneIndex;
                bedSource.volume = muteAudio ? 0f : Mathf.MoveTowards(bedSource.volume, .10f + zone * .038f, Time.unscaledDeltaTime * .15f);
                bedSource.pitch = .95f + zone * .022f + (dashing ? .06f : 0f);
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
            prevDashDenied = course.DashDeniedCount;
            prevFinalOpen = course.Walls[course.Walls.Length - 1].Open;
            prevOpen = prevHalf = 0;
            foreach (DetachPodCourse.Wall wall in course.Walls)
            {
                if (wall.Open) prevOpen++;
                if (wall.HalfOpen) prevHalf++;
            }
        }
    }
}
