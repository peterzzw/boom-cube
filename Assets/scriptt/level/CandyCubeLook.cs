// SPDX-License-Identifier: MIT
// Copyright (c) 2026 boom-cube contributors
using UnityEngine;

/// <summary>
/// 挂在 Cubewu（或子节点）上：指定 c2 用的糖果 Material。
/// 不填则自动用 Resources/Endless/CandyCube_c2。
/// 改颜色/果冻/高光：编辑 Material 资源即可。
/// </summary>
[DisallowMultipleComponent]
public class CandyCubeLook : MonoBehaviour
{
    [Tooltip("拖 CandyCube_c2 材质到这里；留空则用 Resources 默认")]
    public Material c2Material;

    [Tooltip("Awake / OnValidate 时立刻刷到 c2")]
    public bool applyOnValidate = true;

    void Awake()
    {
        Apply();
    }

    void OnValidate()
    {
        if (applyOnValidate)
            Apply();
    }

    [ContextMenu("Apply Candy To c2")]
    public void Apply()
    {
        // 已停用：不覆盖预制体默认材质
    }
}
