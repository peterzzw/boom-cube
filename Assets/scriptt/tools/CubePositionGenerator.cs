using System.Collections.Generic;
using UnityEngine;

public static class CubePositionGenerator
{
    // 场景范围参数
    private static int minX = -4;
    private static int maxX = 5;
    private static int minZ = -4;
    private static int maxZ = 5;
    private static int minY = 0;
    private static int maxY = 5;

    private static int minDistance = 1; // 最小间距（单位：格子）

    /// <summary>
    /// 根据数量返回不重叠的方块坐标列表
    /// </summary>
    public static List<Vector3> GenerateCubePositions(int xishu)
    {   
        int cubeCount = xishu;
        List<Vector3> positions = new List<Vector3>();
        List<Vector3> allPossiblePositions = GenerateAllGridPositions();

        int safetyCounter = 0;

        while (positions.Count < cubeCount && safetyCounter < 1000)
        {
            Vector3 candidatePos = allPossiblePositions[Random.Range(0, allPossiblePositions.Count)];

            // 保证与已放置的方块有最小间距
            bool isFarEnough = true;
            foreach (var pos in positions)
            {
                if (Vector3.Distance(candidatePos, pos) < minDistance)
                {
                    isFarEnough = false;
                    break;
                }
            }

            if (isFarEnough)
            {
                positions.Add(candidatePos);
            }

            safetyCounter++;
        }

        if (safetyCounter >= 1000)
        {
            Debug.LogWarning("生成方块位置时陷入死循环，请检查参数范围！");
        }

        return positions;
    }
    public static int GetCubeCountByDifficulty(int difficultyLevel)
    {
        int minCount = 5 + (difficultyLevel - 1) * 5;
        int maxCount = minCount + 5;

        if (difficultyLevel < 1 || difficultyLevel > 5)
        {
            Debug.LogError("Invalid difficulty level! Must be between 1 and 5.");
            return 5;
        }

        return Random.Range(minCount, maxCount + 1); // +1是因为Random上限不包含
    }
   
    public static int GetTargetEliminationCount(int difficultyLevel)
    {
        switch (difficultyLevel)
            {
                case 1: return 5;    // 简单：5次
                case 2: return 10;   // 普通：10次
                case 3: return 15;   // 稍难：15次
                case 4: return 20;   // 困难：20次
                case 5: return 25;   // 挑战：25次
                default:
                    Debug.LogWarning("Invalid difficulty level, defaulting to Level 1");
                    return 5;
            }
    }
    private static List<Vector3> GenerateAllGridPositions()
    {
        List<Vector3> gridPositions = new List<Vector3>();

        for (int x = minX; x <= maxX; x++)
        {
            for (int y = minY; y <= maxY; y++)
            {
                for (int z = minZ; z <= maxZ; z++)
                {
                    gridPositions.Add(new Vector3(x, y, z));
                }
            }
        }

        return gridPositions;
    }
}
