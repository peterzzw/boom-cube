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
}