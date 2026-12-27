using System.Collections.Generic;
using UnityEngine;

namespace PolarityFacility
{
    public sealed partial class CollapseRun
    {
        private static readonly Color LabIvory = new Color32(196, 206, 205, 255);
        private static readonly Color LabSlate = new Color32(54, 75, 108, 255);
        private static readonly Color LabDark = new Color32(23, 38, 63, 255);
        private static readonly Color LabTeal = new Color32(72, 214, 255, 255);
        private static readonly Color WarmLight = new Color32(255, 233, 186, 255);
        private readonly List<(Light Lamp, Renderer Diffuser)> exitLightBank = new List<(Light, Renderer)>();

        private void BuildExperimentRoom()
        {
            Transform lab = Child("Experiment wing", platforms);
            const float start = CollapseCourse.LabStart - 3;
            const float back = CollapseCourse.LabHalfWidth;
            const float end = -1.1f;
            float length = end - start;
            float center = (start + end) * .5f;
            Tile("Concrete room foundation", lab, center, -.53f, 0, length, 1, LabDark, back * 2 + .34f);
            for (float x = start; x < end; x += 2.45f)
            {
                float width = Mathf.Min(2.45f, end - x);
                if (width < .045f) break;
                foreach (float zEdge in new[] { -1.41f, 4.23f })
                    Tile("Recessed cyan guide", lab, x + width * .5f, .005f, zEdge,
                        width * .81f, .008f, LabTeal, .043f, Surface.Glow);
                for (int lane = 0; lane < 5; lane++)
                {
                    float z = (lane - 2) * 2.82f;
                    Color color = lane == 2 || lane == 3 ? new Color32(92, 119, 151, 255) : LabSlate;
                    Tile("Workshop floor panel", lab, x + width * .5f, -.037f, z, width - .038f, .078f,
                        color, 2.78f, Surface.Plate);
                }
            }
            Tile("Room back panel", lab, center, 3.37f, back + .19f, length, 6.8f, LabDark, .47f);
            Tile("Rear utility sill", lab, center, 1.14f, back + .01f, length, .15f, Shell, .43f);
            Tile("Room entrance wall", lab, start - .12f, 2.94f, 0, .35f, 5.9f, LabDark, back * 2 + .38f);
            Tile("Entry service panel", lab, start + .11f, 1.01f, 2.05f, .07f, 1.75f, Shell, 2.15f);
            Tile("Front skirting", lab, center, .19f, -back + .05f, length, .47f, LabDark, .39f);
            Tile("Front safety line", lab, center, .435f, -back + .052f, length - .12f, .017f, LabTeal, .21f, Surface.Glow);
            Tile("Door approach", lab, end - 1.2f, .007f, 0, 2.4f, .011f, LabSlate, 4.4f, Surface.Plate);
            Tile("Crossing threshold", lab, -.57f, -.12f, 0, 1.12f, .24f, LabSlate, 5.24f, Surface.Plate);
            Tile("Ceiling fixture rail", lab, center, 6.47f, .79f, length, .39f, Shell, .64f);

            for (float x = start + 1f; x < end - 3f; x += 7.5f)
            {
                Tile("Recessed wall lining", lab, x + 2.6f, 3.23f, back - .041f, 5.22f, 3.82f,
                    LabSlate, .14f, Surface.Plate);
                Tile("Room column", lab, x, 3.38f, back - .29f, .27f, 6.65f, LabDark, .57f);
                Tile("Overhead room beam", lab, x, 6.61f, .4f, .34f, .29f, Shell, back * 1.76f);
                Renderer diffuser = BuildMountedLabLight(lab, x + 2.65f);
                Tile("Wall reveal", lab, x + 2.65f, 4.99f, back - .17f, 4.95f, .052f, LabTeal, .045f, Surface.Glow);
                Tile("Floor route dashes", lab, x + 2.65f, .007f, -1.48f, 2.5f, .012f,
                    Gold, .093f, Surface.Plate);
                Light lamp = WorkshopSpot(lab, new Vector3(x + 2.65f, 5.84f, .79f), new Vector3(x + 3.5f, 0, 1.7f),
                    new Color(1, .88f, .73f), 2.6f, 13f, 103);
                if (x > -22) exitLightBank.Add((lamp, diffuser));
            }

            for (int i = 0; i < LabStations.Length; i++)
                BuildRoomStation(lab, i, LabStations[i].X, LabStations[i].Sign);
        }

