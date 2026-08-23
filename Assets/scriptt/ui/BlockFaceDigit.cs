using TMPro;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// 方块四面表面贴花：随机数字，或不可消除禁止符贴图（同位置）。
/// </summary>
public static class BlockFaceDigit
{
    const string RootName = "FaceDigit";
    /// <summary>数字只用 TMP 默认/西文字体，避免中文 SDF atlas 不可读导致刷屏 NRE。</summary>
    const string IconResourcePath = "Endless/IndestructibleFace";
    const float SurfaceEpsilon = 0.02f;
    const float FaceSize = 0.55f;

    static readonly string[] FaceNames = { "Z+", "Z-", "X+", "X-", "Y+" };

    static TMP_FontAsset cachedFont;
    static Texture2D cachedIcon;
    static Material cachedIconMat;
    static Mesh quadMesh;

    public static void ApplyRandom(GameObject block)
    {
        if (block == null) return;
        ApplyDigit(block, UnityEngine.Random.Range(0, 10));
    }

    public static void ApplyDigit(GameObject block, int digit)
    {
        if (block == null) return;
        digit = Mathf.Clamp(digit, 0, 9);

        Cube cube = block.GetComponent<Cube>();
        if (cube != null)
            cube.faceDigit = digit;

        Transform root = EnsureRoot(block.transform);
        if (root == null) return;
        root.gameObject.SetActive(true);

        GetFaceLayout(block.transform, out Vector3 center, out Vector3 ext);
        PlaceDigitFace(root, "Z+", digit, center + new Vector3(0f, 0f, ext.z + SurfaceEpsilon), Quaternion.LookRotation(Vector3.back));
        PlaceDigitFace(root, "Z-", digit, center + new Vector3(0f, 0f, -ext.z - SurfaceEpsilon), Quaternion.LookRotation(Vector3.forward));
        PlaceDigitFace(root, "X+", digit, center + new Vector3(ext.x + SurfaceEpsilon, 0f, 0f), Quaternion.LookRotation(Vector3.left));
        PlaceDigitFace(root, "X-", digit, center + new Vector3(-ext.x - SurfaceEpsilon, 0f, 0f), Quaternion.LookRotation(Vector3.right));
        // 顶面：TMP 朝 local -Z，LookRotation(下) 使字朝上
        PlaceDigitFace(root, "Y+", digit, center + new Vector3(0f, ext.y + SurfaceEpsilon, 0f), Quaternion.LookRotation(Vector3.down));
        SetIconFacesActive(root, false);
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

    public static void Clear(GameObject block)
    {
        if (block == null) return;
        Cube cube = block.GetComponent<Cube>();
        if (cube != null)
            cube.faceDigit = -1;

        Transform root = block.transform.Find(RootName);
        if (root != null)
            root.gameObject.SetActive(false);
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
        Transform root = blockRoot.Find(RootName);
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
            Transform face = root.Find(FaceNames[i]);
            if (face != null)
                face.gameObject.SetActive(on);
        }
    }

    static void SetIconFacesActive(Transform root, bool on)
    {
        string[] names = { "IconZ+", "IconZ-", "IconX+", "IconX-", "IconY+" };
        for (int i = 0; i < names.Length; i++)
        {
            Transform face = root.Find(names[i]);
            if (face != null)
                face.gameObject.SetActive(on);
        }
    }

    static void PlaceDigitFace(Transform root, string faceName, int digit, Vector3 localPos, Quaternion localRot)
    {
        if (root == null) return;

        Transform face = root.Find(faceName);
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
        face.localScale = new Vector3(FaceSize, FaceSize, FaceSize);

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
        tmp.fontSize = 8f;
        tmp.overflowMode = TextOverflowModes.Overflow;
        tmp.enableAutoSizing = false;
        tmp.outlineWidth = 0f;
        tmp.text = digit.ToString();
        tmp.color = Color.white;
        tmp.faceColor = Color.white;
        if (tmp.renderer != null)
        {
            tmp.renderer.sortingOrder = 20;
            // 黑身方块上数字保持纯白
            var mat = tmp.fontMaterial;
            if (mat != null)
            {
                if (mat.HasProperty(ShaderUtilities.ID_FaceColor))
                    mat.SetColor(ShaderUtilities.ID_FaceColor, Color.white);
            }
        }
    }

    static void PlaceIconFace(Transform root, string faceName, Vector3 localPos, Quaternion localRot)
    {
        if (root == null) return;

        Transform face = root.Find(faceName);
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
            mr.sortingOrder = 20;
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
            mr.sortingOrder = 20;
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
