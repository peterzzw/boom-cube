using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 首页氛围：两侧 3D 方块下落并在近底边爆炸（独立相机 RT，叠在主菜单上）。
/// </summary>
public class HomeMenuCubeField : MonoBehaviour
{
    static readonly Color[] Palette =
    {
        new Color(0f, 0.94f, 1f),
        new Color(0f, 0.87f, 0.09f),
        new Color(1f, 0.92f, 0.02f),
        new Color(1f, 0.35f, 0.24f),
        new Color(0.48f, 0.42f, 1f),
        Color.white
    };

    class FallingCube
    {
        public Transform t;
        public Renderer rend;
        public Vector3 velocity;
        public Vector3 angular;
        public float size;
        public bool alive;
    }

    class BoomBit
    {
        public Transform t;
        public Renderer rend;
        public Vector3 velocity;
        public Vector3 angular;
        public float life;
        public float lifeMax;
        public float startSize;
        public bool alive;
    }

    public static HomeMenuCubeField Instance { get; private set; }

    readonly List<FallingCube> falling = new List<FallingCube>();
    readonly List<BoomBit> bits = new List<BoomBit>();
    readonly Queue<FallingCube> fallPool = new Queue<FallingCube>();
    readonly Queue<BoomBit> bitPool = new Queue<BoomBit>();
    MaterialPropertyBlock mpb;

    Camera cubeCam;
    RenderTexture rt;
    Transform stage;
    Shader cubeShader;
    Material sharedCubeMat;
    bool built;
    RawImage targetImage;
    float spawnAcc;
    float boomAcc;
    float explodeLocalY = -2.2f;
    bool wasShowing;

    const float StageHalfW = 4.2f;
    const float SpawnY = 3.4f;
    const float ExplodeScreenBottomPx = 200f;
    const float FallPlaneLocalZ = 1.2f;
    const int MaxFalling = 14;
    const int MaxBits = 80;
    /// <summary>与 LoadingLayer(31) 错开，避免互相进对方相机。</summary>
    const int HomeCubeLayer = 30;

    public static HomeMenuCubeField Ensure(RectTransform mainRt)
    {
        if (Instance != null)
        {
            Instance.AttachToMenu(mainRt);
            Instance.SetActive(true);
            return Instance;
        }

        var existing = Object.FindObjectOfType<HomeMenuCubeField>(true);
        if (existing != null)
        {
            Instance = existing;
            existing.AttachToMenu(mainRt);
            existing.SetActive(true);
            return existing;
        }

        var go = new GameObject("HomeMenuCubeField");
        DontDestroyOnLoad(go);
        var field = go.AddComponent<HomeMenuCubeField>();
        field.AttachToMenu(mainRt);
        field.SetActive(true);
        return field;
    }

    public void SetActive(bool on)
    {
        gameObject.SetActive(on);
        if (cubeCam != null)
            cubeCam.enabled = on;
        if (targetImage != null)
            targetImage.enabled = on;
    }

    /// <summary>菜单点击时炸一下。</summary>
    public void BoomBurstScreen(Vector2 screenPos, int count = 18)
    {
        if (!built || stage == null) return;
        float nx = (screenPos.x / Mathf.Max(1f, Screen.width)) * 2f - 1f;
        float ny = (screenPos.y / Mathf.Max(1f, Screen.height)) * 2f - 1f;
        Vector3 local = new Vector3(nx * StageHalfW * 0.85f, ny * 2.2f, FallPlaneLocalZ);
        BoomAt(stage.TransformPoint(local), count);
    }

    public void AttachToMenu(RectTransform mainRt)
    {
        if (mainRt == null) return;
        BuildIfNeeded();
        BindRenderTarget();

        Transform layer = mainRt.Find("HtmlCubeLayer");
        RawImage raw;
        if (layer == null)
        {
            var go = new GameObject("HtmlCubeLayer", typeof(RectTransform), typeof(CanvasRenderer), typeof(RawImage));
            go.transform.SetParent(mainRt, false);
            raw = go.GetComponent<RawImage>();
            raw.raycastTarget = false;
            raw.color = Color.white;

            var rtUi = go.GetComponent<RectTransform>();
            rtUi.anchorMin = Vector2.zero;
            rtUi.anchorMax = Vector2.one;
            rtUi.offsetMin = Vector2.zero;
            rtUi.offsetMax = Vector2.zero;
            layer = go.transform;
        }
        else
        {
            raw = layer.GetComponent<RawImage>();
            if (raw == null)
                raw = layer.gameObject.AddComponent<RawImage>();
            raw.raycastTarget = false;
            raw.color = Color.white;
        }

        // 黑底 → world 网格 → 方块 RT（方块必须在 world 之上）
        int insertAt = 1;
        var world = mainRt.Find("HtmlWorldLayer");
        if (world != null)
            insertAt = world.GetSiblingIndex() + 1;
        else
        {
            var backdrop = mainRt.Find("HtmlSolidBackdrop");
            if (backdrop != null)
                insertAt = backdrop.GetSiblingIndex() + 1;
        }
        layer.SetSiblingIndex(insertAt);
        layer.gameObject.SetActive(true);

        targetImage = raw;
        if (rt != null)
            targetImage.texture = rt;
        targetImage.enabled = true;

        RecalcExplodeHeight();
    }

