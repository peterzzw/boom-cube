// SPDX-License-Identifier: MIT
using System.Collections;
using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// 第 9 关：屏幕右侧 10×4×5 共 200 个棱角方块，父节点挂主相机，跟着镜头走。
/// </summary>
public static class Level9RightPile
{
    const string RootName = "Level9RightPile";
    const int Height = 10;
    const int Width = 4;
    const int Depth = 5;
    const float Size = 0.16f;
    const float Gap = 0.01f;
    const float ViewportX = 0.86f;
    const float ViewportY = 0.52f;
    const float ScreenHeightFrac = 0.48f;

    static readonly Color Fill = new Color(0.86f, 0.82f, 0.74f, 1f);
    static readonly Color Edge = new Color(0.08f, 0.07f, 0.06f, 1f);
    static readonly Color Inner = new Color(0.96f, 0.93f, 0.86f, 1f);

    const int LayerCells = Width * Depth;
    const int StartCount = Width * Height * Depth;
    const int MaxCount = Width * 20 * Depth;
    const int VisualCap = 500;
    const int Level4StartCount = 150;
    const int Level56StartCount = 200;
    static int visualToken;
    static int RecycleStartCount =>
        ChapterUtil.IsChapter1Level7 ? Level56StartCount
        : ChapterUtil.UsesLevel4Warehouse ? Level4StartCount
        : ChapterUtil.IsRoguelikeEncounter ? Chapter2RunUpgrades.WarehouseStock
        : StartCount;
    static int StockCap =>
        ChapterUtil.IsChapter1Level7 ? Level56StartCount
        : ChapterUtil.UsesLevel4Warehouse ? Level4StartCount
        : ChapterUtil.IsRoguelikeEncounter ? Chapter2RunUpgrades.WarehouseStock
        : MaxCount;

    static bool WarehouseActive =>
        ChapterUtil.UsesSidePilePlay || ChapterUtil.UsesLevel4Warehouse || ChapterUtil.IsChapter1Level7;

    static GameObject root;
    static Material mat;
    static Texture2D tex;
    static Mesh cubeMesh;
    static readonly List<GameObject> cubes = new List<GameObject>(StartCount);
    static int live;
    static int stock;
    static int pendingCleared;
    static Tween recycleFlush;

    public static void Begin() => Ensure(true);

    public static void Ensure() => Ensure(false);

    static void Ensure(bool rebuild)
    {
        if (!WarehouseActive)
        {
            Clear();
            return;
        }
        Camera cam = FindCam();
        if (cam == null)
            return;
        if (rebuild || root == null)
            Build(cam);
        if (root != null)
            TickPose(cam);
    }

    public static int LiveCount => stock;

    public static bool IsReady => root != null;

    /// <summary>右边库存用尽：下一件下落块生成时判失败。</summary>
    public static bool IsDepleted =>
        WarehouseActive && root != null && stock <= 0;

    public static void NotifyFallingPiece()
    {
        if (!WarehouseActive)
            return;
        Ensure(false);
        ConsumeForFall(4);
    }

    public static void NotifyCleared(int count)
    {
        if (!WarehouseActive || count <= 0)
            return;
        if (ChapterUtil.IsRoguelikeEncounter)
        {
            pendingCleared += count;
            if (recycleFlush != null && recycleFlush.IsActive())
                recycleFlush.Kill(false);
            recycleFlush = DOVirtual.DelayedCall(0.28f, FlushRecycleBatch).SetUpdate(true);
            return;
        }
        AddCleared(count);
    }

    static void FlushRecycleBatch()
    {
        recycleFlush = null;
        int n = pendingCleared;
        pendingCleared = 0;
        if (n <= 0)
            return;
        AddCleared(Chapter2RunUpgrades.ApplyRecycle(n));
    }

    static void AddCleared(int count)
    {
        if (count <= 0)
            return;
        Ensure(false);
        int room = StockCap - stock;
        if (room <= 0)
            return;
        count = Mathf.Min(count, room);
        int from = live;
        SetStock(stock + count);
        if (live > from)
            FlashNew(from, live);
        else if (count > 0 && live > 0)
            FlashNew(Mathf.Max(0, live - Mathf.Min(count, live)), live);
    }

