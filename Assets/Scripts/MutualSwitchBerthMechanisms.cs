using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using static PolarityFacility.MutualSwitchCourse;

namespace PolarityFacility
{
    internal sealed partial class MutualSwitchArt
    {
        private sealed class BerthLane
        {
            internal Surface Surface;
            internal Transform PadRing, PadContact, BridgeNose, ArrivalCollar;
            internal readonly Transform[] Sections = new Transform[3], Jaws = new Transform[2];
            internal readonly List<Transform> Treads = new List<Transform>();
            internal readonly List<Renderer> Feed = new List<Renderer>(), Arrival = new List<Renderer>();
            internal Renderer PadLamp, NoseLamp, LatchLamp, SafeLamp, Laser, Lens, Sensor;
        }

        private void BuildBerthFloor(Surface floor, Position pad)
        {
            float x = (floor.Start + floor.End) / 2;
            float length = floor.End - floor.Start;
            float y = floor.Height;
            float z = LaneDepth(floor.Lane);
            bool hasPad = pad.X > floor.Start && pad.X < floor.End;
            bool threshold = floor.Lane == 1 && Mathf.Approximately(y, IntroStep);
            float trough = hasPad ? .22f : .075f;
            BeveledPart(paths, "Box girder", new Vector3(x, y - .42f, z), new Vector3(length, .65f, BerthDeckDepth - .14f), berthFrame);
            DeckLights(paths, floor.Start, floor.End, y - .15f, z - 1.59f);
            if (hasPad)
            {
                float cut = PadHalfWidth + .14f;
                FloorSkin(floor.Start, pad.X - cut, y, z, BerthDeckDepth, trough, berthDeck);
                FloorSkin(pad.X + cut, floor.End, y, z, BerthDeckDepth, trough, berthDeck);
                foreach (float side in new[] { -1f, 1f })
                    FloorSkin(pad.X - cut, pad.X + cut, y, z + side * 1.405f, .39f, trough, berthDeck);
            }
            else FloorSkin(floor.Start, floor.End, y, z, BerthDeckDepth, trough, threshold ? berthTrim : berthDeck);

            foreach (float side in new[] { -1f, 1f })
            {
                float edge = z + side * 1.49f;
                BeveledPart(paths, "Exposed flange", new Vector3(x, y - .15f, edge), new Vector3(length, .16f, .17f), berthTrim);
                for (float rib = floor.Start + .4f; rib < floor.End - .09f; rib += 1.8f)
                    BeveledPart(paths, "Girder stiffener", new Vector3(rib, y - .45f, edge), new Vector3(.15f, .55f, .21f), berthTrim, .023f);
            }

            for (float seam = floor.Start + 1.6f; seam < floor.End - .05f; seam += 1.6f)
                if (!hasPad || Mathf.Abs(seam - pad.X) > PadHalfWidth + .19f)
                    Box(paths, "Recessed deck join", new Vector3(seam, y + .002f, z), new Vector3(.025f, .006f, 3.03f), berthShadow);
            if (threshold)
            {
                for (int i = 0; i < 4; i++)
                    Box(paths, "Flush anti-slip tread", new Vector3(floor.Start + .14f + .22f * i, y + .004f, z),
                        new Vector3(.041f, .008f, 2.81f), berthShadow);
            }

            bool bank = floor.Start == 17;
            bool departure = floor.End == 8;
            if (!bank && !departure) return;
            for (int i = 0; i < 5; i++)
            {
                float markX = bank ? floor.Start + .37f : floor.End - .37f;
                Box(paths, "Approach chevron", new Vector3(markX, y + .006f, z + (i - 2) * .57f),
                    new Vector3(.090f, .012f, .36f), berthCopper).transform.localRotation = Quaternion.Euler(0, 34, 0);
            }
        }

        private void FloorSkin(float start, float end, float y, float z, float depth, float thickness, Material material)
        {
            var skin = Box(paths, "Load-bearing walking surface", new Vector3((start + end) * .5f, y - thickness * .5f, z),
                new Vector3(end - start, thickness, depth), material);
            skin.receiveShadows = true;
        }

