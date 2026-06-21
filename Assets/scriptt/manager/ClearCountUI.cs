using UnityEngine;
using TMPro;
using System.Collections;

public class ClearCountUI : MonoBehaviour
{
    public static ClearCountUI Instance;

    public TextMeshProUGUI countText;
    public float animDuration = 0.2f;

    private int currentValue = 0;
    private Coroutine animCoroutine;

    private void Awake()
    {
        Instance = this;
    }

    /// <summary>
    /// 外部只调用这个：传“当前次数”
    /// </summary>
    public void SetCount(int value)
    {
        if (!CanAnimate())
        {
            currentValue = value;
            return;
        }

        if (animCoroutine != null)
            StopCoroutine(animCoroutine);

        animCoroutine = StartCoroutine(AnimateTo(value));
    }

    bool CanAnimate()
    {
        return isActiveAndEnabled
            && gameObject.activeInHierarchy
            && countText != null
            && countText.gameObject.activeInHierarchy;
    }

    private IEnumerator AnimateTo(int target)
    {
        int start = currentValue;
        float t = 0f;

        while (t < 1f)
        {
            if (!CanAnimate())
            {
                currentValue = target;
                animCoroutine = null;
                yield break;
            }

            t += Time.deltaTime / animDuration;

            currentValue = Mathf.RoundToInt(Mathf.Lerp(start, target, t));
            countText.text = currentValue.ToString();

            yield return null;
        }

        currentValue = target;
        if (countText != null)
            countText.text = currentValue.ToString();

        animCoroutine = null;
    }
}
