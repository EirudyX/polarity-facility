using System.Collections.Generic;
using UnityEngine;

namespace PolarityFacility
{
    public sealed partial class CollapseRun
    {
        private static readonly Color Structural = new Color32(31, 58, 73, 255);
        private static readonly Color BluedSteel = new Color32(53, 89, 106, 255);
        private static readonly Color Scupper = new Color32(18, 36, 50, 255);
        private static readonly Color Oxide = new Color32(142, 83, 49, 255);
        private static readonly Color Amber = new Color32(255, 168, 63, 255);
        private static readonly Color Ice = new Color32(126, 220, 245, 255);
        private readonly List<(Transform Rotor, float Speed)> chamberRotors = new List<(Transform, float)>();
        private Transform poweredReceiver, dormantReceiver;

        private void BuildShaftRooms()
        {
            Quaternion slope = Quaternion.Euler(0, 0, -CollapseCourse.Tilt);
            float[] centers = { 15, 55, 96, 138, 170 };
            Color32[] tints = { new(186, 223, 246, 255), new(202, 178, 158, 255),
                new(162, 194, 246, 255), new(170, 231, 244, 255), new(132, 213, 224, 255) };
            for (int i = 0; i < centers.Length; i++)
            {
                Vector3 center = slope * new Vector3(centers[i], -.8f, 29 + i % 2);
                Vector3 scale = new Vector3(49, 31, 1);
                if (i % 2 != 0) scale.x = -scale.x;
                Shape(PrimitiveType.Quad, "Distant research shaft", backgroundLayers[2],
                    center, scale, tints[i], Surface.Backdrop);
            }

            BuildFractureGallery(backgroundLayers[1]);
            BuildServiceHall(backgroundLayers[1]);
            BuildInductionRoom(backgroundLayers[1]);
            BuildRelayRoom(backgroundLayers[1]);

            Transform foreground = backgroundLayers[0];
            foreach (float x in new[] { 3.2f, 36.5f, 52.5f, 74.4f, 102.5f, 128.6f, 155f })
            {
                Tile("Foreground shutter skirt", foreground, x, -6.9f, -4.7f,
                    6.3f, 1.4f, Scupper, .9f);
                SteelBeam(foreground, "Broken lower girder", new Vector3(x - 4.5f, -6.72f, -4.65f),
                    new Vector3(x + 1.1f, -3.82f, -4.65f), .34f, .58f, Structural);
                Tile("Overhead cutaway flange", foreground, x + 2.2f, 6.6f, -4.1f,
                    6.4f, .35f, Scupper, .61f);
            }
        }

        private void BuildFractureGallery(Transform mid)
        {
            for (int i = 0; i < 4; i++)
            {
                float x = 6.5f + i * 9.8f;
                SteelBeam(mid, "Gallery column", new Vector3(x, -10f, 7.9f),
                    new Vector3(x + 1.35f, 7.4f, 7.9f), .81f, .91f, Structural);
                Tile("Bracket cleat", mid, x + .98f, 3.1f, 7.3f, 1.13f, .37f, BluedSteel, .23f);
                SteelBeam(mid, "Diagonal reinforcement", new Vector3(x, -5.7f, 8.15f),
                    new Vector3(x + 6.1f, -1.6f, 8.15f), .33f, .31f, BluedSteel);
            }
            SteelBeam(mid, "Torn overhead span", new Vector3(2.5f, 6.7f, 7.45f),
                new Vector3(17.95f, 6.95f, 7.45f), .64f, 1f, Structural);
            SteelBeam(mid, "Sagged overhead span", new Vector3(22.3f, 5.69f, 7.65f),
                new Vector3(36f, 7.15f, 7.65f), .64f, .84f, Structural);
            SagCable(mid, 7.54f, 21.18f, 6.69f, 2.5f, 7.25f, .09f);
            SagCable(mid, 7.07f, 20.16f, 6.71f, 1.64f, 7.02f, .061f);
            SagCable(mid, 23.16f, 33.6f, 5.36f, 1.5f, 6.79f, .074f);
            Tile("Broken docking wall", mid, 5.6f, 2.2f, 8.9f, 5.8f, 5.6f, Structural, .9f);
            BuildBaySign(mid, 6.55f, 4.2f, 8.35f, "A1", "ACCESS SHAFT", Ice);
            ShaftBeam(mid, 12.1f, .9f, 9.7f, 6.2f, 12.7f, -13f, new Color(.27f, .69f, 1, .2f));
            ShaftBeam(mid, 28.3f, 1.1f, 9.4f, 8.7f, 15.1f, -18f, new Color(.25f, .73f, 1, .16f));
            WarningBeacon(mid, 16.85f, 6.47f, 7.1f, Amber);
        }

