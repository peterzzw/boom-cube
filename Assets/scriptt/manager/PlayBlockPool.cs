// SPDX-License-Identifier: MIT
// Copyright (c) 2026 boom-cube contributors
using UnityEngine;

/// <summary>
/// 玩法取块/回收路由：无限模式走 <see cref="CubewuManager"/>，关卡走 <see cref="CubeManager"/>。
/// </summary>
public static class PlayBlockPool
{
    public static GameObject GetCube(Vector3 position, Quaternion rotation)
    {
        if (EndlessMode.Active)
        {
            CubewuManager mgr = CubewuManager.EnsureExists();
            if (mgr != null && mgr.cubePrefab != null)
                return mgr.GetCube(position, rotation);
            Debug.LogError("[PlayBlockPool] 无限模式取块失败：Cubewu 池不可用。");
            return null;
        }

        return CubeManager.Instance != null
            ? CubeManager.Instance.GetCube(position, rotation)
            : null;
    }

    public static void ReturnCube(GameObject cube)
    {
        if (cube == null) return;

        if (CubewuManager.Instance != null && CubewuManager.Instance.IsFromPool(cube))
        {
            CubewuManager.Instance.ReturnCube(cube);
            return;
        }

        if (CubeManager.Instance != null)
            CubeManager.Instance.ReturnCube(cube);
    }

    public static void RecycleAllCubes()
    {
        if (CubeManager.Instance != null)
            CubeManager.Instance.RecycleAllCubes();
        if (CubewuManager.Instance != null)
            CubewuManager.Instance.RecycleAllCubes();
        else if (EndlessMode.Active)
            CubewuManager.EnsureExists()?.RecycleAllCubes();
    }
}
