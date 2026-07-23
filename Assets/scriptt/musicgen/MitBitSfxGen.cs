// SPDX-License-Identifier: MIT
// Copyright (c) 2026 boom-cube contributors
using UnityEngine;

/// <summary>
/// MIT 赛博朋克风 SFX：窄脉冲 / 锯齿霓虹感。
/// 落地 / 变换 / 移动 / 消除（消除加强失真）。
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
        string clipName = name ?? ("MitCyber_" + kind);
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

    static float Pulse(float phase01, float duty = 0.125f)
    {
        float p = phase01 - Mathf.Floor(phase01);
        return p < duty ? 1f : -1f;
    }

    static float Saw(float phase01)
    {
        float p = phase01 - Mathf.Floor(phase01);
        return p * 2f - 1f;
    }

    static float[] Alloc(float seconds)
    {
        int n = Mathf.Max(1, Mathf.RoundToInt(SampleRate * seconds));
        return new float[n];
    }

    static void WritePulse(float[] buf, int start, int len, float freq, float amp, float duty, bool fadeOut)
    {
        for (int i = 0; i < len; i++)
        {
            int idx = start + i;
            if (idx < 0 || idx >= buf.Length) break;
            float t = i / (float)SampleRate;
            float env = fadeOut
                ? 1f - i / (float)Mathf.Max(1, len)
                : Mathf.Min(1f, i / (SampleRate * 0.004f)) * (1f - i / (float)Mathf.Max(1, len));
            buf[idx] += Pulse(freq * t, duty) * amp * env;
        }
    }

    static void WriteSaw(float[] buf, int start, int len, float freq, float amp, bool fadeOut)
    {
        for (int i = 0; i < len; i++)
        {
            int idx = start + i;
            if (idx < 0 || idx >= buf.Length) break;
            float t = i / (float)SampleRate;
            float env = fadeOut
                ? 1f - i / (float)Mathf.Max(1, len)
                : Mathf.Min(1f, i / (SampleRate * 0.004f)) * (1f - i / (float)Mathf.Max(1, len));
            buf[idx] += Saw(freq * t) * amp * env;
        }
    }

    static void SoftClip(float[] buf, float drive = 1f)
    {
        for (int i = 0; i < buf.Length; i++)
        {
            float x = Mathf.Tanh(buf[i] * drive);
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

    /// <summary>落地：低频锯齿撞击 + 窄脉冲尾</summary>
    static float[] BuildLand()
    {
        float[] buf = Alloc(0.14f);
        WriteSaw(buf, 0, (int)(SampleRate * 0.06f), 95f, 0.65f, true);
        WritePulse(buf, (int)(SampleRate * 0.03f), (int)(SampleRate * 0.09f), 180f, 0.45f, 0.125f, true);
        SoftClip(buf, 1.6f);
        NormalizePeak(buf, 0.88f);
        return buf;
    }

    /// <summary>变换：霓虹上行锯齿琶音</summary>
    static float[] BuildTransform()
    {
        float[] buf = Alloc(0.2f);
        float[] freqs = { 277f, 349f, 415f, 554f, 698f }; // dark neon climb
        int step = (int)(SampleRate * 0.032f);
        for (int i = 0; i < freqs.Length; i++)
        {
            WriteSaw(buf, i * step, step + (int)(SampleRate * 0.012f), freqs[i], 0.38f, true);
            WritePulse(buf, i * step, step, freqs[i] * 2f, 0.18f, 0.125f, true);
        }
        SoftClip(buf, 1.35f);
        NormalizePeak(buf, 0.88f);
        return buf;
    }

    /// <summary>移动：短促高窄脉冲</summary>
    static float[] BuildMove()
    {
        float[] buf = Alloc(0.05f);
        WritePulse(buf, 0, buf.Length, 1244f, 0.42f, 0.08f, true);
        SoftClip(buf, 1.2f);
        NormalizePeak(buf, 0.78f);
        return buf;
    }

    /// <summary>消除：多层霓虹炸裂 + 强失真</summary>
    static float[] BuildClearDistorted()
    {
        float[] buf = Alloc(0.32f);
        WriteSaw(buf, 0, (int)(SampleRate * 0.09f), 70f, 0.85f, true);
        WritePulse(buf, (int)(SampleRate * 0.015f), (int)(SampleRate * 0.12f), 140f, 0.55f, 0.125f, true);
        WriteSaw(buf, (int)(SampleRate * 0.04f), (int)(SampleRate * 0.14f), 620f, 0.4f, true);
        WritePulse(buf, (int)(SampleRate * 0.08f), (int)(SampleRate * 0.12f), 980f, 0.3f, 0.08f, true);
        for (int i = 0; i < buf.Length; i++)
        {
            float t = i / (float)SampleRate;
            float noise = Pulse(t * (1600f + i * 0.2f), 0.5f);
            buf[i] += noise * 0.22f * Mathf.Exp(-t * 8f);
        }
        SoftClip(buf, 2.8f);
        for (int i = 0; i < buf.Length; i++)
        {
            float x = buf[i];
            buf[i] = Mathf.Clamp(Mathf.Tanh(x * 2.2f) * 1.15f, -1f, 1f);
        }
        NormalizePeak(buf, 0.95f);
        return buf;
    }
}