    public static Vector3 AbsorbWorldPoint()
    {
        Ensure(false);
        if (root != null)
            return root.transform.position;
        Camera cam = FindCam();
        if (cam == null)
            return Vector3.zero;
        float dist = Mathf.Max(cam.nearClipPlane + 0.8f, 2.4f);
        return cam.ViewportToWorldPoint(new Vector3(ViewportX, ViewportY, dist));
    }

    public static bool TryGetWorldBounds(out Bounds bounds)
    {
        bounds = default;
        if (root == null)
            return false;
        bool any = false;
        for (int i = 0; i < live && i < cubes.Count; i++)
        {
            GameObject go = cubes[i];
            if (go == null || !go.activeInHierarchy)
                continue;
            Renderer r = go.GetComponent<Renderer>();
            if (r == null)
                continue;
            if (!any)
            {
                bounds = r.bounds;
                any = true;
            }
            else
                bounds.Encapsulate(r.bounds);
        }
        return any;
    }

    public static void Clear()
    {
        CancelVisualSpread();
        cubes.Clear();
        live = 0;
        stock = 0;
        pendingCleared = 0;
        if (recycleFlush != null && recycleFlush.IsActive())
            recycleFlush.Kill(false);
        recycleFlush = null;
        if (root == null)
            return;
        Object.Destroy(root);
        root = null;
    }

    static void Build(Camera cam)
    {
        if (root != null)
        {
            Object.Destroy(root);
            root = null;
        }

        CancelVisualSpread();
        int token = visualToken;
        cubes.Clear();
        live = 0;
        stock = RecycleStartCount;
        root = new GameObject(RootName);
        root.transform.SetParent(cam.transform, false);
        int n = Mathf.Min(stock, VisualCap);
        bool spread = ChapterUtil.IsChapter1Level7 && n > 16
            && Level9RightPileHost.TryRun(CoSpawnVisuals(token, n));
        if (!spread)
        {
            for (int i = 0; i < n; i++)
                SpawnAt(i);
            live = n;
        }
        TickPose(cam);
    }

    static void CancelVisualSpread()
    {
        visualToken++;
        Level9RightPileHost.StopSpread();
    }

    static IEnumerator CoSpawnVisuals(int token, int n)
    {
        const int batch = 16;
        for (int i = 0; i < n; i++)
        {
            if (token != visualToken || root == null)
                yield break;
            SpawnAt(i);
            if ((i + 1) % batch == 0)
                yield return null;
        }
        if (token == visualToken)
            live = Mathf.Min(n, cubes.Count);
    }

    static void SetStock(int n)
    {
        n = Mathf.Clamp(n, 0, StockCap);
        stock = n;
        int vis = Mathf.Min(stock, VisualCap);
        if (root == null)
        {
            Camera cam = FindCam();
            if (cam == null)
                return;
            Build(cam);
            return;
        }
        while (cubes.Count < vis)
            SpawnAt(cubes.Count);
        for (int i = 0; i < cubes.Count; i++)
        {
            if (cubes[i] != null)
                cubes[i].SetActive(i < vis);
        }
        live = vis;
    }

