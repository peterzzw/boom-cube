using UnityEngine;
using UnityEngine.UI;
using DG.Tweening;

public class UIFlyToTarget : MonoBehaviour
{
    
    public Image flyImagePrefab;

    
    public Canvas canvas;

    

    /// <summary>
    /// 从指定的屏幕坐标开始飞向目标图片
    /// </summary>
    public void FlyFromWorldToUI(Image targetImage, Vector3 worldStart, float duration = 1f)
    {
        if (canvas == null || flyImagePrefab == null || targetImage == null)
        {
            Debug.LogError("❌ 请确保 Canvas、flyImagePrefab、targetImage 已赋值");
            return;
        }
        worldStart.x -= 0.5f;
        worldStart.z -= 0.5f;
        worldStart.y += 0.5f;
        // 🧭 步骤1：世界坐标 -> 屏幕坐标
        Vector3 startScreenPos = Camera.main.WorldToScreenPoint(worldStart);

        // 🧭 步骤2：屏幕坐标 -> Canvas坐标
        RectTransform canvasRect = canvas.transform as RectTransform;
        Camera camForUI = (canvas.renderMode == RenderMode.ScreenSpaceOverlay) ? null : canvas.worldCamera;
        RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, startScreenPos, camForUI, out Vector2 startLocalPos);

        // 🧭 步骤3：目标UI的屏幕坐标 -> Canvas坐标
        RectTransform targetRect = targetImage.GetComponent<RectTransform>();
        Vector3 targetScreenPos = RectTransformUtility.WorldToScreenPoint(null, targetRect.position);
        RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, targetScreenPos, camForUI, out Vector2 targetLocalPos);

        // ✈️ 实例化飞行图片
        Image flyImg = Instantiate(flyImagePrefab, canvas.transform);
        MainManager.flyingImages.Add(flyImg);
        flyImg.raycastTarget = false;
        RectTransform flyRect = flyImg.GetComponent<RectTransform>();
        flyRect.anchoredPosition = startLocalPos;

        // ✨ 飞行动画
        flyRect.localScale = Vector3.zero;

        // 先缩放出现
        flyRect.DOScale(Vector3.one, 0.3f).SetEase(Ease.OutBack).OnComplete(() =>
        {
            // 缩放完成后执行飞行动画
            flyRect.DOAnchorPos(targetLocalPos, duration)
                .SetEase(Ease.InOutQuad)
                .OnComplete(() =>
                {
                    MainManager.flyingImages.Remove(flyImg);
                    Destroy(flyImg.gameObject);
                    Debug.Log("✅ 飞行完成");
                });

            // 可选旋转和缩放动效
            flyRect.DOScale(0.5f, duration).SetEase(Ease.InOutSine);
            flyRect.DOLocalRotate(new Vector3(0, 0, 360), duration, RotateMode.FastBeyond360);
        });
    }
}
