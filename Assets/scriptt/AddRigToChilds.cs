using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class AddRigToChilds : MonoBehaviour
{
    void Awake()
    {
        // Rigidbody[] existing = GetComponentsInChildren<Rigidbody>();
        // foreach (Rigidbody rb in existing) Destroy(rb); // 先删除已有的，避免重复

        // foreach (Transform child in transform)
        // {
        //     if (child.GetComponent<Rigidbody>() == null)
        //     {
        //         Rigidbody rb = child.gameObject.AddComponent<Rigidbody>();
        //         rb.mass = 0.1f;
        //         rb.drag = 0f;
        //         rb.angularDrag = 0.05f;
        //         rb.useGravity = true;
        //     }
        // }
    }
}
