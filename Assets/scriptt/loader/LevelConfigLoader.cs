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
    }

    public LevelConfig GetLevel(int levelId)
    {
        if (levelMap.TryGetValue(levelId, out LevelConfig cfg))
            return cfg;
        Debug.LogError($"[LevelConfigLoader] 找不到 levelId={levelId}");
        return null;
    }

    public bool HasLevel(int levelId) => levelMap.ContainsKey(levelId);
}
