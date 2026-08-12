using UnityEngine;
using System.Collections;
using DG.Tweening;
public interface IAtmosphereController
{
    void LoadLevelTracks(int index);
    void SetMusicLevel(int level);
    void OnDrum();
    void SetTracksPitch(float value);
    void VictoryFinish();
    void SetTheme(Color color);
    /// <summary>主音量倍率淡变（1=正常，0=静音），边框变窄等场景用。</summary>
    void FadeMasterVolume(float targetScale, float duration);
    void RestoreMasterVolume(float duration = 0.35f);

    /// <summary>立刻停轨并静音，打断淡入/消除脉冲（结算页用）。</summary>
    void HardSilence();

    /// <summary>
    /// 消行联动 BGM。lineCount=同帧满行数；comboStep=本次连消第几步（从 1 起）。
    /// </summary>
    void OnClearReact(int lineCount, int comboStep);

    /// <summary>连消链结束（totalCombo 为本次链总步数）。</summary>
    void OnClearComboEnd(int totalCombo);
}
