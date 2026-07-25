using System.Collections.Generic;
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

    /// <summary>运行时追加环境根（如第 2 章 house_ch2），返回新索引。</summary>
    public int RegisterAdditionalScene(GameObject root)
    {
        if (root == null)
            return -1;

        if (scenes != null)
        {
            for (int i = 0; i < scenes.Length; i++)
            {
                if (scenes[i] == root)
                    return i;
            }
        }

        var list = scenes != null
            ? new List<GameObject>(scenes)
            : new List<GameObject>();
        list.Add(root);
        scenes = list.ToArray();
        root.SetActive(false);
        return scenes.Length - 1;
    }

    /// <summary>
    /// 切换到指定场景索引
    /// </summary>
    /// <param name="index">场景索引，从0开始</param>
    public void SwitchScene(int index)
    {
        if (scenes == null || index < 0 || index >= scenes.Length)
        {
            Debug.LogWarning("SceneSwitcher: 索引越界！");
            return;
        }
        // 先隐藏当前场景
        if (currentSceneIndex >= 0 && currentSceneIndex < scenes.Length && scenes[currentSceneIndex] != null)
        {
            scenes[currentSceneIndex].SetActive(false);
        }
        // 激活新场景
        if (scenes[index] != null)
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
