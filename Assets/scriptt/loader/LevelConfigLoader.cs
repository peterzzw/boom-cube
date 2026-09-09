using UnityEngine;
using System.Collections.Generic;

public class LevelConfigLoader : MonoBehaviour
{
    public static LevelConfigLoader Instance;

    private Dictionary<int, LevelConfig> levelMap = new Dictionary<int, LevelConfig>();

    private void Awake()
    {
        if (Instance != null)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        DontDestroyOnLoad(gameObject);

        LoadAllPacks();
    }

    void LoadAllPacks()
    {
        TextAsset[] packs = Resources.LoadAll<TextAsset>("Levels");

        foreach (var pack in packs)
        {
            if (pack == null || string.IsNullOrEmpty(pack.text))
                continue;

            LevelPackData data = JsonUtility.FromJson<LevelPackData>(pack.text);
            if (data?.levels == null)
            {
                Debug.LogWarning($"[LevelConfigLoader] 解析失败或无 levels: {pack.name}");
                continue;
            }

            foreach (var level in data.levels)
            {
                if (level == null)
                    continue;
                levelMap[level.levelId] = level;
            }
            Debug.Log($"[LevelConfigLoader] 加载 {pack.name}，累计关卡数={levelMap.Count}");
        }

        EnsureChapter3Levels();
    }

    /// <summary>第三章 21–30 共用第 21 关模板；JSON 里已有的关（如第 22 关躺地 50%）不覆盖。</summary>
    void EnsureChapter3Levels()
    {
        if (!levelMap.TryGetValue(ChapterUtil.Chapter3FirstLevelId, out LevelConfig template) || template == null)
            return;

        string json = JsonUtility.ToJson(template);
        int lastId = ChapterUtil.Chapter3FirstLevelId + ChapterUtil.LevelsPerChapter - 1;
        for (int id = ChapterUtil.Chapter3FirstLevelId; id <= lastId; id++)
        {
            if (levelMap.TryGetValue(id, out LevelConfig existing)
                && existing != null
                && existing.difficultyObject != null
                && existing.difficultyObject.paramsData != null
                && existing.difficultyObject.paramsData.shapeProbability != null
                && existing.difficultyObject.paramsData.shapeProbability.Length >= 3)
                continue;
            LevelConfig copy = JsonUtility.FromJson<LevelConfig>(json);
            if (copy == null)
                continue;
            copy.levelId = id;
            copy.num = ((id - 1) % ChapterUtil.LevelsPerChapter + 1).ToString();
            levelMap[id] = copy;
            Debug.Log($"[LevelConfigLoader] 补全第三章关卡 levelId={id}");
        }
    }

    public LevelConfig GetLevel(int levelId)
    {
        if (levelMap.TryGetValue(levelId, out LevelConfig cfg))
            return cfg;
        Debug.LogError($"[LevelConfigLoader] 找不到 levelId={levelId}");
        return null;
    }

    public bool HasLevel(int levelId) => levelMap.ContainsKey(levelId);

    public void PutLevel(LevelConfig cfg)
    {
        if (cfg == null) return;
        levelMap[cfg.levelId] = cfg;
    }
}
