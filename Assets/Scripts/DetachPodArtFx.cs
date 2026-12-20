using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace PolarityFacility
{
    // 特效池：磁场光环 / 闪光 / 弹道曳光 / 充能电弧 / 碎片 / 环境浮尘 / 冲刺速度线。
    public sealed partial class DetachPodRun
    {
        private sealed class FxSprite
        {
            internal Transform T;
            internal Renderer R;
            internal Material M;
            internal bool Ring;
            internal bool Active;
            internal Vector3 Vel;
            internal float Age, Life, S0, S1, Spin, Angle;
            internal Vector2 Aspect = Vector2.one;
            internal Color C;
        }

        private sealed class FxDebris
        {
            internal Transform T;
            internal Renderer R;
            internal bool Active;
            internal Vector3 Vel, Axis;
            internal float Age, Life, Spin;
            internal Vector3 BaseScale;
        }

        private sealed class FxDust
        {
            internal Transform T;
            internal Vector3 Pos, Drift;
            internal float Phase;
        }

        private Transform fxRoot;
        private readonly List<FxSprite> fxSprites = new List<FxSprite>();
        private readonly List<FxDebris> fxDebris = new List<FxDebris>();
        private readonly List<FxDust> fxDust = new List<FxDust>();
        private LineRenderer arcLine;
        private LineRenderer[] dashLines;
        private LineRenderer[] tracerLines;
        private readonly float[] tracerAge = { 1f, 1f };
        private readonly float[] tracerLife = { .07f, .07f };
        private readonly Vector3[] tracerFrom = new Vector3[2];
        private readonly Vector3[] tracerTo = new Vector3[2];
        private readonly Color[] tracerColor = new Color[2];
        private int tracerCursor;
        private float dashAge = 1f;
        private Material dustMat, flashMat;
        private int ringCursor, debrisCursor;
        private readonly Vector3[] dustBounds = new Vector3[2];

        private void BuildFx()
        {
            fxRoot = Child("FX", transform);
            Shader sig = signalShader != null ? signalShader : Shader.Find("Standard");
            for (int i = 0; i < 34; i++)
            {
                var go = GameObject.CreatePrimitive(PrimitiveType.Quad);
                go.name = "FxSprite";
                Destroy(go.GetComponent<Collider>());
                go.transform.SetParent(fxRoot, false);
                var renderer = go.GetComponent<Renderer>();
                var material = Own(new Material(sig));
                material.color = new Color(1f, 1f, 1f, 0f);
                renderer.sharedMaterial = material;
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                renderer.receiveShadows = false;
                go.SetActive(false);
                fxSprites.Add(new FxSprite { T = go.transform, R = renderer, M = material });
            }
            for (int i = 0; i < 48; i++)
            {
                var go = new GameObject("FxDebris");
                go.transform.SetParent(fxRoot, false);
                go.AddComponent<MeshFilter>().sharedMesh = BevelMesh(Vector3.one * .22f, .05f);
                var renderer = go.AddComponent<MeshRenderer>();
                renderer.sharedMaterial = matSteelDark;
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                renderer.receiveShadows = false;
                go.SetActive(false);
                float s = Random.Range(.55f, 1.15f);
                fxDebris.Add(new FxDebris { T = go.transform, R = renderer, BaseScale = new Vector3(s, s * Random.Range(.7f, 1.3f), s * Random.Range(.8f, 1.4f)) });
            }
            Shader glow = glowShader != null ? glowShader : sig;
            tracerLines = new[] { MakeLine("Shot tracer A", glow, .16f, 2), MakeLine("Shot tracer B", glow, .16f, 2) };
            arcLine = MakeLine("Charge arc", glow, .07f, 7);
            dashLines = new LineRenderer[8];
            for (int i = 0; i < dashLines.Length; i++) dashLines[i] = MakeLine("Dash streak", glow, .045f, 2);
            flashMat = Own(new Material(sig));
            dustMat = Own(new Material(sig));
            dustMat.color = new Color(.55f, .78f, .92f, .30f);
            if (dustMat.shader.name.StartsWith("Polarity/Facility Signal")) dustMat.SetFloat("_Ring", 0f);
            for (int i = 0; i < 30; i++)
            {
                var go = GameObject.CreatePrimitive(PrimitiveType.Quad);
                go.name = "Dust";
                Destroy(go.GetComponent<Collider>());
                go.transform.SetParent(fxRoot, false);
                float s = Random.Range(.04f, .11f);
                go.transform.localScale = new Vector3(s * 2.6f, s * .6f, 1f);
                var renderer = go.GetComponent<Renderer>();
                renderer.sharedMaterial = dustMat;
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                var dust = new FxDust
                {
                    T = go.transform,
                    Pos = new Vector3(Random.Range(-9f, 9f), Random.Range(.2f, 5.5f), Random.Range(0f, 34f)),
                    Drift = new Vector3(Random.Range(-.12f, .12f), Random.Range(.05f, .16f), Random.Range(-.08f, .03f)),
                    Phase = Random.value * 6f
                };
                fxDust.Add(dust);
            }
        }

        private LineRenderer MakeLine(string name, Shader shader, float width, int points)
        {
            var go = new GameObject(name);
            go.transform.SetParent(fxRoot, false);
            var line = go.AddComponent<LineRenderer>();
            line.sharedMaterial = Own(new Material(shader));
            line.positionCount = points;
            line.widthMultiplier = width;
            line.useWorldSpace = true;
            line.numCornerVertices = 2;
            line.shadowCastingMode = ShadowCastingMode.Off;
            line.receiveShadows = false;
            line.enabled = false;
            return line;
        }

        // ── 触发 API（Run 捕获事件后调用）──────────────────────────────
        private FxSprite SpawnSprite(bool ring, Vector3 world, Color color, float s0, float s1, float life,
            Vector3 vel = default, float spin = 0f, bool vertical = false, Vector2? aspect = null)
        {
            FxSprite picked = null;
            for (int i = 0; i < fxSprites.Count; i++)
            {
                ringCursor = (ringCursor + 1) % fxSprites.Count;
                if (!fxSprites[ringCursor].Active) { picked = fxSprites[ringCursor]; break; }
            }
            if (picked == null) picked = fxSprites[0];
            picked.Active = true;
            picked.Ring = ring;
            picked.Age = 0f;
            picked.Life = Mathf.Max(.05f, life);
            picked.S0 = s0;
            picked.S1 = s1;
            picked.Vel = vel;
            picked.Spin = spin;
            picked.Angle = 0f;
            picked.C = color;
            picked.Aspect = aspect ?? Vector2.one;
            picked.T.position = world;
            picked.T.localRotation = vertical ? Quaternion.identity : Quaternion.Euler(90f, 0f, 0f);
            picked.T.localScale = Vector3.zero;
            picked.M.color = color;
            if (picked.M.shader != null && picked.M.shader.name.StartsWith("Polarity/Facility Signal"))
                picked.M.SetFloat("_Ring", ring ? 1f : 0f);
            picked.T.gameObject.SetActive(true);
            return picked;
        }

        private void FxRing(Vector3 world, Color color, float from = .8f, float to = 2.4f, float life = .38f, bool vertical = false)
        {
            SpawnSprite(true, world, color, from, to, life, default, 0f, vertical);
        }

        private void FxPulse(Vector3 world, Color color, float size = 2.2f, float life = .3f, Vector2? aspect = null)
        {
            SpawnSprite(false, world, color, size * .55f, size, life, default, 0f, false, aspect);
        }

        private void FxFlash(Vector3 world, Color color, Vector2 size, float life = .14f)
        {
            var sprite = SpawnSprite(false, world, color, 1f, 1f, life, default, 0f, true,
                new Vector2(size.x / Mathf.Max(size.x, size.y), size.y / Mathf.Max(size.x, size.y)));
            sprite.T.localScale = new Vector3(size.x, size.y, 1f);
        }

        private void FxDebrisBurst(Vector3 world, Material material, int count, float speed = 3.4f, Vector3 bias = default)
        {
            for (int i = 0; i < count; i++)
            {
                FxDebris picked = null;
                for (int k = 0; k < fxDebris.Count; k++)
                {
                    debrisCursor = (debrisCursor + 1) % fxDebris.Count;
                    if (!fxDebris[debrisCursor].Active) { picked = fxDebris[debrisCursor]; break; }
                }
                if (picked == null) picked = fxDebris[0];
                picked.Active = true;
                picked.Age = 0f;
                picked.Life = Random.Range(.45f, .85f);
                picked.T.position = world + Random.insideUnitSphere * .4f;
                picked.T.localRotation = Random.rotationUniform;
                picked.T.localScale = picked.BaseScale;
                picked.R.sharedMaterial = material;
                Vector3 dir = Random.onUnitSphere;
                dir.y = Mathf.Abs(dir.y) + .35f;
                // bias = 爆碎主方向（如沿船头把门板“撞开”），其余随机四散
                picked.Vel = (dir.normalized * .62f + bias) * Random.Range(.55f, 1f) * speed
                    + Vector3.forward * Random.Range(.15f, .7f);
                picked.Axis = Random.onUnitSphere;
                picked.Spin = Random.Range(220f, 720f);
                picked.T.gameObject.SetActive(true);
            }
        }

        private void FxShotTracer(Vector3 from, Vector3 to, Color color)
        {
            // 两路曳光池：同帧双炮互不覆盖
            int slot = tracerCursor;
            tracerCursor = (tracerCursor + 1) % 2;
            tracerFrom[slot] = from;
            tracerTo[slot] = to;
            tracerColor[slot] = color;
            tracerAge[slot] = 0f;
            tracerLife[slot] = .07f;
        }

        private void FxDashBurst(Vector3 world, Color color)
        {
            FxRing(world, color, .9f, 2.8f, .28f);
            dashAge = 0f;
        }

        // ── 每帧更新 ────────────────────────────────────────────────────
        private void UpdateFx(float realDt)
        {
            for (int i = 0; i < fxSprites.Count; i++)
            {
                FxSprite s = fxSprites[i];
                if (!s.Active) continue;
                s.Age += realDt;
                if (s.Age >= s.Life)
                {
                    s.Active = false;
                    s.T.gameObject.SetActive(false);
                    continue;
                }
                float t = s.Age / s.Life;
                float ease = 1f - (1f - t) * (1f - t);
                float size = Mathf.Lerp(s.S0, s.S1, ease);
                float maxAspect = Mathf.Max(s.Aspect.x, s.Aspect.y);
                s.T.localScale = s.Ring || s.Aspect == Vector2.one
                    ? new Vector3(size, size, 1f)
                    : new Vector3(size * s.Aspect.x * maxAspect, size * s.Aspect.y * maxAspect, 1f);
                if (s.Ring) s.T.localScale = new Vector3(size, size, 1f);
                s.T.position += s.Vel * realDt;
                if (s.Spin != 0f)
                {
                    s.Angle += s.Spin * realDt;
                    s.T.localRotation = (s.T.localRotation == Quaternion.identity ? Quaternion.identity : Quaternion.Euler(90f, 0f, 0f))
                        * Quaternion.Euler(0f, 0f, s.Angle);
                }
                float alpha = s.C.a * Mathf.Pow(1f - t, 1.35f);
                s.M.color = new Color(s.C.r, s.C.g, s.C.b, alpha);
            }

            for (int i = 0; i < fxDebris.Count; i++)
            {
                FxDebris d = fxDebris[i];
                if (!d.Active) continue;
                d.Age += realDt;
                if (d.Age >= d.Life)
                {
                    d.Active = false;
                    d.T.gameObject.SetActive(false);
                    continue;
                }
                d.Vel.y -= 13f * realDt;
                d.T.position += d.Vel * realDt;
                d.T.localRotation = Quaternion.AngleAxis(d.Spin * realDt, d.Axis) * d.T.localRotation;
                float k = 1f - Mathf.Clamp01((d.Age / d.Life - .65f) / .35f);
                d.T.localScale = d.BaseScale * k;
            }

            // 弹道曳光（两路）
            for (int t = 0; t < tracerLines.Length; t++)
            {
                LineRenderer line = tracerLines[t];
                if (tracerAge[t] < tracerLife[t])
                {
                    tracerAge[t] += realDt;
                    float k = Mathf.Clamp01(1f - tracerAge[t] / tracerLife[t]);
                    line.enabled = true;
                    line.SetPosition(0, tracerFrom[t]);
                    line.SetPosition(1, Vector3.Lerp(tracerFrom[t], tracerTo[t], Mathf.Clamp01(tracerAge[t] / (tracerLife[t] * .55f))));
                    Color c = tracerColor[t];
                    line.startColor = new Color(c.r, c.g, c.b, k * .9f);
                    line.endColor = new Color(c.r, c.g, c.b, k * .45f);
                    line.widthMultiplier = .16f * (.6f + k * .8f);
                }
                else if (line.enabled) line.enabled = false;
            }

            // 充能电弧：两球发光内核之间的抖动折线
            bool arc = course.Charging && !course.Finished && ship != null;
            arcLine.enabled = arc;
            if (arc)
            {
                Vector3 pa = BallWorld(0) + Vector3.up * .12f;
                Vector3 pb = BallWorld(1) + Vector3.up * .12f;
                float tt = Time.unscaledTime;
                for (int i = 0; i < arcLine.positionCount; i++)
                {
                    float t = i / (float)(arcLine.positionCount - 1);
                    Vector3 p = Vector3.Lerp(pa, pb, t);
                    float jag = Mathf.Sin(t * Mathf.PI);
                    p += new Vector3(Mathf.Sin(tt * 31f + i * 2.1f), Mathf.Cos(tt * 37f + i * 1.7f), Mathf.Sin(tt * 23f + i * 3.1f)) * (.16f * jag);
                    arcLine.SetPosition(i, p);
                }
                float flick = .55f + .45f * Mathf.Sin(tt * 26f);
                var cyan = new Color(ChargeColor.r, ChargeColor.g, ChargeColor.b, .65f + .25f * flick);
                arcLine.startColor = arcLine.endColor = cyan;
                arcLine.widthMultiplier = .07f * (.8f + flick * .5f);
            }

            // 冲刺速度线：8 条沿航道平行掠过的流光，持续整个冲刺窗口
            if (dashAge < .36f && ship != null)
            {
                dashAge += realDt;
                float k = Mathf.Clamp01(1f - dashAge / .36f);
                float baseX = ship.position.x;
                float baseZ = ship.position.z;
                for (int i = 0; i < dashLines.Length; i++)
                {
                    LineRenderer line = dashLines[i];
                    line.enabled = true;
                    float side = (i % 2 == 0 ? 1f : -1f);
                    float laneX = Mathf.Clamp(baseX + side * (1.3f + (i / 2) * 1.15f), -6.6f, 6.6f);
                    float phase = (i * 1.7f + dashAge * 34f) % 7f;
                    float z0 = baseZ - 4f + phase * .9f;
                    line.SetPosition(0, new Vector3(laneX, .2f + (i % 3) * .35f, z0));
                    line.SetPosition(1, new Vector3(laneX, .2f + (i % 3) * .35f, z0 + 3.2f + (i % 2) * 1.4f));
                    var c = new Color(1f, .84f, .58f, k * .55f);
                    line.startColor = c;
                    line.endColor = new Color(c.r, c.g, c.b, 0f);
                    line.widthMultiplier = .045f * (.7f + k);
                }
            }
            else if (dashLines[0].enabled)
            {
                for (int i = 0; i < dashLines.Length; i++) dashLines[i].enabled = false;
            }

            // 漂浮微尘（围绕镜头焦点的循环场）
            float focusZ = camFocus.z;
            for (int i = 0; i < fxDust.Count; i++)
            {
                FxDust d = fxDust[i];
                d.Pos += d.Drift * realDt;
                if (d.Pos.z < focusZ - 12f) d.Pos.z += 42f;
                if (d.Pos.z > focusZ + 30f) d.Pos.z -= 42f;
                if (d.Pos.x < -11f) d.Pos.x += 22f;
                if (d.Pos.x > 11f) d.Pos.x -= 22f;
                if (d.Pos.y > 6.5f) d.Pos.y = .2f;
                float tw = .55f + .45f * Mathf.Sin(Time.unscaledTime * 1.7f + d.Phase);
                d.T.position = d.Pos;
                d.T.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(Time.unscaledTime * .4f + d.Phase) * 14f);
                var c = new Color(.55f, .78f, .92f, .16f + .2f * tw);
                dustMat.color = c;
            }
        }

        private Vector3 BallWorld(int cabin)
        {
            if (ship == null) return Vector3.zero;
            float cx = cabin == 0 ? -DetachPodCourse.CabinOffset : DetachPodCourse.CabinOffset;
            Vector2 v = ballVisual[cabin];
            return ship.TransformPoint(new Vector3(cx + v.x, .38f, v.y));
        }
    }
}
