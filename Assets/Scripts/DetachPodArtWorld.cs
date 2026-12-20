using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace PolarityFacility
{
    // 航道 / 闸 / 墙 / 终点门 / 裂纹 / 电池 / 检查点 / 6 段场景与远景。
    public sealed partial class DetachPodRun
    {
        private Transform route;
        private Transform scenery;
        private Material matCurtain;
        private Material[] laneMats = new Material[3];
        private Renderer[] laneStrips = new Renderer[3];
        private Renderer[] chargePads;
        private Renderer[] chargeShafts;
        private Renderer[] chargeLamps;
        private Material[] chargeMats;
        private Renderer[] checkpointStrips;
        private readonly Renderer[] gateFloorStrips = new Renderer[0];
        private Transform[,] wallParts;
        private Transform[,] wallLockAnchors, lockBodies, lockChecks;
        private Renderer[,] lockCores;
        private Transform[] wallBars;
        private Renderer[,] windowTicks;
        private Light doubleBayBeacon;
        private Transform[] wallSeams;
        private Renderer[,] wallLamps;
        private Renderer finalBurst;
        private Renderer finishRing;
        private Renderer[] crackRoots;
        private Transform[] batteryRoots;
        private Renderer[] batteryHalos;

        // ── 路线：悬挂式磁轨 + 三相航道 ─────────────────────────────────
        private void BuildRoute()
        {
            route = Child("Route", transform);
            float length = DetachPodCourse.SharpTravel;
            float half = length * .5f;

            // 磁轨主梁 + 侧梁 + 下层弦杆
            // 甲板分段板（交替钢色 + 倒角缝，避免整块 10m 平板）
            int plateIndex = 0;
            for (float z = 0f; z < length; z += 10.5f, plateIndex++)
            {
                float len = Mathf.Min(10.44f, length - z);
                Solid("Track plate", route, new Vector3(0f, -.62f, z + len * .5f), new Vector3(10.4f, .22f, Mathf.Max(.2f, len - .07f)),
                    plateIndex % 2 == 0 ? matSteelDark : matHullDark, .08f).receiveShadows = true;
            }
            var hazardMat = SignalMat("hazard-band", new Color(1f, .58f, .16f), .72f);
            for (int side = -1; side <= 1; side += 2)
            {
                Solid("Guide girder", route, new Vector3(side * 5.3f, -.3f, half), new Vector3(.42f, .72f, length), matHullDark, .09f);
                Solid("Girder cap", route, new Vector3(side * 5.3f, .09f, half), new Vector3(.5f, .12f, length), matSteel, .04f);
                Solid("Girder stripe", route, new Vector3(side * 5.07f, -.32f, half), new Vector3(.06f, .16f, length), matGold, .02f);
                Cyl("Copper conduit", route, new Vector3(side * 5.62f, -.22f, half), .16f, length, matCopper, 2, null, 18);
                Cyl("Coolant line", route, new Vector3(side * 5.68f, -.62f, half), .07f, length, matSteel, 2, null, 16);
                Solid("Lower chord", route, new Vector3(side * 4.1f, -1.22f, half), new Vector3(.3f, .3f, length), matSteelDark, .06f);
            }
            for (float z = 12f; z < length; z += 13.5f)
                Solid("Cross tie", route, new Vector3(0f, -1.02f, z), new Vector3(9.2f, .26f, .42f), matHullDark, .06f);
            // （不铺地面：轨道悬在深井雾里，靠灯柱、塔楼与雾做纵深）

            // 道线：三条航道中心发光线（目标道高亮）+ 两条分隔护栏
            float[] lanes = { -1f, 0f, 1f };
            for (int i = 0; i < 3; i++)
            {
                laneMats[i] = SignalMat("lane-" + i, ChargeColor, .42f, false, true);
                laneStrips[i] = FlatStrip("Lane center light", route, lanes[i] * DetachPodCourse.LaneOffset, -6f, length, .42f, laneMats[i]);
            }
            for (int side = -1; side <= 1; side += 2)
            {
                Solid("Lane divider", route, new Vector3(side * DetachPodCourse.LaneOffset * .5f, -.52f, half),
                    new Vector3(.16f, .18f, length), matSteel, .04f);
                Solid("Divider rivet strip", route, new Vector3(side * DetachPodCourse.LaneOffset * .5f, -.41f, half),
                    new Vector3(.05f, .03f, length), matGold, .012f);
            }
            Solid("Rail edge gold", route, new Vector3(0f, 0f, 0f), new Vector3(.01f, .01f, .01f), matGold, .01f);
            BuildBend(route);

            // 航道闸
            matCurtain = SignalMat("gate-curtain", new Color(1f, .55f, .3f), .5f, false, true);
            for (int i = 0; i < DetachPodCourse.Gates.Length; i++)
            {
                DetachPodCourse.Gate gate = DetachPodCourse.Gates[i];
                var portal = Child("Gate " + i, route);
                portal.localPosition = new Vector3(0f, 0f, gate.Travel);
                for (int side = -1; side <= 1; side += 2)
                {
                    Solid("Gate leg", portal, new Vector3(side * 6.45f, 1.55f, 0f), new Vector3(.62f, 3.1f, .86f), matHullDark, .1f);
                    Solid("Gate leg trim", portal, new Vector3(side * 6.04f, 1.5f, 0f), new Vector3(.1f, 2.2f, .9f), matGold, .03f);
                    Solid("Gate leg foot", portal, new Vector3(side * 6.45f, .12f, 0f), new Vector3(1.0f, .34f, 1.2f), matSteel, .07f);
                    Sphere("Gate beacon", portal, new Vector3(side * 6.45f, 3.2f, 0f), .14f, coreCyan);
                }
                Solid("Gate lintel", portal, new Vector3(0f, 3.26f, 0f), new Vector3(13.4f, .5f, .92f), matHullDark, .1f);
                Solid("Gate lintel plate", portal, new Vector3(0f, 3.5f, -.08f), new Vector3(6.2f, .22f, .5f), matSteel, .05f);
                FlatStrip("Gate hazard band", portal, 0f, -1.55f, -.88f, 10.3f, hazardMat);
                FlatStrip("Gate hazard band thin", portal, 0f, -2.12f, -1.88f, 10.3f, hazardMat);
                for (int lane = -1; lane <= 1; lane++)
                {
                    float x = lane * DetachPodCourse.LaneOffset;
                    bool open = Mathf.Abs(lane - gate.Lane) < .5f;
                    // 顶灯 + 关闭道能量帘 / 开启道地标
                    Sphere("Lane lamp", portal, new Vector3(x, 3.04f, -.32f), .11f,
                        open ? coreCyan : coreGold);
                    if (open)
                    {
                        float safe = DetachPodCourse.NearMissEdge * DetachPodCourse.LaneOffset;
                        float edge = DetachPodCourse.GateTolerance * DetachPodCourse.LaneOffset;
                        FlatStrip("Clear center", portal, x, -1.1f, 1.1f, safe * 2f, sigMint);
                        foreach (int side in new[] { -1, 1 })
                        {
                            FlatStrip("Scrape band", portal, x + side * (safe + edge) * .5f, -1.1f, 1.1f, edge - safe, sigGold);
                            FlatStrip("Gate limit", portal, x + side * edge, -1.2f, 1.2f, .11f, sigRed);
                        }
                    }
                    else
                    {
                        var curtain = Child("Lane curtain", portal);
                        curtain.localPosition = new Vector3(x, 1.42f, 0f);
                        Sheet("Curtain", curtain, Vector3.zero, new Vector2(2.5f, 2.55f), matCurtain);
                        Sheet("Curtain core", curtain, new Vector3(0f, 0f, -.02f), new Vector2(1.9f, 2.3f), sigWarm);
                        Solid("Curtain emitter top", portal, new Vector3(x, 2.72f, 0f), new Vector3(2.1f, .14f, .3f), matSpine, .04f);
                        Solid("Curtain emitter bottom", portal, new Vector3(x, .1f, 0f), new Vector3(2.1f, .14f, .3f), matSpine, .04f);
                    }
                }
            }

            // 墙 / 终点双色门
            int wallCount = DetachPodCourse.WallSpecs.Length;
            wallParts = new Transform[wallCount, 2];
            wallLockAnchors = new Transform[wallCount, 2];
            lockBodies = new Transform[wallCount, 2];
            lockChecks = new Transform[wallCount, 2];
            lockCores = new Renderer[wallCount, 2];
            wallBars = new Transform[wallCount];
            windowTicks = new Renderer[wallCount, 10];
            wallSeams = new Transform[wallCount];
            wallLamps = new Renderer[wallCount, 2];
            for (int i = 0; i < wallCount; i++)
            {
                var spec = DetachPodCourse.WallSpecs[i];
                bool final = spec.Kind == DetachPodCourse.WallKind.FinalGate;
                float height = final ? 4.3f : 2.9f;
                float halfW = final ? 3.5f : 3.25f;
                float thick = final ? .62f : .46f;
                var wall = Child("Wall " + i, final ? terminalRoute : route);
                wall.localPosition = new Vector3(0f, 0f, spec.Travel);
                for (int side = -1; side <= 1; side += 2)
                {
                    Solid("Wall pylon", wall, new Vector3(side * 7.05f, height * .5f + .15f, .1f),
                        new Vector3(.72f, height + 1.4f, 1.0f), matSteelDark, .12f);
                    Solid("Wall pylon trim", wall, new Vector3(side * 6.64f, height * .52f, .1f),
                        new Vector3(.1f, height * .7f, 1.04f), matGold, .03f);
                    wallLamps[i, side == -1 ? 0 : 1] = Sphere("Wall status lamp", wall,
                        new Vector3(side * 7.05f, height + 1.02f, .1f), .17f, coreRed);
                }
                Solid("Wall lintel", wall, new Vector3(0f, height + .38f, .08f), new Vector3(14.9f, .5f, 1.0f),
                    matSteelDark, .1f, shadows: spec.Parts == 3);
                FlatStrip("Wall hazard band", wall, 0f, -1.75f, -1.05f, 11.6f, hazardMat);
                FlatStrip("Wall hazard band thin", wall, 0f, -2.32f, -2.06f, 11.6f, hazardMat);
                for (int part = 0; part < 2; part++)
                {
                    int bit = part == 0 ? 1 : 2;
                    if ((spec.Parts & bit) == 0) continue;
                    bool single = spec.Parts == 1 || spec.Parts == 2;
                    float cx = single ? 0f : (part == 0 ? -(halfW + .12f) : halfW + .12f);
                    float w = single ? halfW * 2f + .24f : halfW;
                    var partRoot = Child("Armor part " + part, wall);
                    wallParts[i, part] = partRoot;
                    Solid("Wall armor", partRoot, new Vector3(cx, height * .5f, 0f), new Vector3(w, height, thick),
                        part == 0 ? matWallRed : matWallBlue, .1f);
                    Solid("Wall armor plate", partRoot, new Vector3(cx, height * .5f, -.12f), new Vector3(w * .78f, height * .74f, thick * .55f),
                        matWallFrame, .06f);
                    Solid("Wall hazard top", partRoot, new Vector3(cx, height - .2f, -.2f), new Vector3(w * .86f, .14f, .18f), matGold, .03f);
                    Solid("Wall hazard bottom", partRoot, new Vector3(cx, .2f, -.2f), new Vector3(w * .86f, .14f, .18f), matGold, .03f);
                    // 发光机关徽记：圆盘 + 极性符号
                    var emblem = Child("Emblem", partRoot);
                    emblem.localPosition = new Vector3(cx, height * .52f, -thick * .5f - .16f);
                    lockBodies[i, part] = emblem;
                    var impact = Child("Lock surface impact", partRoot);
                    impact.localPosition = new Vector3(cx, height * .52f, -thick * .5f - 1.12f);
                    wallLockAnchors[i, part] = impact;
                    Material core = part == 0 ? corePos : coreNeg;
                    Cyl("Emblem disc", emblem, Vector3.zero, .92f, .12f, matSpine, 2, null, 30);
                    lockCores[i, part] = Sphere("Emblem core", emblem, new Vector3(0f, 0f, -.14f), .68f, core);
                    if (part == 0)
                    {
                        Solid("Emblem bar H", emblem, new Vector3(0f, 0f, -.83f), new Vector3(1.02f, .17f, .07f), matSpine, .035f);
                        Solid("Emblem bar V", emblem, new Vector3(0f, 0f, -.83f), new Vector3(.17f, 1.02f, .07f), matSpine, .035f);
                    }
                    else
                    {
                        Solid("Emblem bar", emblem, new Vector3(0f, 0f, -.83f), new Vector3(1.02f, .17f, .07f), matSpine, .035f);
                    }
                    var check = Child("Confirmed mechanical latch", partRoot);
                    check.localPosition = impact.localPosition;
                    lockChecks[i, part] = check;
                    Solid("Latch recess", check, new Vector3(0f, 0f, .17f), new Vector3(1.30f, 1.30f, .12f), matSpine, .09f);
                    Solid("Check short", check, new Vector3(-.20f, -.16f, .07f), new Vector3(.33f, .11f, .13f),
                        coreCyan, .025f, Quaternion.Euler(0, 0, -42));
                    Solid("Check long", check, new Vector3(.10f, -.07f, .07f), new Vector3(.63f, .105f, .13f),
                        coreCyan, .025f, Quaternion.Euler(0, 0, 39));
                }
                if (spec.Parts == 3)
                {
                    // 双色墙中缝连锁灯柱（破门后隐藏）
                    var seam = Child("Seam", wall);
                    wallSeams[i] = seam;
                    Solid("Seam lock", seam, new Vector3(0f, height * .5f, -.3f), new Vector3(.2f, height * .9f, .2f), matGold, .04f);
                    Sphere("Seam core", seam, new Vector3(0f, height * .52f, -.44f), .26f, coreWarm);
                    var barrier = Child("Full-span closed barrier", wall);
                    wallBars[i] = barrier;
                    for (int rail = 0; rail < 3; rail++)
                        Solid("Compression bar", barrier, new Vector3(0, .52f + rail * height * .34f, .28f),
                            new Vector3(14.2f, .47f, .58f), matWallFrame, .07f, shadows: true);
                    for (int pillar = -5; pillar <= 5; pillar++)
                        Solid("Pressure grille", barrier, new Vector3(pillar * 1.19f, height * .41f, .37f),
                            new Vector3(.23f, height * .85f, .34f), matSpine, .027f);
                    for (int tick = 0; tick < 10; tick++)
                        windowTicks[i, tick] = Solid("Lock window segment", seam,
                            new Vector3((tick - 4.5f) * .34f, height + .13f, -.51f), new Vector3(.27f, .12f, .07f),
                            coreWarm, .014f);
                    foreach (int side in new[] { -1, 1 })
                        Solid("Lock feed to seam", seam, new Vector3(side * 1.59f, height * .36f, -.68f),
                            new Vector3(2.8f, .09f, .09f), matGold, .014f, Quaternion.Euler(0, 0, 3f * side));
                    if (Mathf.Abs(spec.Travel - 600f) < .01f) BuildDoubleBayReveal(wall);
                }
                if (final)
                {
                    // 门后光幕（破门后打开）
                    finalBurst = Sheet("Final burst", wall, new Vector3(0f, 2.2f, .6f), new Vector2(9f, 4.6f),
                        ShaftMat("final-shaft", new Color(1f, .86f, .6f, .3f)));
                    finalBurst.enabled = false;
                }
            }

            // 裂纹障碍
            int crackCount = DetachPodCourse.CrackSpecs.Length;
            crackRoots = new Renderer[crackCount];
            for (int i = 0; i < crackCount; i++)
            {
                var spec = DetachPodCourse.CrackSpecs[i];
                var root = Child("Crack blocker " + i, route);
                root.localPosition = new Vector3(spec.Lane * DetachPodCourse.LaneOffset, .58f, spec.Travel);
                var body = Solid("Crack crate", root, Vector3.zero, new Vector3(1.15f, 1.15f, .8f), matSteelDark, .1f);
                Solid("Crack band", root, new Vector3(0f, .3f, -.42f), new Vector3(1.06f, .16f, .06f), matGold, .03f);
                Solid("Crack band", root, new Vector3(0f, -.3f, -.42f), new Vector3(1.06f, .16f, .06f), matGold, .03f);
                Sphere("Crack core", root, new Vector3(0f, 0f, -.4f), .2f, coreRed);
                crackRoots[i] = body;
            }

            // 电池
            int batteryCount = DetachPodCourse.BatterySpecs.Length;
            batteryRoots = new Transform[batteryCount];
            batteryHalos = new Renderer[batteryCount];
            var goldRing = SignalRingMat("battery-ring", GoldColor, .9f);
            for (int i = 0; i < batteryCount; i++)
            {
                var root = Child("Battery " + i, route);
                root.localPosition = new Vector3(0f, 1.05f, DetachPodCourse.BatterySpecs[i]);
                SolidCyl("Battery cell", root, Vector3.zero, .17f, .52f, matGold, 0, null, 20);
                Sphere("Battery cap top", root, new Vector3(0f, .3f, 0f), .11f, coreWarm);
                Sphere("Battery cap bottom", root, new Vector3(0f, -.3f, 0f), .11f, coreWarm);
                Solid("Battery band", root, new Vector3(0f, .02f, 0f), new Vector3(.4f, .1f, .4f), matSpine, .04f);
                batteryRoots[i] = root;
                var halo = Sheet("Battery halo", route, new Vector3(0f, .14f, DetachPodCourse.BatterySpecs[i]),
                    new Vector2(1.7f, 1.7f), goldRing, Quaternion.Euler(90f, 0f, 0f));
                batteryHalos[i] = halo;
            }

            // 检查点光带
            checkpointStrips = new Renderer[DetachPodCourse.Checkpoints.Length - 1];
            for (int i = 1; i < DetachPodCourse.Checkpoints.Length; i++)
            {
                float z = DetachPodCourse.Checkpoints[i];
                checkpointStrips[i - 1] = FlatStrip("Checkpoint strip", route, 0f, z - 1.4f, z + 1.4f, 9.4f, sigMint);
                for (int side = -1; side <= 1; side += 2)
                {
                    Solid("Checkpoint post", route, new Vector3(side * 5.0f, .18f, z), new Vector3(.24f, .8f, .24f), matSteel, .05f);
                    Sphere("Checkpoint light", route, new Vector3(side * 5.0f, .68f, z), .1f, coreCyan);
                }
            }

            // 充能窗：地面暖光垫 + 悬吊暖灯 + 光锥
            chargePads = new Renderer[DetachPodCourse.ChargeWindows.Length];
            chargeShafts = new Renderer[DetachPodCourse.ChargeWindows.Length];
            chargeLamps = new Renderer[DetachPodCourse.ChargeWindows.Length];
            chargeMats = new Material[DetachPodCourse.ChargeWindows.Length];
            for (int i = 0; i < DetachPodCourse.ChargeWindows.Length; i++)
            {
                float z = DetachPodCourse.ChargeWindows[i];
                float lampX = z >= DetachPodCourse.DoubleSectionStart && z < DetachPodCourse.DoubleSectionEnd ? -5.8f : 0f;
                chargeMats[i] = new Material(shaftLightShader != null ? shaftLightShader : Shader.Find("Standard"))
                {
                    color = new Color(1f, .84f, .58f, .09f)
                };
                Own(chargeMats[i]);
                chargePads[i] = Sheet("Charge pool", route, new Vector3(0f, -.44f, z), new Vector2(7.8f, 8.6f), chargeMats[i],
                    Quaternion.Euler(90f, 0f, 0f));
                chargeShafts[i] = Sheet("Charge shaft", route, new Vector3(lampX, 3.4f, z), new Vector2(4.6f, 4.4f), shaftWarm);
                if (lampX == 0f) Cyl("Lamp rod", route, new Vector3(0f, 7.8f, z), .04f, 4.8f, matSpine, 0, null, 12);
                else Solid("Side lamp bracket", route, new Vector3(-6.5f, 5.38f, z), new Vector3(1.65f, .14f, .24f), matSteel, .025f);
                Solid("Lamp housing", route, new Vector3(lampX, 5.2f, z), new Vector3(1.0f, .22f, .5f), matSpine, .07f);
                Solid("Lamp trim", route, new Vector3(lampX, 5.33f, z), new Vector3(1.12f, .05f, .6f), matGold, .02f);
                chargeLamps[i] = Sphere("Lamp bulb", route, new Vector3(lampX, 5.03f, z), .14f, coreWarm);
                Solid("Lamp halo", route, new Vector3(lampX, 5.07f, z), new Vector3(.62f, .035f, .3f), coreWarm, .02f);
            }

            BuildLandmarks();

            // 底台 / 接收台落地区
            Cyl("Landing pad", terminalRoute, new Vector3(0f, -.52f, PadCenter), 4.45f, .16f, matSteelDark, 0, null, 40);
            Cyl("Landing hub", terminalRoute, new Vector3(0f, -.4f, PadCenter), 1.25f, .07f, matSteel, 0, null, 30);
            Sheet("Landing gold ring", terminalRoute, new Vector3(0f, -.44f, PadCenter), new Vector2(6.9f, 6.9f),
                SignalRingMat("landing-gold", GoldColor, .72f), Quaternion.Euler(90f, 0f, 0f));
            Sheet("Landing gold ring inner", terminalRoute, new Vector3(0f, -.445f, PadCenter), new Vector2(3.5f, 3.5f),
                SignalRingMat("landing-inner", GoldColor, .5f), Quaternion.Euler(90f, 0f, 0f));
            finishRing = Sheet("Finish ring", terminalRoute, new Vector3(0f, -.36f, PadCenter),
                new Vector2(6.6f, 6.6f), SignalRingMat("finish-ring", MintColor, .42f), Quaternion.Euler(90f, 0f, 0f));
            FlatStrip("Finish gate line", terminalRoute, 0f, DetachPodCourse.FinishTravel - .65f, DetachPodCourse.FinishTravel - .47f, 7.6f,
                SignalMat("finish-line", MintColor, .34f));
            for (int side = -1; side <= 1; side += 2)
            {
                Solid("Landing beacon", terminalRoute, new Vector3(side * 5.9f, 2.4f, PadCenter),
                    new Vector3(.55f, 5.2f, .55f), matSteelDark, .1f);
                Sphere("Landing beacon lamp", terminalRoute, new Vector3(side * 5.9f, 5.12f, PadCenter), .2f, coreWarm);
                Sheet("Landing beacon shaft", terminalRoute, new Vector3(side * 5.9f, 2.2f, PadCenter),
                    new Vector2(3.4f, 4.8f), ShaftMat("shaft-warm", new Color(.96f, .82f, .58f, .09f)));
            }
            Solid("Receiver arch beam", terminalRoute, new Vector3(0f, 6.0f, DetachPodCourse.FinishTravel + 16f),
                new Vector3(14.2f, .6f, 1.0f), matSteelDark, .12f);
            for (int side = -1; side <= 1; side += 2)
                Solid("Receiver arch leg", terminalRoute, new Vector3(side * 6.9f, 3.0f, DetachPodCourse.FinishTravel + 16f),
                    new Vector3(.8f, 6.4f, 1.0f), matSteelDark, .12f);
            for (int i = -2; i <= 2; i++)
                Sphere("Receiver arch lamp", terminalRoute, new Vector3(i * 2.4f, 5.62f, DetachPodCourse.FinishTravel + 15.6f), .15f, coreWarm);
        }

        private void BuildDoubleBayReveal(Transform frame)
        {
            var bay = Child("Door reveal", frame);
            bay.localPosition = new Vector3(0, 0, 10.5f);
            for (int side = -1; side <= 1; side += 2)
            {
                Solid("Reveal buttress", bay, new Vector3(side * 6.55f, 4f, 0), new Vector3(1.1f, 8.9f, 1.5f),
                    matSteelDark, .16f, shadows: true);
                for (int cell = 0; cell < 4; cell++)
                    Solid("Warm window behind wall", bay, new Vector3(side * 6.01f, 2.4f + cell * 1.3f, -.79f),
                        new Vector3(.42f, .78f, .08f), coreWarm, .037f);
            }
            Solid("Reveal header", bay, new Vector3(0, 8f, 0), new Vector3(13.2f, .72f, 1.35f), matSpine, .12f);
            var lamp = Child("Light from open bay", frame);
            lamp.localPosition = new Vector3(0, 4.8f, 6.7f);
            lamp.localRotation = Quaternion.LookRotation(new Vector3(0, -.57f, -1));
            doubleBayBeacon = lamp.gameObject.AddComponent<Light>();
            doubleBayBeacon.type = LightType.Spot;
            doubleBayBeacon.color = new Color(1f, .78f, .47f);
            doubleBayBeacon.intensity = 2.5f;
            doubleBayBeacon.spotAngle = 108f;
            doubleBayBeacon.range = 26f;
            doubleBayBeacon.enabled = false;
        }

        // ── 场景：塔柱、吊臂灯、远景竖井、管线桥、电缆 ─────────────────
        private void BuildScenery()
        {
            scenery = Child("Scenery", transform);
            var cableMat = Own(new Material(glowShader != null ? glowShader : (signalShader != null ? signalShader : Shader.Find("Standard"))));
            float length = DetachPodCourse.SharpTravel - 18f;
            Vector3[] prevTop = null;
            int pylonIndex = 0;
            for (float z = 26f; z < length; z += 52f, pylonIndex++)
            {
                int zone = ZoneFor(z);
                float height = 8.6f + (pylonIndex % 3) * 1.4f;
                for (int side = -1; side <= 1; side += 2)
                {
                    float x = side * 8.9f;
                    Solid("Pylon column", scenery, new Vector3(x, height * .5f - 1.0f, z), new Vector3(.82f, height + 1.4f, .9f), matPillar[zone], .11f);
                    Solid("Pylon base", scenery, new Vector3(x, -.55f, z), new Vector3(1.75f, .8f, 1.75f), matSteelDark, .12f);
                    Cyl("Pylon copper riser", scenery, new Vector3(x - side * .5f, 3.2f, z + .3f), .11f, height * .78f, matCopper, 0, null, 14);
                    Solid("Pylon conduit box", scenery, new Vector3(x - side * .52f, 5.3f, z + .42f), new Vector3(.34f, .46f, .28f), matSteelDark, .04f);
                    Solid("Pylon warm marker", scenery, new Vector3(x - side * .52f, 5.3f, z + .28f), new Vector3(.2f, .16f, .05f), coreWarm, .015f);
                    Solid("Pylon cap", scenery, new Vector3(x, height + .3f, z), new Vector3(1.25f, .42f, 1.35f), matSteel, .08f);
                    Solid("Pylon gold band", scenery, new Vector3(x, 2.2f, z), new Vector3(1.12f, .2f, 1.22f), matGold, .04f);
                    Solid("Pylon gold band", scenery, new Vector3(x, height - 1.4f, z), new Vector3(1.12f, .16f, 1.22f), matGold, .04f);
                    // 吊臂：伸向航道上方的暖/冷灯
                    float armY = height + .1f, armX = side * 6.7f;
                    Solid("Light arm", scenery, new Vector3(side * 7.7f, armY, z), new Vector3(2.7f, .22f, .3f), matSteel, .05f);
                    Solid("Lamp head", scenery, new Vector3(armX, armY - .24f, z), new Vector3(.9f, .28f, .62f), matSpine, .07f);
                    bool warm = (pylonIndex + (side > 0 ? 1 : 0)) % 2 == 0;
                    Sphere("Lamp bulb", scenery, new Vector3(armX, armY - .44f, z), .15f, warm ? coreWarm : coreCyan);
                    Sheet("Lamp shaft", scenery, new Vector3(armX, armY - 2.7f, z), new Vector2(4.4f, 4.4f),
                        warm ? ShaftMat("shaft-warm", new Color(.96f, .82f, .58f, .09f))
                             : ShaftMat("shaft-cyan", new Color(.32f, .74f, .96f, .08f)));
                    // 顶部信标 + 天线
                    Sphere("Pylon beacon", scenery, new Vector3(x, height + .7f, z), .13f, coreCyan);
                    Cyl("Antenna", scenery, new Vector3(x, height + 1.5f, z), .045f, 1.8f, matSpine, 0, null, 10);
                    // 斜撑
                    Solid("Pylon brace", scenery, new Vector3(side * 7.4f, 5.2f, z), new Vector3(3.6f, .18f, .24f), matSteelDark, .05f, Quaternion.Euler(0f, 0f, side * 38f));
                }
                // 每两根塔柱之间拉一根跨线电缆（略下垂）
                if (prevTop != null) BuildCable(scenery, cableMat, prevTop, new Vector3(-8.9f, height + .7f, z), new Vector3(8.9f, height + .7f, z), .05f, true);
                prevTop = new[] { new Vector3(-8.9f, height + .7f, z), new Vector3(8.9f, height + .7f, z) };

                // 远景塔楼（带暖色检修窗）
                if (pylonIndex % 2 == 0)
                {
                    for (int side = -1; side <= 1; side += 2)
                    {
                        int index = pylonIndex / 2;
                        float tx = side * (15.5f + (index % 3) * 3.4f);
                        float th = 13f + (index % 4) * 2.4f;
                        float tz = z + 24f;
                        Solid("Far tower", scenery, new Vector3(tx, th * .5f - 2.6f, tz), new Vector3(3.4f, th, 5.2f), matPillar[zone], .16f);
                        Solid("Far tower cap", scenery, new Vector3(tx, th - 2.4f, tz), new Vector3(3.9f, .4f, 5.7f), matSteelDark, .08f);
                        for (int w = 0; w < 3; w++)
                        {
                            float wz = tz - 1.5f + w * 1.5f;
                            float wy = th * .5f - 1.5f + ((w + index) % 3) * 1.7f;
                            Solid("Tower window", scenery, new Vector3(tx - side * 1.72f, wy, wz), new Vector3(.06f, .34f, .78f),
                                (w + index) % 2 == 0 ? coreWarm : coreCyan, .02f);
                        }
                        Solid("Tower gantry", scenery, new Vector3(tx - side * 2.6f, th - 4.2f, tz), new Vector3(2.6f, .2f, .3f), matSteelDark, .05f);
                    }
                }
            }
            // 远景竖井侧壁与扶壁：填住两侧纵深
            for (float z = 130f; z < length; z += 148f)
            {
                int index = Mathf.RoundToInt(z / 148f);
                for (int side = -1; side <= 1; side += 2)
                {
                    float wx = side * (26f + (index % 2) * 5f);
                    float wz = z + 30f;
                    Solid("Shaft wall", scenery, new Vector3(wx, 6.5f, wz), new Vector3(7f, 30f, 18f), matPillar[ZoneFor(z)], .4f);
                    Solid("Shaft buttress", scenery, new Vector3(wx - side * 4.1f, 3.6f, wz - 3f), new Vector3(1.8f, 21f, 3.4f), matSteelDark, .16f);
                    Solid("Shaft beam", scenery, new Vector3(wx - side * 4.2f, 9.5f, wz + 4f), new Vector3(2.4f, .9f, 16f), matSteelDark, .1f);
                    for (int k = 0; k < 3; k++)
                        Solid("Shaft window", scenery, new Vector3(wx - side * 3.46f, 3.2f + k * 3.4f + index % 2, wz - 4f + k * 4.2f),
                            new Vector3(.08f, .5f, 1.5f), (k + index) % 2 == 0 ? coreWarm : coreCyan, .02f);
                }
            }
            // 轨道下层弦杆警示灯：给“悬空轨道”一点向下的纵深线索
            for (float z = 44f; z < length; z += 46f)
            {
                for (int side = -1; side <= 1; side += 2)
                    Sphere("Lower chord beacon", scenery, new Vector3(side * 4.1f, -1.38f, z), .075f,
                        ((int)(z / 46f) & 1) == 0 ? coreWarm : coreCyan);
            }
            // 远景巨型风扇（缓慢旋转增加生气）
            BuildFarFan(scenery, new Vector3(-17f, 5.5f, 300f), 3.0f, 1);
            BuildFarFan(scenery, new Vector3(17.5f, 6.2f, 760f), 3.4f, -1);
            BuildFarFan(scenery, new Vector3(-16.5f, 5.8f, 1090f), 3.2f, 1);
        }

        private void BuildCable(Transform parent, Material material, Vector3[] a, Vector3 b1, Vector3 b2, float width, bool skipFirst)
        {
            // 从 a[0] 到 b1、a[1] 到 b2 的两根下垂电缆 + 一根横跨
            for (int k = 0; k < 2; k++)
            {
                Vector3 p0 = a[k], p1 = k == 0 ? b1 : b2;
                var go = new GameObject("Cable");
                go.transform.SetParent(parent, false);
                var line = go.AddComponent<LineRenderer>();
                line.sharedMaterial = material;
                line.positionCount = 9;
                line.widthMultiplier = width;
                line.useWorldSpace = true;
                line.shadowCastingMode = ShadowCastingMode.Off;
                line.startColor = line.endColor = new Color(.36f, .55f, .68f, .38f);
                for (int i = 0; i < 9; i++)
                {
                    float t = i / 8f;
                    Vector3 p = Vector3.Lerp(p0, p1, t);
                    p.y -= Mathf.Sin(t * Mathf.PI) * 1.25f;
                    line.SetPosition(i, p);
                }
            }
        }

        private void BuildFarFan(Transform parent, Vector3 position, float radius, int spin)
        {
            var holder = Child("Far fan", parent);
            holder.localPosition = position;
            Solid("Fan ring", holder, Vector3.zero, new Vector3(radius * 2.5f, radius * 2.5f, .25f), matSteelDark, .2f);
            var rotor = Child("Rotor", holder);
            rotor.localPosition = new Vector3(0f, 0f, -.2f);
            for (int i = 0; i < 4; i++)
                Solid("Fan blade", rotor, Quaternion.Euler(0f, 0f, i * 45f) * new Vector3(0f, radius * .62f, 0f),
                    new Vector3(.42f, radius * 1.15f, .12f), matPillar[ZoneFor(position.z)], .05f, Quaternion.Euler(0f, 0f, i * 45f));
            Sphere("Fan hub", rotor, Vector3.zero, radius * .2f, matGold);
            fanRotors.Add((rotor, spin * 24f));
        }

        private readonly List<(Transform Rotor, float Speed)> fanRotors = new List<(Transform, float)>();

        private static int ZoneFor(float z)
        {
            for (int i = DetachPodCourse.ZoneBounds.Length - 2; i >= 0; i--)
                if (z >= DetachPodCourse.ZoneBounds[i]) return i;
            return 0;
        }

        private Renderer FlatStrip(string name, Transform parent, float x, float z0, float z1, float width, Material material)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var mesh = Own(new Mesh { name = "FlatStrip" });
            float x0 = x - width * .5f, x1 = x + width * .5f;
            mesh.SetVertices(new List<Vector3>
            {
                new Vector3(x0, 0f, z0), new Vector3(x1, 0f, z0), new Vector3(x1, 0f, z1), new Vector3(x0, 0f, z1)
            });
            mesh.SetUVs(0, new List<Vector2>
            {
                new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(1f, 0f)
            });
            mesh.SetNormals(new List<Vector3> { Vector3.up, Vector3.up, Vector3.up, Vector3.up });
            mesh.SetTriangles(new[] { 0, 2, 1, 0, 3, 2 }, 0);
            mesh.RecalculateBounds();
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            return renderer;
        }

        // ── 每帧更新：槽位状态 / 墙 / 闸 / 裂纹 / 电池 / 充电窗 / 风扇 ────
        private void UpdateWorld(float realDt)
        {
            var ringWarn = SignalRingMat("slotring-warn", WarnColor, .98f);
            var ringSharp = SignalRingMat("slotring-sharp", MintColor, .98f);
            for (int cabin = 0; cabin < 2; cabin++)
            {
                DetachPodCourse.Ball ball = course.Balls[cabin];
                UpdateSlotClamps(cabin, ball);
                for (int slot = 0; slot < 3; slot++)
                {
                    bool occupied = ball.Slot == slot;
                    Material ring = occupied ? ringLive[slot] : ringIdle[slot];
                    if (course.ChargeMismatch && slot == DetachPodCourse.SlotCharge) ring = ringWarn;
                    if (course.SharpSteer && slot == DetachPodCourse.SlotSteer) ring = ringSharp;
                    slotRings[cabin, slot].sharedMaterial = ring;
                    // 入槽进度反馈：候选槽随坐稳进度长大提亮
                    float progress = !occupied && ball.Candidate == slot ? Mathf.Clamp01(ball.Dwell / DetachPodCourse.SlotSettleTime) : 0f;
                    if (progress > .01f)
                    {
                        slotRings[cabin, slot].sharedMaterial = ringLive[slot];
                        slotCores[cabin, slot].sharedMaterial = ball.Charge > 0 ? corePos : coreNeg;
                    }
                    float pulse = occupied ? 1.06f + .05f * Mathf.Sin(Time.unscaledTime * 8f) : 1f + progress * .22f;
                    slotRings[cabin, slot].transform.localScale = new Vector3(.98f * pulse, .98f * pulse, 1f);
                    slotCores[cabin, slot].transform.localScale = Vector3.one * (occupied ? .2f : .12f + progress * .12f);
                }
            }

            // 墙：护板 / 徽记可见性 + 状态灯
            for (int i = 0; i < course.Walls.Length; i++)
            {
                DetachPodCourse.Wall wall = course.Walls[i];
                for (int part = 0; part < 2; part++)
                {
                    Transform partRoot = wallParts[i, part];
                    if (partRoot == null) continue;
                    int bit = part == 0 ? 1 : 2;
                    bool broken = !wall.Open && (wall.Broken & bit) != 0;
                    partRoot.gameObject.SetActive(!wall.Open);
                    lockBodies[i, part].gameObject.SetActive(!broken && !wall.Open);
                    lockChecks[i, part].gameObject.SetActive(broken);
                    bool locked = course.CannonTarget(part) == i && course.Balls[part].Slot == DetachPodCourse.SlotCannon;
                    if (lockCores[i, part] != null)
                        lockCores[i, part].sharedMaterial = locked ? part == 0 ? corePos : coreNeg : matSteelDark;
                }
                if (wallBars[i] != null) wallBars[i].gameObject.SetActive(!wall.Open);
                int lit = Mathf.CeilToInt(wall.WindowLeft(course.ActionTime) / DetachPodCourse.DoubleWallWindow * 10);
                for (int tick = 0; tick < 10; tick++)
                    if (windowTicks[i, tick] != null)
                        windowTicks[i, tick].enabled = wall.HalfOpen && tick < lit;
                if (wallSeams[i] != null) wallSeams[i].gameObject.SetActive(!wall.Open);
                Material lampMat = wall.Open ? coreCyan : wall.HalfOpen ? coreWarm : coreRed;
                for (int s = 0; s < 2; s++)
                    if (wallLamps[i, s] != null) wallLamps[i, s].sharedMaterial = lampMat;
            }
            if (doubleBayBeacon != null)
                doubleBayBeacon.enabled = course.Walls[4].Open && course.Travel > 565 && course.Travel < 635;
            if (finalBurst != null) finalBurst.enabled = course.Walls[course.Walls.Length - 1].Open;
            UpdateLandmarks();

            // 裂纹 / 电池
            for (int i = 0; i < course.Cracks.Length; i++)
            {
                bool alive = course.Cracks[i].Alive;
                crackRoots[i].enabled = alive;
                foreach (Transform child in crackRoots[i].transform)
                    if (child.GetComponent<Renderer>() != null) child.GetComponent<Renderer>().enabled = alive;
                if (alive)
                {
                    float pulse = 1f + .04f * Mathf.Sin(Time.unscaledTime * 6.5f + i);
                    crackRoots[i].transform.localScale = Vector3.one * pulse;
                }
            }
            for (int i = 0; i < course.Batteries.Length; i++)
            {
                bool active = !course.Batteries[i].Taken;
                batteryRoots[i].gameObject.SetActive(active);
                if (batteryHalos[i] != null) batteryHalos[i].enabled = active;
                if (!active) continue;
                batteryRoots[i].localPosition = new Vector3(0f, 1.05f + Mathf.Sin(course.Elapsed * 2.6f + i) * .1f, course.Batteries[i].Travel);
                batteryRoots[i].localRotation = Quaternion.Euler(0f, course.Elapsed * 110f, 0f);
                float halo = 1f + .08f * Mathf.Sin(Time.unscaledTime * 5f + i);
                batteryHalos[i].transform.localScale = new Vector3(1.7f * halo, 1.7f * halo, 1f);
            }

            // 航道线：下一道闸的目标道高亮（暖金色呼吸），其余青色低亮
            float highlightLane = 0f;
            bool hasGate = false;
            foreach (DetachPodCourse.Gate gate in DetachPodCourse.Gates)
            {
                if (gate.Travel < course.Travel + DetachPodCourse.ShipNose - .5f) continue;
                highlightLane = gate.Lane;
                hasGate = true;
                break;
            }
            for (int i = 0; i < 3; i++)
            {
                float lane = i - 1;
                bool target = hasGate && Mathf.Abs(lane - highlightLane) < .5f;
                float pulse = .5f + .5f * Mathf.Sin(Time.unscaledTime * 5.2f);
                Color c = target ? SteerColor : ChargeColor;
                float a = target ? .62f + .38f * pulse : .30f + .08f * pulse;
                laneMats[i].color = new Color(c.r, c.g, c.b, a);
            }

            // 充能窗：靠近时暖光呼吸加强
            for (int i = 0; i < chargePads.Length; i++)
            {
                float d = Mathf.Abs(DetachPodCourse.ChargeWindows[i] - course.Travel - 4f);
                float near = Mathf.Clamp01(1f - d / 26f);
                float pulse = .5f + .5f * Mathf.Sin(Time.unscaledTime * 3.4f + i);
                float alpha = .05f + near * (.10f + .06f * pulse);
                chargeMats[i].color = new Color(1f, .84f, .58f, alpha);
                chargePads[i].transform.localScale = new Vector3(7.8f * (1f + near * .05f * pulse), 8.6f * (1f + near * .05f * pulse), 1f);
                chargeShafts[i].enabled = near > .35f;
                if (chargeShafts[i].enabled)
                {
                    float s = .75f + near * .3f + .05f * pulse;
                    chargeShafts[i].transform.localScale = new Vector3(4.6f * s, 4.4f * s, 1f);
                }
                chargeLamps[i].transform.localScale = Vector3.one * (.22f * 2f) * (1f + near * .25f);
            }

            // 闸帘闪烁
            float flick = .32f + .12f * Mathf.Sin(Time.unscaledTime * 13f) + .06f * Mathf.Sin(Time.unscaledTime * 31f);
            matCurtain.color = new Color(1f, .5f, .26f, flick + .2f);

            foreach (var fan in fanRotors)
                if (fan.Rotor != null) fan.Rotor.Rotate(0f, 0f, fan.Speed * realDt, Space.Self);
            if (finishRing != null)
            {
                float pulse = 1f + .04f * Mathf.Sin(Time.unscaledTime * 2.6f);
                finishRing.transform.localScale = new Vector3(6.6f * pulse, 6.6f * pulse, 1f);
            }
        }
    }
}
