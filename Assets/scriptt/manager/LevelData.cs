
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
}
