using UnityEngine;
using System.Collections.Generic;
using DG.Tweening;

public class CubeManager : MonoBehaviour
{
    
    public static CubeManager Instance;
    [Header("Cube Pool Settings")]
    public GameObject cubePrefab;
    public int initialPoolSize = 50;
    public bool autoExpand = true;

    private Queue<GameObject> cubePool = new Queue<GameObject>();
    private List<GameObject> activeCubes = new List<GameObject>(); // 正在使用的Cube
    readonly HashSet<GameObject> pooledCubes = new HashSet<GameObject>();

    void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
        }
        else
        {
            Destroy(gameObject);
            return;
        }

        InitializePool();
    }

    void InitializePool()
    {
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
        cube.name = "Cube_PoolItem";
        return cube;
    }

    /// <summary>
    /// 获取一个 Cube 对象（自动扩容）
    /// </summary>
    public GameObject GetCube(Vector3 position, Quaternion rotation)
    {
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
            Debug.LogWarning("CubePool 已空，且未启用自动扩容！");
            return null;
        }

        // cube.transform.SetParent(this.transform, true);
        cube.transform.position = position;
        cube.transform.rotation = rotation;
        cube.transform.localScale = Vector3.one;
        cube.SetActive(true);
        Cube stamp = cube.GetComponent<Cube>();
        if (stamp != null)
            stamp.ClearStampFlags();
        GameUtils.ClearIndestructibleState(cube);
        GameUtils.ShowBlockVisual(cube.transform);
        ViewDepthOcclusion.ClearFromBlock(cube.transform);
        // 第一关不要在取池时刷 DepthLook/主题灰，交给 InitializeBlockVisual 统一银白
        // 第二章：清掉对象池残留 MPB，保留 Cube0 默认材质色
        if (!ChapterUtil.KeepsPrefabBlockMaterial && !GameUtils.IsLevel1)
        {
            foreach (Renderer renderer in GameUtils.GetBlockVisualRenderers(cube.transform))
                GameUtils.ApplyBlockDepthLook(renderer.material);
        }
        else if (GameUtils.IsLevel1 || ChapterUtil.KeepsPrefabBlockMaterial)
        {
            foreach (Renderer renderer in GameUtils.GetBlockVisualRenderers(cube.transform))
            {
                if (renderer != null)
                    renderer.SetPropertyBlock(null);
            }
        }

        if (!activeCubes.Contains(cube))
            activeCubes.Add(cube); // 添加到活跃列表

        return cube;
    }

    /// <summary>
    /// 回收一个 Cube 到池中
    /// </summary>
    public void ReturnCube(GameObject cube)
    {
        if (cube == null) return;
        if (!pooledCubes.Add(cube)) return;

        DOTween.Kill(cube.transform);
        cube.transform.localScale = Vector3.one;
        cube.transform.rotation = Quaternion.identity;
        GameUtils.KillBlockColorTweens(cube.transform);
        GameUtils.ClearIndestructibleState(cube);
        GameUtils.RestoreBlockVisualAppearance(cube.transform);
        GameUtils.ShowBlockVisual(cube.transform);
        EndlessSpecialBlocks.Unregister(cube);
        BlockFaceDigit.Clear(cube);
        EndlessFaceOverlay.ClearFromBlock(cube);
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
        // cube.transform.SetParent(this.transform);
        cubePool.Enqueue(cube);

        activeCubes.Remove(cube); // 从活跃列表移除
    }

    /// <summary>
    /// 回收所有正在使用的Cube
    /// </summary>
    public void RecycleAllCubes()
    {
        for (int i = activeCubes.Count - 1; i >= 0; i--)
        {
            ReturnCube(activeCubes[i]);
        }

        activeCubes.Clear(); // 清空活跃列表
    }
    
}
