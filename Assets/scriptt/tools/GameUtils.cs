using UnityEngine;
using UnityEngine.Rendering;
using System.Collections;
using System.Linq;
using System.Collections.Generic;
using System.Threading.Tasks;
using DG.Tweening;
public class BlockSpawnData
{
    public Vector3Int pos;

    public BlockColorType color;
}
public static class GameUtils
{
    public const string BlockVisualNodeName = "Cube1";
    private const string LegacyBlockVisualNodeName = "boom-temp";
    private static readonly string[] BoomVisualNodeNames = { "boom", "boom1" };

    public static List<Vector3> points = new List<Vector3>();
    private class VertexData
    {
        public Vector3 originalPos; 
        public Vector3 worldPos;
    }
    // 例子：根据坐标计算得分
    public static int CalculateScore(int refValue)
    {

        switch (refValue)
        {
            case 0:
            case 1:
                return 5;
            case 2:
            case -1:
                return 4;
            case 3:
            case -2:
                return 3;
            case 4:
            case -3:
                return 2;
            case 5:
            case -4:
                return 1;
            default:
                return 0;
        }
    }
    /// <summary>局内统一外观色（初始即为白色）。</summary>
    public static readonly Color UnifiedBlockColor = new Color(0.92f, 0.92f, 0.94f);

    /// <summary>首次消除后的全局色（白色，与初始一致）。</summary>
    public static readonly Color PostClearGrayColor = new Color(0.92f, 0.92f, 0.94f);

    /// <summary>为 true 时新建/重上色方块一律用灰色。</summary>
    public static bool ForceGrayBlocks;

    /// <summary>装饰/氛围可用；局内玩法方块请用 GetActivePlayColor()。</summary>
    public static readonly Color[] CyberPalette =
    {
        UnifiedBlockColor,
        new Color(0f, 0.94f, 1f),
        new Color(1f, 0.92f, 0.08f),
        new Color(1f, 0.28f, 0.42f),
        new Color(0.62f, 0.28f, 1f),
        Color.white
    };

    public static Color GetActivePlayColor()
    {
        return ForceGrayBlocks ? PostClearGrayColor : UnifiedBlockColor;
    }

    public static Color GetColor(BlockColorType type)
    {
        return GetActivePlayColor();
    }

    /// <summary>消除后是否刷成统一白色。</summary>
    public static bool PostClearRecolorEnabled = true;

    /// <summary>开启灰色/白色模式，并把场上已有方块全部刷色。</summary>
    public static void EnablePostClearGray(IEnumerable<GameObject> blocks)
    {
        if (!PostClearRecolorEnabled) return;
        ForceGrayBlocks = true;
        RecolorAllTrackedBlocks(blocks);
    }

    /// <summary>刷色玩家控制器里所有相关列表。</summary>
    public static void EnablePostClearGrayFromPlayer(PlayerController pc)
    {
        if (!PostClearRecolorEnabled) return;
        ForceGrayBlocks = true;
        var set = new HashSet<GameObject>();
        if (pc != null)
        {
            AddRangeUnique(set, pc.blocks);
            AddRangeUnique(set, pc.clones);
        }
        AddRangeUnique(set, PlayerController.AllBlocks);
        RecolorAllTrackedBlocks(set);
    }

    static void AddRangeUnique(HashSet<GameObject> set, IEnumerable<GameObject> src)
    {
        if (src == null || set == null) return;
        foreach (GameObject go in src)
        {
            if (go != null)
                set.Add(go);
        }
    }

    static void RecolorAllTrackedBlocks(IEnumerable<GameObject> blocks)
    {
        Color gray = PostClearGrayColor;
        if (blocks == null) return;
        foreach (GameObject block in blocks)
        {
            if (block == null || !block.activeInHierarchy) continue;
            KillBlockColorTweens(block.transform);
            SetBlockVisualColor(block.transform, gray);
            // 灰色块要吃光、接阴影，体积感才出得来
            SetBlockShadowCasting(block.transform, true);
        }
    }
    public static BlockColorType GetRandomType(BlockColorType[] types, float[] probabilities)
    {
        if (types.Length != probabilities.Length || types.Length == 0)
        {
            Debug.LogError("类型和概率数组不匹配！");
            return BlockColorType.Red;
        }

        float total = 0f;

        // 计算总概率
        for (int i = 0; i < probabilities.Length; i++)
        {
            total += probabilities[i];
        }

        float rand = Random.value * total;

        // 按权重选择
        for (int i = 0; i < types.Length; i++)
        {
            if (rand < probabilities[i])
            {
                return types[i];
            }
            rand -= probabilities[i];
        }

        return types[0]; // 理论不会走到这里
    }
    public static BlockColorType[] ConvertTypes(string[] typeNames)
    {
        BlockColorType[] result = new BlockColorType[typeNames.Length];

        for (int i = 0; i < typeNames.Length; i++)
        {
            if (System.Enum.TryParse(typeNames[i], out BlockColorType type))
            {
                result[i] = type;
            }
            else
            {
                Debug.LogError("未知颜色类型: " + typeNames[i]);
                result[i] = BlockColorType.Red;
            }
        }

        return result;
    }
    public static int? GetCommonXorZ(List<GameObject> blocks)
    {
        if (blocks == null || blocks.Count == 0) return null;

        // 先判断是否是 z 值一致
        float firstZ = blocks[0].transform.position.z;
        bool allSameZ = blocks.TrueForAll(b => Mathf.Approximately(b.transform.position.z, firstZ));
        if (allSameZ)
            return Mathf.RoundToInt(firstZ);

        // 再判断是否是 x 值一致
        float firstX = blocks[0].transform.position.x;
        bool allSameX = blocks.TrueForAll(b => Mathf.Approximately(b.transform.position.x, firstX));
        if (allSameX)
            return Mathf.RoundToInt(firstX);

        return 0; // 不在同一行或列
    }
    // 例子：四舍五入 float 转 int
    public static int RoundToInt(float value)
    {
        return Mathf.RoundToInt(value);
    }

