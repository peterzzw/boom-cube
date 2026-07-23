// SPDX-License-Identifier: MIT
// Copyright (c) 2026 boom-cube contributors
using System;
using UnityEngine;

/// <summary>
/// MIT 程序化配乐生成器（不依赖 Meta MusicGen 权重 / Sentis）。
/// 生成适合方块消消乐的电子 loop，输出 PCM / AudioClip。
/// </summary>
public static class MitProceduralMusicGen
{
    public enum Preset
    {
        BoomCubeEnergy = 0,
        ChillPuzzle = 1,
        DarkArcade = 2
    }

    public struct Settings
    {
        public Preset preset;
        public float durationSec;
        public int sampleRate;
        public int seed;
        /// <summary>可选关键词，覆盖预设部分参数。</summary>
        public string prompt;

        public static Settings Default(Preset preset)
        {
            return new Settings
            {
                preset = preset,
                durationSec = 16f,
                sampleRate = 44100,
                seed = 20260724,
                prompt = null
            };
        }
    }

    struct PresetParams
    {
        public float bpm;
        public float rootHz;
        public float bassGain;
        public float leadGain;
        public float padGain;
        public float drumGain;
        public float swing;
        public bool minor;
    }

    public static AudioClip GenerateClip(Settings settings, string clipName = "MitMusic")
    {
        float[] pcm = GeneratePcm(settings);
        var clip = AudioClip.Create(clipName, pcm.Length, 1, settings.sampleRate, false);
        clip.SetData(pcm, 0);
        return clip;
    }

    public static float[] GeneratePcm(Settings settings)
    {
        int sampleRate = Mathf.Clamp(settings.sampleRate, 22050, 48000);
        float duration = Mathf.Clamp(settings.durationSec, 4f, 60f);
        int total = Mathf.RoundToInt(sampleRate * duration);
        var samples = new float[total];

        PresetParams p = ResolvePreset(settings.preset, settings.prompt);
        var rng = new System.Random(settings.seed);

        float beatSec = 60f / p.bpm;
        float barSec = beatSec * 4f;
        int[] scale = p.minor
            ? new[] { 0, 2, 3, 5, 7, 8, 10 }   // natural minor
            : new[] { 0, 2, 4, 5, 7, 9, 11 };  // major

        // 预先生成几小节旋律音阶索引
        int[] motif = new int[8];
        for (int i = 0; i < motif.Length; i++)
            motif[i] = scale[rng.Next(0, scale.Length)];

        for (int n = 0; n < total; n++)
        {
            float t = n / (float)sampleRate;
            float beatPos = (t / beatSec) % 1f;
            int beatIndex = Mathf.FloorToInt(t / beatSec);
            int barBeat = beatIndex % 4;
            float barPhase = (t % barSec) / barSec;

            // --- Kick / Hat ---
            float drums = 0f;
            if (barBeat == 0 || barBeat == 2)
            {
                float env = Mathf.Exp(-beatPos * 18f);
                float kick = Mathf.Sin(2f * Mathf.PI * (80f + 40f * env) * beatPos) * env;
                drums += kick * p.drumGain;
            }
            if (barBeat == 1 || barBeat == 3)
            {
                float hatEnv = Mathf.Exp(-beatPos * 40f);
                float hat = (PseudoNoise(n, 17) * 2f - 1f) * hatEnv * 0.35f;
                drums += hat * p.drumGain;
            }
            // 偶尔加 snare
            if (barBeat == 2 && beatPos < 0.2f)
            {
                float sn = (PseudoNoise(n, 31) * 2f - 1f) * Mathf.Exp(-beatPos * 22f) * 0.45f;
                drums += sn * p.drumGain;
            }

            // --- Bass (root / fifth pulse) ---
            int bassDegree = (beatIndex / 2) % 2 == 0 ? 0 : 4;
            float bassHz = MidiToHz(HzToMidi(p.rootHz) + scale[bassDegree % scale.Length] - (bassDegree >= scale.Length ? 12 : 0));
            if (bassDegree == 4)
                bassHz = MidiToHz(HzToMidi(p.rootHz) + 7 - 12);
            float bassEnv = 0.55f + 0.45f * Mathf.Sin(beatPos * Mathf.PI);
            float bass = Mathf.Sin(2f * Mathf.PI * bassHz * t) * 0.55f
                       + Mathf.Sin(2f * Mathf.PI * bassHz * 2f * t) * 0.15f;
            bass *= bassEnv * p.bassGain;

            // --- Lead arpeggio ---
            int step = (beatIndex + (beatPos > 0.5f + p.swing * 0.1f ? 1 : 0)) % motif.Length;
            float leadHz = MidiToHz(HzToMidi(p.rootHz) + 12 + motif[step]);
            float leadGate = beatPos < 0.45f ? 1f : Mathf.Exp(-(beatPos - 0.45f) * 12f);
            float lead = Mathf.Sin(2f * Mathf.PI * leadHz * t);
            // soft square blend
            lead = Mathf.Lerp(lead, Mathf.Sign(lead) * 0.7f, 0.25f);
            lead *= leadGate * p.leadGain * 0.35f;

            // --- Pad ---
            float padHz1 = MidiToHz(HzToMidi(p.rootHz) + scale[0]);
            float padHz2 = MidiToHz(HzToMidi(p.rootHz) + scale[4 % scale.Length]);
            float pad = (Mathf.Sin(2f * Mathf.PI * padHz1 * t) + Mathf.Sin(2f * Mathf.PI * padHz2 * t)) * 0.5f;
            pad *= (0.35f + 0.15f * Mathf.Sin(barPhase * Mathf.PI * 2f)) * p.padGain;

            float mix = drums + bass + lead + pad;
            // soft clip
            samples[n] = Mathf.Clamp(mix * 0.85f, -1f, 1f);
        }

        ApplyLoopFriendlyEdges(samples, sampleRate, 0.04f);
        return samples;
    }

