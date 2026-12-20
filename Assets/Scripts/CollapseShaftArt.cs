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
        private Transform poweredReceiver, dormantReceiver, chargingReceiver, relayReady;
        private readonly Transform[] relayFeed = new Transform[12];
        private readonly Transform[] exitDoors = new Transform[2];
        private float litAt = -1, finishedAt = -1;

        private void BuildShaftRooms()
        {
            Quaternion slope = Quaternion.Euler(0, 0, -CollapseCourse.Tilt);
            float[] centers = { 15, 55, 96, CollapseCourse.GapStart + 13, CollapseCourse.Exit + 10 };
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

            Shape(PrimitiveType.Quad, "Relay shaft approach", backgroundLayers[2],
                slope * new Vector3(852,-1,32), new Vector3(62,46,1),
                new Color32(146,203,242,255),Surface.Backdrop);
            var mid=backgroundLayers[1];
            for(int k=0;k<4;k++)
            {
                float x=836+9*k;
                Tile("Relay hoist",mid,x,0,11,.75f,32,Structural,1.5f);
                Tile("Hoist bus",mid,x+.17f,0,10.12f,.08f,32,BluedSteel,.14f);
                for(int j=-3;j<=3;j++){
                    Tile("Hoist yoke",mid,x,j*4.2f,10.26f,1.05f,.38f,Shell,.5f);
                    Tile("Power block",mid,x,j*4.2f,9.94f,.5f,.1f,Electric,.12f,Surface.Glow);
                }
                SagCable(mid,x,x+9,6.1f,1.35f,10.4f,.077f);
                MakeTurbine(mid,new Vector3(x+4.5f,k%2==0?-4.8f:5.3f,13),3.45f,Electric,6);
                ShaftBeam(mid,x+4,1,15,6,18,-14,new Color(.27f,.75f,1,.17f));
            }
            BuildBaySign(mid,845,3.28f,8.9f,"D3","FINAL SCORE",Gold);
            BuildFractureGallery(backgroundLayers[1]);
            BuildServiceHall(backgroundLayers[1]);
            BuildInductionRoom(backgroundLayers[1]);
            BuildRelayRoom(backgroundLayers[1]);

            Transform foreground = backgroundLayers[0];
            foreach (float x in new[] { 3.2f, 36.5f, 52.5f, 74.4f, 102.5f,
                CollapseCourse.GapStart + 9.6f, CollapseCourse.Exit - 5 })
            {
                Tile("Foreground shutter skirt", foreground, x, -6.9f, -4.7f,
                    6.3f, 1.4f, Scupper, .9f);
                SteelBeam(foreground, "Broken lower girder", new Vector3(x - 4.5f, -6.72f, -4.65f),
                    new Vector3(x + 1.1f, -3.82f, -4.65f), .34f, .58f, Structural);
                if (x < CollapseCourse.GapStart)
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
            relayReady = Child("Relay release band lit", platforms);
            float edge = CollapseCourse.GapStart;
            for (int i = 0; i < 6; i++)
            {
                float x = edge - 2.55f + i * .40f;
                Tile("Launch timing slot", platforms, x, -.28f, -1.77f, .12f, .26f, Frame, .07f);
                Tile("Aligned release slot", relayReady, x, -.28f, -1.822f, .094f, .18f, Amber, .034f, Surface.Glow);
            }
            for (int i = 0; i < relayFeed.Length; i++)
            {
                float x = Mathf.Lerp(landing + .7f, edge - .1f, i / (relayFeed.Length - 1f));
                Tile("Overhead return relay node", platforms, x, 4.32f, 3.55f, .61f, .27f, Scupper, .22f);
                relayFeed[i] = Tile("Return current pulse", platforms, x, 4.32f, 3.42f,
                    .51f, .071f, Mint, .045f, Surface.Glow);
            }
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
                Transform leaf = Child("Linked exit door", finish);
                leaf.localPosition = new Vector3(i * .665f, 1.86f, -.095f);
                exitDoors[(i + 1) / 2] = leaf;
                Tile("Door leaf", leaf, 0, 0, 0, 1.28f, 3.66f, Structural, .23f);
                Tile("Door inset", leaf, 0, -.02f, -.132f, .93f, 2.88f, Scupper, .09f);
                Tile("Release bar", leaf, i * -.395f, -.61f, -.189f, .17f, .56f, Shell, .13f);
            }
            for (int i = 0; i < 2; i++)
                Tile("Exit light channel", finish, i == 0 ? -1.55f : 1.55f, 2.77f, -.39f,
                    .075f, 3.86f, Mint, .055f, Surface.Glow);
            BuildBaySign(finish, 0, 4.28f, -.48f, "EXIT", "", Mint);
            WorkshopSpot(finish, new Vector3(0, 4.7f, -.31f), new Vector3(0, .05f, -2.5f),
                new Color(.41f, 1, .78f), 3f, 9f, 81);

            float land = CollapseCourse.Receiver;
            dormantReceiver = Child("Receiver standby bars", platforms);
            chargingReceiver = Child("Receiver approaching sphere bars", platforms);
            poweredReceiver = Child("Receiver energized bars", platforms);
            for (int i = 0; i < 7; i++)
            {
                float x = land - 3.64f + i * 1.21f;
                Tile("Receiver recessed indicator housing", platforms, x, -.24f, -1.747f, .84f, .26f, Frame, .12f);
                Tile("Standby emitter", dormantReceiver, x, -.239f, -1.818f, .58f, .079f, Gold, .04f, Surface.Glow);
                Tile("Approach emitter", chargingReceiver, x, -.239f, -1.818f, .62f, .083f, Electric, .04f, Surface.Glow);
                Tile("Energized emitter", poweredReceiver, x, -.239f, -1.818f, .67f, .103f, Mint, .04f, Surface.Glow);
            }
        }

        private void BuildLaserAssembly()
        {
            var mount = Child("Laser gate hardware", Mount(platforms,CollapseCourse.Laser));
            mount.localPosition = new Vector3(CollapseCourse.Laser, 0, 0);
            float y = CollapseCourse.LaserHeight;
            foreach (int side in new[] { -1, 1 })
            {
                float z = side * 1.93f;
                Tile("Anchored emitter foot", mount, 0, -.22f, z, .62f, .27f, Structural, .35f);
                Tile("Laser riser", mount, 0, y * .42f, z, .22f, y * .95f, BluedSteel, .25f);
                Tile("Emitter housing", mount, 0, y, z, .47f, .33f, Structural, .38f);
                Tile("Emitter height witness", mount, 0, y, z + side * .201f, .31f, .035f, Ceramic, .03f, Surface.Plate);
            }
            Tile("Laser beam", mount, 0, y, 0, 2 * CollapseCourse.LaserHalfWidth,
                2 * CollapseCourse.LaserHalfHeight, Positive, 3.85f, Surface.Glow);
            Tile("Laser white core", mount, 0, y, 0, .032f, .035f, new Color(1, .64f, .47f), 3.88f, Surface.Glow);
            Tile("Near emitter lens", mount, 0, y, -2.14f, .11f, .107f, Positive, .037f, Surface.Glow);
            Tile("Beam position on rail fascia", mount, 0, -.14f, -1.86f, .067f, .24f, Positive, .034f, Surface.Glow);
            for (int i = 0; i < 3; i++)
            {
                var stripe = Tile("Laser approach stencil", mount, -2.65f + i * .33f, -.30f, -1.83f,
                    .064f, .26f, Amber, .027f, Surface.Plate);
                stripe.localRotation = Quaternion.Euler(0, 0, -27);
            }
            Tile("Laser sight", mount,0,y,-2.18f,.54f,.10f,Positive,.04f,Surface.Glow);
            Tile("Hot spot", mount,0,y,-2.22f,.24f,.055f,Color.white,.04f,Surface.Glow);
            LightCard(mount,new Vector3(0,y,-2.27f),1.24f,.95f,Positive,3);
            BuildLaserDebug(mount);
        }

        private Transform BuildPistonAssembly()
        {
            float x = CollapseCourse.PistonX;
            var assembly=Mount(platforms,x);
            var moving=CylinderKit(assembly,x,.39f);
            BuildPistonSignals(x);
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
            Shape(PrimitiveType.Cylinder, "Turbine back plate", housing, new Vector3(0, 0, 1.08f),
                new Vector3(radius * 2.14f, .48f, radius * 2.14f), Scupper).localRotation = Quaternion.Euler(90, 0, 0);
            var service=Child("Compressor",housing);
            service.localScale=Vector3.one*(radius/3.36f);
            Part(service,"turbine",Vector3.zero,stripe,.72f);
            var wheel=Part(service,"turbine.Rotor",Vector3.zero,stripe,.85f);
            chamberRotors.Add((wheel,speed));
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
            for (int i = chamberRotors.Count - 1; i >= 0; i--)
            {
                var rotor = chamberRotors[i];
                if (rotor.Rotor == null) chamberRotors.RemoveAt(i);
                else if (rotor.Rotor.gameObject.activeInHierarchy)
                    rotor.Rotor.localRotation = Quaternion.Euler(0, 0, time * rotor.Speed);
            }
            poweredReceiver.gameObject.SetActive(course.RelayOpen);
            dormantReceiver.gameObject.SetActive(!course.RelayUsed);
            chargingReceiver.gameObject.SetActive(course.RelayUsed && !course.RelayOpen);
            var left = course.Balls[0];
            var right = course.Balls[1];
            var lead = left.Position.x > right.Position.x ? left : right;
            var partner = lead == left ? right : left;
            relayReady.gameObject.SetActive(left.InPlay && right.InPlay && !course.RelayUsed && lead.Position.x >= CollapseCourse.GapStart - 13 &&
                CollapseCourse.RelayAligned(lead, partner));

            if (!course.RelayOpen) litAt = -1;
            else if (litAt < 0) litAt = time;
            for (int i = 0; i < relayFeed.Length; i++)
                relayFeed[i].gameObject.SetActive(litAt >= 0 && time - litAt >= i * .045f);
            if (!course.Finished) finishedAt = -1;
            else if (finishedAt < 0) finishedAt = time;
            float open = finishedAt < 0 ? 0 : Mathf.SmoothStep(0, 1, (time - finishedAt) / .75f);
            for (int i = 0; i < exitDoors.Length; i++)
                exitDoors[i].localPosition = new Vector3((2 * i - 1) * (.665f + 1.29f * open), 1.86f, -.095f);
        }
    }
}

