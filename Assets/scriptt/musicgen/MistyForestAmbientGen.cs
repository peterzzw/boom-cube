// SPDX-License-Identifier: MIT
// Copyright (c) 2026 boom-cube contributors
using UnityEngine;

/// <summary>
/// 四档气氛配乐（与视频 0/4/8/12 秒对齐），听感必须明显不同：
/// 1 死寂灰雾 — 几乎只有冷风，无旋律
/// 2 幽林初醒 — 缓慢小调弱旋律，无鼓
/// 3 萤火苏生 — 赛博霓虹脉冲（有节奏）
/// 4 夜林盛放 — 更亮更快的霓虹高潮
/// </summary>
public static class MistyForestAmbientGen
{
    /// <param name="stage">1~4</param>
    public static AudioClip Generate(int stage, float durationSec = 24f, int sampleRate = 44100)
    {
        stage = Mathf.Clamp(stage, 1, 4);
        sampleRate = Mathf.Clamp(sampleRate, 22050, 48000);
        durationSec = Mathf.Clamp(durationSec, 12f, 48f);

        switch (stage)
        {
            case 1:
                return BuildColdAsh(durationSec, sampleRate, 20260724);
            case 2:
                return BuildSoftAwaken(durationSec, sampleRate, 20260725);
            case 3:
            {
                var s = MitProceduralMusicGen.Settings.Default(MitProceduralMusicGen.Preset.Cyberpunk);
                s.durationSec = durationSec;
                s.sampleRate = sampleRate;
                s.seed = 20260726;
                s.prompt = "neon green forest cyber chill dark";
                return MitProceduralMusicGen.GenerateClip(s, "MistyForest_S3_Neon");
            }
            default:
            {
                var s = MitProceduralMusicGen.Settings.Default(MitProceduralMusicGen.Preset.Cyberpunk);
                s.durationSec = durationSec;
                s.sampleRate = sampleRate;
                s.seed = 20260727;
                s.prompt = "neon firefly energy fast cyber 燃";
                return MitProceduralMusicGen.GenerateClip(s, "MistyForest_S4_Bloom");
            }
        }
    }

    public static AudioClip Generate(float durationSec = 28f, int sampleRate = 44100, int seed = 20260724)
    {
        return Generate(1, durationSec, sampleRate);
    }

    // 1：死寂 — 只有风 + 极低频，刻意「没音乐」
    static AudioClip BuildColdAsh(float dur, int sr, int seed)
    {
        int total = Mathf.RoundToInt(sr * dur);
        var samples = new float[total];
        for (int n = 0; n < total; n++)
        {
            float t = n / (float)sr;
            float drone = Mathf.Sin(2f * Mathf.PI * 32f * t) * 0.09f;
            float wind = SoftNoise(n, seed) * SoftNoise(n / 7, seed + 5);
            wind *= 0.09f * (0.45f + 0.55f * Mathf.Sin(t * 0.17f));
            samples[n] = Mathf.Clamp(drone + wind, -1f, 1f) * 0.7f;
        }
        FadeEdges(samples, sr, 1.2f);
        var clip = AudioClip.Create("MistyForest_S1_Ash", total, 1, sr, false);
        clip.SetData(samples, 0);
        return clip;
    }

    // 2：初醒 — 慢速可听出的小调旋律，无鼓无赛博
    static AudioClip BuildSoftAwaken(float dur, int sr, int seed)
    {
        int total = Mathf.RoundToInt(sr * dur);
        var samples = new float[total];
        // 慢旋律音高（Hz），每音约 1.2 秒
        float[] melody = { 196.00f, 220.00f, 233.08f, 196.00f, 174.61f, 196.00f, 246.94f, 220.00f };
        float noteSec = 1.2f;
        var rng = new System.Random(seed);

        int dripN = 6;
        float[] dripAt = new float[dripN];
        for (int i = 0; i < dripN; i++)
            dripAt[i] = 1.5f + (float)rng.NextDouble() * (dur - 3f);

        for (int n = 0; n < total; n++)
        {
            float t = n / (float)sr;
            int ni = Mathf.FloorToInt(t / noteSec) % melody.Length;
            float noteT = (t % noteSec) / noteSec;
            float env = noteT < 0.1f ? noteT / 0.1f : Mathf.Exp(-(noteT - 0.1f) * 2.2f);
            float hz = melody[ni];
            float lead = Mathf.Sin(2f * Mathf.PI * hz * t) * env * 0.22f;
            lead += Mathf.Sin(2f * Mathf.PI * hz * 0.5f * t) * env * 0.08f;

            float pad = Mathf.Sin(2f * Mathf.PI * 130.81f * t) * 0.08f
                      + Mathf.Sin(2f * Mathf.PI * 164.81f * t) * 0.06f;
            pad *= 0.6f + 0.4f * Mathf.Sin(t * 0.2f);

            float wind = SoftNoise(n, seed) * SoftNoise(n / 4, seed + 2) * 0.035f;

            float drip = 0f;
            for (int d = 0; d < dripN; d++)
            {
                float dt = t - dripAt[d];
                if (dt < 0f || dt > 0.15f) continue;
                float e = Mathf.Exp(-dt * 20f);
                drip += Mathf.Sin(2f * Mathf.PI * (850f + d * 55f) * t) * e * 0.045f;
            }

            samples[n] = Mathf.Clamp((lead + pad + wind + drip) * 0.95f, -1f, 1f);
        }
        FadeEdges(samples, sr, 1.0f);
        var clip = AudioClip.Create("MistyForest_S2_Awaken", total, 1, sr, false);
        clip.SetData(samples, 0);
        return clip;
    }

    static void FadeEdges(float[] samples, int sr, float fadeSec)
    {
        int fade = Mathf.Clamp(Mathf.RoundToInt(sr * fadeSec), 1, samples.Length / 4);
        for (int i = 0; i < fade; i++)
        {
            float a = i / (float)fade;
            samples[i] *= a;
            samples[samples.Length - 1 - i] *= a;
        }
    }

    static float SoftNoise(int n, int salt)
    {
        uint x = (uint)(n * 374761393 + salt * 668265263);
        x = (x ^ (x >> 13)) * 1274126177u;
        x ^= x >> 16;
        return (x & 0xFFFF) / 65535f * 2f - 1f;
    }
}