        private void BuildBerthPad(int lane, Position pad)
        {
            BerthLane rig = berthLanes[lane];
            var housing = Node(machinery, "Recessed power plate " + (lane == 0 ? "A" : "B"), RoomPoint(lane, pad.X, pad.Y));
            BeveledPart(housing, "Recess housing", new Vector3(0, -.21f, 0), new Vector3(2.67f, .15f, 2.42f), berthShadow);
            BeveledPart(housing, "Level contact island", new Vector3(0, -.041f, 0), new Vector3(2.22f, .082f, 1.69f), berthTrim, .017f);
            for (int i = 0; i <= lane; i++)
                Box(housing, "Identity groove", new Vector3((i - lane * .5f) * .28f, .001f, 0),
                    new Vector3(lane == 0 ? .16f : .105f, .003f, 1.46f), berthShadow);
            rig.PadRing = Node(housing, "Traveling pressure yoke", Vector3.zero);
            foreach (float side in new[] { -1f, 1f })
            {
                BeveledPart(rig.PadRing, "Yoke long side", new Vector3(0, -.018f, side * 1.065f), new Vector3(2.58f, .12f, .24f), berthCopper, .024f);
                BeveledPart(rig.PadRing, "Yoke short side", new Vector3(side * 1.235f, -.018f, 0), new Vector3(.16f, .12f, 1.92f), berthCopper, .024f);
            }
            rig.PadContact = Node(rig.PadRing, "Moving contact blade", new Vector3(0, -.075f, -1.32f));
            BeveledPart(rig.PadContact, "Contact blade", Vector3.zero, new Vector3(1.55f, .13f, .18f), berthTrim, .025f);
            BeveledPart(housing, "Fixed copper contact", new Vector3(0, -.29f, -1.38f), new Vector3(1.78f, .12f, .34f), berthCopper, .025f);
            rig.PadLamp = Fixture(housing, "Circuit pilot", new Vector3(0, -.25f, -1.583f),
                new Vector3(1.47f, .10f, .055f), Color.gray, 0);
        }

        private void BuildBerthBridge(Surface surface, Position source)
        {
            BerthLane rig = berthLanes[surface.Lane];
            rig.Surface = surface;
            rig.Treads.Clear();
            float z = LaneDepth(surface.Lane);
            var guide = Node(paths, "Nested bridge rails", RoomPoint(surface.Lane, surface.Start, surface.Height));
            BeveledPart(guide, "Fixed bridge cassette", new Vector3(-1.48f, -.58f, 0), new Vector3(3.1f, .72f, 2.99f), berthShadow, .065f);
            foreach (float side in new[] { -1f, 1f })
                BeveledPart(guide, "Fixed brass slide bearing", new Vector3(-.13f, -.41f, side * 1.27f),
                    new Vector3(.37f, .59f, .40f), berthCopper, .04f);
            for (int i = 0; i < rig.Sections.Length; i++)
            {
                Transform section = Node(guide, "Rigid telescoping section " + (i + 1), Vector3.zero);
                rig.Sections[i] = section;
                foreach (float side in new[] { -1f, 1f })
                {
                    float railEdge = side * (1.57f - i * .092f);
                    BeveledPart(section, "Nested load rail", new Vector3(-1.57f, -.39f - i * .065f, railEdge),
                        new Vector3(3.18f, .29f - i * .025f, .145f), i % 2 == 0 ? berthTrim : berthCopper, .027f);
                    BeveledPart(section, "Fixed rail shoe", new Vector3(-.10f, -.45f - i * .065f, railEdge),
                        new Vector3(.24f, .32f, .182f), berthCopper, .025f);
                }
                BeveledPart(section, "Rail cross-tie", new Vector3(-.33f, -.4f - i * .05f, 0),
                    new Vector3(.23f, .20f, 2.45f - i * .28f), berthFrame);
            }
            rig.BridgeNose = Node(guide, "Traveling head at the support edge", Vector3.zero);
            BeveledPart(rig.BridgeNose, "Bridge head", new Vector3(-.145f, -.171f, 0),
                new Vector3(.29f, .342f, 2.88f), berthCopper, .034f);
            rig.NoseLamp = Fixture(rig.BridgeNose, "Head state lamp", new Vector3(-.135f, -.12f, -1.492f),
                new Vector3(.24f, .235f, .058f), Color.gray, 0);
            for (int i = 0; i < 22; i++)
            {
                var tread = BeveledPart(guide, "Rigid bridge tread", Vector3.zero,
                    new Vector3(.39f, .135f, 2.73f), i % 4 == 3 ? berthTrim : berthDeck, .019f);
                tread.receiveShadows = true;
                rig.Treads.Add(tread.transform);
            }
            var bank = Node(machinery, "Far-bank receiver and lock", RoomPoint(surface.Lane, surface.End, surface.Height));
            BeveledPart(bank, "Receiver case", new Vector3(.32f, -.42f, 0), new Vector3(.64f, .73f, 3.32f), berthFrame, .052f);
            foreach (float side in new[] { -1f, 1f })
            {
                Transform jaw = Node(bank, "Sliding receiver jaw", new Vector3(.05f, -.22f, side * 1.5f));
                rig.Jaws[side < 0 ? 0 : 1] = jaw;
                BeveledPart(jaw, "Jaw block", new Vector3(-.12f, -.042f, 0), new Vector3(.59f, .28f, .22f), berthCopper, .038f);
                BeveledPart(jaw, "Jaw inner tooth", new Vector3(-.31f, -.025f, side * -.08f), new Vector3(.19f, .24f, .20f), berthTrim);
            }
            rig.LatchLamp = Fixture(bank, "Mechanical latch pilot", new Vector3(.26f, -.34f, -1.695f),
                new Vector3(.28f, .23f, .055f), Color.gray, 0);
            rig.SafeLamp = Fixture(bank, "Permanent-bank indicator", new Vector3(1.04f, -.081f, -1.605f),
                new Vector3(1.28f, .12f, .053f), Color.gray, 0);
            BuildBerthFeed(surface, source, z);
        }

