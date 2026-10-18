using System.Collections.Generic;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// 方块四面表面贴花：随机数字，或不可消除禁止符贴图（同位置）。
/// </summary>
public static class BlockFaceDigit
{
    public const string RootName = "FaceDigit";
    /// <summary>数字只用 TMP 默认/西文字体，避免中文 SDF atlas 不可读导致刷屏 NRE。</summary>
    const string IconResourcePath = "Endless/IndestructibleFace";
    const float SurfaceEpsilon = 0.02f;
    const float SurfaceEpsilonOnGold = 0.07f;
    const float FaceSize = 0.55f;
    const float DigitFaceSize = 0.74f;
    const string GoldBadgeName = "GoldStackBadge";

    /// <summary>金币叠数字：深可可底 + 金边圈，数字用浅金，和金币贴图、白字得分区分开。</summary>
    static readonly Color GoldStackInk = new Color(1f, 0.93f, 0.55f, 1f);
    static readonly Color GoldStackOutline = new Color(0.12f, 0.04f, 0.01f, 1f);

    static readonly string[] FaceNames = { "Z+", "Z-", "X+", "X-", "Y+" };

    static TMP_FontAsset cachedFont;
    static Texture2D cachedIcon;
    static Material cachedIconMat;
    static Mesh quadMesh;
    static Sprite goldStackBadge;

    public static void ApplyRandom(GameObject block)
    {
        if (block == null) return;
        ApplyDigit(block, UnityEngine.Random.Range(0, 10));
    }

    /// <summary>扣血障碍数字：偏亮青白 + 强 TMP 辉光。</summary>
    static readonly Color HpInk = new Color(0.85f, 1.45f, 2.1f, 1f);

    public static void ApplyHpDigit(GameObject block, int digit)
    {
        ApplyDigit(block, digit, HpInk, 1.45f);
    }

    public static void ApplyDigit(GameObject block, int digit)
    {
        ApplyDigit(block, digit, Color.white, 0f);
    }

    public static void ApplyDigit(GameObject block, int digit, Color ink)
    {
        ApplyDigit(block, digit, ink, 0f);
    }

    public const string Over10GlowId = "MergeOver10Digit";
    const float Over10PeakGlow = 2.2f;
    const float Over10RestGlow = 0.9f;

    /// <summary>合并大于 50：数字贴图拉到高亮辉光并保持，直到恢复。</summary>
    public static void SetOver10GlowPeak(IList<GameObject> blocks)
    {
        KillOver10Glow();
        WriteOver10Glow(blocks, Over10PeakGlow);
    }

    public static void RestoreOver10Glow(IList<GameObject> blocks)
    {
        KillOver10Glow();
        WriteOver10Glow(blocks, Over10RestGlow);
    }

    static void WriteOver10Glow(IList<GameObject> blocks, float glow)
    {
        if (blocks == null)
            return;
        for (int i = 0; i < blocks.Count; i++)
        {
            GameObject b = blocks[i];
            if (b == null)
                continue;
            Cube cube = b.GetComponent<Cube>();
            int digit = cube != null ? Mathf.Clamp(cube.faceDigit, 0, 99) : 0;
            WriteDigitGlow(b, digit, glow);
        }
    }

    public static void KillOver10Glow()
    {
        DOTween.Kill(Over10GlowId);
    }

    const string MergeLockFrameName = "MergeLockFrame";
    static readonly Color MergeLockGreen = new Color(0.18f, 0.95f, 0.38f, 1f);
    static Sprite mergeLockSprite;

    public static bool IsMergeLocked(GameObject block)
    {
        if (block == null)
            return false;
        Cube cube = block.GetComponent<Cube>();
        return cube != null && cube.mergeLocked;
    }

    public static void ApplyMergeLock(IList<GameObject> blocks)
    {
        if (blocks == null)
            return;
        for (int i = 0; i < blocks.Count; i++)
            ApplyMergeLock(blocks[i]);
    }

