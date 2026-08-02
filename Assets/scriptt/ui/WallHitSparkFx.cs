// SPDX-License-Identifier: MIT
using UnityEngine;

/// <summary>
/// 碰壁小火花：从接触面中心飞出。不改方块缩放/位移。
/// </summary>
public class WallHitSparkFx : MonoBehaviour
{
    const int SparkCount = 18;
    const float LifeMin = 0.18f;
    const float LifeMax = 0.45f;
    const float SizeMin = 0.22f;
    const float SizeMax = 0.42f;
    const float SpeedMin = 2.5f;
    const float SpeedMax = 6.5f;

    static readonly Color Hot = new Color(1f, 0.92f, 0.45f, 1f);
    static readonly Color Cool = new Color(1f, 0.35f, 0.12f, 1f);

    static WallHitSparkFx instance;
    ParticleSystem ps;
    Material mat;
    Texture2D softTex;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Bootstrap()
    {
        if (instance != null) return;
        var go = new GameObject("WallHitSparkFx");
        Object.DontDestroyOnLoad(go);
        instance = go.AddComponent<WallHitSparkFx>();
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

    void Build()
    {
        softTex = MakeSoftDot(48);
        mat = MakeAdditiveMat(softTex);

        var go = new GameObject("Sparks");
        go.transform.SetParent(transform, false);
        ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        var main = ps.main;
        main.loop = false;
        main.playOnAwake = false;
        main.duration = 1f;
        main.startLifetime = 0.25f;
        main.startSpeed = 0f;
        main.startSize = 0.3f;
        main.maxParticles = 512;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.gravityModifier = 0.65f;
        main.scalingMode = ParticleSystemScalingMode.Shape;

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
                new GradientColorKey(Hot, 0.35f),
                new GradientColorKey(Cool, 1f)
            },
            new[]
            {
                new GradientAlphaKey(1f, 0f),
                new GradientAlphaKey(0.85f, 0.4f),
                new GradientAlphaKey(0f, 1f)
            });
        colorOver.color = grad;

        var sizeOver = ps.sizeOverLifetime;
        sizeOver.enabled = true;
        sizeOver.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0.05f));

        var renderer = ps.GetComponent<ParticleSystemRenderer>();
        renderer.renderMode = ParticleSystemRenderMode.Billboard;
        renderer.sharedMaterial = mat;
        renderer.alignment = ParticleSystemRenderSpace.View;
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        renderer.receiveShadows = false;
    }

    public static void BurstAt(Vector3 worldPos, Vector3 outward)
    {
        if (instance == null) Bootstrap();
        instance?.Emit(worldPos, outward);
    }

    // 兼容旧调用签名（忽略颜色）
    public static void BurstAt(Vector3 worldPos, Vector3 outward, Color _)
    {
        BurstAt(worldPos, outward);
    }

    void Emit(Vector3 origin, Vector3 outward)
    {
        if (ps == null) Build();

        if (outward.sqrMagnitude < 0.01f)
            return;
        outward.Normalize();

        if (!ps.isPlaying)
            ps.Play(true);

        Vector3 tangent = Mathf.Abs(outward.x) > 0.5f ? Vector3.forward : Vector3.right;

        for (int i = 0; i < SparkCount; i++)
        {
            Vector3 dir = (
                outward * (0.75f + Random.value * 0.55f)
                + tangent * (Random.value - 0.5f) * 1.1f
                + Vector3.up * (0.35f + Random.value * 0.9f)
            ).normalized;

            var ep = new ParticleSystem.EmitParams
            {
                position = origin,
                velocity = dir * Random.Range(SpeedMin, SpeedMax),
                startSize = Random.Range(SizeMin, SizeMax),
                startLifetime = Random.Range(LifeMin, LifeMax),
                startColor = Color.Lerp(Hot, Cool, Random.value * 0.7f)
            };
            ps.Emit(ep, 1);
        }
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
                a = a * a;
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }
        }
        tex.Apply(false, true);
        return tex;
    }
}