        private void BuildBerthFeed(Surface bridge, Position source, float z)
        {
            BerthLane from = berthLanes[bridge.Source];
            from.Feed.Clear();
            float sourceZ = LaneDepth(bridge.Source);
            float turn = bridge.Source == 0 ? sourceZ - 1.88f : 5.35f;
            float bayX = bridge.Start - .44f;
            float padY = source.Y - .32f;
            Vector3 padPort = new Vector3(source.X, padY, sourceZ - 1.62f);
            Vector3 firstBend = new Vector3(source.X, padY, turn);
            if (bridge.Source == 1)
            {
                Vector3 underPad = new Vector3(source.X, -1.02f, sourceZ - 1.62f);
                Vector3 underRoute = new Vector3(source.X, -1.02f, turn);
                AddConduit(from, padPort, underPad);
                AddConduit(from, underPad, underRoute);
                AddConduit(from, underRoute, firstBend);
            }
            else AddConduit(from, padPort, firstBend);
            Vector3 turnAtBay = new Vector3(bayX, padY, turn);
            Vector3 bayHeight = new Vector3(bayX, bridge.Height - .42f, turn);
            Vector3 bridgePort = new Vector3(bayX, bridge.Height - .42f, z + 1.40f);
            AddConduit(from, firstBend, turnAtBay);
            AddConduit(from, turnAtBay, bayHeight);
            AddConduit(from, bayHeight, bridgePort);
            foreach (Vector3 p in new[] { firstBend, turnAtBay, bayHeight, bridgePort })
                BeveledPart(wiring, "Copper junction collar", p, new Vector3(.25f, .25f, .25f), berthCopper, .045f);
        }

        private void AddConduit(BerthLane lane, Vector3 start, Vector3 finish)
        {
            Vector3 delta = finish - start;
            Transform tube = Node(wiring, "Tethered bus conduit", (start + finish) * .5f);
            tube.localRotation = Quaternion.LookRotation(delta);
            Box(tube, "Cable jacket", Vector3.zero, new Vector3(.127f, .127f, delta.magnitude), berthShadow);
            int segments = Mathf.CeilToInt(delta.magnitude / 1.15f);
            float pitch = delta.magnitude / segments;
            for (int i = 0; i < segments; i++)
                lane.Feed.Add(Fixture(tube, "Conduit witness window",
                    new Vector3(0, 0, (i + .5f) * pitch - delta.magnitude * .5f),
                    new Vector3(.137f, .137f, pitch * .68f), Color.gray, 0));
        }