    // 例子：统一播放音效（如果你有 AudioManager 的话）
    public static void PlaySound(AudioClip clip, Vector3 position)
    {
        if (clip != null)
        {
            AudioSource.PlayClipAtPoint(clip, position);
        }
    }
    public static List<GameObject> GetFloatingBlocks(List<GameObject> blocks, float yMin)
    {
        List<GameObject> floatingBlocks = new List<GameObject>();

        foreach (GameObject block in blocks)
        {
            Vector3 pos = block.transform.position;

            // 跳过低于 yMin 的方块
            if (pos.y <= yMin)
                continue;

            bool hasSupport = false;

            foreach (GameObject other in blocks)
            {
                if (other == block) continue;
                Vector3 otherPos = other.transform.position;

                // 判断是否正下方有方块
                if (Mathf.Approximately(otherPos.x, pos.x) &&
                    Mathf.Approximately(otherPos.z, pos.z) &&
                    Mathf.Approximately(otherPos.y, pos.y - 1))
                {
                    hasSupport = true;
                    break;
                }
            }

            // 如果没有支撑方块，则是悬空的
            if (!hasSupport)
            {
                floatingBlocks.Add(block);
            }
        }

        return floatingBlocks;
    }
    public static bool isComte(Vector3 clonePosition,List<GameObject> blocks){
        foreach (GameObject block in blocks){
            Vector3 blockPosition = block.transform.position;
            if (System.Math.Round(blockPosition.x) == System.Math.Round(clonePosition.x) && blockPosition.z == clonePosition.z && System.Math.Round(clonePosition.y) == System.Math.Round(blockPosition.y)){
                return true;
            }
        }
        return false;
    }
    public static int GetRandom123(float p1, float p2, float p3)
    {
        float total = p1 + p2 + p3;
        float rand = Random.value * total;

        if (rand < p1)
            return 1;
        else if (rand < p1 + p2)
            return 2;
        else
            return 3;
    }
    public static void SmashBlocks(List<GameObject> blocks, float height = 1f)
    {
        foreach (var b in blocks)
        {
            if (b == null) continue;

            Transform t = b.transform;

            Vector3 startPos = t.position;
            Vector3 upPos = startPos + Vector3.up * height;

            Sequence seq = DOTween.Sequence();

            seq.Append(t.DOMove(upPos, 0.15f)
                .SetEase(Ease.OutQuad));   // 蓄力

            seq.Append(t.DOMove(startPos, 0.07f)
                .SetEase(Ease.InQuad));    // 猛砸
        }
    }
    public static List<List<Vector3>> cubeCombox(){
        return new List<List<Vector3>> {
            new List<Vector3> { new Vector3(0, 0, 0), new Vector3(0, 0, 0), new Vector3(0, 0, 0), new Vector3(0, 0, 0) },
            new List<Vector3> { new Vector3(0, 0, 0), new Vector3(0, 0, 0), new Vector3(0, 0, 0), new Vector3(0, 0, 0) },
            new List<Vector3> { new Vector3(0, 0, 0), new Vector3(0, 0, 0), new Vector3(0, 0, 0), new Vector3(0, 0, 0) },
            new List<Vector3> { new Vector3(0, 0, 0), new Vector3(0, 0, 0), new Vector3(0, 0, 0), new Vector3(0, 0, 0) }
        };
    }
    public static float GetHighestY(List<GameObject> cubes)
    {
        if (cubes == null || cubes.Count == 0) return float.MinValue;

        float maxY = float.MinValue;

        foreach (GameObject cube in cubes)
        {
            float y = cube.transform.position.y;
            if (y > maxY)
            {
                maxY = y;
            }
        }

        return maxY;
    }
    public static List<GameObject> GetHighestBlocks(List<GameObject> allBlocks)
    {
        List<GameObject> result = new List<GameObject>();

        // 暂存组的信息
        List<Vector2Int> seenPositions = new List<Vector2Int>();

        foreach (GameObject block in allBlocks)
        {
            Vector3 pos = block.transform.position;
            Vector2Int key = new Vector2Int(Mathf.RoundToInt(pos.x), Mathf.RoundToInt(pos.z));

            // 如果这个 (x,z) 没记录过
            if (!seenPositions.Contains(key))
            {
                // 找出所有在这个 (x,z) 的块
                GameObject highest = block;

                foreach (GameObject b in allBlocks)
                {
                    Vector3 otherPos = b.transform.position;
                    if (Mathf.RoundToInt(otherPos.x) == key.x && Mathf.RoundToInt(otherPos.z) == key.y)
                    {
                        if (otherPos.y > highest.transform.position.y)
                            highest = b;
                    }
                }

                result.Add(highest);
                seenPositions.Add(key);
            }
        }

        return result;
    }
    public  static List<Vector3> GenerateRandomUniquePositions(int count)
    {
    // 1. 生成所有可用的合法位置
        List<Vector3> allPositions = new List<Vector3>();

        for (int x = -4; x <= 5; x++)
        {
            for (int z = -4; z <= 5; z++)
            {
                for (int y = 1; y <= 8; y++)
                {
                    allPositions.Add(new Vector3(x, y, z));
                }
            }
        }

        // 2. 判断数量是否足够
        if (count > allPositions.Count)
        {
            Debug.LogError("请求的位置数量超出了可用位置总数！");
            return null;
        }

        // 3. 打乱位置列表
        ShuffleList(allPositions);

        // 4. 取前 count 个作为返回值
        return allPositions.GetRange(0, count);
    }
    public static void ShowOnlyChild(Transform parent, string childNameToShow)
    {
        for (int i = 0; i < parent.childCount; i++)
        {
            Transform child = parent.GetChild(i);
            bool show = child.name == childNameToShow;
            child.gameObject.SetActive(show);
        }
    }

