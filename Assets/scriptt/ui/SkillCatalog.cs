using UnityEngine;

/// <summary>
/// 首页技能列表：20 个技能格。0–6 会随关卡开放，其余未解锁。
/// 第 4 关前三个；第 5 关第 4–5 个；第 6 关第 6 个；第 7 关第 7 个。
/// </summary>
public static class SkillCatalog
{
    public const int Count = 20;
    public const int UnlockedCount = 7;
    const int CampaignMaxLevelId = 60;
    const string PrefKey = "BoomCube.SkillOwned.";

    static readonly string[] DefaultNames =
    {
        "二次掉落", "范围消除", "方位合并", "方位消除",
        "范围合并", "全局崩塌", "智能填充", "未解锁",
        "未解锁", "未解锁", "未解锁", "未解锁",
        "未解锁", "未解锁", "未解锁", "未解锁",
        "未解锁", "未解锁", "未解锁", "未解锁"
    };

    static readonly string[] DefaultDescs =
    {
        "加速砸下，瞬间落地", "落地由内向外炸开三圈", "同排同列同纵吸过来重合", "落下后消除同排、同列、同纵的方块",
        "3格内方块吸过来重合消除", "落地后整场震塌，与消除三排相同",
        "选中时下落块闪烁，确认后飞向能凑满整行整列的空位", "",
        "", "", "", "",
        "", "", "", "",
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

    /// <summary>进关携带费用：仅已开放技能。0–6 为 50 / 100 / 150 / 100 / 200 / 250 / 200。</summary>
    public static int GetUseCost(int index)
    {
        if (index < 0 || index >= UnlockedCount) return 0;
        if (index == 0) return 50;
        if (index == 1) return 100;
        if (index == 2) return 150;
        if (index == 3) return 100;
        if (index == 4) return 200;
        if (index == 5) return 250;
        if (index == 6) return 200;
        return 0;
    }

    /// <summary>技能随关卡开放：0–2 第 4 关，3–4 第 5 关，5 第 6 关，6 第 7 关。</summary>
    public static int GetUnlockLevel(int index)
    {
        if (index < 0 || index >= UnlockedCount) return int.MaxValue;
        if (index <= 2) return 4;
        if (index <= 4) return 5;
        if (index == 5) return 6;
        return 7;
    }

    /// <summary>进关选技能只看本关；未在进关流程时看通关进度。</summary>
    static int GetViewLevel()
    {
        int playing = StatusContant.levelIndex;
        if (playing >= 1 && playing <= CampaignMaxLevelId
            && SkillLoadout.GetMaxPicksForLevel(playing) > 0)
            return playing;

        if (DemoGate.IsLevelCleared(6)) return 7;
        if (DemoGate.IsLevelCleared(5)) return 6;
        if (DemoGate.IsLevelCleared(4)) return 5;
        if (DemoGate.IsLevelCleared(3)) return 4;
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
