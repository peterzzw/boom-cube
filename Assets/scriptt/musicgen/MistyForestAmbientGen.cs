// SPDX-License-Identifier: MIT
// Copyright (c) 2026 boom-cube contributors
using UnityEngine;

/// <summary>
/// 程序生成气氛配乐。
/// 默认床：8-bit ambient chiptune · 黑白清晨雾林 · 70BPM 小调 · 无鼓 · 大混响。
/// </summary>
public static class MistyForestAmbientGen
{
    // A 自然小调：A B C D E F G
    static readonly int[] MinorScale = { 0, 2, 3, 5, 7, 8, 10 };

    static readonly string[] ClipNames =
    {
        "",
        "Chiptune_DawnFog",
        "Chiptune_MistStir",
        "Chiptune_ColdPulse",
        "Chiptune_FogPeak"
    };

    /// <summary>
    /// 提示词对齐：8-bit ambient chiptune, monochrome foggy forest at dawn,
    /// soft long synth pad, huge reverb, slow sparse notes, no drums, 70 BPM, minor key.
    /// </summary>
    public static AudioClip GenerateDawnFogBed(float durationSec = 32f, int sampleRate = 44100)
    {
        return BuildChiptuneFog(1, durationSec, sampleRate);
    }

    public static AudioClip Generate(int stage, float durationSec = 28f, int sampleRate = 44100)
    {
        stage = Mathf.Clamp(stage, 1, 4);
        return BuildChiptuneFog(stage, durationSec, sampleRate);
    }

    public static AudioClip GenerateTransition(int stage, float durationSec = 3.2f, int sampleRate = 44100)
    {
        stage = Mathf.Clamp(stage, 1, 3);
        var clip = BuildChiptuneFog(stage, durationSec, sampleRate);
        clip.name = "Chiptune_Trans_S" + stage;
        return clip;
    }

    /// <summary>
    /// 绵延重鼓：低沉一击 + 长残响尾巴（视频 4~8s 区时不时点一下）。
    /// </summary>
    public static AudioClip GenerateLingeringBoom(float durationSec = 3.6f, int sampleRate = 44100)
    {
        sampleRate = Mathf.Clamp(sampleRate, 22050, 48000);
        durationSec = Mathf.Clamp(durationSec, 1.5f, 6f);
        int total = Mathf.RoundToInt(sampleRate * durationSec);
        var mono = new float[total];

        int d1 = Mathf.Max(1, Mathf.RoundToInt(sampleRate * 0.55f));
        int d2 = Mathf.Max(1, Mathf.RoundToInt(sampleRate * 1.35f));
        int d3 = Mathf.Max(1, Mathf.RoundToInt(sampleRate * 2.4f));
        var rev1 = new float[d1];
        var rev2 = new float[d2];
        var rev3 = new float[d3];
        int w1 = 0, w2 = 0, w3 = 0;

        for (int n = 0; n < total; n++)
        {
            float t = n / (float)sampleRate;

            // 主体：频率下扫的重击（约 90→35Hz），绵长衰减
            float env = Mathf.Exp(-t * 2.1f);
            float bodyEnv = Mathf.Exp(-t * 1.15f);
            float hz = 88f + 55f * Mathf.Exp(-t * 14f);
            float body = Mathf.Sin(2f * Mathf.PI * hz * t) * bodyEnv;
            // 低频三角厚度
            body += SoftTri(42f, t) * bodyEnv * 0.45f;
            // 起音点击（极短）
            float click = SoftNoise(n, 90210) * Mathf.Exp(-t * 55f) * 0.35f;
            // 次低频嗡鸣拖尾
            float rumble = SoftTri(28f + SoftNoise(n / 80, 3) * 2f, t) * Mathf.Exp(-t * 0.55f) * 0.55f;

            float dry = (body * 0.85f + click + rumble) * 0.95f * (0.35f + 0.65f * env);

            float r1 = rev1[w1];
            float r2 = rev2[w2];
            float r3 = rev3[w3];
            float wet = dry + r1 * 0.55f + r2 * 0.42f + r3 * 0.32f;
            rev1[w1] = (dry * 0.55f + r1 * 0.48f) * 0.78f;
            rev2[w2] = (dry * 0.35f + r2 * 0.58f + r1 * 0.12f) * 0.82f;
            rev3[w3] = (dry * 0.22f + r3 * 0.62f) * 0.85f;
            w1 = (w1 + 1) % d1;
            w2 = (w2 + 1) % d2;
            w3 = (w3 + 1) % d3;

            mono[n] = Mathf.Clamp(wet * 0.85f, -1f, 1f);
        }

        SoftLimit(mono);
        // 尾部自然淡出，不要硬切
        int fade = Mathf.RoundToInt(sampleRate * 0.9f);
        for (int i = 0; i < fade && i < mono.Length; i++)
        {
            float a = 1f - i / (float)fade;
            mono[mono.Length - 1 - i] *= a * a;
        }

        var clip = AudioClip.Create("Chiptune_LingeringBoom", total, 1, sampleRate, false);
        clip.SetData(mono, 0);
        return clip;
    }

