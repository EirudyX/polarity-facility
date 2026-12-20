using UnityEngine;

namespace PolarityFacility
{
    public sealed partial class CollapseRun
    {
        private Transform laserOutline, pistonOutline, pistonPointer, pistonExtended, pistonClear;
        private Renderer pistonLamp;
        private bool showContactRanges;
        private AudioSource mechanismAudio;
        private AudioClip actuatorSound, pulseSound, landingSound, receiverSound;
        private AudioSource ambience;
        private AudioClip ambienceLoop, rollLoop, chargeLoop;
        private readonly AudioSource[] rollAudio = new AudioSource[2], chargeAudio = new AudioSource[2];
        private float quietUntil;
        private bool pistonWasBlocking, receiverWasOpen;
        private readonly bool[] ramWasBlocking = new bool[CollapseCourse.ExtraRams.Length];
        private readonly bool[] pulseWasActive = new bool[2];
        private readonly bool[] wasOnRail = new bool[2];

        private void CreateMechanismAudio()
        {
            mechanismAudio = gameObject.AddComponent<AudioSource>();
            mechanismAudio.playOnAwake = false;
            actuatorSound = MechanismClip("Actuator latch", .17f, 166f, 57f, .57f);
            pulseSound = MechanismClip("Charge release", .13f, 720f, 154f, .23f);
            landingSound = MechanismClip("Rail contact", .084f, 118f, 56f, .48f);
            receiverSound = MechanismClip("Receiver relay", .48f, 132f, 275f, .26f);
            ambienceLoop = LoopClip("Shaft ventilation", 43f, 67f, 91f);
            rollLoop = LoopClip("Rail grain", 57f, 131f, 247f);
            chargeLoop = LoopClip("Charged coil", 119f, 233f, 369f);
            ambience = AddLoop(ambienceLoop, 0);
            for (int i = 0; i < rollAudio.Length; i++)
            {
                float pan = (i * 2 - 1) * .23f;
                rollAudio[i] = AddLoop(rollLoop, pan);
                chargeAudio[i] = AddLoop(chargeLoop, pan);
            }
        }

        private AudioSource AddLoop(AudioClip clip, float pan)
        {
            var source = gameObject.AddComponent<AudioSource>();
            source.clip = clip;
            source.panStereo = pan;
            source.loop = true;
            source.volume = 0f;
            source.Play();
            return source;
        }