    void Awake()
    {
        Instance = this;
        EnsureMpb();
    }

    void BindRenderTarget()
    {
        if (cubeCam == null) return;
        if (rt == null || !rt.IsCreated())
        {
            int w = Mathf.Clamp(Screen.width, 640, 1920);
            int h = Mathf.Clamp(Screen.height, 360, 1080);
            if (rt != null)
            {
                cubeCam.targetTexture = null;
                rt.Release();
                Destroy(rt);
            }
            rt = new RenderTexture(w, h, 16, RenderTextureFormat.ARGB32)
            {
                name = "HomeMenuCubeRT",
                antiAliasing = 2
            };
            rt.Create();
        }
        cubeCam.targetTexture = rt;
        if (targetImage != null)
            targetImage.texture = rt;
    }

    void BuildIfNeeded()
    {
        if (built) return;

        transform.position = new Vector3(8000f, 8000f, 8000f);

        stage = new GameObject("CubeStage").transform;
        stage.SetParent(transform, false);
        stage.localPosition = Vector3.zero;
        SetLayerRecursive(stage.gameObject, HomeCubeLayer);

        var camGo = new GameObject("CubeCam");
        camGo.transform.SetParent(transform, false);
        camGo.transform.localPosition = new Vector3(0f, 0.15f, -7.2f);
        camGo.transform.localRotation = Quaternion.Euler(6f, 0f, 0f);
        cubeCam = camGo.AddComponent<Camera>();
        cubeCam.clearFlags = CameraClearFlags.SolidColor;
        cubeCam.backgroundColor = new Color(0f, 0f, 0f, 0f);
        cubeCam.fieldOfView = 42f;
        cubeCam.nearClipPlane = 0.1f;
        cubeCam.farClipPlane = 40f;
        // 负 depth：万一 RT 丢了也不会盖黑 Game 视图
        cubeCam.depth = -90f;
        cubeCam.allowHDR = false;
        cubeCam.allowMSAA = true;
        cubeCam.cullingMask = 1 << HomeCubeLayer;
        cubeCam.enabled = false;

        BindRenderTarget();

        var keyGo = new GameObject("KeyLight");
        keyGo.transform.SetParent(transform, false);
        keyGo.transform.localPosition = new Vector3(-2.0f, 3.0f, -3.2f);
        var key = keyGo.AddComponent<Light>();
        key.type = LightType.Point;
        key.range = 20f;
        key.intensity = 2.6f;
        key.color = Color.white;
        key.shadows = LightShadows.None;
        key.cullingMask = 1 << HomeCubeLayer;

        var fillGo = new GameObject("FillLight");
        fillGo.transform.SetParent(transform, false);
        fillGo.transform.localPosition = new Vector3(2.8f, -0.5f, -2.2f);
        var fill = fillGo.AddComponent<Light>();
        fill.type = LightType.Point;
        fill.range = 16f;
        fill.intensity = 0.9f;
        fill.color = new Color(0.6f, 0.8f, 1f);
        fill.shadows = LightShadows.None;
        fill.cullingMask = 1 << HomeCubeLayer;

        // Unlit 更稳：不依赖额外相机光照是否进 URP
        cubeShader = Shader.Find("Universal Render Pipeline/Unlit");
        if (cubeShader == null) cubeShader = Shader.Find("Unlit/Color");
        if (cubeShader == null) cubeShader = Shader.Find("Universal Render Pipeline/Lit");
        if (cubeShader == null) cubeShader = Shader.Find("Standard");

        sharedCubeMat = MakeSharedMat();

        for (int i = 0; i < MaxFalling; i++)
            fallPool.Enqueue(CreateFalling());
        for (int i = 0; i < MaxBits; i++)
            bitPool.Enqueue(CreateBit());

        RecalcExplodeHeight();
        built = true;
    }

