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
        textbox.gameObject.SetActive(false);
        for (int i = contentParent.childCount - 1; i >= 0; i--)
        {
            Transform child = contentParent.GetChild(i);
            Destroy(child.gameObject);
        }
        SetPanelText();
        DOVirtual.DelayedCall(1f, () =>
        {
            List<Achievement> totalPanels = AchievementManager.Instance.GetAllcompletedThisGame();
            
            if (totalPanels.Count==0)
            {
                textbox.gameObject.SetActive(true);
                return;
            }
            else
            {
                textbox.gameObject.SetActive(false);
            }
            Sequence sequence = DOTween.Sequence();
            List<GameObject> panelList = new List<GameObject>();
            for (int i = 0; i < totalPanels.Count; i++)
            {
                GameObject panel = Instantiate(panelPrefab, contentParent);
                panel.SetActive(false);
                panelList.Add(panel);
                panel.transform.localScale = Vector3.one*3;
                Transform disc = System.Array.Find(
                    panel.GetComponentsInChildren<Transform>(true),
                    t => t.name == "disc"
                );
                if (disc != null)
                {
                    TextMeshProUGUI txt = disc.GetComponentInChildren<TextMeshProUGUI>();
                    if (txt != null)
                    {
                        // LocalizationManager.GetText(totalPanels[i].name,totalPanels[i].num).ToString();
                        txt.text = LocalizationManager.GetText(totalPanels[i].name,totalPanels[i].num).ToString();
                    }
                }
                Transform icon = panel.transform.Find("Button/icon");
                SetAchievementIcon(icon,totalPanels[i].type);
                Transform btn = panel.transform.Find("Button");
                if (totalPanels[i].current==totalPanels[i].target)
                {
                    Image img = btn.GetComponent<Image>();
                    img.color = new Color(1f,1f, 1f);
                }
                else if (totalPanels[i].current==0)
                {
                    Image img = btn.GetComponent<Image>();
                    img.color = new Color(0f,0f, 0f);
                }
                else
                {
                    Image img = btn.GetComponent<Image>();
                    img.color = new Color(.3f,.3f, .3f);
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
    void SetPanelText()
    {
        SocreText.text = ""+Score2Manager.Instance.getScore();
        TotalText.text = ""+StatusContant.score;
        RankingText.text = ""+345;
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
