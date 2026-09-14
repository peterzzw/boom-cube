using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

/// <summary>
/// 首页氛围：线框方块在两侧缓慢飘动（独立相机 RT，叠在主菜单上）。
/// </summary>
public class HomeMenuCubeField : MonoBehaviour
{
    /// <summary>升版本会销毁旧 DontDestroyOnLoad 实例，避免仍跑下落实心方块。</summary>
    public const int ModeVersion = 5;

    static readonly Color[] Palette =
    {
        new Color(0f, 0.94f, 1f),
        new Color(0f, 0.87f, 0.09f),
        new Color(1f, 0.92f, 0.02f),
        new Color(1f, 0.35f, 0.24f),
        new Color(0.48f, 0.42f, 1f),
        new Color(0.85f, 0.95f, 1f)
    };

    class DriftCube
    {
        public Transform t;
        public Renderer[] edgeRends;
        public Vector3 velocity;
        public Vector3 angular;
        public Vector3 center;
        public float phase;
        public float bobAmp;
        public float bobSpeed;
        public float size;
        public float life;
        public float lifeMax;
        public bool alive;
        public bool temporary;
    }

    public static HomeMenuCubeField Instance { get; private set; }

    readonly List<DriftCube> cubes = new List<DriftCube>();
    readonly Queue<DriftCube> pool = new Queue<DriftCube>();
    MaterialPropertyBlock mpb;

    Camera cubeCam;
    RenderTexture rt;
    Transform stage;
    Shader cubeShader;
    Material sharedCubeMat;
    bool built;
    int builtVersion;
    RawImage targetImage;
    bool wasShowing;
    bool seeded;

    const float StageHalfW = 4.2f;
    const float StageHalfH = 2.6f;
    const float FallPlaneLocalZ = 1.2f;
    const float EdgeThickness = 0.045f;
    const int MaxAmbient = 12;
    const int MaxPool = 20;
    const int WarmPool = 16;
    const int HomeCubeLayer = 30;

    public int modeVersion => builtVersion;

    public static HomeMenuCubeField Ensure(RectTransform mainRt)
    {
        // 旧版本（下落实心方块）直接拆掉重建
        if (Instance != null && Instance.builtVersion != ModeVersion)
        {
            Debug.Log("[HomeMenuCubeField] 检测到旧氛围实例，重建为线框漂浮 mode=" + ModeVersion);
            var old = Instance.gameObject;
            Instance = null;
            Object.Destroy(old);
        }

        if (Instance != null)
        {
            Instance.AttachToMenu(mainRt);
            Instance.SetActive(true);
            return Instance;
        }

        var existing = Object.FindObjectsOfType<HomeMenuCubeField>(true);
        for (int i = 0; i < existing.Length; i++)
        {
            if (existing[i] == null) continue;
            if (existing[i].builtVersion != ModeVersion)
            {
                Object.Destroy(existing[i].gameObject);
                continue;
            }
            Instance = existing[i];
            existing[i].AttachToMenu(mainRt);
            existing[i].SetActive(true);
            return existing[i];
        }

        var go = new GameObject("HomeMenuCubeField");
        DontDestroyOnLoad(go);
        var field = go.AddComponent<HomeMenuCubeField>();
        field.AttachToMenu(mainRt);
        field.SetActive(true);
        Debug.Log("[HomeMenuCubeField] 线框漂浮已启用 v" + ModeVersion);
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

    public void BoomBurstScreen(Vector2 screenPos, int count = 10)
    {
        if (!built || stage == null) return;
        float nx = (screenPos.x / Mathf.Max(1f, Screen.width)) * 2f - 1f;
        float ny = (screenPos.y / Mathf.Max(1f, Screen.height)) * 2f - 1f;
        Vector3 local = new Vector3(nx * StageHalfW * 0.85f, ny * 2.2f, FallPlaneLocalZ);
        SpawnBurst(local, count);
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

        SeedAmbientIfNeeded();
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
            int sw = Screen.width;
            int sh = Screen.height;
            if (sw < 16) sw = 1280;
            if (sh < 16) sh = 720;
            int w = Mathf.Clamp(sw / 2, 480, 960);
            int h = Mathf.Clamp(sh / 2, 270, 540);
            if (rt != null)
            {
                cubeCam.targetTexture = null;
                rt.Release();
                Destroy(rt);
            }
            // Player 上 MSAA RT 有时 Create 失败；首页线框不需要抗锯齿
            rt = CreateCubeRt(w, h, 16, 1);
            if (rt == null || !rt.IsCreated())
                rt = CreateCubeRt(w, h, 0, 1);
            if (rt == null || !rt.IsCreated())
                Debug.LogWarning("[HomeMenuCubeField] RenderTexture 创建失败，首页方块不会显示");
        }
        cubeCam.targetTexture = rt;
        if (targetImage != null)
            targetImage.texture = rt;
    }

