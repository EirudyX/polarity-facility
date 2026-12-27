using System.Collections.Generic;
using UnityEngine;
using static PolarityFacility.MutualSwitchCourse;

namespace PolarityFacility
{
    internal sealed partial class MutualSwitchArt
    {
        private static readonly Color Mint = new Color(.32f, 1f, .88f);
        private static readonly Color Amber = new Color(1f, .74f, .36f);
        private static readonly Color Red = new Color(1f, .19f, .10f);
        private static readonly Color Blue = new Color(.12f, .61f, 1f);
        private static readonly Color Dim = new Color(.18f, .25f, .28f);
        private readonly Transform root;
        private readonly Material deck, rim, navy, rubber, brass, glow, backing, enamel;
        private readonly MaterialPropertyBlock props = new MaterialPropertyBlock();
        private readonly Renderer[] spheres = new Renderer[2], padLights = new Renderer[2], lasers = new Renderer[2],
            laserIndicators = new Renderer[2], exits = new Renderer[2], shadows = new Renderer[2];
        private readonly Transform[] pads = new Transform[2], leaves = new Transform[2],
            bodies = new Transform[2], rotors = new Transform[2];
        private readonly Renderer[] poleStrokes = new Renderer[2];
        private readonly Extendable[] bridges = new Extendable[2];
        private readonly Renderer[] landingLamps = new Renderer[2], trapLamps = new Renderer[2];
        private readonly List<Renderer>[] wires = { new List<Renderer>(), new List<Renderer>() };
        private readonly List<Renderer> field = new List<Renderer>(), windows = new List<Renderer>();
        private readonly LineRenderer arc;
        private readonly Light keyLight, rimLight;
        private readonly Light[] chamberLights = new Light[2];
        private Transform room;
        internal Camera View { get; }

        internal MutualSwitchArt(Transform root, Shader shader, bool legacy, Shader plateShader, Shader steelShader,
            Shader finishShader, Shader coreShader, Shader signalShader)
        {
            this.root = root;
            deck = Material(plateShader ?? shader, new Color(.17f, .28f, .44f), .35f);
            rim = Material(steelShader ?? shader, new Color(.38f, .55f, .73f), .42f);
            navy = Material(steelShader ?? shader, new Color(.035f, .066f, .16f), .15f);
            rubber = Material(shader, new Color(.023f, .036f, .040f), .04f);
            brass = Material(shader, new Color(.62f, .37f, .14f), .43f);
            backing = Material(shader, new Color(.052f, .108f, .222f), .20f);
            enamel = Material(shader, new Color(.75f, .78f, .68f), .34f);
            glow = Material(shader, Color.white, .33f);
            glow.EnableKeyword("_EMISSION");

            var camera = new GameObject("Shared camera", typeof(Camera), typeof(AudioListener));
            camera.transform.SetParent(root, false);
            View = camera.GetComponent<Camera>();
            CollapseCameraFinish.Attach(View);
            View.orthographic = true;
            View.clearFlags = CameraClearFlags.SolidColor;
            View.backgroundColor = new Color(.032f, .046f, .061f);
            keyLight = Light("Cool soft key", new Color(.88f, .97f, 1), new Vector3(54, -32, 0), .93f);
            keyLight.shadows = LightShadows.Soft;
            keyLight.shadowStrength = .57f;
            keyLight.shadowBias = .055f;
            rimLight = Light("Warm backlight", new Color(1, .73f, .45f), new Vector3(32, 157, 0), .46f);

            for (int lane = 0; lane < 2; lane++)
            {
                var body = Node(root, lane == 0 ? "Sphere A" : "Sphere B", Vector3.zero);
                bodies[lane] = body;
                chamberLights[lane] = CollapseCameraFinish.CoreLight(body, 2.6f);
                spheres[lane] = Shape(body, "Charged shell", Vector3.zero, Vector3.one * Radius * 2, glow, PrimitiveType.Sphere);
                spheres[lane].shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
                Shape(body, "Pole face", new Vector3(0, 0, -.389f), new Vector3(.35f, .35f, .098f), rubber, PrimitiveType.Sphere);
                Box(body, "Polarity bar", new Vector3(0, 0, -.448f), new Vector3(.207f, .034f, .023f), enamel);
                poleStrokes[lane] = Box(body, "Positive polarity stroke", new Vector3(0, 0, -.448f),
                    new Vector3(.036f, .207f, .023f), enamel);
                for (int i = 0; i <= lane; i++)
                    Box(body, "Identity notch", new Vector3((i - lane * .5f) * .101f, .238f, -.355f),
                        new Vector3(.050f, .105f, .032f), enamel);
                shadows[lane] = Shape(root, "Ground contact shadow", Vector3.zero, new Vector3(.79f, .007f, .57f), rubber, PrimitiveType.Cylinder);
            }

            arc = Node(root, "Dual interlock arc", Vector3.zero).gameObject.AddComponent<LineRenderer>();
            arc.sharedMaterial = glow;
            arc.positionCount = 21;
            arc.widthMultiplier = .073f;
            arc.numCapVertices = 4;
            legacyPresentation = legacy;
            if (!legacy)
            {
                BuildBerthMaterials(plateShader, steelShader, finishShader, coreShader, signalShader);
                foreach (Renderer shell in spheres) shell.sharedMaterial = berthCoreSkin;
            }
        }