    public static Transform GetBlockVisualRoot(Transform blockRoot)
    {
        if (blockRoot == null)
            return null;

        Transform visual = blockRoot.Find(BlockVisualNodeName);
        if (visual != null)
            return visual;

        return blockRoot.Find(LegacyBlockVisualNodeName);
    }

    public static void ShowBlockVisual(Transform blockRoot)
    {
        Transform visual = GetBlockVisualRoot(blockRoot);
        if (visual == null)
            return;

        ShowOnlyChild(blockRoot, visual.name);
    }

    public static Transform GetBoomVisualRoot(Transform blockRoot)
    {
        if (blockRoot == null)
            return null;

        foreach (string name in BoomVisualNodeNames)
        {
            Transform boom = blockRoot.Find(name);
            if (boom != null)
                return boom;
        }

        for (int i = 0; i < blockRoot.childCount; i++)
        {
            Transform child = blockRoot.GetChild(i);
            if (child.name.StartsWith("boom", System.StringComparison.OrdinalIgnoreCase))
                return child;
        }

        return null;
    }

    public static void ShowBoomVisual(Transform blockRoot)
    {
        if (blockRoot == null)
            return;

        Transform visual = GetBlockVisualRoot(blockRoot);
        Transform boom = GetBoomVisualRoot(blockRoot);
        if (visual != null)
            visual.gameObject.SetActive(false);
        if (boom != null)
            boom.gameObject.SetActive(true);
        else if (visual != null)
            visual.gameObject.SetActive(true);
    }

    public static Renderer[] GetBlockVisualRenderers(Transform blockRoot)
    {
        Transform visual = GetBlockVisualRoot(blockRoot);
        if (visual == null)
            return System.Array.Empty<Renderer>();

        return visual.GetComponentsInChildren<Renderer>(true);
    }

    public static void SetBlockVisualColor(Transform blockRoot, Color color)
    {
        if (blockRoot == null)
            return;

        float rim = ForceGrayBlocks ? GrayRimEmissionScale : BlockRimEmissionScale;
        Color emission = color * rim;
        foreach (Renderer renderer in GetBlockVisualRenderers(blockRoot))
        {
            if (renderer == null)
                continue;
            Material mat = renderer.material;
            ApplyMaterialColors(mat, color, emission);
            ApplyBlockDepthLook(mat);
        }

        Cube cube = blockRoot.GetComponent<Cube>();
        if (cube != null)
            cube.setBlockColorType(color);
    }

    public static Color GetBlockVisualColor(Transform blockRoot)
    {
        Renderer[] renderers = GetBlockVisualRenderers(blockRoot);
        if (renderers.Length == 0)
            return Color.white;

        return renderers[0].material.color;
    }

    public static void ApplyLevelDownSpeed(float power, PlayerController player)
    {
        var paramsData = StatusContant.levelConfig?.difficultyObject?.paramsData;
        if (paramsData?.downSpeed1 == null || paramsData.downSpeed2 == null)
            return;
        if (paramsData.downSpeed1.Length == 0 || paramsData.downSpeed2.Length == 0)
            return;

        int index = 0;
        if (power > 0.75f)
            index = 3;
        else if (power > 0.5f)
            index = 2;
        else if (power > 0.25f)
            index = 1;

        index = Mathf.Clamp(index, 0, paramsData.downSpeed1.Length - 1);
        index = Mathf.Clamp(index, 0, paramsData.downSpeed2.Length - 1);

        if (player != null)
            player.downType = index + 1;

        StatusContant.down1_speed = paramsData.downSpeed1[index];
        StatusContant.down1_speedTemp = paramsData.downSpeed1[index];
        StatusContant.down2_speed = paramsData.downSpeed2[index];
        StatusContant.down2_speedTemp = paramsData.downSpeed2[index];
    }

    public static void SetBlockVisualMaterial(Transform blockRoot, Material material)
    {
        if (blockRoot == null)
            return;

        foreach (Renderer renderer in GetBlockVisualRenderers(blockRoot))
        {
            renderer.material = material;
            ApplyBlockDepthLook(renderer.material);
        }
        if (ForceGrayBlocks)
            SetBlockVisualColor(blockRoot, PostClearGrayColor);
    }

    static string GetBaseColorProperty(Material mat)
    {
        if (mat != null && mat.HasProperty("_BaseColor"))
            return "_BaseColor";
        return "_Color";
    }

    static Color GetMaterialBaseColor(Material mat)
    {
        if (mat == null)
            return Color.white;

        string baseProp = GetBaseColorProperty(mat);
        return mat.HasProperty(baseProp) ? mat.GetColor(baseProp) : mat.color;
    }