    static RenderTexture CreateCubeRt(int w, int h, int depth, int aa)
    {
        var tex = new RenderTexture(w, h, depth, RenderTextureFormat.ARGB32)
        {
            name = "HomeMenuCubeRT",
            antiAliasing = Mathf.Max(1, aa)
        };
        if (!tex.Create() || !tex.IsCreated())
        {
            tex.Release();
            Object.Destroy(tex);
            return null;
        }
        return tex;
    }

    void BuildIfNeeded()
    {
        if (built && builtVersion == ModeVersion) return;

        // 清掉可能残留的旧下落方块舞台
        if (stage != null)
            Destroy(stage.gameObject);
        for (int i = transform.childCount - 1; i >= 0; i--)
            Destroy(transform.GetChild(i).gameObject);

        cubes.Clear();
        pool.Clear();
        seeded = false;
        built = false;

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
        cubeCam.depth = -90f;
        cubeCam.allowHDR = false;
        cubeCam.allowMSAA = false;
        cubeCam.cullingMask = 1 << HomeCubeLayer;
        cubeCam.enabled = false;
        var urpCam = cubeCam.GetUniversalAdditionalCameraData();
        if (urpCam != null)
        {
            urpCam.renderType = CameraRenderType.Base;
            urpCam.renderPostProcessing = false;
            urpCam.renderShadows = false;
            urpCam.antialiasing = AntialiasingMode.None;
            urpCam.dithering = false;
        }

        BindRenderTarget();

        // Player 里 Additional Lights 可能为 0，点光会全灭；主光必须用 Directional（与加载页一致）
        var keyGo = new GameObject("KeyLight");
        keyGo.transform.SetParent(transform, false);
        keyGo.transform.localRotation = Quaternion.Euler(40f, -35f, 0f);
        var key = keyGo.AddComponent<Light>();
        key.type = LightType.Directional;
        key.intensity = 1.6f;
        key.color = Color.white;
        key.shadows = LightShadows.None;
        key.cullingMask = 1 << HomeCubeLayer;

        var fillGo = new GameObject("FillLight");
        fillGo.transform.SetParent(transform, false);
        fillGo.transform.localRotation = Quaternion.Euler(15f, 140f, 0f);
        var fill = fillGo.AddComponent<Light>();
        fill.type = LightType.Directional;
        fill.intensity = 0.55f;
        fill.color = new Color(0.6f, 0.8f, 1f);
        fill.shadows = LightShadows.None;
        fill.cullingMask = 1 << HomeCubeLayer;

        cubeShader = ResolveCubeShader();
        if (cubeShader == null)
            Debug.LogWarning("[HomeMenuCubeField] 找不到可用 Shader，首页方块不会显示");

        if (sharedCubeMat != null) Destroy(sharedCubeMat);
        sharedCubeMat = MakeSharedMat();

        for (int i = 0; i < WarmPool; i++)
            pool.Enqueue(CreateCube());

        builtVersion = ModeVersion;
        built = true;
    }

    DriftCube CreateCube()
    {
        var root = new GameObject("WireCube");
        root.transform.SetParent(stage, false);
        SetLayerRecursive(root, HomeCubeLayer);

        // 12 条细棱 → 视觉上「只有边框」，URP 比 Lines 拓扑更稳
        var rends = new List<Renderer>(12);
        const float h = 0.5f;
        Vector3[] corners =
        {
            new Vector3(-h, -h, -h), new Vector3( h, -h, -h),
            new Vector3( h,  h, -h), new Vector3(-h,  h, -h),
            new Vector3(-h, -h,  h), new Vector3( h, -h,  h),
            new Vector3( h,  h,  h), new Vector3(-h,  h,  h)
        };
        int[] edges =
        {
            0, 1, 1, 2, 2, 3, 3, 0,
            4, 5, 5, 6, 6, 7, 7, 4,
            0, 4, 1, 5, 2, 6, 3, 7
        };
        for (int i = 0; i < edges.Length; i += 2)
        {
            var edge = MakeEdge(root.transform, corners[edges[i]], corners[edges[i + 1]]);
            rends.Add(edge);
        }

        root.SetActive(false);
        return new DriftCube { t = root.transform, edgeRends = rends.ToArray(), alive = false };
    }

