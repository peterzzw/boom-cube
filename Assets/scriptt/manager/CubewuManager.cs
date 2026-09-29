// SPDX-License-Identifier: MIT
// Copyright (c) 2026 boom-cube contributors
using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// 无限模式专用方块池：预制体为场景根节点 <c>Cubewu</c>，与 <see cref="CubeManager"/> 完全独立。
/// </summary>
public class CubewuManager : MonoBehaviour
{
    public const string PrefabObjectName = "Cubewu";
    const string PoolItemName = "Cubewu_PoolItem";

    public static CubewuManager Instance { get; private set; }

    [Header("Cubewu Pool Settings")]
    public GameObject cubePrefab;
    public int initialPoolSize = 50;
    public bool autoExpand = true;

    readonly Queue<GameObject> cubePool = new Queue<GameObject>();
    readonly List<GameObject> activeCubes = new List<GameObject>();
    readonly HashSet<GameObject> owned = new HashSet<GameObject>();
    readonly HashSet<GameObject> pooledCubes = new HashSet<GameObject>();

    /// <summary>确保管理器存在并已绑定 Cubewu 预制体。</summary>
    public static CubewuManager EnsureExists()
    {
        if (Instance != null && Instance.cubePrefab != null)
            return Instance;

        if (Instance == null)
        {
            var go = new GameObject("CubewuManager");
            Instance = go.AddComponent<CubewuManager>();
        }

        if (Instance.cubePrefab == null)
            Instance.cubePrefab = FindCubewuPrefab();

        if (Instance.cubePrefab == null)
        {
            Debug.LogError("[CubewuManager] 场景根下未找到名为 Cubewu 的预制体节点。无限模式无法取块。");
            return Instance;
        }

        if (Instance.cubePool.Count == 0 && Instance.activeCubes.Count == 0 && Instance.owned.Count == 0)
            Instance.InitializePool();

        return Instance;
    }

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        if (cubePrefab == null)
            cubePrefab = FindCubewuPrefab();
        if (cubePrefab != null && owned.Count == 0)
            InitializePool();
    }

    void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

    static GameObject FindCubewuPrefab()
    {
        Scene scene = SceneManager.GetActiveScene();
        if (scene.IsValid())
        {
            GameObject[] roots = scene.GetRootGameObjects();
            for (int i = 0; i < roots.Length; i++)
            {
                GameObject root = roots[i];
                if (root != null && root.name == PrefabObjectName)
                    return root;
            }
        }

        // 含未激活；仅取场景内对象，排除资产
        Transform[] all = Resources.FindObjectsOfTypeAll<Transform>();
        for (int i = 0; i < all.Length; i++)
        {
            Transform t = all[i];
            if (t == null || t.name != PrefabObjectName) continue;
            if (t.parent != null) continue;
            GameObject go = t.gameObject;
            if (!go.scene.IsValid() || !go.scene.isLoaded) continue;
            return go;
        }

        return null;
    }

    void InitializePool()
    {
        if (cubePrefab == null) return;

        cubePrefab.SetActive(false);
        for (int i = 0; i < initialPoolSize; i++)
        {
            GameObject cube = CreateNewCube();
            cube.SetActive(false);
            cubePool.Enqueue(cube);
            pooledCubes.Add(cube);
        }
    }

    GameObject CreateNewCube()
    {
        GameObject cube = Instantiate(cubePrefab);
        cube.name = PoolItemName;
        owned.Add(cube);
        return cube;
    }

    public bool IsFromPool(GameObject cube)
    {
        return cube != null && owned.Contains(cube);
    }

    public GameObject GetCube(Vector3 position, Quaternion rotation)
    {
        if (cubePrefab == null)
        {
            cubePrefab = FindCubewuPrefab();
            if (cubePrefab == null)
            {
                Debug.LogError("[CubewuManager] GetCube 失败：没有 Cubewu 预制体。");
                return null;
            }
            if (owned.Count == 0)
                InitializePool();
        }

        GameObject cube;
        if (cubePool.Count > 0)
        {
            cube = cubePool.Dequeue();
            pooledCubes.Remove(cube);
        }
        else if (autoExpand)
        {
            cube = CreateNewCube();
        }
        else
        {
            Debug.LogWarning("[CubewuManager] 池已空且未启用自动扩容。");
            return null;
        }

        cube.transform.position = position;
        cube.transform.rotation = rotation;
        cube.SetActive(true);
        Cube stamp = cube.GetComponent<Cube>();
        if (stamp != null)
            stamp.ClearStampFlags();
        GameUtils.ClearIndestructibleState(cube);
        GameUtils.ShowBlockVisual(cube.transform);
        ViewDepthOcclusion.ClearFromBlock(cube.transform);

        // 无限模式：清掉 MPB，保留 Cubewu/c1|c2|c3 预制体默认材质
        foreach (Renderer renderer in GameUtils.GetBlockVisualRenderers(cube.transform))
        {
            if (renderer != null)
                renderer.SetPropertyBlock(null);
        }

        if (!activeCubes.Contains(cube))
            activeCubes.Add(cube);

        return cube;
    }

    public void ReturnCube(GameObject cube)
    {
        if (cube == null) return;
        if (!owned.Contains(cube)) return;
        if (!pooledCubes.Add(cube)) return;

        DOTween.Kill(cube.transform);
        GameUtils.KillBlockColorTweens(cube.transform);
        GameUtils.ClearIndestructibleState(cube);
        GameUtils.RestoreBlockVisualAppearance(cube.transform);
        GameUtils.ShowBlockVisual(cube.transform);
        BlockFaceDigit.Clear(cube);
        EndlessFaceOverlay.ClearFromBlock(cube);
        EndlessSpecialBlocks.Unregister(cube);
        GoldLaneRound.ClearFromBlock(cube);
        DoubleDropFace.ClearFromBlock(cube);
        RangeBlastFace.ClearFromBlock(cube);
        PassiveSkillUtil.ClearFromBlock(cube);
        SkillMarkArt.ClearFromBlock(cube);
        BlockMergeFace.ClearFromBlock(cube);
        RangeMergeFace.ClearFromBlock(cube);
        OmniClearFace.ClearFromBlock(cube);
        GlobalCollapseFace.ClearFromBlock(cube);
        ChainClearFace.ClearFromBlock(cube);
        HouseSupplyPad.ClearFromBlock(cube);
        GoldRecycleFace.ClearFromBlock(cube);
        cube.SetActive(false);
        cubePool.Enqueue(cube);
        activeCubes.Remove(cube);
    }

    public void RecycleAllCubes()
    {
        for (int i = activeCubes.Count - 1; i >= 0; i--)
            ReturnCube(activeCubes[i]);
        activeCubes.Clear();
    }
}
