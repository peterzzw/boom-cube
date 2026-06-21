using UnityEngine;

public class SceneSwitcher : MonoBehaviour
{
    public static SceneSwitcher Instance;
    [Header("场景节点列表")]
    public GameObject[] scenes;

    private int currentSceneIndex = -1;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
    }
    /// <summary>
    /// 切换到指定场景索引
    /// </summary>
    /// <param name="index">场景索引，从0开始</param>
    public void SwitchScene(int index)
    {
        if (index < 0 || index >= scenes.Length)
        {
            Debug.LogWarning("SceneSwitcher: 索引越界！");
            return;
        }
        // 先隐藏当前场景
        if (currentSceneIndex >= 0 && currentSceneIndex < scenes.Length)
        {
            scenes[currentSceneIndex].SetActive(false);
        }
        // 激活新场景
        scenes[index].SetActive(true);
        currentSceneIndex = index;
    }

    /// <summary>
    /// 切换到下一个场景（循环）
    /// </summary>
    public void SwitchNextScene()
    {
        int nextIndex = (currentSceneIndex + 1) % scenes.Length;
        SwitchScene(nextIndex);
    }

    /// <summary>
    /// 切换到上一个场景（循环）
    /// </summary>
    public void SwitchPrevScene()
    {
        int prevIndex = (currentSceneIndex - 1 + scenes.Length) % scenes.Length;
        SwitchScene(prevIndex);
    }

    private void Start()
    {
        // 默认显示第一个场景，隐藏其他
        for (int i = 0; i < scenes.Length; i++)
        {
            scenes[i].SetActive(i == 0);
        }
        currentSceneIndex = 0;
    }
}
