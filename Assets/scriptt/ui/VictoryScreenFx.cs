// SPDX-License-Identifier: MIT
using System;
using System.Collections;
using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// 通关：停音 → 毛玻璃立刻出现 → 一闪一闪（同时方块 1s 渐变色）→ 回调（炸方块 → 成功界面）。
/// </summary>
public class VictoryScreenFx : MonoBehaviour
{
    const string OverlayName = "FrostGlassOverlay";
    const int FlashCount = 6;
    /// <summary>毛玻璃闪烁 + 方块改色总时长。</summary>
    public const float FlashRecolorDuration = 2f;

    static readonly int FrostId = Shader.PropertyToID("_FrostAmount");

    static VictoryScreenFx instance;
    bool playing;
    Sequence seq;

    MeshRenderer quad;
    GameObject overlayGo;
    MeshRenderer overlayMr;
    Material overlayMat;
    float savedTimeScale = 1f;
    bool gamePaused;
    bool frostOn;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Bootstrap()
    {
        if (instance != null) return;
        var go = new GameObject("VictoryScreenFx");
        DontDestroyOnLoad(go);
        instance = go.AddComponent<VictoryScreenFx>();
    }

    void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }
        instance = this;
    }

    void Update()
    {
        if (!WasKPressed()) return;

        if (ChapterUtil.IsRoguelikeEncounter)
        {
            Debug.Log("[VictoryScreenFx] K → 第二章阶段完成预览");
            Chapter2SectionComplete.DebugPreview();
            return;
        }

        if (PowerUI.Instance != null)
        {
            Debug.Log("[VictoryScreenFx] K → PowerUI 完整通关");
            PowerUI.Instance.DebugForceVictory();
            return;
        }

        Debug.Log("[VictoryScreenFx] K → 无 PowerUI，本地完整通关");
        PlayFullVictoryFallback();
    }

    static bool WasKPressed()
    {
        if (Keyboard.current != null && Keyboard.current.kKey.wasPressedThisFrame)
            return true;
        return Input.GetKeyDown(KeyCode.K);
    }

    /// <summary>无 PowerUI 时的通关兜底：毛玻璃闪完 → 炸场上方块 → 成功界面。</summary>
    public static void PlayFullVictoryFallback()
    {
        if (Chapter2SectionComplete.TryHandleGoal())
            return;
        if (instance == null) Bootstrap();
        if (StatusContant.FLAG == 2)
            return;

        StatusContant.UPDATEFLAG = 2;
        StatusContant.FLAG = 2;
        LevelPlayTimer.CaptureIfNeeded();
        var fieldBlocks = CubeParticleBurstFx.CollectLeftoverPlayCubes();
        CubeParticleBurstFx.ArmVictoryLeftovers(fieldBlocks);
        PlayerController.Instance?.StopGameplayForVictory();

        Play(() =>
        {
            var pc = PlayerController.Instance;
            if (pc != null && pc.tsCubes != null)
            {
                foreach (var ts in pc.tsCubes)
                {
                    if (ts != null) ts.SetActive(false);
                }
            }

            CubeParticleBurstFx.ExplodeBlocksStaggered(fieldBlocks, () =>
            {
                Hide();
                ResumeAudioForVictoryUi();
                CubeParticleBurstFx.CreditBurstToHudThen(() =>
                {
                    if (AchievementManager.Instance != null)
                        AchievementManager.Instance.victoryAction();
                    if (LevelManager.Instance != null)
                        LevelManager.Instance.Victory();
                });
            }, CubeParticleBurstFx.StaggerSec);
        });
    }

    void OnDestroy()
    {
        if (seq != null && seq.IsActive())
            seq.Kill();
        ReleaseFrost(restoreTime: true);
        if (overlayMat != null)
            Destroy(overlayMat);
        if (instance == this)
            instance = null;
    }

    /// <summary>正式通关演出：毛玻璃立刻 → 闪烁 → onComplete。</summary>
    public static void Play(Action onComplete)
    {
        if (instance == null) Bootstrap();
        // 打断预览/进行中的演出，确保通关回调一定能跑
        if (instance.playing || instance.gamePaused)
        {
            if (instance.seq != null && instance.seq.IsActive())
                instance.seq.Kill();
            instance.StopAllCoroutines();
            instance.playing = false;
            instance.EnsureTimeRunning();
        }
        instance.StartCoroutine(instance.PlayRoutine(onComplete, previewPause: false));
    }

    /// <summary>调试：只看毛玻璃+闪烁并暂停，不通关。</summary>
    public static void PlayFreezeOnly()
    {
        if (instance == null) Bootstrap();

        if (instance.frostOn && !instance.playing)
        {
            Hide();
            return;
        }

        if (instance.playing)
            return;

        instance.StartCoroutine(instance.PlayRoutine(null, previewPause: true));
    }

    public static void Hide()
    {
        if (instance == null) return;
        instance.ReleaseFrost(restoreTime: true);
        instance.playing = false;
        instance.frostOn = false;
    }

    IEnumerator PlayRoutine(Action onComplete, bool previewPause)
    {
        if (playing)
            yield break;
        playing = true;

        // 停音（AudioListener.pause 只是听不见，轨还在播；通关后解除暂停会继续响）
        AudioListener.pause = true;
        try { MistyForestAmbientBgm.NotifyGameplayEnded(); } catch { /* ignore */ }
        try { AtmosphereProxy.HardSilenceAll(); } catch { /* ignore */ }
        try { AtmosphereOverlayFx.StopAll(); } catch { /* ignore */ }
        try { ScreenWaterRippleFx.StopAll(); } catch { /* ignore */ }
        try { ScreenRainGlassFx.StopAll(); } catch { /* ignore */ }

        ClearFogScatterVideo.PausePlaybackKeepVisible();
        ClearFogScatterVideo.RebindBackdropMaterial();

        quad = ResolveQuad();
        if (quad == null)
        {
            Debug.LogWarning("[VictoryScreenFx] 找不到背景 Quad，跳过毛玻璃");
            playing = false;
            EnsureTimeRunning();
            onComplete?.Invoke();
            yield break;
        }

        quad.enabled = true;

        Texture videoTex = ClearFogScatterVideo.TryGetBackdropTexture();
        if (videoTex == null && quad.sharedMaterial != null)
            videoTex = quad.sharedMaterial.mainTexture;
        if (videoTex == null && quad.material != null)
            videoTex = quad.material.mainTexture;

        if (!EnsureOverlay(quad.transform, videoTex))
        {
            playing = false;
            EnsureTimeRunning();
            onComplete?.Invoke();
            yield break;
        }

        BindVideoTex(videoTex);
        overlayGo.SetActive(true);
        overlayMr.enabled = true;

        // 毛玻璃立刻满上 + 配音
        SetFrost(1f);
        frostOn = true;
        VictoryCyberSfx.FrostAppear();

        // 同步：方块 1 秒渐变成其他颜色（爆炸粒子会跟这色）
        var fieldBlocks = GameUtils.CollectFieldBlocks();
        GameUtils.TweenBlocksToVictoryColors(fieldBlocks, FlashRecolorDuration);

        // 一闪一闪，总时长对齐 1s（不受 timeScale 影响）
        float flashHalf = FlashRecolorDuration / (FlashCount * 2f);
        bool flashDone = false;
        if (seq != null && seq.IsActive()) seq.Kill();
        seq = DOTween.Sequence().SetUpdate(true);
        for (int i = 0; i < FlashCount; i++)
        {
            int tick = i;
            seq.Append(DOTween.To(() => 1f, SetFrost, 0.18f, flashHalf).SetEase(Ease.Linear));
            seq.AppendCallback(() => VictoryCyberSfx.FrostFlashTick(tick));
            seq.Append(DOTween.To(() => 0.18f, SetFrost, 1f, flashHalf).SetEase(Ease.Linear));
        }
        seq.OnComplete(() => flashDone = true);

        while (!flashDone)
            yield return null;

        SetFrost(1f);

        if (previewPause)
        {
            // 预览：闪完后暂停，再按 K 解除
            savedTimeScale = Time.timeScale > 0.01f ? Time.timeScale : 1f;
            Time.timeScale = 0f;
            gamePaused = true;
            playing = false;
            Debug.Log("[VictoryScreenFx] 预览完成（已暂停）。再按 K 解除。");
            yield break;
        }

        // 正式通关：保证时间在走，方便粒子爆炸
        EnsureTimeRunning();
        playing = false;
        Debug.Log("[VictoryScreenFx] 毛玻璃闪完 → 开始炸方块");
        onComplete?.Invoke();
    }

    void EnsureTimeRunning()
    {
        if (gamePaused)
        {
            Time.timeScale = savedTimeScale > 0.01f ? savedTimeScale : 1f;
            gamePaused = false;
        }
        else if (Time.timeScale < 0.01f)
        {
            Time.timeScale = 1f;
        }
    }

    bool EnsureOverlay(Transform quadTf, Texture videoTex)
    {
        Shader sh = Shader.Find("BoomCube/FrostedGlass");
        bool useFrostShader = sh != null && sh.isSupported;

        if (!useFrostShader)
            Debug.LogWarning("[VictoryScreenFx] BoomCube/FrostedGlass 不可用，改用半透明雾白兜底");

        Transform existing = quadTf.Find(OverlayName);
        if (existing != null)
        {
            overlayGo = existing.gameObject;
            overlayMr = overlayGo.GetComponent<MeshRenderer>();
        }
        else
        {
            overlayGo = GameObject.CreatePrimitive(PrimitiveType.Quad);
            overlayGo.name = OverlayName;
            var col = overlayGo.GetComponent<Collider>();
            if (col != null)
                Destroy(col);

            overlayGo.transform.SetParent(quadTf, false);
            overlayGo.transform.localPosition = new Vector3(0f, 0f, -0.02f);
            overlayGo.transform.localRotation = Quaternion.identity;
            overlayGo.transform.localScale = Vector3.one * 1.002f;
            overlayMr = overlayGo.GetComponent<MeshRenderer>();
        }

        if (overlayMr == null)
        {
            Debug.LogError("[VictoryScreenFx] Overlay 无 MeshRenderer");
            return false;
        }

        overlayMr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        overlayMr.receiveShadows = false;
        overlayMr.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
        overlayMr.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;

        if (overlayMat != null)
            Destroy(overlayMat);

        if (useFrostShader)
        {
            overlayMat = new Material(sh);
            overlayMat.name = "FrostGlassOverlayMat";
            // 重度马赛克毛玻璃：块大、噪粗、糊得更狠
            overlayMat.SetFloat("_BlurSize", 12f);
            overlayMat.SetFloat("_NoiseStrength", 0.52f);
            overlayMat.SetFloat("_Milk", 0.55f);
            overlayMat.SetFloat("_MaxAlpha", 0.9f);
            overlayMat.SetColor("_FrostColor", new Color(0.16f, 0.22f, 0.32f, 1f));
            if (overlayMat.HasProperty("_Darken"))
                overlayMat.SetFloat("_Darken", 0.5f);
            if (overlayMat.HasProperty("_MosaicBlocks"))
                overlayMat.SetFloat("_MosaicBlocks", 28f);   // 越小块越大
            if (overlayMat.HasProperty("_MosaicStrength"))
                overlayMat.SetFloat("_MosaicStrength", 1f);
            BindVideoTex(videoTex);
        }
        else
        {
            Shader fallback = Shader.Find("Sprites/Default");
            if (fallback == null)
                fallback = Shader.Find("Unlit/Transparent");
            if (fallback == null)
                fallback = Shader.Find("UI/Default");
            if (fallback == null)
            {
                Debug.LogError("[VictoryScreenFx] 连兜底透明 shader 都找不到");
                return false;
            }
            overlayMat = new Material(fallback);
            overlayMat.name = "FrostGlassFallbackMat";
            if (overlayMat.HasProperty("_MainTex"))
                overlayMat.SetTexture("_MainTex", Texture2D.whiteTexture);
            Color c = new Color(0.85f, 0.93f, 1f, 0f);
            if (overlayMat.HasProperty("_Color"))
                overlayMat.SetColor("_Color", c);
            overlayMat.color = c;
        }

        SetFrost(0f);
        overlayMr.sharedMaterial = overlayMat;
        return true;
    }

    void BindVideoTex(Texture videoTex)
    {
        if (overlayMat == null || videoTex == null) return;
        overlayMat.mainTexture = videoTex;
        if (overlayMat.HasProperty("_MainTex"))
            overlayMat.SetTexture("_MainTex", videoTex);
    }

    /// <summary>爆炸阶段可临时减弱毛玻璃，避免 Bloom 洗屏。</summary>
    public static void SetFrostAmount(float t)
    {
        if (instance == null) return;
        instance.SetFrost(t);
    }

    void SetFrost(float t)
    {
        t = Mathf.Clamp01(t);
        if (overlayMat == null) return;

        if (overlayMat.HasProperty(FrostId))
        {
            overlayMat.SetFloat(FrostId, t);
            return;
        }

        Color c = new Color(0.12f, 0.16f, 0.24f, 0.78f * t);
        if (overlayMat.HasProperty("_Color"))
            overlayMat.SetColor("_Color", c);
        overlayMat.color = c;
    }

    void ReleaseFrost(bool restoreTime)
    {
        if (seq != null && seq.IsActive())
            seq.Kill();

        SetFrost(0f);
        if (overlayGo != null)
            overlayGo.SetActive(false);

        frostOn = false;

        if (restoreTime)
            EnsureTimeRunning();

        ClearFogScatterVideo.RebindBackdropMaterial();
        // 非雾林关：Rebind 会把视频材质贴回，再盖回纯黑（第 3 / 5 关自管背景除外）
        if (!LevelAtmosphereGate.UsesDawnFogAtmosphere
            && !LevelAtmosphereGate.UsesRainGlassAtmosphere
            && !LevelAtmosphereGate.UsesLevel5PhotoAtmosphere)
            ClearFogScatterVideo.ApplySolidBlackBackdrop();
    }

    static MeshRenderer ResolveQuad()
    {
        MeshRenderer q = ClearFogScatterVideo.TryGetBackdropQuad();
        if (q != null) return q;

        Camera cam = Camera.main;
        if (cam == null)
            cam = FindObjectOfType<Camera>();
        if (cam == null) return null;

        var fit = cam.GetComponentInChildren<FitQuadToCamera>(true);
        if (fit != null)
        {
            var mr = fit.GetComponent<MeshRenderer>();
            if (mr != null) return mr;
        }

        var t = cam.transform.Find("Quad");
        if (t != null)
        {
            var mr = t.GetComponent<MeshRenderer>();
            if (mr != null) return mr;
        }

        var all = cam.GetComponentsInChildren<MeshRenderer>(true);
        for (int i = 0; i < all.Length; i++)
        {
            if (all[i] != null && all[i].gameObject.name.IndexOf("Quad", StringComparison.OrdinalIgnoreCase) >= 0)
                return all[i];
        }
        return null;
    }

    public static void ResumeAudioForVictoryUi()
    {
        AudioListener.pause = false;
        // 不要 RestoreMasterVolume：通关后只播胜利 UI 配音，背景四分轨保持停住
    }
}