        private void BuildBerthLaser(int lane, float x)
        {
            BerthLane rig = berthLanes[lane];
            var laser = Node(machinery, "Opposed laser emitter and receiver", RoomPoint(lane, x, Base(lane)));
            foreach (float z in new[] { -1.48f, 1.48f })
            {
                BeveledPart(laser, "Laser mount bolted to deck", new Vector3(0, -.13f, z), new Vector3(.55f, .31f, .35f), berthFrame);
                BeveledPart(laser, "Laser pylon", new Vector3(0, .215f, z), new Vector3(.22f, .49f, .24f), berthCopper);
                for (int i = 0; i < 4; i++)
                    Box(laser, "Hazard height gauge", new Vector3(-.121f, .13f + i * .10f, z), new Vector3(.016f, .026f, .13f), berthTrim);
            }
            rig.Lens = Fixture(laser, "Emitter warning lens", new Vector3(0, .46f, -1.611f), new Vector3(.13f, .115f, .036f), Danger, 1);
            Fixture(laser, "Receiver aperture", new Vector3(0, .46f, 1.333f), new Vector3(.14f, .10f, .036f), Danger, .75f);
            rig.Laser = Fixture(laser, "Live crossing beam", new Vector3(0, .46f, 0), new Vector3(.036f, .038f, 2.67f), Danger, 1.46f);
            var halo = Shape(laser, "Soft beam envelope", new Vector3(0, .46f, 0), new Vector3(2.67f, .13f, 1),
                berthSignal, PrimitiveType.Quad);
            halo.transform.localRotation = Quaternion.Euler(0, 90, 0);
            halo.shadowCastingMode = ShadowCastingMode.Off;
            Paint(halo, new Color(Danger.r, Danger.g, Danger.b, .38f), 0);
        }

        private void BuildArrivalGate(int lane)
        {
            BerthLane rig = berthLanes[lane];
            rig.Arrival.Clear();
            var gate = Node(machinery, "Freight transfer portal", RoomPoint(lane, 30.66f, Base(lane)));
            Box(paths, "29.2 m arrival sensor inlay", RoomPoint(lane, 29.2f, Base(lane) + .007f),
                new Vector3(.16f, .014f, 2.96f), berthCopper);
            rig.Sensor = Fixture(paths, "Arrival sensor active edge", RoomPoint(lane, 29.2f, Base(lane) + .012f),
                new Vector3(.045f, .014f, 2.9f), Color.gray, 0);
            foreach (float z in new[] { -1.40f, 1.40f })
            {
                BeveledPart(gate, "Freight jamb", new Vector3(0, 1.18f, z), new Vector3(.78f, 2.68f, .43f), berthFrame, .059f);
                BeveledPart(gate, "Guide registration plate", new Vector3(-.42f, 1.13f, z), new Vector3(.085f, 1.56f, .23f), berthTrim);
                rig.Arrival.Add(Fixture(gate, "Portal status strip", new Vector3(-.47f, 1.34f, z), new Vector3(.052f, .94f, .098f), Color.gray, 0));
                Brace(machinery, "Portal lift guide", RoomPoint(lane, 30.66f, Base(lane) - .3f) + Vector3.forward * z,
                    new Vector3(34.7f, Base(lane) - .3f, 7.8f), .33f, berthFrame);
            }
            BeveledPart(gate, "Portal overhead carriage", new Vector3(0, 2.54f, 0), new Vector3(.95f, .46f, 3.28f), berthTrim, .062f);
            rig.ArrivalCollar = Node(gate, "Sliding lift coupling", new Vector3(.35f, 2.38f, 0));
            BeveledPart(rig.ArrivalCollar, "Coupling counterbar", Vector3.zero, new Vector3(.47f, .23f, 2.46f), berthCopper);
            rig.Arrival.Add(Fixture(rig.ArrivalCollar, "Coupling indicator", new Vector3(-.25f, 0, 0), new Vector3(.046f, .088f, 1.81f), Color.gray, 0));
        }

