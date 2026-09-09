using System.Collections;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 第 2 / 第 3 关：齿轮旁每隔 30 秒弹出「点击展开随时可修改」。
/// </summary>
public class SettingsGearExpandHint : MonoBehaviour
{
    const float Interval = 30f;
    const float Visible = 3.6f;
    const string HintName = "SettingsGearExpandHintBubble";
    const string LocKey = "Info_SettingsGearHint";

    PanelMove panelMove;
    RectTransform bubbleRt;
    CanvasGroup group;
    Text label;
    Sequence popSeq;
    Coroutine loop;

    public static bool ShouldRun()
    {
        if (EndlessMode.Active) return false;
        int lv = StatusContant.levelIndex;
        return lv == 2 || lv == 3;
    }

    public static void StartIfNeeded(PanelMove move)
    {
        Stop();
        if (move == null || !ShouldRun()) return;
        var hint = move.GetComponent<SettingsGearExpandHint>();
        if (hint == null)
            hint = move.gameObject.AddComponent<SettingsGearExpandHint>();
        hint.Begin(move);
    }

    public static void Stop()
    {
        var all = Object.FindObjectsOfType<SettingsGearExpandHint>(true);
        for (int i = 0; i < all.Length; i++)
        {
            if (all[i] != null)
                all[i].Halt();
        }
    }

    public static void HideIfShowing()
    {
        var all = Object.FindObjectsOfType<SettingsGearExpandHint>(true);
        for (int i = 0; i < all.Length; i++)
        {
            if (all[i] != null)
                all[i].HideImmediate();
        }
    }

    void Begin(PanelMove move)
    {
        panelMove = move;
        EnsureBubble();
        HideImmediate();
        if (loop != null)
            StopCoroutine(loop);
        if (isActiveAndEnabled)
            loop = StartCoroutine(Loop());
    }

    void Halt()
    {
        if (loop != null)
        {
            StopCoroutine(loop);
            loop = null;
        }
        HideImmediate();
    }

    void OnDisable()
    {
        Halt();
    }

    IEnumerator Loop()
    {
        var wait = new WaitForSeconds(Interval);
        while (enabled)
        {
            yield return wait;
            TryShow();
        }
    }

    void TryShow()
    {
        if (!ShouldRun())
            return;
        if (panelMove == null)
            return;
        if (ResolveGear() == null)
            return;
        ShowPop();
    }

    void ShowPop()
    {
        EnsureBubble();
        if (bubbleRt == null || group == null || label == null)
            return;

        PlaceBesideGear();
        string text = LocalizationManager.GetText(LocKey);
        if (string.IsNullOrEmpty(text) || text == LocKey)
            text = "点击展开随时可修改";
        label.text = text;
        label.fontSize = 13;
        label.font = LocalizationManager.GetCurrentOsFont(14);

        if (popSeq != null && popSeq.IsActive())
            popSeq.Kill();

        bubbleRt.gameObject.SetActive(true);
        bubbleRt.SetAsLastSibling();
        group.alpha = 0f;
        bubbleRt.localScale = new Vector3(0.88f, 0.88f, 1f);

        popSeq = DOTween.Sequence().SetUpdate(true).SetId(this);
        popSeq.Append(group.DOFade(1f, 0.18f));
        popSeq.Join(bubbleRt.DOScale(1f, 0.22f).SetEase(Ease.OutBack));
        popSeq.AppendInterval(Visible);
        popSeq.Append(group.DOFade(0f, 0.28f).SetEase(Ease.InQuad));
        popSeq.OnComplete(HideImmediate);
    }

    void HideImmediate()
    {
        if (popSeq != null && popSeq.IsActive())
            popSeq.Kill();
        popSeq = null;
        if (group != null)
            group.alpha = 0f;
        if (bubbleRt != null)
            bubbleRt.gameObject.SetActive(false);
    }

