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
    int lastClearCombo;

    void Start(){
        audioSources = GetComponentsInChildren<AudioSource>(includeInactive: true);
        // AudioSource[] audioSources = GetComponentsInChildren<AudioSource>(includeInactive: true);
        PlayAllAudio();
        MitBitSfxRuntime.EnsureLoaded();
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

     public void stopAllAudio()
    {
        
        foreach (AudioSource audioSource in audioSources)
        {
            audioSource.Stop();
        }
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
    public void VctoryMusic(){
        
        audioSources[4].Play();
    }
    public void vectoryRedeyMusic()
    {
        source2.PlayOneShot(vectoryRedeyClip,1f);
    }
    public void vectoryBoomMusic()
    {
        source2.PlayOneShot(vectoryBoomClip,1f);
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
            PlaySfx(MitBitSfxRuntime.Wall, 0.75f);
            return;
        }
        if (audioSources != null && audioSources.Length > 10 && audioSources[10] != null)
            audioSources[10].Play();
    }
    public void ButtonChioseMusic(){
        MitBitSfxRuntime.EnsureLoaded();
        PlaySfx(MitBitSfxRuntime.Ui != null ? MitBitSfxRuntime.Ui : MitBitSfxRuntime.Move, 1f);
    }
    public void ShakeMusic(){
        MitBitSfxRuntime.EnsureLoaded();
        PlaySfx(MitBitSfxRuntime.Wall != null ? MitBitSfxRuntime.Wall : clipBoom, 0.9f);
    }
    public void donotMusic(){
        MitBitSfxRuntime.EnsureLoaded();
        if (MitBitSfxRuntime.Wall != null)
        {
            PlaySfx(MitBitSfxRuntime.Wall, 0.75f);
            return;
        }
        if (audioSources != null && audioSources.Length > 13 && audioSources[13] != null)
            audioSources[13].Play();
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
        MitBitSfxRuntime.EnsureLoaded();
        PlaySfx(MitBitSfxRuntime.Ui != null ? MitBitSfxRuntime.Ui : MitBitSfxRuntime.Move, 1f);
    }
    public void DownMusic(){
        
        audioSources[1].Play();
    }
    public void KillMusic(int combo)
    {
        MitBitSfxRuntime.EnsureLoaded();
        lastClearCombo = Mathf.Max(1, combo);

        AudioClip pulse = MitBitSfxRuntime.Clear != null ? MitBitSfxRuntime.Clear : clipCut;
        AudioClip chord = MitBitSfxRuntime.ClearChord;

        // 1~2 层：单脉冲；3 层以上：脉冲底 + 叠加和弦
        if (combo < 3)
        {
            float pitch = combo <= 1 ? 1f : 1.08f;
            if (sourceBoom != null)
            {
                sourceBoom.pitch = pitch;
                if (pulse != null)
                    sourceBoom.PlayOneShot(pulse, 1f);
            }
            else
                PlaySfxPitched(pulse, pitch, 1f);
            return;
        }

        // 3+：叠加和弦，层数越高多叠几层音程
        PlaySfx(pulse, 0.55f);
        if (chord != null)
        {
            PlaySfx(chord, 0.95f);
            if (combo >= 4)
                PlaySfxPitched(chord, 1.12f, 0.72f);
            if (combo >= 5)
                PlaySfxPitched(chord, 1.26f, 0.62f);
            if (combo >= 6)
                PlaySfxPitched(chord, 1.4f, 0.5f);
        }
        else if (pulse != null)
        {
            PlaySfxPitched(pulse, 1.2f, 0.8f);
            PlaySfxPitched(pulse, 1.5f, 0.65f);
        }
    }

    /// <summary>连击链结束：短促增益爆音。</summary>
    public void KillMusicFinale(int combo = -1)
    {
        MitBitSfxRuntime.EnsureLoaded();
        int c = combo >= 0 ? combo : lastClearCombo;
        if (c <= 0) return;

        AudioClip gain = MitBitSfxRuntime.ClearGain != null
            ? MitBitSfxRuntime.ClearGain
            : (MitBitSfxRuntime.Clear != null ? MitBitSfxRuntime.Clear : clipBoom);
        float vol = c >= 3 ? 1f : 0.75f;
        if (sourceBoom != null)
        {
            sourceBoom.pitch = 1f;
            if (gain != null)
                sourceBoom.PlayOneShot(gain, vol);
        }
        else
            PlaySfx(gain, vol);

        lastClearCombo = 0;
    }
    public void PlayMoveMusic(){
        MitBitSfxRuntime.EnsureLoaded();
        if (MitBitSfxRuntime.Move != null)
        {
            PlaySfx(MitBitSfxRuntime.Move, 0.85f);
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
            if (audio.isPlaying)
                audio.Pause();
        }
    }

    public void ResumeGame()
    {
        AudioSource[] allAudioSources = GetComponentsInChildren<AudioSource>(includeInactive: true);
        foreach (AudioSource audio in allAudioSources)
        {
            audio.UnPause();
        }
        
    }
    public void PlayAllAudio()
    {
        // AudioSource[] audioSources = GetComponentsInChildren<AudioSource>(includeInactive: true);
        foreach (AudioSource audioSource in audioSources)
        {
            audioSource.volume = 0f;
            audioSource.Play();
            audioSource.Stop();
            audioSource.volume = 1f;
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
