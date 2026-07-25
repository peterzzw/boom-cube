// SPDX-License-Identifier: MIT
// Copyright (c) 2026 boom-cube contributors
using DG.Tweening;
using UnityEngine;

/// <summary>
/// 在主相机子物体 Quad 上播放消行动画（材质闪 + 前景网格环/条）。
/// 不用 WorldSpace UI（会背对相机，完全看不见）。
/// </summary>
public class AkkcClearFx2D : MonoBehaviour
{
    const string LayerName = "ClearFx2D";
    const string TweenId = "AkkcClearFx2D";
    const string ColorProp = "_BaseColor";
    const string ColorPropAlt = "_Color";
    const string EmissionProp = "_EmissionColor";

    static AkkcClearFx2D instance;

    Transform quadRoot;
    Material quadMat;
    Color baseColor;
    Color baseEmission;
    bool hasEmission;
    bool hasBaseColor;
    bool hasAltColor;

    Transform layerRoot;
    MeshRenderer flash;
    MeshRenderer ring;
    MeshRenderer ring2;
    MeshRenderer barL;
    MeshRenderer barR;
    Material flashMat;
    Material ringMat;
    Material ring2Mat;
    Material barLMat;
    Material barRMat;

    bool built;
    float rebuildRetryAt;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Bootstrap()
    {
        // 已停用：消行 UI/网格闪屏改由 ClearFogScatterVideo 等接管
    }

    public static void React(int lineCount, int comboStep) { }

    public static void ComboEnd(int totalCombo) { }

    void TryBuild()
    {
        if (built && layerRoot != null && quadRoot != null) return;

        quadRoot = FindCameraQuad();
        if (quadRoot == null) return;

        var mr = quadRoot.GetComponent<MeshRenderer>();
        if (mr != null)
        {
            // 实例材质，避免改到共享资源
            quadMat = mr.material;
            hasBaseColor = quadMat.HasProperty(ColorProp);
            hasAltColor = quadMat.HasProperty(ColorPropAlt);
            baseColor = ReadColor(quadMat);
            hasEmission = quadMat.HasProperty(EmissionProp);
            if (hasEmission)
            {
                quadMat.EnableKeyword("_EMISSION");
                baseEmission = quadMat.GetColor(EmissionProp);
            }
        }

        Transform existing = quadRoot.Find(LayerName);
        if (existing != null)
            Object.Destroy(existing.gameObject);

        var layerGo = new GameObject(LayerName);
        layerGo.transform.SetParent(quadRoot, false);
        // 略靠相机一侧，避免与底板 z-fight；朝向与 Quad 一致（-Z 朝向相机）
        layerGo.transform.localPosition = new Vector3(0f, 0f, -0.02f);
        layerGo.transform.localRotation = Quaternion.identity;
        layerGo.transform.localScale = Vector3.one;
        layerRoot = layerGo.transform;

        flash = MakeFxQuad(layerRoot, "Flash", new Vector3(0f, 0f, 0f), new Vector3(1.02f, 1.02f, 1f), out flashMat);
        ring = MakeFxQuad(layerRoot, "Ring", new Vector3(0f, 0f, -0.01f), new Vector3(0.45f, 0.45f, 1f), out ringMat);
        ring2 = MakeFxQuad(layerRoot, "Ring2", new Vector3(0f, 0f, -0.015f), new Vector3(0.32f, 0.32f, 1f), out ring2Mat);
        barL = MakeFxQuad(layerRoot, "BarL", new Vector3(-0.42f, 0f, -0.01f), new Vector3(0.08f, 0.85f, 1f), out barLMat);
        barR = MakeFxQuad(layerRoot, "BarR", new Vector3(0.42f, 0f, -0.01f), new Vector3(0.08f, 0.85f, 1f), out barRMat);

        HideAllFx();
        built = true;
        Debug.Log($"[AkkcClearFx2D] ready on Camera/{quadRoot.name} mat={(quadMat != null ? quadMat.shader.name : "null")}");
    }

    static Transform FindCameraQuad()
    {
        Camera cam = Camera.main;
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
        if (cam == null) return null;

        // 优先：带 FitQuadToCamera 的子物体
        var fitters = cam.GetComponentsInChildren<FitQuadToCamera>(true);
        if (fitters != null && fitters.Length > 0 && fitters[0] != null)
            return fitters[0].transform;

        Transform direct = cam.transform.Find("Quad");
        if (direct != null) return direct;

        for (int i = 0; i < cam.transform.childCount; i++)
        {
            Transform c = cam.transform.GetChild(i);
            if (c != null && c.name == "Quad")
                return c;
        }
        return null;
    }