    static Color GetMaterialEmissionColor(Material mat)
    {
        if (mat != null && mat.HasProperty("_EmissionColor"))
            return mat.GetColor("_EmissionColor");
        return Color.black;
    }

    // 不再强制改 Metallic/Smoothness，用材质自身默认；灰色模式只压自发光并保证接阴影
    public const float BlockRimEmissionScale = 0.08f;
    const float FallingRimEmissionScale = 0.04f;
    const float GrayRimEmissionScale = 0f;

    public static void ApplyBlockDepthLook(Material mat)
    {
        if (mat == null || mat.shader == null)
            return;

        string shaderName = mat.shader.name;
        if (!shaderName.Contains("Lit") && !shaderName.Contains("Universal"))
            return;

        if (mat.HasProperty("_ReceiveShadows"))
            mat.SetFloat("_ReceiveShadows", 1f);

        // Metallic / Smoothness：不覆盖，沿用材质默认或 Inspector 值

        Color baseColor = GetMaterialBaseColor(mat);
        if (mat.HasProperty("_EmissionColor"))
        {
            float rimScale = ForceGrayBlocks ? GrayRimEmissionScale : BlockRimEmissionScale;
            Color rimEmission = baseColor * rimScale;
            if (ForceGrayBlocks || GetMaterialEmissionColor(mat).maxColorComponent > rimEmission.maxColorComponent + 0.05f)
            {
                mat.SetColor("_EmissionColor", rimEmission);
                if (rimEmission.maxColorComponent > 0.001f)
                    mat.EnableKeyword("_EMISSION");
                else
                    mat.DisableKeyword("_EMISSION");
            }
            else
            {
                Color currentEmission = GetMaterialEmissionColor(mat);
                if (currentEmission.maxColorComponent < 0.35f)
                {
                    mat.SetColor("_EmissionColor", rimEmission);
                    if (rimEmission.maxColorComponent > 0.001f)
                        mat.EnableKeyword("_EMISSION");
                }
                else if (currentEmission.maxColorComponent > 0.001f)
                {
                    mat.EnableKeyword("_EMISSION");
                }
            }
        }
    }

    static void ApplyMaterialColors(Material mat, Color baseColor, Color emissionColor)
    {
        if (mat == null)
            return;

        string baseProp = GetBaseColorProperty(mat);
        if (mat.HasProperty(baseProp))
            mat.SetColor(baseProp, baseColor);
        mat.color = baseColor;

        if (mat.HasProperty("_EmissionColor"))
        {
            mat.SetColor("_EmissionColor", emissionColor);
            if (emissionColor.maxColorComponent > 0.001f)
                mat.EnableKeyword("_EMISSION");
            else
                mat.DisableKeyword("_EMISSION");
        }
    }

    static Color GetBlockRestColor(Transform blockRoot)
    {
        if (ForceGrayBlocks)
            return PostClearGrayColor;

        if (blockRoot == null)
            return Color.white;

        Cube cube = blockRoot.GetComponent<Cube>();
        if (cube != null && cube.originalColor.a > 0f)
            return cube.originalColor;

        Color fromMaterial = GetBlockVisualColor(blockRoot);
        if (cube != null)
            cube.setBlockColorType(fromMaterial);
        return fromMaterial;
    }

    public static void CaptureBlockRestColor(Transform blockRoot)
    {
        if (blockRoot == null)
            return;

        Cube cube = blockRoot.GetComponent<Cube>();
        if (cube == null)
            return;

        if (ForceGrayBlocks)
        {
            cube.setBlockColorType(PostClearGrayColor);
            return;
        }

        if (cube.originalColor.a > 0f)
            return;

        cube.setBlockColorType(GetBlockVisualColor(blockRoot));
    }

    public static void KillBlockColorTweens(Transform blockRoot)
    {
        if (blockRoot == null)
            return;

        DOTween.Kill(blockRoot, "FlashRed");
        DOTween.Kill(blockRoot, "LandingHighlight");
    }

    public static void PlayFlashRed(Transform blockRoot, float duration = 0.3f)
    {
        if (blockRoot == null)
            return;

        CaptureBlockRestColor(blockRoot);
        Color restColor = GetBlockRestColor(blockRoot);
        DOTween.Kill(blockRoot, "FlashRed");

        foreach (Renderer renderer in GetBlockVisualRenderers(blockRoot))
        {
            if (renderer == null)
                continue;

            Material mat = renderer.material;
            string baseProp = GetBaseColorProperty(mat);
            mat.SetColor(baseProp, Color.red);
            mat.color = Color.red;

            mat.DOColor(restColor, baseProp, duration)
                .SetEase(Ease.OutQuad)
                .SetId("FlashRed")
                .SetTarget(blockRoot)
                .OnComplete(() =>
                {
                    Color finalBase = GetActivePlayColor();
                    ApplyMaterialColors(mat, finalBase, finalBase * BlockRimEmissionScale);
                    ApplyBlockDepthLook(mat);
                });
        }
    }

    public static void RestoreBlockVisualAppearance(Transform blockRoot)
    {
        if (blockRoot == null)
            return;

        KillBlockColorTweens(blockRoot);

        Color baseColor = ForceGrayBlocks ? PostClearGrayColor : GetBlockRestColor(blockRoot);
        if (ForceGrayBlocks)
        {
            Cube cube = blockRoot.GetComponent<Cube>();
            if (cube != null)
                cube.setBlockColorType(baseColor);
        }

        foreach (Renderer renderer in GetBlockVisualRenderers(blockRoot))
        {
            if (renderer == null)
                continue;

            ApplyMaterialColors(renderer.material, baseColor, baseColor * BlockRimEmissionScale);
            ApplyBlockDepthLook(renderer.material);
        }
    }

