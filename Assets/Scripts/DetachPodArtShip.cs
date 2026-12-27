using UnityEngine;

namespace PolarityFacility
{
    // 脱轨舱船体：双船仓 + 中脊 + 船首楔形 + 侧舷铜管/护栏/航行灯 + 双引擎喷口 + 槽位凹湾。
    public sealed partial class DetachPodRun
    {
        private Transform ship;
        private readonly Transform[] ballBodies = new Transform[2];
        private readonly Transform[] ballRollers = new Transform[2];
        private readonly Renderer[] ballShells = new Renderer[2];
        private readonly Renderer[] ballCores = new Renderer[2];
        private readonly Renderer[] ballHalos = new Renderer[2];
        private readonly Renderer[] thrusterFlames = new Renderer[2];
        private readonly Renderer[] enginePlumes = new Renderer[2];
        private readonly Renderer[] engineNozzleGlows = new Renderer[2];
        private Renderer underGlow, headPool;
        private readonly Renderer[,] slotRings = new Renderer[2, 3];
        private readonly Renderer[,] slotCores = new Renderer[2, 3];
        private readonly Renderer[,] slotIcons = new Renderer[2, 3];
        private readonly Vector2[] ballVisual = new Vector2[2];
        private readonly Vector2[] ballPrev = new Vector2[2];
        private readonly float[] ballRoll = new float[2];
        private readonly float[] ballSquash = new float[2];
        private readonly bool[] ballWasSnapped = new bool[2];
        private readonly Renderer[] ballBlooms = new Renderer[2];
        private Material bloomPosMat, bloomNegMat;
        private float shipBank;