        internal void Load(MutualSwitchCourse state)
        {
            if (room != null)
            {
                room.gameObject.SetActive(false);
                Object.Destroy(room.gameObject);
            }
            room = Node(root, "Switchgear chamber", Vector3.zero);
            field.Clear();
            windows.Clear();
            Room layout = state.Layout;
            Stage stage = state.Current;
            isBerth = stage == Stage.Exchange && !legacyPresentation;
            ConfigureRoomCamera();
            for (int lane = 0; lane < 2; lane++)
            {
                bodies[lane].gameObject.SetActive(!isBerth);
                shadows[lane].gameObject.SetActive(!isBerth);
            }
            arc.enabled = false;
            if (isBerth)
            {
                BuildBerth(layout);
                return;
            }
            BuildChamber(stage);

            foreach (Surface f in layout.Floors) Floor(f);
            for (int lane = 0; lane < 2; lane++)
            {
                wires[lane].Clear();
                bridges[lane] = null;
                leaves[lane] = rotors[lane] = null;
                landingLamps[lane] = trapLamps[lane] = null;
                lasers[lane] = laserIndicators[lane] = null;
                Position p = layout.Pads[lane];
                var pad = Node(room, "Pressure actuator", new Vector3(p.X, p.Y + .1f, 0));
                pads[lane] = pad;
                Box(room, "Pressure well", new Vector3(p.X, p.Y - .114f, 0), new Vector3(2.63f, .21f, 2.21f), brass);
                Box(pad, "Pressure plate", Vector3.zero, new Vector3(PadHalfWidth * 2, .10f, 1.7f), rim);
                Box(pad, "Traction inset", new Vector3(0, .055f, 0), new Vector3(1.94f, .026f, 1.44f), rubber);
                for (int stripe = 0; stripe <= lane; stripe++)
                    Box(pad, "Identification strip", new Vector3((stripe - lane * .5f) * .17f, .08f, 0), new Vector3(.07f, .013f, 1.07f), rim);
                padLights[lane] = Box(pad, "Pressure indicator", new Vector3(0, .063f, -.86f), new Vector3(1.82f, .045f, .065f), glow);
                if (layout.Lasers[lane] >= 0) Laser(layout.Lasers[lane], lane, stage == Stage.Alternating);

                float y = Base(lane) + (stage == Stage.Alternating && lane == 0 ? 1.4f : 0);
                float x = stage < Stage.Interlock ? 30.7f : 29f;
                for (int side = -1; side <= 1; side += 2)
                    Box(room, "Exit post", new Vector3(x, y + 1.18f, side * 1.03f), new Vector3(.24f, 2.36f, .15f), deck);
                Box(room, "Exit header", new Vector3(x, y + 2.39f, 0), new Vector3(.3f, .19f, 2.2f), deck);
                exits[lane] = Box(room, "Arrival indicator", new Vector3(x, y + 2.4f, -1.13f), new Vector3(.28f, .085f, .10f), glow);
                if (stage == Stage.Interlock)
                {
                    leaves[lane] = Node(room, "Retracting lock", new Vector3(x, y + 1.03f, 0));
                    Box(leaves[lane], "Bolt", Vector3.zero, new Vector3(.25f, 2.06f, 1.91f), rim);
                    Box(leaves[lane], "Warning bar", new Vector3(0, 0, -.974f), new Vector3(.19f, .08f, .04f), brass);
                    float target = Base(1 - lane) + 2.4f;
                    float cableZ = lane == 0 ? 2.65f : 3.17f;
                    float junctionX = lane == 0 ? x - .76f : x + .67f;
                    Wire(lane, new Vector3(p.X, p.Y + .12f, 1), new Vector3(p.X, p.Y + .12f, cableZ),
                        new Vector3(junctionX, p.Y + .12f, cableZ), new Vector3(junctionX, target, cableZ),
                        new Vector3(x, target, cableZ), new Vector3(x, target, 1.05f));
                }
            }
            foreach (Surface bridge in layout.Bridges) Bridge(bridge, layout.Pads[bridge.Source]);
            if (stage == Stage.Alternating) Field(layout.Pads[1], layout.Lasers[0]);
            if (stage == Stage.Interlock) BuildInterlock();
            if (stage == Stage.Receiver) Receiver(layout);
        }

