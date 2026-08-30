
using System.Collections.Generic;
using UnityEngine;
[System.Serializable]
public class LevelData
{
    public int levelIndex;
    public float bestTime;  // 最佳通关时间（秒）
    public float lastClearTime; // 上次过关用时（秒）
    public int stars;       // 星数（1-3颗）
    public float timeLimit;
}

[System.Serializable]
public class SaveData
{
    public List<LevelData> levels = new List<LevelData>();
    /// <summary>无限模式历史最高分。</summary>
    public int endlessBestScore;
    /// <summary>无限模式本地排行（降序分数，兼容旧存档）。</summary>
    public List<int> endlessLeaderboard = new List<int>();
    /// <summary>无限模式排行榜条目（含昵称/时间）。</summary>
    public List<EndlessScoreEntry> endlessEntries = new List<EndlessScoreEntry>();
}