        private void BuildServiceHall(Transform mid)
        {
            Tile("Machinery chamber lintel", mid, 57.5f, 7.15f, 7.5f, 34.4f, .73f, Structural, 1.02f);
            Tile("Heat exchanger gallery", mid, 58.8f, -4.92f, 10, 30.5f, .79f, Structural, 1.4f);
            Tile("Left machine pilaster", mid, 43.1f, 1.4f, 7.6f, 1.64f, 11.5f, BluedSteel, 1.2f);
            Tile("Right machine pilaster", mid, 74f, .3f, 7.6f, 1.47f, 13.7f, Structural, 1.1f);
            BuildBaySign(mid, 45.8f, 5.15f, 7.04f, "B2", "SERVICE SYSTEMS", Amber);
            MakeTurbine(mid, new Vector3(56.85f, 3.8f, 9.5f), 2.64f, Amber, 17);
            MakeTurbine(mid, new Vector3(68.6f, -3.2f, 8.8f), 2.11f, new Color32(225, 130, 74, 255), -10);
            Pipe(mid, new Vector3(43.4f, 6f, 8.21f), new Vector3(73.95f, 6f, 8.21f), .31f, Oxide);
            Pipe(mid, new Vector3(53.6f, 5.9f, 8.21f), new Vector3(53.6f, -4.93f, 8.21f), .26f, Oxide);
            Pipe(mid, new Vector3(66.3f, 5.9f, 8.21f), new Vector3(66.3f, -4.93f, 8.21f), .21f, BluedSteel);
            for (int i = 0; i < 5; i++)
                Tile("Exchanger side vanes", mid, 50.8f + i * .44f, -1.95f, 8.86f, .22f, 2.3f, BluedSteel, .47f);
            WarningBeacon(mid, 61.1f, 6.43f, 7.3f, Amber);
            ShaftBeam(mid, 60.56f, 1.7f, 7.8f, 8.2f, 13.5f, -9f, new Color(1, .52f, .19f, .17f));
            ShaftBeam(mid, 71, -1.4f, 10, 5.6f, 10f, 21f, new Color(1, .37f, .14f, .13f));
        }

        private void BuildInductionRoom(Transform mid)
        {
            Tile("Induction chamber cap", mid, 87, 7.2f, 9, 25.8f, .63f, Structural, 1.18f);
            Tile("Induction lower bus", mid, 87, -5.56f, 8.72f, 27.2f, .45f, BluedSteel, .9f);
            BuildBaySign(mid, 80.9f, 5.21f, 7.25f, "C3", "INDUCTION", new Color32(173, 199, 255, 255));
            DeviceRing(mid, new Vector3(83.75f, 1.46f, 8.7f), 3.58f, Ice, 13f);
            DeviceRing(mid, new Vector3(93.6f, 2.32f, 9.85f), 3.52f, Magnetic, -8f);
            Pipe(mid, new Vector3(76.8f, -4.72f, 8.27f), new Vector3(98.6f, -4.72f, 8.27f), .17f, Oxide);
            Pipe(mid, new Vector3(83.75f, -4.72f, 8.7f), new Vector3(83.75f, -2.12f, 8.7f), .27f, BluedSteel);
            Pipe(mid, new Vector3(93.6f, 5.84f, 9.85f), new Vector3(93.6f, 7.35f, 9.4f), .34f, BluedSteel);
            ShaftBeam(mid, 83.7f, .74f, 8.07f, 5.5f, 10.7f, 17f, new Color(.29f, .91f, 1, .19f));
            ShaftBeam(mid, 96.2f, .5f, 9.02f, 7.3f, 11.1f, -21f, new Color(.58f, .42f, 1, .2f));
        }

