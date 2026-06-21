using UnityEngine;

public class AutoHideCursor : MonoBehaviour
{
    float lastMouseMoveTime;

    void Start()
    {
        lastMouseMoveTime = Time.time;
    }

    void Update()
    {
        // 检测鼠标是否移动
        if (Input.GetAxisRaw("Mouse X") != 0 ||
            Input.GetAxisRaw("Mouse Y") != 0)
        {
            lastMouseMoveTime = Time.time;

            Cursor.visible = true;
        }

        // 2秒没动自动隐藏
        if (Time.time - lastMouseMoveTime > 2f)
        {
            Cursor.visible = false;
        }
    }
}