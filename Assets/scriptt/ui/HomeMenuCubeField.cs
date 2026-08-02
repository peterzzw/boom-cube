using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 首页氛围：两侧 3D 方块下落；爆炸复用局内 BlockExplosion 同款碎块。
/// </summary>
public class HomeMenuCubeField : MonoBehaviour
{
    static readonly Color[] Palette = { GameUtils.UnifiedBlockColor };

    class FallingCube
    {
        public Transform t;
        public Renderer rend;
        public Vector3 velocity;
        public Vector3 angular;
        public float size;
        public Color color;
        public bool alive;
    }

    public static HomeMenuCubeField Instance { get; private set; }

    readonly List<FallingCube> falling = new List<FallingCube>();
    readonly Queue<FallingCube> fallPool = new Queue<FallingCube>();
    readonly Queue<GameObject> localFragPool = new Queue<GameObject>();
    readonly MaterialPropertyBlock mpb = new MaterialPropertyBlock();

    Camera cubeCam;
    RenderTexture rt;
    Transform stage;
    Shader cubeShader;
    Material sharedCubeMat;
    bool built;
    RawImage targetImage;
    float spawnAcc;
    BlockExplosion cachedFx;
    float explodeLocalY = -2.2f;

    const float StageHalfW = 4.2f;
    const float SpawnY = 3.4f;
    const float ExplodeScreenBottomPx = 200f;
    const float FallPlaneLocalZ = 1.2f;
    const int MaxFalling = 6;
    const int FragPoolWarm = 8;
    const float FragmentEmissionIntensity = 20f;

    public static HomeMenuCubeField Ensure(RectTransform mainRt)
    {
        // 复用已有实例，避免反复 Destroy 整棵舞台（RT/灯光/池）
        if (Instance != null)
        {
            Instance.AttachToMenu(mainRt);
            Instance.SetActive(true);
            return Instance;
        }

        var existing = Object.FindObjectOfType<HomeMenuCubeField>();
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
        Vector3 local = new Vector3(nx * StageHalfW * 0.85f, ny * 2.2f, 1.2f);
        PlayGameExplosion(stage.TransformPoint(local), Palette[Random.Range(0, Palette.Length)], 0.14f, 3);
    }

    public void AttachToMenu(RectTransform mainRt)
    {
        if (mainRt == null) return;
        BuildIfNeeded();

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
        }

        // 黑底 → world 网格 → 方块 RT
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