    public static void PlayLandingHighlight(Transform blockRoot, float duration = 0.4f, float emissionScale = 1.6f)
    {
        if (blockRoot == null)
            return;

        CaptureBlockRestColor(blockRoot);
        DOTween.Kill(blockRoot, "FlashRed");
        DOTween.Kill(blockRoot, "LandingHighlight");

        Color restColor = GetBlockRestColor(blockRoot);

        Sequence seq = DOTween.Sequence();
        seq.SetId("LandingHighlight");
        seq.SetTarget(blockRoot);

        List<System.Action> restoreActions = new List<System.Action>();

        foreach (Renderer renderer in GetBlockVisualRenderers(blockRoot))
        {
            if (renderer == null)
                continue;

            Material mat = renderer.material;
            string baseProp = GetBaseColorProperty(mat);
            Color originalBase = restColor;
            Color originalEmission = originalBase * BlockRimEmissionScale;
            Color highlightEmission = originalBase * emissionScale;
            Color peakBase = Color.Lerp(originalBase, Color.white, 0.25f);

            ApplyMaterialColors(mat, originalBase, originalEmission);

            if (mat.HasProperty("_EmissionColor"))
                mat.EnableKeyword("_EMISSION");

            mat.SetColor(baseProp, peakBase);
            mat.color = peakBase;
            mat.SetColor("_EmissionColor", highlightEmission);

            seq.Join(mat.DOColor(originalBase, baseProp, duration).SetEase(Ease.OutQuad));
            if (mat.HasProperty("_EmissionColor"))
                seq.Join(mat.DOColor(originalEmission, "_EmissionColor", duration).SetEase(Ease.OutQuad));

            restoreActions.Add(() =>
            {
                // 消除后可能已切灰色：恢复时以当前玩法色为准，避免 tween 把绿色刷回来
                Color finalBase = GetActivePlayColor();
                Cube cube = blockRoot.GetComponent<Cube>();
                if (cube != null)
                    cube.setBlockColorType(finalBase);
                ApplyMaterialColors(mat, finalBase, finalBase * BlockRimEmissionScale);
                ApplyBlockDepthLook(mat);
            });
        }

        if (restoreActions.Count == 0)
            return;

        seq.OnKill(() =>
        {
            foreach (var restore in restoreActions)
                restore();
        });
        seq.OnComplete(() =>
        {
            foreach (var restore in restoreActions)
                restore();
        });
    }

    public static void PlayLandingScreenShake()
    {
        Camera cam = Camera.main;
        if (cam == null)
            return;

        Transform rig = cam.transform.parent != null ? cam.transform.parent : cam.transform;
        rig.DOShakePosition(0.2f, 0.075f, 12, 90f, false, true);
        cam.transform.DOShakeRotation(0.2f, new Vector3(0.375f, 0.375f, 0f), 10, 90f, true);
    }

    public static void ShowBlockClearScore(int blockCount, int scorePerBlock = 1, int combo = 1, int lineCount = 1)
    {
        ComboPraiseText.ShowForClear(combo, lineCount);
    }

    public static void InitializeBlockVisual(GameObject block, BlockColorType colorType, bool castShadows = true)
    {
        if (block == null)
            return;

        Cube attr = block.GetComponent<Cube>();
        if (attr == null)
            attr = block.AddComponent<Cube>();
        attr.ColorType = colorType;

        ShowBlockVisual(block.transform);

        Color cyberColor = GetColor(colorType);

        float rim = ForceGrayBlocks
            ? GrayRimEmissionScale
            : (castShadows ? BlockRimEmissionScale : FallingRimEmissionScale);
        // 直接上色；灰色模式用更低自发光，靠灯光塑形
        foreach (Renderer renderer in GetBlockVisualRenderers(block.transform))
        {
            if (renderer == null) continue;
            Material mat = renderer.material;
            ApplyMaterialColors(mat, cyberColor, cyberColor * rim);
            ApplyBlockDepthLook(mat);
        }
        attr.setBlockColorType(cyberColor);

        // 灰色玩法：下落块也接阴影，方便看出光照
        bool recv = ForceGrayBlocks || castShadows;
        ShadowCastingMode shadowMode = castShadows || ForceGrayBlocks
            ? ShadowCastingMode.On
            : ShadowCastingMode.Off;
        foreach (Renderer renderer in GetBlockVisualRenderers(block.transform))
        {
            renderer.sortingOrder = 5;
            renderer.shadowCastingMode = shadowMode;
            renderer.receiveShadows = recv;
        }
    }

    public static void SetBlockShadowCasting(Transform blockRoot, bool castShadows)
    {
        // 消除变白后始终投射/接收阴影，避免下落阶段把阴影关掉
        if (ForceGrayBlocks)
            castShadows = true;

        ShadowCastingMode shadowMode = castShadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
        foreach (Renderer renderer in GetBlockVisualRenderers(blockRoot))
        {
            renderer.shadowCastingMode = shadowMode;
            renderer.receiveShadows = true;
        }
    }

