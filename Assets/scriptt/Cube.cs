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

    /// <summary>扣血障碍：&gt;1 时不可消，满行每卷入一次 -1；到 1 变普通块且不显示数字。</summary>
    public int clearHitsLeft;

    /// <summary>标成障碍前缓存的 sharedMaterial，回池时还原。</summary>
    public Material indestructibleRestoreMat;

    public Color originalColor;
    public BlockColorType ColorType;//1是普通，2是技能

    /// <summary>表面数字贴花：≥0 为数字；-1 表示无；-2 为禁止符。</summary>
    public int faceDigit = -1;

    /// <summary>合并大于 50 已升过级：绿框，不再被吸走合并。</summary>
    public bool mergeLocked;

    /// <summary>本局金币列/排落地后已贴金币。</summary>
    public bool goldCoinStamped;

    /// <summary>测试用回收核心外观；消除逻辑仍当普通块。</summary>
    public bool goldRecycleStamped;

    /// <summary>第六关落到房子补给格后已贴房子。</summary>
    public bool houseStamped;

    /// <summary>技能面贴是否应显示。闪白结束按此恢复，避免对象池里的旧贴图被重新点亮。</summary>
    public bool doubleDropStamped;
    public bool rangeBlastStamped;
    public bool passiveRangeBlastStamped;
    public bool passiveOmniClearStamped;
    public bool passiveBlockMergeStamped;
    public bool passiveRangeMergeStamped;
    public bool passiveSmartFillStamped;

    public bool HasPassiveSkillStamp =>
        passiveRangeBlastStamped || passiveOmniClearStamped;

    /// <summary>场上带技能标记、不能被其它消除顺带走的方块。</summary>
    public bool HasClearSkillStamp =>
        HasPassiveSkillStamp
        || rangeBlastStamped || omniClearStamped || chainClearStamped
        || blockMergeStamped || rangeMergeStamped || globalCollapseStamped
        || passiveBlockMergeStamped || passiveRangeMergeStamped || passiveSmartFillStamped;
    public bool blockMergeStamped;
    public bool rangeMergeStamped;
    public bool omniClearStamped;
    public bool globalCollapseStamped;
    public bool chainClearStamped;

    /// <summary>预制体材质原始底色（堆叠层次压暗前缓存）。</summary>
    public Color prefabRestColor = Color.white;
    public Color prefabRestEmission = Color.black;
    public bool hasPrefabRestColor;

    public void setBlockColorType(Color type)
    {
        originalColor = type;
    }

    /// <summary>回池/新块：清掉金币、房子、技能面标记，避免只藏贴图却仍按旧属性结算。</summary>
    public void ClearStampFlags()
    {
        goldCoinStamped = false;
        mergeLocked = false;
        goldRecycleStamped = false;
        houseStamped = false;
        clearHitsLeft = 0;
        doubleDropStamped = false;
        rangeBlastStamped = false;
        passiveRangeBlastStamped = false;
        passiveOmniClearStamped = false;
        passiveBlockMergeStamped = false;
        passiveRangeMergeStamped = false;
        passiveSmartFillStamped = false;
        blockMergeStamped = false;
        rangeMergeStamped = false;
        omniClearStamped = false;
        globalCollapseStamped = false;
        chainClearStamped = false;
    }
}