        private void BuildRelayRoom(Transform mid)
        {
            float launch = CollapseCourse.GapStart;
            float landing = CollapseCourse.FarBank;
            Tile("Relay launch tower", mid, launch - 3.7f, -2.5f, 6.84f, 3.1f, 12.85f, Structural, 2.4f);
            Tile("Receiver tower", mid, landing + 2.2f, -2.8f, 7.6f, 3.43f, 13.65f, Structural, 2.6f);
            Tile("Launch tower brace", mid, launch - 3.7f, -5.2f, 6.35f, 5.42f, .47f, BluedSteel, 1.05f);
            Tile("Receiver tower brace", mid, landing + 2.2f, -4.7f, 6.9f, 6.48f, .44f, BluedSteel, 1.05f);
            Tile("Overhead relay truss", mid, (launch + landing) * .5f, 7.45f, 8.4f, landing - launch + 8.7f, .48f, Structural, .95f);
            SagCable(mid, launch - 3.8f, landing + 2.3f, 6.98f, 2.4f, 7.95f, .11f);
            SagCable(mid, launch - 4.05f, landing + 2.45f, 6.97f, 3.25f, 8.13f, .075f);
            MakeTurbine(mid, new Vector3((launch + landing) * .5f, -6.65f, 10.75f), 3.4f, Electric, 7f);
            BuildBaySign(mid, launch - 3.7f, 3.8f, 5.52f, "D4", "RELAY SHAFT", Gold);
            BuildBaySign(mid, landing + 2.2f, 3.53f, 6.22f, "D5", "RECEIVING DECK", Ice);
            for (int i = 0; i < 3; i++)
                Tile("Receiver rail feed", mid, landing + 1.32f + i * .62f, -2.32f, 6.24f,
                    .12f, 4.7f, new Color32(53, 146, 176, 255), .06f, Surface.Glow);
            ShaftBeam(mid, launch + 3.72f, .26f, 10.1f, 9f, 14f, 16f, new Color(.24f, .70f, 1, .19f));
            ShaftBeam(mid, landing - 2.11f, .95f, 10.5f, 8.8f, 16f, -15f, new Color(.24f, .93f, .94f, .19f));
            BuildExitPortal();
        }

        private void BuildExitPortal()
        {
            var finish = Child("Reinforced exit intake", platforms);
            finish.localPosition = new Vector3(CollapseCourse.Exit + .75f, 0, 2.61f);
            Tile("Exit base ties into deck", finish, 0, -.43f, -.7f, 4.3f, .64f, Structural, 2.16f);
            Tile("Exit floor sill", finish, 0, -.071f, -.79f, 3.91f, .15f, Shell, 1.78f, Surface.Plate);
            Tile("Exit gate enclosure", finish, 0, 3.08f, .34f, 4.1f, 6.22f, Scupper, .8f);
            Tile("Exit left jamb", finish, -1.57f, 2.72f, -.12f, .49f, 5.1f, BluedSteel, .48f);
            Tile("Exit right jamb", finish, 1.57f, 2.72f, -.12f, .49f, 5.1f, BluedSteel, .48f);
            Tile("Exit canopy", finish, 0, 5.29f, -.12f, 3.64f, .51f, BluedSteel, .57f);
            Tile("Exit upper power line", finish, 0, 5.39f, -.435f, 2.8f, .084f, Mint, .06f, Surface.Glow);
            for (int i = -1; i <= 1; i += 2)
            {
                Tile("Exit door leaf", finish, i * .665f, 1.86f, -.095f, 1.28f, 3.66f, Structural, .23f);
                Tile("Exit raised door inset", finish, i * .665f, 1.84f, -.227f, .93f, 2.88f, Scupper, .09f);
                Tile("Exit door release bar", finish, i * .27f, 1.25f, -.284f, .17f, .56f, Shell, .13f);
            }
            for (int i = 0; i < 2; i++)
                Tile("Exit light channel", finish, i == 0 ? -1.55f : 1.55f, 2.77f, -.39f,
                    .075f, 3.86f, Mint, .055f, Surface.Glow);
            BuildBaySign(finish, 0, 4.28f, -.48f, "EXIT", "", Mint);
            WorkshopSpot(finish, new Vector3(0, 4.7f, -.31f), new Vector3(0, .05f, -2.5f),
                new Color(.41f, 1, .78f), 3f, 9f, 81);

            float land = CollapseCourse.Receiver;
            dormantReceiver = Child("Receiver standby bars", platforms);
            poweredReceiver = Child("Receiver energized bars", platforms);
            for (int i = 0; i < 7; i++)
            {
                float x = land - 3.64f + i * 1.21f;
                Tile("Receiver recessed indicator housing", platforms, x, -.24f, -1.747f, .84f, .26f, Frame, .12f);
                Tile("Standby emitter", dormantReceiver, x, -.239f, -1.818f, .58f, .079f, Gold, .04f, Surface.Glow);
                Tile("Energized emitter", poweredReceiver, x, -.239f, -1.818f, .67f, .103f, Mint, .04f, Surface.Glow);
            }
        }