        private Renderer BuildMountedLabLight(Transform lab, float x)
        {
            Tile("Fixture retaining clamp", lab, x - 1.51f, 6.25f, .79f, .265f, .43f, Shell, .72f);
            Tile("Fixture retaining clamp", lab, x + 1.51f, 6.25f, .79f, .265f, .43f, Shell, .72f);
            Tile("Rail-mounted light housing", lab, x, 6.05f, .79f, 4.48f, .25f, LabDark, .81f);
            return Tile("Inset light diffuser", lab, x, 5.92f, .79f, 4.13f, .055f, WarmLight, .62f, Surface.Glow)
                .GetComponent<Renderer>();
        }

        private void UpdateExitLights()
        {
            float age = phase == Phase.Lab ? -1 : phase == Phase.Run ? TremorDuration : Time.unscaledTime - tremorAt;
            for (int i = 0; i < exitLightBank.Count; i++)
            {
                bool powered = age < .17f + i * .12f;
                var group = exitLightBank[i];
                group.Lamp.enabled = powered;
                group.Diffuser.sharedMaterial = powered ? Tone(WarmLight, Surface.Glow) : Tone(LabDark, Surface.Plate);
            }
        }

        private void BuildLabRail(CollapseCourse.Rail rail)
        {
            float x = (rail.Start + rail.End) * .5f;
            float width = rail.End - rail.Start;
            float depth = CollapseCourse.LabRailHalfWidth * 2;
            Color charge = PoleColor(rail.Charge);
            Tile("Suspended laboratory electrode", platforms, x, rail.Height + .14f, 0,
                width, .28f, Shell, depth, Surface.Plate);
            Tile("Electrode luminous front", platforms, x, rail.Height + .07f, -depth * .5f,
                width - .16f, .075f, charge, .063f, Surface.Glow);
            Tile("Electrode luminous rear", platforms, x, rail.Height + .07f, depth * .5f,
                width - .16f, .075f, charge, .063f, Surface.Glow);
            for (int i = 0; i < 2; i++)
            {
                float hanger = x + (i == 0 ? -.39f : .39f) * width;
                Tile("Electrode insulation", platforms, hanger, rail.Height + .44f, .91f,
                    .36f, .3f, LabIvory, .47f, Surface.Plate);
                Tile("Suspension rod", platforms, hanger, rail.Height + 1.64f, .91f, .11f, 2.35f, LabDark, .12f);
                Label("Electrode charge", rail.Charge > 0 ? "+" : "-", platforms,
                    new Vector3(hanger, rail.Height + .35f, -depth * .5f - .04f), .28f, charge);
            }
        }

        private void BuildRoomStation(Transform lab, int index, float x, string sign)
        {
            Transform equipment = Child(sign, lab);
            equipment.localPosition = new Vector3(x, 0, CollapseCourse.LabBenchDepth);
            Color accent = index == 0 ? LabTeal : index == 1 ? Gold : index == 2 ? Electric : Mint;
            Tile("Bay wall board", equipment, 0, 3.19f, -.12f, 5.65f, 2.13f, LabDark, .15f);
            Tile("Bay field border", equipment, 0, 4.19f, -.23f, 5.6f, .071f, accent, .08f, Surface.Glow);
            Label("Bay title", sign, equipment, new Vector3(0, 3.83f, -.22f), .39f, LabIvory);
            Label("Bay category", index == 0 ? "ELECTROSTATICS" : index == 1 ? "IMPULSE TEST" :
                index == 2 ? "LORENTZ FIELD" : "TWO BODY LAB",
                equipment, new Vector3(0, 3.39f, -.23f), .18f, accent);

            Tile("Instrument workbench", equipment, 0, .49f, .04f, 5.51f, .99f, LabDark, .83f);
            Tile("Enamel worktop", equipment, 0, CollapseCourse.LabBenchTop - .075f, .03f,
                CollapseCourse.LabBenchWidth, .15f, LabIvory, .91f, Surface.Plate);
            for (int i = 0; i < 4; i++)
            {
                float drawerX = (i - 1.5f) * 1.22f;
                Tile("Bench drawer face", equipment, drawerX, .55f, -.42f, 1.15f, .56f, Shell, .068f);
                Tile("Pull handle", equipment, drawerX, .7f, -.46f, .47f, .055f, LabIvory, .085f);
            }
            Tile("Instrument panel housing", equipment, 1.85f, 1.48f, -.1f, 1.17f, .78f, Frame, .3f);
            Tile("Instrument LCD bezel", equipment, 1.85f, 1.58f, -.26f, 1.01f, .4f, LabDark, .07f);
            for (int i = 0; i < 4; i++)
                Tile("Live signal band", equipment, 1.59f + .16f * i, 1.52f + .019f * i, -.31f,
                    .085f, .125f + .03f * i, accent, .016f, Surface.Glow);
            Tile("Status LED", equipment, 2.18f, 1.24f, -.3f, .08f, .055f, Mint, .026f, Surface.Glow);
            BuildBenchApparatus(equipment, index, accent);

            Tile("Interaction mat", lab, x, .0135f, 3.96f, 4.75f, .013f, LabDark, 2.6f, Surface.Plate);
            Tile("Interaction mat edge", lab, x, .025f, 2.68f, 4.74f, .015f, accent, .064f, Surface.Glow);
            Tile("Interaction mat edge", lab, x, .023f, 5.24f, 4.74f, .015f, accent, .064f, Surface.Glow);
            WorkshopSpot(equipment, new Vector3(-.5f, 5.2f, -1.05f), new Vector3(0, 1, -.9f),
                new Color(.57f, .86f, 1), 1.2f, 7.8f, 91);
        }

