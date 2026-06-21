using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class CubeBoom : MonoBehaviour
{
    private Transform boom;
    private List<List<Vector3>> randomArrayTemp;
    void Start()
    {
        GameObject ground = GameObject.FindWithTag("ground");
        Transform parentTransform = ground.transform; // 获取父物体的 Transform
        Transform child = parentTransform.Find("g2");
        Transform parentTransform1 = child.transform; // 获取父物体的 Transform
        boom = parentTransform1.Find("pmain"); 
        for (int i = 0; i < boom.childCount; i++)
        {
            Transform panel = boom.GetChild(i);
            Renderer renderer = panel.GetComponent<Renderer>();
            if (renderer != null)
            {
                // 从 Resources 文件夹加载材质
                Material prefabMaterial = Resources.Load<Material>("panelg2");

                if (prefabMaterial != null)
                {
                    // 使用共享材质 or 实例化副本
                    renderer.material = new Material(prefabMaterial); // 实例化副本，避免影响原材质
                    renderer.material.color = new Color(48f / 255f, 48f / 255f, 48f / 255f); // 设置颜色为 RGB(48,48,48)
                    // 或者直接使用 prefabMaterial（共享材质）
                    // renderer.sharedMaterial = prefabMaterial;
                }
                else
                {
                    Debug.LogWarning("未能加载材质：MyMaterial");
                }
            }
            Debug.Log("Child: " + panel.name);
        }
    }
    void createFuck(){
        // randomArrayTemp = GetRandomFirstArray();
        //     var nowArray = randomArrayTemp[boxIndex];
        //     if (nowArray != null)
        //     {
        //         foreach (Vector3 v in nowArray)
        //         {   
        //             Vector3 vtemp = v;
        //             vtemp.y+=20;
        //             // vtemp.x+=-10;
        //             // vtemp.z+=5;
        //             GameObject clone = Instantiate(original, vtemp, Quaternion.identity);
        //             AllBlocks.Add(clone);
        //             Transform cubeTransform = clone.transform.Find("Cube");  
        //             Renderer renderer = cubeTransform.GetComponent<Renderer>();
        //             renderer.sortingOrder = 5;
        //             renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        //             renderer.receiveShadows = false;
        //             clonesFront.Add(clone);
        //         }
        //     }
    }
    // List<List<Vector3>> GetRandomFirstArray()
    // {
    //     // 定义方块类型
    //     BlockType[] types = { BlockType.TYPE_L, BlockType.TYPE_T, BlockType.TYPE_Z,BlockType.TYPE_I };
    //     System.Random random = new System.Random();
        
    //     // 随机获取方块类型
    //     BlockType randomType = types[random.Next(types.Length)];

    //     // ✅ 通过 BlockData 的静态方法获取
    //     // List<List<Vector3>> blockList = BlockDataX.GetBlockData(randomType);
    //     // System.Random random = new System.Random();
    //     int indx= random.Next(3);
    //     clonesFrontType= indx;
    //     if(indx == 0){
    //         return BlockDataY.GetBlockData(randomType);
    //     }else if(indx==1){
    //         return BlockDataX.GetBlockData(randomType);
    //     }else{
    //         return BlockDataZ.GetBlockData(randomType);
    //     } 
    // }
    GameObject createCube(Vector3 vtemp){
        GameObject original = GameObject.FindWithTag("MyCube");
        GameObject clone = Instantiate(original, vtemp, Quaternion.identity);
        GameUtils.ShowBlockVisual(clone.transform);
        foreach (Renderer renderer in GameUtils.GetBlockVisualRenderers(clone.transform))
        {
            renderer.sortingOrder = 5;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
        }
        return clone;
    }
    List<Vector3> GenerateCoordinates(int count)
    {
        List<Vector3> result = new List<Vector3>();
        int attempts = 0;

        while (result.Count < count && attempts < count * 10)
        {
            float x = Random.Range(-20f, 20f);
            float z = Random.Range(-20f, 20f);
            float y = 0f;

            bool xValid = (x < -6f && x > -20f) || (x > 6f && x < 20f);
            bool zValid = (z < -6f && z > -20f) || (z > 6f && z < 20f);

            if (xValid && zValid)
            {
                result.Add(new Vector3(x, y, z));
            }

            attempts++;
        }

        return result;
    }
}
