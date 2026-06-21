using UnityEngine;

public class RotateY : MonoBehaviour
{
    [Header("旋转速度（度 / 秒）")]
    public float rotateSpeed = 10f;

    void Update()
    {
        transform.Rotate(0f, rotateSpeed * Time.deltaTime, 0f, Space.Self);
    }
}
