// SPDX-License-Identifier: MIT
// Copyright (c) 2026 boom-cube contributors
using System;
using System.IO;
using System.Text;
using UnityEngine;

/// <summary>
/// 将 mono float PCM 写成标准 16-bit PCM WAV（无第三方依赖）。
/// </summary>
public static class WavWriter
{
    public static void WriteMono16(string absolutePath, float[] samples, int sampleRate)
    {
        if (string.IsNullOrEmpty(absolutePath))
            throw new ArgumentException("path");
        if (samples == null || samples.Length == 0)
            throw new ArgumentException("samples");
        if (sampleRate <= 0)
            throw new ArgumentException("sampleRate");

        string dir = Path.GetDirectoryName(absolutePath);
        if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
            Directory.CreateDirectory(dir);

        short[] pcm16 = new short[samples.Length];
        for (int i = 0; i < samples.Length; i++)
        {
            float v = Mathf.Clamp(samples[i], -1f, 1f);
            pcm16[i] = (short)Mathf.RoundToInt(v * 32767f);
        }

        int byteRate = sampleRate * 2; // mono 16-bit
        int dataSize = pcm16.Length * 2;
        int fileSizeMinus8 = 36 + dataSize;

        using (var fs = new FileStream(absolutePath, FileMode.Create, FileAccess.Write))
        using (var bw = new BinaryWriter(fs))
        {
            // RIFF header
            bw.Write(Encoding.ASCII.GetBytes("RIFF"));
            bw.Write(fileSizeMinus8);
            bw.Write(Encoding.ASCII.GetBytes("WAVE"));

            // fmt chunk
            bw.Write(Encoding.ASCII.GetBytes("fmt "));
            bw.Write(16);          // PCM chunk size
            bw.Write((short)1);    // audio format PCM
            bw.Write((short)1);    // channels
            bw.Write(sampleRate);
            bw.Write(byteRate);
            bw.Write((short)2);    // block align
            bw.Write((short)16);   // bits per sample

            // data chunk
            bw.Write(Encoding.ASCII.GetBytes("data"));
            bw.Write(dataSize);
            for (int i = 0; i < pcm16.Length; i++)
                bw.Write(pcm16[i]);
        }
    }

    public static string WriteToProjectRelative(string projectRelativePath, float[] samples, int sampleRate)
    {
        string abs = Path.GetFullPath(Path.Combine(Application.dataPath, "..", projectRelativePath));
        WriteMono16(abs, samples, sampleRate);
        return abs;
    }
}
