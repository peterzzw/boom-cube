// SPDX-License-Identifier: MIT
// Copyright (c) 2026 boom-cube contributors
using UnityEngine;

/// <summary>
/// 8-bit SFX 运行时缓存；MusicMain 播放时优先走这里。
/// </summary>
public static class MitBitSfxRuntime
{
    static bool ready;
    public static AudioClip Land { get; private set; }
    public static AudioClip Transform { get; private set; }
    public static AudioClip Move { get; private set; }
    public static AudioClip Clear { get; private set; }

    public static void EnsureLoaded()
    {
        if (ready) return;
        Land = LoadOrGenerate(MitBitSfxGen.Kind.Land, "land");
        Transform = LoadOrGenerate(MitBitSfxGen.Kind.Transform, "transform");
        Move = LoadOrGenerate(MitBitSfxGen.Kind.Move, "move");
        Clear = LoadOrGenerate(MitBitSfxGen.Kind.Clear, "clear");
        ready = true;
    }

    static AudioClip LoadOrGenerate(MitBitSfxGen.Kind kind, string fileName)
    {
        AudioClip clip = Resources.Load<AudioClip>("Sfx/8bit/" + fileName);
        if (clip != null) return clip;
        return MitBitSfxGen.GenerateClip(kind, "Mit8bit_" + fileName);
    }
}
