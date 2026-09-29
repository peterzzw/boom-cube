using System;
using UnityEngine;

/// <summary>
/// 总金币存档在 PlayerPrefs。关内另记未入库金币：回收方块会划进总额。
/// 第二章小节过关不入库，未结算会累积；失败或中途退出丢弃未入库部分。
/// </summary>
public static class GoldWallet
{
    const string PrefKey = "BoomCube.Gold";
    const string Seeded20kKey = "BoomCube.Gold.Seeded20k";
    const string LocalForceKey = "BoomCube.Gold.Local3232323";
    const string ClearedZeroKey = "BoomCube.Gold.ClearedZero.20260914";
    const int StartGold = 20000;

    static int s_runGold;
    static bool s_runCommitted;

    public static event Action OnChanged;

    public static int Get()
    {
        if (PlayerPrefs.GetInt(ClearedZeroKey, 0) == 0)
        {
            PlayerPrefs.SetInt(ClearedZeroKey, 1);
            PlayerPrefs.SetInt(Seeded20kKey, 1);
            PlayerPrefs.SetInt(LocalForceKey, 1);
            Set(0);
            return 0;
        }

        if (PlayerPrefs.GetInt(Seeded20kKey, 0) == 0)
        {
            PlayerPrefs.SetInt(Seeded20kKey, 1);
            Set(StartGold);
            return StartGold;
        }

        return Mathf.Max(0, PlayerPrefs.GetInt(PrefKey, StartGold));
    }

    /// <summary>本局已飞到的金币（未过关不进总额）。</summary>
    public static int GetRun() => Mathf.Max(0, s_runGold);

    public static void BeginRun()
    {
        s_runGold = 0;
        s_runCommitted = false;
    }

    public static void AddRun(int delta)
    {
        AddRun(delta, "other");
    }

    public static void AddRun(int delta, string source)
    {
        if (delta <= 0)
            return;
        s_runGold += delta;
        AnalyticsManager.Instance?.NotifyCoinEarn(delta, source);
        if (s_runCommitted)
            AddInternal(delta, false);
    }

    /// <summary>拿走本局金币（不入总额）。飞行动画落地后再 Add。</summary>
    public static int TakeRun()
    {
        int n = Mathf.Max(0, s_runGold);
        s_runGold = 0;
        if (s_runCommitted)
            return 0;
        return n;
    }

    /// <summary>
    /// 小节结算：把指定数量的未入库金币划进总额。
    /// 不结束本局，技能折现仍等整次 Run 结束。
    /// </summary>
    public static int CommitSection(int amount)
    {
        if (s_runCommitted)
            return 0;
        amount = Mathf.Clamp(amount, 0, s_runGold);
        if (amount <= 0)
            return 0;
        s_runGold -= amount;
        AddInternal(amount, false);
        return amount;
    }

    /// <summary>通关回收：把剩下的未入库金币全部划进总额。</summary>
    public static int CommitAllRun()
    {
        return CommitSection(GetRun());
    }

    /// <summary>过关结算：本局金币 + 技能兑换，一次性加进总额。重复调用无效。</summary>
    public static int CommitRunWithBonus(int bonus)
    {
        if (s_runCommitted)
            return 0;
        s_runCommitted = true;
        int n = Mathf.Max(0, s_runGold) + Mathf.Max(0, bonus);
        if (n > 0)
        {
            AddInternal(n, false);
            AnalyticsManager.Instance?.NotifyCoinSettle(n);
        }
        return n;
    }

    /// <summary>过关结算：把本局金币一次性加进总额。重复调用无效。</summary>
    public static int CommitRun()
    {
        return CommitRunWithBonus(0);
    }

    public static void Set(int amount)
    {
        PlayerPrefs.SetInt(PrefKey, Mathf.Max(0, amount));
        PlayerPrefs.Save();
        OnChanged?.Invoke();
    }

    public static void Add(int delta)
    {
        AddInternal(delta, true);
    }

    static void AddInternal(int delta, bool trackEarn)
    {
        if (delta == 0)
            return;
        Set(Get() + delta);
        if (trackEarn && delta > 0)
            AnalyticsManager.Instance?.NotifyCoinEarn(delta, "other");
    }

    public static void AddSilent(int delta)
    {
        AddInternal(delta, false);
    }

    public static bool TrySpend(int cost)
    {
        return TrySpend(cost, "other", null);
    }

    public static bool TrySpend(int cost, string source, string skillId)
    {
        if (cost <= 0)
            return true;
        int n = Get();
        if (n < cost)
            return false;
        Set(n - cost);
        AnalyticsManager.Instance?.NotifyCoinSpend(cost, source, skillId);
        return true;
    }

    static Sprite s_coinSprite;

    public static Sprite GetCoinSprite()
    {
        if (s_coinSprite != null)
            return s_coinSprite;
        var src = Resources.Load<Texture2D>("UI/skill_coin");
        if (src == null)
            return null;
        var tex = new Texture2D(src.width, src.height, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Bilinear;
        tex.wrapMode = TextureWrapMode.Clamp;
        Color[] px = src.GetPixels();
        for (int i = 0; i < px.Length; i++)
        {
            if (px[i].r < 0.08f && px[i].g < 0.08f && px[i].b < 0.08f)
                px[i] = Color.clear;
        }
        tex.SetPixels(px);
        tex.Apply(false, false);
        s_coinSprite = Sprite.Create(tex, new Rect(0f, 0f, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f);
        s_coinSprite.name = "skill_coin";
        return s_coinSprite;
    }

    public static Texture2D GetCoinTexture()
    {
        Sprite s = GetCoinSprite();
        return s != null ? s.texture : null;
    }
}