    public static void chengeMaterial(List<GameObject> blocks,Material material){
        foreach (GameObject block in blocks)
        {
            SetBlockVisualMaterial(block.transform, material);
        }    
    }
    public static bool CheckSameYOverLimit(List<GameObject> desList, int limit = 15, float tolerance = 0.05f)
    {
        Dictionary<int, int> layerCount = new Dictionary<int, int>();

        foreach (GameObject b in desList)
        {
            if (b == null) continue;

            float y = b.transform.position.y;

            // 用四舍五入把 y 映射到层（避免浮点误差）
            int layer = Mathf.RoundToInt(y / tolerance);

            if (!layerCount.ContainsKey(layer))
                layerCount[layer] = 0;

            layerCount[layer]++;

            if (layerCount[layer] > limit)
                return true; // 已经超了
        }

        return false;
    }
    public static void chengeColor(List<GameObject> blocks,Color[] colors){
        foreach (GameObject block in blocks)
        {
            Vector3 currentPosition = block.transform.position;
            var y = (int)System.Math.Round(currentPosition.y);
            if(y<colors.Count()){
                SetBlockVisualColor(block.transform, colors[y]);
            }
        }    
    }
    public static void chengeColor2(List<GameObject> blocks,Color color){
        foreach (GameObject block in blocks)
        {
            SetBlockVisualColor(block.transform, color);
        }    
    }
    public static void chengeColor3(List<GameObject> blocks,int index){
        foreach (GameObject block in blocks)
        {
            Transform anform = block.transform.Find("an");
            if (index==1)
            {
                if (anform != null)
                {
                    GameUtils.ShowOnlyChild(block.transform, "an");
                }
            }
            else
            {
                GameUtils.ShowBlockVisual(block.transform);
            }
        }    
    }
    public static Color[] GenerateLayerColors(Color baseColor, int layers = 10)
    {
        Color[] colors = new Color[layers];

        for (int i = 0; i < layers; i++)
        {
            float t;
            if (i < 7) 
            {
                // 0~7 层渐变到白色
                t = (float)i / 7f;  
            }
            else
            {
                // 8,9 层强制纯白
                t = 1f;
            }

            colors[i] = Color.Lerp(baseColor, Color.white, t);
        }

        return colors;
    }
    public static Color GetRandomBrightColor()
    {
        Color[] colors = new Color[] 
        {
            new Color(1f, 0, 0),                        // 红色
            new Color(0f, 130/255f, 1f),                // 蓝色
            new Color(1f, 1f, 0f),                      // 黄色
            new Color(1f, 0f, 1f),                      // 品红
            new Color(0f, 1f, 1f)                       // 青色
        };

        int randomIndex = UnityEngine.Random.Range(0, colors.Length);
        return colors[randomIndex];
    }
    public static void SetUIProgressVisible(bool visible)
    {
        GameObject[] uiObjects = GameObject.FindGameObjectsWithTag("uiProgess");

        foreach (GameObject obj in uiObjects)
        {
            obj.SetActive(visible);
        }
    }
    public static List<GameObject> GetLowestBlocks(List<GameObject> clones)
    {
        List<GameObject> result = new List<GameObject>();

        if (clones == null || clones.Count == 0)
            return result;

        // 先找出最小的 y 值
        float minY = clones[0].transform.position.y;
        foreach (var block in clones)
        {
            float y = block.transform.position.y;
            if (y < minY)
            {
                minY = y;
            }
        }

        // 再找出所有 y 等于 minY 的方块
        foreach (var block in clones)
        {
            if (Mathf.Approximately(block.transform.position.y, minY))
            {
                result.Add(block);
            }
        }

        return result;
    }
    // 通用洗牌算法
    static void ShuffleList<T>(List<T> list)
    {
        for (int i = list.Count - 1; i > 0; i--)
        {
            int j = Random.Range(0, i + 1);
            (list[i], list[j]) = (list[j], list[i]);
        }
    }
    public static IEnumerator SlowMotion(float slowFactor, float duration)
    {
        Time.timeScale = slowFactor;      // 设置慢动作速度，比如0.3f是30%速度
        Time.fixedDeltaTime = 0.02f * slowFactor;  // 同步调整物理更新步长

        yield return new WaitForSecondsRealtime(duration);  // 等待真实时间，不受timeScale影响

        Time.timeScale = 1f;              // 恢复正常速度
        Time.fixedDeltaTime = 0.02f;      // 恢复默认物理步长
    }
    public static KeyCode GetKeyForAction(string actionName)
    {
        string keyStr = PlayerPrefs.GetString("KeyBind_" + actionName, "");

        if (string.IsNullOrEmpty(keyStr))
            return GetDefaultKeyForAction(actionName);

        switch (keyStr)
        {
            case "↑": return KeyCode.UpArrow;
            case "↓": return KeyCode.DownArrow;
            case "←": return KeyCode.LeftArrow;
            case "→": return KeyCode.RightArrow;
            case "␣": return KeyCode.Space;
            default:
                if (System.Enum.TryParse(keyStr, out KeyCode parsedKey) && parsedKey != KeyCode.None)
                    return parsedKey;
                return GetDefaultKeyForAction(actionName);
        }
    }