        private void BuildShip()
        {
            ship = Child("Lander", transform);
            for (int cabin = 0; cabin < 2; cabin++)
            {
                float cx = cabin == 0 ? -DetachPodCourse.CabinOffset : DetachPodCourse.CabinOffset;
                var cabinRoot = Child(cabin == 0 ? "Cabin A" : "Cabin B", ship);
                float halfW = DetachPodCourse.CabinHalfWidth, halfL = DetachPodCourse.CabinHalfLength;
                // 主甲板 + 内嵌浅色板
                Solid("Deck base", cabinRoot, new Vector3(cx, -.085f, 0f), new Vector3(halfW * 2f + .14f, .15f, halfL * 2f + .2f),
                    matHullDark, .06f);
                Solid("Deck inlay", cabinRoot, new Vector3(cx, .0f, .1f), new Vector3(halfW * 1.56f, .045f, halfL * 1.62f),
                    matDeck, .03f);
                Solid("Deck center strip", cabinRoot, new Vector3(cx, .03f, .1f), new Vector3(.22f, .025f, halfL * 1.6f),
                    matHullDark, .012f);
                // 四周护栏 / 舷边
                Solid("Lane rim L", cabinRoot, new Vector3(cx - halfW - .03f, .045f, 0f), new Vector3(.09f, .17f, halfL * 2f + .22f), matSteel, .03f);
                Solid("Lane rim R", cabinRoot, new Vector3(cx + halfW + .03f, .045f, 0f), new Vector3(.09f, .17f, halfL * 2f + .22f), matSteel, .03f);
                Solid("Front lip", cabinRoot, new Vector3(cx, .04f, halfL + .1f), new Vector3(halfW * 2f + .24f, .18f, .1f), matGold, .03f);
                Solid("Rear lip", cabinRoot, new Vector3(cx, .04f, -halfL - .1f), new Vector3(halfW * 2f + .24f, .18f, .1f), matGold, .03f);
                // 舷边青色航行灯（细条）
                Solid("Running light L", cabinRoot, new Vector3(cx - halfW - .085f, .075f, 0f), new Vector3(.03f, .05f, halfL * 1.7f), coreCyan, .01f);
                Solid("Running light R", cabinRoot, new Vector3(cx + halfW + .085f, .075f, 0f), new Vector3(.03f, .05f, halfL * 1.7f), coreCyan, .01f);
                // 舷侧铜管 + 管夹
                Cyl("Copper feed", ship, new Vector3(cx * 1.86f, -.03f, 0f), .055f, halfL * 2f + .5f, matCopper, 2);
                for (int i = 0; i < 3; i++)
                    Solid("Pipe clamp", ship, new Vector3(cx * 1.86f, -.03f, -halfL + .6f + i * 1.5f),
                        new Vector3(.16f, .15f, .1f), matSpine, .02f);
                // 槽位凹湾：暗凹盘 + 发光环 + 类型图标 + 中心芯
                for (int slot = 0; slot < 3; slot++)
                {
                    Vector2 at = DetachPodCourse.SlotCenter(slot);
                    Cyl("Slot recess", cabinRoot, new Vector3(cx + at.x, .035f, at.y), .46f, .05f, matSpine, 0, null, 26);
                    slotRings[cabin, slot] = Sheet("Slot ring", cabinRoot, new Vector3(cx + at.x, .068f, at.y),
                        new Vector2(.98f, .98f), SignalRingMat(
                            slot == 0 ? "slotring-cyan" : slot == 1 ? "slotring-gold" : "slotring-violet",
                            slot == 0 ? ChargeColor : slot == 1 ? SteerColor : CannonColor, .85f),
                        Quaternion.Euler(90f, 0f, 0f));
                    slotCores[cabin, slot] = Sphere("Slot core", cabinRoot, new Vector3(cx + at.x, .07f, at.y), .075f,
                        slot == 0 ? coreCyan : slot == 1 ? coreGold : coreViolet);
                    BuildSlotIcon(cabinRoot, cabin, slot, cx + at.x, at.y);
                }
                // 球体：深色壳体 + 发光内芯 + 金属腰带
                var body = Child("Sphere " + (cabin == 0 ? "A" : "B"), ship);
                body.localPosition = new Vector3(cx - .38f * (cabin == 0 ? 1f : -1f), .36f, -1.15f);
                ballBodies[cabin] = body;
                var roller = Child("Roller", body);
                ballRollers[cabin] = roller;
                ballShells[cabin] = Sphere("Shell", roller, Vector3.zero, DetachPodCourse.BallRadius * .96f,
                    cabin == 0 ? corePos : coreNeg);
                ballCores[cabin] = Sphere("Core", roller, Vector3.zero, DetachPodCourse.BallRadius * .5f, coreWhite);
                Cyl("Belt", roller, Vector3.zero, DetachPodCourse.BallRadius * .985f, .075f, matGold, 0,
                    Quaternion.Euler(24f, 0f, 62f), 22);
                // 核球软光晕（加色光锥面片，朝镜头；替代不可用的后处理泛光）
                if (bloomPosMat == null)
                {
                    bloomPosMat = ShaftMat("bloom-pos", new Color(1f, .26f, .34f, .5f));
                    bloomNegMat = ShaftMat("bloom-neg", new Color(.26f, .56f, 1f, .5f));
                }
                ballBlooms[cabin] = Sheet("Core bloom", body, new Vector3(0f, 0f, -.12f), new Vector2(1.55f, 1.55f),
                    cabin == 0 ? bloomPosMat : bloomNegMat);
                // 贴在甲板上的光环（显示极性）
                ballHalos[cabin] = Sheet("Halo", cabinRoot, new Vector3(cx - .38f * (cabin == 0 ? 1f : -1f), .072f, -1.15f),
                    new Vector2(1.15f, 1.15f), SignalRingMat(cabin == 0 ? "halo-pos" : "halo-neg",
                    cabin == 0 ? ZoneLightPos : ZoneLightNeg, .75f), Quaternion.Euler(90f, 0f, 0f));
            }
            // 中脊（抬高）与舱间隔离带
            Solid("Center spine", ship, new Vector3(0f, .02f, 0f), new Vector3(.26f, .24f, 6.2f), matSpine, .05f);
            Solid("Spine light", ship, new Vector3(0f, .15f, 0f), new Vector3(.06f, .03f, 5.2f), coreCyan, .012f);
            Sphere("Spine node front", ship, new Vector3(0f, .12f, 2.85f), .1f, coreCyan);
            Sphere("Spine node rear", ship, new Vector3(0f, .12f, -2.85f), .1f, coreGold);
            // 船体底部阴影裙 + 接触阴影 + 悬浮蓝光
            Solid("Keel", ship, new Vector3(0f, -.3f, 0f), new Vector3(3.5f, .34f, 6.2f), matSpine, .12f);
            Solid("Hover contact shade", ship, new Vector3(0f, -.46f, .1f), new Vector3(4.55f, .025f, 6.9f), matRubber, .3f);
            Solid("Prow", ship, new Vector3(0f, -.16f, 3.34f), new Vector3(2.5f, .34f, 1.0f), matHullMid, .14f, Quaternion.Euler(-7f, 0f, 0f));
            Solid("Prow plate", ship, new Vector3(0f, .045f, 3.2f), new Vector3(1.5f, .07f, .62f), matGold, .03f, Quaternion.Euler(-7f, 0f, 0f));
            Sphere("Bow lamp L", ship, new Vector3(-.62f, .1f, 3.72f), .075f, coreWarm);
            Sphere("Bow lamp R", ship, new Vector3(.62f, .1f, 3.72f), .075f, coreWarm);
            headPool = Sheet("Head pool", ship, new Vector3(0f, -.02f, 5.5f), new Vector2(2.4f, 4.6f), shaftCyan, Quaternion.Euler(90f, 0f, 0f));
            underGlow = Sheet("Hover underglow", ship, new Vector3(0f, -.47f, .2f), new Vector2(4.9f, 6.9f), shaftCyan, Quaternion.Euler(90f, 0f, 0f));
            // 尾部引擎舱
            Solid("Engine block", ship, new Vector3(0f, -.1f, -3.32f), new Vector3(3.5f, .52f, .9f), matHullDark, .1f);
            Solid("Engine cap", ship, new Vector3(0f, .12f, -3.3f), new Vector3(1.2f, .14f, .7f), matGold, .04f);
            for (int side = 0; side < 2; side++)
            {
                float x = side == 0 ? -1.02f : 1.02f;
                Cyl("Engine nozzle", ship, new Vector3(x, -.08f, -3.86f), .3f, .62f, matSpine, 2, null, 24);
                Cyl("Nozzle rim", ship, new Vector3(x, -.08f, -4.14f), .34f, .1f, matGold, 2, null, 24);
                engineNozzleGlows[side] = Sphere("Nozzle glow", ship, new Vector3(x, -.08f, -4.12f), .19f, coreWarm);
                enginePlumes[side] = Sheet("Engine plume", ship, new Vector3(x, -.08f, -4.62f),
                    new Vector2(.82f, 1.25f), ShaftMat("exhaust", new Color(1f, .62f, .3f, .34f)), Quaternion.Euler(90f, 0f, 0f));
            }
            // 侧推进口（转向时喷出光焰）
            for (int side = 0; side < 2; side++)
            {
                float x = side == 0 ? -2.42f : 2.42f;
                Solid("Thruster pod", ship, new Vector3(x, -.02f, .9f), new Vector3(.3f, .34f, .9f), matHullDark, .06f);
                Cyl("Thruster vent", ship, new Vector3(x * 1.1f, -.02f, .5f), .11f, .4f, matSpine, 2, null, 18);
                Cyl("Thruster vent", ship, new Vector3(x * 1.1f, -.02f, 1.32f), .11f, .4f, matSpine, 2, null, 18);
                thrusterFlames[side] = Sheet("Steer flame", ship, new Vector3(x * 1.5f, -.02f, .9f),
                    new Vector2(1.1f, 1.6f), ShaftMat("steer-flame", new Color(1f, .72f, .36f, .5f)), Quaternion.Euler(90f, 0f, 90f));
                thrusterFlames[side].enabled = false;
            }
            // 舷侧裙板 + 青色腰线 + 甲板通风槽/舱盖/尾部桅杆
            for (int side = -1; side <= 1; side += 2)
            {
                Solid("Side skirt", ship, new Vector3(side * 2.18f, -.22f, 0f), new Vector3(.12f, .34f, 6.3f), matHullDark, .05f);
                Solid("Skirt pinstripe", ship, new Vector3(side * 2.245f, -.12f, 0f), new Vector3(.025f, .05f, 6.0f), coreCyan, .01f);
                Solid("Skirt gold trim", ship, new Vector3(side * 2.2f, .02f, 0f), new Vector3(.07f, .05f, 6.5f), matGold, .015f);
            }
            for (int cabin = 0; cabin < 2; cabin++)
            {
                float cx = cabin == 0 ? -DetachPodCourse.CabinOffset : DetachPodCourse.CabinOffset;
                for (int k = 0; k < 3; k++)
                    Solid("Deck vent", ship, new Vector3(cx, .045f, DetachPodCourse.CabinHalfLength * .68f + k * .13f),
                        new Vector3(DetachPodCourse.CabinHalfWidth * 1.5f, .03f, .055f), matSpine, .012f);
                Cyl("Hatch plate", ship, new Vector3(cx, .045f, -DetachPodCourse.CabinHalfLength * .72f), .3f, .06f, matHullMid, 0, null, 22);
                Cyl("Hatch ring", ship, new Vector3(cx, .052f, -DetachPodCourse.CabinHalfLength * .72f), .36f, .035f, matGold, 0, null, 22);
                Sphere("Hatch hub", ship, new Vector3(cx, .085f, -DetachPodCourse.CabinHalfLength * .72f), .075f, coreCyan);
            }
            Cyl("Rear mast", ship, new Vector3(0f, .62f, -3.05f), .035f, 1.1f, matSteel, 0, null, 12);
            Sphere("Mast beacon", ship, new Vector3(0f, 1.2f, -3.05f), .07f, coreCyan);
            Sheet("Canopy glow", ship, new Vector3(0f, .13f, 2.55f), new Vector2(1.25f, 1.5f), shaftCyan, Quaternion.Euler(90f, 0f, 0f));
            // 尾鳍（收窄尾部轮廓）
            for (int side = -1; side <= 1; side += 2)
            {
                Solid("Tail fin", ship, new Vector3(side * 2.02f, .14f, -3.35f), new Vector3(.14f, .8f, 1.25f),
                    matHullDark, .07f, Quaternion.Euler(-16f, 0f, side * -12f));
                Solid("Tail fin trim", ship, new Vector3(side * 2.0f, .52f, -3.66f), new Vector3(.1f, .07f, .78f),
                    matGold, .03f, Quaternion.Euler(-16f, 0f, side * -12f));
            }
            // 船体识别灯：A 红 / B 蓝，位于前唇
            Sphere("Cabin marker A", ship, new Vector3(-DetachPodCourse.CabinOffset, .16f, DetachPodCourse.CabinHalfLength + .12f), .065f, corePos);
            Sphere("Cabin marker B", ship, new Vector3(DetachPodCourse.CabinOffset, .16f, DetachPodCourse.CabinHalfLength + .12f), .065f, coreNeg);
            for (int cabin = 0; cabin < 2; cabin++)
            {
                ballVisual[cabin] = new Vector2(cabin == 0 ? -.38f : .38f, -1.15f);
                ballPrev[cabin] = ballVisual[cabin];
            }
        }

