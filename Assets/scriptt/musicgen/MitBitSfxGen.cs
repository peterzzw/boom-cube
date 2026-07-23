// SPDX-License-Identifier: MIT
// Copyright (c) 2026 boom-cube contributors
using UnityEngine;

/// <summary>
/// MIT 复古 8-bit SFX：脉冲波（方波）音色。
/// 落地 / 变换 / 移动 / 消除（消除带轻微失真）。
/// 不使用 Meta MusicGen 权重。
/// </summary>
public static class MitBitSfxGen
{
    public enum Kind
    {
        Land = 0,
        Transform = 1,
        Move = 2,
        Clear = 3
    }

    const int SampleRate = 44100;

    public static AudioClip GenerateClip(Kind kind, string name = null)
    {
        float[] pcm = GeneratePcm(kind);
        string clipName = name ?? ("Mit8bit_" + kind);
        var clip = AudioClip.Create(clipName, pcm.Length, 1, SampleRate, false);
        clip.SetData(pcm, 0);
        return clip;
    }

    public static float[] GeneratePcm(Kind kind)
    {
        switch (kind)
        {
            case Kind.Land: return BuildLand();
            case Kind.Transform: return BuildTransform();
            case Kind.Move: return BuildMove();
            default: return BuildClearDistorted();
        }
    }

    public static int GetSampleRate() => SampleRate;

    // —— 方波脉冲（经典游戏机音色）——
    static float Pulse(float phase01, float duty = 0.5f)
    {
        float p = phase01 - Mathf.Floor(phase01);
        return p < duty ? 1f : -1f;
    }

    static float[] Alloc(float seconds)
    {
        int n = Mathf.Max(1, Mathf.RoundToInt(SampleRate * seconds));
        return new float[n];
    }

    static void WriteTone(float[] buf, int start, int len, float freq, float amp, float duty, bool fadeOut)
    {
        for (int i = 0; i < len; i++)
        {
            int idx = start + i;
            if (idx < 0 || idx >= buf.Length) break;
            float t = i / (float)SampleRate;
            float phase = freq * t;
            float env = 1f;
            if (fadeOut)
                env = 1f - i / (float)Mathf.Max(1, len);
            else
            {
                float a = Mathf.Min(1f, i / (SampleRate * 0.005f));
                float r = 1f - i / (float)Mathf.Max(1, len);
                env = a * r;
            }
            buf[idx] += Pulse(phase, duty) * amp * env;
        }
    }

    static void SoftClip(float[] buf, float drive = 1f)
    {
        for (int i = 0; i < buf.Length; i++)
        {
            float x = buf[i] * drive;
            // 轻微折波失真 + 硬限幅
            if (x > 0.7f) x = 0.7f + (x - 0.7f) * 0.25f;
            if (x < -0.7f) x = -0.7f + (x + 0.7f) * 0.25f;
            buf[i] = Mathf.Clamp(x, -1f, 1f);
        }
    }

    static void NormalizePeak(float[] buf, float peak = 0.9f)
    {
        float m = 0.0001f;
        for (int i = 0; i < buf.Length; i++)
            m = Mathf.Max(m, Mathf.Abs(buf[i]));
        float g = peak / m;
        for (int i = 0; i < buf.Length; i++)
            buf[i] *= g;
    }

    /// <summary>落地：短促低音脉冲下落感</summary>
    static float[] BuildLand()
    {
        float[] buf = Alloc(0.12f);
        // 两段降频方波
        WriteTone(buf, 0, (int)(SampleRate * 0.05f), 220f, 0.55f, 0.5f, true);
        WriteTone(buf, (int)(SampleRate * 0.04f), (int)(SampleRate * 0.07f), 110f, 0.7f, 0.25f, true);
        SoftClip(buf, 1.1f);
        NormalizePeak(buf, 0.85f);
        return buf;
    }

    /// <summary>变换：快速上行琶音脉冲</summary>
    static float[] BuildTransform()
    {
        float[] buf = Alloc(0.18f);
        float[] freqs = { 330f, 392f, 523f, 659f };
        int step = (int)(SampleRate * 0.035f);
        for (int i = 0; i < freqs.Length; i++)
            WriteTone(buf, i * step, step + (int)(SampleRate * 0.01f), freqs[i], 0.45f, 0.5f, true);
        SoftClip(buf, 1.05f);
        NormalizePeak(buf, 0.85f);
        return buf;
    }

    /// <summary>移动：极短嘀一声</summary>
    static float[] BuildMove()
    {
        float[] buf = Alloc(0.06f);
        WriteTone(buf, 0, buf.Length, 880f, 0.4f, 0.125f, true);
        SoftClip(buf, 1f);
        NormalizePeak(buf, 0.75f);
        return buf;
    }

    /// <summary>消除：多层脉冲爆炸 + 失真</summary>
    static float[] BuildClearDistorted()
    {
        float[] buf = Alloc(0.28f);
        // 主冲击
        WriteTone(buf, 0, (int)(SampleRate * 0.08f), 180f, 0.8f, 0.5f, true);
        WriteTone(buf, (int)(SampleRate * 0.02f), (int)(SampleRate * 0.1f), 90f, 0.7f, 0.25f, true);
        // 高音碎裂脉冲
        WriteTone(buf, (int)(SampleRate * 0.05f), (int)(SampleRate * 0.12f), 740f, 0.35f, 0.125f, true);
        WriteTone(buf, (int)(SampleRate * 0.09f), (int)(SampleRate * 0.1f), 980f, 0.25f, 0.5f, true);
        // 噪声型碎屑（用高频方波抖动近似）
        for (int i = 0; i < buf.Length; i++)
        {
            float t = i / (float)SampleRate;
            float noisePulse = Pulse(t * (1200f + i * 0.15f), 0.5f);
            float env = Mathf.Exp(-t * 9f);
            buf[i] += noisePulse * 0.18f * env;
        }
        // 强失真
        SoftClip(buf, 2.2f);
        // 二次折叠增强“炸裂”
        for (int i = 0; i < buf.Length; i++)
        {
            float x = buf[i];
            buf[i] = Mathf.Clamp(x * 1.4f - Mathf.Sign(x) * x * x * 0.35f, -1f, 1f);
        }
        NormalizePeak(buf, 0.95f);
        return buf;
    }
}
