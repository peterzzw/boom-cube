using System.IO;
using System;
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
            Save();
            Debug.Log("No save found. Created new save data.");
            WipeOnceAsNewPlayer();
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
            WipeOnceAsNewPlayer();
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
            WipeOnceAsNewPlayer();
            return;
        }

        Debug.Log("Loaded save data.");
        WipeOnceAsNewPlayer();
    }

    const string NewPlayerWipeFlag = "BoomCube_NewPlayerWipe_20261011";

    /// <summary>只清一次：进度、金币、技能都按新号走。</summary>
    static void WipeOnceAsNewPlayer()
    {
        if (PlayerPrefs.GetInt(NewPlayerWipeFlag, 0) == 1)
            return;
        ResetProgress();
        GoldWallet.ResetAsNewPlayer();
        SkillCatalog.ClearAllOwned();
        SkillInventory.ClearAll();
        RoguelikeMap.ResetAllRuns();
        PlayerPrefs.SetInt(NewPlayerWipeFlag, 1);
        PlayerPrefs.Save();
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
                UpdateLevelData(i, 60f, 1, 120f, recordClearTime: false);
        }
        Debug.Log($"[SaveManager] 已解锁至可玩第 {levelId} 关（cleared≥{needCleared}）");
    }


    public static void UpdateLevelData(int levelIndex, float completionTime, int stars, float timeLimit, bool recordClearTime = true)
    {
        LevelData level = CurrentData.levels.Find(l => l.levelIndex == levelIndex);
        if (level == null)
        {
            level = new LevelData
            {
                levelIndex = levelIndex,
                bestTime = recordClearTime ? completionTime : 0f,
                lastClearTime = recordClearTime ? completionTime : 0f,
                stars = stars,
                timeLimit = timeLimit
            };
            CurrentData.levels.Add(level);
        }
        else
        {
            if (recordClearTime && completionTime > 0f)
            {
                level.lastClearTime = completionTime;
                if (completionTime < level.bestTime || level.bestTime <= 0f)
                    level.bestTime = completionTime;
            }

            level.stars = Mathf.Max(level.stars, stars);
        }

        Save();
    }
    public static void ClearProgress() => ResetProgress();

    public static void ResetProgress()
    {
        CurrentData = new SaveData();
        if (File.Exists(saveFile))
            File.Delete(saveFile);
        Save();
        PlayerPrefs.DeleteKey("Level1_TutorialFlowDone");
        PlayerPrefs.Save();
        if (AchievementManager.Instance != null)
            AchievementManager.Instance.ResetAllProgress();
        Debug.Log("[SaveManager] 已清空进度，按新用户开始。");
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
        EndlessLeaderboardService.Submit(score);
    }

    public static IReadOnlyList<int> GetEndlessLeaderboard()
    {
        var entries = EndlessLeaderboardService.GetEntries();
        if (entries == null || entries.Count == 0)
            return Array.Empty<int>();
        var list = new List<int>(entries.Count);
        for (int i = 0; i < entries.Count; i++)
        {
            if (entries[i] != null)
                list.Add(entries[i].score);
        }
        return list;
    }
}
