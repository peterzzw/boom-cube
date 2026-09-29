using System.Collections.Generic;
using UnityEngine;
public enum AchievementType
{
    ClearCount,         // 消除次数
    ComboCount,         // 连击
    FastDropCount,      // 单次消除总数
    PlayGameCount,
    PassLevel,          // 通关
}
public enum AchievementProgressType
{
    Global,     // 全局累计
    PerGame     // 单局累计
}
[System.Serializable]
public class Achievement
{
    public string id;
    public string name;

    public int num;

    public AchievementType type;
    public AchievementProgressType progressType;


    public int target;
    public int current;

    public bool completed;

    // 指定关卡
    public List<int> allowedLevels;

    // 关卡区间
    public int minLevel;
    public int maxLevel;

    public float GetProgress()
    {
        return (float)current / target;
    }
}




public class AchievementManager : MonoBehaviour
{
    public static AchievementManager Instance;
    public List<Achievement> completedThisGame = new List<Achievement>();
    public List<Achievement> achievements = new List<Achievement>();

    void Awake()
    {
        if (Instance == null)
            Instance = this;
        else
            Destroy(gameObject);

        InitAchievements();
        LoadAchievements();
        SyncDoubleDropUnlockFromSave();
    }
    void OnEnable()
    {
        if (Instance == null)
            Instance = this;
        if (achievements != null && achievements.Count > 0)
            SyncDoubleDropUnlockFromSave();
    }

    // 初始化成就
    void InitAchievements()
    {
        achievements = new List<Achievement>()
        {
            new Achievement{
                id="pass_3",
                name="Achievement_UnlockDoubleDrop",
                num=0,
                type=AchievementType.PassLevel,
                target=1,
                allowedLevels=new List<int>{3}
            },

            new Achievement{
                id="pass_1",
                name="Info_achievement_list_5",
                num=1,
                type=AchievementType.PassLevel,
                target=1,
                allowedLevels=new List<int>{1}
            },

            new Achievement{
                id="pass_5",
                name="Info_achievement_list_5",
                num=5,
                type=AchievementType.PassLevel,
                target=1,
                allowedLevels=new List<int>{5}
            },

            new Achievement{
                id="pass_10",
                name="Info_achievement_list_5",
                num=10,
                type=AchievementType.PassLevel,
                target=1,
                allowedLevels=new List<int>{10}
            },

            new Achievement{
                id="pass_20",
                name="Info_achievement_list_5",
                num=20,
                type=AchievementType.PassLevel,
                target=1,
                allowedLevels=new List<int>{20}
            },

            new Achievement{
                id="clear_50",
                name="Info_achievement_list_1",
                num=50,
                type=AchievementType.ClearCount,
                target=50
            },

            new Achievement{
                id="clear_200",
                name="Info_achievement_list_1",
                num=200,
                type=AchievementType.ClearCount,
                target=200
            },

            new Achievement{
                id="play_10",
                name="Info_achievement_list_4",
                num=10,
                type=AchievementType.PlayGameCount,
                target=10
            },

            // 隐藏成就
            new Achievement{
                id="clear_30_one_game",
                name="Info_achievement_list_3",
                num=30,
                type=AchievementType.ClearCount,
                progressType=AchievementProgressType.PerGame,
                target=30,
                minLevel=6,
                maxLevel=20
            },

            new Achievement{
                id="combo_5",
                name="Info_achievement_list_2",
                num=5,
                type=AchievementType.ComboCount,
                progressType=AchievementProgressType.PerGame,
                target=10,
                minLevel=8,
                maxLevel=20
            },

            new Achievement{
                id="pass_15",
                name="Info_achievement_list_5",
                num=15,
                type=AchievementType.PassLevel,
                target=1,
                allowedLevels=new List<int>{15}
            },
            new Achievement{
                id="pass_25",
                name="Info_achievement_list_5",
                num=25,
                type=AchievementType.PassLevel,
                target=1,
                allowedLevels=new List<int>{25}
            },
            new Achievement{
                id="clear_100",
                name="Info_achievement_list_1",
                num=100,
                type=AchievementType.ClearCount,
                target=100
            },
            new Achievement{
                id="clear_500",
                name="Info_achievement_list_1",
                num=500,
                type=AchievementType.ClearCount,
                target=500
            },
            new Achievement{
                id="clear_1000",
                name="Info_achievement_list_1",
                num=1000,
                type=AchievementType.ClearCount,
                target=1000
            },
            new Achievement{
                id="play_1",
                name="Info_achievement_list_4",
                num=1,
                type=AchievementType.PlayGameCount,
                target=1
            },
            new Achievement{
                id="play_30",
                name="Info_achievement_list_4",
                num=30,
                type=AchievementType.PlayGameCount,
                target=30
            },
            new Achievement{
                id="play_50",
                name="Info_achievement_list_4",
                num=50,
                type=AchievementType.PlayGameCount,
                target=50
            },
            new Achievement{
                id="combo_10",
                name="Info_achievement_list_2",
                num=10,
                type=AchievementType.ComboCount,
                progressType=AchievementProgressType.PerGame,
                target=10,
                minLevel=8,
                maxLevel=20
            },
            new Achievement{
                id="clear_50_one_game",
                name="Info_achievement_list_3",
                num=50,
                type=AchievementType.ClearCount,
                progressType=AchievementProgressType.PerGame,
                target=50,
                minLevel=6,
                maxLevel=20
            },
        };
    }

