using System.IO;
using System.Collections.Generic;
using UnityEngine;

public static class SaveManager
{
    private static string saveFile => Path.Combine(Application.persistentDataPath, "savefile.json");
    public static SaveData CurrentData = new SaveData();

    public static void Save()
    {
        // string json = JsonUtility.ToJson(CurrentData, true);
        // File.WriteAllText(saveFile, json);
        // Debug.Log("Saved to " + saveFile);
        string json = JsonUtility.ToJson(CurrentData, false);  // 不用缩进，文件更小
        string encrypted = CryptoUtil.Encrypt(json);
        File.WriteAllText(saveFile, encrypted);
    }
    public static int GetMaxUnlockedLevel()
    {
        int maxLevel = 0;

        foreach (var level in CurrentData.levels)
        {
            if (level.stars > 0)
            {
                if (level.levelIndex > maxLevel)
                    maxLevel = level.levelIndex;
            }
        }

        return maxLevel;
    }
    public static void Load()
    {
        // 文件不存在 → 创建默认存档
        if (!File.Exists(saveFile))
        {
            CurrentData = new SaveData();
            Save();   // 自动保存一个新的文件
            Debug.Log("No save found. Created new save data.");
            EnsurePlayable(ChapterUtil.Chapter3FirstLevelId);
            return;
        }

        string encrypted = File.ReadAllText(saveFile);
        string json = "";

        // AES 解密失败 → 文件被破坏，重建
        try
        {
            json = CryptoUtil.Decrypt(encrypted);
        }
        catch
        {
            Debug.LogWarning("Save decrypt failed. Save file is corrupted. Recreating...");
            File.Delete(saveFile);

            CurrentData = new SaveData();
            Save();
            EnsurePlayable(ChapterUtil.Chapter3FirstLevelId);
            return;
        }

        // JSON 解析失败 → 文件被乱改，重建
        try
        {
            CurrentData = JsonUtility.FromJson<SaveData>(json);
        }
        catch
        {
            Debug.LogWarning("JSON parse failed. Save file is corrupted. Recreating...");
            File.Delete(saveFile);

            CurrentData = new SaveData();
            Save();
            EnsurePlayable(ChapterUtil.Chapter3FirstLevelId);
            return;
        }

        Debug.Log("Loaded save data.");
        // 测试：确保第三章第 1 关（21）可选
        EnsurePlayable(ChapterUtil.Chapter3FirstLevelId);
    }

    /// <summary>
    /// 保证 levelId 可进入：把 1..levelId-1 标成至少 1 星（已解锁更高则不动）。
    /// </summary>
    public static void EnsurePlayable(int levelId)
    {
        if (levelId <= 1) return;
        int needCleared = levelId - 1;
        if (GetMaxUnlockedLevel() >= needCleared) return;

        for (int i = 1; i <= needCleared; i++)
        {
            LevelData level = GetLevelData(i);
            if (level == null || level.stars <= 0)
                UpdateLevelData(i, 60f, 1, 120f);
        }
        Debug.Log($"[SaveManager] 已解锁至可玩第 {levelId} 关（cleared≥{needCleared}）");
    }


    public static void UpdateLevelData(int levelIndex, float completionTime, int stars,float timeLimit)
    {
        LevelData level = CurrentData.levels.Find(l => l.levelIndex == levelIndex);
        if (level == null)
        {
            level = new LevelData { levelIndex = levelIndex, bestTime = completionTime, stars = stars,timeLimit=timeLimit };
            CurrentData.levels.Add(level);
        }
        else
        {
            // 保留最佳成绩
            if (completionTime < level.bestTime || level.bestTime <= 0f)
                level.bestTime = completionTime;

            level.stars = Mathf.Max(level.stars, stars);
        }

        Save();
    }
    public static void ClearProgress()
    {
        CurrentData.levels.Clear();
        Save();
        Debug.Log("Progress cleared!");
    }
    public static LevelData GetLevelData(int levelIndex)
    {
        return CurrentData.levels.Find(l => l.levelIndex == levelIndex);
    }

    public static int GetEndlessBestScore()
    {
        if (CurrentData == null) return 0;
        return Mathf.Max(0, CurrentData.endlessBestScore);
    }

    /// <summary>提交无限模式得分：刷新最高分与本地排行榜。</summary>
    public static void SubmitEndlessScore(int score)
    {
        if (CurrentData == null)
            CurrentData = new SaveData();
        if (CurrentData.endlessLeaderboard == null)
            CurrentData.endlessLeaderboard = new List<int>();

        score = Mathf.Max(0, score);
        if (score > CurrentData.endlessBestScore)
            CurrentData.endlessBestScore = score;

        if (score > 0)
        {
            CurrentData.endlessLeaderboard.Add(score);
            CurrentData.endlessLeaderboard.Sort((a, b) => b.CompareTo(a));
            const int maxEntries = 10;
            if (CurrentData.endlessLeaderboard.Count > maxEntries)
                CurrentData.endlessLeaderboard.RemoveRange(maxEntries, CurrentData.endlessLeaderboard.Count - maxEntries);
        }

        Save();
    }

    public static IReadOnlyList<int> GetEndlessLeaderboard()
    {
        if (CurrentData?.endlessLeaderboard == null)
            return System.Array.Empty<int>();
        return CurrentData.endlessLeaderboard;
    }
}