        private void BuildSlotIcon(Transform parent, int cabin, int slot, float x, float z)
        {
            float y = .075f;
            if (slot == 0)
            {
                slotIcons[cabin, slot] = Solid("Charge icon", parent, new Vector3(x, y, z), new Vector3(.3f, .025f, .06f), coreCyan, .01f);
                Solid("Charge icon", parent, new Vector3(x, y, z + .13f), new Vector3(.3f, .025f, .06f), coreCyan, .01f);
                Solid("Charge icon", parent, new Vector3(x, y, z - .13f), new Vector3(.3f, .025f, .06f), coreCyan, .01f);
            }
            else if (slot == 1)
            {
                // "< >" 左右变道箭头
                slotIcons[cabin, slot] = Solid("Steer icon", parent, new Vector3(x - .2f, y, z + .055f),
                    new Vector3(.055f, .025f, .2f), coreGold, .01f, Quaternion.Euler(0f, 44f, 0f));
                Solid("Steer icon", parent, new Vector3(x - .2f, y, z - .055f),
                    new Vector3(.055f, .025f, .2f), coreGold, .01f, Quaternion.Euler(0f, -44f, 0f));
                Solid("Steer icon", parent, new Vector3(x + .2f, y, z + .055f),
                    new Vector3(.055f, .025f, .2f), coreGold, .01f, Quaternion.Euler(0f, -44f, 0f));
                Solid("Steer icon", parent, new Vector3(x + .2f, y, z - .055f),
                    new Vector3(.055f, .025f, .2f), coreGold, .01f, Quaternion.Euler(0f, 44f, 0f));
            }
            else
            {
                slotIcons[cabin, slot] = Solid("Cannon icon", parent, new Vector3(x, y, z), new Vector3(.34f, .025f, .06f), coreViolet, .01f);
                Solid("Cannon icon", parent, new Vector3(x, y, z), new Vector3(.06f, .025f, .34f), coreViolet, .01f);
                Sphere("Cannon ring", parent, new Vector3(x, y + .01f, z), .105f, coreViolet);
            }
        }