        private void DrawBerth(MutualSwitchCourse state, bool gentle)
        {
            if (!Mathf.Approximately(berthAspect, View.aspect)) FrameBerth();
            for (int lane = 0; lane < 2; lane++)
            {
                BerthLane rig = berthLanes[lane];
                Ball ball = state.Balls[lane];
                Switch power = state.Switches[lane];
                float squash = Mathf.Clamp01(ball.Held / ChargeTime);
                float scaleY = Mathf.Lerp(1, .83f, squash);
                float x = state.Committed ? Mathf.Lerp(ball.X, 31.37f, Mathf.SmoothStep(0, 1, state.Sequence / .64f)) : ball.X;
                berthActors[lane].localPosition = RoomPoint(lane, x, ball.Y + Radius * scaleY);
                berthActors[lane].localScale = new Vector3(1 + squash * .11f, scaleY, 1 + squash * .11f);
                berthRoll[lane].localRotation = Quaternion.Euler(0, 0, ball.Roll);
                Color charge = ball.VisibleCharge > 0 ? Positive : Negative;
                coreLights[lane].color = charge;
                props.Clear();
                props.SetColor("_Color", charge);
                props.SetFloat("_EmissionGain", .83f + squash * .14f);
                berthCore[lane].SetPropertyBlock(props);
                props.Clear();
                Transform tag = berthTags[lane];
                tag.SetPositionAndRotation(berthActors[lane].position + View.transform.up * .76f - View.transform.forward * .39f,
                    View.transform.rotation);
                string sign = ball.VisibleCharge > 0 ? "+" : "−";
                berthText[lane].text = (lane == 0 ? "A " : "B ") + sign;
                berthText[lane].color = Color.Lerp(charge, Color.white, .74f);

                Color circuit = lane == 0 ? ControlAmber : CurrentCyan;
                rig.PadRing.localPosition = Vector3.down * (.135f * power.Travel);
                Paint(rig.PadLamp, power.Powered ? circuit : Dim, power.Powered ? 1.08f : .015f);
                for (int i = 0; i < rig.Feed.Count; i++)
                {
                    float wave = gentle ? .52f : Mathf.Pow(Mathf.Repeat(Time.unscaledTime * 1.44f - i * .105f, 1), 3f);
                    Paint(rig.Feed[i], power.Powered ? circuit : Dim, power.Powered ? .38f + wave * .92f : .015f);
                }

                float travel = state.Travel[lane];
                bool locked = travel >= 1;
                bool withdraw = !state.Switches[rig.Surface.Source].Powered && travel > 0;
                bool lost = state.Failure == Fault.WithdrawnBridge && (state.FailedLane == lane || state.FailedLane < 0);
                DrawBerthBridge(rig, travel, locked);
                Color bridgeSignal = withdraw || lost ? Danger : locked ? ReadyGreen : ControlAmber;
                Paint(rig.NoseLamp, bridgeSignal, travel > 0 ? .95f : .15f);
                Paint(rig.LatchLamp, bridgeSignal, locked ? .97f : .28f);
                bool safe = state.OnFarBank(rig.Surface);
                Paint(rig.SafeLamp, safe ? ReadyGreen : lost ? Danger : Dim, safe || lost ? 1.02f : .02f);
                bool arrived = state.Ready(lane);
                Paint(rig.Sensor, arrived ? ReadyGreen : CurrentCyan, arrived ? .97f : .36f);
                foreach (Renderer lamp in rig.Arrival)
                    Paint(lamp, arrived ? ReadyGreen : Dim, arrived ? .97f : .04f);
                rig.ArrivalCollar.localPosition = new Vector3(.35f, 2.38f - Mathf.SmoothStep(0, .27f, state.Sequence / .45f), 0);
            }
        }

        private static void DrawBerthBridge(BerthLane rig, float travel, bool locked)
        {
            float tip = rig.Surface.Tip(travel) - rig.Surface.Start;
            rig.BridgeNose.localPosition = Vector3.right * tip;
            for (int i = 0; i < rig.Sections.Length; i++)
                rig.Sections[i].localPosition = Vector3.right * (tip * (i + 1) / rig.Sections.Length - .013f);
            for (int i = 0; i < rig.Treads.Count; i++)
            {
                float x = tip - .49f - i * .411f;
                Transform tread = rig.Treads[i];
                tread.gameObject.SetActive(x >= -.02f);
                tread.localPosition = new Vector3(x, -.0675f, 0);
            }
            for (int i = 0; i < rig.Jaws.Length; i++)
                rig.Jaws[i].localPosition = new Vector3(.05f, -.22f, (i == 0 ? -1 : 1) * (locked ? 1.37f : 1.56f));
        }
    }
}