    public static AudioClip Generate(float durationSec = 28f, int sampleRate = 44100, int seed = 20260724)
    {
        return GenerateDawnFogBed(durationSec, sampleRate);
    }

    static AudioClip BuildChiptuneFog(int stage, float durationSec, int sampleRate)
    {
        sampleRate = Mathf.Clamp(sampleRate, 22050, 48000);
        durationSec = Mathf.Clamp(durationSec, 2f, 48f);

        int total = Mathf.RoundToInt(sampleRate * durationSec);
        var mono = new float[total];

        int seed = 20260724 + stage * 131 + 41;
        var rng = new System.Random(seed);

        // —— 提示词核心参数 ——
        const float bpm = 70f;
        float beatSec = 60f / bpm;
        float rootHz = 110f; // A2，偏冷

        // 密度随档位略增，但仍保持安静氛围；全程无鼓
        float padGain = stage == 1 ? 0.28f : stage == 2 ? 0.30f : stage == 3 ? 0.28f : 0.26f;
        float sparseGain = stage == 1 ? 0.09f : stage == 2 ? 0.12f : stage == 3 ? 0.15f : 0.18f;
        float subGain = stage == 1 ? 0.055f : 0.07f;
        float airGain = stage == 1 ? 0.055f : stage == 2 ? 0.06f : 0.07f;
        float reverbMix = stage == 1 ? 0.72f : stage == 2 ? 0.66f : 0.60f;
        float highPadGain = stage == 1 ? 0.14f : 0.12f; // 高八度薄垫，更空灵

        // 稀疏旋律：更疏（每 10～14 拍），拉长残响感
        int sparseBeats = stage == 1 ? 12 : stage == 2 ? 10 : 8;
        float noteSec = beatSec * sparseBeats;
        int[] sparseDeg =
        {
            MinorScale[0], MinorScale[2], MinorScale[4], MinorScale[2],
            MinorScale[5], MinorScale[4], MinorScale[3], MinorScale[0],
            MinorScale[4], MinorScale[7 % MinorScale.Length], MinorScale[5], MinorScale[2]
        };
        // 微调随机，避免机械重复
        for (int i = 0; i < sparseDeg.Length; i++)
        {
            if (rng.Next(0, 5) == 0)
                sparseDeg[i] = MinorScale[rng.Next(0, MinorScale.Length)];
        }

        // 巨大混响：更长抽头（约 1.6s / 3.2s / 0.7s）
        int d1 = Mathf.Max(1, Mathf.RoundToInt(sampleRate * 1.65f));
        int d2 = Mathf.Max(1, Mathf.RoundToInt(sampleRate * 3.15f));
        int d3 = Mathf.Max(1, Mathf.RoundToInt(sampleRate * 0.72f));
        var rev1 = new float[d1];
        var rev2 = new float[d2];
        var rev3 = new float[d3];
        int w1 = 0, w2 = 0, w3 = 0;

        double padPh1 = 0, padPh2 = 0, padPh3 = 0, padPh4 = 0, padPhHi = 0;
        double subPh = 0;
        double leadPh = 0;

        // 和弦节奏：每 16 拍换一次，更慢漂浮
        float chordSec = beatSec * 16f;

        for (int n = 0; n < total; n++)
        {
            float t = n / (float)sampleRate;
            int chordIdx = Mathf.FloorToInt(t / chordSec);
            int chordRoot = MinorScale[chordIdx % 4 == 0 ? 0 : chordIdx % 4 == 1 ? 2 : chordIdx % 4 == 2 ? 3 : 4];

            // —— 长垫：失谐三角为主，方波更淡；再加一层高八度薄雾 ——
            float lfo = 0.5f + 0.5f * Mathf.Sin(t * 0.055f);
            float lfo2 = 0.5f + 0.5f * Mathf.Sin(t * 0.031f + 1.3f);
            float lfo3 = 0.5f + 0.5f * Mathf.Sin(t * 0.019f + 2.1f);

            float hz1 = MidiToHz(HzToMidi(rootHz) + 12 + chordRoot);
            float hz2 = MidiToHz(HzToMidi(rootHz) + 12 + chordRoot + 3);
            float hz3 = MidiToHz(HzToMidi(rootHz) + 12 + chordRoot + 7);
            float hz4 = MidiToHz(HzToMidi(rootHz) + 24 + chordRoot);
            float hzHi = MidiToHz(HzToMidi(rootHz) + 36 + chordRoot + 7); // 高五度薄垫

            padPh1 += TwoPi(hz1 * 0.9985f) / sampleRate;
            padPh2 += TwoPi(hz2 * 1.0022f) / sampleRate;
            padPh3 += TwoPi(hz3 * 0.9978f) / sampleRate;
            padPh4 += TwoPi(hz4 * 1.0018f) / sampleRate;
            padPhHi += TwoPi(hzHi * 1.0035f) / sampleRate;

            float pad =
                SoftTriPhase(padPh1) * 0.40f +
                SoftTriPhase(padPh2) * 0.30f * lfo +
                SoftTriPhase(padPh3) * 0.22f * lfo2 +
                SoftSquarePhase(padPh4, 0.22f) * 0.06f +
                SoftTriPhase(padPhHi) * highPadGain * lfo3;
            pad *= padGain * (0.68f + 0.32f * lfo);

            // —— 低频床：更轻 ——
            float subHz = MidiToHz(HzToMidi(rootHz) + chordRoot);
            subPh += TwoPi(subHz) / sampleRate;
            float sub = SoftTriPhase(subPh) * subGain * (0.8f + 0.2f * lfo2);

            // —— 稀疏长音：更慢起落，三角为主 ——
            float sparse = 0f;
            if (sparseGain > 0.001f)
            {
                int ni = Mathf.FloorToInt(t / noteSec) % sparseDeg.Length;
                float noteT = (t % noteSec) / noteSec;
                float env = noteT < 0.28f
                    ? noteT / 0.28f
                    : (noteT > 0.55f ? Mathf.Clamp01((1f - noteT) / 0.45f) : 1f);
                env *= env;

                float leadHz = MidiToHz(HzToMidi(rootHz) + 24 + sparseDeg[ni]);
                leadPh += TwoPi(leadHz) / sampleRate;
                float tone = SoftTriPhase(leadPh) * 0.75f + SoftSquarePhase(leadPh, 0.28f) * 0.25f;
                sparse = tone * env * sparseGain;
            }

            // —— 空气感：更明显的静态雾 ——
            float air = SoftNoise(n / 2, seed + 5) * SoftNoise(n / 17, seed + 11);
            air *= airGain * (0.45f + 0.55f * Mathf.Sin(t * 0.13f + 0.4f));
            // 极轻铃丝
            float silk = SoftNoise(n / 40, seed + 21) * SoftTri(MidiToHz(HzToMidi(rootHz) + 48), t);
            silk *= airGain * 0.35f * lfo3;

            float dry = pad + sub + sparse + air + silk;

            // —— 巨大混响（更高反馈、更长尾巴）——
            float r1 = rev1[w1];
            float r2 = rev2[w2];
            float r3 = rev3[w3];
            float wet = dry + (r1 * 0.48f + r2 * 0.38f + r3 * 0.22f) * reverbMix;
            float fb = dry * 0.38f + r1 * 0.48f + r2 * 0.28f;
            rev1[w1] = fb * 0.82f;
            rev2[w2] = (dry * 0.28f + r2 * 0.55f + r1 * 0.18f) * 0.78f;
            rev3[w3] = (dry * 0.18f + r3 * 0.50f) * 0.65f;
            w1 = (w1 + 1) % d1;
            w2 = (w2 + 1) % d2;
            w3 = (w3 + 1) % d3;

            // 档位 3/4 极轻点缀（仍无鼓）
            if (stage >= 3)
            {
                float stepSec = beatSec * 4f;
                float stepT = (t % stepSec) / stepSec;
                int step = Mathf.FloorToInt(t / stepSec);
                if (step % 2 == 0)
                {
                    float e = stepT < 0.15f ? stepT / 0.15f : Mathf.Exp(-(stepT - 0.15f) * 2.2f);
                    float ah = MidiToHz(HzToMidi(rootHz) + 36 + MinorScale[step % MinorScale.Length]);
                    wet += SoftTri(ah, t) * e * sparseGain * 0.22f;
                }
            }

            mono[n] = Mathf.Clamp(wet * 0.70f, -1f, 1f);
        }

        SoftLimit(mono);
        FadeEdges(mono, sampleRate, 2.8f);

        var clip = AudioClip.Create(ClipNames[stage], total, 1, sampleRate, false);
        clip.SetData(mono, 0);
        return clip;
    }

