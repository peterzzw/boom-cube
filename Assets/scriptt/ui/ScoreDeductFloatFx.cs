using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 扣分数字：钉在回收方块当时的屏幕位置上飘过，不跟随方块飞走。
/// </summary>
public static class ScoreDeductFloatFx
{
    const float RisePx = 86f;
    const float DriftPx = 18f;
    const float Life = 1.05f;
    static readonly Color TextColor = new Color(1f, 0.32f, 0.28f, 1f);

    static RectTransform layerRt;
    static Canvas hudCanvas;

    public static void PlayAtWorlds(IList<Vector3> worlds, int amountEach)
    {
        if (amountEach <= 0 || worlds == null || worlds.Count == 0)
            return;
        if (!EnsureLayer())
            return;

        Camera worldCam = Camera.main;
        if (worldCam == null)
            worldCam = Object.FindObjectOfType<Camera>();
        if (worldCam == null)
            return;

        for (int i = 0; i < worlds.Count; i++)
            SpawnOne(worlds[i], amountEach, worldCam, i);
    }

    public static void PlayAtWorlds(IList<Vector3> worlds, IList<int> amounts)
    {
        if (worlds == null || amounts == null || worlds.Count == 0)
            return;
        if (!EnsureLayer())
            return;

        Camera worldCam = Camera.main;
        if (worldCam == null)
            worldCam = Object.FindObjectOfType<Camera>();
        if (worldCam == null)
            return;

        int n = Mathf.Min(worlds.Count, amounts.Count);
        for (int i = 0; i < n; i++)
        {
            if (amounts[i] > 0)
                SpawnOne(worlds[i], amounts[i], worldCam, i);
        }
    }

    static void SpawnOne(Vector3 world, int amount, Camera worldCam, int index)
    {
        if (amount <= 0 || layerRt == null)
            return;

        world.y += 0.55f;
        if (!TryWorldToLayer(world, worldCam, out Vector2 start))
            return;

        var go = new GameObject("DeductFloat", typeof(RectTransform), typeof(CanvasGroup));
        go.transform.SetParent(layerRt, false);
        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 0.5f);
        rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = new Vector2(160f, 64f);
        rt.anchoredPosition = start;
        rt.localScale = Vector3.one * 0.72f;

        var group = go.GetComponent<CanvasGroup>();
        group.blocksRaycasts = false;
        group.interactable = false;
        group.alpha = 1f;

        var textGo = new GameObject("Label", typeof(RectTransform), typeof(CanvasRenderer), typeof(Text), typeof(Outline));
        textGo.transform.SetParent(rt, false);
        var textRt = textGo.GetComponent<RectTransform>();
        textRt.anchorMin = Vector2.zero;
        textRt.anchorMax = Vector2.one;
        textRt.offsetMin = Vector2.zero;
        textRt.offsetMax = Vector2.zero;

        var label = textGo.GetComponent<Text>();
        label.font = UiNumberFont.GetLegacy();
        label.fontSize = 36;
        label.fontStyle = FontStyle.Bold;
        label.alignment = TextAnchor.MiddleCenter;
        label.color = TextColor;
        label.raycastTarget = false;
        label.horizontalOverflow = HorizontalWrapMode.Overflow;
        label.verticalOverflow = VerticalWrapMode.Overflow;
        label.text = "-" + amount;

        var outline = textGo.GetComponent<Outline>();
        outline.effectColor = new Color(0.12f, 0.02f, 0.02f, 0.85f);
        outline.effectDistance = new Vector2(1.4f, -1.4f);

        float drift = (index % 2 == 0 ? -1f : 1f) * (6f + index * 3f);
        drift = Mathf.Clamp(drift, -DriftPx, DriftPx);
        Vector2 end = start + new Vector2(drift, RisePx);

        Sequence seq = DOTween.Sequence().SetUpdate(true).SetTarget(rt);
        seq.Append(rt.DOScale(1.08f, 0.16f).SetEase(Ease.OutBack));
        seq.Join(rt.DOAnchorPos(end, Life).SetEase(Ease.OutCubic));
        seq.Insert(Life * 0.42f, group.DOFade(0f, Life * 0.58f).SetEase(Ease.InQuad));
        seq.OnComplete(() =>
        {
            if (go != null)
                Object.Destroy(go);
        });
        seq.OnKill(() =>
        {
            if (go != null)
                Object.Destroy(go);
        });
    }

    static bool TryWorldToLayer(Vector3 world, Camera worldCam, out Vector2 local)
    {
        local = Vector2.zero;
        Vector3 screen = worldCam.WorldToScreenPoint(world);
        if (screen.z < 0f)
            screen.z = 0.1f;
        Camera uiCam = null;
        if (hudCanvas != null && hudCanvas.renderMode != RenderMode.ScreenSpaceOverlay)
            uiCam = hudCanvas.worldCamera != null ? hudCanvas.worldCamera : worldCam;
        return RectTransformUtility.ScreenPointToLocalPointInRectangle(layerRt, screen, uiCam, out local);
    }

    static bool EnsureLayer()
    {
        LevelScorePanel.EnsureVisible();
        RectTransform score = LevelScorePanel.TryGetScoreBoxRect()
            ?? LevelScorePanel.GetBlockGoalBoxRect();
        if (score == null)
            return false;

        Canvas canvas = score.GetComponentInParent<Canvas>();
        if (canvas == null)
            return false;

        if (layerRt != null && hudCanvas == canvas && layerRt.gameObject != null)
            return true;

        hudCanvas = canvas;
        Transform existing = canvas.transform.Find("ScoreDeductFloatLayer");
        if (existing != null)
        {
            layerRt = existing as RectTransform;
            return layerRt != null;
        }

        var go = new GameObject("ScoreDeductFloatLayer", typeof(RectTransform), typeof(Canvas));
        go.transform.SetParent(canvas.transform, false);
        layerRt = go.GetComponent<RectTransform>();
        layerRt.anchorMin = Vector2.zero;
        layerRt.anchorMax = Vector2.one;
        layerRt.offsetMin = Vector2.zero;
        layerRt.offsetMax = Vector2.zero;
        var sub = go.GetComponent<Canvas>();
        sub.overrideSorting = true;
        sub.sortingOrder = canvas.sortingOrder + 24;
        return true;
    }
}
