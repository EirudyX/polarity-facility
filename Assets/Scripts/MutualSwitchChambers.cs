using System.Collections.Generic;
using UnityEngine;
using static PolarityFacility.MutualSwitchCourse;

namespace PolarityFacility
{
    internal sealed partial class MutualSwitchArt
    {
        private sealed class Extendable
        {
            internal readonly Surface Geometry;
            private readonly Transform root, deck, head;
            private readonly Renderer[] ribs;

            internal Extendable(Transform root, Transform deck, Transform head, Renderer[] ribs, Surface geometry)
            {
                this.root = root;
                this.deck = deck;
                this.head = head;
                this.ribs = ribs;
                Geometry = geometry;
            }

            internal void Draw(float travel)
            {
                root.gameObject.SetActive(travel > 0f);
                deck.localScale = new Vector3(travel, 1, 1);
                float reach = Geometry.Tip(travel) - Geometry.Start;
                head.localPosition = Vector3.right * reach;
                head.localScale = new Vector3(Mathf.Min(1, reach / .235f), 1, 1);
                foreach (Renderer rib in ribs) rib.enabled = rib.transform.localPosition.x + .024f < reach;
            }
        }

        private readonly List<(Renderer Light, int Bank)> chamberLamps = new List<(Renderer, int)>();
        private readonly Renderer[] contactPilot = new Renderer[2];
        private readonly Renderer[] receiverNotches = new Renderer[2];
        private Renderer doorReveal;
        private Transform doorRotor;

        private void BuildChamber(Stage stage)
        {
            chamberLamps.Clear();
            doorReveal = null;
            doorRotor = null;
            System.Array.Clear(contactPilot, 0, contactPilot.Length);
            System.Array.Clear(receiverNotches, 0, receiverNotches.Length);

            Box(room, "Dark set wall", new Vector3(16, 4.05f, 7.6f), new Vector3(58f, 28f, .52f), navy);
            Box(room, "Slab above the control room", new Vector3(16, 10.18f, 4.55f), new Vector3(39f, .83f, 5.4f), rubber);
            Box(room, "Service trench casing", new Vector3(16, -1.84f, 4.38f), new Vector3(37.65f, .72f, 4.3f), navy);
            Box(room, "Recessed conduit main", new Vector3(16, 4.15f, 5.94f), new Vector3(38f, .19f, .36f), backing);
            Box(room, "Overhead power rail", new Vector3(16, 9.7f, 3.65f), new Vector3(37.4f, .25f, .50f), deck);
            Box(room, "Underfloor pipe", new Vector3(16, -1.34f, 3.63f), new Vector3(37.4f, .23f, .40f), deck);
            for (int i = 0; i < 5; i++)
            {
                float x = -1.8f + i * 8.9f;
                Box(room, "Deep shaft rib", new Vector3(x, 3.8f, 6.45f), new Vector3(.62f, 17.3f, .96f), backing);
                Box(room, "Shallow shaft column", new Vector3(x + .42f, 4.12f, 5.54f), new Vector3(.28f, 14f, 1.1f), navy);
                if (stage == Stage.Interlock && i >= 3) continue;
                var pocket = Node(room, "Maintenance niche", new Vector3(x + 4.2f, 4.7f, 5.93f));
                Box(pocket, "Niche frame", Vector3.zero, new Vector3(5.65f, 1.49f, .72f), backing);
                Box(pocket, "Niche backing", new Vector3(0, 0, -.385f), new Vector3(5.32f, 1.17f, .08f), navy);
                for (int brace = -1; brace <= 1; brace += 2)
                    Brace(pocket, "Channel diagonal", new Vector3(brace * 2.5f, -.45f, -.46f),
                        new Vector3(brace * 1.34f, .45f, -.46f), .18f, deck);
                Box(pocket, "Inspection sill", new Vector3(0, -.59f, -.51f), new Vector3(5.06f, .08f, .26f), deck);

                float lightX = x + 3.25f;
                Box(room, "Fixed light fixture", new Vector3(lightX, 9.39f, 3.14f), new Vector3(2.48f, .23f, .47f), deck);
                Renderer light = Box(room, "Recessed light strip", new Vector3(lightX, 9.32f, 2.878f),
                    new Vector3(2.25f, .08f, .06f), glow);
                if (stage == Stage.Receiver) chamberLamps.Add((light, i < 2 ? 1 : 3));
                else Paint(light, i % 2 == 0 ? Amber : Dim, i % 2 == 0 ? .33f : .08f);
            }
            foreach (int side in new[] { -1, 1 })
            {
                float x = 16f + side * 16.72f;
                Box(room, "Foreground frame end", new Vector3(x, 4.23f, -.89f), new Vector3(.45f, 15.6f, 1.08f), rubber);
                for (int tier = 0; tier < 2; tier++)
                {
                    float y = Base(tier);
                    Box(room, "Frame collar", new Vector3(x, y + .18f, -.88f), new Vector3(.66f, .47f, 1.27f), deck);
                    Paint(Box(room, "Frame position marker", new Vector3(x, y + .18f, -1.55f),
                        new Vector3(.18f, .18f, .05f), glow), Amber, .18f);
                }
            }

            switch (stage)
            {
                case Stage.Exchange:
                    BehindRelay(2.25f, 2.55f);
                    BehindRelay(25.85f, 3.8f);
                    Box(room, "Crossing gantry tie", new Vector3(14.4f, 1.95f, 5.2f), new Vector3(8.1f, .21f, .76f), backing);
                    break;
                case Stage.Alternating:
                    BehindRelay(3.65f, 2.35f);
                    BehindRelay(20.3f, 4.68f);
                    Brace(room, "Coil main conduit", new Vector3(5.2f, 2.54f, 5.4f), new Vector3(12.6f, 9.15f, 5.4f), .30f, deck);
                    break;
                case Stage.Interlock:
                    BehindRelay(8.2f, 3.52f);
                    break;
                case Stage.Receiver:
                    BuildFacilitySilhouettes();
                    break;
            }
        }

