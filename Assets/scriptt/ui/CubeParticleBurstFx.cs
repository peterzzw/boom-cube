// SPDX-License-Identifier: MIT
using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

/// <summary>
/// 严格对齐 demos/cube-particle-burst.html 的 ParticleBurst：
/// 体内采样、球面飞散、重力 8.5、阻力 e^(-2.2dt)、落地反弹；
/// 软圆点 Additive；定稿参数：Count20 / Force80 / Size0.386 / Halo2.95 / Bloom0.34·2·1。
/// 粒子外形已改为软边正方形（其它物理/Bloom 不变）。
/// </summary>
public class CubeParticleBurstFx : MonoBehaviour
{
    public const int DefaultParticleCount = 20;
    public const float DefaultForce = 80f;
    public const float DefaultPointSize = 0.386f;
    public const float Life = 2.5f;
    public const float StaggerSec = 0.05f;
    /// <summary>粒子 RGB 倍率（&gt;1 才能稳定触发 Bloom）。</summary>
    public const float DefaultColorBoost = 2.8f;
    /// <summary>逐层爆炸间隔（从上到下）。</summary>
    public const float LayerStaggerSec = 0.1f;
    /// <summary>全部层炸完后、把分加进左上分数栏前的短停顿。</summary>
    public const float AfterBurstPauseSec = 0.4f;
    const float Gravity = 8.5f;
    const float DragCoeff = 2.2f;
    const float GroundY = 0.02f;

    // 粒子/Bloom 定稿参数（写死在代码，不读本地）
    public static float BloomIntensity = 0.34f;
    public static float BloomThreshold = 2f;
    public static float BloomScatter = 1f;
    public static float PointSize = DefaultPointSize;
    /// <summary>光晕相对粒子核心的尺寸倍率。</summary>
    public static float HaloSize = 2.95f;
    public static float Force = DefaultForce;
    public static int ParticleCount = DefaultParticleCount;
    public static float ColorBoost = DefaultColorBoost;
    public static bool BloomEnabled = true;

    /// <summary>通关场上剩余块按高度基数累计的加分；飞进本局得分后再滚动加上。</summary>
    public static int LastVictoryBurstBonus { get; private set; }
    /// <summary>本局是否已经走过通关爆炸（即使场上 0 块）。</summary>
    public static bool DidVictoryBurst { get; private set; }

    static bool worldPaused;

    public static void PauseWorld()
    {
        worldPaused = true;
    }

    public static void ResumeWorld()
    {
        worldPaused = false;
    }

    public static void ResetVictoryBurst()
    {
        LastVictoryBurstBonus = 0;
        DidVictoryBurst = false;
    }

    /// <summary>没走过通关爆炸时，把场上剩余块按基数记进爆炸加分（供本局得分滚动）。</summary>
    public static void CaptureRemainingAsBurstBonus()
    {
        if (DidVictoryBurst)
            return;

        DidVictoryBurst = true;
        LastVictoryBurstBonus = SumLeftoverScore(CollectLeftoverPlayCubes());
    }

    /// <summary>通关瞬间记下剩余块分数，避免毛玻璃期间物体被回收后加分为 0。</summary>
    public static void ArmVictoryLeftovers(IList<GameObject> blocks)
    {
        LastVictoryBurstBonus = SumLeftoverScore(blocks);
        Debug.Log($"[VictoryBurst] armed leftover={(blocks != null ? blocks.Count : 0)} bonus={LastVictoryBurstBonus}");
    }

    /// <summary>通关清场：场上还亮着的玩法方块（含 Find 兜底）。</summary>
    public static List<GameObject> CollectLeftoverPlayCubes()
    {
        var set = new HashSet<GameObject>();
        List<GameObject> fromPc = GameUtils.CollectFieldBlocks();
        for (int i = 0; i < fromPc.Count; i++)
        {
            if (fromPc[i] != null && fromPc[i].activeInHierarchy)
                set.Add(fromPc[i]);
        }

        Cube[] cubes = Object.FindObjectsOfType<Cube>();
        for (int i = 0; i < cubes.Length; i++)
        {
            if (cubes[i] == null) continue;
            GameObject go = cubes[i].gameObject;
            if (!go.activeInHierarchy) continue;
            if (go.transform.position.y < -0.4f) continue;
            set.Add(go);
        }

        var pc = PlayerController.Instance;
        if (pc != null && pc.tsCubes != null)
        {
            for (int i = 0; i < pc.tsCubes.Count; i++)
            {
                if (pc.tsCubes[i] != null)
                    set.Remove(pc.tsCubes[i]);
            }
        }

        return new List<GameObject>(set);
    }

