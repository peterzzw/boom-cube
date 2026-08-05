// SPDX-License-Identifier: MIT
// Copyright (c) 2026 boom-cube contributors
using DG.Tweening;
using UnityEngine;

/// <summary>
/// 消除驱动的背景动画：单消 / 多消 / 连消力度不同。
/// 灯光闪、环光、地面波、镜头轻震、边框脉冲。
/// </summary>
public static class ClearBackgroundFx
{
    const string TweenId = "ClearBackgroundFx";

    public static void React(int lineCount, int comboStep)
    {
        lineCount = Mathf.Max(1, lineCount);
        comboStep = Mathf.Max(1, comboStep);
        bool multi = lineCount >= 2;
        bool chain = comboStep >= 2;

        Color accent = GameUtils.UnifiedBlockColor;
        if (multi)
            accent = Color.Lerp(accent, new Color(0f, 0.94f, 1f), 0.45f);
        if (chain)
            accent = Color.Lerp(accent, Color.white, 0.15f + 0.05f * Mathf.Min(comboStep, 5));

        if (!multi && !chain)
            PlaySingle(accent);
        else if (multi && !chain)
            PlayMulti(accent, lineCount);
        else
            PlayChainStep(accent, comboStep, multi);
    }

    public static void ComboEnd(int totalCombo)
    {
        if (totalCombo < 2) return;
        Color accent = Color.Lerp(GameUtils.UnifiedBlockColor, new Color(0.7f, 0.72f, 0.75f), 0.35f);
        DOTween.Kill(TweenId);

        FlashLights(accent, totalCombo >= 3 ? 1f : 0.7f);
        AtmosphereLightCycle.CycleNext();
        TriggerGroundPulse(totalCombo >= 3 ? 1.35f : 1f);
        ShakeCamera(totalCombo >= 3 ? 0.14f : 0.09f, totalCombo >= 3 ? 0.28f : 0.2f);
        BorderPulse(totalCombo >= 3 ? 1.08f : 1.04f, 0.28f);
        BurstParticles(totalCombo >= 3 ? 18 : 10);
    }

    static void PlaySingle(Color accent)
    {
        DOTween.Kill(TweenId);
        FlashLights(accent, 0.55f);
        ShakeCamera(0.04f, 0.14f);
        BorderPulse(1.02f, 0.16f);
        TriggerGroundPulse(0.7f);
    }

    static void PlayMulti(Color accent, int lineCount)
    {
        DOTween.Kill(TweenId);
        int n = Mathf.Clamp(lineCount, 2, 5);
        FlashLights(accent, 0.75f + 0.05f * n);
        AtmosphereLightCycle.CycleNext();
        ShakeCamera(0.08f + 0.015f * n, 0.2f);
        BorderPulse(1.04f + 0.01f * n, 0.22f);
        TriggerGroundPulse(1f + 0.1f * n);
        BurstParticles(8 + n * 2);
        MetallicKick();
    }

    static void PlayChainStep(Color accent, int comboStep, bool alsoMulti)
    {
        DOTween.Kill(TweenId);
        float t = Mathf.Clamp01((comboStep - 1) / 5f);
        FlashLights(accent, 0.65f + 0.3f * t);
        if (comboStep % 2 == 0 || alsoMulti)
            AtmosphereLightCycle.CycleNext();
        ShakeCamera(0.06f + 0.025f * t, 0.18f + 0.06f * t);
        BorderPulse(1.03f + 0.02f * t, 0.18f);
        TriggerGroundPulse(0.85f + 0.2f * t);
        BurstParticles(6 + comboStep * 2);
        if (comboStep >= 3)
            MetallicKick();
    }

    static void FlashLights(Color color, float strength)
    {
        strength = Mathf.Clamp01(strength);

        // 第 11 关 / house 栈（原第 5 关）
        if (LevelAtmosphereGate.UsesLevel5PhotoAtmosphere)
        {
            if (SceneLightManager1.Instance != null)
            {
                SceneLightManager1.Instance.EnterIntense();
                DOVirtual.DelayedCall(0.08f, () =>
                {
                    if (SceneLightManager1.Instance != null)
                        SceneLightManager1.Instance.ExitIntense();
                }).SetUpdate(true);
            }
            AtmosphereProxy.OnDrum();
            return;
        }

        // house4 赛博栈
        if (SceneLightManager4.Instance != null)
            SceneLightManager4.Instance.OnDrum(color);

        if (FourStemMusicController4.Instance != null &&
            FourStemMusicController4.Instance.beatLight != null)
        {
            var bl = FourStemMusicController4.Instance.beatLight;
            float old = bl.beatIntensity;
            bl.beatIntensity = Mathf.Lerp(2.5f, 7f, strength);
            bl.BeatFlash(color);
            bl.beatIntensity = old;
        }
    }

    static void TriggerGroundPulse(float scaleMul)
    {
        var pulses = Object.FindObjectsOfType<PulseExpandFade>();
        if (pulses == null) return;
        for (int i = 0; i < pulses.Length; i++)
        {
            if (pulses[i] != null)
                pulses[i].PlayPulse(scaleMul);
        }
    }

    static void MetallicKick()
    {
        if (FourStemMusicController4.Instance != null &&
            FourStemMusicController4.Instance.metallicPulse != null)
            FourStemMusicController4.Instance.metallicPulse.TriggerPulse();
    }

    static void BurstParticles(int amount)
    {
        if (ParticleBreath.Instance != null)
            ParticleBreath.Instance.AddParticles(amount);
    }

    static void ShakeCamera(float strength, float duration)
    {
        Camera cam = Camera.main;
        if (cam == null) return;
        Transform camT = cam.transform;
        Transform rig = camT.parent != null ? camT.parent : camT;

        DOTween.Kill(TweenId);
        rig.DOShakePosition(duration, strength, 14, 90f, false, true)
            .SetId(TweenId);
        camT.DOShakeRotation(duration, new Vector3(strength * 4f, strength * 4f, 0f), 12, 90f, true)
            .SetId(TweenId)
            .OnComplete(() =>
            {
                if (camT != null)
                    camT.localRotation = Quaternion.identity;
            })
            .OnKill(() =>
            {
                // 被下一次震动打断时也归零，避免残留倾斜
                if (camT != null)
                    camT.localRotation = Quaternion.identity;
            });
    }

    static void BorderPulse(float peakScale, float duration)
    {
        if (SlowBorderPowerController.Instance != null)
            SlowBorderPowerController.Instance.PulseReact(peakScale, duration);
    }
}
