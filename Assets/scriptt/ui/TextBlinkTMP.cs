using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections;

public class TextBlinkTMP : MonoBehaviour
{
    public string actionName; // 例如 "MoveLeft"
    public TextMeshProUGUI keyText; // 显示当前绑定按键
    private Button button;
    private bool waitingForKey = false;

    private Coroutine blinkCoroutine;

    void Start()
    {
        // button = GetComponent<Button>();
        // button.onClick.AddListener(StartKeyBind);
        // LoadKeyBind();
    }
    private void OnEnable() {
        LoadKeyBind();
        if (SettingKeyViewOnly.Enabled)
        {
            CancelRebindWait();
            return;
        }
        StartKeyBind();
    }

    public void CancelRebindWait()
    {
        waitingForKey = false;
        if (blinkCoroutine != null)
        {
            StopCoroutine(blinkCoroutine);
            blinkCoroutine = null;
        }
        if (keyText != null)
            keyText.alpha = 1f;
    }
    private void OnDisable()
    {
        StatusContant.ACTIONNAME = "";
        if (blinkCoroutine != null)
        {
            keyText.alpha = 1f;
            waitingForKey = false;
            StopCoroutine(blinkCoroutine);
            blinkCoroutine = null;
        }
            
    }
    void Update()
    {
        if (waitingForKey)
        {
            // foreach (KeyCode kcode in System.Enum.GetValues(typeof(KeyCode)))
            // {
            //     if (Input.GetKeyDown(kcode))
            //     {
            //         if (kcode.ToString().StartsWith("Mouse"))
            //         continue; // 跳过鼠标按键
            //         SetKeyBind(kcode);
            //         break;
            //     }
            // }
        }
        
    }

    void StartKeyBind()
    {
        if (SettingKeyViewOnly.Enabled)
            return;
        
        if (waitingForKey) return; // 避免重复启动

        waitingForKey = true;
        if (blinkCoroutine != null)
            StopCoroutine(blinkCoroutine);
        blinkCoroutine = StartCoroutine(BlinkText());
    }

    IEnumerator BlinkText()
    {
        
        while (waitingForKey)
        {
            
            keyText.alpha = 0f;
            yield return new WaitForSeconds(0.5f);
            keyText.alpha = 1f;
            yield return new WaitForSeconds(0.5f);
            // if(StatusContant.ACTIONNAME != actionName){
                // if (blinkCoroutine != null)
                // {
                //     keyText.alpha = 1f;
                //     waitingForKey = false;
                //     StopCoroutine(blinkCoroutine);
                //     blinkCoroutine = null;
                // }
            // }
        }
        keyText.alpha = 1f; // 结束时保证文字显示
    }

    public void SetKeyBind()
    {
        waitingForKey = false;
        if (blinkCoroutine != null)
        {
            StopCoroutine(blinkCoroutine);
            blinkCoroutine = null;
        }

        keyText.alpha = 1f;
        // keyText.text = ToSymbol(newKey);
        // PlayerPrefs.SetString("KeyBind_" + actionName, ToSymbol(newKey));
        // PlayerPrefs.Save();

    }
    public static string ToSymbol(KeyCode key)
    {
        switch (key)
        {
            case KeyCode.LeftArrow:
                return "\u2190"; // ←
            case KeyCode.RightArrow:
                return "\u2192"; // →
            case KeyCode.UpArrow:
                return "\u2191"; // ↑
            case KeyCode.DownArrow:
                return "\u2193"; // ↓
            case KeyCode.Space:
                return "␣"; // 空格符号
            case KeyCode.LeftControl:
                return "Ctrl";
            case KeyCode.RightControl:
                return "RCtrl";
            default:
                return key.ToString(); // 其他按键直接显示字母/数字
        }
    }
    void LoadKeyBind()
    {
        
        string savedKey = PlayerPrefs.GetString("KeyBind_" + actionName, "");

        if (!string.IsNullOrEmpty(savedKey))
        {
            keyText.text = savedKey;
        }
        else
        {
            // 这里设置默认按键，比如默认左移是 A
            KeyCode defaultKey = KeyCode.None;

            switch(actionName)
            {
                case "moveleft":
                    defaultKey = KeyCode.A;
                    break;
                case "moveright":
                    defaultKey = KeyCode.D;
                    break;
                case "moveforward":
                    defaultKey = KeyCode.W;
                    break;
                case "movebackward":
                    defaultKey = KeyCode.S;
                    break;
                case "roteleft":
                    defaultKey = KeyCode.LeftArrow;
                    break;   
                case "roteright":
                    defaultKey = KeyCode.RightArrow;
                    break;  
                case "lookdown":
                    defaultKey = KeyCode.E;
                    break;    
                case "lookup":
                    defaultKey = KeyCode.Q;
                    break;          
                case "fastdrop":
                    defaultKey = KeyCode.DownArrow;
                    break;   
                case "shapeswitch":
                    defaultKey = KeyCode.Space;
                    break;
                case "holdzoom":
                    defaultKey = KeyCode.LeftControl;
                    break;                
                // 你可以继续加其他默认绑定
                
                default:
                    defaultKey = KeyCode.None;
                    break;
            }

            if (defaultKey != KeyCode.None)
            {
                keyText.text = ToSymbol(defaultKey);
                PlayerPrefs.SetString("KeyBind_" + actionName, ToSymbol(defaultKey));
                PlayerPrefs.Save();
            }
            else
            {
                keyText.text = "Unassigned";
            }
        }

    }
}
