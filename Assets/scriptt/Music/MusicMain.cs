using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class MusicMain : MonoBehaviour,MusicInterface
{
    
    public AudioSource source2;
    public AudioSource sourceCut;

    public AudioSource sourceBoom;
    public AudioClip clip;
    public AudioClip clipXiyin;
    public AudioClip newCombeClip;
    
    public AudioClip clipCut;
    public AudioClip clipBoom;
    public AudioClip changeCubeClip;
    public AudioClip  vectoryRedeyClip;
    public AudioClip  vectoryBoomClip;
    public AudioClip  donot;
    public int id => 21;
    private bool isMusicStopped = false;
    public AudioSource[] audioSources;
    AudioSource sfxOneShot;
    AudioSource sfxPitch;
    /// <summary>成功界面专用 2D 音源（不受 Listener.pause / 3D 衰减影响）。</summary>
    AudioSource victoryUiSource;
    int lastClearCombo;

    void Start(){
        audioSources = GetComponentsInChildren<AudioSource>(includeInactive: true);
        // 禁止 Play/Stop 预热：会短暂出声，听起来像按键/杂音
        if (audioSources != null)
        {
            for (int i = 0; i < audioSources.Length; i++)
            {
                AudioSource a = audioSources[i];
                if (a == null) continue;
                a.playOnAwake = false;
                if (a.isPlaying)
                    a.Stop();
            }
        }
        // SFX 生成很重，分帧做，避免启动卡死
        StartCoroutine(WarmSfxDeferred());
    }

    System.Collections.IEnumerator WarmSfxDeferred()
    {
        yield return null;
        yield return null;
        MitBitSfxRuntime.EnsureLoaded();
        MitBitSfxInstaller.TryPatchMusicMain(this);
    }

    public void PlayAllAudio()
    {
        // 静默登记音源，不再 Play→Stop（会爆音）
        if (audioSources == null || audioSources.Length == 0)
            audioSources = GetComponentsInChildren<AudioSource>(includeInactive: true);
        if (audioSources == null) return;
        for (int i = 0; i < audioSources.Length; i++)
        {
            AudioSource a = audioSources[i];
            if (a == null) continue;
            a.playOnAwake = false;
            if (a.isPlaying)
                a.Stop();
        }
    }

    AudioSource SfxSource()
    {
        MitBitSfxRuntime.EnsureLoaded();
        if (source2 != null)
        {
            source2.pitch = 1f;
            return source2;
        }
        if (sfxOneShot == null)
        {
            var go = new GameObject("MitCyberSfxSource");
            go.transform.SetParent(transform, false);
            sfxOneShot = go.AddComponent<AudioSource>();
            sfxOneShot.playOnAwake = false;
            sfxOneShot.spatialBlend = 0f;
        }
        sfxOneShot.pitch = 1f;
        return sfxOneShot;
    }

    AudioSource PitchSfxSource()
    {
        if (sfxPitch == null)
        {
            var go = new GameObject("MitCyberSfxPitch");
            go.transform.SetParent(transform, false);
            sfxPitch = go.AddComponent<AudioSource>();
            sfxPitch.playOnAwake = false;
            sfxPitch.spatialBlend = 0f;
        }
        return sfxPitch;
    }

    void PlaySfx(AudioClip clip, float volume = 1f)
    {
        if (clip == null) return;
        AudioSource src = SfxSource();
        if (src != null)
            src.PlayOneShot(clip, volume);
    }

    void PlaySfxPitched(AudioClip clip, float pitch, float volume = 1f)
    {
        if (clip == null) return;
        AudioSource src = PitchSfxSource();
        src.pitch = Mathf.Clamp(pitch, 0.5f, 2.5f);
        src.PlayOneShot(clip, volume);
    }

    AudioSource VictoryUiSource()
    {
        if (victoryUiSource == null)
        {
            var go = new GameObject("VictoryUiSfx");
            go.transform.SetParent(transform, false);
            victoryUiSource = go.AddComponent<AudioSource>();
            victoryUiSource.playOnAwake = false;
            victoryUiSource.spatialBlend = 0f;
            victoryUiSource.loop = false;
            victoryUiSource.ignoreListenerPause = true; // 通关 AudioListener.pause 时仍可播
            victoryUiSource.volume = 1f;
            victoryUiSource.priority = 64;
        }
        victoryUiSource.mute = false;
        victoryUiSource.volume = 1f;
        victoryUiSource.spatialBlend = 0f;
        victoryUiSource.ignoreListenerPause = true;
        return victoryUiSource;
    }

    static MusicMain VictoryAudio()
    {
        return MusicManager.Instance != null ? MusicManager.Instance.musicMain : null;
    }

    void PlayVictoryUiSfx(AudioClip clip, float volume = 1f, float pitch = 1f)
    {
        if (clip == null) return;
        AudioSource src = VictoryUiSource();
        src.pitch = Mathf.Clamp(pitch, 0.5f, 2.5f);
        src.PlayOneShot(clip, Mathf.Clamp01(volume));
    }

     public void stopAllAudio()
    {
        AudioSource[] all = GetComponentsInChildren<AudioSource>(includeInactive: true);
        for (int i = 0; i < all.Length; i++)
        {
            AudioSource audioSource = all[i];
            if (audioSource != null && audioSource != victoryUiSource)
                audioSource.Stop();
        }
        RangeBlastArmedSfx.Stop();
        BlockMergeMagnetSfx.Stop();
        SmartFillSfx.Stop();
    }
    public void PlayDownMusic1(){
        MitBitSfxRuntime.EnsureLoaded();
        if (MitBitSfxRuntime.Land != null)
        {
            PlayLandDebounced();
            return;
        }
        if (audioSources != null && audioSources.Length > 2 && audioSources[2] != null)
            audioSources[2].Play();
    }

    float lastLandSfxTime = -10f;
    void PlayLandDebounced()
    {
        float now = Time.unscaledTime;
        if (now - lastLandSfxTime < 0.08f)
            return;
        lastLandSfxTime = now;
        PlaySfx(MitBitSfxRuntime.Land, 1f);
    }

    public void PlayDownMusic2(){
        MitBitSfxRuntime.EnsureLoaded();
        if (MitBitSfxRuntime.Land != null)
        {
            // 与 PlayDownMusic1 共用同一落地音，走防抖，避免叠两声
            PlayLandDebounced();
            return;
        }
        if (audioSources != null && audioSources.Length > 8 && audioSources[8] != null)
            audioSources[8].Play();
    }
    public void xiyinEndMusic(){
        source2.PlayOneShot(clipXiyin,1f);
    }
    public void newCombeMusic(int index){
        MitBitSfxRuntime.EnsureLoaded();
        AudioClip clip = MitBitSfxRuntime.ClearChord != null ? MitBitSfxRuntime.ClearChord : MitBitSfxRuntime.Transform;
        PlaySfxPitched(clip, 1f + 0.08f * Mathf.Max(0, index), 0.85f);
    }
    public void PlayDownBoom(){
        MitBitSfxRuntime.EnsureLoaded();
        PlaySfx(MitBitSfxRuntime.ClearGain != null ? MitBitSfxRuntime.ClearGain : MitBitSfxRuntime.Clear, 1f);
    }
    public void DefeatMusic(){
        
        audioSources[3].Play();
    }
    /// <summary>兼容旧入口：真正节奏由 UIManager 胜利面板动画回调驱动。</summary>
    public void VctoryMusic()
    {
        // 不在此处整段播放胜利曲，避免盖掉「落下→喜悦」分层配音。
    }

    /// <summary>毛玻璃刚罩上（冷感折射，不叠卡通和弦）。</summary>
    public void VictoryFrostAppear()
    {
        MitBitSfxRuntime.EnsureLoaded();
        MitBitSfxRuntime.ReloadVictoryFx(); // 用最新生成器，避免旧卡通缓存
        AudioClip flash = MitBitSfxRuntime.FrostFlash != null
            ? MitBitSfxRuntime.FrostFlash
            : MitBitSfxRuntime.Transform;
        PlayVictoryUiSfx(flash, 0.85f, 0.92f);
        PlayVictoryUiSfx(flash, 0.35f, 1.08f); // 轻叠高一层，像玻璃双层折射
    }

    /// <summary>毛玻璃每一次闪（pitch 微升，克制）。</summary>
    public void VictoryFrostFlashTick(int tickIndex)
    {
        MitBitSfxRuntime.EnsureLoaded();
        AudioClip flash = MitBitSfxRuntime.FrostFlash != null
            ? MitBitSfxRuntime.FrostFlash
            : MitBitSfxRuntime.Ui;
        float pitch = 0.97f + 0.028f * Mathf.Max(0, tickIndex);
        PlayVictoryUiSfx(flash, 0.62f, pitch);
    }

    /// <summary>单个方块炸成粒子（数字解离感）。</summary>
    public void VictoryCubeBurst(int index = 0)
    {
        MitBitSfxRuntime.EnsureLoaded();
        AudioClip burst = MitBitSfxRuntime.CubeBurst != null
            ? MitBitSfxRuntime.CubeBurst
            : (MitBitSfxRuntime.ClearGain != null ? MitBitSfxRuntime.ClearGain : MitBitSfxRuntime.Clear);
        // 窄幅 pitch，避免连炸听成卡通音阶
        float pitch = 0.96f + 0.018f * (index % 5);
        PlayVictoryUiSfx(burst, 0.38f, pitch);
    }

    public static void PlayVictoryFrostAppear()
    {
        VictoryCyberSfx.FrostAppear();
    }

    public static void PlayVictoryFrostFlashTick(int tickIndex)
    {
        VictoryCyberSfx.FrostFlashTick(tickIndex);
    }

    public static void PlayVictoryCubeBurst(int index)
    {
        VictoryCyberSfx.CubeBurst(index);
    }

    /// <summary>窗口开始上弹：上行 whoosh，贴 0.52s 升起。</summary>
    public void VictoryUiFall()
    {
        MitBitSfxRuntime.EnsureLoaded();
        AudioClip whoosh = MitBitSfxRuntime.VictoryWhoosh;
        if (whoosh == null)
            whoosh = MitBitSfxRuntime.Move;
        PlayVictoryUiSfx(whoosh, 0.9f, 1f);
    }

    /// <summary>引导弹窗弹出：两音高→低。</summary>
    public void GuidePopupAppear()
    {
        MitBitSfxRuntime.EnsureLoaded();
        AudioClip clip = MitBitSfxRuntime.GuideChime;
        if (clip == null)
            clip = MitBitSfxRuntime.Ui;
        PlayVictoryUiSfx(clip, 0.9f, 1f);
    }

    /// <summary>弹窗确认后飞向键位条：两音低→高。</summary>
    public void GuidePopupFly()
    {
        MitBitSfxRuntime.EnsureLoaded();
        AudioClip clip = MitBitSfxRuntime.GuideChimeRise;
        if (clip == null)
            clip = MitBitSfxRuntime.GuideChime;
        PlayVictoryUiSfx(clip, 0.92f, 1f);
    }

    /// <summary>第 2 关墙呼吸高亮：冷金属闪，跟亮峰对齐。</summary>
    public void WallUnlockPulse(int index)
    {
        MitBitSfxRuntime.EnsureLoaded();
        AudioClip clip = MitBitSfxRuntime.FrostFlash != null
            ? MitBitSfxRuntime.FrostFlash
            : MitBitSfxRuntime.Ui;
        float pitch = 0.96f + 0.08f * Mathf.Max(0, index);
        PlayVictoryUiSfx(clip, 0.9f, pitch);
    }

    /// <summary>第 2 关墙缩小消失：短 whoosh。</summary>
    public void WallUnlockVanish()
    {
        MitBitSfxRuntime.EnsureLoaded();
        AudioClip clip = MitBitSfxRuntime.VictoryWhoosh;
        if (clip == null)
            clip = MitBitSfxRuntime.SoftDropWhoosh;
        if (clip == null)
            clip = MitBitSfxRuntime.Move;
        PlayVictoryUiSfx(clip, 0.92f, 1.08f);
    }

    /// <summary>窗口卡进画面：短促落位，不叠砸地/号角。</summary>
    public void VictoryUiLand()
    {
        MitBitSfxRuntime.EnsureLoaded();
        PlayVictoryUiSfx(MitBitSfxRuntime.VictoryJoy, 0.88f, 1f);
    }

    /// <summary>gold：技能换成金币那段，整体略高一度。</summary>
    public void ScoreFlyWhoosh(bool gold = false)
    {
        MitBitSfxRuntime.EnsureLoaded();
        PlayVictoryUiSfx(MitBitSfxRuntime.ScoreFlyWhoosh, gold ? 0.78f : 0.88f, gold ? 1.14f : 1f);
    }

    public void ScoreFlyPlus(bool gold = false)
    {
        MitBitSfxRuntime.EnsureLoaded();
        PlayVictoryUiSfx(MitBitSfxRuntime.ScoreFlyPlus, gold ? 0.9f : 0.86f, gold ? 1.16f : 1f);
    }

    public void ScoreFlyRoll(bool gold = false)
    {
        MitBitSfxRuntime.EnsureLoaded();
        PlayVictoryUiSfx(MitBitSfxRuntime.ScoreFlyRoll, gold ? 0.72f : 0.78f, gold ? 1.12f : 1f);
    }

    public void ScoreFlyPunch(bool gold = false)
    {
        MitBitSfxRuntime.EnsureLoaded();
        PlayVictoryUiSfx(MitBitSfxRuntime.ScoreFlyPunch, gold ? 0.92f : 0.9f, gold ? 1.1f : 1f);
    }

    public void ScoreFlyDrop()
    {
        MitBitSfxRuntime.EnsureLoaded();
        PlayVictoryUiSfx(MitBitSfxRuntime.ScoreFlyDrop, 0.92f, 1f);
    }

    /// <summary>过关成就盖章：后一枚略高一度。</summary>
    public void AchievementStamp(int index = 0)
    {
        MitBitSfxRuntime.EnsureLoaded();
        float pitch = 0.98f + 0.07f * Mathf.Max(0, index);
        PlayVictoryUiSfx(MitBitSfxRuntime.AchievementStamp, 0.92f, pitch);
    }

    public static void PlayAchievementStamp(int index = 0)
    {
        MusicMain main = VictoryAudio();
        if (main != null)
            main.AchievementStamp(index);
    }

    /// <summary>落稳后：喜悦胜利主题（走音乐轨，不占用 UI 一发声道）。</summary>
    public void VictoryUiJoyTheme()
    {
        if (audioSources == null || audioSources.Length <= 4 || audioSources[4] == null)
            return;

        AudioSource theme = audioSources[4];
        theme.ignoreListenerPause = true;
        theme.spatialBlend = 0f;
        theme.pitch = 1.08f;
        theme.volume = 0f;
        theme.Play();
        StartCoroutine(CoFadeIn(theme, 1f, 0.45f));
    }

    IEnumerator CoFadeIn(AudioSource src, float targetVol, float duration)
    {
        if (src == null) yield break;
        float t = 0f;
        while (t < duration && src != null)
        {
            t += Time.unscaledDeltaTime;
            src.volume = Mathf.Lerp(0f, targetVol, Mathf.Clamp01(t / duration));
            yield return null;
        }
        if (src != null)
            src.volume = targetVol;
    }

    public void vectoryRedeyMusic()
    {
        if (vectoryRedeyClip != null)
            PlaySfx(vectoryRedeyClip, 1f);
    }
    public void vectoryBoomMusic()
    {
        if (vectoryBoomClip != null)
            PlaySfx(vectoryBoomClip, 1f);
    }
    public void GetScoreMusic(){
        MitBitSfxRuntime.EnsureLoaded();
        PlaySfx(MitBitSfxRuntime.Ui != null ? MitBitSfxRuntime.Ui : MitBitSfxRuntime.Move, 0.9f);
    }
    public void BlockbreakingMusic(){
        MitBitSfxRuntime.EnsureLoaded();
        if (MitBitSfxRuntime.Clear != null)
        {
            PlaySfx(MitBitSfxRuntime.Clear, 1f);
            return;
        }
        if (audioSources != null && audioSources.Length > 9 && audioSources[9] != null)
            audioSources[9].Play();
    }
    public void NoWayMusic(){
        MitBitSfxRuntime.EnsureLoaded();
        if (MitBitSfxRuntime.Wall != null)
        {
            PlaySfx(MitBitSfxRuntime.Wall, 1f);
            return;
        }
        if (audioSources != null && audioSources.Length > 10 && audioSources[10] != null)
            audioSources[10].Play();
    }
    public void ButtonChioseMusic(){
        ButtonHoverMusic();
    }

    /// <summary>鼠标移入或键盘选中按钮（软确认选中）。</summary>
    public void ButtonHoverMusic()
    {
        EnsureUiMenuClips();
        if (uiHoverClip != null)
            PlaySfx(uiHoverClip, 0.86f);
        else
        {
            MitBitSfxRuntime.EnsureLoaded();
            PlaySfx(MitBitSfxRuntime.Ui != null ? MitBitSfxRuntime.Ui : MitBitSfxRuntime.Move, 0.82f);
        }
    }

    /// <summary>鼠标/键盘确认点击按钮（软确认点击）。</summary>
    public void ButtonClickMusic()
    {
        if (AudioListener.pause)
        {
            ButtonClickMusicPaused();
            return;
        }
        EnsureUiMenuClips();
        if (uiClickClip != null)
            PlaySfx(uiClickClip, 0.9f);
    }

    /// <summary>暂停（AudioListener.pause）时仍可播的菜单悬停音。</summary>
    public void ButtonHoverMusicPaused()
    {
        EnsureUiMenuClips();
        AudioClip clip = uiHoverClip;
        if (clip == null)
        {
            MitBitSfxRuntime.EnsureLoaded();
            clip = MitBitSfxRuntime.Ui != null ? MitBitSfxRuntime.Ui : MitBitSfxRuntime.Move;
        }
        PlayVictoryUiSfx(clip, 0.86f);
    }

    /// <summary>暂停时仍可播的菜单点击音。</summary>
    public void ButtonClickMusicPaused()
    {
        EnsureUiMenuClips();
        if (uiClickClip != null)
            PlayVictoryUiSfx(uiClickClip, 0.9f);
    }

    /// <summary>马上切弹窗时用的极短点击；走 ignoreListenerPause，避免被蒙层掐掉。</summary>
    public void ButtonClickTapMusic()
    {
        MitBitSfxRuntime.EnsureLoaded();
        AudioClip clip = MitBitSfxRuntime.UiClickTap != null
            ? MitBitSfxRuntime.UiClickTap
            : uiClickClip;
        if (clip != null)
            PlayVictoryUiSfx(clip, 0.92f);
    }

    AudioClip uiHoverClip;
    AudioClip uiClickClip;
    AudioClip donotMp3Clip;
    AudioClip kill2Mp3Clip;
    AudioClip kill3Mp3Clip;

    void EnsureUiMenuClips()
    {
        MitBitSfxRuntime.EnsureLoaded();
        uiHoverClip = MitBitSfxRuntime.Ui;
        uiClickClip = MitBitSfxRuntime.UiClick;
    }
    public void ShakeMusic(){
        MitBitSfxRuntime.EnsureLoaded();
        // 多排震塌：用专用隆鸣，不再复用撞墙音
        AudioClip quake = MitBitSfxRuntime.CollapseQuake != null
            ? MitBitSfxRuntime.CollapseQuake
            : MitBitSfxRuntime.Wall;
        PlaySfx(quake, 0.95f);
        if (MitBitSfxRuntime.CollapseQuake != null && MitBitSfxRuntime.Wall != null)
            PlaySfxPitched(MitBitSfxRuntime.Wall, 0.78f, 0.35f);
    }

    public void CollapseFallMusic()
    {
        MitBitSfxRuntime.EnsureLoaded();
        AudioClip fall = MitBitSfxRuntime.CollapseFall != null
            ? MitBitSfxRuntime.CollapseFall
            : MitBitSfxRuntime.VictoryWhoosh;
        // 只做轻量点缀，避免盖过 KillMusic 连消变调
        PlaySfx(fall, 0.28f);
    }

    /// <summary>合并吸走后上方块塌落：下坠扫频 + 闷响，比通关崩落更清楚。</summary>
    public void MergeFallMusic()
    {
        MitBitSfxRuntime.EnsureLoaded();
        AudioClip fall = MitBitSfxRuntime.CollapseFall != null
            ? MitBitSfxRuntime.CollapseFall
            : MitBitSfxRuntime.SoftDropWhoosh;
        if (fall == null)
            fall = MitBitSfxRuntime.Land;
        PlaySfx(fall, 0.82f);
    }
    public void donotMusic(){
        MitBitSfxRuntime.EnsureLoaded();
        if (MitBitSfxRuntime.Wall != null)
        {
            PlaySfx(MitBitSfxRuntime.Wall, 1f);
            return;
        }
        if (audioSources != null && audioSources.Length > 13 && audioSources[13] != null)
            audioSources[13].Play();
        else if (donot != null)
            PlaySfx(donot, 1f);
    }

    /// <summary>技能无法选择等提示：播放 music/main/donot.mp3。</summary>
    public void PlayDonotMp3()
    {
        if (donotMp3Clip == null)
            donotMp3Clip = Resources.Load<AudioClip>("Sfx/ui/donot");
        if (donotMp3Clip != null)
            PlaySfx(donotMp3Clip, 1f);
        else
            donotMusic();
    }

    /// <summary>确认使用技能：播放 music/main/kill2.mp3（暂停时也能响）。</summary>
    public void PlayKill2Mp3()
    {
        if (kill2Mp3Clip == null)
            kill2Mp3Clip = Resources.Load<AudioClip>("Sfx/ui/kill2");
        if (kill2Mp3Clip != null)
            PlayVictoryUiSfx(kill2Mp3Clip, 1f);
    }

    /// <summary>使用技能：播放 music/main/kill3.mp3（暂停时也能响）。</summary>
    public void PlayKill3Mp3()
    {
        if (kill3Mp3Clip == null)
            kill3Mp3Clip = Resources.Load<AudioClip>("Sfx/ui/kill3");
        if (kill3Mp3Clip != null)
            PlayVictoryUiSfx(kill3Mp3Clip, 1f);
    }
    public void speedDownMusic(){
        MitBitSfxRuntime.EnsureLoaded();
        PlaySfx(MitBitSfxRuntime.Move != null ? MitBitSfxRuntime.Move : clip, 1f);
    }
    public void changeCubeMusic(){
        MitBitSfxRuntime.EnsureLoaded();
        AudioClip clip = MitBitSfxRuntime.Transform != null ? MitBitSfxRuntime.Transform : changeCubeClip;
        PlaySfx(clip, 1f);
    }
    public void FlyMusic(){
        MitBitSfxRuntime.EnsureLoaded();
        PlaySfxPitched(MitBitSfxRuntime.Transform != null ? MitBitSfxRuntime.Transform : MitBitSfxRuntime.Move, 1.35f, 0.8f);
    }
    public void CountdownMusic(){
        CountdownTickMusic();
    }

    /// <summary>倒计时 3/2/1：咚</summary>
    public void CountdownTickMusic(float pitch = 1f)
    {
        MitBitSfxRuntime.EnsureCountdownClips();
        AudioClip clip = MitBitSfxRuntime.CountdownTick != null
            ? MitBitSfxRuntime.CountdownTick
            : MitBitSfxRuntime.Ui;
        PlaySfxPitched(clip, pitch, 1f);
    }

    /// <summary>倒计时 GO：丁</summary>
    public void CountdownGoMusic()
    {
        MitBitSfxRuntime.EnsureCountdownClips();
        AudioClip clip = MitBitSfxRuntime.CountdownGo != null
            ? MitBitSfxRuntime.CountdownGo
            : MitBitSfxRuntime.Ui;
        PlaySfx(clip, 1f);
    }
    public void DownMusic(){
        
        audioSources[1].Play();
    }
    public void KillMusic(int combo)
    {
        MitBitSfxRuntime.EnsureLoaded();
        lastClearCombo = Mathf.Max(1, combo);

        AudioClip pulse = MitBitSfxRuntime.Clear != null ? MitBitSfxRuntime.Clear : clipCut;

        // 爆炸当下只打脉冲；NICE/GOOD 和弦高潮改到夸奖字放到最大那一拍
        float pitch = combo <= 1 ? 1f : (combo == 2 ? 1.14f : 1f);
        float vol = combo < 3 ? 0.92f : 0.42f;
        if (sourceBoom != null)
        {
            sourceBoom.pitch = pitch;
            if (pulse != null)
                sourceBoom.PlayOneShot(pulse, vol);
        }
        else
            PlaySfxPitched(pulse, pitch, vol);
    }

    /// <summary>夸奖字放到最大：按 NICE/GOOD 档打高潮音。</summary>
    public void KillMusicFinale(int combo = -1)
    {
        MitBitSfxRuntime.EnsureLoaded();
        int c = combo >= 0 ? combo : lastClearCombo;
        if (c < 2) return;

        AudioClip pulse = MitBitSfxRuntime.Clear != null ? MitBitSfxRuntime.Clear : clipCut;
        AudioClip chord = MitBitSfxRuntime.ClearChord;
        AudioClip gain = MitBitSfxRuntime.ClearGain != null
            ? MitBitSfxRuntime.ClearGain
            : (MitBitSfxRuntime.Clear != null ? MitBitSfxRuntime.Clear : clipBoom);

        float gainVol = c >= 5 ? 1f : (c >= 3 ? 0.92f : 0.72f);
        if (sourceBoom != null)
        {
            sourceBoom.pitch = 1f;
            if (gain != null)
                sourceBoom.PlayOneShot(gain, gainVol);
        }
        else
            PlaySfx(gain, gainVol);

        if (chord != null)
        {
            PlaySfx(chord, c >= 3 ? 0.88f : 0.7f);
            if (c >= 4)
                PlaySfxPitched(chord, 1.14f, 0.78f);
            if (c >= 5)
                PlaySfxPitched(chord, 1.28f, 0.68f);
            if (c >= 6)
                PlaySfxPitched(chord, 1.42f, 0.58f);
            if (c >= 8)
                PlaySfxPitched(chord, 1.56f, 0.48f);
        }
        else if (pulse != null && c >= 3)
        {
            PlaySfxPitched(pulse, 1.2f, 0.8f);
            PlaySfxPitched(pulse, 1.5f, 0.65f);
        }

        lastClearCombo = 0;
    }
    public void PlayMoveMusic(){
        PlayMoveMusic(false);
    }

    /// <summary>横向移动。inner=10×10 内 NO.2；outer=圈外 NO.10。</summary>
    public void PlayMoveMusic(bool outsideInnerTen){
        MitBitSfxRuntime.EnsureLoaded();
        AudioClip clip = outsideInnerTen ? MitBitSfxRuntime.MoveOuter : MitBitSfxRuntime.Move;
        if (clip != null)
        {
            float pitch = 0.97f + UnityEngine.Random.value * 0.06f;
            PlaySfxPitched(clip, pitch, outsideInnerTen ? 0.38f : 0.34f);
            return;
        }
        if (audioSources != null && audioSources.Length > 3 && audioSources[3] != null)
            audioSources[3].Play();
    }
    public void KillflyMusic(){
        
        audioSources[5].Play();
    }
    public void PlayBoomMusic(){
        
        
        audioSources[1].Stop();
        audioSources[2].Play();
    }
    public void PauseGame()
    {
        AudioSource[] allAudioSources = GetComponentsInChildren<AudioSource>(includeInactive: true);
        foreach (AudioSource audio in allAudioSources)
        {
            if (audio == null || audio == victoryUiSource)
                continue;
            if (audio.isPlaying)
                audio.Pause();
        }
    }

    public void ResumeGame()
    {
        AudioSource[] allAudioSources = GetComponentsInChildren<AudioSource>(includeInactive: true);
        foreach (AudioSource audio in allAudioSources)
        {
            if (audio == null || audio == victoryUiSource)
                continue;
            audio.UnPause();
        }
    }
    void OnMusicStopped()
    {
        
        // 在这里可以执行其他操作
    }
    // Start is called before the first frame update
    // void Start()
    // {
    //     audioSources = GetComponentsInChildren<AudioSource>();
        
       
    // }

    // Update is called once per frame
    void Update()
    {
        // if (!audioSources[0].isPlaying && !isMusicStopped)
        // {
        //     isMusicStopped = true;
        //     OnMusicStopped();
        // }
    }
}
