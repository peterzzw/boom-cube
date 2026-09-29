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

    [Tooltip("文案按顺序每 5 秒出现一条；Time 字段已忽略。")]
    public Cue[] cues =
    {
        new Cue { text = "先观察落点" },
        new Cue { text = "调整位置" },
        new Cue { text = "改变方向" },
        new Cue { text = "寻找空位" },
        new Cue { text = "精准落下" },
        new Cue { text = "填满一排" },
        new Cue { text = "消除！" },
        new Cue { text = "连续消除，获得更高分" },
        new Cue { text = "开始布局……" },
        new Cue { text = "准备引爆" },
        new Cue { text = "技能触发！" },
        new Cue { text = "范围消除" },
        new Cue { text = "连锁 ×2" },
        new Cue { text = "连锁 ×3" },
        new Cue { text = "一次布局，打出连锁" },
        new Cue { text = "现在，轮到你了" },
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