    /// <summary>
    /// 夜晚虫鸣氛围：安静夜气 + 时不时几声蟋蟀/虫叫（适合得分 15~30s 区循环）。
    /// </summary>
    public static AudioClip GenerateNightInsectBed(float durationSec = 32f, int sampleRate = 44100)
    {
        sampleRate = Mathf.Clamp(sampleRate, 22050, 48000);
        durationSec = Mathf.Clamp(durationSec, 8f, 48f);
        int total = Mathf.RoundToInt(sampleRate * durationSec);
        var mono = new float[total];
        var rng = new System.Random(20260803);

        // 预先排好稀疏虫鸣时间点（约每 1.8~4.5 秒一声，留出静默）
        var events = new System.Collections.Generic.List<(float t, int kind, float hz, float gain)>();
        float cursor = 0.8f + (float)rng.NextDouble() * 1.2f;
        while (cursor < durationSec - 1.2f)
        {
            int kind = rng.Next(0, 100) < 72 ? 0 : rng.Next(0, 100) < 55 ? 1 : 2;
            float hz = kind == 0
                ? 4200f + (float)rng.NextDouble() * 900f
                : kind == 1
                    ? 3100f + (float)rng.NextDouble() * 700f
                    : 1800f + (float)rng.NextDouble() * 500f;
            float gain = kind == 2 ? 0.11f : 0.16f + (float)rng.NextDouble() * 0.06f;
            events.Add((cursor, kind, hz, gain));
            cursor += 1.8f + (float)rng.NextDouble() * 2.7f;
        }

        int eventIdx = 0;
        float nextEventT = events.Count > 0 ? events[0].t : 9999f;
        int activeKind = -1;
        float activeStart = 0f;
        float activeHz = 4500f;
        float activeGain = 0.15f;
        float activeLen = 0.35f;

        for (int n = 0; n < total; n++)
        {
            float t = n / (float)sampleRate;

            // 夜气：极轻粉噪 + 低频呼吸
            float air = SoftNoise(n, 77) * 0.018f;
            air += SoftNoise(n / 3, 91) * 0.012f;
            float breath = Mathf.Sin(t * 0.11f) * 0.5f + 0.5f;
            float bed = SoftTri(62f + SoftNoise(n / 200, 5) * 1.5f, t) * 0.012f * breath;
            bed += SoftTri(94f, t) * 0.006f * (1f - breath * 0.4f);

            // 启动下一声虫鸣
            if (eventIdx < events.Count && t >= nextEventT && activeKind < 0)
            {
                var e = events[eventIdx++];
                activeKind = e.kind;
                activeStart = e.t;
                activeHz = e.hz;
                activeGain = e.gain;
                activeLen = activeKind == 0 ? 0.42f : activeKind == 1 ? 0.28f : 0.55f;
                nextEventT = eventIdx < events.Count ? events[eventIdx].t : 9999f;
            }

            float insect = 0f;
            if (activeKind >= 0)
            {
                float local = t - activeStart;
                if (local < 0f || local > activeLen)
                {
                    activeKind = -1;
                }
                else if (activeKind == 0)
                {
                    // 蟋蟀：短脉冲串
                    float pulsePeriod = 0.030f;
                    int pulse = Mathf.FloorToInt(local / pulsePeriod);
                    float inPulse = local - pulse * pulsePeriod;
                    if (pulse < 4 && inPulse < 0.013f)
                    {
                        float env = Mathf.Sin(Mathf.PI * (inPulse / 0.013f));
                        float buzz = Mathf.Sin(2f * Mathf.PI * activeHz * t);
                        buzz += SoftTri(activeHz * 0.5f, t) * 0.25f;
                        insect = buzz * env * activeGain;
                    }
                }
                else if (activeKind == 1)
                {
                    // 单声短促虫叫
                    float env = local < 0.04f
                        ? local / 0.04f
                        : Mathf.Exp(-(local - 0.04f) * 9f);
                    insect = Mathf.Sin(2f * Mathf.PI * activeHz * t) * env * activeGain * 0.9f;
                    insect += SoftNoise(n, 120 + (int)(activeHz)) * env * activeGain * 0.15f;
                }
                else
                {
                    // 远处低鸣几声（更疏、更闷）
                    float pulsePeriod = 0.085f;
                    int pulse = Mathf.FloorToInt(local / pulsePeriod);
                    float inPulse = local - pulse * pulsePeriod;
                    if (pulse < 3 && inPulse < 0.05f)
                    {
                        float env = Mathf.Sin(Mathf.PI * (inPulse / 0.05f));
                        insect = SoftTri(activeHz, t) * env * activeGain * 0.85f;
                    }
                }
            }

            // 轻微空间感：短延迟尾巴
            float wet = air + bed + insect;
            if (n > sampleRate / 12)
                wet += mono[n - sampleRate / 12] * 0.18f;
            if (n > sampleRate / 5)
                wet += mono[n - sampleRate / 5] * 0.10f;

            mono[n] = Mathf.Clamp(wet, -1f, 1f);
        }

        SoftLimit(mono);
        FadeEdges(mono, sampleRate, 1.6f);

        var clip = AudioClip.Create("Night_InsectBed", total, 1, sampleRate, false);
        clip.SetData(mono, 0);
        return clip;
    }