    static int LeftoverScoreOf(GameObject block)
    {
        if (block == null) return 0;
        return TetrisChecker.HeightBaseFromY(Mathf.RoundToInt(block.transform.position.y)) * 10;
    }

    static int SumLeftoverScore(IList<GameObject> blocks)
    {
        int extra = 0;
        if (blocks == null) return 0;
        for (int i = 0; i < blocks.Count; i++)
            extra += LeftoverScoreOf(blocks[i]);
        return extra;
    }

    class Burst
    {
        public Vector3[] pos;
        public Vector3[] vel;
        public Color[] col; // 发射时的底色（不含寿命衰减）
        public float age;
        public float life;
        public float baseSize;
        public bool alive = true;
    }

    static CubeParticleBurstFx instance;
    ParticleSystem ps;
    ParticleSystem.Particle[] buf;
    Material mat;
    Texture2D softTex;
    readonly List<Burst> bursts = new List<Burst>(16);

    Volume bloomVolume;
    Bloom bloom;
    bool bloomLive;
    readonly List<(UniversalAdditionalCameraData data, bool pp)> camBackup =
        new List<(UniversalAdditionalCameraData, bool)>(4);

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Bootstrap()
    {
        if (instance != null) return;
        var go = new GameObject("CubeParticleBurstFx");
        Object.DontDestroyOnLoad(go);
        instance = go.AddComponent<CubeParticleBurstFx>();
    }

