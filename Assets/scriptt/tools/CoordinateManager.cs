using UnityEngine;
using System.Collections.Generic;
using System.IO;

[System.Serializable]
public class CoordinateData
{
    public List<Vector3> coordinates = new List<Vector3>();
}

public static class CoordinateManager
{
    // private static string filePath = Path.Combine(Application.persistentDataPath, "coords.json");
    private const string filePath = "Assets/StreamingAssets/coords.json";

    // 读取所有坐标
    public static CoordinateData LoadData()
    {
        if (File.Exists(filePath))
        {
            string json = File.ReadAllText(filePath);
            return JsonUtility.FromJson<CoordinateData>(json);
        }
        else
        {
            return new CoordinateData(); // 返回空数据
        }
    }

    // 保存坐标（追加）
    public static void AddCoordinate(Vector3 newCoord)
    {
        CoordinateData data = LoadData(); // 先加载现有的
        data.coordinates.Add(newCoord);   // 添加新的坐标

        string json = JsonUtility.ToJson(data, true);
        File.WriteAllText(filePath, json); // 保存回去
        Debug.Log($"保存坐标: {newCoord} 到 {filePath}");
    }

    // 清空数据（可选）
    public static void ClearAll()
    {
        if (File.Exists(filePath))
            File.Delete(filePath);
        Debug.Log("已清空所有坐标数据。");
    }
}
