// SPDX-License-Identifier: MIT
// Copyright (c) 2026 boom-cube contributors
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 无限模式失败页：在 defeat 面板上显示本局总得分。
/// </summary>
public static class EndlessDefeatScoreUi
{
    const string NodeName = "EndlessTotalScore";
    const string FontResourcePath = "Fonts/AlibabaPuHuiTi-3-55-Regular SDF";

    public static void Sync()
    {
        Transform defeatRoot = FindDefeatRoot();
        if (defeatRoot == null) return;

        Transform existing = defeatRoot.Find(NodeName);
        if (!EndlessMode.Active)
        {
            if (existing != null)
                existing.gameObject.SetActive(false);
            return;
        }

        TextMeshProUGUI tmp = EnsureLabel(defeatRoot, existing);
        if (tmp == null) return;

        int score = Score2Manager.Instance != null
            ? Score2Manager.Instance.LogicalScore
            : 0;
        string template = LocalizationManager.GetText("Endless_TotalScore");
        if (string.IsNullOrEmpty(template) || template == "Endless_TotalScore")
            tmp.text = "总得分 " + score;
        else
            tmp.text = string.Format(template, score);
        tmp.gameObject.SetActive(true);
    }

    static TextMeshProUGUI EnsureLabel(Transform defeatRoot, Transform existing)
    {
        if (existing != null)
            return existing.GetComponent<TextMeshProUGUI>();

        var go = new GameObject(NodeName, typeof(RectTransform), typeof(TextMeshProUGUI));
        go.transform.SetParent(defeatRoot, false);
        go.transform.SetAsLastSibling();

        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 0.5f);
        rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = new Vector2(0f, 120f);
        rt.sizeDelta = new Vector2(720f, 80f);

        var tmp = go.GetComponent<TextMeshProUGUI>();
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.fontSize = 48f;
        tmp.fontStyle = FontStyles.Bold;
        tmp.color = new Color(1f, 0.92f, 0.2f, 1f);
        tmp.raycastTarget = false;
        tmp.enableWordWrapping = false;
        tmp.overflowMode = TextOverflowModes.Overflow;

        var font = Resources.Load<TMP_FontAsset>(FontResourcePath);
        if (font == null)
            font = LocalizationManager.GetChineseUiFont();
        if (font == null)
            font = TMP_Settings.defaultFontAsset;
        LocalizationManager.ApplyFont(tmp, font);

        // 保证在黑底之上
        var outline = go.AddComponent<Outline>();
        outline.effectColor = new Color(0f, 0f, 0f, 0.75f);
        outline.effectDistance = new Vector2(2f, -2f);

        return tmp;
    }

    static Transform FindDefeatRoot()
    {
        GameObject named = GameObject.Find("defeatRemark");
        if (named != null)
            return named.transform;

        // 面板未激活时 Find 找不到，扫一遍
        var all = Resources.FindObjectsOfTypeAll<Transform>();
        for (int i = 0; i < all.Length; i++)
        {
            Transform t = all[i];
            if (t == null || t.name != "defeatRemark") continue;
            if (!t.gameObject.scene.IsValid()) continue;
            return t;
        }
        return null;
    }
}
