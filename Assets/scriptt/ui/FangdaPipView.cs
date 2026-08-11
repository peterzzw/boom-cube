// SPDX-License-Identifier: MIT
// Copyright (c) 2026 boom-cube contributors
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 把主相机下的 fangda 相机画面，渲到屏幕右上角 500×500 的 UI（RenderTexture + RawImage）。
/// 不改场景：运行时找节点、建 Canvas。
/// </summary>
public class FangdaPipView : MonoBehaviour
{
    public static FangdaPipView Instance { get; private set; }

    public const string CameraNodeName = "fangda";
    const int RtSize = 500;
    const float UiSize = 500f;
    const float Margin = 24f;
    const int CanvasSortOrder = 31000;

    Camera fangdaCam;
    RenderTexture rt;
    Canvas ownCanvas;
    RawImage rawImage;
    bool built;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Bootstrap()
    {
        Ensure();
    }

    public static FangdaPipView Ensure()
    {
        if (Instance != null) return Instance;
        var go = new GameObject("FangdaPipView");
        Object.DontDestroyOnLoad(go);
        Instance = go.AddComponent<FangdaPipView>();
        return Instance;
    }

    void Update()
    {
        if (fangdaCam == null)
            TryBindCamera();

        if (fangdaCam == null)
        {
            SetUiVisible(false);
            return;
        }

        EnsureBuilt();
        BindRenderTarget();
        SetUiVisible(fangdaCam.isActiveAndEnabled);
    }

    void OnDestroy()
    {
        ReleaseRt();
        if (Instance == this)
            Instance = null;
    }

    void TryBindCamera()
    {
        // 优先：主相机子节点
        Camera main = Camera.main;
        if (main != null)
        {
            Transform t = FindNamedChild(main.transform, CameraNodeName);
            if (t != null)
                fangdaCam = t.GetComponent<Camera>();
        }

        if (fangdaCam == null)
        {
            GameObject cMain = GameObject.FindWithTag("cMain");
            if (cMain != null)
            {
                Transform t = FindNamedChild(cMain.transform, CameraNodeName);
                if (t != null)
                    fangdaCam = t.GetComponent<Camera>();
            }
        }

        if (fangdaCam == null)
        {
            var cams = Object.FindObjectsOfType<Camera>(true);
            for (int i = 0; i < cams.Length; i++)
            {
                if (cams[i] != null
                    && string.Equals(cams[i].name, CameraNodeName, System.StringComparison.OrdinalIgnoreCase))
                {
                    fangdaCam = cams[i];
                    break;
                }
            }
        }

        if (fangdaCam == null)
            return;

        // 避免双 AudioListener
        var listener = fangdaCam.GetComponent<AudioListener>();
        if (listener != null)
            listener.enabled = false;

        // 只渲到 RT，不画到主屏
        fangdaCam.targetTexture = null;
    }

    static Transform FindNamedChild(Transform root, string name)
    {
        if (root == null) return null;
        if (string.Equals(root.name, name, System.StringComparison.OrdinalIgnoreCase))
            return root;
        for (int i = 0; i < root.childCount; i++)
        {
            Transform hit = FindNamedChild(root.GetChild(i), name);
            if (hit != null) return hit;
        }
        return null;
    }

    void EnsureBuilt()
    {
        if (built && ownCanvas != null && rawImage != null)
            return;

        var canvasGo = new GameObject("FangdaPipCanvas", typeof(RectTransform));
        canvasGo.transform.SetParent(transform, false);
        ownCanvas = canvasGo.AddComponent<Canvas>();
        ownCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
        ownCanvas.sortingOrder = CanvasSortOrder;
        var scaler = canvasGo.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;
        canvasGo.AddComponent<GraphicRaycaster>().enabled = false;

        var go = new GameObject("FangdaView", typeof(RectTransform), typeof(CanvasRenderer), typeof(RawImage));
        go.transform.SetParent(canvasGo.transform, false);
        rawImage = go.GetComponent<RawImage>();
        rawImage.raycastTarget = false;
        rawImage.color = Color.white;

        var rtUi = rawImage.rectTransform;
        rtUi.anchorMin = new Vector2(1f, 1f);
        rtUi.anchorMax = new Vector2(1f, 1f);
        rtUi.pivot = new Vector2(1f, 1f);
        rtUi.sizeDelta = new Vector2(UiSize, UiSize);
        rtUi.anchoredPosition = new Vector2(-Margin, -Margin);
        rtUi.localScale = Vector3.one;

        built = true;
    }

    void BindRenderTarget()
    {
        if (fangdaCam == null) return;

        if (rt == null || !rt.IsCreated() || rt.width != RtSize || rt.height != RtSize)
        {
            ReleaseRt();
            rt = new RenderTexture(RtSize, RtSize, 16, RenderTextureFormat.ARGB32)
            {
                name = "FangdaPipRT",
                antiAliasing = 1,
                filterMode = FilterMode.Bilinear
            };
            rt.Create();
        }

        if (fangdaCam.targetTexture != rt)
            fangdaCam.targetTexture = rt;

        if (rawImage != null && rawImage.texture != rt)
            rawImage.texture = rt;
    }

    void SetUiVisible(bool on)
    {
        if (ownCanvas != null && ownCanvas.gameObject.activeSelf != on)
            ownCanvas.gameObject.SetActive(on);
    }

    void ReleaseRt()
    {
        if (fangdaCam != null)
            fangdaCam.targetTexture = null;
        if (rawImage != null)
            rawImage.texture = null;
        if (rt != null)
        {
            rt.Release();
            Destroy(rt);
            rt = null;
        }
    }
}