    static double TwoPi(float hz) => 2.0 * System.Math.PI * hz;

    static float SoftTriPhase(double phase)
    {
        float p = (float)(phase / (2.0 * System.Math.PI) % 1.0);
        if (p < 0f) p += 1f;
        return 1f - 4f * Mathf.Abs(p - 0.5f);
    }

    static float SoftSquarePhase(double phase, float pulseWidth)
    {
        float p = (float)(phase / (2.0 * System.Math.PI) % 1.0);
        if (p < 0f) p += 1f;
        // 软边方波，少刺耳
        float edge = 0.02f;
        if (p < pulseWidth - edge) return 1f;
        if (p < pulseWidth + edge) return 1f - (p - (pulseWidth - edge)) / (edge * 2f) * 2f;
        return -1f;
    }

    static float SoftTri(float hz, float t)
    {
        float p = (t * hz) % 1f;
        return 1f - 4f * Mathf.Abs(p - 0.5f);
    }

    static void SoftLimit(float[] s)
    {
        for (int i = 0; i < s.Length; i++)
        {
            float x = s[i];
            s[i] = x / (1f + Mathf.Abs(x) * 0.9f);
        }
    }

    static void FadeEdges(float[] samples, int sr, float fadeSec)
    {
        int fade = Mathf.Clamp(Mathf.RoundToInt(sr * fadeSec), 1, samples.Length / 4);
        for (int i = 0; i < fade; i++)
        {
            float a = 0.5f - 0.5f * Mathf.Cos(Mathf.PI * (i / (float)fade));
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

    static float MidiToHz(float midi) => 440f * Mathf.Pow(2f, (midi - 69f) / 12f);

    static float HzToMidi(float hz) => 69f + 12f * Mathf.Log(Mathf.Max(1e-6f, hz) / 440f, 2f);
}
