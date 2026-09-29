using UnityEngine;

/// <summary>
/// 首页技能列表：20 个技能格。0–11 会随关卡开放，其余未解锁。
/// 第 5 关前三个+被动方位合并；第 6 关第 4–5 个+被动方位消除/范围合并；第 7 关崩塌；第 8 关智能填充、被动范围消除/智能填充、传递消除。
/// </summary>
public static class SkillCatalog
{
    public const int Count = 20;
    public const int UnlockedCount = 13;
    const int CampaignMaxLevelId = 60;
    const string PrefKey = "BoomCube.SkillOwned.";

    static readonly string[] DefaultNames =
    {
        "二次掉落", "范围消除", "方位合并", "方位消除",
        "范围合并", "全局崩塌", "智能填充", "被动范围消除",
        "被动方位消除", "被动方位合并", "被动范围合并", "被动智能填充",
        "传递消除", "未解锁", "未解锁", "未解锁",
        "未解锁", "未解锁", "未解锁", "未解锁"
    };

    static readonly string[] IconResources =
    {
        "UI/skill_double_drop",
        "UI/skill_range_blast",
        "UI/skill_block_merge",
        "UI/skill_omni_clear",
        "UI/skill_block_merge",
        "UI/skill_global_collapse",
        "",
        "UI/skill_range_blast",
        "UI/skill_omni_clear",
        "UI/skill_block_merge",
        "UI/skill_block_merge",
        "",
        ""
    };

    static readonly string[] DefaultDescs =
    {
        "加速砸下，瞬间落地", "落地由内向外炸开三圈", "同排同列同纵吸过来重合", "落下后消除同排、同列、同纵的方块",
        "3格内方块吸过来重合消除", "落地后整场震塌，与消除三排相同",
        "选中时下落块闪烁，确认后飞向能凑满整行整列的空位",
        "落地不炸，被消除后整组一起由内向外炸三圈",
        "落地不消，被消除后整组一起清同排同列同纵",
        "落地不合，被消除后整组一起同排同列同纵吸过来",
        "落地不合，被消除后整组一起将3格内吸过来",
        "落地不飞，被消除后整组一起飞向能凑满整行整列的空位",
        "落地后沿六面搜出最长相邻路线，整路高亮后再按顺序逐个消除",
        "", "", "",
        "", "", "", ""
    };

    public static string GetName(int index)
    {
        if (index < 0 || index >= Count) return "";
        if (index >= UnlockedCount) return LockedLabel();
        string key = "SkillList_Name_" + index.ToString("00");
        string t = LocalizationManager.GetText(key);
        if (string.IsNullOrEmpty(t) || t == key) return DefaultNames[index];
        return t;
    }

    public static string GetDesc(int index)
    {
        if (index < 0 || index >= Count) return "";
        if (index >= UnlockedCount) return "";
        string key = "SkillList_Desc_" + index.ToString("00");
        string t = LocalizationManager.GetText(key);
        if (string.IsNullOrEmpty(t) || t == key) return DefaultDescs[index];
        return t;
    }

    static string LockedLabel()
    {
        string t = LocalizationManager.GetText("SkillList_LockedOverlay");
        if (string.IsNullOrEmpty(t) || t == "SkillList_LockedOverlay") return "未解锁";
        return t;
    }

    public static bool IsCatalogUnlocked(int index) =>
        IsOwned(index);

    /// <summary>进关携带费用：仅已开放技能。0–12 为 50 / 100 / 150 / 100 / 200 / 250 / 200 / 100 / 100 / 150 / 200 / 200 / 150。</summary>
    public static int GetUseCost(int index)
    {
        if (index < 0 || index >= UnlockedCount) return 0;
        if (index == 0) return 50;
        if (index == 1 || index == 3 || index == 7 || index == 8) return 100;
        if (index == 2 || index == 9 || index == 12) return 150;
        if (index == 4 || index == 6 || index == 10 || index == 11) return 200;
        if (index == 5) return 250;
        return 0;
    }

    /// <summary>技能随关卡开放：0–2、9 第 5 关；3–4、8、10 第 6 关；5 第 7 关；6–7、11–12 第 8 关。</summary>
    public static int GetUnlockLevel(int index)
    {
        if (index < 0 || index >= UnlockedCount) return int.MaxValue;
        if (index <= 2 || index == 9) return 5;
        if (index <= 4 || index == 8 || index == 10) return 6;
        if (index == 5) return 7;
        return 8;
    }