    void RecalcExplodeHeight()
    {
        if (cubeCam == null || stage == null) return;
        float vpY = ExplodeScreenBottomPx / Mathf.Max(1f, Screen.height);
        float dist = Mathf.Abs(cubeCam.transform.localPosition.z - FallPlaneLocalZ);
        Vector3 world = cubeCam.ViewportToWorldPoint(new Vector3(0.5f, vpY, dist));
        float y = stage.InverseTransformPoint(world).y;
        if (float.IsNaN(y) || float.IsInfinity(y))
            y = -2.2f;
        // 必须明显低于出生点，否则一生成就炸，看起来像「没有下落」
        explodeLocalY = Mathf.Clamp(y, -3.6f, SpawnY - 1.2f);
    }

    FallingCube CreateFalling()
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = "FallCube";
        go.transform.SetParent(stage, false);
        Object.Destroy(go.GetComponent<Collider>());
        SetLayerRecursive(go, HomeCubeLayer);
        go.SetActive(false);
        var rend = go.GetComponent<Renderer>();
        if (sharedCubeMat != null)
            rend.sharedMaterial = sharedCubeMat;
        rend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        rend.receiveShadows = false;
        return new FallingCube { t = go.transform, rend = rend, alive = false };
    }

    BoomBit CreateBit()
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = "BoomBit";
        go.transform.SetParent(stage, false);
        Object.Destroy(go.GetComponent<Collider>());
        SetLayerRecursive(go, HomeCubeLayer);
        go.SetActive(false);
        var rend = go.GetComponent<Renderer>();
        if (sharedCubeMat != null)
            rend.sharedMaterial = sharedCubeMat;
        rend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        rend.receiveShadows = false;
        return new BoomBit { t = go.transform, rend = rend, alive = false };
    }

    Material MakeSharedMat()
    {
        if (cubeShader == null) return null;
        var mat = new Material(cubeShader) { name = "HomeMenuCubeShared" };
        Color col = Palette[0];
        if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", col);
        if (mat.HasProperty("_Color")) mat.SetColor("_Color", col);
        if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0.4f);
        if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", 0.05f);
        if (mat.HasProperty("_EmissionColor"))
        {
            mat.EnableKeyword("_EMISSION");
            mat.SetColor("_EmissionColor", col * 0.35f);
        }
        return mat;
    }

    void EnsureMpb()
    {
        if (mpb == null)
            mpb = new MaterialPropertyBlock();
    }

    void ApplyColor(Renderer rend, Color col)
    {
        if (rend == null) return;
        EnsureMpb();
        rend.GetPropertyBlock(mpb);
        var mat = rend.sharedMaterial;
        if (mat != null && mat.HasProperty("_BaseColor"))
            mpb.SetColor("_BaseColor", col);
        if (mat != null && mat.HasProperty("_Color"))
            mpb.SetColor("_Color", col);
        if (mat != null && mat.HasProperty("_EmissionColor"))
            mpb.SetColor("_EmissionColor", col * 0.35f);
        // Unlit 无材质属性时至少写 Base/Color，避免 dest 空引用后再 Set
        if (mat == null)
        {
            mpb.SetColor("_BaseColor", col);
            mpb.SetColor("_Color", col);
        }
        rend.SetPropertyBlock(mpb);
    }

    void SpawnFalling()
    {
        int alive = 0;
        for (int i = 0; i < falling.Count; i++)
            if (falling[i].alive) alive++;
        if (alive >= MaxFalling) return;

        FallingCube cube = fallPool.Count > 0 ? fallPool.Dequeue() : CreateFalling();
        bool left = Random.value < 0.5f;
        float x = left
            ? Random.Range(-StageHalfW, -StageHalfW * 0.45f)
            : Random.Range(StageHalfW * 0.45f, StageHalfW);
        float z = Random.Range(0.6f, 2.2f);
        float size = Random.Range(0.16f, 0.32f);
        Color col = Palette[Random.Range(0, Palette.Length)];

        cube.t.gameObject.SetActive(true);
        cube.t.localPosition = new Vector3(x, SpawnY, z);
        cube.t.localRotation = Random.rotation;
        cube.t.localScale = Vector3.one * size;
        cube.size = size;
        cube.velocity = new Vector3(Random.Range(-0.15f, 0.15f), -Random.Range(1.1f, 2.2f), 0f);
        cube.angular = Random.insideUnitSphere * 180f;
        cube.alive = true;
        ApplyColor(cube.rend, col);
        falling.Add(cube);
    }

    void BoomAt(Vector3 worldPos, int count)
    {
        for (int i = 0; i < count; i++)
        {
            BoomBit bit = bitPool.Count > 0 ? bitPool.Dequeue() : CreateBit();
            float size = Random.Range(0.04f, 0.11f);
            Vector3 dir = Random.onUnitSphere;
            dir.y = Mathf.Abs(dir.y) * 0.65f + 0.35f;

            bit.t.gameObject.SetActive(true);
            bit.t.SetParent(stage, true);
            bit.t.position = worldPos;
            bit.t.localRotation = Random.rotation;
            bit.t.localScale = Vector3.one * size;
            bit.velocity = dir * Random.Range(1.8f, 5.5f) + Vector3.up * Random.Range(0.5f, 2.2f);
            bit.angular = Random.insideUnitSphere * 360f;
            bit.lifeMax = Random.Range(0.55f, 1.0f);
            bit.life = bit.lifeMax;
            bit.startSize = size;
            bit.alive = true;
            ApplyColor(bit.rend, Palette[Random.Range(0, Palette.Length)]);
            bits.Add(bit);
        }
    }

    void LateUpdate()
    {
        if (!built) return;

        bool show = false;
        if (UIManager.Instance != null)
        {
            var main = UIManager.Instance.GetPanel("main");
            show = main != null && main.activeInHierarchy;
        }

        if (show && !wasShowing)
        {
            BindRenderTarget();
            RecalcExplodeHeight();
            spawnAcc = 0.35f; // 回主页后很快出第一颗
            if (targetImage != null)
            {
                targetImage.texture = rt;
                targetImage.enabled = true;
            }
        }
        wasShowing = show;

        if (cubeCam != null)
        {
            if (show)
            {
                if (cubeCam.targetTexture != rt)
                    BindRenderTarget();
                cubeCam.enabled = true;
            }
            else
                cubeCam.enabled = false;
        }

        if (targetImage != null)
            targetImage.enabled = show;

        if (!show) return;

        float dt = Time.unscaledDeltaTime;

        spawnAcc += dt;
        if (spawnAcc > 0.42f)
        {
            spawnAcc = 0f;
            SpawnFalling();
        }

        boomAcc += dt;
        if (boomAcc > 2.6f)
        {
            boomAcc = 0f;
            bool left = Random.value < 0.5f;
            float x = left
                ? Random.Range(-StageHalfW * 0.95f, -StageHalfW * 0.55f)
                : Random.Range(StageHalfW * 0.55f, StageHalfW * 0.95f);
            float y = Random.Range(-0.8f, 1.6f);
            BoomAt(stage.TransformPoint(new Vector3(x, y, FallPlaneLocalZ)), 14);
        }

        for (int i = falling.Count - 1; i >= 0; i--)
        {
            var c = falling[i];
            if (!c.alive) { falling.RemoveAt(i); continue; }

            c.velocity.y -= 2.8f * dt;
            c.t.localPosition += c.velocity * dt;
            c.t.Rotate(c.angular * dt, Space.Self);

            if (c.t.localPosition.y <= explodeLocalY)
            {
                if (Random.value < 0.65f)
                    BoomAt(c.t.position, 10);
                RecycleFalling(c);
                falling.RemoveAt(i);
            }
        }

        for (int i = bits.Count - 1; i >= 0; i--)
        {
            var b = bits[i];
            if (!b.alive) { bits.RemoveAt(i); continue; }

            b.velocity.y -= 6.5f * dt;
            b.t.position += b.velocity * dt;
            b.t.Rotate(b.angular * dt, Space.Self);
            b.life -= dt;

            float a = Mathf.Clamp01(b.life / b.lifeMax);
            b.t.localScale = Vector3.one * (b.startSize * a);

            if (b.life <= 0f)
            {
                RecycleBit(b);
                bits.RemoveAt(i);
            }
        }
    }

    void RecycleFalling(FallingCube c)
    {
        c.alive = false;
        c.t.gameObject.SetActive(false);
        fallPool.Enqueue(c);
    }

    void RecycleBit(BoomBit b)
    {
        b.alive = false;
        b.t.gameObject.SetActive(false);
        if (stage != null)
            b.t.SetParent(stage, false);
        bitPool.Enqueue(b);
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
        if (cubeCam != null) cubeCam.targetTexture = null;
        if (rt != null)
        {
            rt.Release();
            Destroy(rt);
            rt = null;
        }
        if (sharedCubeMat != null)
        {
            Destroy(sharedCubeMat);
            sharedCubeMat = null;
        }
    }

    static void SetLayerRecursive(GameObject go, int layer)
    {
        go.layer = layer;
        for (int i = 0; i < go.transform.childCount; i++)
            SetLayerRecursive(go.transform.GetChild(i).gameObject, layer);
    }
}
