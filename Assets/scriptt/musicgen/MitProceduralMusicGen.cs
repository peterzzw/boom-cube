// SPDX-License-Identifier: MIT
// Copyright (c) 2026 boom-cube contributors
using System;
using UnityEngine;

/// <summary>
/// MIT 程序化配乐生成器（不依赖 Meta MusicGen 权重 / Sentis）。
/// </summary>
public static class MitProceduralMusicGen
{
    public enum Preset
    {
        BoomCubeEnergy = 0,
        ChillPuzzle = 1,
        DarkArcade = 2,
        Cyberpunk = 3,
        /// <summary>得分中段：清透竖琴感，几乎无鼓。</summary>
        FogClearing = 4,
        /// <summary>得分高潮：冷色脉动，鼓点克制。</summary>
        FogCrest = 5
    }

    public struct Settings
    {
        public Preset preset;
        public float durationSec;
        public int sampleRate;
        public int seed;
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
        public bool cyber;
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
        // 赛博：Phrygian-ish / harmonic minor flavor via scale pick
        int[] scale = p.cyber
            ? new[] { 0, 1, 4, 5, 7, 8, 10 }   // dark neon
            : p.minor
                ? new[] { 0, 2, 3, 5, 7, 8, 10 }
                : new[] { 0, 2, 4, 5, 7, 9, 11 };

        int[] motif = new int[p.cyber ? 16 : 8];
        for (int i = 0; i < motif.Length; i++)
            motif[i] = scale[rng.Next(0, scale.Length)];

        for (int n = 0; n < total; n++)
        {
            float t = n / (float)sampleRate;
            float beatPos = (t / beatSec) % 1f;
            int beatIndex = Mathf.FloorToInt(t / beatSec);
            int barBeat = beatIndex % 4;
            float barPhase = (t % barSec) / barSec;

            float drums = 0f;
            if (barBeat == 0 || (p.cyber && barBeat == 2))
            {
                float env = Mathf.Exp(-beatPos * (p.cyber ? 14f : 18f));
                float kick = Mathf.Sin(2f * Mathf.PI * (70f + 55f * env) * beatPos) * env;
                drums += kick * p.drumGain;
            }
            if (barBeat == 1 || barBeat == 3 || (p.cyber && beatPos > 0.5f && beatPos < 0.58f))
            {
                float hatEnv = Mathf.Exp(-((beatPos > 0.5f ? beatPos - 0.5f : beatPos)) * 45f);
                float hat = (PseudoNoise(n, 17) * 2f - 1f) * hatEnv * (p.cyber ? 0.28f : 0.35f);
                drums += hat * p.drumGain;
            }
            if (barBeat == 2 && beatPos < 0.22f)
            {
                float sn = (PseudoNoise(n, 31) * 2f - 1f) * Mathf.Exp(-beatPos * 20f) * (p.cyber ? 0.55f : 0.45f);
                drums += sn * p.drumGain;
            }

            // Bass
            float bassHz = (beatIndex / 2) % 2 == 0
                ? p.rootHz
                : MidiToHz(HzToMidi(p.rootHz) + (p.cyber ? 5 : 7) - 12);
            float bassEnv = 0.55f + 0.45f * Mathf.Sin(beatPos * Mathf.PI);
            float bass = Mathf.Sin(2f * Mathf.PI * bassHz * t) * 0.5f
                       + Saw(bassHz * t) * (p.cyber ? 0.35f : 0.12f)
                       + Mathf.Sin(2f * Mathf.PI * bassHz * 2f * t) * 0.12f;
            bass *= bassEnv * p.bassGain;

            // Lead / neon arp
            int step = (beatIndex * (p.cyber ? 2 : 1) + (beatPos > 0.5f + p.swing * 0.1f ? 1 : 0)) % motif.Length;
            float leadHz = MidiToHz(HzToMidi(p.rootHz) + 12 + motif[step] + (p.cyber && (beatIndex % 8 > 5) ? 12 : 0));
            float leadGate = beatPos < (p.cyber ? 0.28f : 0.45f)
                ? 1f
                : Mathf.Exp(-(beatPos - (p.cyber ? 0.28f : 0.45f)) * (p.cyber ? 18f : 12f));
            float lead = p.cyber
                ? Mathf.Lerp(Pulse(leadHz * t, 0.125f), Saw(leadHz * t), 0.55f)
                : Mathf.Lerp(Mathf.Sin(2f * Mathf.PI * leadHz * t), Mathf.Sign(Mathf.Sin(2f * Mathf.PI * leadHz * t)) * 0.7f, 0.25f);
            // slight detune chorus for cyber
            if (p.cyber)
                lead = (lead + Pulse(leadHz * 1.003f * t, 0.125f) * 0.45f) * 0.7f;
            lead *= leadGate * p.leadGain * (p.cyber ? 0.32f : 0.35f);

            // Pad / atmosphere
            float padHz1 = MidiToHz(HzToMidi(p.rootHz) + scale[0]);
            float padHz2 = MidiToHz(HzToMidi(p.rootHz) + scale[Mathf.Min(4, scale.Length - 1)]);
            float pad = p.cyber
                ? (Saw(padHz1 * t) * 0.45f + Saw(padHz2 * 1.002f * t) * 0.45f + Mathf.Sin(2f * Mathf.PI * padHz1 * 0.5f * t) * 0.2f)
                : (Mathf.Sin(2f * Mathf.PI * padHz1 * t) + Mathf.Sin(2f * Mathf.PI * padHz2 * t)) * 0.5f;
            pad *= (0.35f + 0.2f * Mathf.Sin(barPhase * Mathf.PI * 2f)) * p.padGain;

            // cyber noise wash
            float wash = 0f;
            if (p.cyber)
                wash = (PseudoNoise(n, 99) * 2f - 1f) * 0.04f * (0.5f + 0.5f * Mathf.Sin(t * 0.7f));

            // soft sidechain duck on pad when kick hits
            if (p.cyber && (barBeat == 0 || barBeat == 2))
            {
                float duck = Mathf.Clamp01(beatPos * 6f);
                pad *= 0.35f + 0.65f * duck;
            }

            float mix = drums + bass + lead + pad + wash;
            if (p.cyber)
            {
                // mild drive
                mix = Mathf.Clamp(mix * 1.15f, -1.2f, 1.2f);
                mix = (float)System.Math.Tanh(mix * 1.1f);
            }
            samples[n] = Mathf.Clamp(mix * 0.85f, -1f, 1f);
        }

