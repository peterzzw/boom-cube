using UnityEngine;

public class CyberpunkEffect : MonoBehaviour
{
    private Material sphereMaterial;
    public float glowIntensity = 1.0f;
    public float transparency = 0.5f;
    public Color glowColor = new Color(0, 1, 1);  // 绿色或蓝色光圈

    void Start()
    {
        // 获取球体的材质并应用效果
        sphereMaterial = GetComponent<Renderer>().material;

        // 设置初始参数
        sphereMaterial.SetColor("_GlowColor", glowColor);
        sphereMaterial.SetFloat("_GlowIntensity", glowIntensity);
        sphereMaterial.SetFloat("_Transparency", transparency);
    }

    void Update()
    {
        // 你可以动态调整能量罩的效果，比如调整透明度或发光强度
        sphereMaterial.SetFloat("_GlowIntensity", glowIntensity);
        sphereMaterial.SetFloat("_Transparency", transparency);
    }
}