    void EnsureBubble()
    {
        if (bubbleRt != null && label != null)
            return;

        Transform gear = ResolveGear();
        if (gear == null)
            return;

        Transform holder = gear.parent != null ? gear.parent : gear;
        ClearStrayBubbles(holder, gear);

        Transform existing = holder.Find(HintName);
        GameObject go;
        if (existing != null)
        {
            go = existing.gameObject;
        }
        else
        {
            go = new GameObject(HintName, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(CanvasGroup));
            go.transform.SetParent(holder, false);
        }

        bubbleRt = go.GetComponent<RectTransform>();
        group = go.GetComponent<CanvasGroup>();
        group.blocksRaycasts = false;
        group.interactable = false;

        var bg = go.GetComponent<Image>();
        bg.sprite = WhiteSprite();
        bg.color = new Color(0f, 0f, 0f, 0.72f);
        bg.raycastTarget = false;
        bg.preserveAspect = false;
        bg.type = Image.Type.Simple;

        Transform textTr = go.transform.Find("Text");
        GameObject textGo = textTr != null ? textTr.gameObject : null;
        if (textGo == null)
        {
            textGo = new GameObject("Text", typeof(RectTransform), typeof(CanvasRenderer));
            textGo.transform.SetParent(go.transform, false);
        }

        var textRt = textGo.GetComponent<RectTransform>();
        textRt.anchorMin = Vector2.zero;
        textRt.anchorMax = Vector2.one;
        textRt.offsetMin = new Vector2(8f, 3f);
        textRt.offsetMax = new Vector2(-8f, -3f);

        label = textGo.GetComponent<Text>();
        if (label == null)
            label = textGo.AddComponent<Text>();
        label.alignment = TextAnchor.MiddleCenter;
        label.fontSize = 13;
        label.fontStyle = FontStyle.Bold;
        label.color = Color.white;
        label.raycastTarget = false;
        label.horizontalOverflow = HorizontalWrapMode.Overflow;
        label.verticalOverflow = VerticalWrapMode.Overflow;
        label.supportRichText = false;
        label.font = LocalizationManager.GetCurrentOsFont(14);

        var outline = textGo.GetComponent<Outline>();
        if (outline == null)
            outline = textGo.AddComponent<Outline>();
        outline.effectColor = new Color(0f, 0f, 0f, 0.85f);
        outline.effectDistance = new Vector2(0.6f, -0.6f);

        PlaceBesideGear();
        go.SetActive(false);
    }

    void PlaceBesideGear()
    {
        if (bubbleRt == null)
            return;
        Transform gear = ResolveGear();
        if (gear == null)
            return;

        Transform holder = gear.parent != null ? gear.parent : gear;
        if (bubbleRt.parent != holder)
            bubbleRt.SetParent(holder, false);

        var gearRt = gear as RectTransform;
        var holderRt = holder as RectTransform;
        bubbleRt.localRotation = Quaternion.identity;
        bubbleRt.localScale = Vector3.one;
        bubbleRt.sizeDelta = new Vector2(220f, 30f);
        bubbleRt.pivot = new Vector2(1f, 0.5f);

        if (gearRt == null || holderRt == null)
        {
            bubbleRt.anchorMin = bubbleRt.anchorMax = new Vector2(0f, 0.5f);
            bubbleRt.anchoredPosition = new Vector2(-8f, 0f);
            return;
        }

        bubbleRt.anchorMin = gearRt.anchorMin;
        bubbleRt.anchorMax = gearRt.anchorMax;
        float left = gearRt.anchoredPosition.x - gearRt.rect.width * gearRt.pivot.x;
        bubbleRt.anchoredPosition = new Vector2(left - 8f, gearRt.anchoredPosition.y);
    }

    void ClearStrayBubbles(Transform holder, Transform gear)
    {
        DestroyNamedChild(holder, HintName);
        if (gear != null)
            DestroyNamedChild(gear, HintName);
        if (panelMove == null)
            return;
        if (panelMove.button1 != null)
            DestroyNamedChild(panelMove.button1.transform, HintName);
        if (panelMove.button2 != null)
            DestroyNamedChild(panelMove.button2.transform, HintName);
    }

    static void DestroyNamedChild(Transform parent, string childName)
    {
        if (parent == null)
            return;
        Transform t = parent.Find(childName);
        if (t != null)
            Object.Destroy(t.gameObject);
    }

    Transform ResolveGear()
    {
        if (panelMove == null)
            return null;
        if (panelMove.button1 != null && panelMove.button1.activeInHierarchy)
            return panelMove.button1.transform;
        if (panelMove.button2 != null && panelMove.button2.activeInHierarchy)
            return panelMove.button2.transform;
        if (panelMove.button1 != null)
            return panelMove.button1.transform;
        return null;
    }

    static Sprite whiteSprite;
    static Sprite WhiteSprite()
    {
        if (whiteSprite != null) return whiteSprite;
        var tex = new Texture2D(8, 8, TextureFormat.RGBA32, false);
        var px = new Color32[64];
        for (int i = 0; i < px.Length; i++)
            px[i] = new Color32(255, 255, 255, 255);
        tex.SetPixels32(px);
        tex.Apply(false, true);
        whiteSprite = Sprite.Create(tex, new Rect(0, 0, 8, 8), new Vector2(0.5f, 0.5f), 100f);
        return whiteSprite;
    }
}
