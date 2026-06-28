using UnityEngine;

public class FitQuadToCamera : MonoBehaviour
{
    public Camera cam;
    public float distance = 10f;

    void Start()
    {
        if (cam == null)
            cam = GetComponentInParent<Camera>();

        if (cam == null)
            return;

        float height = 2f * distance * Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad);
        float width = height * cam.aspect;
        transform.localScale = new Vector3(width, height, 1);
    }
}
