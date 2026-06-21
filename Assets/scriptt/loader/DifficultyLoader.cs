using UnityEngine;
using System.Collections.Generic;
public static class DifficultyLoader
{
    private static Dictionary<string, DifficultyProfile> dict;

    public static void LoadAllDifficulties(string rawJson)
    {
        // ⚠️ 关键一步：运行时包一层
        string wrappedJson = "{ \"profiles\": " + rawJson + " }";

        var wrapper =
            JsonUtility.FromJson<DifficultyProfileList>(wrappedJson);

        dict = new Dictionary<string, DifficultyProfile>();

        foreach (var profile in wrapper.profiles)
        {
            dict[profile.id] = profile;
        }
    }

    public static DifficultyProfile GetDifficulty(string id)
    {
        if (dict == null)
        {
            Debug.LogError("DifficultyLoader not initialized");
            return null;
        }

        dict.TryGetValue(id, out var profile);
        return profile;
    }
}
