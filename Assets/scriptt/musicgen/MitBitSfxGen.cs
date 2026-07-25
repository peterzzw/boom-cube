// SPDX-License-Identifier: MIT
// Copyright (c) 2026 boom-cube contributors
using UnityEngine;

/// <summary>
/// 科技风 SFX：干净正弦 / 三角 / 轻 FM / 数字扫频。
/// 落地 / 变换 / 移动 / 撞墙 / 消除脉冲 / 和弦 / 增益爆音。
/// </summary>
public static class MitBitSfxGen
{
    public enum Kind
    {
        Land = 0,
        Transform = 1,
        Move = 2,
        Clear = 3,
        Wall = 4,
        ClearChord = 5,
        ClearGain = 6,
        Ui = 7
    }

    const int SampleRate = 44100;

    public static AudioClip GenerateClip(Kind kind, string name = null)
    {
        float[] pcm = GeneratePcm(kind);
        string clipName = name ?? ("MitTech_" + kind);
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
            case Kind.Wall: return BuildWall();
            case Kind.ClearChord: return BuildClearChord();
            case Kind.ClearGain: return BuildClearGain();
            case Kind.Ui: return BuildUi();
            default: return BuildClearPulse();
        }
    }

    public static int GetSampleRate() => SampleRate;

    static float Sine(float phase01) => Mathf.Sin(phase01 * Mathf.PI * 2f);

    static float Tri(float phase01)
    {
        float p = phase01 - Mathf.Floor(phase01);
        return p < 0.5f ? p * 4f - 1f : 3f - p * 4f;
    }

    static float Noise(int i, int seed)
    {
        int n = (i * 1103515245 + seed * 12345) & 0x7fffffff;
        return (n / (float)0x7fffffff) * 2f - 1f;
    }

    static float[] Alloc(float seconds)
    {
        int n = Mathf.Max(1, Mathf.RoundToInt(SampleRate * seconds));
        return new float[n];
    }

    static float EnvFade(int i, int len, bool fadeOut, float attackSec = 0.004f)
    {
        float attack = Mathf.Max(1, SampleRate * attackSec);
        float a = Mathf.Min(1f, i / attack);
        float r = fadeOut ? 1f - i / (float)Mathf.Max(1, len) : a * (1f - i / (float)Mathf.Max(1, len));
        return a * r;
    }

    static void WriteTone(float[] buf, int start, int len, float freq, float amp, bool fadeOut, bool triangle = false, float fmHz = 0f, float fmDepth = 0f)
    {
        for (int i = 0; i < len; i++)
        {
            int idx = start + i;
            if (idx < 0 || idx >= buf.Length) break;
            float t = i / (float)SampleRate;
            float env = EnvFade(i, len, fadeOut);
            float phase = freq * t;
            if (fmHz > 0.01f)
                phase += fmDepth * Sine(fmHz * t);
            float s = triangle ? Tri(phase) : Sine(phase);
            buf[idx] += s * amp * env;
        }
    }

    static void WriteSweepFast(float[] buf, int start, int len, float f0, float f1, float amp, bool triangle = false)
    {
        float phase = 0f;
        for (int i = 0; i < len; i++)
        {
            int idx = start + i;
            if (idx < 0 || idx >= buf.Length) break;
            float u = i / (float)Mathf.Max(1, len - 1);
            float env = EnvFade(i, len, true, 0.002f);
            float freq = Mathf.Lerp(f0, f1, u);
            phase += freq / SampleRate;
            float s = triangle ? Tri(phase) : Sine(phase);
            buf[idx] += s * amp * env;
        }
    }

    static void SoftClip(float[] buf, float drive = 1f)
    {
        for (int i = 0; i < buf.Length; i++)
        {
            float x = (float)System.Math.Tanh(buf[i] * drive);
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

    /// <summary>落地：单次低频科技撞击（避免双层听成两声）</summary>
    static float[] BuildLand()
    {
        float[] buf = Alloc(0.09f);
        WriteTone(buf, 0, (int)(SampleRate * 0.045f), 125f, 0.62f, true, false, 55f, 0.55f);
        WriteTone(buf, 0, (int)(SampleRate * 0.028f), 95f, 0.28f, true, false, 70f, 0.4f);
        SoftClip(buf, 1.2f);
        NormalizePeak(buf, 0.84f);
        return buf;
    }

    /// <summary>变换：干净上行数字琶音扫频</summary>
    static float[] BuildTransform()
    {
        float[] buf = Alloc(0.2f);
        float[] freqs = { 330f, 392f, 494f, 587f, 740f };
        int step = (int)(SampleRate * 0.03f);
        for (int i = 0; i < freqs.Length; i++)
        {
            WriteTone(buf, i * step, step + (int)(SampleRate * 0.015f), freqs[i], 0.32f, true, false, 6f, 0.15f);
            WriteTone(buf, i * step, step, freqs[i] * 2f, 0.12f, true, true);
        }
        SoftClip(buf, 1.15f);
        NormalizePeak(buf, 0.86f);
        return buf;
    }

    /// <summary>移动：短促 UI 滴答</summary>
    static float[] BuildMove()
    {
        float[] buf = Alloc(0.045f);
        WriteTone(buf, 0, buf.Length, 1480f, 0.38f, true, false, 80f, 0.2f);
        WriteTone(buf, 0, (int)(SampleRate * 0.02f), 2200f, 0.12f, true, true);
        SoftClip(buf, 1.1f);
        NormalizePeak(buf, 0.72f);
        return buf;
    }

    /// <summary>撞墙：闷击 thrud，避免尖锐扫频/高频刺耳</summary>
    static float[] BuildWall()
    {
        float[] buf = Alloc(0.11f);
        // 低频主体撞击
        WriteTone(buf, 0, (int)(SampleRate * 0.055f), 95f, 0.55f, true, false, 48f, 0.55f);
        // 很轻的中频木头感，不加三角波刺音
        WriteTone(buf, (int)(SampleRate * 0.008f), (int)(SampleRate * 0.04f), 180f, 0.22f, true, false, 40f, 0.35f);
        // 极轻噪声尾，短促衰减
        for (int i = 0; i < buf.Length; i++)
        {
            float t = i / (float)SampleRate;
            buf[i] += Noise(i, 91) * 0.045f * Mathf.Exp(-t * 38f);
        }
        SoftClip(buf, 1.1f);
        NormalizePeak(buf, 0.72f);
        return buf;
    }

    /// <summary>单层消除：科技单脉冲确认音</summary>
    static float[] BuildClearPulse()
    {
        float[] buf = Alloc(0.1f);
        WriteTone(buf, 0, (int)(SampleRate * 0.04f), 520f, 0.55f, true, false, 30f, 0.35f);
        WriteTone(buf, (int)(SampleRate * 0.018f), (int)(SampleRate * 0.05f), 780f, 0.28f, true, true);
        WriteSweepFast(buf, (int)(SampleRate * 0.03f), (int)(SampleRate * 0.05f), 1200f, 600f, 0.18f);
        SoftClip(buf, 1.2f);
        NormalizePeak(buf, 0.88f);
        return buf;
    }

    /// <summary>连击 3+：科技叠和弦（纯五/大三清晰）</summary>
    static float[] BuildClearChord()
    {
        float[] buf = Alloc(0.24f);
        float[] freqs = { 262f, 330f, 392f, 523f }; // C major-ish tech stack
        float[] amps = { 0.42f, 0.34f, 0.3f, 0.22f };
        int len = (int)(SampleRate * 0.18f);
        for (int i = 0; i < freqs.Length; i++)
        {
            int start = (int)(SampleRate * 0.01f * i);
            WriteTone(buf, start, len, freqs[i], amps[i], true, false, 4f + i, 0.12f);
            WriteTone(buf, start, (int)(SampleRate * 0.1f), freqs[i] * 2f, amps[i] * 0.2f, true, true);
        }
        SoftClip(buf, 1.2f);
        NormalizePeak(buf, 0.88f);
        return buf;
    }

    /// <summary>连击结尾：短促能量增益爆音</summary>
    static float[] BuildClearGain()
    {
        float[] buf = Alloc(0.13f);
        WriteSweepFast(buf, 0, (int)(SampleRate * 0.06f), 180f, 980f, 0.55f, false);
        WriteTone(buf, (int)(SampleRate * 0.02f), (int)(SampleRate * 0.07f), 440f, 0.45f, true, true, 55f, 0.6f);
        WriteTone(buf, (int)(SampleRate * 0.04f), (int)(SampleRate * 0.06f), 880f, 0.25f, true, false);
        for (int i = 0; i < buf.Length; i++)
        {
            float t = i / (float)SampleRate;
            float gain = t < 0.03f
                ? 1f + 1.6f * (t / 0.03f)
                : Mathf.Exp(-(t - 0.03f) * 26f) * 2.4f;
            buf[i] *= gain;
            buf[i] += Noise(i, 17) * 0.06f * Mathf.Exp(-t * 22f);
        }
        SoftClip(buf, 1.6f);
        NormalizePeak(buf, 0.92f);
        return buf;
    }

    /// <summary>UI 点击 / 按钮</summary>
    static float[] BuildUi()
    {
        float[] buf = Alloc(0.05f);
        WriteTone(buf, 0, buf.Length, 980f, 0.4f, true, false, 40f, 0.15f);
        WriteTone(buf, 0, (int)(SampleRate * 0.02f), 1460f, 0.15f, true, true);
        SoftClip(buf, 1.05f);
        NormalizePeak(buf, 0.7f);
        return buf;
    }
}
