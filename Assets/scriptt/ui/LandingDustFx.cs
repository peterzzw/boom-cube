// SPDX-License-Identifier: MIT
using UnityEngine;

/// <summary>
/// 落地灰尘：接触面底心喷尘雾。
/// </summary>
public class LandingDustFx : MonoBehaviour
{
    public static bool Enabled = true;
    public static bool BurstAllClones = false; // false=只喷接触下方的块
    public static int DustCount = 28;
    public static float LifeMin = 0.45f;
    public static float LifeMax = 0.9f;
    public static float SizeMin = 0.7f;
    public static float SizeMax = 1.4f;
    public static float SpeedMin = 1.2f;
    public static float SpeedMax = 3.2f;
    public static float Spread = 0.22f;
    public static float LiftY = 0.08f;
    public static float Gravity = 0.25f;
    public static float Alpha = 0.85f;
    public static float GrayMix = 0.55f;
    public static bool UseAdditive = true;
    public static int LastBurstCount;
    public static string LastStatus = "未触发";

    static LandingDustFx instance;
    ParticleSystem ps;
    Material mat;
    Texture2D softTex;
    bool builtAdditive = true;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Bootstrap()
    {
        if (instance != null) return;
        var go = new GameObject("LandingDustFx");
        Object.DontDestroyOnLoad(go);
        instance = go.AddComponent<LandingDustFx>();
    }

