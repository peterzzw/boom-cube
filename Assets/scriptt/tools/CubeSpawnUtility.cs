using System.Collections.Generic;
using UnityEngine;

public static class CubeSpawnUtility
{
    private static int[] cubeCounts = { 2, 3, 4, 5, 6 }; // 难度等级对应方块数量
    private static int minDistanceInGrids = 1; // 最小格子间隔（单位：格子）

    /// <summary>
    /// 获取指定难度的随机方块坐标（坐标为整数格子点）
    /// </summary>
    public static List<Vector3> GetCubePositions(int difficultyLevel)
    {
        List<Vector3> positions = new List<Vector3>();

        if (difficultyLevel < 1 || difficultyLevel > cubeCounts.Length)
        {
            Debug.LogError("Invalid difficulty level!");
            return positions;
        }

        int count = cubeCounts[difficultyLevel - 1];
        int maxY = Mathf.Min(5, 1 + difficultyLevel * 1); // 难度越低，高度越低（等级1→Y2，等级5→Y6）

        List<Vector3> allPossiblePositions = GenerateAllGridPositions(maxY);

        int safetyCounter = 0;

        while (positions.Count < count && safetyCounter < 1000)
        {
            Vector3 newPos = allPossiblePositions[Random.Range(0, allPossiblePositions.Count)];

            // 检查是否与已放置的方块保持最小距离
            bool isFarEnough = true;
            foreach (var pos in positions)
            {
                if (Mathf.Abs(newPos.x - pos.x) < minDistanceInGrids &&
                    Mathf.Abs(newPos.y - pos.y) < minDistanceInGrids &&
                    Mathf.Abs(newPos.z - pos.z) < minDistanceInGrids)
                {
                    isFarEnough = false;
                    break;
                }
            }

            if (isFarEnough)
            {
                positions.Add(newPos);
            }

            safetyCounter++;
        }

        if (safetyCounter >= 1000)
        {
            Debug.LogWarning("生成方块时陷入死循环，请检查格子范围与间距设置！");
        }

        return positions;
    }

    private static List<Vector3> GenerateAllGridPositions(int maxY)
    {
        List<Vector3> gridPositions = new List<Vector3>();

        for (int x = -4; x <= 5; x++)
        {
            for (int y = 0; y <= maxY; y++) // 高度限制
            {
                for (int z = -4; z <= 5; z++)
                {
                    gridPositions.Add(new Vector3(x, y, z));
                }
            }
        }

        return gridPositions;
    }
}
