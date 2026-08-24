using System;



[Serializable]
public class LevelConfig
{
    public int levelId;
    public int scene;
    public int music;
    public string name;
    public string num;

    public DifficultyObject difficultyObject;
}

[Serializable]
public class DifficultyObject
{
    public string id;
    public string description;

    public DifficultyParams paramsData;
}

[Serializable]
public class DifficultyParams
{
    public float[] energyGainMultiplier;
    public float[] energyDecayMultiplier;
    public float[] highCountdownDuration;
    public float[] shapeProbability;
    public int[] segmentCounts;//每挡能量段数
    public float[] downSpeed1;
    public int[] downSpeed2;
    public float comboWindow;
    public string[] colorTypes;
    public float[] colorProbabilities;
    /// <summary>本关目标总分；驱动背景视频 2-2-2-4 进度。≤0 时由 LevelGoalUtil 回退推算。</summary>
    public int targetScore;
    /// <summary>第三章限时关：倒计时秒数。≤0 表示不用限时模式。</summary>
    public float timeLimitSeconds;
    /// <summary>过关所需消除次数（每次消除 +1）。≤0 表示不按次数通关。第二关默认 20。</summary>
    public int clearTarget;
}