    public static void ApplyMergeLock(GameObject block)
    {
        if (block == null)
            return;
        Cube cube = block.GetComponent<Cube>();
        if (cube == null)
            return;
        cube.mergeLocked = true;
        ApplyMergeLockFrame(block);
    }

    static void ApplyMergeLockFrame(GameObject block)
    {
        if (block == null)
            return;
        Transform root = GameUtils.FindDirectChild(block.transform, RootName);
        if (root == null)
            return;
        Sprite sprite = GetMergeLockSprite();
        if (sprite == null)
            return;
        for (int i = 0; i < FaceNames.Length; i++)
        {
            Transform face = GameUtils.FindDirectChild(root, FaceNames[i]);
            if (face == null || !face.gameObject.activeSelf)
                continue;
            TextMeshPro tmp = face.GetComponent<TextMeshPro>();
            if (tmp == null)
                continue;
            tmp.ForceMeshUpdate();
            Bounds b = tmp.textBounds;
            float w = Mathf.Max(0.22f, b.size.x);
            float h = Mathf.Max(0.28f, b.size.y);
            float padX = Mathf.Max(0.16f, w * 0.28f);
            float padY = Mathf.Max(0.14f, h * 0.32f);
            Transform frame = face.Find(MergeLockFrameName);
            SpriteRenderer sr;
            if (frame == null)
            {
                var go = new GameObject(MergeLockFrameName);
                frame = go.transform;
                frame.SetParent(face, false);
                sr = go.AddComponent<SpriteRenderer>();
            }
            else
            {
                sr = frame.GetComponent<SpriteRenderer>();
                if (sr == null)
                    sr = frame.gameObject.AddComponent<SpriteRenderer>();
            }
            frame.gameObject.SetActive(true);
            frame.localRotation = Quaternion.identity;
            frame.localPosition = new Vector3(b.center.x, b.center.y, 0.012f);
            frame.localScale = new Vector3(w + padX * 2f, h + padY * 2f, 1f);
            sr.sprite = sprite;
            sr.color = MergeLockGreen;
            sr.drawMode = SpriteDrawMode.Simple;
            sr.sortingOrder = 128;
            sr.shadowCastingMode = ShadowCastingMode.Off;
            sr.receiveShadows = false;
            frame.SetAsFirstSibling();
        }
    }