        private void BuildLaserAssembly()
        {
            float x = CollapseCourse.Laser;
            var mount = Child("Laser gate hardware", platforms);
            mount.localPosition = new Vector3(x, 0, 0);
            Tile("Laser rear case", mount, 0, .5f, 1.71f, .87f, .98f, BluedSteel, .5f);
            Tile("Laser front case", mount, 0, .32f, -1.71f, .73f, .65f, Structural, .45f);
            Tile("Laser case hazard stripe", mount, 0, .39f, -1.95f, .64f, .12f, Amber, .045f, Surface.Plate);
            Shape(PrimitiveType.Cylinder, "Emitter lens bezel", mount, new Vector3(0, .78f, 1.51f),
                new Vector3(.35f, .11f, .35f), Structural).localRotation = Quaternion.Euler(90, 0, 0);
            Tile("Laser beam", mount, 0, .78f, 0, .08f, .09f, Positive, 3.28f, Surface.Glow);
            Tile("Laser white core", mount, 0, .781f, 0, .031f, .033f, new Color(1, .64f, .47f), 3.31f, Surface.Glow);
        }

        private Transform BuildPistonAssembly()
        {
            float x = CollapseCourse.PistonX;
            Tile("Piston cylinder cradle", platforms, x, .63f, 2.4f, 1.46f, 1.42f, BluedSteel, 1f);
            Pipe(platforms, new Vector3(x, .38f, .35f), new Vector3(x, .38f, 2.99f), .21f, Shell);
            var moving = Child("Piston extendable head", platforms);
            moving.localPosition = new Vector3(x, .39f, 1f);
            Tile("Piston impact face", moving, 0, 0, 0, .84f, .78f, Gold, 1.2f, Surface.Plate);
            Tile("Piston rubber pad", moving, 0, 0, -.595f, .75f, .69f, Scupper, .041f);
            for (int i = 0; i < 3; i++)
            {
                var warning = Tile("Piston warning stripe", moving, (i - 1) * .235f, 0, -.621f, .079f, .48f, Amber, .014f, Surface.Glow);
                warning.localRotation = Quaternion.Euler(0, 0, -29);
            }
            return moving;
        }

        private void BuildBaySign(Transform parent, float x, float y, float z, string code, string description, Color accent)
        {
            Tile("Room designation backplate", parent, x, y, z, 3.2f, 1.18f, Scupper, .16f);
            Tile("Room designation rail", parent, x, y - .52f, z - .1f, 3.08f, .049f, accent, .048f, Surface.Glow);
            Label("Bay number", code, parent, new Vector3(x, y + .12f, z - .105f), .61f, accent);
            if (!string.IsNullOrEmpty(description))
                Label("Bay function", description, parent, new Vector3(x, y - .26f, z - .106f), .16f, Ceramic);
        }

        private void WarningBeacon(Transform parent, float x, float y, float z, Color color)
        {
            Tile("Beacon mounting plate", parent, x, y, z, .47f, .18f, Scupper, .53f);
            Shape(PrimitiveType.Cylinder, "Beacon lens", parent, new Vector3(x, y + .22f, z),
                new Vector3(.26f, .14f, .26f), color, Surface.Glow);
        }

        private void MakeTurbine(Transform parent, Vector3 at, float radius, Color stripe, float speed)
        {
            var housing = Child("Service turbine", parent);
            housing.localPosition = at;
            Shape(PrimitiveType.Cylinder, "Turbine back plate", housing, new Vector3(0, 0, .45f),
                new Vector3(radius * 2.14f, .48f, radius * 2.14f), Scupper).localRotation = Quaternion.Euler(90, 0, 0);
            Rim(housing, radius, .29f, .56f, 28, BluedSteel, Surface.Steel, 0);
            Rim(housing, radius + .03f, .076f, .1f, 28, stripe, Surface.Glow, -.38f);
            var wheel = Child("Rotating impeller", housing);
            chamberRotors.Add((wheel, speed));
            for (int i = 0; i < 8; i++)
            {
                float angle = (i + .19f) * Mathf.PI * .25f;
                Vector3 v = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0);
                Vector3 tip = Quaternion.Euler(0, 0, -27) * v * (radius * .86f);
                SteelBeam(wheel, "Curved impeller blade", v * (radius * .29f), tip,
                    radius * .24f, .29f, BluedSteel);
            }
            Shape(PrimitiveType.Cylinder, "Bearing cap", housing, new Vector3(0, 0, -.14f),
                new Vector3(radius * .58f, .28f, radius * .58f), Oxide).localRotation = Quaternion.Euler(90, 0, 0);
            Shape(PrimitiveType.Cylinder, "Bearing inset", housing, new Vector3(0, 0, -.45f),
                new Vector3(radius * .27f, .055f, radius * .27f), stripe, Surface.Glow).localRotation = Quaternion.Euler(90, 0, 0);
        }

