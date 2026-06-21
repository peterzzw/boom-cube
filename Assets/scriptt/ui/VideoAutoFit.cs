using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Video;

[RequireComponent(typeof(VideoPlayer))]
public class VideoAutoFit : MonoBehaviour
{
    public RawImage targetImage;  // 用来显示视频的 RawImage
    public RectTransform container; // RawImage 的父物体（用于计算边界）

    private VideoPlayer videoPlayer;

    void Start()
    {
        videoPlayer = GetComponent<VideoPlayer>();

        // 当视频准备完成后调用 OnVideoPrepared
        videoPlayer.prepareCompleted += OnVideoPrepared;
    }

    void OnVideoPrepared(VideoPlayer vp)
    {
        // 获取视频实际分辨率
        float videoWidth = vp.texture.width;
        float videoHeight = vp.texture.height;

        if (videoWidth <= 0 || videoHeight <= 0)
        {
            Debug.LogWarning("视频还未准备好或分辨率无效。");
            return;
        }

        // 获取容器尺寸
        RectTransform rawRect = targetImage.rectTransform;
        float containerWidth = container.rect.width;
        float containerHeight = container.rect.height;

        // 计算比例
        float videoAspect = videoWidth / videoHeight;
        float containerAspect = containerWidth / containerHeight;

        float newWidth, newHeight;

        if (videoAspect > containerAspect)
        {
            // 视频更宽 → 宽度占满，高度按比例缩放
            newWidth = containerWidth;
            newHeight = containerWidth / videoAspect;
        }
        else
        {
            // 视频更高或相等 → 高度占满，宽度按比例缩放
            newHeight = containerHeight;
            newWidth = containerHeight * videoAspect;
        }

        // 设置 RawImage 大小
        rawRect.sizeDelta = new Vector2(newWidth, newHeight);

        // 居中
        rawRect.anchoredPosition = Vector2.zero;

        // 应用视频贴图
        targetImage.texture = vp.texture;
    }
}