        private void DeckLights(Transform parent, float start, float end, float y, float z)
        {
            // Keep the banks separate so a retracted bridge always leaves a dark gap.
            for (float x = start + .22f; x < end - .38f; x += 1.8f)
            {
                float length = Mathf.Min(1.28f, end - x - .2f);
                Paint(Box(parent, "Inset deck light", new Vector3(x + length * .5f, y, z),
                    new Vector3(length, .063f, .035f), glow), new Color(.075f, .62f, 1f), .93f);
            }
        }

        private void Floor(Surface f)
        {
            float x = (f.Start + f.End) / 2, span = f.End - f.Start;
            var slab = Box(room, "Load bearing deck", new Vector3(x, f.Height - .245f, 0), new Vector3(span, .49f, 2.18f), deck);
            slab.receiveShadows = true;
            DeckLights(room, f.Start, f.End, f.Height - .25f, -1.103f);
            Box(room, "Front lip", new Vector3(x, f.Height - .11f, -1.08f), new Vector3(span, .12f, .13f), rim);
            Box(room, "Rear guide", new Vector3(x, f.Height + .088f, 1.02f), new Vector3(span, .176f, .13f), rubber);
            for (float at = f.Start + 1f; at < f.End; at += 1.8f)
            {
                Box(room, "Floor seam", new Vector3(at, f.Height + .004f, 0), new Vector3(.024f, .008f, 2.15f), rubber);
                Box(room, "Bracket", new Vector3(at, f.Height - .63f, .19f), new Vector3(.20f, .69f, 1.75f), deck);
            }
            for (int i = 0; i < 3; i++)
            {
                float offset = .12f + i * .17f;
                foreach (float at in new[] { f.Start + offset, f.End - offset })
                    Box(room, "Edge marking", new Vector3(at, f.Height + .012f, -.82f), new Vector3(.061f, .016f, .42f), brass)
                        .transform.localRotation = Quaternion.Euler(0, 16, 0);
            }
        }

