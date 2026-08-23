using UnityEngine;
using TMPro;

public class welcome : MonoBehaviour
{
    public TextMeshProUGUI welcomeText;
    private CanvasGroup canvasGroup;

    public void MoveRight()
    {
        Debug.Log("S6666666666666666666e");
    }

    void Start()
    {
        SaveManager.Load();
    }
}
