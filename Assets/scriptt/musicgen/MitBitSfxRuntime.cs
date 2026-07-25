// SPDX-License-Identifier: MIT
// Copyright (c) 2026 boom-cube contributors
using UnityEngine;

/// <summary>
/// 科技风 SFX 运行时缓存；始终用生成器，避免旧 8-bit Resources 盖掉新音色。
/// </summary>
public static class MitBitSfxRuntime
{
    static bool ready;
    public static AudioClip Land { get; private set; }
    public static AudioClip Transform { get; private set; }
    public static AudioClip Move { get; private set; }
    public static AudioClip Clear { get; private set; }
    public static AudioClip ClearChord { get; private set; }
    public static AudioClip ClearGain { get; private set; }
    public static AudioClip Wall { get; private set; }
    public static AudioClip Ui { get; private set; }

    public static void EnsureLoaded()
    {
        if (ready) return;
        Land = Gen(MitBitSfxGen.Kind.Land, "land");
        Transform = Gen(MitBitSfxGen.Kind.Transform, "transform");
        Move = Gen(MitBitSfxGen.Kind.Move, "move");
        Clear = Gen(MitBitSfxGen.Kind.Clear, "clear");
        ClearChord = Gen(MitBitSfxGen.Kind.ClearChord, "clear_chord");
        ClearGain = Gen(MitBitSfxGen.Kind.ClearGain, "clear_gain");
        Wall = Gen(MitBitSfxGen.Kind.Wall, "wall");
        Ui = Gen(MitBitSfxGen.Kind.Ui, "ui");
        ready = true;
    }

    public static void Reload()
    {
        ready = false;
        EnsureLoaded();
    }

    static AudioClip Gen(MitBitSfxGen.Kind kind, string fileName)
    {
        return MitBitSfxGen.GenerateClip(kind, "MitTech_" + fileName);
    }
}
