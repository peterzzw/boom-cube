using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using System;
using DG.Tweening;
public class Ground2:GroundInterface
{
    private Transform boom;
    private GameObject boomPrefab;    // 缓存的 boom 预制体
    public Ground2(){
        
        // GameObject ground = GameObject.FindWithTag("ground");
        // Transform parentTransform = ground.transform; // 获取父物体的 Transform
        // Transform child = parentTransform.Find("g1");
        // Transform parentTransform1 = child.transform; // 获取父物体的 Transform
        // Transform boom = parentTransform1.Find("boom");
        // LineRenderer line = boom.gameObject.AddComponent<LineRenderer>();
        // line.positionCount = 5;

        // Vector3[] points = new Vector3[]
        // {
        //     new Vector3(-7.5f, -2, -7.5f),
        //     new Vector3(-7.5f, -2,  7.5f),
        //     new Vector3( 7.5f, -2,  7.5f),
        //     new Vector3( 7.5f, -2, -7.5f),
        //     new Vector3(-7.5f, -2, -7.5f),
        // };

        // line.useWorldSpace = false; // 重要：使用局部坐标，才能随父物体缩放
        // line.SetPositions(points);

        // line.startWidth = 0.05f;
        // line.endWidth = 0.05f;
        
       
    }
    void Awake() {
        GameObject ground = GameObject.FindWithTag("ground");
        Transform parentTransform = ground.transform; // 获取父物体的 Transform
        Transform child = parentTransform.Find("g1");
        Transform parentTransform1 = child.transform; // 获取父物体的 Transform
        boom = parentTransform1.Find("boom2"); 
                    // Renderer renderer = cubeTransform.GetComponent<Renderer>();
        if (boom != null)
        {
            boomPrefab = boom.gameObject;

            // 关闭原始 boom，不让它运行 update 自毁
            boomPrefab.SetActive(false);
        }
        else
        {
            Debug.LogError("找不到 boom 节点");
        }
    }
    public void showGround(){
        GameObject ground = GameObject.FindWithTag("ground");
        Transform parentTransform = ground.transform; // 获取父物体的 Transform
        for (int i = 0; i < parentTransform.childCount; i++)
        {
            Transform child = parentTransform.GetChild(i);
            string name="g2";
            if (child.name == name)
            {
               child.gameObject.SetActive(true);
            }else{
                child.gameObject.SetActive(false);
            }
            Debug.Log("Child: " + child.name);
        }
       
    }
    public void MusicDong(){
        GameObject ground = GameObject.FindWithTag("ground");
        Transform parentTransform = ground.transform; // 获取父物体的 Transform
        Transform child = parentTransform.Find("g2");
        Transform parentTransform1 = child.transform; // 获取父物体的 Transform
        Transform boom = parentTransform1.Find("pmain");
        if (boom != null && boom.childCount > 0)
        {
            int randomIndex = UnityEngine.Random.Range(0, boom.childCount); // 注意：上限不包含
            Transform randomChild = boom.GetChild(randomIndex);
            PanelAnimate anim = randomChild.GetComponent<PanelAnimate>();
                if (anim == null)
                {
                    anim = randomChild.gameObject.AddComponent<PanelAnimate>();
                }

                anim.Play(); // 每次调用都会重置动画
            // 示例操作
            Debug.Log("随机选中的子节点名：" + randomChild.name);
        }
        else
        {
            Debug.LogWarning("boom 为空或没有子节点");
        }

        // // 在执行动画或位置改变之前，确保位置是正确的
        // Debug.Log("Child:4444 " + clone.transform.localScale.x);
        // Debug.Log("Child:3333 " + clone.transform.localScale.y);
        // Debug.Log("Child: 5555" + clone.transform.localScale.z);
        // Renderer renderer = clone.GetComponent<Renderer>();
        // if (renderer != null)
        // {
        //     // 创建一个新的材质或使用现有的材质
        //     Material newMaterial = new Material(Shader.Find("Standard"));
            
        //     // 可以在这里设置材质的颜色或其他属性
        //     newMaterial.color = Color.red;  // 设置颜色为红色，或根据需要修改
            
        //     // 将材质应用到物体
        //     renderer.material = newMaterial;
        // }
        // clone.SetActive(true);
    } 
}
