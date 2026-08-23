// SPDX-License-Identifier: MIT
// Copyright (c) 2026 boom-cube contributors
using UnityEngine;

/// <summary>
/// 曾用于覆盖 Cubewu/c2 糖果 Shader；已停用，c2 保持预制体默认材质。
/// </summary>
public static class CandyBlockStyle
{
    public const string C2NodeName = "c2";
    public const string ResourcePath = "Endless/CandyCube_c2";
    public const string ShaderName = "BoomCube/CandyCube";

    /// <summary>已停用：不再覆盖 c2 材质。</summary>
    public static void EnsureC2Material(Transform cubewuRoot)
    {
    }
}
