// SPDX-License-Identifier: MIT
// Copyright (c) 2026 boom-cube contributors
using UnityEngine;

/// <summary>
/// 清晨林间迷雾氛围：4 档递进（疏雾 → 顶峰）。无鼓点，适合循环床底。
/// stage 1~4，音量/和声/风/闪光逐步加厚。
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

        // 四档递进：根音略升、泛音更亮
        float rootBoost = 1f + (stage - 1) * 0.035f;
        float padGain = 0.55f + (stage - 1) * 0.12f;
        float droneGain = 0.70f + (stage - 1) * 0.10f;
        float windGain = 0.045f + (stage - 1) * 0.012f;
        float shimmerGain = (stage - 1) * 0.028f;
        float breathHz = 0.09f + stage * 0.012f;

        float[] chordA = ScaleHz(new[] { 146.83f, 174.61f, 220.00f, 261.63f }, rootBoost);
        float[] chordB = ScaleHz(new[] { 164.81f, 196.00f, 246.94f, 293.66f }, rootBoost);
        float[] chordC = ScaleHz(new[] { 130.81f, 155.56f, 196.00f, 246.94f }, rootBoost);
        // 高档加入更亮的上方音
        if (stage >= 3)
        {
            chordA = Append(chordA, 329.63f * rootBoost);
            chordB = Append(chordB, 349.23f * rootBoost);
        }
        if (stage >= 4)
        {
            chordC = Append(chordC, 392.00f * rootBoost);
        }

        int birdCount = 4 + stage * 2;
        float[] birdAt = new float[birdCount];
        float[] birdHz = new float[birdCount];
        for (int i = 0; i < birdCount; i++)
        {
            birdAt[i] = 1.8f + (float)rng.NextDouble() * (durationSec - 4f);
            birdHz[i] = 1600f + (float)rng.NextDouble() * (1800f + stage * 400f);
        }

        for (int n = 0; n < total; n++)
        {
            float t = n / (float)sampleRate;
            float phase = t / durationSec;

            float[] chord = phase < 0.33f ? chordA : (phase < 0.66f ? chordB : chordC);
            float morph = phase < 0.33f
                ? phase / 0.33f
                : (phase < 0.66f ? (phase - 0.33f) / 0.33f : (phase - 0.66f) / 0.34f);

            float pad = 0f;
            for (int c = 0; c < chord.Length; c++)
            {
                float hz = chord[c] * (1f + 0.0015f * Mathf.Sin(t * (0.11f + c * 0.03f)));
                float amp = (0.22f / (1f + c * 0.35f)) * padGain;
                float s = Mathf.Sin(2f * Mathf.PI * hz * t);
                float s2 = Mathf.Sin(2f * Mathf.PI * hz * 2.002f * t) * (0.18f + stage * 0.02f);
                pad += (s + s2) * amp;
            }
            pad *= 0.55f + 0.45f * (0.5f + 0.5f * Mathf.Sin(t * (Mathf.PI * 2f * breathHz)));
            pad *= 0.75f + 0.25f * morph;

            float drone = Mathf.Sin(2f * Mathf.PI * 73.42f * rootBoost * t) * 0.16f * droneGain
                        + Mathf.Sin(2f * Mathf.PI * 110f * rootBoost * t) * 0.08f * droneGain;
            if (stage >= 2)
                drone += Mathf.Sin(2f * Mathf.PI * 55f * t) * 0.05f * droneGain;
            if (stage >= 4)
                drone += Mathf.Sin(2f * Mathf.PI * 146.83f * t) * 0.04f * droneGain;
            drone *= 0.7f + 0.3f * Mathf.Sin(t * 0.17f);

            float wind = SoftNoise(n, seed) * SoftNoise(n / 3, seed + 17);
            wind *= windGain * (0.55f + 0.45f * Mathf.Sin(t * 0.23f + 1.7f));

            float bird = 0f;
            float birdAmp = 0.05f + stage * 0.012f;
            for (int b = 0; b < birdCount; b++)
            {
                float dt = t - birdAt[b];
                if (dt < 0f || dt > 0.28f) continue;
                float env = Mathf.Exp(-dt * 14f) * Mathf.Sin(dt / 0.28f * Mathf.PI);
                float slide = birdHz[b] * (1f + 0.08f * dt);
                bird += Mathf.Sin(2f * Mathf.PI * slide * t) * env * birdAmp;
            }

            // 高档微闪（顶峰气氛）
            float shimmer = 0f;
            if (shimmerGain > 0.001f)
            {
                shimmer = Mathf.Sin(2f * Mathf.PI * (880f + stage * 40f) * t)
                        * Mathf.Sin(t * 0.41f)
                        * shimmerGain
                        * (0.4f + 0.6f * morph);
            }

            float mix = pad + drone + wind + bird + shimmer;
            mix = (float)System.Math.Tanh(mix * (1.0f + stage * 0.03f));
            samples[n] = Mathf.Clamp(mix * 0.9f, -1f, 1f);
        }

        int fade = Mathf.RoundToInt(sampleRate * 1.2f);
        fade = Mathf.Clamp(fade, 1, total / 4);
        for (int i = 0; i < fade; i++)
        {
            float a = i / (float)fade;
            samples[i] *= a;
            samples[total - 1 - i] *= a;
        }

        var clip = AudioClip.Create($"MistyForest_S{stage}", total, 1, sampleRate, false);
        clip.SetData(samples, 0);
        return clip;
    }

    /// <summary>兼容旧调用：默认第 1 档。</summary>
    public static AudioClip Generate(float durationSec = 28f, int sampleRate = 44100, int seed = 20260724)
    {
        return Generate(1, durationSec, sampleRate);
    }

    static float[] ScaleHz(float[] src, float mul)
    {
        var dst = new float[src.Length];
        for (int i = 0; i < src.Length; i++)
            dst[i] = src[i] * mul;
        return dst;
    }

    static float[] Append(float[] src, float hz)
    {
        var dst = new float[src.Length + 1];
        System.Array.Copy(src, dst, src.Length);
        dst[src.Length] = hz;
        return dst;
    }

    static float SoftNoise(int n, int salt)
    {
        uint x = (uint)(n * 374761393 + salt * 668265263);
        x = (x ^ (x >> 13)) * 1274126177u;
        x ^= x >> 16;
        return (x & 0xFFFF) / 65535f * 2f - 1f;
    }
}
