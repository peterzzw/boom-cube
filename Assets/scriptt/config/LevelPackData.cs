using System.Collections.Generic;
[System.Serializable]
public class LevelPackData
{
    // JsonUtility 只认数组，不认 List
    public LevelConfig[] levels;
}