using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
public class GameMessageManager : MonoBehaviour
{
    public static GameMessageManager Instance;

    [Header("配置")]
    public GameObject messagePrefab; // 一个带Text的UI Panel预制体
    public Transform messageParent;  // 用于存放消息的父物体（UI容器）
    public float showDuration = 1f;  // 停留时间
    public float fadeDuration = 0.5f; // 淡入淡出时间
    public float spacing = 10f;      // 消息间距

    private readonly List<GameObject> activeMessages = new List<GameObject>();

    private void Awake()
    {
        if (Instance == null) Instance = this;
    }

    public void ShowMessage(string text)
    {
        GameObject go = Instantiate(messagePrefab, messageParent);
        go.SetActive(true);
        TextMeshProUGUI txt = go.GetComponentInChildren<TextMeshProUGUI>();
        txt.text = text;

        // 初始透明度 0
        CanvasGroup cg = go.AddComponent<CanvasGroup>();
        cg.alpha = 0;

        activeMessages.Add(go);
        UpdateMessagePositions();

        StartCoroutine(AnimateMessage(go, cg));
    }

    private System.Collections.IEnumerator AnimateMessage(GameObject go, CanvasGroup cg)
    {
        // 淡入
        float t = 0;
        while (t < fadeDuration)
        {
            t += Time.deltaTime;
            cg.alpha = Mathf.Clamp01(t / fadeDuration);
            yield return null;
        }
        cg.alpha = 1;

        // 停留
        yield return new WaitForSeconds(showDuration);

        // 淡出
        t = 0;
        while (t < fadeDuration)
        {
            t += Time.deltaTime;
            cg.alpha = 1 - Mathf.Clamp01(t / fadeDuration);
            yield return null;
        }

        activeMessages.Remove(go);
        Destroy(go);

        UpdateMessagePositions();
    }

    private void UpdateMessagePositions()
    {
        float yOffset = 0;
        foreach (var msg in activeMessages)
        {
            RectTransform rt = msg.GetComponent<RectTransform>();
            rt.anchoredPosition = new Vector2(0, -yOffset);
            yOffset += rt.sizeDelta.y + spacing;
        }
    }
}
