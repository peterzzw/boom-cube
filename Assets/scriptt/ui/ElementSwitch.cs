using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using TMPro;
public class ElementSwitch : MonoBehaviour, IPointerClickHandler
{
    public RectTransform knob;
    public Image background;
    public TextMeshProUGUI corText;
    public Color offColor = new Color(0.75f, 0.77f, 0.80f); // 灰色
    public Color onColor = new Color(0.25f, 0.62f, 1f);     // 蓝色

    public bool isOn = false;

    private float knobOnX = 42f;
    private float knobOffX = -30f;

    private float animTime = 0.15f;
    private float animT = 0;

    private bool animating = false;

    void Start()
    {
        UpdateUIInstant();
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        Toggle();
    }

    public void Toggle()
    {
        isOn = !isOn;
        animT = 0;
        animating = true;
        if(isOn){
            corText.text = "F"; 
            StatusContant.FILDTYPE=2;
        }else{
            corText.text = "A"; 
            StatusContant.FILDTYPE=1;
        }
        // 告诉游戏切速度
        // GameSpeedController.Instance.SetSpeed(isOn);
    }

    void Update()
    {
        if (animating)
        {
            animT += Time.deltaTime / animTime;
            if (animT >= 1) { animT = 1; animating = false; }

            float x = Mathf.Lerp(isOn ? knobOffX : knobOnX, isOn ? knobOnX : knobOffX, animT);
            knob.anchoredPosition = new Vector2(x, knob.anchoredPosition.y);

            background.color = Color.Lerp(isOn ? offColor : onColor, isOn ? onColor : offColor, animT);
        }
    }

    void UpdateUIInstant()
    {
        knob.anchoredPosition = new Vector2(isOn ? knobOnX : knobOffX, knob.anchoredPosition.y);
        background.color = isOn ? onColor : offColor;
    }
}