    static PresetParams ResolvePreset(Preset preset, string prompt)
    {
        PresetParams p;
        switch (preset)
        {
            case Preset.ChillPuzzle:
                p = new PresetParams
                {
                    bpm = 92f,
                    rootHz = 196f, // G3
                    bassGain = 0.55f,
                    leadGain = 0.45f,
                    padGain = 0.55f,
                    drumGain = 0.35f,
                    swing = 0.2f,
                    minor = true
                };
                break;
            case Preset.DarkArcade:
                p = new PresetParams
                {
                    bpm = 128f,
                    rootHz = 146.83f, // D3
                    bassGain = 0.7f,
                    leadGain = 0.55f,
                    padGain = 0.25f,
                    drumGain = 0.75f,
                    swing = 0.05f,
                    minor = true
                };
                break;
            default: // BoomCubeEnergy
                p = new PresetParams
                {
                    bpm = 118f,
                    rootHz = 130.81f, // C3
                    bassGain = 0.65f,
                    leadGain = 0.6f,
                    padGain = 0.35f,
                    drumGain = 0.7f,
                    swing = 0.08f,
                    minor = false
                };
                break;
        }

        if (!string.IsNullOrWhiteSpace(prompt))
        {
            string s = prompt.ToLowerInvariant();
            if (s.Contains("chill") || s.Contains("slow") || s.Contains("calm") || s.Contains("安静"))
            {
                p.bpm *= 0.85f;
                p.drumGain *= 0.7f;
                p.padGain *= 1.2f;
            }
            if (s.Contains("dark") || s.Contains("黑") || s.Contains("紧张"))
            {
                p.minor = true;
                p.bassGain *= 1.15f;
            }
            if (s.Contains("fast") || s.Contains("energy") || s.Contains("快") || s.Contains("燃"))
            {
                p.bpm *= 1.12f;
                p.drumGain *= 1.15f;
                p.leadGain *= 1.1f;
            }
            if (s.Contains("arcade") || s.Contains("8bit") || s.Contains("像素"))
            {
                p.padGain *= 0.6f;
                p.leadGain *= 1.2f;
            }
        }

        return p;
    }

    static void ApplyLoopFriendlyEdges(float[] samples, int sampleRate, float fadeSec)
    {
        int fade = Mathf.Clamp(Mathf.RoundToInt(sampleRate * fadeSec), 1, samples.Length / 4);
        for (int i = 0; i < fade; i++)
        {
            float a = i / (float)fade;
            samples[i] *= a;
            samples[samples.Length - 1 - i] *= a;
        }
    }

    static float MidiToHz(float midi) => 440f * Mathf.Pow(2f, (midi - 69f) / 12f);
    static float HzToMidi(float hz) => 69f + 12f * Mathf.Log(hz / 440f, 2f);

    static float PseudoNoise(int n, int salt)
    {
        int x = n * 374761393 + salt * 668265263;
        x = (x ^ (x >> 13)) * 1274126177;
        return ((x & 0x7fffffff) / (float)0x7fffffff);
    }

    public static Preset PresetFromPrompt(string prompt)
    {
        if (string.IsNullOrWhiteSpace(prompt))
            return Preset.BoomCubeEnergy;
        string s = prompt.ToLowerInvariant();
        if (s.Contains("chill") || s.Contains("puzzle") || s.Contains("安静") || s.Contains("轻松"))
            return Preset.ChillPuzzle;
        if (s.Contains("dark") || s.Contains("arcade") || s.Contains("黑") || s.Contains("街机"))
            return Preset.DarkArcade;
        return Preset.BoomCubeEnergy;
    }
}
