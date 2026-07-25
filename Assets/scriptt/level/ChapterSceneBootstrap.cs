// SPDX-License-Identifier: MIT
// Copyright (c) 2026 boom-cube contributors
using System.Collections;
using UnityEngine;

/// <summary>
/// 运行时把第 1 章环境根（SceneSwitcher.scenes[0]，即 house4）深拷贝为 house_ch2，
/// 注册进 SceneSwitcher，专供第 2 章使用，不改 SampleScene / 不动原 house4。
/// </summary>
public class ChapterSceneBootstrap : MonoBehaviour
{
    public static int Chapter2SceneIndex { get; private set; } = -1;

    static ChapterSceneBootstrap instance;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        if (instance != null)
            return;
        var go = new GameObject("ChapterSceneBootstrap");
        Object.DontDestroyOnLoad(go);
        instance = go.AddComponent<ChapterSceneBootstrap>();
    }

    void Start()
    {
        StartCoroutine(EnsureChapter2SceneNextFrame());
    }

    IEnumerator EnsureChapter2SceneNextFrame()
    {
        // 等 SceneSwitcher.Start 完成默认激活
        yield return null;
        EnsureChapter2Scene();
    }

    public static void EnsureChapter2Scene()
    {
        if (Chapter2SceneIndex >= 0)
            return;
        if (SceneSwitcher.Instance == null || SceneSwitcher.Instance.scenes == null)
            return;
        if (SceneSwitcher.Instance.scenes.Length == 0)
            return;

        GameObject template = SceneSwitcher.Instance.scenes[0];
        if (template == null)
        {
            Debug.LogWarning("[ChapterSceneBootstrap] scenes[0] 为空，无法拷贝第 1 章场景");
            return;
        }

        // 已存在则复用（热重载 / 重复进 Play）
        Transform parent = template.transform.parent;
        Transform existing = parent != null ? parent.Find("house_ch2") : null;
        GameObject clone;
        if (existing != null)
        {
            clone = existing.gameObject;
        }
        else
        {
            bool wasActive = template.activeSelf;
            template.SetActive(false);
            clone = Object.Instantiate(template, parent);
            clone.name = "house_ch2";
            clone.transform.localPosition = template.transform.localPosition;
            clone.transform.localRotation = template.transform.localRotation;
            clone.transform.localScale = template.transform.localScale;
            template.SetActive(wasActive);
        }

        clone.SetActive(false);
        Chapter2SceneIndex = SceneSwitcher.Instance.RegisterAdditionalScene(clone);
        Debug.Log($"[ChapterSceneBootstrap] 第 2 章场景已就绪 index={Chapter2SceneIndex} name={clone.name}");
    }
}
