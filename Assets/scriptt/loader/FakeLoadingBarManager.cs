// SPDX-License-Identifier: MIT
// Copyright (c) 2026 boom-cube contributors
using System.Collections;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 进关假加载：ready 页逻辑不变；四个 3D 方块放大缩小。
/// 舞台 / 相机 / RT / 方块走对象池，重复进关不反复 Create/Destroy。
/// </summary>
public class FakeLoadingBarManager : MonoBehaviour
{
    public static FakeLoadingBarManager Instance;

    [Header("UI设置")]
    public Image fillImage;
    public float loadDuration = 2f;
    public GameObject redme;

    const float PulseUp = 0.38f;
    const float PulseDown = 0.32f;
    const float Stagger = 0.3f;
    const float Gap = 1.15f;
    const int LoadingLayer = 31;
    const int CubeCount = 4;

    static readonly Color[] CubePalette =
    {
        new Color(0.05f, 0.92f, 1f),
        new Color(0.15f, 0.9f, 0.25f),
        new Color(1f, 0.88f, 0.12f),
        new Color(1f, 0.32f, 0.28f)
    };

    static readonly float[] DepthZ = { 0.55f, -0.15f, -0.35f, 0.4f };
    static readonly float[] HeightY = { 0.12f, -0.08f, 0.18f, -0.05f };
    static readonly float[] PeakScale = { 0.78f, 0.92f, 0.7f, 0.85f };
    static readonly Vector3[] SpinUp =
    {
        new Vector3(0f, 220f, 45f),
        new Vector3(90f, -180f, 0f),
        new Vector3(-60f, 200f, 90f),
        new Vector3(45f, -240f, -30f)
    };
    static readonly Vector3[] SpinDown =
    {
        new Vector3(40f, 90f, -20f),
        new Vector3(-50f, -70f, 40f),
        new Vector3(30f, 110f, -60f),
        new Vector3(-20f, -100f, 50f)
    };

    float elapsed;
    bool isLoading;
    bool fillWasEnabled = true;

    // 持久池
    Transform stageRoot;
    Camera cubeCam;
    RenderTexture cubeRt;
    RawImage cubeLayer;
    Transform[] cubes;
    Material[] cubeMats;
    Sequence pulseSeq;
    Shader cubeShader;
    bool poolBuilt;

    void Awake()
    {
        loadDuration = 2f;

        if (redme != null)
        {
            redme.SetActive(true);
            redme.SetActive(false);
        }

        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        DontDestroyOnLoad(gameObject);
        EnsurePoolBuilt();
    }

    void OnDestroy()
    {
        KillPulse();
        ReleasePool();
        if (Instance == this)
            Instance = null;
    }

    public void StartLoading()
    {
        if (StatusContant.levelIndex == 1)
        {
            if (redme != null)
                redme.SetActive(true);
            return;
        }

        goon();
    }

    public void goon()
    {
        StartCoroutine(goonRoutine());
    }

    IEnumerator goonRoutine()
    {
        if (redme != null)
            redme.SetActive(false);

        yield return null;

        elapsed = 0f;
        isLoading = true;

        if (fillImage != null)
        {
            fillWasEnabled = fillImage.enabled;
            fillImage.fillAmount = 0f;
            fillImage.enabled = false;
        }

        ShowLoadingCubes();
        PlayCubePulse();

        LevelAtmosphereGate.ApplyForCurrentLevel();
        if (StatusContant.levelConfig != null)
            AtmosphereProxy.LoadLevelTracks(StatusContant.levelConfig.music);
    }

    public void OnLoadingComplete()
    {
    }

    void Update()
    {
        if (!isLoading) return;

        elapsed += Time.deltaTime;
        float t = Mathf.Clamp01(elapsed / loadDuration);

        if (t < 0.99f) return;
        if (!isLoading) return;

        isLoading = false;
        HideLoadingCubes();
        RestoreFillImage();
        // 立刻收起 ready 加载遮罩，避免倒计时/开局后还挡着
        if (UIManager.Instance != null)
            UIManager.Instance.Hide("ready");
        if (UIManager.Instance != null)
            UIManager.Instance.GoButtonClicked();
    }

