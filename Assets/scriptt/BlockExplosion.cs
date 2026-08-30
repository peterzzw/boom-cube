using UnityEngine;

using DG.Tweening;

using UnityEngine.UI;

using System.Collections.Generic;



public class BlockExplosion : MonoBehaviour

{

    public GameObject scorePrefab;

    public  MoreCube moreCubeobj;

    public GameObject cubePrefab;              // 小方块预制体

    public GameObject targetFlyObj1;              // 

    public GameObject targetFlyObj2;

    public GameObject targetFlyObj3;

    public GameObject targetFlyObj4;

    public List<GameObject> cutCubes = new List<GameObject>();

    public RectTransform scoreUI;              // 分数 UI 目标位置

    public Camera targetCamera;                // 摄像机



    public const int DefaultPoolSize = 128;



    private int blockCount = 2;                // 每条边的小方块数量（2x2x2）

    private float blockSize = .5f;            // 小方块的尺寸（拼成完整大方块）

    private int cubeCout = 0;

    private Queue<GameObject> cubePool = new Queue<GameObject>(); // 对象池

    private bool initialized;



    void Awake()

    {

        EnsureInitialized();

    }



    public void WarmUp(int count = DefaultPoolSize)

    {

        EnsureInitialized();

        if (cubePrefab == null)

            return;

        while (cubePool.Count < count)

        {

            GameObject cube = CreatePooledCube();

            cube.SetActive(false);

            cubePool.Enqueue(cube);

        }

    }



    GameObject CreatePooledCube()

    {

        GameObject cube = Instantiate(cubePrefab);

        cube.transform.localScale = Vector3.one * blockSize;

        return cube;

    }



    void EnsureInitialized()

    {

        if (initialized)

            return;

        initialized = true;

        if (cutCubes.Count == 0)

        {

            if (targetFlyObj1 != null) cutCubes.Add(targetFlyObj1);

            if (targetFlyObj2 != null) cutCubes.Add(targetFlyObj2);

            if (targetFlyObj3 != null) cutCubes.Add(targetFlyObj3);

            if (targetFlyObj4 != null) cutCubes.Add(targetFlyObj4);

        }

        if (targetCamera == null)

            targetCamera = Camera.main;

    }

    void ShowScore(Vector3 pos, int score, Color color)

    {

        GameObject go = Instantiate(scorePrefab, pos + Vector3.up * 0.5f, Quaternion.identity);



        WorldScoreText text = go.GetComponent<WorldScoreText>();

        text.Init(score, color);

    }

    public void ExplodeAtPosition(Vector3 position, Color fircolor, float length = 4f, int blockCount = 2, float blockSize = .5f)
    {
        // 消行爆炸默认保留传入的方块色，不用灯光色盖掉（灯光常是白的）
        ExplodeAtPosition(position, fircolor, length, blockCount, blockSize, applyLegacyOffset: true, useAtmosphereTint: false, unscaledTime: false);
    }

    public void ExplodeAtPosition(Vector3 position, Color fircolor, float length, float emissionIntensity)
    {
        ExplodeAtPosition(position, fircolor, length, emissionIntensity, 0.5f, 1f);
    }

    public void ExplodeAtPosition(Vector3 position, Color fircolor, float length, float emissionIntensity, float fragmentSize, float duration)
    {
        float size = fragmentSize > 0.01f ? fragmentSize : 0.5f;
        float dur = duration > 0.01f ? duration : 1f;
        ExplodeAtPosition(position, fircolor, length, 2, size, true, false, false, emissionIntensity, dur);
    }

