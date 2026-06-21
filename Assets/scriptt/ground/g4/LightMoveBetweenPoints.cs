using UnityEngine;

public class LightMoveBetweenPoints : MonoBehaviour
{
    public Transform pointA;
    public Transform pointB;

    public float speed = 2f;

    private Vector3 target;

    void Start()
    {
        transform.localPosition = pointA.localPosition;
        target = pointB.localPosition;
    }

    void Update()
    {
        transform.localPosition = Vector3.MoveTowards(
            transform.localPosition,
            target,
            speed * Time.deltaTime
        );

        if (Vector3.Distance(transform.localPosition, target) < 0.01f)
        {
            target = (target == pointA.localPosition) ? pointB.localPosition : pointA.localPosition;
        }
    }
}