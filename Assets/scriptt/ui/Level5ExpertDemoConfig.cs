// SPDX-License-Identifier: MIT
using System;
using UnityEngine;

/// <summary>
/// 第 5 关高手演示：视频文件名与时间轴提示。在 Inspector 里改 Time / Text / Duration。
/// Time 单位为秒，对应 VideoPlayer.time。
/// </summary>
[CreateAssetMenu(fileName = "Level5ExpertDemoConfig", menuName = "Boom Cube/Level 5 Expert Demo")]
public class Level5ExpertDemoConfig : ScriptableObject
{
    public const string ResourceName = "Level5ExpertDemoConfig";
    public const string DefaultVideoFile = "level5_expert_demo.mp4";

    [Tooltip("StreamingAssets 下的文件名")]
    public string videoFileName = DefaultVideoFile;

    [Tooltip("结束后停留「现在，轮到你了」的秒数")]
    public float endHoldSeconds = 1.5f;

    [Tooltip("按 Time 分段常驻显示，切段时换气泡底色。")]
    public Cue[] cues =
    {
        new Cue { time = 0f, text = "横纵摆满10个就消除", duration = 5f },
        new Cue { time = 5f, text = "通过使用技能还有更加有趣的玩法", duration = 15f },
        new Cue { time = 20f, text = "更多技能联动打出更炸裂的玩法", duration = 99f },
    };

    [Serializable]
    public class Cue
    {
        [Tooltip("出现时间（秒），以 VideoPlayer.time 为准")]
        public float time;
        [TextArea]
        public string text;
        [Tooltip("停留时长（含淡入淡出），建议 1.5～2 秒")]
        public float duration = 1.75f;
    }

    public static Level5ExpertDemoConfig LoadOrDefault()
    {
        var cfg = Resources.Load<Level5ExpertDemoConfig>(ResourceName);
        return cfg != null ? cfg : CreateInstance<Level5ExpertDemoConfig>();
    }
}