        /// <summary>进关选技能只看本关；未在进关流程时看通关进度。第二章按第一章前八关技能全开。</summary>
        static int GetViewLevel()
        {
            int playing = StatusContant.levelIndex;
            if (playing == RoguelikeMap.EncounterLevelId || ChapterUtil.GetChapter(playing) == 2)
                return 8;

            if (playing >= 1 && playing <= CampaignMaxLevelId
                && SkillLoadout.GetMaxPicksForLevel(playing) > 0)
                return playing;

            if (DemoGate.IsLevelCleared(7)) return 8;
            if (DemoGate.IsLevelCleared(6)) return 7;
            if (DemoGate.IsLevelCleared(5)) return 6;
            if (DemoGate.IsLevelCleared(4)) return 5;
            return 0;
        }

    public static bool IsOwned(int index)
    {
        if (index < 0 || index >= Count) return false;
        if (index >= UnlockedCount) return false;
        return GetViewLevel() >= GetUnlockLevel(index);
    }

    /// <summary>当前关（或当前进度）刚解锁的技能，用于选技能页高亮。</summary>
    public static bool IsNewUnlock(int index)
    {
        if (!IsOwned(index)) return false;
        return GetUnlockLevel(index) == GetViewLevel();
    }

    static Sprite s_newBadge;

    public static Sprite GetNewBadgeSprite()
    {
        if (s_newBadge != null) return s_newBadge;
        const int w = 108;
        const int h = 40;
        const float rad = 8f;
        const float scale = 4f;
        const float gap = 3f;
        var tex = new Texture2D(w, h, TextureFormat.ARGB32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        tex.filterMode = FilterMode.Bilinear;
        Color fill = Color.white;
        Color ink = new Color(0.02f, 0.32f, 0.62f, 1f);
        int[] glyph =
        {
            1,0,0,0,1, 1,1,1,1,1, 1,0,0,0,1,
            1,1,0,0,1, 1,0,0,0,0, 1,0,0,0,1,
            1,0,1,0,1, 1,0,0,0,0, 1,0,0,0,1,
            1,0,0,1,1, 1,1,1,1,0, 1,0,1,0,1,
            1,0,0,0,1, 1,0,0,0,0, 1,0,1,0,1,
            1,0,0,0,1, 1,0,0,0,0, 1,1,0,1,1,
            1,0,0,0,1, 1,1,1,1,1, 1,0,0,0,1
        };
        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++)
            {
                float px = x + 0.5f;
                float py = y + 0.5f;
                float dx = Mathf.Abs(px - w * 0.5f) - (w * 0.5f - rad);
                float dy = Mathf.Abs(py - h * 0.5f) - (h * 0.5f - rad);
                dx = Mathf.Max(dx, 0f);
                dy = Mathf.Max(dy, 0f);
                if (dx * dx + dy * dy > rad * rad)
                {
                    tex.SetPixel(x, y, Color.clear);
                    continue;
                }
                float letterW = 5f * scale;
                float total = 3f * letterW + 2f * gap;
                float gx0 = (w - total) * 0.5f;
                float gy0 = (h - 7f * scale) * 0.5f;
                bool letter = false;
                for (int row = 0; row < 7 && !letter; row++)
                {
                    for (int col = 0; col < 15; col++)
                    {
                        if (glyph[row * 15 + col] == 0) continue;
                        int li = col / 5;
                        int lc = col % 5;
                        float lx = gx0 + li * (letterW + gap) + lc * scale;
                        float ly = gy0 + (6 - row) * scale;
                        if (px >= lx && px < lx + scale && py >= ly && py < ly + scale)
                        {
                            letter = true;
                            break;
                        }
                    }
                }
                tex.SetPixel(x, y, letter ? ink : fill);
            }
        }
        tex.Apply(false, false);
        s_newBadge = Sprite.Create(tex, new Rect(0f, 0f, w, h), new Vector2(0.5f, 0.5f), 100f);
        s_newBadge.name = "SkillNewBadge";
        return s_newBadge;
    }

    public static void SetOwned(int index, bool owned)
    {
        if (index < 0 || index >= UnlockedCount) return;
        PlayerPrefs.SetInt(PrefKey + index, owned ? 1 : 0);
        PlayerPrefs.Save();
    }

    public static bool IsPassive(int index) => index >= 7 && index <= 11;

    public static string GetIconResource(int index)
    {
        if (index < 0 || index >= IconResources.Length) return "";
        return IconResources[index];
    }

    public static void UnlockDoubleDrop()
    {
        SetOwned(0, true);
    }

    public static void ClearDoubleDropUnlock()
    {
        PlayerPrefs.DeleteKey(PrefKey + 0);
        PlayerPrefs.Save();
    }
}
