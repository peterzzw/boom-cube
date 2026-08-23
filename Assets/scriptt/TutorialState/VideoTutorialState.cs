using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Video;
using TMPro;

public class VideoTutorialState : ITutorialState
{
    private TextMeshProUGUI text;
    private GameObject textPanel;  // 父节点
    private string activeChildName;
    private VideoPlayer videoPlayer;
    private string description;
    private VideoClip videoClip;
    private bool finished = false;

    public VideoTutorialState(GameObject panel, string childName,VideoPlayer player, TextMeshProUGUI textComponent, string desc, VideoClip clip)
    {
        textPanel = panel;
        activeChildName = childName;
        videoPlayer = player;
        text = textComponent;
        description = desc;
        videoClip = clip;
    }

    public void Enter()
    {
        if (textPanel == null) return;

        // 1️⃣ 隐藏所有子节点
        foreach (Transform child in textPanel.transform)
        {
            child.gameObject.SetActive(false);
        }

        // 2️⃣ 显示指定子节点
        Transform target = textPanel.transform.Find(activeChildName);
        if (target != null)
        {
            target.gameObject.SetActive(true);
        }
        else
        {
            Debug.LogWarning($"找不到子节点: {activeChildName}");
        }
        finished = false;

        if (text != null)
            text.text = description;

        if (videoPlayer != null)
        {
            //清理旧事件
            //videoPlayer.loopPointReached -= OnVideoFinished;

            // 设置新视频
            videoPlayer.clip = videoClip;
            if (videoClip == null)
            {
                Debug.LogError("[VideoTutorialState] VideoClip 为空，跳过播放");
                finished = true;
                return;
            }
            videoPlayer.Stop();
            videoPlayer.Play();
        }
    }

    public void Update() { }

    public void Exit()
    {
        if (videoPlayer != null)
        {
            videoPlayer.loopPointReached -= OnVideoFinished;
            videoPlayer.Stop();
        }
    }

    public bool IsFinished() => finished;

    private void OnVideoFinished(VideoPlayer vp)
    {
        finished = true;
    }

    public void FinishManually() => finished = true;
}