        private void BuildBenchApparatus(Transform equipment, int index, Color accent)
        {
            Tile("Apparatus frame", equipment, -.77f, 1.22f, -.01f, 2.34f, .24f, Frame, .65f);
            if (index == 0 || index == 3)
            {
                for (int i = 0; i < 2; i++)
                {
                    float x = -1.41f + i * 1.16f;
                    Shape(PrimitiveType.Cylinder, "Electrode mount", equipment, new Vector3(x, 1.45f, -.09f),
                        new Vector3(.59f, .22f, .59f), Shell);
                    Shape(PrimitiveType.Sphere, "Electrostatic sample", equipment, new Vector3(x, 1.84f, -.09f),
                        Vector3.one * .58f, i == 0 ? Positive : Negative, Surface.Core);
                }
                return;
            }
            if (index == 1)
            {
                for (int i = 0; i < 6; i++)
                    Shape(PrimitiveType.Cylinder, "Capacitor ceramic collar", equipment, new Vector3(-1.68f + i * .35f, 1.59f, -.09f),
                        new Vector3(.36f, .34f + .06f * (i % 2), .36f), LabIvory, Surface.Plate);
                Tile("Capacitor live link", equipment, -.82f, 1.57f, -.285f, 1.81f, .075f, accent, .04f, Surface.Glow);
                return;
            }
            for (int i = 0; i < 4; i++)
            {
                float x = -1.61f + i * .56f;
                Tile("Induction coil upright", equipment, x, 1.73f, -.11f, .16f, .84f, Shell, .36f);
                Tile("Induction coil indicator", equipment, x, 1.88f, -.31f, .12f, .37f,
                    i % 2 == 0 ? Electric : Magnetic, .04f, Surface.Glow);
            }
        }

        private void BuildLabExit()
        {
            float width = CollapseCourse.LabDoorFrameThickness;
            float halfDepth = CollapseCourse.LabDoorOpening;
            float flank = CollapseCourse.LabHalfWidth - halfDepth;
            float flankCenter = halfDepth + flank * .5f;
            Tile("Isolation bulkhead left", platforms, CollapseCourse.LabDoorX, 2.48f, -flankCenter,
                width, 5.14f, LabDark, flank);
            Tile("Isolation bulkhead right", platforms, CollapseCourse.LabDoorX, 2.48f, flankCenter,
                width, 5.14f, LabDark, flank);
            Tile("Isolation frame lintel", platforms, CollapseCourse.LabDoorX, 5.1f, 0, .91f, .58f, Shell, 14.35f);
            Tile("Lift gate", door, 0, 0, 0, .53f, CollapseCourse.LabDoorHeight, Shell, halfDepth * 2);
            for (float z = -2.4f; z < 2.6f; z += .88f)
                Tile("Gate plate reinforcing rib", door, -.3f, -.02f, z, .12f, 4.45f, Frame, .115f);
            Tile("Gate light", door, -.36f, .12f, 0, .06f, .115f, Gold, 5.21f, Surface.Glow);
            Tile("Exit marker", platforms, -1.55f, 4.49f, -2.5f, .13f, .13f, LabTeal, .66f, Surface.Glow);
            Tile("Exit marker", platforms, -1.55f, 4.49f, 2.5f, .13f, .13f, LabTeal, .66f, Surface.Glow);
            Label("Isolation designation", "ISOLATION", platforms, new Vector3(-1.66f, 4.37f, -3.2f), .48f, LabTeal);
        }
    }
}