    static void ConsumeForFall(int n)
    {
        if (n <= 0 || stock <= 0)
            return;
        int take = Mathf.Min(n, stock);
        int visBefore = live;
        stock -= take;
        int hide = visBefore - Mathf.Min(stock, VisualCap);
        if (hide <= 0)
        {
            if (take > 0 && live > 0)
                FlashNew(Mathf.Max(0, live - Mathf.Min(take, live)), live);
            return;
        }
        n = hide;

        var settled = new List<GameObject>();
        var flashing = new List<GameObject>();
        for (int i = 0; i < live; i++)
        {
            GameObject go = cubes[i];
            if (go == null)
                continue;
            if (IsFlashing(go))
                flashing.Add(go);
            else
                settled.Add(go);
        }

        int hideLeft = Mathf.Min(n, settled.Count + flashing.Count);
        var removed = new List<GameObject>(hideLeft);
        while (hideLeft > 0 && settled.Count > 0)
        {
            int i = settled.Count - 1;
            removed.Add(settled[i]);
            settled.RemoveAt(i);
            hideLeft--;
        }
        while (hideLeft > 0 && flashing.Count > 0)
        {
            int i = flashing.Count - 1;
            GameObject go = flashing[i];
            flashing.RemoveAt(i);
            var flash = go.GetComponent<Level9PileFlash>();
            if (flash != null)
                flash.StopImmediate();
            removed.Add(go);
            hideLeft--;
        }

        var next = new List<GameObject>(cubes.Count);
        next.AddRange(settled);
        next.AddRange(flashing);
        var seen = new HashSet<GameObject>(next);
        for (int i = 0; i < removed.Count; i++)
        {
            GameObject go = removed[i];
            if (go == null || !seen.Add(go))
                continue;
            next.Add(go);
        }
        for (int i = 0; i < cubes.Count; i++)
        {
            GameObject go = cubes[i];
            if (go == null || !seen.Add(go))
                continue;
            next.Add(go);
        }
        cubes.Clear();
        cubes.AddRange(next);
        live = settled.Count + flashing.Count;
        for (int i = 0; i < cubes.Count; i++)
        {
            if (cubes[i] != null)
                cubes[i].SetActive(i < live);
        }
        Relayout();
    }

    static bool IsFlashing(GameObject go)
    {
        Level9PileFlash flash = go != null ? go.GetComponent<Level9PileFlash>() : null;
        return flash != null && flash.IsPlaying;
    }

    static void Relayout()
    {
        for (int i = 0; i < cubes.Count; i++)
        {
            GameObject go = cubes[i];
            if (go == null)
                continue;
            int x = i % Width;
            int z = (i / Width) % Depth;
            int y = i / LayerCells;
            go.transform.localPosition = CellLocal(x, y, z);
        }
    }

    static Vector3 CellLocal(int x, int y, int z)
    {
        float step = Size + Gap;
        float ox = (Width - 1) * 0.5f;
        float oy = (Height - 1) * 0.5f;
        float oz = (Depth - 1) * 0.5f;
        return new Vector3((x - ox) * step, (y - oy) * step, (z - oz) * step);
    }

    static void SpawnAt(int index)
    {
        if (root == null)
            return;
        int x = index % Width;
        int z = (index / Width) % Depth;
        int y = index / LayerCells;
        Material shared = ResolveMat();
        if (shared == null)
            return;
        cubes.Add(PlaceCube(root.transform, shared, CubeMesh(), x, y, z));
    }

    static void FlashNew(int from, int to)
    {
        from = Mathf.Max(0, from);
        to = Mathf.Min(to, cubes.Count);
        for (int i = from; i < to; i++)
        {
            GameObject go = cubes[i];
            if (go == null || !go.activeSelf)
                continue;
            var flash = go.GetComponent<Level9PileFlash>();
            if (flash == null)
                flash = go.AddComponent<Level9PileFlash>();
            flash.Play();
        }
    }