    // 增加进度
    public void AddProgress(AchievementType type, int value)
    {
        int level = StatusContant.levelIndex;

        foreach (var a in achievements)
        {
            if (a.completed)
                continue;

            if (a.type != type)
                continue;

            if (!IsLevelAllowed(a, level))
                continue;

            a.current += value;

            if (a.current >= a.target)
            {
                a.current = a.target;
                a.completed = true;
                OnAchievementComplete(a);
            }
        }

        SaveAchievements();
    }

    // 判断关卡是否允许
    bool IsLevelAllowed(Achievement a, int level)
    {
        // 优先 allowedLevels
        if (a.allowedLevels != null && a.allowedLevels.Count > 0)
        {
            return a.allowedLevels.Contains(level);
        }

        // 区间
        if (a.minLevel != 0 || a.maxLevel != 0)
        {
            if (level < a.minLevel || level > a.maxLevel)
                return false;

            return true;
        }

        // 默认全部允许
        return true;
    }

    // 单局成就重置
    public void ResetPerGameAchievements()
    {
        foreach (var a in achievements)
        {
            if (a.progressType == AchievementProgressType.PerGame)
            {
                completedThisGame.Clear();
                a.current = 0;
            }
        }
    }

    // 完成成就
    void OnAchievementComplete(Achievement a)
    {
        Debug.Log("成就完成: " + a.name);
        completedThisGame.Add(a);
        if (a != null && a.id == "pass_3")
            SkillCatalog.UnlockDoubleDrop();
    }

    /// <summary>已通关第 3 关的存档补发成就与二次掉落技能，不弹本局完成列表。</summary>
    void SyncDoubleDropUnlockFromSave()
    {
        if (!DemoGate.IsLevelCleared(ChapterUtil.TeachRotateLevelId)) return;
        SkillCatalog.UnlockDoubleDrop();
        if (achievements == null) return;
        for (int i = 0; i < achievements.Count; i++)
        {
            Achievement a = achievements[i];
            if (a == null || a.id != "pass_3" || a.completed) continue;
            a.current = Mathf.Max(1, a.target);
            a.completed = true;
            SaveAchievements();
            PlayerPrefs.Save();
            break;
        }
    }

    // 获取所有成就（给UI用）
    public List<Achievement> GetAllAchievements()
    {
        SyncDoubleDropUnlockFromSave();
        return achievements;
    }
    public List<Achievement> GetAllcompletedThisGame()
    {
        return completedThisGame;
    }
    // 保存
    public void SaveAchievements()
    {
        foreach (var a in achievements)
        {
            PlayerPrefs.SetInt(a.id + "_current", a.current);
            PlayerPrefs.SetInt(a.id + "_completed", a.completed ? 1 : 0);
        }
    }

    // 读取
    public void LoadAchievements()
    {
        foreach (var a in achievements)
        {
            a.current = PlayerPrefs.GetInt(a.id + "_current", 0);
            a.completed = PlayerPrefs.GetInt(a.id + "_completed", 0) == 1;
        }
    }

    public void ResetAllProgress()
    {
        if (achievements == null) return;
        foreach (var a in achievements)
        {
            if (a == null) continue;
            a.current = 0;
            a.completed = false;
            PlayerPrefs.DeleteKey(a.id + "_current");
            PlayerPrefs.DeleteKey(a.id + "_completed");
        }
        completedThisGame.Clear();
        SkillCatalog.ClearDoubleDropUnlock();
        PlayerPrefs.Save();
    }
    public void victoryAction()
    {
        AddProgress(AchievementType.PassLevel, 1);
    }
}