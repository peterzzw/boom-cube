using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class PanelBoom : MonoBehaviour
{
    public float duration = 5f; // 动画持续时间
    private float timer = 0f;
    private Vector3 initialScale;
    private Material material;
    private Color startColor;

    // 新增：目标位置
    private Vector3 targetPosition;

    void Start()
    {
        // 存储初始尺寸
        initialScale = transform.localScale;

        // 随机旋转
        transform.rotation = Quaternion.Euler(0, UnityEngine.Random.Range(0f, 360f), 0);

        // 随机位置目标
        Vector3 randomDirection = UnityEngine.Random.onUnitSphere;
        randomDirection.y = 0; // 保证只有水平方向的移动
        targetPosition = transform.position + randomDirection * 20f;

        // 获取材质副本（避免影响原始材质）
        Renderer renderer = GetComponent<Renderer>();
        if (renderer != null)
        {
            material = renderer.material;
            // 设置随机颜色
            Color randomColor = UnityEngine.Random.ColorHSV(0f, 1f, 0.6f, 1f, 0.8f, 1f, 1f, 1f);
            material.color = randomColor;
            startColor = material.color;
        }
    }

    void Update()
    {
        timer += Time.deltaTime;
        float progress = timer / duration;

        // 逐渐放大
        transform.localScale = initialScale * (1f + progress * 2f); // 放大速度控制

        // 透明度变化
        if (material != null)
        {
            Color c = startColor;
            // 透明度加速变化，调整倍率使其加速变化
            c.a = Mathf.Lerp(startColor.a, 0f, progress * 5f); 
            material.color = c;
        }

        // 位置变化（移动）
        transform.position = Vector3.Lerp(transform.position, targetPosition, progress);

        // 超时后销毁
        if (timer >= duration)
        {
            Destroy(gameObject); // 销毁对象
        }
    }
}