    void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }
        instance = this;
        BuildSystem();
    }

    void OnDestroy()
    {
        bloomLive = false;
        EndBloomImmediate();
        if (instance == this) instance = null;
        if (mat != null) Destroy(mat);
        if (softTex != null) Destroy(softTex);
        if (bloomVolume != null) Destroy(bloomVolume.gameObject);
    }

    void BuildSystem()
    {
        // 根节点必须在世界里，不能挂相机/cMain
        DetachFromCameraRig();

        softTex = MakeSquareParticleTexture(64);
        mat = MakeAdditiveMat(softTex);

        var go = new GameObject("DemoPoints");
        go.transform.SetParent(transform, false);
        ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        var main = ps.main;
        main.loop = false;
        main.playOnAwake = false;
        main.duration = 10f;
        main.startLifetime = 999f;
        main.startSpeed = 0f;
        main.startSize = PointSize;
        main.maxParticles = 16384;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.gravityModifier = 0f;
        main.simulationSpeed = 0f;
        main.scalingMode = ParticleSystemScalingMode.Shape;

        var emission = ps.emission;
        emission.enabled = false;
        var shape = ps.shape;
        shape.enabled = false;
        var vol = ps.velocityOverLifetime;
        vol.enabled = false;
        var colorOver = ps.colorOverLifetime;
        colorOver.enabled = false;
        var sizeOver = ps.sizeOverLifetime;
        sizeOver.enabled = false;

        var renderer = ps.GetComponent<ParticleSystemRenderer>();
        renderer.renderMode = ParticleSystemRenderMode.Billboard;
        renderer.sharedMaterial = mat;
        renderer.alignment = ParticleSystemRenderSpace.View;
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        renderer.receiveShadows = false;

        buf = new ParticleSystem.Particle[16384];
        ps.Play(true);
    }

    /// <summary>面贴 HDR Additive 材质，写入超过 Bloom 阈值的颜色。</summary>
    public static Material MakeBloomStampMat(Texture tex)
    {
        Shader sh = PlayerShaderUtil.GetHdrAdditive();
        if (sh == null)
            sh = Shader.Find("BoomCube/HdrAdditiveUnlit");
        Material m;
        if (sh != null)
        {
            m = new Material(sh) { name = "BloomStampMat" };
            if (tex != null)
            {
                m.SetTexture("_MainTex", tex);
                m.mainTexture = tex;
            }
            m.SetColor("_Color", Color.white);
            m.renderQueue = 3100;
            return m;
        }
        m = MakeAdditiveMat(tex);
        m.name = "BloomStampMat";
        return m;
    }

    static Material MakeAdditiveMat(Texture tex)
    {
        Shader sh = Shader.Find("Universal Render Pipeline/Particles/Unlit");
        if (sh == null) sh = Shader.Find("Particles/Standard Unlit");
        if (sh == null) sh = Shader.Find("Mobile/Particles/Additive");
        if (sh == null) sh = Shader.Find("Sprites/Default");

        var m = new Material(sh) { name = "DemoPointsMat" };
        m.mainTexture = tex;
        if (m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", tex);
        if (m.HasProperty("_MainTex")) m.SetTexture("_MainTex", tex);
        if (m.HasProperty("_Surface")) m.SetFloat("_Surface", 1f);
        if (m.HasProperty("_Blend")) m.SetFloat("_Blend", 1f);
        m.SetOverrideTag("RenderType", "Transparent");
        m.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.One);
        m.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.One);
        m.SetInt("_ZWrite", 0);
        m.DisableKeyword("_ALPHAPREMULTIPLY_ON");
        m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        m.EnableKeyword("_BLENDMODE_ADD");
        m.renderQueue = 3100;
        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", Color.white);
        if (m.HasProperty("_Color")) m.SetColor("_Color", Color.white);
        return m;
    }

    /// <summary>
    /// 软边正方形贴图（切比雪夫距离）。Additive(One/One) 几乎不读 alpha，
    /// 衰减写在 RGB 上，边缘才不会整片发亮。
    /// </summary>
    static Texture2D MakeSquareParticleTexture(int size)
    {
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        tex.filterMode = FilterMode.Bilinear;
        float cx = (size - 1) * 0.5f;
        float maxR = size * 0.5f;
        for (int y = 0; y < size; y++)
        for (int x = 0; x < size; x++)
        {
            // 正方形距离：max(|dx|,|dy|)
            float t = Mathf.Clamp01(Mathf.Max(Mathf.Abs(x - cx), Mathf.Abs(y - cx)) / maxR);
            float a;
            // 与原先圆形同一套软边曲线，只改外形
            if (t < 0.22f) a = Mathf.Lerp(1f, 0.95f, t / 0.22f);
            else if (t < 0.5f) a = Mathf.Lerp(0.95f, 0.35f, (t - 0.22f) / 0.28f);
            else a = Mathf.Lerp(0.35f, 0f, (t - 0.5f) / 0.5f);
            tex.SetPixel(x, y, new Color(a, a, a, a));
        }
        tex.Apply(false, true);
        return tex;
    }

    /// <summary>兼容旧名：现为正方形软边粒子。</summary>
    static Texture2D MakeCircleParticleTexture(int size) => MakeSquareParticleTexture(size);

    /// <summary>避免被挂到 MainCamera / cMain 下，镜头一动粒子就跟着跑。</summary>
    void DetachFromCameraRig()
    {
        if (transform.parent == null) return;
        transform.SetParent(null, true);
    }

    void LateUpdate()
    {
        if (ps == null || bursts.Count == 0) return;
        if (worldPaused) return;

        DetachFromCameraRig();
        var main = ps.main;
        if (main.simulationSpace != ParticleSystemSimulationSpace.World)
            main.simulationSpace = ParticleSystemSimulationSpace.World;

        float dt = Mathf.Min(0.033f, Time.unscaledDeltaTime);
        if (dt <= 0f) return;

        float drag = Mathf.Exp(-DragCoeff * dt);
        float haloMul = Mathf.Max(1.05f, HaloSize);
        int write = 0;

        for (int bi = bursts.Count - 1; bi >= 0; bi--)
        {
            Burst b = bursts[bi];
            if (!b.alive) { bursts.RemoveAt(bi); continue; }

            b.age += dt;
            float t = b.age / b.life;
            if (t >= 1f)
            {
                b.alive = false;
                bursts.RemoveAt(bi);
                continue;
            }

            // 前半段保持更亮，尾部再衰减
            float opacity = Mathf.Pow(1f - t, 1.05f);
            float size = b.baseSize * (1f - t * 0.45f);
            float haloSize = size * haloMul;
            float haloOp = opacity * 0.55f;
            float coreBoost = 1.15f; // 核心再略提亮

            for (int i = 0; i < b.pos.Length; i++)
            {
                Vector3 v = b.vel[i];
                v.x *= drag;
                v.z *= drag;
                v.y = v.y * drag - Gravity * dt;

                Vector3 p = b.pos[i] + v * dt;
                if (p.y < GroundY)
                {
                    p.y = GroundY;
                    v.y *= -0.22f;
                    v.x *= 0.75f;
                    v.z *= 0.75f;
                }
                b.pos[i] = p;
                b.vel[i] = v;

                Color c = b.col[i];

                // 外圈光晕（先画，再画核心，同一 additive 叠出晕）
                if (write < buf.Length)
                {
                    buf[write].position = p;
                    buf[write].velocity = Vector3.zero;
                    buf[write].startSize = haloSize;
                    buf[write].startLifetime = 1f;
                    buf[write].remainingLifetime = 1f;
                    buf[write].startColor = new Color(c.r * haloOp, c.g * haloOp, c.b * haloOp, Mathf.Clamp01(haloOp));
                    write++;
                }

                // 圆心核心（HDR 色 × 衰减，Additive 会更亮）
                if (write < buf.Length)
                {
                    float op = opacity * coreBoost;
                    buf[write].position = p;
                    buf[write].velocity = Vector3.zero;
                    buf[write].startSize = size;
                    buf[write].startLifetime = 1f;
                    buf[write].remainingLifetime = 1f;
                    buf[write].startColor = new Color(c.r * op, c.g * op, c.b * op, Mathf.Clamp01(opacity));
                    write++;
                }
            }
        }

        ps.SetParticles(buf, write);
    }

    void EnsureBloomVolume()
    {
        if (bloomVolume != null) return;
        var go = new GameObject("VictoryBurstBloomVolume");
        go.transform.SetParent(transform, false);
        bloomVolume = go.AddComponent<Volume>();
        bloomVolume.isGlobal = true;
        bloomVolume.priority = 999f;
        bloomVolume.weight = 0f;
        var profile = ScriptableObject.CreateInstance<VolumeProfile>();
        bloomVolume.profile = profile;
        bloom = profile.Add<Bloom>(true);
        ApplyBloomSettingsInternal();
    }

    public static void ApplyBloomSettings()
    {
        if (instance == null) return;
        instance.ApplyBloomSettingsInternal();
    }

    void ApplyBloomSettingsInternal()
    {
        EnsureBloomVolume();
        if (bloom == null) return;
        bloom.active = BloomEnabled;
        bloom.threshold.Override(Mathf.Clamp(BloomThreshold, 0f, 3f));
        bloom.intensity.Override(Mathf.Clamp(BloomIntensity, 0f, 5f));
        bloom.scatter.Override(Mathf.Clamp01(BloomScatter));
        bloom.tint.Override(Color.white);
        bloom.highQualityFiltering.Override(true);
    }

    void EnableCameraPostProcessing()
    {
        if (bloomLive) return;
        camBackup.Clear();
        var cams = Object.FindObjectsOfType<Camera>(true);
        for (int i = 0; i < cams.Length; i++)
        {
            Camera cam = cams[i];
            if (cam == null) continue;
            cam.allowHDR = true;
            var data = cam.GetComponent<UniversalAdditionalCameraData>();
            if (data == null)
                data = cam.gameObject.AddComponent<UniversalAdditionalCameraData>();
            camBackup.Add((data, data.renderPostProcessing));
            data.renderPostProcessing = true;
            data.volumeLayerMask |= 1;
        }
        bloomLive = true;
    }

    void BeginBloom()
    {
        if (!BloomEnabled)
        {
            EndBloomImmediate();
            return;
        }
        EnsureBloomVolume();
        ApplyBloomSettingsInternal();
        DOTween.Kill("VictoryBloom");
        EnableCameraPostProcessing();
        if (bloomVolume != null)
        {
            bloomVolume.isGlobal = true;
            bloomVolume.priority = 999f;
            bloomVolume.weight = 1f;
        }
    }

    void EndBloomImmediate()
    {
        DOTween.Kill("VictoryBloom");
        if (bloomVolume != null) bloomVolume.weight = 0f;
        bloomLive = false;
        for (int i = 0; i < camBackup.Count; i++)
        {
            if (camBackup[i].data != null)
                camBackup[i].data.renderPostProcessing = camBackup[i].pp;
        }
        camBackup.Clear();
    }

    void EndBloom()
    {
        DOTween.Kill("VictoryBloom");
        if (bloomVolume == null)
        {
            EndBloomImmediate();
            return;
        }
        float w = bloomVolume.weight;
        DOTween.To(() => w, x =>
            {
                w = x;
                if (bloomVolume != null) bloomVolume.weight = x;
            }, 0f, 0.35f)
            .SetUpdate(true)
            .SetId("VictoryBloom")
            .OnComplete(EndBloomImmediate);
    }

    public static void BurstAt(Vector3 worldPos, Color color)
    {
        if (instance == null) Bootstrap();
        instance?.EmitBurst(worldPos, color);
    }

    void EmitBurst(Vector3 origin, Color baseColor)
    {
        if (ps == null) BuildSystem();
        DetachFromCameraRig();
        var main = ps.main;
        main.simulationSpace = ParticleSystemSimulationSpace.World;

        int count = Mathf.Clamp(ParticleCount, 10, 600);
        var burst = new Burst
        {
            pos = new Vector3[count],
            vel = new Vector3[count],
            col = new Color[count],
            age = 0f,
            life = Life,
            baseSize = Mathf.Max(0.04f, PointSize),
            alive = true
        };

        for (int i = 0; i < count; i++)
        {
            burst.pos[i] = origin + new Vector3(
                (Random.value - 0.5f) * 0.85f,
                (Random.value - 0.5f) * 0.85f,
                (Random.value - 0.5f) * 0.85f);

            float u = Random.value;
            float v = Random.value;
            float theta = 2f * Mathf.PI * u;
            float phi = Mathf.Acos(2f * v - 1f);
            float dx = Mathf.Sin(phi) * Mathf.Cos(theta);
            float dy = Mathf.Sin(phi) * Mathf.Sin(theta);
            float dz = Mathf.Cos(phi);
            dy = Mathf.Abs(dy) * 0.5f + 0.4f;
            float len = Mathf.Sqrt(dx * dx + dy * dy + dz * dz);
            if (len < 1e-5f) len = 1f;
            dx /= len; dy /= len; dz /= len;

            float speed = Mathf.Max(0.5f, Force) * (0.45f + Random.value * 1.1f);
            burst.vel[i] = new Vector3(dx * speed, dy * speed, dz * speed);

            // 混一点白芯，再乘 HDR boost，Bloom 才容易亮起来
            Color c = Color.Lerp(baseColor, Color.white, Random.value * 0.55f);
            float boost = Mathf.Max(1f, ColorBoost);
            c.r = Mathf.Max(c.r, 0.12f) * boost;
            c.g = Mathf.Max(c.g, 0.12f) * boost;
            c.b = Mathf.Max(c.b, 0.12f) * boost;
            c.a = 1f;
            burst.col[i] = c;
        }

        bursts.Add(burst);
        if (!ps.isPlaying) ps.Play(true);
    }

    /// <summary>世界坐标点上的局内粒子爆（墙体炸开等）。</summary>
    public static void BurstPoints(IList<Vector3> points, Color color)
    {
        if (instance == null) Bootstrap();
        if (points == null || points.Count == 0) return;

        instance.BeginBloom();
        if (Camera.main != null && !HoldZoomCamera.IsHeld)
            Camera.main.transform.DOShakePosition(0.14f, 0.1f, 16, 90f, false, true)
                .SetUpdate(true);
        for (int i = 0; i < points.Count; i++)
            BurstAt(points[i], color);
        DOVirtual.DelayedCall(0.4f, () =>
        {
            if (instance != null)
                instance.EndBloom();
        }).SetUpdate(true).SetId("ClearBurstBloom");
    }

    /// <summary>
    /// 局内多排消除：同款粒子爆（含短 Bloom），不拆块、不停顿进界面。
    /// </summary>
    public static void BurstBlocksGameplay(IList<GameObject> blocks, Color? forcedColor = null)
    {
        if (instance == null) Bootstrap();
        if (blocks == null || blocks.Count == 0) return;

        instance.BeginBloom();

        if (Camera.main != null && !HoldZoomCamera.IsHeld)
            Camera.main.transform.DOShakePosition(0.12f, 0.08f, 14, 90f, false, true)
                .SetUpdate(true);

        for (int i = 0; i < blocks.Count; i++)
        {
            GameObject b = blocks[i];
            if (b == null) continue;
            Color c = forcedColor ?? Color.white;
            if (!forcedColor.HasValue)
            {
                try { c = GameUtils.GetBlockBurstColor(b.transform); }
                catch { /* ignore */ }
            }
            BurstAt(b.transform.position, c);
        }

        // 短 Bloom，不拖到通关那种 2 秒停顿
        DOVirtual.DelayedCall(0.4f, () =>
        {
            if (instance != null)
                instance.EndBloom();
        }).SetUpdate(true).SetId("ClearBurstBloom");
    }

    public static Tween ExplodeBlocksStaggered(
        IList<GameObject> blocks,
        System.Action onComplete,
        float interval = StaggerSec)
    {
        if (instance == null) Bootstrap();

        var list = new List<GameObject>(blocks != null ? blocks.Count : 0);
        if (blocks != null)
        {
            for (int i = 0; i < blocks.Count; i++)
                if (blocks[i] != null) list.Add(blocks[i]);
        }

        DidVictoryBurst = true;
        if (LastVictoryBurstBonus <= 0)
            LastVictoryBurstBonus = SumLeftoverScore(list);
        Debug.Log($"[VictoryBurst] explode count={list.Count} bonus={LastVictoryBurstBonus}");

        if (list.Count == 0)
        {
            onComplete?.Invoke();
            return null;
        }

        LevelScorePanel.EnsureVisible();
        LevelScorePanel.BringHudToFront();

        // 爆炸时仍保持较暗背景（不要把毛玻璃卸太透）
        try { VictoryScreenFx.SetFrostAmount(0.7f); } catch { /* ignore */ }

        instance.BeginBloom();

        if (Camera.main != null)
            Camera.main.transform.DOShakePosition(0.18f, 0.1f, 18, 90f, false, true)
                .SetUpdate(true);

        // 按 Y 层分组：同层一起炸，从上到下
        var byLayer = new Dictionary<int, List<GameObject>>();
        for (int i = 0; i < list.Count; i++)
        {
            GameObject b = list[i];
            if (b == null) continue;
            int key = GameUtils.GetBlockLayerKey(b.transform);
            if (!byLayer.TryGetValue(key, out List<GameObject> layerList))
            {
                layerList = new List<GameObject>(8);
                byLayer[key] = layerList;
            }
            layerList.Add(b);
        }

        var layerKeys = new List<int>(byLayer.Keys);
        layerKeys.Sort((a, b) => b.CompareTo(a)); // 高 Y 先炸

        float layerGap = LayerStaggerSec;

        Sequence seq = DOTween.Sequence().SetUpdate(true);
        for (int li = 0; li < layerKeys.Count; li++)
        {
            int layerKey = layerKeys[li];
            List<GameObject> layerBlocks = byLayer[layerKey];
            int layerIndex = li;

            seq.AppendCallback(() =>
            {
                // 一整层同时爆 + 一声层爆音效
                VictoryCyberSfx.CubeBurstLayer(layerIndex);

                var goldPts = new List<Vector3>(8);
                var goldCounts = new List<int>(8);
                int layerScore = 0;
                for (int i = 0; i < layerBlocks.Count; i++)
                {
                    GameObject b = layerBlocks[i];
                    if (b == null) continue;

                    layerScore += LeftoverScoreOf(b);

                    Color c = Color.white;
                    try { c = GameUtils.GetBlockBurstColor(b.transform); }
                    catch { /* ignore */ }

                    BurstAt(b.transform.position, c);

                    if (GoldLaneRound.IsStamped(b))
                    {
                        goldPts.Add(GoldLaneRound.HudFlyWorld(b));
                        goldCounts.Add(GoldCoinBurstFx.CoinsForBlock(b));
                    }

                    if (PlayerController.Instance != null)
                    {
                        PlayerController.Instance.blocks.Remove(b);
                        PlayerController.Instance.clones.Remove(b);
                    }

                    PlayBlockPool.ReturnCube(b);
                }

                if (goldPts.Count > 0)
                    GoldCoinBurstFx.PlayFromWorldPoints(goldPts, goldCounts, true);

                if (layerScore > 0 && Score2Manager.Instance != null)
                    Score2Manager.Instance.AddScore(layerScore, allowDuringVictory: true, animate: true);
            });

            if (li < layerKeys.Count - 1)
                seq.AppendInterval(layerGap);
        }

        // 爆炸完停顿半秒，再进成功界面
        seq.AppendInterval(AfterBurstPauseSec);
        seq.AppendCallback(() => instance?.EndBloom());
        seq.OnComplete(() => onComplete?.Invoke());
        return seq;
    }

    /// <summary>毛玻璃揭开后：等清场金币飞完，再开始总结。</summary>
    public static void CreditBurstToHudThen(System.Action done)
    {
        LevelScorePanel.EnsureVisible();
        LevelScorePanel.BringHudToFront();
        GoldCoinBurstFx.WaitUntilIdle(() => done?.Invoke());
    }
}