    void RestoreFillImage()
    {
        if (fillImage == null) return;
        fillImage.fillAmount = 0f;
        fillImage.enabled = fillWasEnabled;
    }

    Canvas overlayCanvas;

    void EnsureOverlayCanvas()
    {
        if (overlayCanvas != null) return;

        var go = new GameObject("LoadingCubeOverlayCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        go.transform.SetParent(transform, false);
        overlayCanvas = go.GetComponent<Canvas>();
        overlayCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
        overlayCanvas.sortingOrder = 4500; // 低于倒计时 5000，高于普通 UI
        var scaler = go.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        go.SetActive(false);
    }

    void EnsurePoolBuilt()
    {
        if (poolBuilt) return;

        cubeShader = Shader.Find("Universal Render Pipeline/Lit")
            ?? Shader.Find("Universal Render Pipeline/Unlit")
            ?? Shader.Find("Standard");

        var stageGo = new GameObject("LoadingCubeStage");
        stageGo.transform.SetParent(transform, false);
        stageRoot = stageGo.transform;
        stageRoot.position = new Vector3(0f, 8000f, 0f);

        var camGo = new GameObject("LoadingCubeCam");
        camGo.transform.SetParent(stageRoot, false);
        camGo.transform.localPosition = new Vector3(0f, 0.15f, -5.2f);
        camGo.transform.localRotation = Quaternion.Euler(4f, 0f, 0f);
        cubeCam = camGo.AddComponent<Camera>();
        cubeCam.clearFlags = CameraClearFlags.SolidColor;
        cubeCam.backgroundColor = new Color(0f, 0f, 0f, 0f);
        cubeCam.orthographic = false;
        cubeCam.fieldOfView = 36f;
        cubeCam.nearClipPlane = 0.1f;
        cubeCam.farClipPlane = 30f;
        cubeCam.cullingMask = 1 << LoadingLayer;
        cubeCam.depth = 80f;
        cubeCam.allowHDR = false;
        cubeCam.allowMSAA = true;
        cubeCam.enabled = false;

        var keyGo = new GameObject("LoadingCubeKey");
        keyGo.transform.SetParent(stageRoot, false);
        keyGo.transform.localRotation = Quaternion.Euler(40f, -35f, 0f);
        var key = keyGo.AddComponent<Light>();
        key.type = LightType.Directional;
        key.intensity = 1.35f;
        key.color = new Color(1f, 0.98f, 0.94f);
        key.cullingMask = 1 << LoadingLayer;

        var fillGo = new GameObject("LoadingCubeFill");
        fillGo.transform.SetParent(stageRoot, false);
        fillGo.transform.localRotation = Quaternion.Euler(15f, 140f, 0f);
        var fill = fillGo.AddComponent<Light>();
        fill.type = LightType.Directional;
        fill.intensity = 0.45f;
        fill.color = new Color(0.55f, 0.75f, 1f);
        fill.cullingMask = 1 << LoadingLayer;

        EnsureRenderTexture();

        cubes = new Transform[CubeCount];
        cubeMats = new Material[CubeCount];
        float startX = -1.5f * Gap;
        for (int i = 0; i < CubeCount; i++)
        {
            var cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
            cube.name = "LoadCube_" + i;
            cube.transform.SetParent(stageRoot, false);
            cube.transform.localPosition = new Vector3(startX + i * Gap, HeightY[i], DepthZ[i]);
            cube.transform.localRotation = Quaternion.Euler(-12f + i * 7f, 28f - i * 18f, -8f + i * 5f);
            cube.transform.localScale = Vector3.zero;
            SetLayerRecursive(cube, LoadingLayer);
            cube.SetActive(false);

            var col = cube.GetComponent<Collider>();
            if (col != null)
                Object.Destroy(col);

            var rend = cube.GetComponent<Renderer>();
            if (rend != null && cubeShader != null)
            {
                var mat = new Material(cubeShader);
                ApplyCubeMaterial(mat, CubePalette[i % CubePalette.Length], 0.55f + i * 0.18f);
                rend.sharedMaterial = mat;
                rend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                rend.receiveShadows = false;
                cubeMats[i] = mat;
            }

            cubes[i] = cube.transform;
        }

        stageRoot.gameObject.SetActive(false);
        poolBuilt = true;
    }

    void EnsureRenderTexture()
    {
        int w = Mathf.Max(512, Screen.width / 2);
        int h = Mathf.Max(256, Screen.height / 3);
        if (cubeRt != null && cubeRt.width == w && cubeRt.height == h)
        {
            if (cubeCam != null)
                cubeCam.targetTexture = cubeRt;
            return;
        }

        if (cubeRt != null)
        {
            if (cubeCam != null)
                cubeCam.targetTexture = null;
            cubeRt.Release();
            Destroy(cubeRt);
            cubeRt = null;
        }

        cubeRt = new RenderTexture(w, h, 16, RenderTextureFormat.ARGB32)
        {
            name = "LoadingCubeRT",
            antiAliasing = 2
        };
        cubeRt.Create();
        if (cubeCam != null)
            cubeCam.targetTexture = cubeRt;
    }

    void CleanupOrphanLayers()
    {
        // 旧版曾把方块层挂在 ready 下，进关后可能残留一块黑遮罩
        if (UIManager.Instance == null) return;
        GameObject ready = UIManager.Instance.GetPanel("ready");
        if (ready == null) return;
        Transform orphan = ready.transform.Find("LoadingCubeLayer");
        if (orphan != null)
            Destroy(orphan.gameObject);
    }

    void EnsureCubeLayer()
    {
        EnsureOverlayCanvas();

        if (cubeLayer != null)
        {
            cubeLayer.texture = cubeRt;
            cubeLayer.enabled = true;
            cubeLayer.gameObject.SetActive(true);
            overlayCanvas.gameObject.SetActive(true);
            return;
        }

        var layerGo = new GameObject("LoadingCubeLayer", typeof(RectTransform), typeof(CanvasRenderer), typeof(RawImage));
        layerGo.transform.SetParent(overlayCanvas.transform, false);
        cubeLayer = layerGo.GetComponent<RawImage>();
        cubeLayer.raycastTarget = false;
        cubeLayer.color = Color.white;
        cubeLayer.texture = cubeRt;
        var layerRt = layerGo.GetComponent<RectTransform>();
        layerRt.anchorMin = new Vector2(0.5f, 0.5f);
        layerRt.anchorMax = new Vector2(0.5f, 0.5f);
        layerRt.pivot = new Vector2(0.5f, 0.5f);
        layerRt.sizeDelta = new Vector2(720f, 320f);
        layerRt.anchoredPosition = Vector2.zero;
        overlayCanvas.gameObject.SetActive(true);
    }

    void ShowLoadingCubes()
    {
        EnsurePoolBuilt();
        CleanupOrphanLayers();
        EnsureRenderTexture();
        EnsureCubeLayer();

        stageRoot.gameObject.SetActive(true);
        if (cubeCam != null)
        {
            cubeCam.targetTexture = cubeRt;
            cubeCam.enabled = true;
        }

        float startX = -1.5f * Gap;
        for (int i = 0; i < cubes.Length; i++)
        {
            Transform t = cubes[i];
            if (t == null) continue;
            t.gameObject.SetActive(true);
            t.localPosition = new Vector3(startX + i * Gap, HeightY[i], DepthZ[i]);
            t.localRotation = Quaternion.Euler(-12f + i * 7f, 28f - i * 18f, -8f + i * 5f);
            t.localScale = Vector3.zero;
        }
    }

    void HideLoadingCubes()
    {
        KillPulse();

        if (cubes != null)
        {
            for (int i = 0; i < cubes.Length; i++)
            {
                if (cubes[i] == null) continue;
                cubes[i].localScale = Vector3.zero;
                cubes[i].gameObject.SetActive(false);
            }
        }

        if (cubeCam != null)
        {
            cubeCam.enabled = false;
            cubeCam.targetTexture = null;
        }

        if (stageRoot != null)
            stageRoot.gameObject.SetActive(false);

        if (cubeLayer != null)
        {
            cubeLayer.texture = null;
            cubeLayer.enabled = false;
            cubeLayer.gameObject.SetActive(false);
        }

        if (overlayCanvas != null)
            overlayCanvas.gameObject.SetActive(false);
    }

    void PlayCubePulse()
    {
        if (cubes == null || cubes.Length == 0) return;

        KillPulse();
        pulseSeq = DOTween.Sequence().SetUpdate(true);
        for (int i = 0; i < cubes.Length; i++)
        {
            Transform t = cubes[i];
            if (t == null) continue;
            t.localScale = Vector3.zero;
            float at = i * Stagger;
            float peak = PeakScale[i % PeakScale.Length];

            pulseSeq.Insert(at, t.DOScale(Vector3.one * peak, PulseUp).SetEase(Ease.OutBack));
            pulseSeq.Insert(at, t.DOLocalRotate(SpinUp[i], PulseUp, RotateMode.LocalAxisAdd).SetEase(Ease.OutCubic));
            pulseSeq.Insert(at + PulseUp, t.DOScale(Vector3.zero, PulseDown).SetEase(Ease.InCubic));
            pulseSeq.Insert(at + PulseUp, t.DOLocalRotate(SpinDown[i], PulseDown, RotateMode.LocalAxisAdd).SetEase(Ease.InCubic));
        }
    }

    void KillPulse()
    {
        if (pulseSeq != null && pulseSeq.IsActive())
            pulseSeq.Kill();
        pulseSeq = null;
    }

    void ReleasePool()
    {
        KillPulse();

        if (cubeCam != null)
            cubeCam.targetTexture = null;

        if (cubeRt != null)
        {
            cubeRt.Release();
            Destroy(cubeRt);
            cubeRt = null;
        }

        if (cubeMats != null)
        {
            for (int i = 0; i < cubeMats.Length; i++)
            {
                if (cubeMats[i] != null)
                    Destroy(cubeMats[i]);
            }
            cubeMats = null;
        }

        if (cubeLayer != null)
        {
            Destroy(cubeLayer.gameObject);
            cubeLayer = null;
        }

        if (overlayCanvas != null)
        {
            Destroy(overlayCanvas.gameObject);
            overlayCanvas = null;
        }

        // stageRoot 是本物体子节点，随本物体销毁即可
        stageRoot = null;
        cubeCam = null;
        cubes = null;
        poolBuilt = false;
    }

    static void ApplyCubeMaterial(Material mat, Color face, float emission)
    {
        if (mat.HasProperty("_BaseColor"))
            mat.SetColor("_BaseColor", face);
        if (mat.HasProperty("_Color"))
            mat.SetColor("_Color", face);
        if (mat.HasProperty("_Metallic"))
            mat.SetFloat("_Metallic", 0.15f);
        if (mat.HasProperty("_Smoothness"))
            mat.SetFloat("_Smoothness", 0.72f);
        if (mat.HasProperty("_EmissionColor"))
        {
            mat.EnableKeyword("_EMISSION");
            mat.SetColor("_EmissionColor", face * emission);
        }
    }

    static void SetLayerRecursive(GameObject go, int layer)
    {
        go.layer = layer;
        for (int i = 0; i < go.transform.childCount; i++)
            SetLayerRecursive(go.transform.GetChild(i).gameObject, layer);
    }
}
