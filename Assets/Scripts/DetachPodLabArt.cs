using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace PolarityFacility
{
    // 「正在倒塌的实验室」厂房大厅：车间地面 + 两侧实验墙/管线/机柜 + 柱脚落地 + 破损缺口/瓦砾/倾斜梁板/垂落电缆
    // + 应急红灯/烟柱。把所有原本悬在空中的柱子和远景“落到”一个可读的室内空间里，补足纵深与灾难叙事。
    public sealed partial class DetachPodRun
    {
        private Transform lab;
        private Material dangerMat, smokeMat, wallLampMat, strobeMat, labCableMat, matConcrete;
        private float labTime;
        private readonly List<(float BasePhase, float Speed)> dangerPulses = new List<(float, float)>();

        private void BuildLab()
        {
            lab = Child("Collapsing lab", transform);
            float length = DetachPodCourse.FinishTravel + 48f;
            const float floorY = -2.72f;
            var rng = new System.Random(20261216);
            matConcrete = Surface("concrete-rubble", 2, new Color32(124, 116, 104, 255), .12f, .26f);
            labCableMat = new Material(glowShader != null ? glowShader : (signalShader != null ? signalShader : Shader.Find("Standard")));
            strobeMat = new Material(coreShader != null ? coreShader : Shader.Find("Standard")) { color = new Color(.8f, .2f, .18f) };

            BuildLabFloor(length, floorY, rng);
            BuildLabWalls(length, floorY, rng);
            BuildLabRubble(length, floorY, rng);
        }

        // ── 车间地面：轨道悬在中央地沟上方，两侧为分块钢板 ─────────────────
        private void BuildLabFloor(float length, float floorY, System.Random rng)
        {
            for (float z = 0f; z < length; z += 15f)
            {
                int index = Mathf.RoundToInt(z / 15f);
                for (int side = -1; side <= 1; side += 2)
                {
                    Material plate = ((index + (side > 0 ? 1 : 0)) & 1) == 0 ? matSteelDark : matHullDark;
                    Solid("Lab floor plate", lab, new Vector3(side * 9.55f, floorY, z + 7.5f),
                        new Vector3(5.9f, .24f, 14.86f), plate, .08f);
                    // 板缝金条
                    Solid("Floor seam", lab, new Vector3(side * 9.55f, floorY + .135f, z + .12f),
                        new Vector3(5.7f, .02f, .07f), matGold, .01f);
                    // 地沟盖板边梁（靠轨道一侧）
                    Solid("Trench kerb", lab, new Vector3(side * 6.52f, floorY + .22f, z + 7.5f),
                        new Vector3(.32f, .42f, 14.86f), matSteel, .07f);
                }
            }
            // 地沟内暗色衬底（避免看到天空底色穿帮）
            Solid("Trench bed", lab, new Vector3(0f, floorY - 1.1f, length * .5f),
                new Vector3(11.4f, .3f, length), matSpine, .15f);
            // 柱脚落地：给原有 ±8.9 灯柱补基座
            for (float z = 26f; z < DetachPodCourse.FinishTravel + 40f; z += 52f)
            {
                for (int side = -1; side <= 1; side += 2)
                {
                    Solid("Pylon footing", lab, new Vector3(side * 8.9f, floorY + .42f, z),
                        new Vector3(2.35f, .85f, 2.35f), matSteelDark, .14f);
                    Solid("Pylon footing cap", lab, new Vector3(side * 8.9f, floorY + .92f, z),
                        new Vector3(1.75f, .18f, 1.75f), matSteel, .06f);
                    Solid("Pylon grime", lab, new Vector3(side * 8.9f, floorY + .14f, z),
                        new Vector3(2.9f, .06f, 2.9f), matRubber, .1f);
                }
            }
        }

        // ── 两侧实验墙：分块墙板 + 长管线 + 机柜 + 破口 ───────────────────
        private void BuildLabWalls(float length, float floorY, System.Random rng)
        {
            const float wx = 12.55f, top = 13.4f;
            float wallH = top - floorY;
            float wallMid = (top + floorY) * .5f;

            // 贯通墙脚压条 / 腰线 / 顶部管廊
            for (int side = -1; side <= 1; side += 2)
            {
                Solid("Wall dado", lab, new Vector3(side * (wx - .32f), floorY + .55f, length * .5f),
                    new Vector3(.55f, 1.1f, length), matSteelDark, .1f);
                Solid("Wall gold waistline", lab, new Vector3(side * (wx - .36f), 4.4f, length * .5f),
                    new Vector3(.09f, .2f, length), matGold, .04f);
                Solid("Wall top beam", lab, new Vector3(side * (wx - .45f), top - .35f, length * .5f),
                    new Vector3(.85f, .7f, length), matHullDark, .12f);
                Cyl("Wall copper main", lab, new Vector3(side * (wx - .72f), 7.6f, length * .5f), .18f, length, matCopper, 2, null, 16);
                Cyl("Wall steel main", lab, new Vector3(side * (wx - .68f), 6.95f, length * .5f), .12f, length, matSteel, 2, null, 14);
                Cyl("Wall low conduit", lab, new Vector3(side * (wx - .58f), 2.2f, length * .5f), .1f, length, matSteelDark, 2, null, 12);
            }

            int seg = 0;
            for (float z = 0f; z < length; z += 14f, seg++)
            {
                for (int side = -1; side <= 1; side += 2)
                {
                    bool breached = (seg % 5 == 3 && side == ((seg / 5) & 1) * 2 - 1) || (seg % 9 == 6 && side > 0);
                    Material panel = matPillar[ZoneForLab(z)];
                    if (!breached)
                    {
                        Solid("Lab wall panel", lab, new Vector3(side * wx, wallMid, z + 6f),
                            new Vector3(.62f, wallH, 13.8f), panel, .16f);
                        // 墙板分缝 & 检修口
                        Solid("Wall panel joint", lab, new Vector3(side * (wx - .34f), wallMid, z + .12f),
                            new Vector3(.1f, wallH - .6f, .12f), matSpine, .02f);
                        Solid("Wall recess panel", lab, new Vector3(side * (wx - .34f), 2.9f, z + 6f),
                            new Vector3(.1f, 2.3f, 6.2f), matHullDark, .06f);
                        // 壁挂小灯带
                        Solid("Wall strip light", lab, new Vector3(side * (wx - .42f), 5.6f, z + 6f),
                            new Vector3(.07f, .16f, 4.4f), (seg + (side > 0 ? 1 : 0)) % 3 == 0 ? coreWarm : coreCyan, .02f);
                    }
                    else
                    {
                        BuildLabBreach(side, wx, z + 7f, wallH, wallMid, floorY, rng, seg);
                    }
                }

                // 机柜 / 实验设备（沿墙每段一件，偶尔空缺）
                if (seg % 2 == 0)
                {
                    int side = (seg % 4 == 0) ? -1 : 1;
                    BuildLabRack(side * (wx - 1.15f), floorY + .12f, z + 6.4f, seg);
                }
                // 远处应急警示灯柱（墙顶红灯 + 光晕）
            }

            // 顶棚：桁架 + 屋面板 + 纵向大梁（补掉俯角抬高后画面顶部露黑）
            for (float z = 0f; z < length; z += 14f)
            {
                Solid("Roof truss", lab, new Vector3(0f, top + .28f, z + 7f), new Vector3(wx * 2f + 1.2f, .34f, .5f), matSteelDark, .08f);
                Solid("Roof deck", lab, new Vector3(0f, top + .82f, z + 7f), new Vector3(wx * 2f + 1.4f, .2f, 13.9f), matSpine, .1f);
            }
            for (int side = -1; side <= 1; side += 2)
            {
                Solid("Roof girder", lab, new Vector3(side * 4.3f, top + .55f, length * .5f), new Vector3(.32f, .26f, length), matHullDark, .06f);
                Solid("Roof girder", lab, new Vector3(side * 8.6f, top + .55f, length * .5f), new Vector3(.32f, .26f, length), matHullDark, .06f);
            }
            // 尽头端墙（封住走廊尽头，不再露黑；终点接收台后方）
            Solid("End wall", lab, new Vector3(0f, (top + floorY) * .5f, length - .6f),
                new Vector3(wx * 2f + 1.6f, top - floorY + 1.2f, 1.4f), matSteelDark, .25f);
            Solid("End wall panel", lab, new Vector3(0f, 2.6f, length - 1.34f),
                new Vector3(9.5f, 4.8f, .12f), matHullDark, .08f);
            Solid("End wall band", lab, new Vector3(0f, 5.35f, length - 1.38f), new Vector3(wx * 2f - 2f, .34f, .1f), matGold, .06f);
            Solid("End wall stripe", lab, new Vector3(0f, 8.6f, length - 1.38f), new Vector3(wx * 2f - 4f, .3f, .1f), coreRed, .06f);
            Solid("End wall lamp", lab, new Vector3(-4.4f, 6.2f, length - 1.42f), new Vector3(.6f, .18f, .1f), coreWarm, .03f);
            Solid("End wall lamp", lab, new Vector3(4.4f, 6.2f, length - 1.42f), new Vector3(.6f, .18f, .1f), coreWarm, .03f);
        }

        private void BuildLabRack(float x, float y, float z, int seed)
        {
            float height = 2.1f + (seed % 3) * .45f;
            Solid("Rack plinth", lab, new Vector3(x, y + .14f, z), new Vector3(1.5f, .28f, 2.6f), matSteelDark, .08f);
            Solid("Lab rack", lab, new Vector3(x, y + .28f + height * .5f, z), new Vector3(1.25f, height, 2.3f), matHullDark, .12f);
            Solid("Rack face", lab, new Vector3(x - Mathf.Sign(x) * .64f, y + .28f + height * .55f, z),
                new Vector3(.08f, height * .72f, 1.8f), matDeck, .05f);
            for (int k = 0; k < 3; k++)
            {
                Solid("Rack indicator", lab, new Vector3(x - Mathf.Sign(x) * .7f, y + .55f + k * .42f, z - .55f + (k % 2) * .9f),
                    new Vector3(.06f, .12f, .32f), (k + seed) % 3 == 0 ? coreRed : (k + seed) % 3 == 1 ? coreCyan : coreWarm, .02f);
            }
            Solid("Rack cable riser", lab, new Vector3(x + Mathf.Sign(x) * .1f, y + height + .5f, z + .8f),
                new Vector3(.12f, 1.2f, .12f), matSpine, .03f);
        }

        // 墙体破口：下半残墙 + 倾斜断板 + 外露梁 + 瓦砾 + 垂落电缆 + 烟柱/红警
        private void BuildLabBreach(int side, float wx, float z, float wallH, float wallMid, float floorY,
            System.Random rng, int seed)
        {
            float lowerH = 2.6f + (seed % 3) * .5f;
            Solid("Breach lower wall", lab, new Vector3(side * wx, floorY + lowerH * .5f, z),
                new Vector3(.62f, lowerH, 13.8f), matPillar[ZoneForLab(z)], .16f);
            Solid("Breach lower cap", lab, new Vector3(side * wx, floorY + lowerH + .05f, z),
                new Vector3(.9f, .22f, 13.9f), matSteelDark, .07f);
            // 断面锯齿碎板（倾斜）
            for (int k = 0; k < 4; k++)
            {
                float tz = z - 4.2f + k * 2.8f;
                float h = 1.2f + (float)rng.NextDouble() * 2.2f;
                Solid("Breach jagged slab", lab, new Vector3(side * (wx - .5f - k * .15f), floorY + lowerH + h * .45f, tz),
                    new Vector3(.5f, h, 1.8f), k % 2 == 0 ? matWallRed : matHullDark, .12f,
                    Quaternion.Euler(((float)rng.NextDouble() - .5f) * 34f, 0f, side * (8f + (float)rng.NextDouble() * 22f)));
            }
            // 外露工字梁（悬挑，斜撑到地板）
            Solid("Breach exposed beam", lab, new Vector3(side * (wx - 2.6f), 7.2f, z + 1.4f),
                new Vector3(4.6f, .28f, .46f), matSteelDark, .07f, Quaternion.Euler(0f, 0f, side * -17f));
            Solid("Breach dangling beam", lab, new Vector3(side * (wx - 2.2f), 5.3f, z - 2.6f),
                new Vector3(4.4f, .26f, .42f), matSteel, .07f, Quaternion.Euler(6f, 12f, side * 36f));
            Solid("Breach rebar", lab, new Vector3(side * (wx - 3.4f), 3.2f, z + 3.2f),
                new Vector3(.07f, 5.6f, .07f), matCopper, .02f, Quaternion.Euler(0f, 0f, side * 24f));
            // 垂落电缆（到地面/半空）
            Material cableMat = labCableMat;
            Vector3 wallTop = new Vector3(side * (wx - .8f), 8.2f, z - 1.8f);
            Vector3 ground = new Vector3(side * (wx - 2.8f), floorY + .6f, z - 2.6f);
            BuildCable(lab, cableMat, new[] { wallTop, wallTop + Vector3.forward * 1.2f }, ground, ground + Vector3.forward * .8f, .07f, false);
            // 应急红灯 + 红晕 + 烟柱
            Sphere("Emergency strobe", lab, new Vector3(side * (wx - .55f), 8.2f, z + 4.2f), .2f, strobeMat);
            if (dangerMat == null)
                dangerMat = new Material(shaftLightShader != null ? shaftLightShader : Shader.Find("Standard"));
            var halo = Sheet("Strobe halo", lab, new Vector3(side * (wx - .8f), 8.1f, z + 4.2f),
                new Vector2(4.4f, 4.4f), dangerMat, Quaternion.Euler(0f, side * 25f, 0f));
            halo.shadowCastingMode = ShadowCastingMode.Off;
            if (smokeMat == null)
                smokeMat = new Material(shaftLightShader != null ? shaftLightShader : Shader.Find("Standard"));
            Sheet("Collapse smoke", lab, new Vector3(side * (wx - 3.0f), floorY + 3.2f, z),
                new Vector2(4.6f, 7.6f), smokeMat, Quaternion.identity);
            // 墙顶剥落
            for (int k = 0; k < 3; k++)
            {
                float tz = z - 3.6f + k * 3.4f;
                Solid("Wall scalp", lab, new Vector3(side * (wx - .26f), wallMid + wallH * .5f - .5f, tz),
                    new Vector3(.7f, 1.4f + (float)rng.NextDouble(), 2.4f), matHullDark, .14f,
                    Quaternion.Euler(0f, 0f, side * (-10f - (float)rng.NextDouble() * 16f)));
            }
        }

        // ── 瓦砾：地板散落碎块、倾倒柱段、斜靠残板 ─────────────────────
        private void BuildLabRubble(float length, float floorY, System.Random rng)
        {
            for (float z = 14f; z < length; z += 19f)
            {
                int side = ((int)(z / 19f) & 1) == 0 ? 1 : -1;
                float nearWall = side * (9.1f + (float)rng.NextDouble() * 1.6f);
                // 碎块堆
                int chunks = 3 + (int)(z / 19f) % 3;
                for (int k = 0; k < chunks; k++)
                {
                    float bx = nearWall + ((float)rng.NextDouble() - .5f) * 3.2f;
                    float bz = z + ((float)rng.NextDouble() - .5f) * 6.5f;
                    Vector3 size = new Vector3(.5f + (float)rng.NextDouble() * .9f,
                        .28f + (float)rng.NextDouble() * .55f, .5f + (float)rng.NextDouble() * .8f);
                    Solid("Rubble chunk", lab, new Vector3(bx, floorY + .14f + size.y * .5f, bz), size,
                        k % 3 == 0 ? matConcrete : k % 3 == 1 ? matSteelDark : matHullDark, .07f,
                        Quaternion.Euler(((float)rng.NextDouble() - .5f) * 40f, (float)rng.NextDouble() * 180f,
                            ((float)rng.NextDouble() - .5f) * 30f));
                }
                // 每三堆有一块斜靠的残板 / 倾倒柱段
                if (((int)(z / 19f)) % 3 == 1)
                {
                    Solid("Leaning slab", lab, new Vector3(side * 10.6f, floorY + 1.45f, z + 3.4f),
                        new Vector3(.4f, 3.0f, 2.4f), matPillar[ZoneForLab(z)], .12f,
                        Quaternion.Euler(0f, 14f, side * 42f));
                }
                else if (((int)(z / 19f)) % 3 == 2)
                {
                    Cyl("Fallen column", lab, new Vector3(side * 9.7f, floorY + .55f, z + 2.6f), .42f, 3.6f, matSteelDark, 2,
                        Quaternion.Euler(0f, 24f, 86f), 16);
                    Solid("Fallen column band", lab, new Vector3(side * 9.7f, floorY + .58f, z + 2.6f), new Vector3(.95f, .9f, .95f),
                        matSteel, .08f, Quaternion.Euler(0f, 24f, 86f));
                }
            }
            // 墙顶应急红灯（每 3 段墙一处，常亮闪烁；光晕由 dangerMat 全场脉冲）
            for (float z = 22f; z < length; z += 37f)
            {
                for (int side = -1; side <= 1; side += 2)
                {
                    Sphere("Wall alarm lamp", lab, new Vector3(side * 11.85f, 8.35f, z), .15f, strobeMat);
                    if (((int)(z / 37f)) % 2 == 0)
                        Sheet("Alarm halo", lab, new Vector3(side * 11.6f, 8.3f, z), new Vector2(3.4f, 3.4f),
                            dangerMat ?? (dangerMat = new Material(shaftLightShader != null ? shaftLightShader : Shader.Find("Standard"))),
                            Quaternion.Euler(0f, side * 30f, 0f));
                }
            }
            // 低空烟带：沿走廊常驻几缕，增强坍塌烟尘感
            for (float z = 120f; z < length; z += 205f)
            {
                int side = ((int)(z / 205f) & 1) == 0 ? -1 : 1;
                if (smokeMat == null)
                    smokeMat = new Material(shaftLightShader != null ? shaftLightShader : Shader.Find("Standard"));
                Sheet("Low smoke", lab, new Vector3(side * 10.2f, floorY + 2.7f, z), new Vector2(4.4f, 6.6f), smokeMat);
            }
        }

        private static int ZoneForLab(float z)
        {
            for (int i = DetachPodCourse.ZoneBounds.Length - 2; i >= 0; i--)
                if (z >= DetachPodCourse.ZoneBounds[i]) return i;
            return 0;
        }

        private void UpdateLab(float realDt)
        {
            labTime += realDt;
            float t = labTime;
            float pulse = .55f + .45f * Mathf.Sin(t * 4.4f) * Mathf.Sin(t * .75f + .5f);
            if (dangerMat != null)
                dangerMat.color = new Color(1f, .16f, .14f, .16f + .46f * Mathf.Clamp01(pulse));
            if (smokeMat != null)
            {
                float drift = .11f + .04f * Mathf.Sin(t * .7f) + .015f * Mathf.Sin(t * 1.9f);
                smokeMat.color = new Color(.42f, .48f, .56f, drift);
            }
            if (strobeMat != null)
                strobeMat.color = Color.Lerp(new Color(.32f, .05f, .05f), new Color(1f, .34f, .3f), Mathf.Clamp01(pulse));
        }
    }
}