    static void TickPose(Camera cam)
    {
        if (root == null || cam == null)
            return;
        if (root.transform.parent != cam.transform)
            root.transform.SetParent(cam.transform, false);

        float dist = cam.orthographic
            ? Mathf.Max(cam.nearClipPlane + 0.5f, 2f)
            : Mathf.Clamp(Mathf.Max(cam.nearClipPlane + 0.8f, 2.4f), cam.nearClipPlane + 0.4f, 8f);
        root.transform.position = cam.ViewportToWorldPoint(new Vector3(ViewportX, ViewportY, dist));
        root.transform.rotation = cam.transform.rotation * Quaternion.Euler(-10f, -22f, 6f);

        float frustumH = cam.orthographic
            ? cam.orthographicSize * 2f
            : 2f * dist * Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad);
        float gridH = Height * (Size + Gap);
        float want = frustumH * ScreenHeightFrac;
        float s = want / Mathf.Max(0.01f, gridH);
        Vector3 lossy = cam.transform.lossyScale;
        float inv = lossy.y > 0.0001f ? 1f / lossy.y : 1f;
        root.transform.localScale = Vector3.one * (s * inv);
    }

    static GameObject PlaceCube(
        Transform parent, Material shared, Mesh mesh,
        int x, int y, int z)
    {
        var go = new GameObject("EdgeCube");
        go.layer = parent.gameObject.layer;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = CellLocal(x, y, z);
        go.transform.localRotation = Quaternion.identity;
        go.transform.localScale = Vector3.one * Size;
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        var mr = go.AddComponent<MeshRenderer>();
        mr.sharedMaterial = shared;
        mr.shadowCastingMode = ShadowCastingMode.Off;
        mr.receiveShadows = false;
        mr.lightProbeUsage = LightProbeUsage.Off;
        mr.reflectionProbeUsage = ReflectionProbeUsage.Off;
        mr.allowOcclusionWhenDynamic = false;
        go.AddComponent<Level9PileFlash>();
        return go;
    }

    static Mesh CubeMesh()
    {
        if (cubeMesh != null)
            return cubeMesh;
        cubeMesh = new Mesh { name = "Level9EdgeCubeMesh" };
        const float h = 0.5f;
        var v = new Vector3[]
        {
            new Vector3(-h, -h, -h), new Vector3(h, -h, -h), new Vector3(h, h, -h), new Vector3(-h, h, -h),
            new Vector3(h, -h, h), new Vector3(-h, -h, h), new Vector3(-h, h, h), new Vector3(h, h, h)
        };
        var verts = new Vector3[24];
        var nrm = new Vector3[24];
        var uv = new Vector2[24];
        var tris = new int[36];
        AddFace(verts, nrm, uv, tris, 0, v[0], v[1], v[2], v[3], Vector3.back);
        AddFace(verts, nrm, uv, tris, 1, v[4], v[5], v[6], v[7], Vector3.forward);
        AddFace(verts, nrm, uv, tris, 2, v[5], v[0], v[3], v[6], Vector3.left);
        AddFace(verts, nrm, uv, tris, 3, v[1], v[4], v[7], v[2], Vector3.right);
        AddFace(verts, nrm, uv, tris, 4, v[3], v[2], v[7], v[6], Vector3.up);
        AddFace(verts, nrm, uv, tris, 5, v[5], v[4], v[1], v[0], Vector3.down);
        cubeMesh.vertices = verts;
        cubeMesh.normals = nrm;
        cubeMesh.uv = uv;
        cubeMesh.triangles = tris;
        cubeMesh.RecalculateBounds();
        return cubeMesh;
    }

    static void AddFace(
        Vector3[] verts, Vector3[] nrm, Vector2[] uv, int[] tris,
        int face, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 n)
    {
        int i = face * 4;
        verts[i] = a; verts[i + 1] = b; verts[i + 2] = c; verts[i + 3] = d;
        nrm[i] = nrm[i + 1] = nrm[i + 2] = nrm[i + 3] = n;
        uv[i] = new Vector2(0f, 0f);
        uv[i + 1] = new Vector2(1f, 0f);
        uv[i + 2] = new Vector2(1f, 1f);
        uv[i + 3] = new Vector2(0f, 1f);
        int t = face * 6;
        tris[t] = i; tris[t + 1] = i + 2; tris[t + 2] = i + 1;
        tris[t + 3] = i; tris[t + 4] = i + 3; tris[t + 5] = i + 2;
    }

    static Material ResolveMat()
    {
        if (mat != null)
            return mat;
        Texture2D t = EdgeTex();
        mat = PlayerShaderUtil.NewTextureMat(t, "Level9EdgeCubeMat");
        if (mat == null)
        {
            Shader sh = PlayerShaderUtil.GetUrpLit();
            if (sh != null)
                mat = new Material(sh) { name = "Level9EdgeCubeMat" };
        }
        if (mat == null)
        {
            Debug.LogError("[Level9RightPile] 仓库方块材质找不到 shader，打包后会看不见");
            return null;
        }
        if (t != null)
        {
            if (mat.HasProperty("_BaseMap"))
                mat.SetTexture("_BaseMap", t);
            mat.mainTexture = t;
        }
        if (mat.HasProperty("_BaseColor"))
            mat.SetColor("_BaseColor", Color.white);
        if (mat.HasProperty("_Color"))
            mat.SetColor("_Color", Color.white);
        if (mat.HasProperty("_Surface"))
            mat.SetFloat("_Surface", 0f);
        if (mat.HasProperty("_ZWrite"))
            mat.SetFloat("_ZWrite", 1f);
        mat.DisableKeyword("_SURFACE_TYPE_TRANSPARENT");
        mat.renderQueue = 2000;
        return mat;
    }

    static Texture2D EdgeTex()
    {
        if (tex != null)
            return tex;
        const int n = 64;
        const int border = 7;
        tex = new Texture2D(n, n, TextureFormat.RGBA32, false)
        {
            wrapMode = TextureWrapMode.Clamp,
            filterMode = FilterMode.Point
        };
        var px = new Color32[n * n];
        for (int y = 0; y < n; y++)
        {
            for (int x = 0; x < n; x++)
            {
                bool edge = x < border || y < border || x >= n - border || y >= n - border;
                bool inner = !edge && (x == border || y == border || x == n - border - 1 || y == n - border - 1);
                Color c = edge ? Edge : (inner ? Inner : Fill);
                px[y * n + x] = (Color32)c;
            }
        }
        tex.SetPixels32(px);
        tex.Apply(false, false);
        tex.name = "Level9EdgeCubeTex";
        return tex;
    }

    static Camera FindCam()
    {
        Camera cam = Camera.main;
        if (cam != null && cam.enabled)
            return cam;
        var cams = Object.FindObjectsOfType<Camera>();
        for (int i = 0; i < cams.Length; i++)
        {
            Camera c = cams[i];
            if (c != null && c.enabled && c.CompareTag("MainCamera"))
                return c;
        }
        GameObject c1 = GameObject.FindWithTag("cMain");
        if (c1 != null)
        {
            Camera nested = c1.GetComponentInChildren<Camera>(true);
            if (nested != null)
                return nested;
        }
        for (int i = 0; i < cams.Length; i++)
        {
            if (cams[i] != null && cams[i].enabled)
                return cams[i];
        }
        return null;
    }
}

