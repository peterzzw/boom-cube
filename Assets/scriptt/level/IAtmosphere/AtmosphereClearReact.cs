// SPDX-License-Identifier: MIT
// Copyright (c) 2026 boom-cube contributors
using System;
using DG.Tweening;
using UnityEngine;

/// <summary>
/// 消除 → BGM 临时联动（音高/音量脉冲），供四轨气氛控制器复用。
/// </summary>
public static class AtmosphereClearReact
{
    public const string TweenId = "ClearMusicReact";

    public static void Pulse(
        AudioSource[] tracks,
        Func<float> getVolumeScale,
        Action<float> setVolumeScaleAndApply,
        Action<float> setPitch,
        float peakPitch,
        float peakVolMul,
        float duration)
    {
        if (tracks == null || setPitch == null || getVolumeScale == null || setVolumeScaleAndApply == null)
            return;

        DOTween.Kill(TweenId);
        duration = Mathf.Max(0.12f, duration);
        float startScale = Mathf.Clamp(getVolumeScale(), 0.05f, 1.5f);
        float startPitch = 1f;
        for (int i = 0; i < tracks.Length; i++)
        {
            if (tracks[i] != null)
            {
                startPitch = tracks[i].pitch;
                break;
            }
        }

        float peakScale = Mathf.Min(1.45f, startScale * Mathf.Max(1f, peakVolMul));
        float up = duration * 0.35f;
        float down = duration * 0.65f;

        Sequence seq = DOTween.Sequence().SetId(TweenId).SetUpdate(true);
        seq.Append(DOVirtual.Float(startPitch, peakPitch, up, x => setPitch(x)).SetEase(Ease.OutQuad));
        seq.Join(DOTween.To(() => getVolumeScale(), x => setVolumeScaleAndApply(x), peakScale, up).SetEase(Ease.OutQuad));
        seq.Append(DOVirtual.Float(peakPitch, 1f, down, x => setPitch(x)).SetEase(Ease.InOutSine));
        seq.Join(DOTween.To(() => getVolumeScale(), x => setVolumeScaleAndApply(x), Mathf.Min(1f, startScale), down).SetEase(Ease.InOutSine));
    }

    public static void SettlePitch(Action<float> setPitch)
    {
        DOTween.Kill(TweenId);
        setPitch?.Invoke(1f);
    }
}