        private void DeviceRing(Transform parent, Vector3 at, float radius, Color color, float speed)
        {
            var cage = Child("Induction coil cage", parent);
            cage.localPosition = at;
            Rim(cage, radius, .49f, 1.25f, 18, Structural, Surface.Steel, 0);
            Rim(cage, radius - .67f, .24f, .68f, 18, Oxide, Surface.Steel, .36f);
            Rim(cage, radius - .48f, .062f, .1f, 18, color, Surface.Glow, -.49f);
            var coil = Child("Powered rotor ring", cage);
            chamberRotors.Add((coil, speed));
            for (int j = 0; j < 16; j++)
            {
                float a = j * 22.5f;
                Quaternion angle = Quaternion.Euler(0, 0, a);
                Vector3 radial = angle * Vector3.up;
                Transform fixture = Shape(PrimitiveType.Cube, "Coil shoe", coil, radial * (radius - 1.09f),
                    new Vector3(.32f, .38f, .24f), BluedSteel);
                fixture.localRotation = angle;
                Transform emitter = Shape(PrimitiveType.Cube, "Coil indicator", coil,
                    radial * (radius - 1.14f) + Vector3.back * .135f, new Vector3(.22f, .082f, .041f), color, Surface.Glow);
                emitter.localRotation = angle;
            }
        }

        private void Rim(Transform parent, float radius, float width, float depth, int segments,
            Color color, Surface surface, float z)
        {
            for (int i = 0; i < segments; i++)
            {
                Quaternion q = Quaternion.Euler(0, 0, i * 360f / segments);
                var segment = Shape(PrimitiveType.Cube, "Segmented ring", parent, q * Vector3.up * radius + Vector3.forward * z,
                    new Vector3(radius * Mathf.PI * 2 / segments * .989f, width, depth), color, surface);
                segment.localRotation = q;
            }
        }

        private void SagCable(Transform parent, float from, float to, float y, float sag, float z, float gauge)
        {
            Vector3 previous = new Vector3(from, y, z);
            const int sections = 16;
            for (int i = 1; i <= sections; i++)
            {
                float t = i / (float)sections;
                Vector3 next = new Vector3(Mathf.Lerp(from, to, t), y - sag * 4 * t * (1 - t), z);
                Pipe(parent, previous, next, gauge, Oxide);
                previous = next;
            }
        }

        private void Pipe(Transform parent, Vector3 from, Vector3 to, float radius, Color color)
        {
            Vector3 offset = to - from;
            var tube = Shape(PrimitiveType.Cylinder, "Service conduit", parent, (from + to) * .5f,
                new Vector3(radius * 2, offset.magnitude * .5f + .022f, radius * 2), color);
            tube.localRotation = Quaternion.FromToRotation(Vector3.up, offset);
        }

        private void SteelBeam(Transform parent, string name, Vector3 from, Vector3 to, float width, float depth, Color color)
        {
            Vector3 offset = to - from;
            Transform girder = Shape(PrimitiveType.Cube, name, parent, (from + to) * .5f,
                new Vector3(width, offset.magnitude, depth), color);
            girder.localRotation = Quaternion.FromToRotation(Vector3.up, offset);
        }

        private void ShaftBeam(Transform parent, float x, float y, float z, float width, float height, float angle, Color color)
        {
            Transform beam = Shape(PrimitiveType.Quad, "Light through suspended dust", parent, new Vector3(x, y, z),
                new Vector3(width, height, 1), color, Surface.ShaftLight);
            beam.localRotation = Quaternion.Euler(0, 0, angle);
        }

        private void UpdateChamberArt()
        {
            float time = Time.unscaledTime;
            foreach (var rotor in chamberRotors)
                rotor.Rotor.localRotation = Quaternion.Euler(0, 0, time * rotor.Speed);
            poweredReceiver.gameObject.SetActive(course.RelayOpen);
            dormantReceiver.gameObject.SetActive(!course.RelayOpen);
        }
    }
}
