using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using DG.Tweening;
public class LineMain : MonoBehaviour
{
    
    // Start is called before the first frame update
    void Start()
    {
    }

    // Update is called once per frame
    void Update()
    {
        
    }
    public void MoveAndScale(Vector3 targetPos, Vector3 targetScale, float duration)
    {
        transform.DOMove(targetPos, duration);
        transform.DOScale(targetScale, duration).OnComplete(() => Destroy(gameObject, 0.5f)); // 延迟 0.5 秒销毁;
    }
}
