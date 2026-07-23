using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 主菜单两侧 / 底部漂浮 3D 方块，视觉对齐 demo/index.html 的 cube-field。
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

    struct CubeItem
    {
        public Transform t;
        public Vector3 basePos;
        public float phase;
        public float amp;
        public float spin;
    }

    readonly List<CubeItem> items = new List<CubeItem>();
    Transform cam;
    bool built;
    bool activeVisual = true;

    public void SetActive(bool on)
    {
        activeVisual = on;
        gameObject.SetActive(on);
    }

    void Start()
    {
        BuildIfNeeded();
    }

    void OnEnable()
    {
        BuildIfNeeded();
    }

    void BuildIfNeeded()
    {
        if (built) return;
        cam = Camera.main != null ? Camera.main.transform : null;
        if (cam == null) return;

        transform.SetParent(null);
        DontDestroyOnLoad(gameObject);

        // 相对摄像机前方左右两侧 + 下方，不挡中间菜单
        var specs = new (Vector3 local, float scale, int color, Vector3 euler)[]
        {
            (new Vector3(-3.2f, -0.4f, 7.5f), 0.55f, 0, new Vector3(-20f, 35f, -8f)),
            (new Vector3(-3.8f, -1.2f, 8.2f), 0.42f, 1, new Vector3(-18f, 28f, 4f)),
            (new Vector3(-2.6f, 0.8f, 8.0f), 0.38f, 2, new Vector3(-22f, 40f, 10f)),
            (new Vector3(-3.5f, 1.6f, 9.0f), 0.32f, 3, new Vector3(-16f, 32f, -6f)),
            (new Vector3(3.2f, -0.3f, 7.5f), 0.52f, 1, new Vector3(-20f, -34f, 6f)),
            (new Vector3(3.7f, -1.1f, 8.3f), 0.4f, 0, new Vector3(-18f, -30f, -5f)),
            (new Vector3(2.7f, 0.9f, 8.1f), 0.36f, 2, new Vector3(-22f, -38f, 8f)),
            (new Vector3(3.4f, 1.7f, 9.1f), 0.3f, 4, new Vector3(-15f, -36f, 12f)),
            (new Vector3(-1.2f, -2.2f, 7.0f), 0.34f, 0, new Vector3(-25f, 28f, -4f)),
            (new Vector3(0.2f, -2.35f, 7.2f), 0.4f, 1, new Vector3(-25f, 32f, 3f)),
            (new Vector3(1.4f, -2.15f, 7.1f), 0.36f, 2, new Vector3(-25f, 36f, -5f)),
            (new Vector3(-0.6f, -1.85f, 7.8f), 0.28f, 3, new Vector3(-22f, 30f, 8f)),
        };

        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null) shader = Shader.Find("Universal Render Pipeline/Unlit");
        if (shader == null) shader = Shader.Find("Standard");
        if (shader == null) shader = Shader.Find("Unlit/Color");

        for (int i = 0; i < specs.Length; i++)
        {
            var s = specs[i];
            var cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
            cube.name = "HomeCube_" + i;
            cube.transform.SetParent(transform, false);
            Object.Destroy(cube.GetComponent<Collider>());

            var rend = cube.GetComponent<Renderer>();
            if (rend != null && shader != null)
            {
                var mat = new Material(shader);
                Color col = Palette[s.color % Palette.Length];
                if (mat.HasProperty("_BaseColor"))
                    mat.SetColor("_BaseColor", col);
                if (mat.HasProperty("_Color"))
                    mat.SetColor("_Color", col);
                if (mat.HasProperty("_EmissionColor"))
                {
                    mat.EnableKeyword("_EMISSION");
                    mat.SetColor("_EmissionColor", col * 0.35f);
                }
                rend.material = mat;
            }

            items.Add(new CubeItem
            {
                t = cube.transform,
                basePos = s.local,
                phase = i * 0.37f,
                amp = 0.08f + (i % 3) * 0.03f,
                spin = 8f + (i % 4) * 3f
            });

            cube.transform.localScale = Vector3.one * s.scale;
            cube.transform.localEulerAngles = s.euler;
        }

        built = true;
        FollowCamera(true);
    }

    void LateUpdate()
    {
        if (!activeVisual || !built) return;
        if (cam == null)
        {
            if (Camera.main != null) cam = Camera.main.transform;
            else return;
        }

        FollowCamera(false);

        float t = Time.unscaledTime;
        for (int i = 0; i < items.Count; i++)
        {
            var it = items[i];
            if (it.t == null) continue;
            Vector3 worldBase = cam.TransformPoint(it.basePos);
            float y = Mathf.Sin(t * 1.1f + it.phase) * it.amp;
            it.t.position = worldBase + cam.up * y;
            it.t.Rotate(cam.up, it.spin * Time.unscaledDeltaTime, Space.World);
        }
    }

    void FollowCamera(bool force)
    {
        if (cam == null) return;
        // 只作为容器；方块用摄像机本地坐标摆放
        if (force)
            transform.position = cam.position;
    }
}
