// SPDX-License-Identifier: MIT
// Copyright (c) 2026 boom-cube contributors
using UnityEngine;

/// <summary>
/// 四档气氛配乐（与背景视频 0/4/8/12 秒段对齐）：
/// 1 死寂灰雾 · 2 幽林初醒 · 3 萤火苏生 · 4 夜林盛放
/// </summary>
public static class MistyForestAmbientGen
{
    static readonly int[] StageSeeds = { 20260724, 20260725, 20260726, 20260727 };

    /// <param name="stage">1~4</param>
    public static AudioClip Generate(int stage, float durationSec = 24f, int sampleRate = 44100)
    {
        stage = Mathf.Clamp(stage, 1, 4);
        sampleRate = Mathf.Clamp(sampleRate, 22050, 48000);
        durationSec = Mathf.Clamp(durationSec, 12f, 48f);
        int total = Mathf.RoundToInt(sampleRate * durationSec);
        var samples = new float[total];
        int seed = StageSeeds[stage - 1];
        var rng = new System.Random(seed);

        switch (stage)
        {
            case 1: FillStage1ColdAsh(samples, sampleRate, durationSec, seed, rng); break;
            case 2: FillStage2Awaken(samples, sampleRate, durationSec, seed, rng); break;
            case 3: FillStage3Neon(samples, sampleRate, durationSec, seed, rng); break;
            default: FillStage4Bloom(samples, sampleRate, durationSec, seed, rng); break;
        }

        ApplyLoopFades(samples, sampleRate);
        var clip = AudioClip.Create($"MistyForest_S{stage}", total, 1, sampleRate, false);
        clip.SetData(samples, 0);
        return clip;
    }

    public static AudioClip Generate(float durationSec = 28f, int sampleRate = 44100, int seed = 20260724)
    {
        return Generate(1, durationSec, sampleRate);
    }

    // ——— 1 死寂灰雾：极低频冷风 + 空寂 ———
    static void FillStage1ColdAsh(float[] samples, int sr, float dur, int seed, System.Random rng)
    {
        for (int n = 0; n < samples.Length; n++)
        {
            float t = n / (float)sr;
            // 极低频 hum
            float drone = Mathf.Sin(2f * Mathf.PI * 36f * t) * 0.14f
                        + Mathf.Sin(2f * Mathf.PI * 48.5f * t) * 0.08f;
            drone *= 0.65f + 0.35f * Mathf.Sin(t * 0.11f);

            // 冷风噪声（干、空）
            float wind = SoftNoise(n, seed) * SoftNoise(n / 5, seed + 9);
            wind *= 0.07f * (0.5f + 0.5f * Mathf.Sin(t * 0.19f + 0.7f));

            // 偶发极远的金属感空响（很轻）
            float hollow = 0f;
            float ht = Mathf.Repeat(t * 0.07f, 1f);
            if (ht > 0.92f)
            {
                float e = (ht - 0.92f) / 0.08f;
                hollow = Mathf.Sin(2f * Mathf.PI * 220f * t) * e * (1f - e) * 0.025f;
            }

            samples[n] = SoftClip((drone + wind + hollow) * 0.85f);
        }
    }

    // ——— 2 幽林初醒：轻 pad + 湿润感 ———
    static void FillStage2Awaken(float[] samples, int sr, float dur, int seed, System.Random rng)
    {
        float[] chord = { 130.81f, 155.56f, 196.00f, 246.94f }; // 偏暗小调感
        int dripCount = 5;
        float[] dripAt = new float[dripCount];
        for (int i = 0; i < dripCount; i++)
            dripAt[i] = 2f + (float)rng.NextDouble() * (dur - 4f);

        for (int n = 0; n < samples.Length; n++)
        {
            float t = n / (float)sr;

            float pad = 0f;
            for (int c = 0; c < chord.Length; c++)
            {
                float hz = chord[c] * (1f + 0.001f * Mathf.Sin(t * (0.09f + c * 0.02f)));
                float amp = 0.12f / (1f + c * 0.4f);
                pad += Mathf.Sin(2f * Mathf.PI * hz * t) * amp;
            }
            pad *= 0.55f + 0.45f * (0.5f + 0.5f * Mathf.Sin(t * 0.14f));

            float drone = Mathf.Sin(2f * Mathf.PI * 55f * t) * 0.10f
                        + Mathf.Sin(2f * Mathf.PI * 82.4f * t) * 0.06f;

            float wind = SoftNoise(n, seed) * SoftNoise(n / 4, seed + 3);
            wind *= 0.05f * (0.55f + 0.45f * Mathf.Sin(t * 0.21f));

            // 湿润「滴落」感
            float drip = 0f;
            for (int d = 0; d < dripCount; d++)
            {
                float dt = t - dripAt[d];
                if (dt < 0f || dt > 0.18f) continue;
                float env = Mathf.Exp(-dt * 18f) * Mathf.Sin(dt / 0.18f * Mathf.PI);
                drip += Mathf.Sin(2f * Mathf.PI * (900f + d * 40f) * t) * env * 0.04f;
            }

            samples[n] = SoftClip((pad + drone + wind + drip) * 0.9f);
        }
    }

