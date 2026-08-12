
using System.Collections.Generic;
using UnityEngine;
[System.Serializable]
public class LevelData
{
    public int levelIndex;
    public float bestTime;  // 最佳通关时间（秒）
    public int stars;       // 星数（1-3颗）
    public float timeLimit;
}

[System.Serializable]
public class SaveData
{
    public List<LevelData> levels = new List<LevelData>();
    /// <summary>无限模式历史最高分。</summary>
    public int endlessBestScore;
    /// <summary>无限模式本地排行（降序，最多 10 条）。</summary>
    public List<int> endlessLeaderboard = new List<int>();
}
