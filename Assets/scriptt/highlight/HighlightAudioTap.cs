// SPDX-License-Identifier: MIT
using UnityEngine;

/// <summary>
/// 挂在 AudioListener 上，把正在播出的混音收进环形缓冲，供高光成片。
/// </summary>
public sealed class HighlightAudioTap : MonoBehaviour
{
    public const int Channels = 2;

    static readonly object gate = new object();
    static short[] ring;
    static int capacity;
    static long written;
    static int rate;
    static bool ready;

    public static bool IsReady => ready;
    public static int SampleRate => rate > 0 ? rate : 48000;
    public static long Cursor
    {
        get
        {
            lock (gate)
                return written;
        }
    }

    public static void Arm()
    {
        int output = AudioSettings.outputSampleRate;
        if (output < 8000)
            output = 48000;
        AudioListener listener = FindObjectOfType<AudioListener>();
        if (listener == null)
        {
            ready = false;
            return;
        }
        if (listener.GetComponent<HighlightAudioTap>() == null)
            listener.gameObject.AddComponent<HighlightAudioTap>();
        lock (gate)
        {
            rate = output;
            capacity = output * 90;
            if (ring == null || ring.Length != capacity * Channels)
                ring = new short[capacity * Channels];
            written = 0;
            ready = true;
        }
    }

    public static byte[] CopyStereo(long startFrame, int frameCount)
    {
        if (frameCount <= 0)
            return null;
        var bytes = new byte[frameCount * Channels * 2];
        lock (gate)
        {
            if (ring == null || capacity <= 0)
                return bytes;
            long first = written - capacity;
            if (startFrame < first)
                startFrame = first;
            for (int i = 0; i < frameCount; i++)
            {
                long frame = startFrame + i;
                int o = i * 4;
                if (frame < 0 || frame < first || frame >= written)
                    continue;
                int idx = (int)(frame % capacity) * Channels;
                short left = ring[idx];
                short right = ring[idx + 1];
                bytes[o] = (byte)left;
                bytes[o + 1] = (byte)(left >> 8);
                bytes[o + 2] = (byte)right;
                bytes[o + 3] = (byte)(right >> 8);
            }
        }
        return bytes;
    }

    void OnAudioFilterRead(float[] data, int channels)
    {
        if (!ready || channels <= 0 || data == null)
            return;
        int frames = data.Length / channels;
        if (frames <= 0)
            return;
        lock (gate)
        {
            if (ring == null || capacity <= 0)
                return;
            for (int i = 0; i < frames; i++)
            {
                int src = i * channels;
                float l = data[src];
                float r = channels > 1 ? data[src + 1] : l;
                int dst = (int)(written % capacity) * Channels;
                ring[dst] = ToS16(l);
                ring[dst + 1] = ToS16(r);
                written++;
            }
        }
    }

    static short ToS16(float x)
    {
        if (x > 1f) x = 1f;
        else if (x < -1f) x = -1f;
        return (short)(x * 32767f);
    }
}
