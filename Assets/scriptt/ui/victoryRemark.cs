using UnityEngine;
using UnityEngine.UI;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using DG.Tweening;

public class victoryRemark : MonoBehaviour
{
    // Start is called before the first frame update
    public GameObject panelPrefab;
    public GameObject textbox;
    public Transform contentParent;
    public float startOffsetX = -500f;   // 左边偏移量
    public float flyTime = 0.3f;         // 单个 panel 飞入时间
    public float delayPerPanel = 0.1f;   // 每个 panel 延迟
    public TextMeshProUGUI SocreText;
    public TextMeshProUGUI TotalText;
    public TextMeshProUGUI RankingText;
    void Start()
    {
        
    }
    void OnEnable()
    {
        StripToAchievementsAndScore();
        if (textbox != null)
            textbox.gameObject.SetActive(false);
        if (contentParent != null)
        {
            for (int i = contentParent.childCount - 1; i >= 0; i--)
                Destroy(contentParent.GetChild(i).gameObject);
            contentParent.gameObject.SetActive(false);
        }
        VictoryPanelStyle.Apply(transform);
        SetPanelText();
    }
    void SetPanelText()
    {
        if (SocreText != null)
            SocreText.text = "";
        HideField(TotalText);
        HideField(RankingText);
    }

    public void ApplyLandedScore(int amount)
    {
        if (SocreText == null) return;
        SocreText.gameObject.SetActive(true);
        if (ChapterUtil.IsChapter1Level8)
        {
            SocreText.text = "";
            return;
        }
        VictoryPanelStyle.FitLandedScore(SocreText, amount);
    }

    void StripToAchievementsAndScore()
    {
        HideField(TotalText);
        HideField(RankingText);
        Transform[] all = GetComponentsInChildren<Transform>(true);
        for (int i = 0; i < all.Length; i++)
        {
            if (all[i] != null && all[i].name == "VictoryIcon")
                all[i].gameObject.SetActive(false);
        }
    }

    void HideField(TextMeshProUGUI t)
    {
        if (t == null) return;
        Transform p = t.transform.parent;
        if (p != null && (SocreText == null || p != SocreText.transform.parent))
            p.gameObject.SetActive(false);
        else
            t.gameObject.SetActive(false);
    }
    void SetAchievementIcon(Transform iconRoot, AchievementType type)
    {
        // 先全部隐藏
        for (int i = 0; i < iconRoot.childCount; i++)
        {
            iconRoot.GetChild(i).gameObject.SetActive(false);
        }

        // 根据类型显示对应节点
        string iconName = "";

        switch (type)
        {
            case AchievementType.ClearCount:
                iconName = "1";
                break;
            case AchievementType.ComboCount:
                iconName = "2";
                break;
            case AchievementType.FastDropCount:
                iconName = "3";
                break;
            case AchievementType.PlayGameCount:
                iconName = "4";
                break;
            case AchievementType.PassLevel:
                iconName = "5";
                break;
        }

        Transform icon = iconRoot.Find(iconName);
        if (icon != null)
            icon.gameObject.SetActive(true);
    }
    // Update is called once per frame
    void Update()
    {
        if (Input.GetKeyDown(KeyCode.Z))
        {
            List<GameObject> panelList = new List<GameObject>();
            DOVirtual.DelayedCall(1f, () =>
        {
            List<Achievement> totalPanels = AchievementManager.Instance.GetAllcompletedThisGame();
            for (int i = contentParent.childCount - 1; i >= 0; i--)
            {
                Transform child = contentParent.GetChild(i);
                Destroy(child.gameObject);
            }
                textbox.gameObject.SetActive(false);
            
            Sequence sequence = DOTween.Sequence();
            for (int i = 0; i < 4; i++)
            {
                GameObject panel = Instantiate(panelPrefab, contentParent);
                panel.SetActive(false);
                panel.transform.localScale = Vector3.one*3;
                panelList.Add(panel);
                Transform disc = System.Array.Find(
                    panel.GetComponentsInChildren<Transform>(true),
                    t => t.name == "disc"
                );
                if (disc != null)
                {
                    TextMeshProUGUI txt = disc.GetComponentInChildren<TextMeshProUGUI>();
                    if (txt != null)
                    {
                        txt.text = "543534";
                    }
                }
                
                
            }
            for (int i = 0; i < 4; i++)
            {
                GameObject panel = panelList[i];

                sequence.AppendCallback(() =>
                {
                    panel.SetActive(true);
                    panel.transform.localScale = Vector3.one * 3f;
                });

                sequence.Append(panel.transform.DOScale(1f, 0.25f).SetEase(Ease.OutBack).OnComplete(() =>
                {
                    MusicManager.Instance.VectoryBoomMusic();
                }));
                sequence.AppendInterval(0.05f);
            }
            // 可选：动画完成回调
            sequence.OnComplete(() =>
            {
                Debug.Log("所有面板飞入完成！");
            });
        });
        }
    }
}
