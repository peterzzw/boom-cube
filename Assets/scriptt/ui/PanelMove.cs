using DG.Tweening;
using UnityEngine;

public class PanelMove : MonoBehaviour
{
    public RectTransform panel;
    public GameObject button1;
    public GameObject button2;
    public int index=1;
    public void MoveRight()
    {
        if (index==1)
        {
            index=2;
            panel.DOAnchorPosX(panel.anchoredPosition.x + 305, 0.5f).OnComplete(() =>
            {
                button1.gameObject.SetActive(false);
                button2.gameObject.SetActive(true);
                panel.DOAnchorPosY(panel.anchoredPosition.y - 100, 0.5f).OnComplete(() =>
                {
                    
                });
            });
        }
        
    }
    public void LeftRight()
    {
        if (index==2)
        {
            index=1;
            
            panel.DOAnchorPosY(panel.anchoredPosition.y + 100, 0.5f).OnComplete(() =>
            {
                button1.gameObject.SetActive(true);
                button2.gameObject.SetActive(false);
                panel.DOAnchorPosX(panel.anchoredPosition.x - 305, 0.5f).OnComplete(() =>
                {
                    
                
                });
            });
            
        }
    }
}