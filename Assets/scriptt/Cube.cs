using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using DG.Tweening;

public class Cube : MonoBehaviour
{
  
    public int type = 1;//1是普通，2是技能
    public int skillType = 0;//0是震动，1是四周碰撞

    /// <summary>不可消除、不下落的静态障碍块（仍占格，可凑满行/列）。</summary>
    public bool isIndestructible;

    /// <summary>标成障碍前缓存的 sharedMaterial，回池时还原。</summary>
    public Material indestructibleRestoreMat;

    public Color originalColor;
    public BlockColorType ColorType;//1是普通，2是技能

    /// <summary>表面数字贴花：≥0 为数字；-1 表示无；-2 为禁止符。</summary>
    public int faceDigit = -1;

    /// <summary>本局金币列/排落地后已贴金币。</summary>
    public bool goldCoinStamped;

    /// <summary>第六关落到房子补给格后已贴房子。</summary>
    public bool houseStamped;

    /// <summary>预制体材质原始底色（堆叠层次压暗前缓存）。</summary>
    public Color prefabRestColor = Color.white;
    public Color prefabRestEmission = Color.black;
    public bool hasPrefabRestColor;

    public void setBlockColorType(Color type)
    {
        originalColor = type;
    }
}
