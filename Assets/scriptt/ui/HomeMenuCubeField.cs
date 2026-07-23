using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 首页氛围：两侧 3D 方块下落；爆炸复用局内 BlockExplosion 同款碎块。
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
        public Color color;
        public bool alive;
    }

    struct DecorCube
    {
        public Transform t;
        public Vector3 baseLocal;
        public float phase;
        public float amp;
        public float spinY;
    }

    public static HomeMenuCubeField Instance { get; private set; }

    readonly List<FallingCube> falling = new List<FallingCube>();
    readonly List<DecorCube> decor = new List<DecorCube>();
    readonly Queue<FallingCube> fallPool = new Queue<FallingCube>();
    readonly Queue<GameObject> localFragPool = new Queue<GameObject>();

    Camera cubeCam;
    RenderTexture rt;
    Transform stage;
    Shader cubeShader;
    bool built;
    RawImage targetImage;
    float spawnAcc;
    float boomAcc;
    BlockExplosion cachedFx;

    // 对齐 HTML cube-field layout（左右堆 + 底部横排）
    static readonly float[][] DecorLayout =
    {
        // x%, y%, sizePx, colorIdx, ry, rz, delay, glow(1/0)
        new[] { 4f, 58f, 58f, 0f, 38f, -8f, 0f, 1f },
        new[] { 9f, 68f, 48f, 1f, 32f, 4f, 0.2f, 1f },
        new[] { 2f, 42f, 44f, 2f, 40f, 10f, 0.4f, 0f },
        new[] { 12f, 48f, 52f, 3f, 28f, -4f, 0.15f, 0f },
        new[] { 7f, 30f, 40f, 4f, 44f, 6f, 0.55f, 0f },
        new[] { 15f, 72f, 36f, 0f, 36f, -12f, 0.3f, 1f },
        new[] { 88f, 56f, 56f, 1f, -34f, 6f, 0.1f, 1f },
        new[] { 82f, 66f, 46f, 2f, -30f, -5f, 0.25f, 0f },
        new[] { 92f, 40f, 50f, 0f, -40f, 8f, 0.45f, 1f },
        new[] { 78f, 46f, 42f, 3f, -28f, -3f, 0.2f, 0f },
        new[] { 86f, 28f, 38f, 5f, -36f, 12f, 0.6f, 0f },
        new[] { 74f, 72f, 44f, 4f, -32f, -8f, 0.35f, 0f },
        new[] { 28f, 82f, 40f, 0f, 30f, -4f, 0.1f, 1f },
        new[] { 36f, 86f, 48f, 1f, 34f, 3f, 0.25f, 1f },
        new[] { 46f, 80f, 44f, 2f, 28f, -6f, 0.4f, 0f },
        new[] { 55f, 87f, 50f, 3f, 36f, 5f, 0.15f, 0f },
        new[] { 64f, 82f, 42f, 0f, 32f, -2f, 0.5f, 1f },
        new[] { 72f, 88f, 36f, 4f, 40f, 8f, 0.3f, 0f },
    };

    const float StageHalfW = 4.2f;
    const float SpawnY = 3.4f;
    const float GroundY = -2.8f;
    const int MaxFalling = 14;
    const float FragmentEmissionIntensity = 20f;

    public static HomeMenuCubeField Ensure(RectTransform mainRt)
    {
        var existing = Object.FindObjectOfType<HomeMenuCubeField>();
        if (existing != null)
            Object.Destroy(existing.gameObject);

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

        for (int i = 0; i < MaxFalling; i++)
            fallPool.Enqueue(CreateFalling());

        SpawnDecorCubes();

        built = true;
        if (targetImage != null)
            targetImage.texture = rt;

        TryBindExplosionFx();
    }

    void SpawnDecorCubes()
    {
        decor.Clear();
        for (int i = 0; i < DecorLayout.Length; i++)
        {
            var d = DecorLayout[i];
            float xp = d[0], yp = d[1], sizePx = d[2];
            int ci = Mathf.Clamp(Mathf.RoundToInt(d[3]), 0, Palette.Length - 1);
            float ry = d[4], rz = d[5], delay = d[6];
            bool glow = d[7] > 0.5f;

            // 屏幕百分比 → 舞台局部（中间留给菜单）
            float x = (xp / 100f - 0.5f) * StageHalfW * 2f;
            float y = (0.5f - yp / 100f) * 5.4f;
            float z = 0.35f + (i % 3) * 0.25f;
            float size = sizePx / 110f;

            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = "DecorCube_" + i;
            go.transform.SetParent(stage, false);
            Object.Destroy(go.GetComponent<Collider>());
            go.transform.localPosition = new Vector3(x, y, z);
            go.transform.localRotation = Quaternion.Euler(-28f, ry, rz);
            go.transform.localScale = Vector3.one * size;

            var rend = go.GetComponent<Renderer>();
            if (cubeShader != null)
            {
                Color col = Palette[ci];
                rend.material = MakeMat(col);
                if (glow && rend.material.HasProperty("_EmissionColor"))
                    rend.material.SetColor("_EmissionColor", col * 0.45f);
            }

            decor.Add(new DecorCube
            {
                t = go.transform,
                baseLocal = go.transform.localPosition,
                phase = delay * Mathf.PI * 2f,
                amp = 0.09f,
                spinY = (ry >= 0f ? 8f : -8f)
            });
        }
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
        if (cubeShader != null)
            rend.material = MakeMat(Palette[0]);
        return new FallingCube { t = go.transform, rend = rend, alive = false };
    }

    Material MakeMat(Color col)
    {
        var mat = new Material(cubeShader);
        if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", col);
        if (mat.HasProperty("_Color")) mat.SetColor("_Color", col);
        if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0.4f);
        if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", 0.05f);
        if (mat.HasProperty("_EmissionColor"))
        {
            mat.EnableKeyword("_EMISSION");
            mat.SetColor("_EmissionColor", col * 0.15f);
        }
        return mat;
    }

    void ApplyColor(Renderer rend, Color col)
    {
        if (rend == null) return;
        if (rend.material.HasProperty("_BaseColor"))
            rend.material.SetColor("_BaseColor", col);
        if (rend.material.HasProperty("_Color"))
            rend.material.SetColor("_Color", col);
        if (rend.material.HasProperty("_EmissionColor"))
            rend.material.SetColor("_EmissionColor", col * 0.15f);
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
        cube.color = col;
        cube.velocity = new Vector3(Random.Range(-0.075f, 0.075f), -Random.Range(0.55f, 1.1f), 0f);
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

    static void ApplyFragmentMaterial(Renderer renderer, Color color)
    {
        Material mat = renderer.material;
        Color emission = color * FragmentEmissionIntensity;
        if (mat.HasProperty("_BaseColor"))
            mat.SetColor("_BaseColor", color);
        mat.color = color;
        if (mat.HasProperty("_EmissionColor"))
        {
            mat.SetColor("_EmissionColor", emission);
            mat.EnableKeyword("_EMISSION");
        }
    }

    GameObject GetLocalFrag()
    {
        if (localFragPool.Count > 0)
        {
            var go = localFragPool.Dequeue();
            DOTween.Kill(go.transform);
            return go;
        }

        var created = GameObject.CreatePrimitive(PrimitiveType.Cube);
        created.name = "MenuBoomFrag";
        Object.Destroy(created.GetComponent<Collider>());
        if (cubeShader != null)
            created.GetComponent<Renderer>().material = MakeMat(Color.white);
        return created;
    }

    void ReturnLocalFrag(GameObject cube)
    {
        if (cube == null) return;
        DOTween.Kill(cube.transform);
        cube.SetActive(false);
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
        float t = Time.unscaledTime;

        // 静态装饰轻微上下漂 + 慢转（对齐 HTML cube-float）
        for (int i = 0; i < decor.Count; i++)
        {
            var d = decor[i];
            if (d.t == null) continue;
            float bob = Mathf.Sin(t * (Mathf.PI * 2f / 4.2f) + d.phase) * d.amp;
            d.t.localPosition = d.baseLocal + new Vector3(0f, bob, 0f);
            d.t.Rotate(0f, d.spinY * dt, 0f, Space.Self);
        }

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
            PlayGameExplosion(
                stage.TransformPoint(new Vector3(x, y, 1.2f)),
                Palette[Random.Range(0, Palette.Length)],
                0.12f,
                2);
        }

        for (int i = falling.Count - 1; i >= 0; i--)
        {
            var c = falling[i];
            if (!c.alive) { falling.RemoveAt(i); continue; }

            c.velocity.y -= 1.4f * dt;
            c.t.localPosition += c.velocity * dt;
            c.t.Rotate(c.angular * dt, Space.Self);

            if (c.t.localPosition.y <= GroundY)
            {
                if (Random.value < 0.65f)
                    PlayGameExplosion(c.t.position, c.color, Mathf.Clamp(c.size * 0.45f, 0.08f, 0.16f), 2);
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
    }
}
