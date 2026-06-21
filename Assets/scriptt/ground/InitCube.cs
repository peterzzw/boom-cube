using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class InitCube : MonoBehaviour
{
    public float moveDistance = 2f;     // 移动的距离
    public float moveSpeed = 1f;        // 移动的速度

    public Vector3 startPos;

    void Start()
    {
        // startPos = transform.position;
    }

    void Update()
    {
        float offset = Mathf.PingPong(Time.time * moveSpeed, moveDistance);
        transform.localPosition = startPos + new Vector3(offset, 0, 0); // 往返沿 X 轴
    }
}