public sealed class Level9PileFlash : MonoBehaviour
{
    const string HaloName = "RecycleGlow";
    const float Duration = 1.4f;
    const float HaloScale = 1.22f;
    static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
    static readonly int ColorId = Shader.PropertyToID("_Color");
    static readonly Color PeakTint = new Color(2.6f, 2.35f, 1.15f, 1f);
    static readonly Color RestTint = Color.white;
    static readonly Color HaloPeak = new Color(1f, 0.94f, 0.38f, 0.95f);
    static readonly Color HaloRest = new Color(1f, 0.94f, 0.38f, 0f);

    static Material haloTemplate;
    static Mesh sharedMesh;

    MeshRenderer body;
    Transform halo;
    MeshRenderer haloMr;
    Material bodyInst;
    Material haloInst;
    Material restShared;

    public bool IsPlaying { get; private set; }

    public void Play()
    {
        Ensure();
        DOTween.Kill(this);
        IsPlaying = true;
        if (halo != null)
            halo.gameObject.SetActive(true);
        ApplyBody(PeakTint);
        ApplyHalo(HaloPeak);
        if (halo != null)
            halo.localScale = Vector3.one * HaloScale;

        DOVirtual.Float(1f, 0f, Duration, k =>
        {
            ApplyBody(Color.Lerp(RestTint, PeakTint, k));
            ApplyHalo(Color.Lerp(HaloRest, HaloPeak, k));
            if (halo != null)
                halo.localScale = Vector3.one * Mathf.Lerp(1.04f, HaloScale, k);
        }).SetEase(Ease.InCubic).SetTarget(this).SetUpdate(true).OnComplete(Restore).OnKill(Restore);
    }

    public void StopImmediate()
    {
        DOTween.Kill(this);
        Restore();
    }

    void OnDisable()
    {
        DOTween.Kill(this);
        Restore();
    }

    void Ensure()
    {
        if (body == null)
            body = GetComponent<MeshRenderer>();
        if (body != null && restShared == null)
            restShared = body.sharedMaterial;
        if (body != null && bodyInst == null && restShared != null)
        {
            bodyInst = new Material(restShared) { name = "Level9RecycleFlashMat" };
        }
        if (halo == null)
            BuildHalo();
    }