        private void Bridge(Surface b, Position source)
        {
            float span = b.End - b.Start;
            var rootBridge = Node(room, "Extending bridge", new Vector3(b.Start, b.Height, 0));
            var movingSpan = Node(rootBridge, "Telescopic platform", Vector3.zero);
            Box(movingSpan, "Bridge deck", new Vector3(span / 2, -.12f, 0), new Vector3(span, .24f, 1.83f), rim);
            Box(movingSpan, "Bridge underside", new Vector3(span / 2, -.36f, 0), new Vector3(span, .24f, 1.4f), deck);
            var nose = Node(rootBridge, "Fixed-size sliding head", Vector3.zero);
            Box(nose, "Traveling nose", new Vector3(-.118f, -.18f, 0), new Vector3(.235f, .32f, 1.92f), brass);
            Box(nose, "Bridge head light", new Vector3(-.13f, -.16f, -.966f), new Vector3(.155f, .105f, .031f), enamel);
            int count = Mathf.FloorToInt(span / .45f);
            var ribs = new Renderer[count];
            for (int i = 0; i < ribs.Length; i++)
                ribs[i] = Box(rootBridge, "Tread rib", new Vector3(.22f + i * .45f, .005f, 0),
                    new Vector3(.047f, .01f, 1.74f), rubber);
            bridges[b.Lane] = new Extendable(rootBridge, movingSpan, nose, ribs, b);
            Box(room, "Socket", new Vector3(b.Start - .25f, b.Height - .38f, -.99f), new Vector3(.57f, .65f, .33f), brass);
            Box(room, "Receiver shoe", new Vector3(b.End + .19f, b.Height - .32f, -.99f), new Vector3(.38f, .59f, .24f), brass);
            landingLamps[b.Lane] = Box(room, "Bridge engaged indicator", new Vector3(b.End + .20f, b.Height - .24f, -1.13f),
                new Vector3(.16f, .16f, .052f), glow);
            trapLamps[b.Lane] = Box(room, "Far bank safety strip", new Vector3(b.End + 1f, b.Height - .11f, -1.17f),
                new Vector3(1.23f, .073f, .069f), glow);
            Wire(b.Source, new Vector3(source.X, source.Y + .1f, .91f), new Vector3(source.X, source.Y + .1f, 2.35f),
                new Vector3(source.X, b.Height + .24f, 2.35f), new Vector3(b.Start, b.Height + .24f, 2.35f),
                new Vector3(b.Start, b.Height - .10f, 1.02f));
        }

        private void Laser(float x, int lane, bool wall)
        {
            float y = Base(lane) + (wall ? 2.64f : .42f);
            foreach (float z in new[] { -.99f, .99f })
                Box(room, "Laser housing", new Vector3(x, y, z), new Vector3(.26f, wall ? 2.48f : .84f, .18f), brass);
            lasers[lane] = Box(room, "Laser beam", new Vector3(x, y, 0), new Vector3(.047f, wall ? 2.48f : .058f, 1.84f), glow);
            // The emitter faces the camera. Its front indicator keeps the beam readable end-on.
            laserIndicators[lane] = Box(room, "Laser face indicator", new Vector3(x, y, -1.092f),
                new Vector3(.108f, wall ? 2.43f : .18f, .036f), glow);
        }

        private void Field(Position pad, float laser)
        {
            float railY = Upper + FieldRailHeight + Radius * 2f;
            float railX = (FieldStart + FieldEnd) * .5f;
            Box(room, "Negative overhead track", new Vector3(railX, railY + .12f, .45f),
                new Vector3(FieldEnd - FieldStart, .24f, 1.48f), deck);
            for (float x = FieldStart + .5f; x < FieldEnd; x += 1.42f)
            {
                Renderer stripe = Box(room, "Negative overhead terminal", new Vector3(x, railY - .024f, -.30f),
                    new Vector3(.33f, .056f, .12f), glow);
                Paint(stripe, Blue, .54f);
            }
            for (float x = FieldStart; x < FieldEnd; x += .84f)
            {
                float y = Upper + .76f;
                field.Add(Box(room, "Electric field shaft", new Vector3(x, y, 1.27f), new Vector3(.047f, .75f, .049f), glow));
                for (int side = -1; side <= 1; side += 2)
                {
                    var arrow = Box(room, "Electric field arrow", new Vector3(x + side * .091f, y + .3f, 1.27f), new Vector3(.045f, .30f, .049f), glow);
                    arrow.transform.localRotation = Quaternion.Euler(0, 0, side * 43);
                    field.Add(arrow);
                }
                Box(room, "Coil bracket", new Vector3(x, Upper + 3.10f, 1.72f), new Vector3(.54f, .24f, .77f), deck);
                field.Add(Box(room, "Magnetic coil", new Vector3(x, Upper + 3.02f, 1.29f), new Vector3(.31f, .09f, .06f), glow));
            }
            Wire(1, new Vector3(pad.X, .11f, 1), new Vector3(pad.X, .11f, 2.65f), new Vector3(5.7f, .11f, 2.65f),
                new Vector3(5.7f, Upper + 1.18f, 2.65f), new Vector3(laser, Upper + 1.18f, 2.65f), new Vector3(laser, Upper + 2.14f, 1.02f));
            foreach (float x in new[] { 14.9f, 19.7f })
                Box(room, "Safe stripe", new Vector3(x, Upper + 1.411f, 0), new Vector3(.08f, .017f, 2.12f), rim);
        }

