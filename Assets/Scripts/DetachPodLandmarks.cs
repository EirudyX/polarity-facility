using UnityEngine;
using static PolarityFacility.DetachPodCourse;

namespace PolarityFacility
{
    public sealed partial class DetachPodRun
    {
        private Transform launchClampL, launchClampR;
        private Transform revealRotor;
        private Renderer chargeBus, transformerCore;
        private readonly Transform[,,] slotClamps = new Transform[2, 3, 2];
        private Material[] ringIdle, ringLive;

        private void BuildLandmarks()
        {
            launchClampL = Child("Port launch clamp", route);
            launchClampR = Child("Starboard launch clamp", route);
            for (int side = -1; side <= 1; side += 2)
            {
                Transform clamp = side < 0 ? launchClampL : launchClampR;
                clamp.localPosition = new Vector3(side * 4.6f, -.18f, -1.4f);
                Solid("Launch piston yoke", clamp, new Vector3(side * 1.1f, .4f, 0), new Vector3(2.5f, 1.05f, 1.2f),
                    matSteelDark, .14f, shadows: true);
                Solid("Launch clamp jaw", clamp, new Vector3(-side, .63f, 0), new Vector3(2.2f, .56f, 1.4f),
                    matGold, .12f);
            }

            var power = Child("Transformer station", route);
            power.localPosition = new Vector3(8.25f, -.1f, 251f);
            Solid("Transformer vault", power, new Vector3(0f, 2.6f, 0), new Vector3(3.2f, 5.5f, 10f),
                matHullDark, .25f, shadows: true);
            transformerCore = Solid("Transformer bus", power, new Vector3(-1.77f, 3.1f, 0), new Vector3(.24f, .42f, 9f),
                matSpine, .04f);
            for (int i = -2; i <= 2; i++)
            {
                Cyl("Transformer radiator", power, new Vector3(-1.68f, 2.2f, i * 1.65f), .37f, 4.8f, matCopper, 0, null, 16);
                Solid("Transformer insulator", power, new Vector3(-1.72f, 4.76f, i * 1.65f), new Vector3(.75f, .24f, .74f),
                    matDeck, .08f);
            }
            Cyl("Grounded transformer feed", route, new Vector3(7.84f, 1.15f, 269f), .36f, 28f, matCopper, 2);

            // A series of staggered blast pockets gives the single-color corridor a separate silhouette.
            for (int i = 0; i < 3; i++)
            {
                float z = 350f + i * 62f;
                int side = i % 2 == 0 ? -1 : 1;
                Solid("Blast alcove", route, new Vector3(side * 7.55f, 3.1f, z), new Vector3(3.25f, 7.4f, 13f),
                    matSpine, .22f, shadows: true);
                for (int tier = 0; tier < 3; tier++)
                    Solid("Recessed armor rib", route, new Vector3(side * 5.9f, 1.4f + tier * 1.58f, z),
                        new Vector3(.55f, .58f, 11.8f), tier == 1 ? matCopper : matSteel, .08f);
            }

            var hall = Child("Double coil hall", route);
            hall.localPosition = new Vector3(7.85f, 3.8f, 616f);
            Cyl("Double coil housing", hall, Vector3.zero, 3.65f, 2.05f, matSpine, 2, null, 30);
            revealRotor = Child("Double coil rotor", hall);
            revealRotor.localPosition = new Vector3(0, 0, -1.12f);
            Cyl("Rotor bearing", revealRotor, Vector3.zero, .66f, .62f, matGold, 2);
            for (int blade = 0; blade < 6; blade++)
            {
                Quaternion angle = Quaternion.Euler(0, 0, blade * 60f);
                Solid("Rotor winding", revealRotor, angle * new Vector3(0, 1.83f, -.2f),
                    new Vector3(.56f, 2.27f, .34f), matCopper, .08f, angle);
                Solid("Rotor winding lamp", revealRotor, angle * new Vector3(0, 2.76f, -.41f),
                    new Vector3(.36f, .43f, .08f), coreWarm, .03f, angle);
            }

            for (int section = 0; section < 3; section++)
            {
                float z = section == 0 ? 758f : section == 1 ? 878f : 1024f;
                float side = section % 2 == 0 ? -1f : 1f;
                Solid("Conveyor cantilever beam", route, new Vector3(side * 7.9f, 1.8f, z), new Vector3(3.8f, .52f, 13f),
                    matSteel, .09f, Quaternion.Euler(0, 0, side * -19f), shadows: true);
                for (int roll = -2; roll <= 2; roll++)
                    Cyl("Broken conveyor roller", route, new Vector3(side * 7.65f, 2.24f, z + roll * 1.8f),
                        .27f, 3.35f, matCopper, 1, Quaternion.Euler(0, roll * 7f, 0), 16);
            }

            for (int side = -1; side <= 1; side += 2)
            {
                Solid("Receiver switch tower", terminalRoute, new Vector3(side * 9.4f, 5.2f, PadCenter + 11f),
                    new Vector3(4.4f, 14.3f, 5.2f), matSteelDark, .22f);
                for (int cell = 0; cell < 4; cell++)
                    Solid("Receiver switch tower light", terminalRoute,
                        new Vector3(side * 9.4f, 2.7f + cell * 2.7f, PadCenter + 8.35f),
                        new Vector3(1.7f, .23f, .12f), side < 0 ? corePos : coreNeg, .04f);
            }
        }

        private void UpdateLandmarks()
        {
            float release = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0, 6f, course.Travel));
            launchClampL.localPosition = new Vector3(-4.6f - release * 1.6f, -.18f, -1.4f);
            launchClampR.localPosition = new Vector3(4.6f + release * 1.6f, -.18f, -1.4f);
            bool powered = course.OppositeCharge;
            transformerCore.sharedMaterial = powered ? coreCyan : matSpine;
            chargeBus.sharedMaterial = course.ChargeMismatch ? coreRed : powered ? coreCyan : matSteelDark;
            if (course.Walls[4].Open)
                revealRotor.localRotation = Quaternion.Euler(0, 0, Mathf.Max(0, course.Travel - 570f) * 5.2f);
            else revealRotor.localRotation = Quaternion.identity;
        }

        private void BuildSlotClamps(Transform parent, int cabin, int slot, float x, float z)
        {
            for (int jaw = 0; jaw < 2; jaw++)
            {
                Transform clamp = Child("Slot retaining jaw", parent);
                clamp.localPosition = new Vector3(x + (jaw * 2 - 1) * .46f, .086f, z);
                Solid("Machined lip", clamp, new Vector3(0, .02f, 0), new Vector3(.104f, .13f, .36f), matSteel, .027f);
                slotClamps[cabin, slot, jaw] = clamp;
            }
        }

        private void UpdateSlotClamps(int cabin, Ball ball)
        {
            float cabinX = (cabin * 2 - 1) * CabinOffset;
            for (int slot = 0; slot < 3; slot++)
            {
                Vector2 center = SlotCenter(slot);
                float spacing = ball.Slot == slot ? .34f : ball.CanSnap ? .47f : .52f;
                for (int jaw = 0; jaw < 2; jaw++)
                    slotClamps[cabin, slot, jaw].localPosition =
                        new Vector3(cabinX + center.x + (jaw * 2 - 1) * spacing, .086f, center.y);
            }
        }
    }
}
