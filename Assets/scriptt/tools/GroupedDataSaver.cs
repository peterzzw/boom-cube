using System.Collections.Generic;
using System.IO;
using UnityEngine;

public class GroupedDataSaver : MonoBehaviour
{
    [System.Serializable]
    public class Coordinate
    {
        public float x;
        public float y;
        public float z;

        public Coordinate(Vector3 v)
        {
            x = v.x;
            y = v.y;
            z = v.z;
        }

        public Vector3 ToVector3() => new Vector3(x, y, z);
    }

    [System.Serializable]
    public class DataGroup
    {
        public int id;
        public string blockType;
        public List<Coordinate> coords = new List<Coordinate>();
    }

    [System.Serializable]
    public class DataGroupList
    {
        public List<DataGroup> groups = new List<DataGroup>();
    }

    private DataGroupList allData = new DataGroupList();
    private const string filePath = "Assets/StreamingAssets/coordsCube.json";
    void Start()
    {
        
        LoadAll();
    }
    void OnEnable()
    {
       
        LoadAll();
    }
    /// <summary>
    /// 添加一组数据
    /// </summary>
    public void AddGroup(int id, string type, List<Vector3> coords)
    {
        if (coords == null || coords.Count != 4)
        {
            Debug.LogError("每组必须包含4个坐标！");
            return;
        }

        DataGroup group = new DataGroup
        {
            id = id,
            blockType = type
        };

        foreach (var v in coords)
            group.coords.Add(new Coordinate(v));

        allData.groups.Add(group);
        SaveAll();

        Debug.Log($"添加数据组成功（当前总数：{allData.groups.Count}）");
    }

    /// <summary>
    /// 保存全部数据到文件
    /// </summary>
    private void SaveAll()
    {
        string json = JsonUtility.ToJson(allData, true);
        File.WriteAllText(filePath, json);
    }

    /// <summary>
    /// 从文件加载所有数据
    /// </summary>
    private void LoadAll()
    {
        if (!File.Exists(filePath))
        {
            Debug.Log("没有现有数据文件，新建一个。");
            allData = new DataGroupList();
            return;
        }

        string json = File.ReadAllText(filePath);
        allData = JsonUtility.FromJson<DataGroupList>(json);
        Debug.Log($"读取数据组数量：{allData.groups.Count}");
    }

    /// <summary>
    /// 删除第一个数据组
    /// </summary>
    public void RemoveFirstGroup()
    {
        if (allData.groups.Count > 0)
        {
            allData.groups.RemoveAt(0);
            SaveAll();
            Debug.Log("已删除第一个数据组");
        }
    }

    /// <summary>
    /// 获取所有数据
    /// </summary>
    public List<DataGroup> GetAllGroups() => allData.groups;
}