    /// <summary>与 TextBlinkTMP / KeyBindButton 默认一致，避免未写入 PlayerPrefs 时读到 None。</summary>
    public static KeyCode GetDefaultKeyForAction(string actionName)
    {
        switch (actionName)
        {
            case "moveleft": return KeyCode.A;
            case "moveright": return KeyCode.D;
            case "moveforward": return KeyCode.W;
            case "movebackward": return KeyCode.S;
            case "roteleft": return KeyCode.LeftArrow;
            case "roteright": return KeyCode.RightArrow;
            case "lookdown": return KeyCode.E;
            case "lookup": return KeyCode.Q;
            case "fastdrop": return KeyCode.DownArrow;
            case "shapeswitch": return KeyCode.Space;
            default: return KeyCode.None;
        }
    }
    public static List<Vector3> GetRandomPoints(List<GameObject> blocks, int n,int maxHeight)
    {
        List<Vector3> points = new List<Vector3>();

        // 把所有已有方块的位置放入 HashSet 用于快速查重
        HashSet<Vector3> used = new HashSet<Vector3>();
        foreach (GameObject block in blocks)
        {
            used.Add(block.transform.position);
        }

        int attempts = 0;
        int maxAttempts = n * 10;

        while (points.Count < n && attempts < maxAttempts)
        {
            int x = Random.Range(-4, 6);
            int z = Random.Range(-4, 6);
            int y = Random.Range(0, maxHeight);

            Vector3 pos = new Vector3(x, y, z);

            if (!used.Contains(pos))
            {
                points.Add(pos);
                used.Add(pos); // 标记这个位置已经使用了
            }

            attempts++;
        }

        if (points.Count < n)
        {
            Debug.LogWarning("未能生成足够多不重复的点，请扩大范围或减少数量");
        }

        return points;
    }
    public static List<Vector3> SpawnCubesAtWalls(List<Vector3> occupiedBlocks, int count)
    {
        List<Vector3> newBlocks = new List<Vector3>();
        HashSet<Vector3> occupiedSet = new HashSet<Vector3>(occupiedBlocks);

        // 墙体边界范围
        int minX = -4, maxX = 5;
        int minZ = -4, maxZ = 5;

        // 可生成的位置集合（四周）
        List<Vector3> wallPositions = new List<Vector3>();

        for (int x = minX; x <= maxX; x++)
        {
            wallPositions.Add(new Vector3(x, 0, minZ)); // 下边
            wallPositions.Add(new Vector3(x, 0, maxZ)); // 上边
        }
        for (int z = minZ; z <= maxZ; z++)
        {
            wallPositions.Add(new Vector3(minX, 0, z)); // 左边
            wallPositions.Add(new Vector3(maxX, 0, z)); // 右边
        }

        // 打乱可选位置
        Shuffle(wallPositions);

        // 从可选位置里随机取 count 个，避免重复
        foreach (var pos in wallPositions)
        {
            if (newBlocks.Count >= count)
                break;

            if (!occupiedSet.Contains(pos))
            {
                newBlocks.Add(pos);
                occupiedSet.Add(pos); // 防止重复
            }
        }

        return newBlocks;
    }

    // Fisher-Yates 洗牌
    private static void Shuffle<T>(List<T> list)
    {
        System.Random rng = new System.Random();
        int n = list.Count;
        while (n > 1)
        {
            n--;
            int k = rng.Next(n + 1);
            T value = list[k];
            list[k] = list[n];
            list[n] = value;
        }
    }
    