    void BuildHalo()
    {
        Mesh mesh = GetComponent<MeshFilter>() != null ? GetComponent<MeshFilter>().sharedMesh : SharedCubeMesh();
        var go = new GameObject(HaloName);
        halo = go.transform;
        halo.SetParent(transform, false);
        halo.localPosition = Vector3.zero;
        halo.localRotation = Quaternion.identity;
        halo.localScale = Vector3.one * HaloScale;
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        haloMr = go.AddComponent<MeshRenderer>();
        haloInst = new Material(HaloTemplate()) { name = "Level9RecycleHaloMat" };
        haloMr.sharedMaterial = haloInst;
        haloMr.shadowCastingMode = ShadowCastingMode.Off;
        haloMr.receiveShadows = false;
        haloMr.lightProbeUsage = LightProbeUsage.Off;
        haloMr.reflectionProbeUsage = ReflectionProbeUsage.Off;
        haloMr.allowOcclusionWhenDynamic = false;
    }

    static Mesh SharedCubeMesh()
    {
        if (sharedMesh != null)
            return sharedMesh;
        var proto = GameObject.CreatePrimitive(PrimitiveType.Cube);
        sharedMesh = proto.GetComponent<MeshFilter>().sharedMesh;
        Object.Destroy(proto);
        return sharedMesh;
    }

    static Material HaloTemplate()
    {
        if (haloTemplate != null)
            return haloTemplate;
        Shader sh = PlayerShaderUtil.GetStampAlpha();
        if (sh == null) sh = PlayerShaderUtil.GetHdrAdditive();
        if (sh == null) sh = PlayerShaderUtil.GetUrpLit();
        if (sh == null)
        {
            Debug.LogError("[Level9RightPile] 仓库辉光材质找不到 shader");
            return null;
        }
        haloTemplate = new Material(sh);
        haloTemplate.name = "Level9RecycleHaloTemplate";
        if (haloTemplate.HasProperty("_Surface"))
            haloTemplate.SetFloat("_Surface", 1f);
        if (haloTemplate.HasProperty("_ZWrite"))
            haloTemplate.SetFloat("_ZWrite", 0f);
        haloTemplate.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        haloTemplate.renderQueue = 3100;
        return haloTemplate;
    }

    void ApplyBody(Color c)
    {
        if (body == null || bodyInst == null)
            return;
        if (body.sharedMaterial != bodyInst)
            body.sharedMaterial = bodyInst;
        if (bodyInst.HasProperty(BaseColorId))
            bodyInst.SetColor(BaseColorId, c);
        if (bodyInst.HasProperty(ColorId))
            bodyInst.SetColor(ColorId, c);
        bodyInst.color = c;
    }

    void ApplyHalo(Color c)
    {
        if (haloInst == null)
            return;
        if (haloInst.HasProperty(BaseColorId))
            haloInst.SetColor(BaseColorId, c);
        if (haloInst.HasProperty(ColorId))
            haloInst.SetColor(ColorId, c);
        haloInst.color = c;
    }

    void Restore()
    {
        IsPlaying = false;
        if (body != null && restShared != null)
            body.sharedMaterial = restShared;
        if (halo != null)
            halo.gameObject.SetActive(false);
    }
}

public sealed class Level9RightPileHost : MonoBehaviour
{
    static Level9RightPileHost instance;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        if (instance != null)
            return;
        var go = new GameObject(nameof(Level9RightPileHost));
        Object.DontDestroyOnLoad(go);
        instance = go.AddComponent<Level9RightPileHost>();
    }

    void LateUpdate()
    {
        if (!ChapterUtil.UsesSidePilePlay && !ChapterUtil.UsesLevel4Warehouse && !ChapterUtil.IsChapter1Level7)
        {
            Level9RightPile.Clear();
            return;
        }
        Level9RightPile.Ensure();
    }

    Coroutine spreadCo;

    public static bool TryRun(IEnumerator routine)
    {
        if (instance == null || routine == null)
            return false;
        instance.StopSpreadLocal();
        instance.spreadCo = instance.StartCoroutine(routine);
        return true;
    }

    public static void StopSpread()
    {
        if (instance == null)
            return;
        instance.StopSpreadLocal();
    }

    void StopSpreadLocal()
    {
        if (spreadCo == null)
            return;
        StopCoroutine(spreadCo);
        spreadCo = null;
    }
}
