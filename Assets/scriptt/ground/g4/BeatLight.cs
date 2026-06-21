using UnityEngine;

public class BeatLight : MonoBehaviour
{
    public Light beatLight;

    public Color normalColor = Color.white;
    public Color beatColor = Color.red;

    public float normalIntensity = 1f;
    public float beatIntensity = 5f;

    public float recoverSpeed = 5f;

    void Update()
    {
        // if (Input.GetKeyDown(KeyCode.L))
        // {
        //     BeatFlash(Random.ColorHSV(
        //     0f, 1f,      // Hue 全色相
        //     0.7f, 1f,    // Saturation 高饱和
        //     0.8f, 1f     // Value 高亮度
        // ));
        // }
        //慢慢恢复
        beatLight.intensity = Mathf.Lerp(beatLight.intensity, normalIntensity, Time.deltaTime * recoverSpeed);
        beatLight.color = Color.Lerp(beatLight.color, normalColor, Time.deltaTime * recoverSpeed);
    }

    //鼓点触发
    public void BeatFlash(Color color)
    {
        beatLight.intensity = beatIntensity;
        beatLight.color = color;
        
    }
}