        private void Receiver(Room layout)
        {
            for (int lane = 0; lane < 2; lane++)
            {
                Position p = layout.Pads[lane];
                receiverNotches[lane] = Box(room, "Receiver contact ring pilot", new Vector3(p.X, p.Y + .045f, -.95f),
                    new Vector3(1.31f, .049f, .18f), glow);
                for (int side = -1; side <= 1; side += 2)
                    Box(room, "Receiver saddle jaw", new Vector3(p.X + side * 1.03f, p.Y + .035f, .15f),
                        new Vector3(.22f, .15f, 1.76f), brass);
                var rotor = Node(room, "Transfer rotor", new Vector3(p.X + 2.5f, p.Y + 1.65f, 2.36f));
                rotors[lane] = rotor;
                Shape(rotor, "Rotor hub", Vector3.zero, new Vector3(1.63f, .21f, 1.63f), deck, PrimitiveType.Cylinder)
                    .transform.localRotation = Quaternion.Euler(90, 0, 0);
                for (int i = 0; i < 6; i++)
                {
                    var spoke = Node(rotor, "Spoke", Vector3.zero);
                    spoke.localRotation = Quaternion.Euler(0, 0, i * 60);
                    Box(spoke, "Rotor vane", new Vector3(0, .93f, -.11f), new Vector3(.17f, .67f, .11f), brass);
                }
                Wire(lane, new Vector3(p.X, p.Y + .10f, 1), new Vector3(p.X, p.Y + .1f, 2.36f), rotor.localPosition);
            }
            for (int bank = 0; bank < 4; bank++)
            for (int i = 0; i < 6; i++)
            {
                float x = 1.5f + i * 5.75f, y = -1.2f + bank * 3.4f, z = 2.3f + bank * .59f;
                Box(room, "Restoration window frame", new Vector3(x, y, z), new Vector3(3.63f, .31f, .27f), deck);
                windows.Add(Box(room, "Restoration lamp", new Vector3(x, y, z - .16f), new Vector3(3.38f, .095f, .054f), glow));
            }
        }

        private void Wire(int lane, params Vector3[] points)
        {
            for (int segment = 1; segment < points.Length; segment++)
            {
                Vector3 start = points[segment - 1], delta = points[segment] - start;
                var guide = Node(room, "Cable guide", start + delta * .5f);
                guide.localRotation = Quaternion.LookRotation(delta);
                Box(guide, "Cable carrier", Vector3.zero, new Vector3(.09f, .09f, delta.magnitude), rubber);
                int count = Mathf.CeilToInt(delta.magnitude / .48f);
                for (int i = 0; i < count; i++)
                {
                    float step = delta.magnitude / count;
                    wires[lane].Add(Box(guide, "Signal segment", new Vector3(0, 0, (i + .5f) * step - delta.magnitude * .5f),
                        new Vector3(.112f, .112f, step * .65f), glow));
                }
            }
        }