    Renderer MakeEdge(Transform parent, Vector3 a, Vector3 b)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = "Edge";
        go.transform.SetParent(parent, false);
        Object.Destroy(go.GetComponent<Collider>());
        SetLayerRecursive(go, HomeCubeLayer);

        Vector3 mid = (a + b) * 0.5f;
        Vector3 dir = b - a;
        float len = dir.magnitude;
        go.transform.localPosition = mid;
        go.transform.localRotation = len > 0.0001f
            ? Quaternion.LookRotation(dir.normalized, Vector3.up)
            : Quaternion.identity;
        go.transform.localScale = new Vector3(EdgeThickness, EdgeThickness, Mathf.Max(len, 0.01f));

        var rend = go.GetComponent<Renderer>();
        if (sharedCubeMat != null)
            rend.sharedMaterial = sharedCubeMat;
        rend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        rend.receiveShadows = false;
        return rend;
    }

    static Shader ResolveCubeShader()
    {
        Shader s = Shader.Find("Universal Render Pipeline/Unlit");
        if (s != null) return s;
        s = Shader.Find("Universal Render Pipeline/Simple Lit");
        if (s != null) return s;

        // 打包后 Find 可能失败；从已进包材质抠 shader
        var src = Resources.Load<Material>("Chapter2/Chapter2Block");
        if (src != null && src.shader != null) return src.shader;
        src = Resources.Load<Material>("BlockCycle/BlockCycleMetal1");
        if (src != null && src.shader != null) return src.shader;
        return Shader.Find("Sprites/Default");
    }

    Material MakeSharedMat()
    {
        if (cubeShader == null) return null;
        var mat = new Material(cubeShader) { name = "HomeMenuWireShared" };
        mat.enableInstancing = true;
        Color col = Palette[0];
        if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", col);
        if (mat.HasProperty("_Color")) mat.SetColor("_Color", col);
        if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0.2f);
        if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", 0f);
        if (mat.HasProperty("_EmissionColor"))
        {
            mat.EnableKeyword("_EMISSION");
            mat.SetColor("_EmissionColor", col * 0.55f);
        }
        return mat;
    }

    /// <summary>白屏期间强制画一帧，把 shader / RT 编译掉。</summary>
    public void WarmRender()
    {
        BuildIfNeeded();
        BindRenderTarget();
        SeedAmbientIfNeeded();
        if (cubeCam == null || rt == null || !rt.IsCreated()) return;
        cubeCam.targetTexture = rt;
        cubeCam.Render();
        if (targetImage != null)
        {
            targetImage.texture = rt;
            targetImage.enabled = true;
        }
    }

    void EnsureMpb()
    {
        if (mpb == null)
            mpb = new MaterialPropertyBlock();
    }

    void ApplyColor(DriftCube cube, Color col, float alpha = 1f)
    {
        if (cube == null || cube.edgeRends == null) return;
        EnsureMpb();
        Color c = new Color(col.r, col.g, col.b, alpha);
        for (int i = 0; i < cube.edgeRends.Length; i++)
        {
            var rend = cube.edgeRends[i];
            if (rend == null) continue;
            rend.GetPropertyBlock(mpb);
            var mat = rend.sharedMaterial;
            if (mat != null && mat.HasProperty("_BaseColor"))
                mpb.SetColor("_BaseColor", c);
            if (mat != null && mat.HasProperty("_Color"))
                mpb.SetColor("_Color", c);
            if (mat != null && mat.HasProperty("_EmissionColor"))
                mpb.SetColor("_EmissionColor", col * (0.5f * alpha));
            if (mat == null)
            {
                mpb.SetColor("_BaseColor", c);
                mpb.SetColor("_Color", c);
            }
            rend.SetPropertyBlock(mpb);
        }
    }

    void SeedAmbientIfNeeded()
    {
        if (!built || seeded) return;
        for (int i = 0; i < MaxAmbient; i++)
            SpawnAmbient();
        seeded = true;
    }

    void SpawnAmbient()
    {
        DriftCube cube = Acquire();
        if (cube == null) return;

        bool left = Random.value < 0.5f;
        float x = left
            ? Random.Range(-StageHalfW, -StageHalfW * 0.35f)
            : Random.Range(StageHalfW * 0.35f, StageHalfW);
        float y = Random.Range(-StageHalfH * 0.85f, StageHalfH * 0.9f);
        float z = Random.Range(0.5f, 2.4f);
        float size = Random.Range(0.22f, 0.42f);
        Color col = Palette[Random.Range(0, Palette.Length)];

        cube.t.gameObject.SetActive(true);
        cube.t.localPosition = new Vector3(x, y, z);
        cube.t.localRotation = Random.rotation;
        cube.t.localScale = Vector3.one * size;
        cube.size = size;
        cube.center = cube.t.localPosition;
        cube.velocity = new Vector3(
            Random.Range(-0.22f, 0.22f),
            Random.Range(-0.18f, 0.18f),
            Random.Range(-0.08f, 0.08f));
        cube.angular = Random.insideUnitSphere * Random.Range(18f, 55f);
        cube.phase = Random.Range(0f, Mathf.PI * 2f);
        cube.bobAmp = Random.Range(0.12f, 0.35f);
        cube.bobSpeed = Random.Range(0.35f, 0.85f);
        cube.temporary = false;
        cube.life = -1f;
        cube.alive = true;
        ApplyColor(cube, col, 1f);
        cubes.Add(cube);
    }

    void SpawnBurst(Vector3 localPos, int count)
    {
        for (int i = 0; i < count; i++)
        {
            DriftCube cube = Acquire();
            if (cube == null) break;

            float size = Random.Range(0.12f, 0.24f);
            Vector3 dir = Random.onUnitSphere;
            dir.z *= 0.4f;

            cube.t.gameObject.SetActive(true);
            cube.t.localPosition = localPos + dir * 0.05f;
            cube.t.localRotation = Random.rotation;
            cube.t.localScale = Vector3.one * size;
            cube.size = size;
            cube.center = localPos;
            cube.velocity = dir * Random.Range(0.6f, 1.6f);
            cube.angular = Random.insideUnitSphere * 120f;
            cube.phase = Random.value * 6.28f;
            cube.bobAmp = 0.08f;
            cube.bobSpeed = 1.2f;
            cube.temporary = true;
            cube.lifeMax = Random.Range(0.7f, 1.3f);
            cube.life = cube.lifeMax;
            cube.alive = true;
            ApplyColor(cube, Palette[Random.Range(0, Palette.Length)], 1f);
            cubes.Add(cube);
        }
    }

    DriftCube Acquire()
    {
        if (pool.Count > 0) return pool.Dequeue();
        if (cubes.Count >= MaxPool) return null;
        return CreateCube();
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
            SeedAmbientIfNeeded();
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
        float t = Time.unscaledTime;

        for (int i = cubes.Count - 1; i >= 0; i--)
        {
            var c = cubes[i];
            if (!c.alive) { cubes.RemoveAt(i); continue; }

            if (c.temporary)
            {
                c.life -= dt;
                c.velocity *= (1f - 0.35f * dt);
                c.t.localPosition += c.velocity * dt;
                c.t.Rotate(c.angular * dt, Space.Self);
                float a = Mathf.Clamp01(c.life / Mathf.Max(0.01f, c.lifeMax));
                c.t.localScale = Vector3.one * (c.size * Mathf.Lerp(0.4f, 1f, a));
                if (c.life <= 0f)
                {
                    Recycle(c);
                    cubes.RemoveAt(i);
                }
                continue;
            }

            c.center += c.velocity * dt;

            if (c.center.x < -StageHalfW || c.center.x > StageHalfW)
            {
                c.velocity.x = -c.velocity.x;
                c.center.x = Mathf.Clamp(c.center.x, -StageHalfW, StageHalfW);
            }
            if (c.center.y < -StageHalfH || c.center.y > StageHalfH)
            {
                c.velocity.y = -c.velocity.y;
                c.center.y = Mathf.Clamp(c.center.y, -StageHalfH, StageHalfH);
            }
            if (c.center.z < 0.3f || c.center.z > 2.6f)
            {
                c.velocity.z = -c.velocity.z;
                c.center.z = Mathf.Clamp(c.center.z, 0.3f, 2.6f);
            }

            if (Random.value < 0.006f)
            {
                c.velocity += new Vector3(
                    Random.Range(-0.04f, 0.04f),
                    Random.Range(-0.03f, 0.03f),
                    Random.Range(-0.02f, 0.02f));
                c.velocity = Vector3.ClampMagnitude(c.velocity, 0.32f);
            }

            float bob = Mathf.Sin(t * c.bobSpeed + c.phase) * c.bobAmp;
            c.t.localPosition = c.center + new Vector3(0f, bob, 0f);
            c.t.Rotate(c.angular * dt, Space.Self);
        }
    }

    void Recycle(DriftCube c)
    {
        c.alive = false;
        c.temporary = false;
        c.t.gameObject.SetActive(false);
        pool.Enqueue(c);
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