        private static AudioClip LoopClip(string name, float a, float b, float c)
        {
            const int rate = 22050;
            var data = new float[rate];
            for (int i = 0; i < data.Length; i++)
            {
                float t = i * (2 * Mathf.PI / rate);
                data[i] = (Mathf.Sin(t * a) * .47f + Mathf.Sin(t * b) * .32f +
                    Mathf.Sin(t * c) * .21f) * (.65f + .35f * Mathf.Cos(t * 3f));
            }
            var clip = AudioClip.Create(name, data.Length, 1, rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private void ClearMechanismAudio()
        {
            mechanismAudio.Stop();
            quietUntil = 0f;
            pistonWasBlocking = course.PistonBlocks;
            receiverWasOpen = course.RelayOpen;
            for (int i = 0; i < ramWasBlocking.Length; i++)
                ramWasBlocking[i] = CollapseCourse.PistonIsExtended(CollapseCourse.ExtraRams[i].Depth(course.Time));
            for (int i = 0; i < course.Balls.Length; i++)
            {
                pulseWasActive[i] = false;
                wasOnRail[i] = course.Balls[i].RailIndex >= 0;
                rollAudio[i].volume = chargeAudio[i].volume = 0f;
            }
        }

        private void UpdateSoundscape()
        {
            float dt = Time.unscaledDeltaTime;
            float duck = Time.unscaledTime < quietUntil || dialogueUntil > Time.unscaledTime ? .49f : 1f;
            ambience.volume = quiet ? 0f : Mathf.MoveTowards(ambience.volume,
                (phase == Phase.Tremor ? .083f : .053f) * duck, dt * .26f);
            for (int player = 0; player < rollAudio.Length; player++)
            {
                var ball = course.Balls[player];
                bool running = phase != Phase.Tremor && course.Fault == null && ball.InPlay && !course.Finished;
                bool rolling = running && ball.RailIndex >= 0;
                float speed = Mathf.Abs(ball.Velocity.x);
                float contact = rolling && CollapseCourse.Rails[ball.RailIndex].Normal < 0 ? .68f : 1f;
                rollAudio[player].volume = quiet ? 0f : Mathf.MoveTowards(rollAudio[player].volume,
                    rolling ? Mathf.Min(.063f, speed * .008f) * contact * duck : 0f, dt * .46f);
                rollAudio[player].pitch = Mathf.Clamp(.63f + speed * .09f, .63f, 1.35f);
                chargeAudio[player].volume = quiet ? 0f : Mathf.MoveTowards(chargeAudio[player].volume,
                    rolling && ball.Charging ? .015f + .042f * ball.Power : 0f, dt * .48f);
                chargeAudio[player].pitch = .8f + ball.Power * .52f;
            }
        }

        private void DuckShaft() => quietUntil = Time.unscaledTime + .23f;

        private void PlayMechanismEvents()
        {
            bool release = false, contact = false, approachingPiston = false;
            for (int i = 0; i < course.Balls.Length; i++)
            {
                CollapseCourse.Ball ball = course.Balls[i];
                bool active = ball.Pulse > 0;
                bool attached = ball.RailIndex >= 0;
                release |= active && !pulseWasActive[i];
                contact |= attached && !wasOnRail[i] && ball.Landing > .08f;
                approachingPiston |= ball.InPlay && Mathf.Abs(ball.Position.x - CollapseCourse.PistonX) <= 8f;
                pulseWasActive[i] = active;
                wasOnRail[i] = attached;
            }
            if (release) mechanismAudio.PlayOneShot(pulseSound, .43f);
            if (contact) mechanismAudio.PlayOneShot(landingSound, .42f);
            bool actuator = phase == Phase.Run && approachingPiston && course.PistonBlocks != pistonWasBlocking;
            if (phase == Phase.Run)
                for (int i = 0; i < ramWasBlocking.Length; i++)
                {
                    var ram = CollapseCourse.ExtraRams[i];
                    bool blocked = CollapseCourse.PistonIsExtended(ram.Depth(course.Time));
                    if (blocked != ramWasBlocking[i])
                        actuator |= course.Balls[0].InPlay && Mathf.Abs(course.Balls[0].Position.x - ram.X) < 8 ||
                            course.Balls[1].InPlay && Mathf.Abs(course.Balls[1].Position.x - ram.X) < 8;
                    ramWasBlocking[i] = blocked;
                }
            if (actuator)
            {
                mechanismAudio.PlayOneShot(actuatorSound, .39f);
                DuckShaft();
            }
            if (course.RelayOpen && !receiverWasOpen)
            {
                mechanismAudio.PlayOneShot(receiverSound, .63f);
                DuckShaft();
            }
            pistonWasBlocking = course.PistonBlocks;
            receiverWasOpen = course.RelayOpen;
        }

        private static AudioClip MechanismClip(string name, float seconds, float start, float end, float overtone)
        {
            const int rate = 22050;
            var data = new float[Mathf.CeilToInt(rate * seconds)];
            float phase = 0;
            for (int i = 0; i < data.Length; i++)
            {
                float u = i / (float)(data.Length - 1);
                phase += 2 * Mathf.PI * Mathf.Lerp(start, end, u) / rate;
                float envelope = Mathf.Min(1, u * 40) * (1 - u) * (1 - u);
                data[i] = envelope * (Mathf.Sin(phase) + overtone * Mathf.Sin(phase * 2.61f)) * .48f;
            }
            var clip = AudioClip.Create(name, data.Length, 1, rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private void DisposeMechanismAudio()
        {
            Destroy(actuatorSound);
            Destroy(pulseSound);
            Destroy(landingSound);
            Destroy(receiverSound);
            Destroy(ambienceLoop);
            Destroy(rollLoop);
            Destroy(chargeLoop);
        }

        // Both outlines are in ball-center space. Thin solid lamps mark the physical hardware.
        private void BuildLaserDebug(Transform laser)
        {
            float width = CollapseCourse.Radius + CollapseCourse.LaserHalfWidth;
            float height = CollapseCourse.Radius + CollapseCourse.LaserHalfHeight;
            laserOutline = ContactOutline("Laser center-space range", laser, 0,
                CollapseCourse.LaserHeight - height, CollapseCourse.LaserHeight + height, width);
        }

        private void BuildPistonSignals(float x)
        {
            var bracket = Child("Piston travel indicator", Mount(platforms,x));
            bracket.localPosition = new Vector3(x, -.39f, -1.91f);
            Tile("Flush gauge mounting", bracket, 0, 0, 0, 1.7f, .47f, Frame, .18f);
            Tile("Guide channel", bracket, 0, 0, -.098f, 1.36f, .17f, Scupper, .028f);
            const float span = .625f;
            const float first = -.49f;
            const float last = first + 2 * span;
            for (int i = 0; i <= 8; i++)
                Tile("Travel tick", bracket, Mathf.Lerp(first, last, i / 8f), -.139f, -.109f,
                    .021f, i % 4 == 0 ? .091f : .054f, Ceramic, .014f, Surface.Plate);
            float boundary = Mathf.InverseLerp(2, -.22f, CollapseCourse.PistonReach + CollapseCourse.Radius);
            Tile("Extension threshold", bracket, Mathf.Lerp(first, last, boundary), .115f, -.108f,
                .026f, .097f, Amber, .022f, Surface.Plate);
            pistonPointer = Tile("Live travel pointer", bracket, first, 0, -.136f, .058f, .18f, Ceramic, .025f, Surface.Glow);
            pistonLamp = Tile("Condition lamp", bracket, -.637f, .04f, -.135f, .16f, .21f, Amber, .025f, Surface.Glow)
                .GetComponent<Renderer>();
            pistonExtended = Child("Extended cross", bracket);
            pistonClear = Child("Clear lane mark", bracket);
            foreach (int sign in new[] { -1, 1 })
                Tile("Cross arm", pistonExtended, -.637f, .04f, -.16f, .026f, .158f, Ink, .019f, Surface.Plate)
                    .localRotation = Quaternion.Euler(0, 0, sign * 34f);
            Tile("Open lane", pistonClear, -.637f, .04f, -.16f, .103f, .036f, Ink, .019f, Surface.Plate);
            pistonOutline = ContactOutline("Piston center-space range", platforms, x, -.09f,
                CollapseCourse.PistonHeight + CollapseCourse.Radius, CollapseCourse.PistonHalfWidth + CollapseCourse.Radius);
        }

        private Transform ContactOutline(string name, Transform parent, float x, float bottom, float top, float halfWidth)
        {
            var outline = Child(name, parent);
            outline.localPosition = new Vector3(x, bottom, -2.23f);
            Tile("Lower visualization boundary", outline, 0, 0, 0, 2 * halfWidth, .025f, Gold, .022f, Surface.Glow);
            Tile("Upper visualization boundary", outline, 0, top - bottom, 0, 2 * halfWidth, .025f, Gold, .022f, Surface.Glow);
            foreach (int side in new[] { -1, 1 })
                Tile("Side visualization boundary", outline, side * halfWidth, (top - bottom) * .5f, 0,
                    .025f, top - bottom, Gold, .022f, Surface.Glow);
            outline.gameObject.SetActive(false);
            return outline;
        }

        private void UpdateMechanismSignals()
        {
            bool blocked = course.PistonBlocks;
            pistonExtended.gameObject.SetActive(blocked);
            pistonClear.gameObject.SetActive(!blocked);
            pistonLamp.sharedMaterial = Tone(blocked ? Amber : Mint, Surface.Glow);
            pistonPointer.localPosition = new Vector3(Mathf.Lerp(-.49f, .76f, course.Piston), 0, -.136f);
            laserOutline.gameObject.SetActive(showContactRanges);
            pistonOutline.gameObject.SetActive(showContactRanges && blocked);
        }
    }
}
