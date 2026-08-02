// SPDX-License-Identifier: MIT
// Copyright (c) 2026 boom-cube contributors
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 按 P：从屏幕外飞入，沿正弦曲线穿梭（拖尾），飞出屏幕后才消失。
/// </summary>
public class AtmosphereOverlayFx : MonoBehaviour
{
    struct SineFlight
    {
        public uint seed;
        public Vector3 origin;
        public Vector3 dir;
        public Vector3 perp;
        public float speed;
        public float amp;
        public float omega;
        public float phase;
        public float birth;
        public bool seenOnScreen;
        public bool fading;
        public float fadeT;
    }

    static AtmosphereOverlayFx instance;

    const float OverlayDistanceBias = 2.5f;
    const KeyCode PreviewKey = KeyCode.P;
    const int ParticleBufSize = 64;
    const float ViewportMargin = 0.08f;
    const float TrailFadeSec = 1.15f; // 飞出后渐渐透明再消失

    Camera cam;
    Transform root;
    float overlayDist;
    ParticleSystem meteorPs;
    bool built;
    ParticleSystem.Particle[] particleBuf;
    readonly List<SineFlight> flights = new List<SineFlight>(16);
    static Texture2D softDotTex;
    static Material sharedMat;
    static Material trailMat;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Bootstrap()
    {
        if (instance != null) return;
        var go = new GameObject("AtmosphereOverlayFx");
        Object.DontDestroyOnLoad(go);
        instance = go.AddComponent<AtmosphereOverlayFx>();
    }

    void Update()
    {
        if (!built)
        {
            if (TryBuild())
                built = true;
            else
                return;
        }

        if (Input.GetKeyDown(PreviewKey) && !stopped)
            TriggerStage1Preview();
    }

    void LateUpdate()
    {
        if (stopped || !built || meteorPs == null)
            return;
        DriveSineFlights();
    }

    bool TryBuild()
    {
        cam = Camera.main;
        if (cam == null)
        {
            var cams = Object.FindObjectsOfType<Camera>();
            for (int i = 0; i < cams.Length; i++)
            {
                if (cams[i] != null && cams[i].CompareTag("MainCamera"))
                {
                    cam = cams[i];
                    break;
                }
            }
        }
        if (cam == null) return false;

        float bgDist = ResolveBackgroundDistance(cam);
        overlayDist = Mathf.Max(3f, bgDist - OverlayDistanceBias);

        root = new GameObject("Stage1MeteorOverlay").transform;
        root.SetParent(cam.transform, false);
        root.localPosition = new Vector3(0f, 0f, overlayDist);
        root.localRotation = Quaternion.identity;

        meteorPs = CreateMeteorSystem(root);
        particleBuf = new ParticleSystem.Particle[ParticleBufSize];
        return true;
    }

    static float ResolveBackgroundDistance(Camera cam)
    {
        var fit = cam.GetComponentInChildren<FitQuadToCamera>(true);
        if (fit != null && fit.distance > 1f)
            return fit.distance;

        var t = cam.transform.Find("Quad");
        if (t != null)
        {
            float z = Mathf.Abs(t.localPosition.z);
            if (z > 1f) return z;
        }
        return 80f;
    }

