using System.Collections.Generic;
using UnityEngine;

public static class LightningSearch
{
    // public static List<List<GameObject>> FindChainLayers(
    //     List<GameObject> allBlocks,
    //     List<GameObject> startBlocks)
    // {
    //     List<List<GameObject>> result = new List<List<GameObject>>();

    //     if (startBlocks == null || startBlocks.Count == 0)
    //         return result;

    //     HashSet<GameObject> visited = new HashSet<GameObject>();
    //     Queue<GameObject> queue = new Queue<GameObject>();

    //     // 👉 第一层
    //     List<GameObject> firstLayer = new List<GameObject>();

    //     foreach (var b in startBlocks)
    //     {
    //         if (b == null) continue;

    //         queue.Enqueue(b);
    //         visited.Add(b);
    //         firstLayer.Add(b);
    //     }

    //     result.Add(firstLayer);

    //     // 👉 BFS
    //     while (queue.Count > 0)
    //     {
    //         int count = queue.Count;
    //         List<GameObject> layer = new List<GameObject>();

    //         for (int i = 0; i < count; i++)
    //         {
    //             GameObject current = queue.Dequeue();

    //             foreach (var n in GetNeighbors(allBlocks, current))
    //             {
    //                 if (n == null || visited.Contains(n))
    //                     continue;

    //                 visited.Add(n);
    //                 queue.Enqueue(n);
    //                 layer.Add(n);
    //             }
    //         }

    //         if (layer.Count > 0)
    //             result.Add(layer);
    //     }

    //     return result;
    // }

    /// 👉 用位置判断邻居
    public static List<GameObject> GetNeighbors(
        List<GameObject> allBlocks,
        GameObject target,
        HashSet<GameObject> excludeSet) // 👈 关键
    {
        List<GameObject> result = new List<GameObject>();

        Vector3 tp = target.transform.position;

        foreach (var b in allBlocks)
        {
            if (b == null || b == target) continue;

            // ❗排除自己人
            if (excludeSet != null && excludeSet.Contains(b)) continue;

            Vector3 p = b.transform.position;

            float dx = Mathf.Abs(tp.x - p.x);
            float dy = Mathf.Abs(tp.y - p.y);
            float dz = Mathf.Abs(tp.z - p.z);

            float t = 0.1f;

            bool isNeighbor =
                (dx > 0.9f && dx < 1.1f && dy < t && dz < t) ||
                (dy > 0.9f && dy < 1.1f && dx < t && dz < t) ||
                (dz > 0.9f && dz < 1.1f && dx < t && dy < t);

            if (isNeighbor)
                result.Add(b);
        }

        return result;
    }
    public static List<GameObject> GetBlocksInRange(
        List<GameObject> allBlocks,
        GameObject center,
        float range)
    {
        List<GameObject> result = new List<GameObject>();

        if (center == null) return result;

        Vector3 cp = center.transform.position;
        float sqrRange = range * range;

        foreach (var b in allBlocks)
        {
            if (b == null || b == center) continue;

            Vector3 p = b.transform.position;

            // 👉 用平方距离（性能更好）
            if ((p - cp).sqrMagnitude <= sqrRange)
            {
                result.Add(b);
            }
        }

        return result;
    }
}