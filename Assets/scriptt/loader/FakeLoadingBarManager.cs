using UnityEngine;
using UnityEngine.UI;
using DG.Tweening;
using System.Collections;
public class FakeLoadingBarManager : MonoBehaviour
{
    public static FakeLoadingBarManager Instance;

    [Header("UI设置")]
    public Image fillImage;          // 填充条图片
    public float loadDuration = 30f;  // 固定加载时间

    private float elapsed = 0f;
    public GameObject redme;
    private bool isLoading = false;

    private void Awake()
    {
        redme.SetActive(true);
        redme.SetActive(false);
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        DontDestroyOnLoad(gameObject);
    }

    /// <summary>
    /// 开始加载
    /// </summary>
    public void StartLoading()
    {
        if (StatusContant.levelIndex==1)
        {
            redme.SetActive(true);
        }
        else
        {
            goon();
        }
        
    }
    
    public void goon()
    {
        StartCoroutine(goonRoutine());
        // redme.SetActive(false);
        // elapsed = 0f;
        // isLoading = true;

        // if (fillImage != null)
        //     fillImage.fillAmount = 0f;
        // AtmosphereProxy.LoadLevelTracks(StatusContant.levelConfig.music);
       
          
    }
    IEnumerator goonRoutine()
    {
        redme.SetActive(false);

        yield return null;   // 等一帧（非常关键）

        elapsed = 0f;
        isLoading = true;

        if (fillImage != null)
            fillImage.fillAmount = 0f;

        LevelAtmosphereGate.ApplyForCurrentLevel();
        if (StatusContant.levelConfig != null)
            AtmosphereProxy.LoadLevelTracks(StatusContant.levelConfig.music);
    }
    IEnumerator LoadMusicNextFrame()
    {
        yield return null; // 等一帧，让UI先显示出来
        AtmosphereProxy.LoadLevelTracks(StatusContant.levelConfig.music);
    }
    /// <summary>
    /// 外部调用表示加载已完成，UI继续均匀填满剩余时间
    /// </summary>
    public void OnLoadingComplete()
    {
        // 对这个版本不需要额外处理，填充逻辑会自动完成
    }

    private void Update()
    {
        if (!isLoading || fillImage == null) return;

        elapsed += Time.deltaTime;

        // 均匀填满 0->1
        float t = Mathf.Clamp01(elapsed / loadDuration);
        fillImage.fillAmount = t;

        if (t >= .99f)
        {
            if (isLoading)
            {
                UIManager.Instance.GoButtonClicked();
                fillImage.fillAmount = 0f;
                isLoading=false;
            }
            
        }
            
    }
}
