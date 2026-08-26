using TMPro;
using UnityEngine;

/// <summary>
/// 打包后不要靠 Shader.Find。先从 Resources 材质拿已经打进包的 URP shader。
/// </summary>
public static class PlayerShaderUtil
{
    static Shader urpLit;
    static bool litTried;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterAssembliesLoaded)]
    static void Warmup()
    {
        QualitySettings.masterTextureLimit = 0;
        CapMsaaForHighRes();
        GetUrpLit();
    }

    /// <summary>4K + 8x MSAA 会 E_OUTOFMEMORY；高分辨率把抗锯齿压到 2x。</summary>
    static void CapMsaaForHighRes()
    {
        int pixels = Mathf.Max(8, Screen.width) * Mathf.Max(8, Screen.height);
        int maxAa = pixels >= 3840 * 2000 ? 2 : QualitySettings.antiAliasing;
        if (QualitySettings.antiAliasing > maxAa)
            QualitySettings.antiAliasing = maxAa;
    }

    public static Shader GetUrpLit()
    {
        if (litTried) return urpLit;
        litTried = true;

        var src = Resources.Load<Material>("Chapter2/Chapter2Block");
        if (src == null) src = Resources.Load<Material>("BlockCycle/BlockCycleMetal1");
        if (src != null && src.shader != null)
            urpLit = src.shader;

        if (urpLit == null)
            urpLit = Shader.Find("Universal Render Pipeline/Lit");
        if (urpLit == null)
            urpLit = Shader.Find("Universal Render Pipeline/Simple Lit");
        if (urpLit == null)
            urpLit = Shader.Find("Sprites/Default");

        if (urpLit == null)
            Debug.LogError("[PlayerShaderUtil] 找不到 URP Lit，运行时造的材质会粉/看不见");
        else
            Debug.Log("[PlayerShaderUtil] URP shader = " + urpLit.name);
        return urpLit;
    }

    public static Material NewColorMat(Color color, string name)
    {
        var sh = GetUrpLit();
        if (sh == null) return null;
        var mat = new Material(sh) { name = name };
        if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
        if (mat.HasProperty("_Color")) mat.SetColor("_Color", color);
        if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", Texture2D.whiteTexture);
        return mat;
    }

    public static Material NewTextureMat(Texture tex, string name)
    {
        var sh = GetUrpLit();
        if (sh == null) return null;
        var mat = new Material(sh) { name = name };
        if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", Color.white);
        if (mat.HasProperty("_Color")) mat.SetColor("_Color", Color.white);
        if (mat.HasProperty("_BaseMap") && tex != null) mat.SetTexture("_BaseMap", tex);
        if (mat.HasProperty("_MainTex") && tex != null) mat.SetTexture("_MainTex", tex);
        return mat;
    }
}
