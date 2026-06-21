using UnityEngine;
[System.Serializable]
public class DifficultyProfileList
{
    public DifficultyProfile[] profiles;
}

// [System.Serializable]
// public class DifficultyParams2
// {
//     // 每个档位对应的气氛上升幅度倍率（0-1, 1-2, 2-3, 3-4）
//     public float[] energyGainMultiplier;

//     // 每个档位对应的气氛下降速度倍率（0-1, 1-2, 2-3, 3-4）
//     public float[] energyDecayMultiplier;
//     public int[] segmentCounts;//每挡能量段数
//     public float[] downSpeed;

//     // 连击时间窗口（秒），消除后超过此时间才开始下降气氛条
//     public float comboWindow;
// }

[System.Serializable]
public class DifficultyProfile
{
    // 配置 ID，例如 "D1"
    public string id;

    // 描述信息，例如 "中等节奏，开始压迫"
    public string description;

    // 档位参数
    public DifficultyParams @params;
}