        internal void Draw(MutualSwitchCourse state, bool gentle)
        {
            if (isBerth)
            {
                DrawBerth(state, gentle);
                return;
            }
            Stage stage = state.Current;
            View.orthographicSize = Mathf.Max(stage == Stage.Alternating ? 6.65f : 6.2f, 17.5f / View.aspect);
            Vector3 focus = new Vector3(16, stage == Stage.Alternating ? 4.55f : 3.43f, 0);
            PositionLegacyView(focus, false);
            for (int lane = 0; lane < 2; lane++)
            {
                Ball ball = state.Balls[lane];
                Switch power = state.Switches[lane];
                Position pad = state.Layout.Pads[lane];
                float x = stage == Stage.Interlock && state.Committed
                    ? Mathf.Lerp(ball.X, 30.7f, Mathf.SmoothStep(0, 1, (state.Sequence - .83f) / .66f)) : ball.X;
                bodies[lane].localPosition = new Vector3(x, ball.Y + Radius, 0);
                bodies[lane].localScale = Vector3.Lerp(Vector3.one, new Vector3(1.11f, .83f, 1.11f), ball.Held / ChargeTime);
                spheres[lane].transform.localRotation = Quaternion.Euler(0, 0, ball.Roll);
                Color polarity = ball.VisibleCharge > 0 ? Positive : Negative;
                chamberLights[lane].color = polarity;
                chamberLights[lane].intensity = .85f + ball.Held * .5f;
                Paint(spheres[lane], polarity, .30f + ball.Held * .5f);
                poleStrokes[lane].enabled = ball.VisibleCharge > 0;
                shadows[lane].enabled = ball.Grounded;
                shadows[lane].transform.localPosition = new Vector3(x, ball.Y + .012f, -.05f);
                pads[lane].localPosition = new Vector3(pad.X, pad.Y + Mathf.Lerp(.11f, .015f, power.Travel), 0);
                Color live = lane == 0 ? Amber : new Color(.63f, .91f, .93f);
                Paint(padLights[lane], Color.Lerp(Dim, live, power.Travel), power.Travel * .82f);
                if (bridges[lane] != null)
                {
                    bridges[lane].Draw(state.Travel[lane]);
                    bool engaged = state.Travel[lane] >= 1f;
                    Paint(landingLamps[lane], engaged ? Mint : Dim, engaged ? .68f : .06f);
                    bool safe = legacyPresentation ? ball.FixedFloor && ball.X >= bridges[lane].Geometry.End :
                        state.OnFarBank(bridges[lane].Geometry);
                    Paint(trapLamps[lane], safe ? Mint : Dim, safe ? .67f : .06f);
                }

                for (int i = 0; i < wires[lane].Count; i++)
                {
                    float phase = gentle ? .5f : Mathf.Repeat(Time.unscaledTime * 1.3f - i * .055f, 1f);
                    Paint(wires[lane][i], power.Powered ? live : Dim, power.Powered ? .40f + phase * .64f : .04f);
                }
                if (lasers[lane] != null)
                {
                    bool danger = state.LaserLive(lane);
                    lasers[lane].enabled = danger || state.LaserTime > 0;
                    Paint(lasers[lane], danger ? Red : Amber, danger ? 1.9f : .06f);
                    Paint(laserIndicators[lane], danger ? Red : state.LaserTime > 0 ? Amber : Dim,
                        danger ? 1.36f : .12f);
                }

                bool arrived = stage < Stage.Interlock ? state.Ready(lane) : stage == Stage.Interlock
                    ? state.Switches[1 - lane].Powered || state.Committed : power.Powered;
                Paint(exits[lane], arrived ? Mint : Dim, arrived ? 1.12f : .04f);
                if (leaves[lane] != null)
                {
                    float travel = state.Committed ? Mathf.SmoothStep(0, 1, (state.Sequence - .33f) / .60f) : arrived ? .07f : 0;
                    leaves[lane].localPosition = new Vector3(29, Base(lane) + 1.03f + travel * 2.11f, 0);
                }
                if (rotors[lane] != null && state.Committed)
                    rotors[lane].Rotate(0, 0, Time.deltaTime * Mathf.Min(82, state.Sequence * (16 + 2 * state.Sync)));
            }

            for (int i = 0; i < field.Count; i++)
                Paint(field[i], state.FieldPowered ? (i % 4 == 3 ? new Color(.61f, .39f, 1) : Mint) : Dim,
                    state.FieldPowered ? .78f : .04f);
            for (int i = 0; i < windows.Count; i++)
            {
                float age = state.Sequence - BankStarts[i / 6] - i % 6 * (.114f - .009f * state.Sync);
                float power = Mathf.SmoothStep(0, 1, age * 4);
                Paint(windows[i], Color.Lerp(Dim, i / 6 % 2 == 0 ? Amber : Mint, power), power * 1.21f);
            }

            rimLight.intensity = stage == Stage.Receiver ? .29f + Mathf.Clamp01(state.Sequence / 3) * .60f : .44f;
            DrawChamber(state, gentle);
            arc.enabled = stage == Stage.Interlock && state.Committed && state.Sequence < 1.12f;
            if (!arc.enabled) return;
            for (int i = 0; i < arc.positionCount; i++)
            {
                float t = i / (arc.positionCount - 1f);
                Vector3 p = Vector3.Lerp(bodies[0].position, bodies[1].position, t);
                p.x += Mathf.Sin(t * Mathf.PI) * (2.81f + (gentle ? 0 : .16f * Mathf.Sin(i * 5f + state.Sequence * 16)));
                arc.SetPosition(i, p + Vector3.back * .21f);
            }
            Paint(arc, new Color(.73f, .79f, 1), 1.62f);
        }

