using System.Collections.Generic;
using UnityEngine;

public class HeightMapBot
{
    const int MIN = -4;
    const int MAX = 5;
    const int SIZE = 10;

    int[,] heightMap = new int[SIZE, SIZE];

    int ToIndex(int v)
    {
        return v - MIN;
    }

    public void BuildHeightMap(List<GameObject> placedBlocks)
    {
        heightMap = new int[SIZE, SIZE];

        foreach (GameObject block in placedBlocks)
        {
            Vector3 p = block.transform.position;

            int x = Mathf.RoundToInt(p.x);
            int z = Mathf.RoundToInt(p.z);
            int y = Mathf.RoundToInt(p.y);

            if (x < MIN || x > MAX || z < MIN || z > MAX)
                continue;

            int ix = ToIndex(x);
            int iz = ToIndex(z);

            if (y + 1 > heightMap[ix, iz])
                heightMap[ix, iz] = y + 1;
        }
    }

    bool IsInside(int x, int z)
    {
        return !(x < MIN || x > MAX || z < MIN || z > MAX);
    }

    public (int rotation, int x, int z) FindBestPlacement(List<List<Vector3>> rotations)
    {
        int bestRotation = 0;
        int bestX = 0;
        int bestZ = 0;

        int bestScore = int.MaxValue;

        for (int r = 0; r < rotations.Count; r++)
        {
            var shape = rotations[r];

            for (int x = MIN; x <= MAX; x++)
            {
                for (int z = MIN; z <= MAX; z++)
                {
                    bool valid = true;
                    int landingHeight = 0;

                    foreach (var offset in shape)
                    {
                        int px = x + (int)offset.x;
                        int pz = z + (int)offset.z;

                        if (!IsInside(px, pz))
                        {
                            valid = false;
                            break;
                        }

                        int ix = ToIndex(px);
                        int iz = ToIndex(pz);

                        landingHeight = Mathf.Max(landingHeight, heightMap[ix, iz]);
                    }

                    if (!valid)
                        continue;

                    if (landingHeight < bestScore)
                    {
                        bestScore = landingHeight;
                        bestRotation = r;
                        bestX = x;
                        bestZ = z;
                    }
                }
            }
        }

        return (bestRotation, bestX, bestZ);
    }
}