    public static void  AbsorbCubes(List<GameObject> cubes,System.Action<bool> onAllComplete)
    {
        StatusContant.GAMESTATUS = 2;
        Vector3 pos = Vector3.zero;
        float firstBatchDuration = 0.1f;  // 最近 3 个顶点时间
        float secondBatchDuration = 0.5f; // 剩余顶点时间

        int totalCount = cubes.Count;
        int finishedCount = 0;

        foreach (GameObject cubeObj in cubes)
        {
            if (cubeObj == null)
            {
                totalCount--;
                continue;
            }

            Transform cube = GameUtils.GetBlockVisualRoot(cubeObj.transform);
            if (cube == null)
            {
                totalCount--;
                continue;
            }

            MeshFilter mf = cube.GetComponent<MeshFilter>();
            if (mf == null)
            {
                totalCount--;
                continue;
            }

            Mesh mesh = mf.mesh;
            Vector3[] originalVerts = mesh.vertices; // 保存原始顶点
            VertexData[] vertexData = new VertexData[originalVerts.Length];

            for (int i = 0; i < originalVerts.Length; i++)
            {
                Vector3 worldPos = cube.TransformPoint(originalVerts[i]);
                vertexData[i] = new VertexData
                {
                    originalPos = originalVerts[i],
                    worldPos = worldPos
                };
            }

            // 找最近的 3 个顶点
            var nearest = vertexData
                .Select((v, idx) => new { v, idx })
                .OrderBy(x => Vector3.Distance(x.v.worldPos, pos))
                .Take(3)
                .Select(x => x.idx)
                .ToList();

            // 最近 3 个点动画
            DOTween.To(() => 0f, t =>
            {
                Vector3[] verts = mesh.vertices;
                foreach (int i in nearest)
                {
                    Vector3 newWorld = Vector3.Lerp(vertexData[i].worldPos, pos, t);
                    verts[i] = cube.InverseTransformPoint(newWorld);
                }
                mesh.vertices = verts;
                mesh.RecalculateNormals();
            }, 1f, firstBatchDuration);

            // 其他点动画
            DOTween.To(() => 0f, t =>
            {
                Vector3[] verts = mesh.vertices;
                for (int i = 0; i < vertexData.Length; i++)
                {
                    if (nearest.Contains(i)) continue;
                    Vector3 newWorld = Vector3.Lerp(vertexData[i].worldPos, pos, t);
                    verts[i] = cube.InverseTransformPoint(newWorld);
                }
                mesh.vertices = verts;
                mesh.RecalculateNormals();
            }, 1f, secondBatchDuration).OnComplete(() =>
            {
                // 动画完成：恢复原始顶点 + 隐藏方块
                mesh.vertices = originalVerts;
                mesh.RecalculateNormals();
                // cubeObj.SetActive(false);

                finishedCount++;
                if (finishedCount >= totalCount)
                {
                    onAllComplete?.Invoke(true);
                }
            });
        }

        // 如果一开始就没有 cube，直接调用回调
        if (totalCount == 0)
        {
            onAllComplete?.Invoke(true);
        }
    }
    public static List<Vector3> GenerateRandomBlocks(List<Vector3> existingPositions, int count, float maxHeight)
    {
        List<Vector3> newBlocks = new List<Vector3>();
        HashSet<Vector3> occupied = new HashSet<Vector3>(existingPositions);

        int attempts = 0;
        while (newBlocks.Count < count && attempts < count * 20) // 防止死循环
        {
            attempts++;

            // 在范围内随机生成 (假设和你前面一样是 x[-4,5], z[-4,5])
            float x = Random.Range(-4, 6);  // 注意 Range 上限要+1 才能取到整数 5
            float z = Random.Range(-4, 6);
            float y = Random.Range(0f, maxHeight); // 高度随机

            Vector3 pos = new Vector3(Mathf.Round(x), Mathf.Round(y), Mathf.Round(z));

            if (!occupied.Contains(pos))
            {
                newBlocks.Add(pos);
                occupied.Add(pos); // 防止重复
            }
        }

        return newBlocks;
    }
    public static List<Vector3> GenerateBlocks(
        List<Vector3> existingBlocks, 
        int count, 
        int maxHeight, 
        int? fixedX = null, 
        int? fixedZ = null
    )
    {
        List<Vector3> newBlocks = new List<Vector3>();
        HashSet<Vector3> occupied = new HashSet<Vector3>(existingBlocks);

        System.Random rand = new System.Random();

        while (newBlocks.Count < count)
        {
            int x, z;

            // 如果有固定X
            if (fixedX.HasValue)
            {
                x = fixedX.Value;
                z = rand.Next(-4, 6); // 范围 -4 到 5
            }
            // 如果有固定Z
            else if (fixedZ.HasValue)
            {
                z = fixedZ.Value;
                x = rand.Next(-4, 6);
            }
            // 都没有固定
            else
            {
                x = rand.Next(-4, 6);
                z = rand.Next(-4, 6);
            }

            int y = rand.Next(0, maxHeight + 1);

            Vector3 pos = new Vector3(x, y, z);

            if (!occupied.Contains(pos))
            {
                newBlocks.Add(pos);
                occupied.Add(pos); // 标记为占用
            }
        }

        return newBlocks;
    }
    public static List<BlockSpawnData> GenerateBlocks(
        BlockColorType[] colorTypes,
        int height,
        int nums,
        int minGroupSize,
        int maxGroupSize
    )
    {
        List<BlockSpawnData> result =
            new List<BlockSpawnData>();

        HashSet<Vector3Int> used =
            new HashSet<Vector3Int>();

        Vector3Int[] dirs =
        {
            Vector3Int.right,
            Vector3Int.left,
            Vector3Int.up,
            Vector3Int.down,
            new Vector3Int(0,0,1),
            new Vector3Int(0,0,-1)
        };

        int remain = nums;

        int safeAll = 0;

        while (remain > 0 && safeAll < 1000)
        {
            safeAll++;

            // 组大小 2~4
            int groupSize = Random.Range(minGroupSize, maxGroupSize);

            if (groupSize > remain)
                groupSize = remain;

            // 这一组颜色
            BlockColorType groupColor =
                colorTypes[
                    Random.Range(0, colorTypes.Length)
                ];

            // 起点
            Vector3Int start = new Vector3Int(
                Random.Range(-4, 6),
                Random.Range(0, height),
                Random.Range(-4, 6)
            );

            // 边界检测
            if (start.x < -4 ||
                start.x > 5 ||
                start.z < -4 ||
                start.z > 5)
                continue;

            // 已存在
            if (used.Contains(start))
                continue;

            List<Vector3Int> group =
                new List<Vector3Int>();

            group.Add(start);

            used.Add(start);

            int safe = 0;

            // 生长这一组
            while (group.Count < groupSize &&
                safe < 100)
            {
                safe++;

                Vector3Int basePos =
                    group[
                        Random.Range(0, group.Count)
                    ];

                Vector3Int dir =
                    dirs[
                        Random.Range(0, dirs.Length)
                    ];

                Vector3Int newPos =
                    basePos + dir;

                // 高度限制
                if (newPos.y < 0 ||
                    newPos.y >= height)
                    continue;

                // 边界限制
                if (newPos.x < -4 ||
                    newPos.x > 5 ||
                    newPos.z < -4 ||
                    newPos.z > 5)
                    continue;

                // 已存在
                if (used.Contains(newPos))
                    continue;

                group.Add(newPos);

                used.Add(newPos);
            }

            // 保存结果
            foreach (var p in group)
            {
                BlockSpawnData data =
                    new BlockSpawnData();

                data.pos = p;

                data.color = groupColor;

                result.Add(data);
            }

            remain -= group.Count;
        }

        return result;
    }
    // 更多工具方法你可以继续往里加
}
