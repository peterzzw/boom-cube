using UnityEngine;
using UnityEditor;
using System.Collections.Generic;
using System.IO;

[System.Serializable]
public class LevelConfig
{
    public int levelIndex;
    public List<List<int>> initialBlocks = new List<List<int>>();
    public List<int> skillBlockWaves = new List<int>();
}

[System.Serializable]
public class LevelConfigList
{
    public List<LevelConfig> levels = new List<LevelConfig>();
}

public class LevelConfigEditorWindow : EditorWindow
{
    private LevelConfigList levelConfigList = new LevelConfigList();
    private Vector2 scrollPos;
    private string savePath = "Assets/Resources/Configs/LevelConfigs.json";

    [MenuItem("Tools/Level Config Editor")]
    public static void ShowWindow()
    {
        GetWindow<LevelConfigEditorWindow>("Level Config Editor");
    }

    private void OnGUI()
    {
        if (GUILayout.Button("Add New Level"))
        {
            levelConfigList.levels.Add(new LevelConfig { levelIndex = levelConfigList.levels.Count + 1 });
        }

        scrollPos = EditorGUILayout.BeginScrollView(scrollPos);

        for (int i = 0; i < levelConfigList.levels.Count; i++)
        {
            var level = levelConfigList.levels[i];
            EditorGUILayout.BeginVertical("box");
            EditorGUILayout.LabelField("Level " + level.levelIndex, EditorStyles.boldLabel);

            level.levelIndex = EditorGUILayout.IntField("Level Index", level.levelIndex);

            if (GUILayout.Button("Add Row to Initial Blocks"))
                level.initialBlocks.Add(new List<int> { 0, 0, 0, 0 });

            for (int r = 0; r < level.initialBlocks.Count; r++)
            {
                EditorGUILayout.BeginHorizontal();
                EditorGUILayout.LabelField("Row " + (r + 1));
                for (int c = 0; c < level.initialBlocks[r].Count; c++)
                {
                    level.initialBlocks[r][c] = EditorGUILayout.IntField(level.initialBlocks[r][c], GUILayout.Width(30));
                }
                if (GUILayout.Button("X", GUILayout.Width(20)))
                {
                    level.initialBlocks.RemoveAt(r);
                    break;
                }
                EditorGUILayout.EndHorizontal();
            }

            EditorGUILayout.LabelField("Skill Block Waves");
            EditorGUILayout.BeginHorizontal();
            for (int j = 0; j < level.skillBlockWaves.Count; j++)
            {
                level.skillBlockWaves[j] = EditorGUILayout.IntField(level.skillBlockWaves[j]);
                if (GUILayout.Button("X", GUILayout.Width(20)))
                {
                    level.skillBlockWaves.RemoveAt(j);
                    break;
                }
            }
            if (GUILayout.Button("+", GUILayout.Width(30)))
            {
                level.skillBlockWaves.Add(0);
            }
            EditorGUILayout.EndHorizontal();

            if (GUILayout.Button("Delete Level"))
            {
                levelConfigList.levels.RemoveAt(i);
                break;
            }

            EditorGUILayout.EndVertical();
        }

        EditorGUILayout.EndScrollView();

        if (GUILayout.Button("Save Config"))
        {
            SaveConfig();
        }
    }

    private void SaveConfig()
    {
        if (!Directory.Exists("Assets/Resources/Configs"))
        {
            Directory.CreateDirectory("Assets/Resources/Configs");
        }

        string json = JsonUtility.ToJson(levelConfigList, true);
        File.WriteAllText(savePath, json);
        Debug.Log("Level Config saved to: " + savePath);
        AssetDatabase.Refresh();
    }
}
