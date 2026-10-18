using TMPro;
using UnityEngine;

/// <summary>
/// 打包后不要靠 Shader.Find。先从 Resources 材质拿已经打进包的 URP shader。
/// </summary>
public static class PlayerShaderUtil
{
    static Shader urpLit;
    static bool litTried;
    static Shader stampAlpha;
    static Shader hdrAdditive;
    static Shader tmpSdf;
    static Shader unlitNoFog;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterAssembliesLoaded)]
    static void Warmup()
    {
        QualitySettings.masterTextureLimit = 0;
        CapMsaaForHighRes();
        GetUrpLit();
        GetStampAlpha();
        GetHdrAdditive();
        GetTmpSdf();
        GetUnlitNoFog();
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

    /// <summary>技能/金币面贴透明通道。打包后 Shader.Find 会丢，必须从 Resources 材质带进包。</summary>
    public static Shader GetStampAlpha()
    {
        if (stampAlpha != null) return stampAlpha;

        var src = Resources.Load<Material>("Shaders/UnlitStampAlpha");
        if (src != null && src.shader != null)
            stampAlpha = src.shader;
        if (stampAlpha == null)
            stampAlpha = Shader.Find("Custom/UnlitStampAlpha");
        if (stampAlpha == null)
            stampAlpha = Shader.Find("Sprites/Default");

        if (stampAlpha == null)
            Debug.LogError("[PlayerShaderUtil] 找不到 UnlitStampAlpha，技能/金币面贴会丢透明辉光");
        return stampAlpha;
    }

    /// <summary>金币/房子/技能外圈 HDR 辉光。打包后同样不能靠 Shader.Find。</summary>
    public static Shader GetHdrAdditive()
    {
        if (hdrAdditive != null) return hdrAdditive;

        var src = Resources.Load<Material>("Shaders/HdrAdditiveUnlit");
        if (src != null && src.shader != null)
            hdrAdditive = src.shader;
        if (hdrAdditive == null)
            hdrAdditive = Shader.Find("BoomCube/HdrAdditiveUnlit");

        if (hdrAdditive == null)
            Debug.LogError("[PlayerShaderUtil] 找不到 HdrAdditiveUnlit，辉光圆圈在包体里会消失");
        return hdrAdditive;
    }

    /// <summary>不透明 Unlit。打包后不能靠 Shader.Find，从 Resources 材质带进包。</summary>
    public static Shader GetUnlitNoFog()
    {
        if (unlitNoFog != null) return unlitNoFog;
        var src = Resources.Load<Material>("Shaders/UnlitTextureNoFog");
        if (src != null && src.shader != null)
            unlitNoFog = src.shader;
        if (unlitNoFog == null)
            unlitNoFog = Shader.Find("Custom/UnlitTextureNoFog");
        if (unlitNoFog == null)
            unlitNoFog = GetStampAlpha();
        if (unlitNoFog == null)
            Debug.LogError("[PlayerShaderUtil] 找不到 UnlitTextureNoFog");
        return unlitNoFog;
    }

    /// <summary>TMP Distance Field（含 GLOW_ON 变体）。飞分数字打包后缺这个会糊成方块。</summary>
    public static Shader GetTmpSdf()
    {
        if (tmpSdf != null) return tmpSdf;

        var src = Resources.Load<Material>("Shaders/TmpSdfGlow");
        if (src != null && src.shader != null)
            tmpSdf = src.shader;
        if (tmpSdf == null)
            tmpSdf = Shader.Find("TextMeshPro/Distance Field");

        if (tmpSdf == null)
            Debug.LogError("[PlayerShaderUtil] 找不到 TMP Distance Field，飞分数字会显示不对");
        return tmpSdf;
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

    /// <summary>不受光照的纯色 Unlit。打包后从 Resources 材质带 shader，并铺白贴图避免采样成黑。</summary>
    public static Material NewUnlitColorMat(Color color, string name)
    {
        Material mat = null;
        var src = Resources.Load<Material>("Shaders/UnlitTextureNoFog");
        if (src != null)
            mat = new Material(src);
        if (mat == null)
        {
            var sh = GetUnlitNoFog();
            if (sh != null)
                mat = new Material(sh);
        }
        if (mat == null)
            return NewColorMat(color, name);
        mat.name = name;
        if (mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex", Texture2D.whiteTexture);
        if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", Texture2D.whiteTexture);
        if (mat.HasProperty("_Color")) mat.SetColor("_Color", color);
        if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
        if (mat.HasProperty("_Cull")) mat.SetFloat("_Cull", 0f);
        mat.renderQueue = 2100;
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