    // ——— 3 萤火苏生：偏绿合成氛围 + 微脉冲 ———
    static void FillStage3Neon(float[] samples, int sr, float dur, int seed, System.Random rng)
    {
        // 稍亮、偏「电子雾」的和声
        float[] chord = { 146.83f, 174.61f, 220.00f, 293.66f, 329.63f };
        float pulseHz = 1.15f; // 微脉冲呼吸

        for (int n = 0; n < samples.Length; n++)
        {
            float t = n / (float)sr;
            float pulse = 0.72f + 0.28f * (0.5f + 0.5f * Mathf.Sin(2f * Mathf.PI * pulseHz * t));

            float pad = 0f;
            for (int c = 0; c < chord.Length; c++)
            {
                float hz = chord[c] * (1f + 0.002f * Mathf.Sin(t * (0.13f + c * 0.04f)));
                float amp = (0.14f / (1f + c * 0.32f)) * pulse;
                // 轻锯齿感：基波 + 少量谐波
                float s = Mathf.Sin(2f * Mathf.PI * hz * t);
                float s2 = Mathf.Sin(2f * Mathf.PI * hz * 2.01f * t) * 0.22f;
                pad += (s + s2) * amp;
            }

            float drone = Mathf.Sin(2f * Mathf.PI * 73.42f * t) * 0.11f
                        + Mathf.Sin(2f * Mathf.PI * 110f * t) * 0.07f;

            // 「绿」高音闪：窄带闪烁
            float neon = Mathf.Sin(2f * Mathf.PI * 740f * t)
                       * Mathf.Sin(t * 2.7f)
                       * 0.035f * pulse;

            float wind = SoftNoise(n, seed) * SoftNoise(n / 3, seed + 11);
            wind *= 0.04f;

            samples[n] = SoftClip((pad + drone + neon + wind) * 0.95f);
        }
    }

    // ——— 4 夜林盛放：更满更亮 + 萤火闪烁 ———
    static void FillStage4Bloom(float[] samples, int sr, float dur, int seed, System.Random rng)
    {
        float[] chord = { 146.83f, 185.00f, 220.00f, 293.66f, 349.23f, 440.00f };
        int fireCount = 14;
        float[] fireAt = new float[fireCount];
        float[] fireHz = new float[fireCount];
        for (int i = 0; i < fireCount; i++)
        {
            fireAt[i] = 0.8f + (float)rng.NextDouble() * (dur - 1.5f);
            fireHz[i] = 1200f + (float)rng.NextDouble() * 2400f;
        }

        for (int n = 0; n < samples.Length; n++)
        {
            float t = n / (float)sr;
            float swell = 0.75f + 0.25f * (0.5f + 0.5f * Mathf.Sin(t * 0.22f));

            float pad = 0f;
            for (int c = 0; c < chord.Length; c++)
            {
                float hz = chord[c] * (1f + 0.0018f * Mathf.Sin(t * (0.12f + c * 0.03f)));
                float amp = (0.15f / (1f + c * 0.28f)) * swell;
                float s = Mathf.Sin(2f * Mathf.PI * hz * t);
                float s2 = Mathf.Sin(2f * Mathf.PI * hz * 2.003f * t) * 0.26f;
                pad += (s + s2) * amp;
            }

            float drone = Mathf.Sin(2f * Mathf.PI * 55f * t) * 0.10f
                        + Mathf.Sin(2f * Mathf.PI * 73.42f * t) * 0.12f
                        + Mathf.Sin(2f * Mathf.PI * 146.83f * t) * 0.05f;

            // 萤火：短促高频闪
            float fire = 0f;
            for (int f = 0; f < fireCount; f++)
            {
                float dt = t - fireAt[f];
                // 周期闪几下
                float local = Mathf.Repeat(t * (1.6f + f * 0.07f) + f, 1f);
                if (local > 0.88f)
                {
                    float e = (local - 0.88f) / 0.12f;
                    fire += Mathf.Sin(2f * Mathf.PI * fireHz[f] * t) * e * (1f - e) * 0.055f;
                }
                if (dt >= 0f && dt < 0.12f)
                {
                    float env = Mathf.Exp(-dt * 22f);
                    fire += Mathf.Sin(2f * Mathf.PI * fireHz[f] * t) * env * 0.04f;
                }
            }

            float shimmer = Mathf.Sin(2f * Mathf.PI * 980f * t) * Mathf.Sin(t * 3.1f) * 0.04f * swell;
            float wind = SoftNoise(n, seed) * SoftNoise(n / 3, seed + 21) * 0.035f;

            samples[n] = SoftClip((pad + drone + fire + shimmer + wind) * 1.0f);
        }
    }

    static void ApplyLoopFades(float[] samples, int sampleRate)
    {
        int total = samples.Length;
        int fade = Mathf.RoundToInt(sampleRate * 1.0f);
        fade = Mathf.Clamp(fade, 1, total / 4);
        for (int i = 0; i < fade; i++)
        {
            float a = i / (float)fade;
            samples[i] *= a;
            samples[total - 1 - i] *= a;
        }
    }

    static float SoftClip(float x)
    {
        return Mathf.Clamp((float)System.Math.Tanh(x * 1.05f), -1f, 1f);
    }

    static float SoftNoise(int n, int salt)
    {
        uint x = (uint)(n * 374761393 + salt * 668265263);
        x = (x ^ (x >> 13)) * 1274126177u;
        x ^= x >> 16;
        return (x & 0xFFFF) / 65535f * 2f - 1f;
    }
}