        private Light Light(string label, Color color, Vector3 angle, float intensity)
        {
            var light = Node(root, label, Vector3.zero).gameObject.AddComponent<Light>();
            light.type = LightType.Directional;
            light.color = color;
            light.intensity = intensity;
            light.transform.localRotation = Quaternion.Euler(angle);
            return light;
        }

        private static Material Material(Shader shader, Color color, float shine)
        {
            var material = new Material(shader) { color = color };
            if (material.HasProperty("_Glossiness")) material.SetFloat("_Glossiness", shine);
            if (material.HasProperty("_Metallic")) material.SetFloat("_Metallic", shine * .49f);
            return material;
        }

        private void Paint(Renderer renderer, Color color, float emission)
        {
            props.SetColor("_Color", color);
            props.SetColor("_EmissionColor", color * emission);
            renderer.SetPropertyBlock(props);
        }

        private static Transform Node(Transform parent, string label, Vector3 position)
        {
            var node = new GameObject(label).transform;
            node.SetParent(parent, false);
            node.localPosition = position;
            return node;
        }

        private static Renderer Box(Transform parent, string label, Vector3 at, Vector3 size, Material mat) =>
            Shape(parent, label, at, size, mat, PrimitiveType.Cube);

        private static Renderer Shape(Transform parent, string label, Vector3 at, Vector3 size, Material mat, PrimitiveType type)
        {
            var item = GameObject.CreatePrimitive(type);
            item.name = label;
            item.transform.SetParent(parent, false);
            item.transform.localPosition = at;
            item.transform.localScale = size;
            Object.Destroy(item.GetComponent<Collider>());
            var renderer = item.GetComponent<Renderer>();
            renderer.sharedMaterial = mat;
            return renderer;
        }

        internal void Dispose()
        {
            Object.Destroy(deck);
            Object.Destroy(rim);
            Object.Destroy(navy);
            Object.Destroy(rubber);
            Object.Destroy(brass);
            Object.Destroy(glow);
            Object.Destroy(backing);
            Object.Destroy(enamel);
            foreach (Material material in berthMaterials) Object.Destroy(material);
            foreach (Mesh mesh in berthMeshes.Values) Object.Destroy(mesh);
            Object.Destroy(collarMesh);
        }
    }
}