        ApplyLoopFriendlyEdges(samples, sampleRate, 0.04f);
        return samples;
    }

    static float Saw(float phase)
    {
        float p = phase - Mathf.Floor(phase);
        return p * 2f - 1f;
    }

    static float Pulse(float phase, float duty)
    {
        float p = phase - Mathf.Floor(phase);
        return p < duty ? 1f : -1f;
    }

    static PresetParams ResolvePreset(Preset preset, string prompt)
    {
        PresetParams p;
        switch (preset)
        {
            case Preset.FogClearing:
                // 约 10~15s：D 大调倾向、慢、垫厚、鼓几乎没有
                p = new PresetParams
                {
                    bpm = 84f, rootHz = 146.83f, // D3
                    bassGain = 0.42f, leadGain = 0.38f, padGain = 0.72f, drumGain = 0.06f,
                    swing = 0.18f, minor = false, cyber = false
                };
                break;
            case Preset.FogCrest:
                // 约 15~30s：小调冷脉冲，鼓轻、贝斯更沉
                p = new PresetParams
                {
                    bpm = 112f, rootHz = 123.47f, // B2
                    bassGain = 0.72f, leadGain = 0.52f, padGain = 0.48f, drumGain = 0.28f,
                    swing = 0.08f, minor = true, cyber = false
                };
                break;
            case Preset.ChillPuzzle:
                p = new PresetParams
                {
                    bpm = 92f, rootHz = 196f,
                    bassGain = 0.55f, leadGain = 0.45f, padGain = 0.55f, drumGain = 0.35f,
                    swing = 0.2f, minor = true, cyber = false
                };
                break;
            case Preset.DarkArcade:
                p = new PresetParams
                {
                    bpm = 128f, rootHz = 146.83f,
                    bassGain = 0.7f, leadGain = 0.55f, padGain = 0.25f, drumGain = 0.75f,
                    swing = 0.05f, minor = true, cyber = false
                };
                break;
            case Preset.Cyberpunk:
                p = new PresetParams
                {
                    bpm = 142f,
                    rootHz = 103.83f, // G#2 / Ab — dark neon
                    bassGain = 0.78f,
                    leadGain = 0.7f,
                    padGain = 0.5f,
                    drumGain = 0.82f,
                    swing = 0.04f,
                    minor = true,
                    cyber = true
                };
                break;
            default:
                p = new PresetParams
                {
                    bpm = 118f, rootHz = 130.81f,
                    bassGain = 0.65f, leadGain = 0.6f, padGain = 0.35f, drumGain = 0.7f,
                    swing = 0.08f, minor = false, cyber = false
                };
                break;
        }

        if (!string.IsNullOrWhiteSpace(prompt))
        {
            string s = prompt.ToLowerInvariant();
            if (s.Contains("cyber") || s.Contains("neon") || s.Contains("赛博") || s.Contains("霓虹"))
            {
                p.cyber = true;
                p.minor = true;
                p.bpm = Mathf.Max(p.bpm, 138f);
                p.bassGain *= 1.1f;
                p.leadGain *= 1.1f;
            }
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
        if (s.Contains("cyber") || s.Contains("neon") || s.Contains("赛博") || s.Contains("霓虹"))
            return Preset.Cyberpunk;
        if (s.Contains("chill") || s.Contains("puzzle") || s.Contains("安静") || s.Contains("轻松"))
            return Preset.ChillPuzzle;
        if (s.Contains("dark") || s.Contains("arcade") || s.Contains("黑") || s.Contains("街机"))
            return Preset.DarkArcade;
        return Preset.BoomCubeEnergy;
    }
}
