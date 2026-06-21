using UnityEngine;
using System.Collections.Generic;
public class LevelConfigLoader : MonoBehaviour
{
    public static LevelConfigLoader Instance;

    private Dictionary<int, LevelConfig> levelMap = new();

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
            LevelPackData data = JsonUtility.FromJson<LevelPackData>(pack.text);
            foreach (var level in data.levels)
            {
                levelMap[level.levelId] = level;
            }
        }
    }

    public LevelConfig GetLevel(int levelId)
    {
        return levelMap[levelId];
    }
}
