using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace PolarityFacility
{
    // 小关二《脱轨舱》程序化美术核心：复用第一关（坍塌）的材质着色器族
    // （Polarity/Collapse Workshop Finish、Weathered Steel、Facility Plate、Luminous Core、
    //  Facility Signal、Magnetic Glow、Collapse Shaft Light）与倒角几何，统一「废弃磁力工厂」的冷钢 + 铜管 + 暖白灯语言。
    public sealed partial class DetachPodRun
    {
        [SerializeField] private Shader surfaceShader, steelShader, plateShader, coreShader, signalShader, glowShader, shaftLightShader, backdropShader;

        private static readonly Color ZoneLightPos = new Color32(255, 36, 71, 255);
        private static readonly Color ZoneLightNeg = new Color32(41, 132, 255, 255);
        private static readonly Color ChargeColor = new Color32(73, 210, 255, 255);
        private static readonly Color SteerColor = new Color32(232, 163, 63, 255);
        private static readonly Color CannonColor = new Color32(186, 124, 255, 255);
        private static readonly Color WarnColor = new Color32(255, 86, 102, 255);
        private static readonly Color MintColor = new Color32(93, 237, 188, 255);
        private static readonly Color GoldColor = new Color32(232, 163, 63, 255);
        private static readonly Color WarmLight = new Color32(255, 226, 176, 255);

        // 6 段环境包（与第一关一致的深蓝钢 / 铜 / 青 / 紫 / 暖光）
        private static readonly Color[] ZoneAmbient =
        {
            new Color(.30f, .37f, .46f), new Color(.27f, .41f, .44f), new Color(.42f, .35f, .29f),
            new Color(.34f, .31f, .48f), new Color(.24f, .29f, .38f), new Color(.25f, .28f, .36f)
        };
        private static readonly Color[] ZoneFog =
        {
            new Color(.045f, .065f, .095f), new Color(.035f, .075f, .09f), new Color(.10f, .08f, .055f),
            new Color(.075f, .06f, .11f), new Color(.04f, .052f, .07f), new Color(.032f, .04f, .052f)
        };
        private static readonly Color[] ZoneKeyColor =
        {
            new Color(1f, .95f, .86f), new Color(.76f, .96f, 1f), new Color(1f, .88f, .68f),
            new Color(.94f, .84f, 1f), new Color(.72f, .84f, 1f), new Color(1f, .9f, .78f)
        };
        private static readonly float[] ZoneKeyIntensity = { 1.05f, 1.0f, 1.05f, 1.1f, .92f, 1.0f };

        private Camera view;
        private Light keyLight, warmLight, shipLight, rimLight;
        private float currentFov = 50f, currentKeyIntensity = 1.2f, fogEnd = 72f;
        private Color ambientColor, fogColor, keyColor = Color.white;
        private Vector3 camFocus;
        private float camRoll, camShake;
        private bool camReady;
        private float fovKick, respawnFade;
        private Renderer horizonBand;
        private Material horizonMat;
        private Material skyMat;
        private Texture2D skyTex;
        private float skyTimer;
        private Color skyCached;

        private Material matFxShard;
        private Material matHullDark, matHullMid, matHullLight, matDeck, matPlate, matGold, matCopper, matSpine,
            matSteel, matSteelDark, matWallRed, matWallBlue, matRubber, matWallFrame;
        private Material[] matPillar = new Material[6];
        private readonly Dictionary<string, Material> surfaceCache = new Dictionary<string, Material>();
        private readonly Dictionary<long, Mesh> bevelCache = new Dictionary<long, Mesh>();
        private readonly List<UnityEngine.Object> generated = new List<UnityEngine.Object>();
        private readonly Color32[] skyPixels = new Color32[8 * 48];

        private T Own<T>(T asset) where T : UnityEngine.Object
        {
            generated.Add(asset);
            return asset;
        }
        private Material corePos, coreNeg, coreCyan, coreViolet, coreGold, coreWarm, coreRed, coreWhite;
        private Material sigCyan, sigViolet, sigGold, sigWarm, sigRed, sigMint, sigWhite, sigPos, sigNeg;
        private Material shaftWarm, shaftCyan, shaftViolet, shaftGold;

        private void BuildGraybox()
        {
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = ZoneAmbient[0];
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogStartDistance = 22f;
            RenderSettings.fogEndDistance = fogEnd;
            RenderSettings.fogColor = ZoneFog[0];
            ambientColor = ZoneAmbient[0];
            fogColor = ZoneFog[0];

            var lightObject = Child("Key light", transform);
            lightObject.rotation = Quaternion.Euler(52f, -30f, 0f);
            keyLight = lightObject.gameObject.AddComponent<Light>();
            keyLight.type = LightType.Directional;
            keyLight.color = ZoneKeyColor[0];
            keyLight.intensity = ZoneKeyIntensity[0];
            keyLight.shadows = LightShadows.Soft;
            keyLight.shadowStrength = .57f;
            keyLight.shadowBias = .06f;
            keyLight.shadowNormalBias = .33f;

            view = new GameObject("Detach Pod camera").AddComponent<Camera>();
            view.transform.SetParent(transform, false);
            view.clearFlags = CameraClearFlags.SolidColor;
            view.backgroundColor = new Color(fogColor.r * .7f, fogColor.g * .7f, fogColor.b * .7f);
            view.fieldOfView = currentFov;
            view.nearClipPlane = .15f;
            view.farClipPlane = 170f;
            view.allowHDR = false;
            view.tag = "MainCamera";
            view.gameObject.AddComponent<AudioListener>();

            BuildMaterials();
            if(rover!=null){BuildConvoy();return;}
            BuildShip();
            BuildRoute();
            BuildScenery();
            BuildLab();
            BuildFx();
            BuildHorizonBand();
        }

        // 大气：镜头前方巨幅渐变背景板（CollapseBackdrop 着色器 + 实时生成的竖向渐变贴图），
        // 不依赖内置 skybox；顶暗、地平线雾亮、下部沉入深井 → 取代死黑虚空与灰带接缝
        private void BuildHorizonBand()
        {
            if (backdropShader == null) return;
            skyTex = new Texture2D(8, 48, TextureFormat.RGBA32, false)
            {
                wrapModeU = TextureWrapMode.Clamp,
                wrapModeV = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
                hideFlags = HideFlags.HideAndDontSave
            };
            skyMat = new Material(backdropShader) { color = Color.white };
            Own(skyTex);
            Own(skyMat);
            if (skyMat.HasProperty("_MainTex")) skyMat.SetTexture("_MainTex", skyTex);
            if (skyMat.HasProperty("_Color")) skyMat.SetColor("_Color", new Color(1f, 1f, 1f, .98f));
            var go = GameObject.CreatePrimitive(PrimitiveType.Quad);
            go.name = "Atmosphere backdrop";
            Destroy(go.GetComponent<Collider>());
            go.transform.SetParent(view.transform, false);
            go.transform.localPosition = new Vector3(0f, 0f, 155f);
            go.transform.localRotation = Quaternion.identity;
            go.transform.localScale = new Vector3(470f, 300f, 1f);
            horizonBand = go.GetComponent<Renderer>();
            horizonBand.sharedMaterial = skyMat;
            horizonBand.shadowCastingMode = ShadowCastingMode.Off;
            horizonBand.receiveShadows = false;
            view.clearFlags = CameraClearFlags.SolidColor;
            view.backgroundColor = new Color(.012f, .018f, .028f);
            ApplySky(ambientColor, fogColor, keyColor, 0f);
        }

        private void ApplySky(Color ambient, Color fog, Color key, float open)
        {
            if (skyTex == null) return;
            const int h = 48;
            Color top = Color.Lerp(fog * .34f, ambient * .2f, .5f);
            Color bottom = Color.Lerp(fog * .24f, new Color(.012f, .018f, .028f), .55f);
            Color horizon = Color.Lerp(fog * 1.9f, key * .26f, .14f);
            if (open > .01f) horizon = Color.Lerp(horizon, new Color(.78f, .64f, .48f), open * .5f);
            for (int y = 0; y < h; y++)
            {
                float v = y / (h - 1f);
                float band = Mathf.Exp(-Mathf.Pow((v - .47f) / .11f, 2f));
                Color row = Color.Lerp(v >= .47f ? top : bottom, horizon, Mathf.Clamp01(band * .88f));
                row.a = 1f;
                Color32 c = row;
                for (int x = 0; x < 8; x++) skyPixels[y * 8 + x] = c;
            }
            skyTex.SetPixels32(skyPixels);
            skyTex.Apply(false, false);
        }

        private void BuildMaterials()
        {
            matHullDark = Surface("hull-dark", 0, new Color32(30, 44, 56, 255), .55f, .5f);
            matHullMid = Surface("hull-mid", 1, new Color32(48, 66, 80, 255), .6f, .55f);
            matHullLight = Surface("hull-light", 1, new Color32(74, 96, 110, 255), .5f, .58f);
            matDeck = Surface("deck-plate", 2, new Color32(50, 66, 78, 255), .5f, .56f);
            matPlate = Surface("ivory-plate", 2, new Color32(132, 140, 138, 255), .18f, .5f);
            matGold = Surface("trim-gold", 0, new Color32(196, 134, 48, 255), .75f, .66f);
            matCopper = Surface("copper", 0, new Color32(140, 78, 44, 255), .68f, .55f);
            matSpine = Surface("spine", 0, new Color32(14, 22, 30, 255), .5f, .42f);
            matSteel = Surface("steel", 1, new Color32(62, 82, 98, 255), .72f, .55f);
            matSteelDark = Surface("steel-dark", 0, new Color32(24, 34, 44, 255), .5f, .4f);
            matWallRed = Surface("wall-red", 0, new Color32(128, 36, 50, 255), .45f, .5f);
            matWallBlue = Surface("wall-blue", 0, new Color32(32, 70, 128, 255), .45f, .5f);
            matWalFrameSetup();

            corePos = CoreMat("core-pos", ZoneLightPos);
            coreNeg = CoreMat("core-neg", ZoneLightNeg);
            coreCyan = CoreMat("core-cyan", ChargeColor);
            coreViolet = CoreMat("core-violet", CannonColor);
            coreGold = CoreMat("core-gold", GoldColor);
            coreWarm = CoreMat("core-warm", WarmLight);
            coreRed = CoreMat("core-red", WarnColor);
            coreWhite = CoreMat("core-white", new Color(.96f, .98f, 1f));

            sigCyan = SignalMat("sig-cyan", ChargeColor, .9f);
            sigViolet = SignalMat("sig-violet", CannonColor, .9f);
            sigGold = SignalMat("sig-gold", GoldColor, .9f);
            sigWarm = SignalMat("sig-warm", WarmLight, .8f);
            sigRed = SignalMat("sig-red", WarnColor, .95f);
            sigMint = SignalMat("sig-mint", MintColor, .9f);
            sigWhite = SignalMat("sig-white", Color.white, .9f);
            sigPos = SignalMat("sig-pos", ZoneLightPos, .95f);
            sigNeg = SignalMat("sig-neg", ZoneLightNeg, .95f);

            shaftWarm = ShaftMat("shaft-warm", new Color(.92f, .78f, .55f, .075f));
            shaftCyan = ShaftMat("shaft-cyan", new Color(.32f, .72f, .94f, .07f));
            shaftViolet = ShaftMat("shaft-violet", new Color(.64f, .46f, .94f, .065f));
            shaftGold = ShaftMat("shaft-gold", new Color(1f, .72f, .36f, .09f));
        }

        private void matWalFrameSetup()
        {
            matWallFrame = Surface("wall-frame", 0, new Color32(36, 48, 58, 255), .65f, .48f);
            matRubber = Surface("rubber", 0, new Color32(22, 30, 38, 255), .1f, .3f);
            matFxShard = Surface("fx-shard", 2, new Color32(196, 206, 214, 255), .3f, .72f);
            float[] lum = { .82f, .84f, .86f, .88f, .78f, .8f };
            for (int i = 0; i < matPillar.Length; i++)
                matPillar[i] = Surface("pillar" + i, 0, new Color(
                    ZoneAmbient[i].r * lum[i] * .5f, ZoneAmbient[i].g * lum[i] * .52f, ZoneAmbient[i].b * lum[i] * .58f),
                    .55f, .42f);
        }

        // ── 材质工厂 ────────────────────────────────────────────────────
        private Material Surface(string key, int kind, Color color, float metallic, float gloss)
        {
            if (surfaceCache.TryGetValue(key, out Material cached)) return cached;
            Shader shader = kind == 1 ? steelShader : kind == 2 ? plateShader : surfaceShader;
            if (shader == null) shader = Shader.Find("Standard");
            var material = Own(new Material(shader) { color = color });
            if (shader.name.StartsWith("Polarity/Collapse Workshop Finish"))
            {
                material.SetFloat("_Metallic", metallic);
                material.SetFloat("_Glossiness", gloss);
            }
            else if (shader.name.StartsWith("Polarity/Weathered Steel"))
            {
                material.SetFloat("_Metallic", metallic);
                material.SetFloat("_Glossiness", gloss);
            }
            else if (shader.name.StartsWith("Polarity/Facility Plate"))
            {
                material.SetFloat("_Metallic", metallic);
                material.SetFloat("_Glossiness", gloss);
            }
            surfaceCache[key] = material;
            return material;
        }

        private Material CoreMat(string key, Color color)
        {
            Shader shader = coreShader != null ? coreShader : Shader.Find("Standard");
            var material = Own(new Material(shader) { color = color });
            if (shader.name.StartsWith("Polarity/Luminous Core")) material.SetFloat("_Glossiness", .7f);
            return material;
        }

        private Material SignalMat(string key, Color color, float alpha, bool ring = false, bool instance = false)
        {
            if (!instance && surfaceCache.TryGetValue(key + (ring ? "-r" : ""), out Material cached)) return cached;
            Shader shader = signalShader != null ? signalShader : Shader.Find("Sprites/Default");
            var material = Own(new Material(shader) { color = new Color(color.r, color.g, color.b, alpha) });
            if (shader.name.StartsWith("Polarity/Facility Signal")) material.SetFloat("_Ring", ring ? 1f : 0f);
            if (!instance) surfaceCache[key + (ring ? "-r" : "")] = material;
            return material;
        }

        private Material ShaftMat(string key, Color color)
        {
            if (surfaceCache.TryGetValue(key, out Material cached)) return cached;
            Shader shader = shaftLightShader != null ? shaftLightShader : Shader.Find("Standard");
            var material = Own(new Material(shader) { color = color });
            surfaceCache[key] = material;
            return material;
        }

        // ── 几何辅助（倒角盒 / 圆柱 / 球 / 信号面片）──────────────────────
        private Mesh BevelMesh(Vector3 size, float bevel)
        {
            long key = ((long)Mathf.RoundToInt(size.x * 50f) << 40) ^ ((long)Mathf.RoundToInt(size.y * 50f) << 28)
                       ^ ((long)Mathf.RoundToInt(size.z * 50f) << 16) ^ (long)Mathf.RoundToInt(bevel * 100f);
            if (bevelCache.TryGetValue(key, out Mesh cached) && cached != null) return cached;
            Mesh mesh = Own(MakeBevelBox(size, bevel));
            bevelCache[key] = mesh;
            return mesh;
        }

        internal static Mesh MakeBevelBox(Vector3 s, float bevel)
        {
            float hx = s.x * .5f, hy = s.y * .5f, hz = s.z * .5f;
            float b = Mathf.Min(bevel, Mathf.Min(hx, Mathf.Min(hy, hz)) * .72f);
            float ax = hx - b, ay = hy - b, az = hz - b;
            var verts = new List<Vector3>(24);
            var norms = new List<Vector3>(24);
            var uvs = new List<Vector2>(24);
            var tris = new List<int>(140);
            for (int sx = 0; sx < 2; sx++)
            for (int sy = 0; sy < 2; sy++)
            for (int sz = 0; sz < 2; sz++)
            {
                float fx = sx == 0 ? -1f : 1f, fy = sy == 0 ? -1f : 1f, fz = sz == 0 ? -1f : 1f;
                verts.Add(new Vector3(fx * hx, fy * ay, fz * az)); norms.Add(new Vector3(fx, 0f, 0f));
                uvs.Add(new Vector2(fz * .5f + .5f, fy * .5f + .5f));
                verts.Add(new Vector3(fx * ax, fy * hy, fz * az)); norms.Add(new Vector3(0f, fy, 0f));
                uvs.Add(new Vector2(fx * .5f + .5f, fz * .5f + .5f));
                verts.Add(new Vector3(fx * ax, fy * ay, fz * hz)); norms.Add(new Vector3(0f, 0f, fz));
                uvs.Add(new Vector2(fx * .5f + .5f, fy * .5f + .5f));
            }
            int I(int sx, int sy, int sz, int face) => (((sx * 2 + sy) * 2 + sz) * 3) + face;
            // 6 个面
            for (int sx = 0; sx < 2; sx++)
                Quad(tris, I(sx, 0, 0, 0), I(sx, 1, 0, 0), I(sx, 1, 1, 0), I(sx, 0, 1, 0));
            for (int sy = 0; sy < 2; sy++)
                Quad(tris, I(0, sy, 0, 1), I(0, sy, 1, 1), I(1, sy, 1, 1), I(1, sy, 0, 1));
            for (int sz = 0; sz < 2; sz++)
                Quad(tris, I(0, 0, sz, 2), I(1, 0, sz, 2), I(1, 1, sz, 2), I(0, 1, sz, 2));
            // 12 条棱（每对轴组合，第三轴取 0/1）
            for (int sx = 0; sx < 2; sx++)
            for (int sy = 0; sy < 2; sy++)
                Quad(tris, I(sx, sy, 0, 0), I(sx, sy, 0, 1), I(sx, sy, 1, 1), I(sx, sy, 1, 0));
            for (int sx = 0; sx < 2; sx++)
            for (int sz = 0; sz < 2; sz++)
                Quad(tris, I(sx, 0, sz, 0), I(sx, 0, sz, 2), I(sx, 1, sz, 2), I(sx, 1, sz, 0));
            for (int sy = 0; sy < 2; sy++)
            for (int sz = 0; sz < 2; sz++)
                Quad(tris, I(0, sy, sz, 1), I(0, sy, sz, 2), I(1, sy, sz, 2), I(1, sy, sz, 1));
            // 8 个角
            for (int sx = 0; sx < 2; sx++)
            for (int sy = 0; sy < 2; sy++)
            for (int sz = 0; sz < 2; sz++)
            {
                int a = I(sx, sy, sz, 0), c = I(sx, sy, sz, 1), d = I(sx, sy, sz, 2);
                tris.Add(a); tris.Add(c); tris.Add(d);
            }
            // 统一朝外绕序（凸包中心在原点）
            for (int t = 0; t < tris.Count; t += 3)
            {
                Vector3 p0 = verts[tris[t]], p1 = verts[tris[t + 1]], p2 = verts[tris[t + 2]];
                Vector3 n = Vector3.Cross(p1 - p0, p2 - p0);
                if (Vector3.Dot(n, (p0 + p1 + p2) / 3f) < 0f)
                {
                    int tmp = tris[t + 1]; tris[t + 1] = tris[t + 2]; tris[t + 2] = tmp;
                }
            }
            var mesh = new Mesh { name = "BevelBox" };
            mesh.SetVertices(verts); mesh.SetNormals(norms); mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateBounds();
            return mesh;
        }

        private static void Quad(List<int> tris, int a, int b, int c, int d)
        {
            tris.Add(a); tris.Add(b); tris.Add(c);
            tris.Add(a); tris.Add(c); tris.Add(d);
        }

        internal static Transform Child(string name, Transform parent)
        {
            var child = new GameObject(name).transform;
            child.SetParent(parent, false);
            return child;
        }

        // 倒角实体块
        private Renderer Solid(string name, Transform parent, Vector3 localPos, Vector3 size, Material material,
            float bevel = .04f, Quaternion? rotation = null, bool shadows = false)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            if (rotation.HasValue) go.transform.localRotation = rotation.Value;
            go.AddComponent<MeshFilter>().sharedMesh = BevelMesh(size, bevel);
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = shadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            return renderer;
        }

        // Unity 内置圆柱（axis: 0=Y / 1=X / 2=Z）
        private Renderer Cyl(string name, Transform parent, Vector3 localPos, float radius, float length,
            Material material, int axis = 0, Quaternion? rotation = null, int sides = 0)
        {
            if (sides > 0) return SolidCyl(name, parent, localPos, radius, length, material, axis, rotation, sides);
            GameObject part = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            part.name = name;
            Destroy(part.GetComponent<Collider>());
            part.transform.SetParent(parent, false);
            part.transform.localPosition = localPos;
            Vector3 scale = new Vector3(radius * 2f, length * .5f, radius * 2f);
            part.transform.localScale = scale;
            part.transform.localRotation = axis == 1 ? Quaternion.Euler(0f, 0f, 90f) :
                axis == 2 ? Quaternion.Euler(90f, 0f, 0f) : Quaternion.identity;
            if (rotation.HasValue) part.transform.localRotation = rotation.Value * part.transform.localRotation;
            var renderer = part.GetComponent<Renderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            return renderer;
        }

        // 程序化圆柱（边缘更顺滑，减少内置圆柱的粗糙感）
        private Renderer SolidCyl(string name, Transform parent, Vector3 localPos, float radius, float length,
            Material material, int axis, Quaternion? rotation, int sides)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            var mesh = Own(new Mesh { name = "Cyl" + sides });
            var verts = new List<Vector3>();
            var norms = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();
            float half = length * .5f;
            for (int i = 0; i < sides; i++)
            {
                float a = i / (float)sides * Mathf.PI * 2f;
                float x = Mathf.Cos(a) * radius, z = Mathf.Sin(a) * radius;
                verts.Add(new Vector3(x, -half, z)); norms.Add(new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)));
                uvs.Add(new Vector2(i / (float)sides, 0f));
                verts.Add(new Vector3(x, half, z)); norms.Add(new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)));
                uvs.Add(new Vector2(i / (float)sides, 1f));
                int n = (i + 1) % sides;
                tris.Add(i * 2); tris.Add(n * 2); tris.Add(i * 2 + 1);
                tris.Add(i * 2 + 1); tris.Add(n * 2); tris.Add(n * 2 + 1);
            }
            int capStart = verts.Count;
            verts.Add(new Vector3(0f, half, 0f)); norms.Add(Vector3.up); uvs.Add(new Vector2(.5f, .5f));
            for (int i = 0; i < sides; i++)
            {
                float a = i / (float)sides * Mathf.PI * 2f;
                verts.Add(new Vector3(Mathf.Cos(a) * radius, half, Mathf.Sin(a) * radius)); norms.Add(Vector3.up);
                uvs.Add(new Vector2(Mathf.Cos(a) * .5f + .5f, Mathf.Sin(a) * .5f + .5f));
            }
            for (int i = 0; i < sides; i++)
            {
                tris.Add(capStart); tris.Add(capStart + 1 + (i + 1) % sides); tris.Add(capStart + 1 + i);
            }
            int capEnd = verts.Count;
            verts.Add(new Vector3(0f, -half, 0f)); norms.Add(Vector3.down); uvs.Add(new Vector2(.5f, .5f));
            for (int i = 0; i < sides; i++)
            {
                float a = i / (float)sides * Mathf.PI * 2f;
                verts.Add(new Vector3(Mathf.Cos(a) * radius, -half, Mathf.Sin(a) * radius)); norms.Add(Vector3.down);
                uvs.Add(new Vector2(Mathf.Cos(a) * .5f + .5f, Mathf.Sin(a) * .5f + .5f));
            }
            for (int i = 0; i < sides; i++)
            {
                tris.Add(capEnd); tris.Add(capEnd + 1 + i); tris.Add(capEnd + 1 + (i + 1) % sides);
            }
            mesh.SetVertices(verts); mesh.SetNormals(norms); mesh.SetUVs(0, uvs); mesh.SetTriangles(tris, 0);
            mesh.RecalculateBounds();
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            go.transform.localRotation = Quaternion.Euler(0f, 0f, -90f) * (axis == 1 ? Quaternion.identity : Quaternion.identity);
            if (axis == 1) go.transform.localRotation = Quaternion.Euler(0f, 0f, -90f);
            else if (axis == 2) go.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
            else go.transform.localRotation = Quaternion.identity;
            if (rotation.HasValue) go.transform.localRotation = rotation.Value * go.transform.localRotation;
            return renderer;
        }

        private Renderer Sphere(string name, Transform parent, Vector3 localPos, float radius, Material material)
        {
            GameObject part = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            part.name = name;
            Destroy(part.GetComponent<Collider>());
            part.transform.SetParent(parent, false);
            part.transform.localPosition = localPos;
            part.transform.localScale = Vector3.one * (radius * 2f);
            var renderer = part.GetComponent<Renderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            return renderer;
        }

        // 信号面片（Facility Signal：uv.x 沿宽度、uv.y 软边/环）或聚光锥面（Collapse Shaft Light）
        private Renderer Sheet(string name, Transform parent, Vector3 localPos, Vector2 size, Material material,
            Quaternion? rotation = null)
        {
            GameObject part = GameObject.CreatePrimitive(PrimitiveType.Quad);
            part.name = name;
            Destroy(part.GetComponent<Collider>());
            part.transform.SetParent(parent, false);
            part.transform.localPosition = localPos;
            part.transform.localScale = new Vector3(size.x, size.y, 1f);
            if (rotation.HasValue) part.transform.localRotation = rotation.Value;
            var renderer = part.GetComponent<Renderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            return renderer;
        }

        private static void Label(string text, Transform parent, Vector3 position, float size, Color color,
            float rotationY = 0f)
        {
            var label = new GameObject("Sign " + text).AddComponent<TextMesh>();
            label.transform.SetParent(parent, false);
            label.transform.localPosition = position;
            label.transform.localRotation = Quaternion.Euler(0f, rotationY, 0f);
            label.text = text;
            label.fontSize = 64;
            label.characterSize = size * .12f;
            label.anchor = TextAnchor.MiddleCenter;
            label.alignment = TextAlignment.Center;
            label.color = color;
        }

        // ── 每帧同步 ────────────────────────────────────────────────────
        private void SyncVisuals()
        {
            if (view == null) return;
            float realDt = Time.unscaledDeltaTime > 0f ? Mathf.Min(.05f, Time.unscaledDeltaTime) : .016f;
            PrepareFlightPath();
            UpdateEnvironment(realDt);
            UpdateShip(realDt);
            UpdateWorld(realDt);
            UpdateLab(realDt);
            UpdateFx(hitStop > 0f ? realDt * .2f : realDt); // 顿帧期间特效也近乎冻结
            UpdateCamera(realDt);
        }

        private void UpdateEnvironment(float realDt)
        {
            int zone = course.ZoneIndex;
            Color ambient = ZoneAmbient[zone], fog = ZoneFog[zone], key = ZoneKeyColor[zone];
            float intensity = ZoneKeyIntensity[zone], targetFogEnd = 72f;
            if (zone == 5)
            {
                float t = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(1192f, 1254f, course.Travel));
                ambient = Color.Lerp(ambient, new Color(.84f, .78f, .66f), t);
                fog = Color.Lerp(fog, new Color(.82f, .70f, .54f), t * .7f);
                key = Color.Lerp(key, new Color(1f, .93f, .82f), t);
                intensity = Mathf.Lerp(intensity, 1.55f, t);
                targetFogEnd = Mathf.Lerp(58f, 140f, t);
            }
            float blend = 1f - Mathf.Exp(-1.8f * realDt);
            ambientColor = Color.Lerp(ambientColor, ambient, blend);
            fogColor = Color.Lerp(fogColor, fog, blend);
            keyColor = Color.Lerp(keyColor, key, blend);
            currentKeyIntensity = Mathf.Lerp(currentKeyIntensity, intensity, blend);
            fogEnd = Mathf.Lerp(fogEnd, targetFogEnd, blend);
            RenderSettings.ambientLight = ambientColor;
            RenderSettings.fogColor = fogColor;
            RenderSettings.fogEndDistance = fogEnd;
            view.backgroundColor = new Color(fogColor.r * .72f, fogColor.g * .72f, fogColor.b * .78f, 1f);
            keyLight.color = keyColor;
            keyLight.intensity = currentKeyIntensity;
            skyTimer += realDt;
            if (skyMat != null && skyTimer > .12f &&
                (Mathf.Abs(fogColor.r - skyCached.r) + Mathf.Abs(fogColor.g - skyCached.g) + Mathf.Abs(fogColor.b - skyCached.b) > .004f))
            {
                skyTimer = 0f;
                skyCached = fogColor;
                float open = 0f;
                if (zone == 5)
                    open = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(1192f, 1254f, course.Travel));
                ApplySky(ambientColor, fogColor, keyColor, open);
            }
            if (rimLight != null) rimLight.intensity = .35f + .1f * Mathf.Sin(Time.time * .7f);

            // 暖光：移到最近的充能窗上方（喘息窗暖白灯）
            float best = float.MaxValue, bestZ = 0f;
            foreach (float window in DetachPodCourse.ChargeWindows)
            {
                float d = Mathf.Abs(window - course.Travel - 6f);
                if (d < best) { best = d; bestZ = window; }
            }
            if (warmLight != null)
            {
                warmLight.transform.localPosition = new Vector3(0f, 5.6f, bestZ);
                float target = best < 26f ? Mathf.Lerp(2.1f, .9f, Mathf.Clamp01((best - 7f) / 19f)) : 0f;
                warmLight.intensity = Mathf.Lerp(warmLight.intensity, target, 1f - Mathf.Exp(-5f * realDt));
                warmLight.enabled = warmLight.intensity > .02f;
            }
        }

        private void UpdateCamera(float realDt)
        {
            float shipX = course.Lateral * DetachPodCourse.LaneOffset;
            float lookAhead = course.SteerDirection * DetachPodCourse.LaneOffset * .22f;
            Vector3 local = course.Finished ? LandingCoordinates(landingLateral, landingProgress) :
                new Vector3(shipX + lookAhead, 0f, course.Travel);
            Vector3 desiredFocus = FlightPoint(local.z + 3.2f, local.x, .3f + local.y,
                course.SharpSide, out Quaternion travelRotation);
            bool snap = !camReady || proving && !replayUsesFollowingCamera || (camFocus - desiredFocus).sqrMagnitude > 8100f;
            camFocus = snap ? desiredFocus : Vector3.Lerp(camFocus, desiredFocus, 1f - Mathf.Exp(-10f * realDt));

            // 第三人称跟随：约 40° 俯角（在 30° 基础上按试玩反馈再抬 10°），俯视更足且能看到舱顶/甲板
            Vector3 offset = new Vector3(0f, 11.6f, -14.0f);
            if (InDoubleSection) offset = new Vector3(0f, 7.0f, -10.0f);
            if (!reducedMotion && course.DashTimer > 0f) offset.z -= 1.2f; // 冲刺时相机后撤
            if (course.Finished) offset = Vector3.Lerp(offset, new Vector3(0f, 8.9f, -12.6f), landingProgress);
            fovKick = Mathf.Max(0f, fovKick - realDt * 20f);
            float targetFov = 50f + (!reducedMotion && course.DashTimer > 0f ? 3f : 0f);
            if (course.SharpSide != 0 && !reducedMotion)
                targetFov += BendYaw(Mathf.Clamp01((course.Travel - DetachPodCourse.SharpTravel) / BendLength)) * .025f;
            if (!reducedMotion) targetFov += fovKick;
            float fovRate = targetFov > currentFov ? 18f : 6f; // 升快落慢：冲刺瞬间拉阔、恢复柔和
            currentFov = Mathf.Lerp(currentFov, targetFov, 1f - Mathf.Exp(-fovRate * realDt));
            view.fieldOfView = currentFov;

            camShake = Mathf.Max(0f, camShake - realDt * 2.6f);
            Vector3 shake = Vector3.zero;
            float roll = reducedMotion ? 0 : Mathf.Clamp(shipBank * .22f, -2f, 2f);
            if (camShake > 0f)
            {
                float t = Time.unscaledTime;
                shake = new Vector3(Mathf.Sin(t * 92f) * camShake * .22f, Mathf.Cos(t * 77f) * camShake * .18f, 0f);
                roll += Mathf.Sin(t * 61f) * camShake * 2.4f;
            }
            Vector3 desiredPosition = camFocus + travelRotation * (offset + shake);
            if (course.SharpSide == 0) desiredPosition.x = Mathf.Clamp(desiredPosition.x, -4.2f, 4.2f);
            if (snap || view.transform.position == Vector3.zero || course.Travel < 1f)
                view.transform.position = desiredPosition;
            else
                view.transform.position = Vector3.Lerp(view.transform.position, desiredPosition, 1f - Mathf.Exp(-9f * realDt));
            camReady = true;
            Vector3 look = camFocus + travelRotation * new Vector3(0f, .1f, InDoubleSection ? 1.3f : -.8f);
            view.transform.rotation = Quaternion.LookRotation(look - view.transform.position, Vector3.up)
                * Quaternion.Euler(0f, 0f, reducedMotion ? 0 : Mathf.Clamp(roll + camRoll, -2f, 2f));
        }
    }
}