    static Sprite GetMergeLockSprite()
    {
        if (mergeLockSprite != null)
            return mergeLockSprite;
        const int size = 128;
        const int border = 10;
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        tex.filterMode = FilterMode.Bilinear;
        tex.name = "MergeLockFrameTex";
        var px = new Color32[size * size];
        Color32 on = new Color32(255, 255, 255, 255);
        Color32 off = new Color32(0, 0, 0, 0);
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                bool edge = x < border || y < border || x >= size - border || y >= size - border;
                px[y * size + x] = edge ? on : off;
            }
        }
        tex.SetPixels32(px);
        tex.Apply(false, true);
        mergeLockSprite = Sprite.Create(tex, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), size);
        mergeLockSprite.name = "MergeLockFrame";
        return mergeLockSprite;
    }

    static void WriteDigitGlow(GameObject block, int digit, float glow)
    {
        if (block == null)
            return;
        Transform root = GameUtils.FindDirectChild(block.transform, RootName);
        if (root == null || !root.gameObject.activeInHierarchy)
            return;
        bool goldStack = HasGoldUnderlay(block);
        Color ink = goldStack ? GoldStackInk : Color.white;
        float useGlow = goldStack ? 0.18f + glow * 0.35f : glow;
        for (int i = 0; i < FaceNames.Length; i++)
        {
            Transform face = GameUtils.FindDirectChild(root, FaceNames[i]);
            if (face == null || !face.gameObject.activeSelf)
                continue;
            TextMeshPro tmp = face.GetComponent<TextMeshPro>();
            if (tmp == null)
                continue;
            Color inkLit = ink;
            if (!goldStack && useGlow > 0.01f)
            {
                float boost = 1f + 0.7f * Mathf.Clamp(useGlow, 0f, 2.4f);
                inkLit = new Color(
                    Mathf.Min(ink.r * boost, 2.4f),
                    Mathf.Min(ink.g * boost, 2.4f),
                    Mathf.Min(ink.b * boost, 2.4f),
                    1f);
            }
            tmp.color = inkLit;
            tmp.faceColor = inkLit;
            if (tmp.renderer == null)
                continue;
            Material mat = tmp.fontMaterial;
            if (mat == null)
                continue;
            if (mat.HasProperty(ShaderUtilities.ID_FaceColor))
                mat.SetColor(ShaderUtilities.ID_FaceColor, inkLit);
            ApplyDigitGlow(mat, goldStack ? 0.2f : useGlow, inkLit);
        }
    }

    public static void ApplyDigit(GameObject block, int digit, Color ink, float glow)
    {
        if (block == null) return;
        digit = Mathf.Clamp(digit, 0, 99);

        Cube cube = block.GetComponent<Cube>();
        if (cube != null)
            cube.faceDigit = digit;

        Transform root = EnsureRoot(block.transform);
        if (root == null) return;
        root.gameObject.SetActive(true);
        root.SetAsLastSibling();

        bool goldStack = HasGoldUnderlay(block);
        Color useInk = goldStack ? GoldStackInk : ink;
        float useGlow = goldStack ? 0.18f : glow;
        float eps = goldStack ? SurfaceEpsilonOnGold : SurfaceEpsilon;
        GetFaceLayout(block.transform, out Vector3 center, out Vector3 ext);
        PlaceDigitFace(root, "Z+", digit, useInk, useGlow, goldStack, center + new Vector3(0f, 0f, ext.z + eps), Quaternion.LookRotation(Vector3.back));
        PlaceDigitFace(root, "Z-", digit, useInk, useGlow, goldStack, center + new Vector3(0f, 0f, -ext.z - eps), Quaternion.LookRotation(Vector3.forward));
        PlaceDigitFace(root, "X+", digit, useInk, useGlow, goldStack, center + new Vector3(ext.x + eps, 0f, 0f), Quaternion.LookRotation(Vector3.left));
        PlaceDigitFace(root, "X-", digit, useInk, useGlow, goldStack, center + new Vector3(-ext.x - eps, 0f, 0f), Quaternion.LookRotation(Vector3.right));
        PlaceDigitFace(root, "Y+", digit, useInk, useGlow, goldStack, center + new Vector3(0f, ext.y + eps, 0f), Quaternion.LookRotation(Vector3.down));
        SetIconFacesActive(root, false);
        if (cube != null && cube.mergeLocked)
            ApplyMergeLockFrame(block);
    }

    /// <summary>金币贴完后把已有数字再盖回最上层（金币叠数字走圆牌样式）。</summary>
    public static void RestackAboveGold(GameObject block)
    {
        if (block == null) return;
        Cube cube = block.GetComponent<Cube>();
        if (cube == null || cube.faceDigit < 0) return;
        ApplyDigit(block, cube.faceDigit);
    }

    static bool HasGoldUnderlay(GameObject block)
    {
        if (block == null) return false;
        return GoldLaneRound.IsStamped(block);
    }

    /// <summary>四面贴禁止符贴图，位置与数字一致。</summary>
    public static void ApplyIndestructibleIcon(GameObject block)
    {
        if (block == null) return;

        Cube cube = block.GetComponent<Cube>();
        if (cube != null)
            cube.faceDigit = -2;

        Transform root = EnsureRoot(block.transform);
        if (root == null) return;
        root.gameObject.SetActive(true);

        GetFaceLayout(block.transform, out Vector3 center, out Vector3 ext);
        // Quad 默认朝 +Z；LookRotation(外法线) 让贴图朝外
        PlaceIconFace(root, "IconZ+", center + new Vector3(0f, 0f, ext.z + SurfaceEpsilon), Quaternion.LookRotation(Vector3.forward));
        PlaceIconFace(root, "IconZ-", center + new Vector3(0f, 0f, -ext.z - SurfaceEpsilon), Quaternion.LookRotation(Vector3.back));
        PlaceIconFace(root, "IconX+", center + new Vector3(ext.x + SurfaceEpsilon, 0f, 0f), Quaternion.LookRotation(Vector3.right));
        PlaceIconFace(root, "IconX-", center + new Vector3(-ext.x - SurfaceEpsilon, 0f, 0f), Quaternion.LookRotation(Vector3.left));
        PlaceIconFace(root, "IconY+", center + new Vector3(0f, ext.y + SurfaceEpsilon, 0f), Quaternion.LookRotation(Vector3.up));
        SetDigitFacesActive(root, false);
        SetIconFacesActive(root, true);
    }

    /// <summary>0° 平视：数字只留四个侧面，避免顶面小字；禁止符走面框贴图。</summary>
    public static void ShowForFlatView(GameObject block)
    {
        if (block == null) return;
        Cube cube = block.GetComponent<Cube>();
        Transform root = GameUtils.FindDirectChild(block.transform, RootName);
        if (cube == null || root == null || cube.faceDigit < 0)
            return;
        root.gameObject.SetActive(true);
        SetIconFacesActive(root, false);
        for (int i = 0; i < FaceNames.Length; i++)
        {
            Transform face = GameUtils.FindDirectChild(root, FaceNames[i]);
            if (face == null) continue;
            face.gameObject.SetActive(FaceNames[i] != "Y+");
        }
    }

    public static void Clear(GameObject block)
    {
        if (block == null) return;
        Cube cube = block.GetComponent<Cube>();
        if (cube != null)
            cube.faceDigit = -1;

        Transform root = GameUtils.FindDirectChild(block.transform, RootName);
        if (root != null)
        {
            SetDigitFacesActive(root, false);
            SetIconFacesActive(root, false);
            root.gameObject.SetActive(false);
        }
    }

    static void GetFaceLayout(Transform blockRoot, out Vector3 center, out Vector3 ext)
    {
        Bounds localBounds = GetVisualLocalBounds(blockRoot);
        ext = localBounds.extents;
        if (ext.x < 0.05f) ext.x = 0.5f;
        if (ext.y < 0.05f) ext.y = 0.5f;
        if (ext.z < 0.05f) ext.z = 0.5f;
        center = localBounds.center;
    }

    static Transform EnsureRoot(Transform blockRoot)
    {
        Transform root = GameUtils.FindDirectChild(blockRoot, RootName);
        if (root != null) return root;

        var go = new GameObject(RootName);
        go.transform.SetParent(blockRoot, false);
        go.transform.localPosition = Vector3.zero;
        go.transform.localRotation = Quaternion.identity;
        go.transform.localScale = Vector3.one;
        return go.transform;
    }

    static void SetDigitFacesActive(Transform root, bool on)
    {
        for (int i = 0; i < FaceNames.Length; i++)
        {
            Transform face = GameUtils.FindDirectChild(root, FaceNames[i]);
            if (face != null)
                face.gameObject.SetActive(on);
        }
    }

    static void SetIconFacesActive(Transform root, bool on)
    {
        string[] names = { "IconZ+", "IconZ-", "IconX+", "IconX-", "IconY+" };
        for (int i = 0; i < names.Length; i++)
        {
            Transform face = GameUtils.FindDirectChild(root, names[i]);
            if (face != null)
                face.gameObject.SetActive(on);
        }
    }

    static void PlaceDigitFace(
        Transform root,
        string faceName,
        int digit,
        Color ink,
        float glow,
        bool goldBadge,
        Vector3 localPos,
        Quaternion localRot)
    {
        if (root == null) return;

        Transform face = GameUtils.FindDirectChild(root, faceName);
        TextMeshPro tmp = null;

        if (face == null)
        {
            var go = new GameObject(faceName, typeof(RectTransform));
            go.transform.SetParent(root, false);
            tmp = go.AddComponent<TextMeshPro>();
            face = go.transform;
        }
        else
        {
            face.gameObject.SetActive(true);
            tmp = face.GetComponent<TextMeshPro>();
            if (tmp == null)
            {
                tmp = face.gameObject.AddComponent<TextMeshPro>();
                face = tmp != null ? tmp.transform : face;
            }
        }

        if (face == null || tmp == null) return;

        face.localPosition = localPos;
        face.localRotation = localRot;
        face.localScale = new Vector3(DigitFaceSize, DigitFaceSize, DigitFaceSize);

        TMP_FontAsset font = ResolveDigitFont();
        if (font != null)
        {
            try
            {
                tmp.font = font;
                if (font.material != null)
                    tmp.fontSharedMaterial = font.material;
            }
            catch
            {
                // 字体 atlas 异常时继续用 TMP 默认
            }
        }

        tmp.alignment = TextAlignmentOptions.Center;
        tmp.enableWordWrapping = false;
        tmp.richText = false;
        tmp.fontStyle = FontStyles.Bold;
        tmp.fontSize = goldBadge
            ? (digit >= 10 ? 5.8f : 8.6f)
            : (digit >= 10 ? 6.8f : 10.4f);
        tmp.overflowMode = TextOverflowModes.Overflow;
        tmp.enableAutoSizing = false;
        tmp.outlineWidth = goldBadge ? 0.22f : 0f;
        tmp.outlineColor = GoldStackOutline;
        tmp.text = digit.ToString();
        Color inkLit = ink;
        if (!goldBadge && glow > 0.01f)
        {
            float boost = 1f + 0.55f * Mathf.Clamp01(glow);
            inkLit = new Color(
                Mathf.Min(ink.r * boost, 1.8f),
                Mathf.Min(ink.g * boost, 1.8f),
                Mathf.Min(ink.b * boost, 1.8f),
                1f);
        }
        tmp.color = inkLit;
        tmp.faceColor = inkLit;
        if (tmp.renderer != null)
        {
            tmp.renderer.sortingOrder = 130;
            var mat = tmp.fontMaterial;
            if (mat != null)
            {
                if (mat.HasProperty(ShaderUtilities.ID_FaceColor))
                    mat.SetColor(ShaderUtilities.ID_FaceColor, inkLit);
                ApplyDigitGlow(mat, goldBadge ? 0f : glow, inkLit);
                ApplyDigitOutline(mat, goldBadge);
            }
        }

        PlaceGoldStackBadge(face, goldBadge);
    }

    static void PlaceGoldStackBadge(Transform face, bool on)
    {
        if (face == null) return;
        Transform badge = face.Find(GoldBadgeName);
        if (!on)
        {
            if (badge != null)
                badge.gameObject.SetActive(false);
            return;
        }

        Sprite sprite = GetGoldStackBadgeSprite();
        if (sprite == null) return;

        SpriteRenderer sr;
        if (badge == null)
        {
            var go = new GameObject(GoldBadgeName);
            badge = go.transform;
            badge.SetParent(face, false);
            sr = go.AddComponent<SpriteRenderer>();
        }
        else
        {
            sr = badge.GetComponent<SpriteRenderer>();
            if (sr == null)
                sr = badge.gameObject.AddComponent<SpriteRenderer>();
            badge.gameObject.SetActive(true);
        }

        badge.localPosition = new Vector3(0f, 0f, -0.012f);
        badge.localRotation = Quaternion.identity;
        badge.localScale = Vector3.one * 0.94f;
        sr.sprite = sprite;
        sr.color = Color.white;
        sr.drawMode = SpriteDrawMode.Simple;
        sr.sortingOrder = 124;
        sr.shadowCastingMode = ShadowCastingMode.Off;
        sr.receiveShadows = false;
        badge.SetAsFirstSibling();
    }

    static Sprite GetGoldStackBadgeSprite()
    {
        if (goldStackBadge != null)
            return goldStackBadge;

        const int size = 128;
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        tex.filterMode = FilterMode.Bilinear;
        tex.name = "GoldStackDigitBadgeTex";

        float cx = (size - 1) * 0.5f;
        float rOuter = size * 0.49f;
        float rRingIn = size * 0.40f;
        float rFill = size * 0.38f;
        var px = new Color32[size * size];
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dx = x - cx;
                float dy = y - cx;
                float d = Mathf.Sqrt(dx * dx + dy * dy);
                Color c = Color.clear;
                if (d <= rOuter + 0.8f)
                {
                    float edge = Mathf.Clamp01((rOuter + 0.8f - d) / 1.6f);
                    if (d >= rRingIn)
                    {
                        float hi = Mathf.Clamp01((-dx + dy) / (size * 0.9f) * 0.5f + 0.5f);
                        Color ring = Color.Lerp(
                            new Color(0.72f, 0.38f, 0.04f, 1f),
                            new Color(1f, 0.86f, 0.32f, 1f),
                            hi);
                        ring = Color.Lerp(ring, new Color(1f, 0.95f, 0.7f, 1f), Mathf.Clamp01(hi - 0.55f) * 1.4f);
                        c = ring;
                        c.a = edge;
                    }
                    else if (d <= rFill)
                    {
                        float n = Mathf.Clamp01(d / rFill);
                        c = Color.Lerp(
                            new Color(0.42f, 0.16f, 0.04f, 1f),
                            new Color(0.14f, 0.05f, 0.02f, 1f),
                            n);
                    }
                    else
                    {
                        c = new Color(1f, 0.78f, 0.18f, 1f);
                    }
                }
                px[y * size + x] = c;
            }
        }

        tex.SetPixels32(px);
        tex.Apply(false, true);
        goldStackBadge = Sprite.Create(tex, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), size);
        goldStackBadge.name = "GoldStackDigitBadge";
        return goldStackBadge;
    }

    static void ApplyDigitOutline(Material mat, bool goldBadge)
    {
        if (mat == null) return;
        if (goldBadge)
        {
            mat.EnableKeyword("OUTLINE_ON");
            if (mat.HasProperty(ShaderUtilities.ID_OutlineColor))
                mat.SetColor(ShaderUtilities.ID_OutlineColor, GoldStackOutline);
            if (mat.HasProperty(ShaderUtilities.ID_OutlineWidth))
                mat.SetFloat(ShaderUtilities.ID_OutlineWidth, 0.22f);
        }
        else
        {
            mat.DisableKeyword("OUTLINE_ON");
            if (mat.HasProperty(ShaderUtilities.ID_OutlineWidth))
                mat.SetFloat(ShaderUtilities.ID_OutlineWidth, 0f);
        }
    }

    static void ApplyDigitGlow(Material mat, float glow, Color face)
    {
        if (mat == null) return;
        bool on = glow > 0.01f;
        if (on)
            mat.EnableKeyword("GLOW_ON");
        else
            mat.DisableKeyword("GLOW_ON");

        if (mat.HasProperty(ShaderUtilities.ID_GlowColor))
        {
            Color g = on
                ? new Color(face.r, face.g, face.b, Mathf.Clamp01(0.55f + glow * 0.45f))
                : new Color(0f, 0f, 0f, 0f);
            mat.SetColor(ShaderUtilities.ID_GlowColor, g);
        }
        if (mat.HasProperty(ShaderUtilities.ID_GlowPower))
            mat.SetFloat(ShaderUtilities.ID_GlowPower, on ? Mathf.Lerp(0.55f, 1f, Mathf.Clamp01(glow)) : 0f);
        if (mat.HasProperty(ShaderUtilities.ID_GlowOuter))
            mat.SetFloat(ShaderUtilities.ID_GlowOuter, on ? Mathf.Lerp(0.42f, 0.82f, Mathf.Clamp01(glow)) : 0f);
        if (mat.HasProperty(ShaderUtilities.ID_GlowOffset))
            mat.SetFloat(ShaderUtilities.ID_GlowOffset, on ? Mathf.Lerp(0.18f, 0.32f, Mathf.Clamp01(glow)) : 0f);
    }

    static void PlaceIconFace(Transform root, string faceName, Vector3 localPos, Quaternion localRot)
    {
        if (root == null) return;

        Transform face = GameUtils.FindDirectChild(root, faceName);
        MeshFilter mf;
        MeshRenderer mr;

        if (face == null)
        {
            var go = new GameObject(faceName);
            face = go.transform;
            face.SetParent(root, false);
            mf = go.AddComponent<MeshFilter>();
            mr = go.AddComponent<MeshRenderer>();
            mf.sharedMesh = GetQuadMesh();
            mr.sharedMaterial = ResolveIconMaterial();
            mr.shadowCastingMode = ShadowCastingMode.Off;
            mr.receiveShadows = false;
            mr.sortingOrder = GameUtils.FaceDecalSortOrder;
        }
        else
        {
            face.gameObject.SetActive(true);
            mf = face.GetComponent<MeshFilter>();
            mr = face.GetComponent<MeshRenderer>();
            if (mf == null) mf = face.gameObject.AddComponent<MeshFilter>();
            if (mr == null) mr = face.gameObject.AddComponent<MeshRenderer>();
            if (mf.sharedMesh == null) mf.sharedMesh = GetQuadMesh();
            if (mr.sharedMaterial == null) mr.sharedMaterial = ResolveIconMaterial();
            mr.shadowCastingMode = ShadowCastingMode.Off;
            mr.receiveShadows = false;
            mr.sortingOrder = GameUtils.FaceDecalSortOrder;
        }

        face.localPosition = localPos;
        face.localRotation = localRot;
        face.localScale = new Vector3(FaceSize, FaceSize, FaceSize);

        if (mr != null)
        {
            Material mat = mr.sharedMaterial != null ? mr.sharedMaterial : ResolveIconMaterial();
            mr.sharedMaterial = mat;
            if (mat != null)
            {
                if (mat.HasProperty("_Color"))
                    mat.SetColor("_Color", Color.white);
                if (mat.HasProperty("_BaseColor"))
                    mat.SetColor("_BaseColor", Color.white);
            }
        }
    }

    static Mesh GetQuadMesh()
    {
        if (quadMesh != null) return quadMesh;
        // 与 Unity Quad 一致：朝 +Z，中心原点，边长 1
        var mesh = new Mesh { name = "BlockFaceIconQuad" };
        mesh.vertices = new[]
        {
            new Vector3(-0.5f, -0.5f, 0f),
            new Vector3( 0.5f, -0.5f, 0f),
            new Vector3(-0.5f,  0.5f, 0f),
            new Vector3( 0.5f,  0.5f, 0f),
        };
        mesh.uv = new[]
        {
            new Vector2(0f, 0f),
            new Vector2(1f, 0f),
            new Vector2(0f, 1f),
            new Vector2(1f, 1f),
        };
        mesh.triangles = new[] { 0, 2, 1, 2, 3, 1 };
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        quadMesh = mesh;
        return quadMesh;
    }

    static Material ResolveIconMaterial()
    {
        if (cachedIconMat != null) return cachedIconMat;

        Texture2D tex = ResolveIconTexture();
        Shader shader = Shader.Find("Custom/UnlitTransparentDoubleSided");
        if (shader == null)
            shader = Shader.Find("Custom/UnlitTextureNoFog");
        if (shader == null)
            shader = Shader.Find("Sprites/Default");
        if (shader == null)
            shader = Shader.Find("Unlit/Transparent");

        cachedIconMat = new Material(shader) { name = "BlockFaceIndestructibleIcon" };
        if (tex != null)
        {
            if (cachedIconMat.HasProperty("_MainTex"))
                cachedIconMat.SetTexture("_MainTex", tex);
            if (cachedIconMat.HasProperty("_BaseMap"))
                cachedIconMat.SetTexture("_BaseMap", tex);
            cachedIconMat.mainTexture = tex;
        }
        if (cachedIconMat.HasProperty("_Color"))
            cachedIconMat.SetColor("_Color", Color.white);
        if (cachedIconMat.HasProperty("_BaseColor"))
            cachedIconMat.SetColor("_BaseColor", Color.white);
        return cachedIconMat;
    }

    static Texture2D ResolveIconTexture()
    {
        if (cachedIcon != null) return cachedIcon;
        cachedIcon = Resources.Load<Texture2D>(IconResourcePath);
        if (cachedIcon == null)
            Debug.LogWarning("[BlockFaceDigit] 找不到贴图 Resources/" + IconResourcePath);
        return cachedIcon;
    }

    static Bounds GetVisualLocalBounds(Transform blockRoot)
    {
        var bounds = new Bounds(Vector3.zero, Vector3.one);
        bool any = false;
        Renderer[] rs = GameUtils.GetBlockVisualRenderers(blockRoot);
        for (int i = 0; i < rs.Length; i++)
        {
            Renderer r = rs[i];
            if (r == null || !r.enabled || !r.gameObject.activeInHierarchy) continue;
            MeshFilter mf = r.GetComponent<MeshFilter>();
            if (mf == null || mf.sharedMesh == null) continue;

            Bounds mb = mf.sharedMesh.bounds;
            Transform t = r.transform;
            Vector3[] corners =
            {
                mb.center + new Vector3( mb.extents.x,  mb.extents.y,  mb.extents.z),
                mb.center + new Vector3( mb.extents.x,  mb.extents.y, -mb.extents.z),
                mb.center + new Vector3( mb.extents.x, -mb.extents.y,  mb.extents.z),
                mb.center + new Vector3( mb.extents.x, -mb.extents.y, -mb.extents.z),
                mb.center + new Vector3(-mb.extents.x,  mb.extents.y,  mb.extents.z),
                mb.center + new Vector3(-mb.extents.x,  mb.extents.y, -mb.extents.z),
                mb.center + new Vector3(-mb.extents.x, -mb.extents.y,  mb.extents.z),
                mb.center + new Vector3(-mb.extents.x, -mb.extents.y, -mb.extents.z),
            };
            for (int c = 0; c < corners.Length; c++)
            {
                Vector3 world = t.TransformPoint(corners[c]);
                Vector3 local = blockRoot.InverseTransformPoint(world);
                if (!any)
                {
                    bounds = new Bounds(local, Vector3.zero);
                    any = true;
                }
                else
                {
                    bounds.Encapsulate(local);
                }
            }
        }

        if (!any)
            bounds = new Bounds(Vector3.zero, Vector3.one);
        return bounds;
    }

    static TMP_FontAsset ResolveDigitFont()
    {
        if (cachedFont != null) return cachedFont;
        // 优先 TMP 自带 LiberationSans（数字齐全、atlas 可读）
        cachedFont = Resources.Load<TMP_FontAsset>("Fonts & Materials/LiberationSans SDF");
        if (cachedFont == null)
            cachedFont = TMP_Settings.defaultFontAsset;
        return cachedFont;
    }
}