    /// <param name="applyLegacyOffset">消行路径需要的格子居中偏移；菜单等自由坐标传 false。</param>
    /// <param name="useAtmosphereTint">是否用氛围灯改色；菜单装饰可关，保留传入色。</param>
    public void ExplodeAtPosition(
        Vector3 position,
        Color fircolor,
        float length,
        int blockCount,
        float blockSize,
        bool applyLegacyOffset,
        bool useAtmosphereTint,
        bool unscaledTime,
        float emissionIntensity = -1f,
        float duration = 1f)
    {
        EnsureInitialized();

        if (emissionIntensity < 0f)
            emissionIntensity = FragmentEmissionIntensity;

        if (applyLegacyOffset)
        {
            position.y += 1f;
            position.x -= 0.5f;
            position.z -= 0.5f;
        }

        if (cubePrefab == null)
        {
            Debug.LogError("cubePrefab 未赋值！");
            return;
        }

        Color fragmentColor = useAtmosphereTint
            ? AtmosphereLightCycle.GetCurrentLightColor(fircolor)
            : fircolor;
        Vector3 offset = new Vector3(blockCount - 1, blockCount - 1, blockCount - 1) * 0.5f * blockSize;
        // 碎片外扩距离随尺寸缩放，菜单小方块也能看清炸开
        float crackMin = Mathf.Max(0.08f, blockSize * 0.4f);
        float crackMax = Mathf.Max(crackMin + 0.05f, blockSize * 0.8f);

        for (int x = 0; x < blockCount; x++)
        {
            for (int y = 0; y < blockCount; y++)
            {
                for (int z = 0; z < blockCount; z++)
                {
                    cubeCout++;

                    Vector3 spawnPos = position + new Vector3(x, y, z) * blockSize - offset;
                    GameObject cube = GetCubeFromPool(spawnPos);
                    if (cube == null)
                        continue;

                    cube.transform.localScale = Vector3.one * blockSize;

                    Renderer renderer = cube.GetComponent<Renderer>();
                    if (renderer != null)
                        ApplyFragmentMaterial(renderer, fragmentColor, emissionIntensity);

                    Vector3 direction = (cube.transform.position - position);
                    if (direction.sqrMagnitude < 0.0001f)
                        direction = Random.onUnitSphere;
                    direction.Normalize();
                    Vector3 crackTarget = cube.transform.position + direction * Random.Range(crackMin, crackMax);

                    float animDuration = duration > 0.01f ? duration : 1f;
                    Sequence sequence = DOTween.Sequence();
                    sequence.SetUpdate(unscaledTime);
                    sequence.Append(cube.transform.DOMove(crackTarget, animDuration).SetEase(Ease.OutSine).SetUpdate(unscaledTime));
                    sequence.Join(cube.transform.DOScale(Vector3.zero, animDuration).SetEase(Ease.InSine).SetUpdate(unscaledTime));
                    sequence.Join(cube.transform.DORotate(new Vector3(
                        Random.Range(10, 45),
                        Random.Range(10, 45),
                        Random.Range(10, 45)
                    ), animDuration, RotateMode.LocalAxisAdd).SetUpdate(unscaledTime));
                    sequence.OnComplete(() =>
                    {
                        cubeCout--;
                        ReturnCubeToPool(cube);
                    });
                }
            }
        }
    }

    const float FragmentEmissionIntensity = 20f;

    static void ApplyFragmentMaterial(Renderer renderer, Color color, float emissionIntensity = -1f)
    {
        Material mat = renderer.material;
        Color baseColor = color;
        baseColor.a = 1f;
        float intensity = emissionIntensity > 0f ? emissionIntensity : FragmentEmissionIntensity;
        Color emission = baseColor * intensity;

        if (mat.HasProperty("_BaseColor"))
            mat.SetColor("_BaseColor", baseColor);
        if (mat.HasProperty("_Color"))
            mat.SetColor("_Color", baseColor);
        mat.color = baseColor;

        if (mat.HasProperty("_EmissionColor"))
        {
            mat.EnableKeyword("_EMISSION");
            mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            mat.SetColor("_EmissionColor", emission);
        }
    }



    GameObject GetCubeFromPool(Vector3 position)

    {

        GameObject cube;

        if (cubePool.Count > 0)

        {

            cube = cubePool.Dequeue();

        }

        else

        {

            cube = CreatePooledCube();

        }



        DOTween.Kill(cube.transform);

        cube.transform.position = position;

        cube.transform.rotation = Quaternion.identity;

        cube.transform.localScale = Vector3.one * blockSize;

        cube.SetActive(true);

        // 留在世界空间：不要挂 cMain/相机，否则转视角或镜头推近会跟着跑
        cube.transform.SetParent(null, worldPositionStays: true);

        return cube;

    }



    void ReturnCubeToPool(GameObject cube)

    {

        if (cube == null)

            return;

        DOTween.Kill(cube.transform);

        cube.SetActive(false);

        cubePool.Enqueue(cube);

    }

}


