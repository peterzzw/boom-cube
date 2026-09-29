using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 全局按钮点击音。定期重新挂接，避免业务代码重置 onClick 后丢失音效。
/// </summary>
public class UiButtonClickSfx : MonoBehaviour
{
    const float RescanInterval = 0.35f;
    const float HoverDedup = 0.06f;
    const float ClickDedup = 0.08f;

    static float lastHoverUnscaled = -1f;
    static float lastClickUnscaled = -1f;
    static float suppressClickUntil = -1f;

    float nextScan;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Bootstrap()
    {
        if (Object.FindObjectOfType<UiButtonClickSfx>() != null) return;
        var go = new GameObject(nameof(UiButtonClickSfx));
        Object.DontDestroyOnLoad(go);
        go.AddComponent<UiButtonClickSfx>();
    }

    void Update()
    {
        if (Time.unscaledTime < nextScan) return;
        nextScan = Time.unscaledTime + RescanInterval;
        HookAllButtons();
    }

    void HookAllButtons()
    {
        Button[] buttons = Resources.FindObjectsOfTypeAll<Button>();
        for (int i = 0; i < buttons.Length; i++)
        {
            Button btn = buttons[i];
            if (btn == null) continue;
            GameObject go = btn.gameObject;
            if (go == null) continue;
            // 跳过未实例化的资源/预制体
            if ((go.hideFlags & HideFlags.NotEditable) != 0) continue;
            if (!go.scene.IsValid()) continue;

            // 先 Remove 再 Add，防止重复，且能在 onClick 被整体替换后重新挂上
            btn.onClick.RemoveListener(PlayClick);
            // 选技能 / 补给页自己决定何时播点击音，槽满提示不能再叠一层
            if (btn.GetComponentInParent<SkillPickPageUi>() != null) continue;
            if (btn.GetComponentInParent<HouseSupplyUi>() != null) continue;
            btn.onClick.AddListener(PlayClick);
        }
    }

    /// <summary>业务侧重置 onClick 后立刻补上点击音。</summary>
    public static void Bind(Button btn)
    {
        if (btn == null) return;
        btn.onClick.RemoveListener(PlayClick);
        btn.onClick.AddListener(PlayClick);
    }

    /// <summary>仅供首页按钮调用。</summary>
    public static void PlayHover()
    {
        float now = Time.unscaledTime;
        if (now - lastHoverUnscaled < HoverDedup) return;
        lastHoverUnscaled = now;

        if (MusicManager.Instance == null) return;
        try { MusicManager.Instance.ButtonHoverMusic(); }
        catch { /* ignore */ }
    }

    /// <summary>弹窗等拒绝反馈期间不播点击音。</summary>
    public static void SuppressClick()
    {
        suppressClickUntil = Time.unscaledTime + 0.2f;
    }

    public static void PlayClick()
    {
        if (Level1.UsesShortGuideAdvanceClick)
        {
            PlayClickShort();
            return;
        }

        float now = Time.unscaledTime;
        if (now < suppressClickUntil) return;
        if (now - lastClickUnscaled < ClickDedup) return;
        lastClickUnscaled = now;

        if (MusicManager.Instance == null) return;
        try { MusicManager.Instance.ButtonClickMusic(); }
        catch { /* ignore */ }
    }

    /// <summary>极短点击：给马上被下一层弹窗截断的按钮。</summary>
    public static void PlayClickShort()
    {
        float now = Time.unscaledTime;
        if (now < suppressClickUntil) return;
        if (now - lastClickUnscaled < ClickDedup) return;
        lastClickUnscaled = now;

        if (MusicManager.Instance == null) return;
        try { MusicManager.Instance.ButtonClickTapMusic(); }
        catch { /* ignore */ }
    }

    public static void PlayPopupAppear()
    {
        if (MusicManager.Instance == null) return;
        try { MusicManager.Instance.GuidePopupAppear(); }
        catch { /* ignore */ }
    }

    public static void PlayPopupFly()
    {
        if (MusicManager.Instance == null) return;
        try { MusicManager.Instance.GuidePopupFly(); }
        catch { /* ignore */ }
    }
}