        private void BehindRelay(float x, float y)
        {
            Box(room, "Relay mounting frame", new Vector3(x, y, 5.0f), new Vector3(2.7f, 3.25f, 1.41f), backing);
            Box(room, "Relay interior", new Vector3(x, y, 4.23f), new Vector3(2.32f, 2.9f, .14f), navy);
            for (int terminal = -1; terminal <= 1; terminal++)
            {
                float offset = terminal * .68f;
                var coil = Shape(room, "Relay insulator", new Vector3(x + offset, y, 4.03f),
                    new Vector3(.44f, 1.08f, .43f), deck, PrimitiveType.Cylinder);
                coil.transform.localRotation = Quaternion.Euler(0, 0, 90);
                for (int joint = -1; joint <= 1; joint++)
                    Paint(Box(room, "Recess terminal", new Vector3(x + offset, y + .51f * joint, 3.67f),
                        new Vector3(.19f, .17f, .06f), glow), Dim, .15f);
            }
        }

        private void BuildInterlock()
        {
            float center = Upper * .5f + 1.62f;
            float span = Upper + 3.25f;
            Box(room, "Dual lock recess", new Vector3(29.3f, center, 3.73f), new Vector3(4.2f, span, .65f), rubber);
            foreach (float x in new[] { 27.4f, 31.25f })
                Box(room, "Door buttress", new Vector3(x, center, 2.66f), new Vector3(.44f, span - .17f, 1.15f), deck);
            doorReveal = Box(room, "Warm breach beyond interlock", new Vector3(29.3f, center, 3.27f),
                new Vector3(1f, span - .85f, .09f), glow);
            doorRotor = Node(room, "Common gate mechanical shaft", new Vector3(29, center, 1.73f));
            var wheel = Shape(doorRotor, "Interlock rotor", Vector3.zero, new Vector3(.82f, .13f, .82f), brass, PrimitiveType.Cylinder);
            wheel.transform.localRotation = Quaternion.Euler(90, 0, 0);
            for (int i = 0; i < 2; i++)
            {
                float y = center + (i * 2 - 1) * .54f;
                Box(room, "Opposite contact collar", new Vector3(29f, y, 1.65f), new Vector3(.33f, .31f, .27f), deck);
                contactPilot[i] = Box(room, "Opposite contact pin", new Vector3(29f, y, 1.49f),
                    new Vector3(.20f, .19f, .04f), glow);
            }
        }

