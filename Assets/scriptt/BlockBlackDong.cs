using UnityEngine;
using DG.Tweening;
using UnityEngine.UI;
using System.Collections.Generic;

public class BlockBlackDong : MonoBehaviour
{
    public MoreCube moreCubeobj;
    public GameObject cubePrefab;              // 小方块预制体
    public GameObject targetFlyObj1;         
    public GameObject targetFlyObj2;
    public GameObject targetFlyObj3;
    public GameObject targetFlyObj4;
    public List<GameObject> cutCubes = new List<GameObject>();              

    private int blockCount = 2;                // 每条边小方块数量（这里是2，2×2×1=4个）
    private float blockSize = 0.5f;            
    private int cubeCout = 0;
    private Queue<GameObject> cubePool = new Queue<GameObject>(); 

    void Start()
    {
        cutCubes.Add(targetFlyObj1);
        cutCubes.Add(targetFlyObj2);
        cutCubes.Add(targetFlyObj3);
        cutCubes.Add(targetFlyObj4);
    }

    public void ExplodeAtPosition(Vector3 position, int score)
    {
        if (cubePrefab == null)
        {
            Debug.LogError("cubePrefab 未赋值！");
            return;
        }

        // 只生成 2×2×1 = 4 个小方块
        cubeCout = 0;
        Vector3 offset = new Vector3(blockCount - 1, blockCount - 1, 0) * 0.5f * blockSize;

        for (int x = 0; x < blockCount; x++)
        {
            for (int y = 0; y < blockCount; y++)
            {
                int cubeIndex = cubeCout; // 保存索引，确定飞向哪个目标点
                cubeCout++;

                Vector3 spawnPos = position + new Vector3(x, y, 0) * blockSize - offset;
                GameObject cube = GetCubeFromPool(spawnPos);
                cube.transform.localScale = Vector3.one * blockSize;

                Renderer renderer = cube.GetComponent<Renderer>();
                if (renderer != null)
                {
                    renderer.material = new Material(renderer.material); 
                    Color randomColor = new Color(Random.value, Random.value, Random.value);
                    renderer.material.color = randomColor;
                }

                // 裂开动画（稍微抖动一下）
                Vector3 crackTarget = cube.transform.position + Random.insideUnitSphere * 0.3f;

                Sequence sequence = DOTween.Sequence();
                sequence.Append(cube.transform.DOMove(crackTarget, 0.4f).SetEase(Ease.OutSine));
                sequence.AppendInterval(Random.Range(0.05f, 0.2f));
                sequence.AppendCallback(() =>
                {
                    FlyToScore(cube, cubeIndex);
                });
            }
        }
    }

    void FlyToScore(GameObject flyingObject, int index)
    {
        if (cutCubes.Count == 0) return;
        if (index >= cutCubes.Count) index = index % cutCubes.Count;

        GameObject targetObj = cutCubes[index];
        if (targetObj == null) return;

        Vector3 targetPosition = targetObj.transform.position;
        Vector3 start = flyingObject.transform.position;

        // 曲线路径（贝塞尔风格）
        Vector3 control1 = start + Vector3.up * Random.Range(0.5f, 1.5f);
        Vector3 control2 = targetPosition + Vector3.up * Random.Range(0.5f, 1.5f);

        Vector3[] path = new Vector3[] { control1, control2, targetPosition };
        float duration = Random.Range(0.8f, 1.2f);

        flyingObject.transform.DOPath(path, duration, PathType.CatmullRom)
            .SetEase(Ease.InOutSine)
            .OnComplete(() =>
            {
                cubeCout--;
                if (cubeCout == 0)
                {
                    moreCubeobj.LessBleed();
                }
                ReturnCubeToPool(flyingObject);
            });
    }

    GameObject GetCubeFromPool(Vector3 position)
    {
        GameObject cube;
        if (cubePool.Count > 0)
        {
            cube = cubePool.Dequeue();
            cube.SetActive(true);
        }
        else
        {
            cube = Instantiate(cubePrefab);
            cube.transform.localScale = Vector3.one * blockSize;
        }

        cube.transform.position = position;
        cube.transform.rotation = Quaternion.identity;
        cube.transform.localScale = Vector3.one * blockSize;

        GameObject cMainObject = GameObject.FindWithTag("cMain");
        cube.transform.SetParent(cMainObject.transform, worldPositionStays: true);
        return cube;
    }

    void ReturnCubeToPool(GameObject cube)
    {
        cube.SetActive(false);
        cubePool.Enqueue(cube);
    }
}