        targetImage = raw;
        if (rt != null)
            targetImage.texture = rt;
    }

    void Awake()
    {
        Instance = this;
    }

    void BuildIfNeeded()
    {
        if (built) return;

        transform.position = new Vector3(8000f, 8000f, 8000f);

        stage = new GameObject("CubeStage").transform;
        stage.SetParent(transform, false);
        stage.localPosition = Vector3.zero;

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
        cubeCam.depth = 50f;
        cubeCam.allowHDR = false;
        cubeCam.allowMSAA = true;
        cubeCam.cullingMask = ~0;

        int w = Mathf.Clamp(Screen.width, 640, 1920);
        int h = Mathf.Clamp(Screen.height, 360, 1080);
        rt = new RenderTexture(w, h, 16, RenderTextureFormat.ARGB32)
        {
            name = "HomeMenuCubeRT",
            antiAliasing = 2
        };
        rt.Create();
        cubeCam.targetTexture = rt;

        var keyGo = new GameObject("KeyLight");
        keyGo.transform.SetParent(transform, false);
        keyGo.transform.localPosition = new Vector3(-2.0f, 3.0f, -3.2f);
        var key = keyGo.AddComponent<Light>();
        key.type = LightType.Point;
        key.range = 20f;
        key.intensity = 2.6f;
        key.color = Color.white;
        key.shadows = LightShadows.None;

        var fillGo = new GameObject("FillLight");
        fillGo.transform.SetParent(transform, false);
        fillGo.transform.localPosition = new Vector3(2.8f, -0.5f, -2.2f);
        var fill = fillGo.AddComponent<Light>();
        fill.type = LightType.Point;
        fill.range = 16f;
        fill.intensity = 0.9f;
        fill.color = new Color(0.6f, 0.8f, 1f);
        fill.shadows = LightShadows.None;

        cubeShader = Shader.Find("Universal Render Pipeline/Lit");
        if (cubeShader == null) cubeShader = Shader.Find("Universal Render Pipeline/Simple Lit");
        if (cubeShader == null) cubeShader = Shader.Find("Standard");
        if (cubeShader == null) cubeShader = Shader.Find("Universal Render Pipeline/Unlit");

        sharedCubeMat = MakeSharedMat();

        for (int i = 0; i < MaxFalling; i++)
            fallPool.Enqueue(CreateFalling());
        for (int i = 0; i < FragPoolWarm; i++)
            localFragPool.Enqueue(CreateLocalFrag());

        RecalcExplodeHeight();

        built = true;
        if (targetImage != null)
            targetImage.texture = rt;

        TryBindExplosionFx();
    }

    /// <summary>把「距屏幕底边 200px」换成舞台局部 Y，避免 viewport 抖动导致半空就炸。</summary>
    void RecalcExplodeHeight()
    {
        if (cubeCam == null || stage == null) return;
        float vpY = ExplodeScreenBottomPx / Mathf.Max(1f, Screen.height);
        float dist = Mathf.Abs(cubeCam.transform.localPosition.z - FallPlaneLocalZ);
        Vector3 world = cubeCam.ViewportToWorldPoint(new Vector3(0.5f, vpY, dist));
        explodeLocalY = stage.InverseTransformPoint(world).y;
    }

    void TryBindExplosionFx()
    {
        if (cachedFx != null) return;
        cachedFx = Object.FindObjectOfType<BlockExplosion>(true);
        if (cachedFx != null)
        {
            if (!cachedFx.gameObject.activeSelf)
                cachedFx.gameObject.SetActive(true);
            cachedFx.WarmUp(BlockExplosion.DefaultPoolSize);
        }
    }

    FallingCube CreateFalling()
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = "FallCube";
        go.transform.SetParent(stage, false);
        Object.Destroy(go.GetComponent<Collider>());
        go.SetActive(false);
        var rend = go.GetComponent<Renderer>();
        if (sharedCubeMat != null)
            rend.sharedMaterial = sharedCubeMat;
        return new FallingCube { t = go.transform, rend = rend, alive = false };
    }

    Material MakeSharedMat()
    {
        if (cubeShader == null) return null;
        var mat = new Material(cubeShader) { name = "HomeMenuCubeShared" };
        Color col = Palette[0];
        if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", col);
        if (mat.HasProperty("_Color")) mat.SetColor("_Color", col);
        if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0.42f);
        if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", 0.02f);
        if (mat.HasProperty("_EmissionColor"))
        {
            mat.EnableKeyword("_EMISSION");
            mat.SetColor("_EmissionColor", col * GameUtils.BlockRimEmissionScale);
        }
        return mat;
    }

    void ApplyColor(Renderer rend, Color col)
    {
        if (rend == null) return;
        // 用 MPB，避免 .material 每次实例化泄漏
        rend.GetPropertyBlock(mpb);
        if (rend.sharedMaterial != null && rend.sharedMaterial.HasProperty("_BaseColor"))
            mpb.SetColor("_BaseColor", col);
        if (rend.sharedMaterial != null && rend.sharedMaterial.HasProperty("_Color"))
            mpb.SetColor("_Color", col);
        if (rend.sharedMaterial != null && rend.sharedMaterial.HasProperty("_EmissionColor"))
            mpb.SetColor("_EmissionColor", col * GameUtils.BlockRimEmissionScale);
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
        float z = FallPlaneLocalZ + Random.Range(-0.3f, 0.5f);
        float size = Random.Range(0.16f, 0.32f);
        Color col = Palette[Random.Range(0, Palette.Length)];

        cube.t.gameObject.SetActive(true);
        cube.t.localPosition = new Vector3(x, SpawnY, z);
        cube.t.localRotation = Random.rotation;
        cube.t.localScale = Vector3.one * size;
        cube.size = size;
        cube.color = col;
        cube.velocity = new Vector3(Random.Range(-0.01875f, 0.01875f), -Random.Range(0.1375f, 0.275f), 0f);
        cube.angular = Random.insideUnitSphere * 180f;
        cube.alive = true;
        ApplyColor(cube.rend, col);
        falling.Add(cube);
    }

    void PlayGameExplosion(Vector3 worldPos, Color color, float fragSize, int blockCount = 2)
    {
        TryBindExplosionFx();
        if (cachedFx != null && cachedFx.cubePrefab != null)
        {
            cachedFx.ExplodeAtPosition(
                worldPos,
                color,
                4f,
                blockCount,
                fragSize,
                applyLegacyOffset: false,
                useAtmosphereTint: true,
                unscaledTime: true);
            return;
        }

        // 局内控制器未就绪时：同款 2^n 碎块 + DOTween，挂在舞台里给 RT 相机看
        PlayLocalGameStyleExplosion(worldPos, color, fragSize, blockCount);
    }

    void PlayLocalGameStyleExplosion(Vector3 worldPos, Color color, float blockSize, int blockCount)
    {
        Color fragmentColor = AtmosphereLightCycle.GetCurrentLightColor(color);
        Vector3 offset = new Vector3(blockCount - 1, blockCount - 1, blockCount - 1) * 0.5f * blockSize;
        float crackMin = Mathf.Max(0.08f, blockSize * 0.4f);
        float crackMax = Mathf.Max(crackMin + 0.05f, blockSize * 0.8f);

        for (int x = 0; x < blockCount; x++)
        {
            for (int y = 0; y < blockCount; y++)
            {
                for (int z = 0; z < blockCount; z++)
                {
                    Vector3 spawnPos = worldPos + new Vector3(x, y, z) * blockSize - offset;
                    GameObject cube = GetLocalFrag();
                    cube.transform.SetParent(stage, true);
                    cube.transform.position = spawnPos;
                    cube.transform.rotation = Quaternion.identity;
                    cube.transform.localScale = Vector3.one * blockSize;
                    cube.SetActive(true);

                    var rend = cube.GetComponent<Renderer>();
                    if (rend != null)
                        ApplyFragmentMaterial(rend, fragmentColor);

                    Vector3 direction = (cube.transform.position - worldPos);
                    if (direction.sqrMagnitude < 0.0001f)
                        direction = Random.onUnitSphere;
                    direction.Normalize();
                    Vector3 crackTarget = cube.transform.position + direction * Random.Range(crackMin, crackMax);

                    Sequence sequence = DOTween.Sequence().SetUpdate(true);
                    sequence.Append(cube.transform.DOMove(crackTarget, 1f).SetEase(Ease.OutSine).SetUpdate(true));
                    sequence.Join(cube.transform.DOScale(Vector3.zero, 1f).SetEase(Ease.InSine).SetUpdate(true));
                    sequence.Join(cube.transform.DORotate(new Vector3(
                        Random.Range(10, 45),
                        Random.Range(10, 45),
                        Random.Range(10, 45)
                    ), 1f, RotateMode.LocalAxisAdd).SetUpdate(true));
                    sequence.OnComplete(() => ReturnLocalFrag(cube));
                }
            }
        }
    }

    void ApplyFragmentMaterial(Renderer renderer, Color color)
    {
        if (renderer == null) return;
        renderer.GetPropertyBlock(mpb);
        if (renderer.sharedMaterial != null && renderer.sharedMaterial.HasProperty("_BaseColor"))
            mpb.SetColor("_BaseColor", color);
        if (renderer.sharedMaterial != null && renderer.sharedMaterial.HasProperty("_Color"))
            mpb.SetColor("_Color", color);
        if (renderer.sharedMaterial != null && renderer.sharedMaterial.HasProperty("_EmissionColor"))
            mpb.SetColor("_EmissionColor", color * FragmentEmissionIntensity);
        renderer.SetPropertyBlock(mpb);
    }

    GameObject CreateLocalFrag()
    {
        var created = GameObject.CreatePrimitive(PrimitiveType.Cube);
        created.name = "MenuBoomFrag";
        Object.Destroy(created.GetComponent<Collider>());
        if (sharedCubeMat != null)
            created.GetComponent<Renderer>().sharedMaterial = sharedCubeMat;
        created.SetActive(false);
        return created;
    }

    GameObject GetLocalFrag()
    {
        if (localFragPool.Count > 0)
        {
            var go = localFragPool.Dequeue();
            DOTween.Kill(go.transform);
            return go;
        }

        return CreateLocalFrag();
    }

    void ReturnLocalFrag(GameObject cube)
    {
        if (cube == null) return;
        DOTween.Kill(cube.transform);
        cube.SetActive(false);
        if (stage != null)
            cube.transform.SetParent(stage, false);
        localFragPool.Enqueue(cube);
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

        if (cubeCam != null) cubeCam.enabled = show;
        if (targetImage != null) targetImage.enabled = show;
        if (!show) return;

        float dt = Time.unscaledDeltaTime;

        spawnAcc += dt;
        if (spawnAcc > 0.9f)
        {
            spawnAcc = 0f;
            SpawnFalling();
        }

        for (int i = falling.Count - 1; i >= 0; i--)
        {
            var c = falling[i];
            if (!c.alive) { falling.RemoveAt(i); continue; }

            c.velocity.y -= 0.35f * dt;
            c.t.localPosition += c.velocity * dt;
            c.t.Rotate(c.angular * dt, Space.Self);

            // 统一落到距底边约 200px 的高度再炸（不再有定时半空爆炸）
            if (c.t.localPosition.y <= explodeLocalY)
            {
                Vector3 boomPos = c.t.position;
                boomPos.y = stage.TransformPoint(new Vector3(0f, explodeLocalY, FallPlaneLocalZ)).y;
                PlayGameExplosion(boomPos, c.color, Mathf.Clamp(c.size * 0.45f, 0.08f, 0.16f), 2);
                RecycleFalling(c);
                falling.RemoveAt(i);
            }
        }
    }

    void RecycleFalling(FallingCube c)
    {
        c.alive = false;
        c.t.gameObject.SetActive(false);
        fallPool.Enqueue(c);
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
}
