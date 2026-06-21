using UnityEngine;
using System.Collections;

public class MetallicPulse : MonoBehaviour
{
    public Material targetMaterial;

    [Header("目标值")]
    public float targetMetallic = 0.5f;

    [Header("恢复时间")]
    public float duration = 1f;

    Coroutine routine;

    public void TriggerPulse()
    {
        if (routine != null)
            StopCoroutine(routine);

        routine = StartCoroutine(PulseRoutine());
    }
    void Update()
    {
        // if (Input.GetKeyDown(KeyCode.Space))
        // {
        //     TriggerPulse();
        // }
    }
    IEnumerator PulseRoutine()
    {
        // 1️⃣ 瞬间归零
        targetMaterial.SetFloat("_Metallic", 0f);

        float t = 0f;

        // 2️⃣ 平滑恢复
        while (t < duration)
        {
            t += Time.deltaTime;

            float value = Mathf.Lerp(0f, targetMetallic, t / duration);
            targetMaterial.SetFloat("_Metallic", value);

            yield return null;
        }

        targetMaterial.SetFloat("_Metallic", targetMetallic);
    }
}