        private void UpdateShip(float realDt)
        {
            float shipX = course.Lateral * DetachPodCourse.LaneOffset;
            float steering = course.SteerDirection;
            if (course.SharpSteer) steering = course.Balls[0].Charge > 0 ? -1f : 1f;
            float targetBank = -steering * 10f;
            if (course.DashTimer > 0f) targetBank *= .35f;
            shipBank = Mathf.Lerp(shipBank, targetBank, 1f - Mathf.Exp(-9f * realDt));
            float yaw = steering * 3.5f;
            if (course.SharpTurned && course.SharpTurnedAt >= 0f)
            {
                float since = course.Elapsed - course.SharpTurnedAt;
                if (since >= 0f && since < .6f)
                {
                    float k = 1f - since / .6f;
                    yaw += 46f * k * k;
                }
            }
            float bob = Mathf.Sin(course.Elapsed * 2.1f) * .045f;
            ship.localPosition = new Vector3(shipX, bob, course.Travel);
            ship.localRotation = Quaternion.Euler(0f, yaw, shipBank);

            bool dashing = course.DashTimer > 0f;
            for (int side = 0; side < 2; side++)
            {
                if (enginePlumes[side] != null)
                {
                    enginePlumes[side].transform.localScale = new Vector3(dashing ? 1.35f : .9f, 1f,
                        dashing ? 2.1f : 1.35f);
                    enginePlumes[side].enabled = true;
                }
                if (engineNozzleGlows[side] != null)
                    engineNozzleGlows[side].transform.localScale = Vector3.one * ((dashing ? .24f : .19f) * 2f);
            }
            if (thrusterFlames != null)
            {
                thrusterFlames[0].enabled = steering > .05f;
                thrusterFlames[1].enabled = steering < -.05f;
            }
            if (underGlow != null)
            {
                float pulse = 1f + .06f * Mathf.Sin(course.Elapsed * 3.1f) + (dashing ? .18f : 0f);
                underGlow.transform.localScale = new Vector3(4.9f * pulse, 6.9f * (dashing ? 1.2f : 1f), 1f);
            }

            for (int cabin = 0; cabin < 2; cabin++)
            {
                var visual = ballVisual[cabin];
                DetachPodCourse.Ball ball = course.Balls[cabin];
                // 磁吸 / 脱槽的视觉平滑（纯表现，不改规则坐标）
                visual = Vector2.Lerp(visual, ball.Position, 1f - Mathf.Exp(-28f * realDt));
                Vector2 delta = visual - ballPrev[cabin];
                ballPrev[cabin] = visual;
                ballVisual[cabin] = visual;
                bool snapped = ball.Slot >= 0;
                if (snapped && !ballWasSnapped[cabin]) ballSquash[cabin] = 1f;
                else if (!snapped && ballWasSnapped[cabin]) ballSquash[cabin] = -.75f;
                ballWasSnapped[cabin] = snapped;
                ballSquash[cabin] = Mathf.MoveTowards(ballSquash[cabin], 0f, realDt * 5.5f);
                if (delta.sqrMagnitude > .0000001f && !snapped)
                    ballRoll[cabin] = Mathf.Repeat(ballRoll[cabin] + delta.magnitude / DetachPodCourse.BallRadius * Mathf.Rad2Deg, 360f);
                float cx = cabin == 0 ? -DetachPodCourse.CabinOffset : DetachPodCourse.CabinOffset;
                float y = .36f + (snapped ? -.02f : 0f);
                ballBodies[cabin].localPosition = new Vector3(cx + visual.x, y, visual.y);
                float squash = ballSquash[cabin];
                ballBodies[cabin].localScale = new Vector3(1f + squash * .12f, 1f - squash * .2f, 1f + squash * .12f);
                ballRollers[cabin].localRotation = Quaternion.Euler(0f, 0f, -ballRoll[cabin] * Mathf.Sign(delta.x == 0f ? 1f : delta.x));
                ballShells[cabin].sharedMaterial = ball.Charge > 0 ? corePos : coreNeg;
                if (ballBlooms[cabin] != null)
                {
                    ballBlooms[cabin].sharedMaterial = ball.Charge > 0 ? bloomPosMat : bloomNegMat;
                    float bloomPulse = 1f + .1f * Mathf.Sin(Time.unscaledTime * 7f + cabin * 1.7f) + (snapped ? .22f : 0f);
                    ballBlooms[cabin].transform.localScale = new Vector3(1.55f * bloomPulse, 1.55f * bloomPulse, 1f);
                }
                var halo = ballHalos[cabin];
                if (halo != null)
                {
                    halo.transform.localPosition = new Vector3(cx + visual.x, .075f, visual.y);
                    float pulse = snapped ? 1.28f + .07f * Mathf.Sin(Time.unscaledTime * 9f) : 1f;
                    halo.transform.localScale = new Vector3(1.15f * pulse, 1.15f * pulse, 1f);
                }
            }
        }

        private Material SignalRingMat(string key, Color color, float alpha)
        {
            if (surfaceCache.TryGetValue(key, out Material cached)) return cached;
            var material = new Material(signalShader != null ? signalShader : Shader.Find("Standard"))
            {
                color = new Color(color.r, color.g, color.b, alpha)
            };
            if (signalShader != null && signalShader.name.StartsWith("Polarity/Facility Signal"))
                material.SetFloat("_Ring", 1f);
            surfaceCache[key] = material;
            return material;
        }
    }
}