        private void BuildFacilitySilhouettes()
        {
            // Main receiver looks back at the service shaft, the parked pod and the original laboratory.
            foreach (int side in new[] { -1, 1 })
            {
                float x = 11.6f + side * 4.4f;
                Box(room, "Service shaft tower", new Vector3(x, 3.48f, 5.52f), new Vector3(1.37f, 13.6f, .76f), backing);
                for (int floor = 0; floor < 4; floor++)
                    chamberLamps.Add((Box(room, "Shaft window", new Vector3(x, .21f + floor * 2.15f, 5.06f),
                        new Vector3(.72f, .21f, .13f), glow), 1));
            }
            Box(room, "Detached pod docking apron", new Vector3(8.45f, 2.11f, 4.53f), new Vector3(9.4f, .52f, 2f), deck);
            Box(room, "Landed pod silhouette", new Vector3(8.3f, 2.58f, 4.51f), new Vector3(5.62f, .64f, 1.63f), rubber);
            for (int side = -1; side <= 1; side += 2)
            {
                Box(room, "Pod nacelle", new Vector3(8.3f + side * 2.02f, 2.18f, 3.83f), new Vector3(1.18f, .43f, .53f), backing);
                chamberLamps.Add((Box(room, "Pod running lamp", new Vector3(8.3f + side * 2.12f, 2.20f, 3.52f),
                    new Vector3(.46f, .084f, .06f), glow), 2));
            }
            Box(room, "Far laboratory window frame", new Vector3(26.4f, 6.35f, 6.08f), new Vector3(9.73f, 3.17f, 1.15f), backing);
            Box(room, "Dark laboratory glass", new Vector3(26.4f, 6.35f, 5.47f), new Vector3(9.14f, 2.71f, .12f), navy);
            for (int bay = -2; bay <= 2; bay++)
            {
                float x = 26.4f + bay * 1.78f;
                Box(room, "Lab bench silhouette", new Vector3(x, 5.31f, 5.33f), new Vector3(1.42f, .23f, .22f), deck);
                Box(room, "Window mullion", new Vector3(x - .84f, 6.35f, 5.32f), new Vector3(.07f, 2.83f, .15f), rubber);
                chamberLamps.Add((Box(room, "Lab interior lamp", new Vector3(x, 7.33f, 5.34f),
                    new Vector3(1.22f, .073f, .057f), glow), 3));
            }
        }

        private void DrawChamber(MutualSwitchCourse state, bool gentle)
        {
            if (doorReveal != null)
            {
                float openness = state.Committed ? Mathf.SmoothStep(0, 1, (state.Sequence - .33f) / .62f) : 0;
                doorReveal.enabled = openness > 0;
                doorReveal.transform.localScale = new Vector3(2.8f * openness, Upper + 2.40f, .09f);
                Paint(doorReveal, Amber, .35f + openness * .75f);
                doorRotor.localRotation = Quaternion.Euler(0, 0, openness * 52f);
                for (int i = 0; i < contactPilot.Length; i++)
                {
                    bool enabled = state.Switches[1 - i].Powered || state.Committed;
                    Paint(contactPilot[i], enabled ? Mint : Dim, enabled ? .95f : .06f);
                }
            }
            if (state.Current != Stage.Receiver) return;
            for (int i = 0; i < receiverNotches.Length; i++)
            {
                bool enabled = state.Switches[i].Powered || state.Committed;
                Paint(receiverNotches[i], enabled ? Mint : Dim, enabled ? .88f : .08f);
            }
            foreach (var lamp in chamberLamps)
            {
                float age = state.Sequence - BankStarts[lamp.Bank];
                float strength = Mathf.SmoothStep(0, 1, age * (gentle ? 1.7f : 3.5f));
                Paint(lamp.Light, Color.Lerp(Dim, lamp.Bank == 3 ? Amber : Mint, strength), .08f + strength * .77f);
            }
        }

        private static void Brace(Transform parent, string name, Vector3 from, Vector3 to, float width, Material material)
        {
            Vector3 delta = to - from;
            var beam = Box(parent, name, (from + to) * .5f, new Vector3(width, width, delta.magnitude), material);
            beam.transform.localRotation = Quaternion.LookRotation(delta);
        }
    }
}
