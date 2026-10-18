using DG.Tweening;
using UnityEngine;

/// <summary>
/// 右侧设置栏：button1→MoveRight 展开，button2→LeftRight 收起。
/// </summary>
public class PanelMove : MonoBehaviour
{
    public RectTransform panel;
    public GameObject button1;
    public GameObject button2;
    /// <summary>1=收起，2=展开。</summary>
    public int index = 1;

    const float ExpandX = 305f;
    const float ExpandY = -100f;
    const float AnimDur = 0.5f;

    static readonly Vector2 CollapsedPos = Vector2.zero;
    Tween delayTween;

    void Start()
    {
        SettingKeyViewOnly.Apply(this);
    }

    void Awake()
    {
        if (panel == null)
            panel = GetComponent<RectTransform>();
        SnapCollapsed();
    }

    void OnDisable()
    {
        CancelDelayedMoveRight();
    }

    /// <summary>立刻展开到完整按键说明面板（引导挖洞用）。</summary>
    public void SnapExpanded()
    {
        CancelDelayedMoveRight();
        if (panel == null)
            panel = GetComponent<RectTransform>();
        if (panel == null) return;

        DOTween.Kill(panel);
        DOTween.Kill(this);
        index = 2;
        panel.anchoredPosition = new Vector2(CollapsedPos.x + ExpandX, CollapsedPos.y + ExpandY);
        if (button1 != null) button1.SetActive(false);
        if (button2 != null) button2.SetActive(true);
        SettingKeyViewOnly.RefreshIcons(this);
    }

    /// <summary>立刻收到收起态。</summary>
    public void SnapCollapsed()
    {
        CancelDelayedMoveRight();
        if (panel == null)
            panel = GetComponent<RectTransform>();
        if (panel == null) return;

        DOTween.Kill(panel);
        DOTween.Kill(this);
        index = 1;
        panel.anchoredPosition = CollapsedPos;
        if (button1 != null) button1.SetActive(true);
        if (button2 != null) button2.SetActive(false);
        SettingKeyViewOnly.RefreshIcons(this);
    }

    public void ForceCollapse(bool immediate = true)
    {
        SnapCollapsed();
    }

    /// <summary>开始游戏后 delaySec 秒调用 MoveRight（展开修改按键）。</summary>
    public void ScheduleMoveRightAfter(float delaySec = 2f)
    {
        CancelDelayedMoveRight();
        SnapCollapsed();
        delayTween = DOVirtual.DelayedCall(delaySec, () =>
        {
            delayTween = null;
            MoveRight();
        }).SetUpdate(true).SetId(this);
    }

    public void CancelDelayedMoveRight()
    {
        if (delayTween != null && delayTween.IsActive())
            delayTween.Kill();
        delayTween = null;
        DOTween.Kill(this, complete: false);
    }

    /// <summary>展开（齿轮 button1 OnClick）。第 5–8 关保持在画面上，不再滑出。</summary>
    public void MoveRight()
    {
        if (ChapterUtil.HidesSettingKeyPanel || ChapterUtil.KeepsKeyPanelExpanded)
            return;
        if (panel == null) return;
        if (index == 2) return; // 已展开

        DOTween.Kill(panel);
        index = 2;
        panel.DOAnchorPosX(CollapsedPos.x + ExpandX, AnimDur)
            .SetUpdate(true)
            .SetId(panel)
            .OnComplete(() =>
            {
                if (button1 != null) button1.SetActive(false);
                if (button2 != null) button2.SetActive(true);
                SettingKeyViewOnly.RefreshIcons(this);
                panel.DOAnchorPosY(CollapsedPos.y + ExpandY, AnimDur)
                    .SetUpdate(true)
                    .SetId(panel);
            });
    }

    /// <summary>收起（齿轮 button2 OnClick）。</summary>
    public void LeftRight()
    {
        if (panel == null) return;
        if (index != 2)
        {
            SnapCollapsed();
            return;
        }

        DOTween.Kill(panel);
        index = 1;
        panel.DOAnchorPosY(CollapsedPos.y, AnimDur)
            .SetUpdate(true)
            .SetId(panel)
            .OnComplete(() =>
            {
                if (button1 != null) button1.SetActive(true);
                if (button2 != null) button2.SetActive(false);
                SettingKeyViewOnly.RefreshIcons(this);
                panel.DOAnchorPosX(CollapsedPos.x, AnimDur)
                    .SetUpdate(true)
                    .SetId(panel)
                    .OnComplete(() =>
                    {
                        panel.anchoredPosition = CollapsedPos;
                    });
            });
    }
}