    static MeshRenderer MakeFxQuad(Transform parent, string name, Vector3 localPos, Vector3 localScale, out Material mat)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Quad);
        go.name = name;
        Object.Destroy(go.GetComponent<Collider>());
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        go.transform.localRotation = Quaternion.identity;
        go.transform.localScale = localScale;

        var mr = go.GetComponent<MeshRenderer>();
        mat = CreateUnlitTransparent();
        mr.sharedMaterial = mat;
        mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        mr.receiveShadows = false;
        return mr;
    }

    static Material CreateUnlitTransparent()
    {
        // Sprites/Default 自带 alpha，最稳；避免 URP Unlit 透明配置不完整导致完全不画
        Shader sh = Shader.Find("Sprites/Default");
        if (sh == null) sh = Shader.Find("Unlit/Transparent");
        if (sh == null) sh = Shader.Find("Universal Render Pipeline/Unlit");
        var mat = new Material(sh);
        mat.name = "CameraQuadClearFx";
        mat.renderQueue = 3100;
        if (mat.HasProperty("_Surface"))
        {
            mat.SetFloat("_Surface", 1f);
            mat.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            mat.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            mat.SetFloat("_ZWrite", 0f);
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        }
        SetMatColor(mat, new Color(1f, 1f, 1f, 0f));
        return mat;
    }

    void PlayReact(int lineCount, int comboStep)
    {
        lineCount = Mathf.Max(1, lineCount);
        comboStep = Mathf.Max(1, comboStep);
        bool multi = lineCount >= 2;
        bool chain = comboStep >= 2;

        DOTween.Kill(TweenId);
        HideAllFx();
        RestoreQuadMat();

        Color acid = GameUtils.UnifiedBlockColor;
        Color cyan = new Color(0f, 0.94f, 1f, 1f);

        if (!multi && !chain)
            AnimSingle(acid);
        else if (multi && !chain)
            AnimMulti(acid, cyan, lineCount);
        else
            AnimChain(acid, cyan, comboStep, multi);
    }

    void PlayComboEnd(int totalCombo)
    {
        if (totalCombo < 2) return;
        DOTween.Kill(TweenId);
        HideAllFx();
        RestoreQuadMat();

        Color acid = GameUtils.UnifiedBlockColor;
        Color cyan = new Color(0f, 0.94f, 1f, 1f);
        Sequence seq = DOTween.Sequence().SetId(TweenId).SetUpdate(true);

        PulseBaseQuad(seq, acid, 1.4f, 0.55f);
        PulseFx(seq, flash, flashMat, acid, 0.85f, 0.55f, 0.55f, 1.05f);
        PulseFx(seq, ring, ringMat, cyan, 0.95f, 0.55f, 0.3f, 1.15f);
        PulseFx(seq, ring2, ring2Mat, acid, 0.9f, 0.48f, 0.25f, 1.0f);
        PulseBars(seq, acid, cyan, 0.9f, 0.4f);
    }

    void AnimSingle(Color acid)
    {
        Sequence seq = DOTween.Sequence().SetId(TweenId).SetUpdate(true);
        PulseBaseQuad(seq, acid, 0.75f, 0.32f);
        PulseFx(seq, flash, flashMat, acid, 0.7f, 0.32f, 0.85f, 1.05f);
        PulseFx(seq, ring, ringMat, acid, 0.95f, 0.36f, 0.4f, 0.85f);
    }

    void AnimMulti(Color acid, Color cyan, int lineCount)
    {
        int n = Mathf.Clamp(lineCount, 2, 5);
        Sequence seq = DOTween.Sequence().SetId(TweenId).SetUpdate(true);
        PulseBaseQuad(seq, cyan, 1f + 0.08f * n, 0.42f);
        PulseFx(seq, flash, flashMat, cyan, 0.75f, 0.4f, 0.7f, 1.1f + 0.04f * n);
        PulseFx(seq, ring, ringMat, acid, 0.95f, 0.45f, 0.35f, 1.05f + 0.05f * n);
        PulseFx(seq, ring2, ring2Mat, cyan, 0.9f, 0.4f, 0.28f, 0.95f + 0.04f * n);
        PulseBars(seq, acid, cyan, 0.9f, 0.34f);
    }

    void AnimChain(Color acid, Color cyan, int comboStep, bool alsoMulti)
    {
        float t = Mathf.Clamp01((comboStep - 1) / 5f);
        Color c = Color.Lerp(acid, cyan, 0.35f + 0.4f * t);
        Sequence seq = DOTween.Sequence().SetId(TweenId).SetUpdate(true);

        PulseBaseQuad(seq, c, 0.9f + 0.5f * t, 0.32f + 0.08f * t);
        PulseFx(seq, flash, flashMat, c, 0.55f + 0.35f * t, 0.32f + 0.08f * t, 0.75f, 1.05f + 0.15f * t);
        PulseFx(seq, ring, ringMat, c, 0.95f, 0.36f, 0.4f, 0.9f + 0.25f * t);
        if (ring != null)
            seq.Join(ring.transform.DOLocalRotate(new Vector3(0f, 0f, 90f + 40f * comboStep), 0.36f, RotateMode.FastBeyond360));

        if (alsoMulti || comboStep >= 3)
        {
            PulseFx(seq, ring2, ring2Mat, cyan, 0.85f, 0.34f, 0.3f, 0.95f + 0.2f * t);
            PulseBars(seq, acid, cyan, 0.8f + 0.15f * t, 0.28f);
        }
    }

    void PulseBaseQuad(Sequence seq, Color accent, float strength, float duration)
    {
        if (quadMat == null) return;

        Color peak = Color.Lerp(baseColor, accent, Mathf.Clamp01(0.55f + 0.35f * strength));
        peak.a = baseColor.a;
        WriteColor(quadMat, peak);

        if (hasEmission)
        {
            Color ePeak = accent * (1.5f * Mathf.Max(0.6f, strength));
            ePeak.a = 1f;
            quadMat.SetColor(EmissionProp, ePeak);
            seq.Join(DOTween.To(
                () => quadMat.GetColor(EmissionProp),
                x => { if (quadMat != null) quadMat.SetColor(EmissionProp, x); },
                baseEmission,
                duration).SetEase(Ease.OutQuad));
        }

        seq.Join(DOTween.To(
            () => ReadColor(quadMat),
            x => WriteColor(quadMat, x),
            baseColor,
            duration).SetEase(Ease.OutQuad));
    }

    void PulseFx(Sequence seq, MeshRenderer mr, Material mat, Color color, float alpha, float duration, float fromScale, float toScale)
    {
        if (mr == null || mat == null) return;
        Transform t = mr.transform;
        t.localScale = new Vector3(fromScale, fromScale, 1f);
        Color start = color;
        start.a = alpha;
        SetMatColor(mat, start);
        mr.enabled = true;

        Color end = color;
        end.a = 0f;
        seq.Join(DOTween.To(() => GetMatColor(mat), x => SetMatColor(mat, x), end, duration).SetEase(Ease.OutQuad));
        seq.Join(t.DOScale(new Vector3(toScale, toScale, 1f), duration).SetEase(Ease.OutCubic));
    }

    void PulseBars(Sequence seq, Color left, Color right, float alpha, float duration)
    {
        if (barL != null && barLMat != null)
        {
            barL.transform.localScale = new Vector3(0.08f, 0.25f, 1f);
            Color c = left; c.a = alpha;
            SetMatColor(barLMat, c);
            barL.enabled = true;
            Color end = left; end.a = 0f;
            seq.Join(barL.transform.DOScale(new Vector3(0.1f, 1.05f, 1f), duration).SetEase(Ease.OutBack));
            seq.Join(DOTween.To(() => GetMatColor(barLMat), x => SetMatColor(barLMat, x), end, duration + 0.08f));
        }
        if (barR != null && barRMat != null)
        {
            barR.transform.localScale = new Vector3(0.08f, 0.25f, 1f);
            Color c = right; c.a = alpha;
            SetMatColor(barRMat, c);
            barR.enabled = true;
            Color end = right; end.a = 0f;
            seq.Join(barR.transform.DOScale(new Vector3(0.1f, 1.05f, 1f), duration).SetEase(Ease.OutBack));
            seq.Join(DOTween.To(() => GetMatColor(barRMat), x => SetMatColor(barRMat, x), end, duration + 0.08f));
        }
    }

    void HideAllFx()
    {
        SetFxHidden(flash, flashMat);
        SetFxHidden(ring, ringMat);
        SetFxHidden(ring2, ring2Mat);
        SetFxHidden(barL, barLMat);
        SetFxHidden(barR, barRMat);
        if (ring != null)
            ring.transform.localRotation = Quaternion.identity;
    }

    static void SetFxHidden(MeshRenderer mr, Material mat)
    {
        if (mat != null) SetMatColor(mat, new Color(1f, 1f, 1f, 0f));
        if (mr != null) mr.enabled = false;
    }

    void RestoreQuadMat()
    {
        if (quadMat == null) return;
        WriteColor(quadMat, baseColor);
        if (hasEmission) quadMat.SetColor(EmissionProp, baseEmission);
    }

    Color ReadColor(Material mat)
    {
        if (mat == null) return Color.white;
        if (hasBaseColor) return mat.GetColor(ColorProp);
        if (hasAltColor) return mat.GetColor(ColorPropAlt);
        return Color.white;
    }

    void WriteColor(Material mat, Color c)
    {
        if (mat == null) return;
        if (hasBaseColor) mat.SetColor(ColorProp, c);
        if (hasAltColor) mat.SetColor(ColorPropAlt, c);
    }

    static Color GetMatColor(Material mat)
    {
        if (mat == null) return Color.clear;
        if (mat.HasProperty(ColorProp)) return mat.GetColor(ColorProp);
        if (mat.HasProperty(ColorPropAlt)) return mat.GetColor(ColorPropAlt);
        return Color.clear;
    }

    static void SetMatColor(Material mat, Color c)
    {
        if (mat == null) return;
        if (mat.HasProperty(ColorProp)) mat.SetColor(ColorProp, c);
        if (mat.HasProperty(ColorPropAlt)) mat.SetColor(ColorPropAlt, c);
    }
}