    ParticleSystem CreateMeteorSystem(Transform parent)
    {
        var go = new GameObject("Meteors");
        go.transform.SetParent(parent, false);
        go.transform.localPosition = Vector3.zero;

        var ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        var main = ps.main;
        main.loop = false;
        main.playOnAwake = false;
        main.duration = 0.15f;
        main.startLifetime = 60f;
        main.startSpeed = 0f;
        main.startSize = 0.01f; // 只留拖尾，头几乎不可见
        // alpha=1 供拖尾继承；头用 RenderMode.None 不画
        main.startColor = new Color(0.92f, 0.96f, 1f, 1f);
        main.maxParticles = 64;
        main.simulationSpace = ParticleSystemSimulationSpace.Local;
        main.gravityModifier = 0f;
        main.scalingMode = ParticleSystemScalingMode.Hierarchy;

        var emission = ps.emission;
        emission.rateOverTime = 0f;

        var shape = ps.shape;
        shape.enabled = false;

        var force = ps.forceOverLifetime;
        force.enabled = false;

        var custom = ps.customData;
        custom.enabled = false;

        var col = ps.colorOverLifetime;
        col.enabled = false;

        var size = ps.sizeOverLifetime;
        size.enabled = false;

        var trails = ps.trails;
        trails.enabled = true;
        trails.mode = ParticleSystemTrailMode.PerParticle;
        trails.lifetime = 1.35f;
        trails.ratio = 1f;
        trails.minVertexDistance = 0.03f;
        trails.worldSpace = false;
        trails.dieWithParticles = true;
        trails.sizeAffectsWidth = false;
        trails.inheritParticleColor = true; // 用粒子颜色/alpha 做拖尾着色与渐隐
        trails.colorOverLifetime = new Gradient
        {
            colorKeys = new[]
            {
                new GradientColorKey(Color.white, 0f),
                new GradientColorKey(Color.white, 1f)
            },
            alphaKeys = new[]
            {
                new GradientAlphaKey(1f, 0f),
                new GradientAlphaKey(0.7f, 0.5f),
                new GradientAlphaKey(0.15f, 1f)
            }
        };
        trails.widthOverTrail = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1.35f, 1f, 0.08f));

        var renderer = ps.GetComponent<ParticleSystemRenderer>();
        // 不画头部拉伸点，只渲染拖尾
        renderer.renderMode = ParticleSystemRenderMode.None;
        renderer.cameraVelocityScale = 0f;
        renderer.velocityScale = 0f;
        renderer.lengthScale = 0f;
        renderer.alignment = ParticleSystemRenderSpace.View;
        renderer.material = GetOrCreateDotMaterial();
        renderer.trailMaterial = GetOrCreateTrailMaterial();
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        renderer.receiveShadows = false;
        renderer.minParticleSize = 0.005f;
        renderer.maxParticleSize = 0.18f;

        return ps;
    }

    void DriveSineFlights()
    {
        if (flights.Count == 0)
            return;

        int n = meteorPs.GetParticles(particleBuf);
        if (n <= 0)
        {
            flights.Clear();
            return;
        }

        float now = Time.time;
        float dt = Time.deltaTime;
        for (int i = 0; i < n; i++)
        {
            uint seed = particleBuf[i].randomSeed;
            int fi = FindFlight(seed);
            if (fi < 0)
            {
                particleBuf[i].remainingLifetime = 0f;
                continue;
            }

            SineFlight f = flights[fi];
            float t = now - f.birth;
            float sine = Mathf.Sin(f.omega * t + f.phase);
            float cosine = Mathf.Cos(f.omega * t + f.phase);

            Vector3 pos = f.origin + f.dir * (f.speed * t) + f.perp * (f.amp * sine);
            Vector3 vel = f.dir * f.speed + f.perp * (f.amp * f.omega * cosine);

            // 渐隐时略减速，更自然收束
            float speedMul = f.fading ? Mathf.Lerp(1f, 0.35f, f.fadeT / TrailFadeSec) : 1f;
            particleBuf[i].position = pos;
            particleBuf[i].velocity = vel * speedMul;

            float alpha = 1f;
            if (f.fading)
            {
                f.fadeT += dt;
                float u = Mathf.Clamp01(f.fadeT / TrailFadeSec);
                // 先慢后快的透明曲线
                alpha = 1f - (u * u);
                if (u >= 1f)
                {
                    particleBuf[i].remainingLifetime = 0f;
                    flights.RemoveAt(fi);
                    continue;
                }
                flights[fi] = f;
            }
            else
            {
                Vector3 world = meteorPs.transform.TransformPoint(pos);
                Vector3 vp = cam.WorldToViewportPoint(world);
                bool inFront = vp.z > 0f;
                bool onScreen = inFront
                    && vp.x > -ViewportMargin && vp.x < 1f + ViewportMargin
                    && vp.y > -ViewportMargin && vp.y < 1f + ViewportMargin;

                if (onScreen)
                {
                    f.seenOnScreen = true;
                    flights[fi] = f;
                }
                else if (f.seenOnScreen || t > 25f)
                {
                    f.fading = true;
                    f.fadeT = 0f;
                    flights[fi] = f;
                }
            }

            Color32 c = particleBuf[i].startColor;
            c.a = (byte)Mathf.Clamp(Mathf.RoundToInt(alpha * 255f), 0, 255);
            particleBuf[i].startColor = c;
        }

        meteorPs.SetParticles(particleBuf, n);
    }

    int FindFlight(uint seed)
    {
        for (int i = 0; i < flights.Count; i++)
        {
            if (flights[i].seed == seed)
                return i;
        }
        return -1;
    }

    void PickSineLaunch(out Vector3 localPos, out SineFlight flight)
    {
        float halfH = Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad) * overlayDist;
        float halfW = halfH * cam.aspect;
        float span = Mathf.Max(halfW, halfH) * 2.2f;

        float speed = Random.Range(Mathf.Max(8f, span * 0.18f), Mathf.Max(12f, span * 0.28f));
        float cycles = Random.Range(1.2f, 1.8f);
        float omega = (cycles * Mathf.PI * 2f) * speed / span;
        float amp = Mathf.Clamp(span * Random.Range(0.04f, 0.07f), 1.75f, halfH * 0.275f);
        float phase = (Random.value > 0.5f ? 0f : Mathf.PI) + Random.Range(-0.35f, 0.35f);

        int edge = Random.Range(0, 4);
        Vector3 dir;
        float margin = 1.12f;
        switch (edge)
        {
            case 0:
                localPos = new Vector3(-halfW * margin, Random.Range(-halfH * 0.55f, halfH * 0.55f), 0f);
                dir = new Vector3(1f, Random.Range(-0.15f, 0.15f), 0f).normalized;
                break;
            case 1:
                localPos = new Vector3(halfW * margin, Random.Range(-halfH * 0.55f, halfH * 0.55f), 0f);
                dir = new Vector3(-1f, Random.Range(-0.15f, 0.15f), 0f).normalized;
                break;
            case 2:
                localPos = new Vector3(Random.Range(-halfW * 0.55f, halfW * 0.55f), halfH * margin, 0f);
                dir = new Vector3(Random.Range(-0.15f, 0.15f), -1f, 0f).normalized;
                break;
            default:
                localPos = new Vector3(Random.Range(-halfW * 0.55f, halfW * 0.55f), -halfH * margin, 0f);
                dir = new Vector3(Random.Range(-0.15f, 0.15f), 1f, 0f).normalized;
                break;
        }

        flight = new SineFlight
        {
            origin = localPos,
            dir = dir,
            perp = new Vector3(-dir.y, dir.x, 0f).normalized,
            speed = speed,
            amp = amp,
            omega = omega,
            phase = phase,
            birth = Time.time,
            seenOnScreen = false,
            fading = false,
            fadeT = 0f
        };
    }

    public void TriggerStage1Preview()
    {
        PlayBurstInternal(colorful: false);
    }

    /// <summary>气氛加重时调用：叠加拖尾流星（与按 P 相同）。</summary>
    public static void PlayBurst()
    {
        if (stopped) return;
        EnsureInstance().PlayBurstInternal(colorful: false);
    }

    /// <summary>峰值循环：彩色拖尾。</summary>
    public static void PlayColorfulBurst()
    {
        if (stopped) return;
        EnsureInstance().PlayBurstInternal(colorful: true);
    }

    /// <summary>通关 / 结束：立刻清掉全部拖尾并禁止再生成。</summary>
    public static void StopAll()
    {
        stopped = true;
        if (instance == null) return;
        instance.StopAllInternal();
    }

    /// <summary>新开局可再开拖尾。</summary>
    public static void ResumeForGameplay()
    {
        stopped = false;
    }

    static bool stopped;

    void StopAllInternal()
    {
        flights.Clear();
        if (meteorPs != null)
            meteorPs.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
    }

    static AtmosphereOverlayFx EnsureInstance()
    {
        if (instance == null)
        {
            var go = new GameObject("AtmosphereOverlayFx");
            Object.DontDestroyOnLoad(go);
            instance = go.AddComponent<AtmosphereOverlayFx>();
        }
        return instance;
    }

    void PlayBurstInternal(bool colorful)
    {
        if (stopped) return;
        if (!built && !TryBuild())
        {
            Debug.LogWarning("[AtmosphereOverlayFx] 尚未找到主相机，稍后再试");
            return;
        }

        built = true;
        if (meteorPs == null || cam == null) return;

        float bgDist = ResolveBackgroundDistance(cam);
        overlayDist = Mathf.Max(3f, bgDist - OverlayDistanceBias);
        root.localPosition = new Vector3(0f, 0f, overlayDist);

        meteorPs.transform.localPosition = Vector3.zero;
        meteorPs.transform.localRotation = Quaternion.identity;

        if (!meteorPs.isPlaying)
            meteorPs.Play(true);

        // 叠加新流星，不清理已有轨迹
        int count = Random.Range(1, 3);
        for (int i = 0; i < count; i++)
        {
            PickSineLaunch(out Vector3 pos, out SineFlight flight);

            Color startCol = colorful ? RandomVividColor() : new Color(0.92f, 0.96f, 1f, 1f);
            var ep = new ParticleSystem.EmitParams
            {
                position = pos,
                velocity = flight.dir * flight.speed,
                startSize = 0.01f,
                startLifetime = 60f,
                startColor = startCol
            };
            meteorPs.Emit(ep, 1);

            int n = meteorPs.GetParticles(particleBuf);
            uint newSeed = 0;
            bool found = false;
            for (int p = n - 1; p >= 0; p--)
            {
                if (FindFlight(particleBuf[p].randomSeed) < 0)
                {
                    newSeed = particleBuf[p].randomSeed;
                    found = true;
                    break;
                }
            }
            if (!found) continue;

            flight.seed = newSeed;
            flight.origin = pos;
            flights.Add(flight);
        }

        Debug.Log($"[AtmosphereOverlayFx] 拖尾 +{count}（共 {flights.Count} 条{(colorful ? "·彩色" : "")}）");
    }

    static Color RandomVividColor()
    {
        // 高饱和随机色，略偏亮，拖尾更鲜艳
        float h = Random.value;
        float s = Random.Range(0.72f, 1f);
        float v = Random.Range(0.88f, 1f);
        Color c = Color.HSVToRGB(h, s, v);
        c.a = 1f;
        return c;
    }

    static Texture2D GetSoftDotTexture()
    {
        if (softDotTex != null) return softDotTex;

        const int size = 32;
        softDotTex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        softDotTex.wrapMode = TextureWrapMode.Clamp;
        softDotTex.filterMode = FilterMode.Bilinear;
        float c = (size - 1) * 0.5f;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dx = (x - c) / c;
                float dy = (y - c) / c;
                float d = Mathf.Sqrt(dx * dx + dy * dy);
                float a = Mathf.Clamp01(1f - d);
                a *= a;
                softDotTex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }
        }
        softDotTex.Apply(false, false);
        return softDotTex;
    }

    static Material GetOrCreateDotMaterial()
    {
        if (sharedMat != null) return sharedMat;
        Shader sh = Shader.Find("BoomCube/SoftDustParticle");
        if (sh == null) sh = Shader.Find("Particles/Standard Unlit");
        if (sh == null) sh = Shader.Find("Sprites/Default");
        sharedMat = new Material(sh);
        Texture2D tex = GetSoftDotTexture();
        sharedMat.mainTexture = tex;
        if (sharedMat.HasProperty("_MainTex")) sharedMat.SetTexture("_MainTex", tex);
        if (sharedMat.HasProperty("_BaseMap")) sharedMat.SetTexture("_BaseMap", tex);
        if (sharedMat.HasProperty("_Color")) sharedMat.SetColor("_Color", Color.white);
        if (sharedMat.HasProperty("_BaseColor")) sharedMat.SetColor("_BaseColor", Color.white);
        sharedMat.SetInt("_ZWrite", 0);
        sharedMat.renderQueue = 3000;
        return sharedMat;
    }

    static Material GetOrCreateTrailMaterial()
    {
        if (trailMat == null)
        {
            Shader sh = Shader.Find("BoomCube/SoftDustParticle");
            if (sh == null) sh = Shader.Find("Sprites/Default");
            trailMat = new Material(sh);
            Texture2D tex = GetSoftDotTexture();
            trailMat.mainTexture = tex;
            if (trailMat.HasProperty("_MainTex")) trailMat.SetTexture("_MainTex", tex);
            if (trailMat.HasProperty("_BaseMap")) trailMat.SetTexture("_BaseMap", tex);
            trailMat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            trailMat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.One);
            trailMat.SetInt("_ZWrite", 0);
            trailMat.renderQueue = 3001;
        }

        if (trailMat.HasProperty("_Color")) trailMat.SetColor("_Color", Color.white);
        if (trailMat.HasProperty("_BaseColor")) trailMat.SetColor("_BaseColor", Color.white);
        return trailMat;
    }

    void OnDestroy()
    {
        if (instance == this)
            instance = null;
    }
}
