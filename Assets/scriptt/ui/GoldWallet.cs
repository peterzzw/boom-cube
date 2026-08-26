using UnityEngine;

/// <summary>玩家金币余额，存档在 PlayerPrefs。</summary>
public static class GoldWallet
{
    const string PrefKey = "BoomCube.Gold";
    const string Seeded20kKey = "BoomCube.Gold.Seeded20k";
    const int StartGold = 20000;

    public static int Get()
    {
        if (PlayerPrefs.GetInt(Seeded20kKey, 0) == 0)
        {
            PlayerPrefs.SetInt(Seeded20kKey, 1);
            Set(StartGold);
            return StartGold;
        }
        return Mathf.Max(0, PlayerPrefs.GetInt(PrefKey, StartGold));
    }

    public static void Set(int amount)
    {
        PlayerPrefs.SetInt(PrefKey, Mathf.Max(0, amount));
        PlayerPrefs.Save();
    }

    public static void Add(int delta)
    {
        Set(Get() + delta);
    }

    public static bool TrySpend(int cost)
    {
        if (cost <= 0)
            return true;
        int n = Get();
        if (n < cost)
            return false;
        Set(n - cost);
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
}
