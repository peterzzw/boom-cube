using UnityEngine;

public class FloatTextManager : MonoBehaviour
{
    public static FloatTextManager Instance;

    public FloatText prefab;
    public Transform root;

    void Awake()
    {
        Instance = this;
    }

    public void Show(string text, int score, int combo, Transform worldTarget)
    {
        Score2Manager.Instance.AddScore(score);
        FloatText item = Instantiate(prefab, root);
        item.gameObject.SetActive(true);
        item.Init(text, score, combo, worldTarget);
    }

    public void ShowPlusOneAt(Vector3 worldPosition)
    {
        // 保留接口，消除分数改由 MainManager.PlayBoom 统一在屏幕中央显示。
    }
}