    void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }
        instance = this;
        Build();
    }

    void OnDestroy()
    {
        if (instance == this) instance = null;
        if (mat != null) Destroy(mat);
        if (softTex != null) Destroy(softTex);
    }

    void EnsureBuilt()
    {
        if (ps == null || mat == null || builtAdditive != UseAdditive)
            Rebuild();
    }

    void Rebuild()
    {
        if (ps != null)
        {
            Destroy(ps.gameObject);
            ps = null;
        }
        if (mat != null)
        {
            Destroy(mat);
            mat = null;
        }
        Build();
    }

    void Build()
    {
        if (softTex == null)
            softTex = MakeSoftDot(64);

        builtAdditive = UseAdditive;
        mat = UseAdditive ? MakeAdditiveMat(softTex) : MakeAlphaMat(softTex);

        var go = new GameObject("Dust");
        go.transform.SetParent(transform, false);
        go.layer = 0;
        ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        var main = ps.main;
        main.loop = false;
        main.playOnAwake = false;
        main.duration = 2f;
        main.startLifetime = 0.6f;
        main.startSpeed = 0f;
        main.startSize = 1f;
        main.maxParticles = 2048;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.gravityModifier = Gravity;
        main.scalingMode = ParticleSystemScalingMode.Hierarchy;
        main.cullingMode = ParticleSystemCullingMode.AlwaysSimulate;

        var emission = ps.emission;
        emission.enabled = false;
        var shape = ps.shape;
        shape.enabled = false;

        var colorOver = ps.colorOverLifetime;
        colorOver.enabled = true;
        var grad = new Gradient();
        grad.SetKeys(
            new[]
            {
                new GradientColorKey(Color.white, 0f),
                new GradientColorKey(new Color(0.85f, 0.85f, 0.82f), 1f)
            },
            new[]
            {
                new GradientAlphaKey(1f, 0f),
                new GradientAlphaKey(0.7f, 0.4f),
                new GradientAlphaKey(0f, 1f)
            });
        colorOver.color = grad;

        var sizeOver = ps.sizeOverLifetime;
        sizeOver.enabled = true;
        sizeOver.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 0.55f, 1f, 1.85f));

        var renderer = ps.GetComponent<ParticleSystemRenderer>();
        renderer.renderMode = ParticleSystemRenderMode.Billboard;
        renderer.sharedMaterial = mat;
        renderer.material = mat;
        renderer.alignment = ParticleSystemRenderSpace.View;
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        renderer.receiveShadows = false;
        renderer.sortingOrder = 50;
        renderer.allowRoll = true;
    }

    public static void BurstAtContact(Transform blockRoot)
    {
        if (!Enabled) return;
        if (instance == null) Bootstrap();
        if (blockRoot == null) return;
        instance?.Emit(blockRoot);
    }

    public static void BurstMany(System.Collections.Generic.IList<GameObject> blocks)
    {
        if (!Enabled) return;
        if (blocks == null || blocks.Count == 0)
        {
            LastBurstCount = 0;
            LastStatus = "列表为空";
            return;
        }
        int n = 0;
        for (int i = 0; i < blocks.Count; i++)
        {
            if (blocks[i] == null) continue;
            BurstAtContact(blocks[i].transform);
            n++;
        }
        LastBurstCount = n;
        LastStatus = n > 0 ? $"喷了 {n} 块" : "无有效块";
    }

    public static void TestBurstInFrontOfCamera()
    {
        if (instance == null) Bootstrap();
        Camera cam = Camera.main;
        Vector3 pos = cam != null
            ? cam.transform.position + cam.transform.forward * 4f + Vector3.down * 0.5f
            : new Vector3(0f, 0.5f, 0f);
        instance?.EmitAt(pos, new Color(0.7f, 0.68f, 0.62f, 1f));
        LastStatus = "测试喷雾 @ " + pos.ToString("F1");
        LastBurstCount = 1;
    }

    void Emit(Transform blockRoot)
    {
        EnsureBuilt();
        if (!TryGetBottomCenter(blockRoot, out Vector3 origin, out Color tint))
        {
            origin = blockRoot.position + Vector3.down * 0.45f;
            tint = new Color(0.62f, 0.6f, 0.55f, 1f);
        }
        EmitAt(origin, tint);
    }

    void EmitAt(Vector3 origin, Color tint)
    {
        EnsureBuilt();
        var main = ps.main;
        main.gravityModifier = Gravity;

        origin.y += LiftY;

        Color dust = Color.Lerp(tint, new Color(0.72f, 0.7f, 0.65f, 1f), GrayMix);
        dust.a = Alpha;

        if (!ps.isPlaying)
            ps.Play(true);

        int count = Mathf.Max(1, DustCount);
        for (int i = 0; i < count; i++)
        {
            float ang = Random.Range(0f, Mathf.PI * 2f);
            Vector3 dir = new Vector3(Mathf.Cos(ang), Random.Range(0.08f, 0.45f), Mathf.Sin(ang)).normalized;

            var ep = new ParticleSystem.EmitParams
            {
                position = origin + new Vector3(
                    Random.Range(-Spread, Spread),
                    Random.Range(0f, Spread * 0.35f),
                    Random.Range(-Spread, Spread)),
                velocity = dir * Random.Range(SpeedMin, SpeedMax),
                startSize = Random.Range(SizeMin, SizeMax),
                startLifetime = Random.Range(LifeMin, LifeMax),
                startColor = dust
            };
            ps.Emit(ep, 1);
        }
    }

    static bool TryGetBottomCenter(Transform blockRoot, out Vector3 bottomCenter, out Color tint)
    {
        bottomCenter = blockRoot.position + Vector3.down * 0.45f;
        tint = GameUtils.GetActivePlayColor();

        Renderer[] renderers = GameUtils.GetBlockVisualRenderers(blockRoot);
        bool any = false;
        Bounds wb = default;
        for (int i = 0; i < renderers.Length; i++)
        {
            Renderer r = renderers[i];
            if (r == null || !r.enabled || !r.gameObject.activeInHierarchy) continue;
            if (!any)
            {
                wb = r.bounds;
                any = true;
            }
            else
                wb.Encapsulate(r.bounds);
        }

        if (!any)
            return false;

        bottomCenter = new Vector3(wb.center.x, wb.min.y, wb.center.z);
        tint = GameUtils.GetBlockVisualColor(blockRoot);
        return true;
    }

    static Material MakeAdditiveMat(Texture tex)
    {
        Shader sh = Shader.Find("Universal Render Pipeline/Particles/Unlit");
        if (sh == null) sh = Shader.Find("Particles/Standard Unlit");
        if (sh == null) sh = Shader.Find("Sprites/Default");
        var m = new Material(sh);
        m.SetTexture("_BaseMap", tex);
        if (m.HasProperty("_MainTex"))
            m.SetTexture("_MainTex", tex);
        if (m.HasProperty("_Surface"))
            m.SetFloat("_Surface", 1f);
        if (m.HasProperty("_Blend"))
            m.SetFloat("_Blend", 1f);
        if (m.HasProperty("_Cull"))
            m.SetFloat("_Cull", 0f);
        m.renderQueue = 3000;
        if (m.HasProperty("_SrcBlend"))
            m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
        if (m.HasProperty("_DstBlend"))
            m.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.One);
        if (m.HasProperty("_ZWrite"))
            m.SetFloat("_ZWrite", 0f);
        m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        return m;
    }

    static Material MakeAlphaMat(Texture tex)
    {
        Shader sh = Shader.Find("Universal Render Pipeline/Particles/Unlit");
        if (sh == null) sh = Shader.Find("Particles/Standard Unlit");
        if (sh == null) sh = Shader.Find("Sprites/Default");
        var m = new Material(sh);
        m.SetTexture("_BaseMap", tex);
        if (m.HasProperty("_MainTex"))
            m.SetTexture("_MainTex", tex);
        if (m.HasProperty("_Surface"))
            m.SetFloat("_Surface", 1f);
        if (m.HasProperty("_Blend"))
            m.SetFloat("_Blend", 0f);
        if (m.HasProperty("_Cull"))
            m.SetFloat("_Cull", 0f);
        m.renderQueue = 3000;
        if (m.HasProperty("_SrcBlend"))
            m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
        if (m.HasProperty("_DstBlend"))
            m.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        if (m.HasProperty("_ZWrite"))
            m.SetFloat("_ZWrite", 0f);
        m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        m.EnableKeyword("_ALPHABLEND_ON");
        return m;
    }

    static Texture2D MakeSoftDot(int size)
    {
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        tex.filterMode = FilterMode.Bilinear;
        float r = size * 0.5f;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dx = (x + 0.5f - r) / r;
                float dy = (y + 0.5f - r) / r;
                float d = Mathf.Sqrt(dx * dx + dy * dy);
                float a = Mathf.Clamp01(1f - d);
                a = a * a * (0.55f + 0.45f * a);
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }
        }
        tex.Apply(false, false);
        return tex;
    }
}
