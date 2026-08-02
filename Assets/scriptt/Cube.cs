using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using DG.Tweening;

public class Cube : MonoBehaviour
{
  
    public int type = 1;//1是普通，2是技能
    public int skillType = 0;//0是震动，1是四周碰撞

    public Color originalColor;
    public BlockColorType ColorType;//1是普通，2是技能

    /// <summary>预制体材质原始底色（堆叠层次压暗前缓存）。</summary>
    public Color prefabRestColor = Color.white;
    public Color prefabRestEmission = Color.black;
    public bool hasPrefabRestColor;

    public void setBlockColorType(Color type)
    {
        originalColor = type;
    }
}
