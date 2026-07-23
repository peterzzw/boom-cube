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
    
    void Start(){
        audioSources = GetComponentsInChildren<AudioSource>(includeInactive: true);
        // AudioSource[] audioSources = GetComponentsInChildren<AudioSource>(includeInactive: true);
        PlayAllAudio();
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
        if (MitBitSfxRuntime.Land != null && source2 != null)
        {
            source2.PlayOneShot(MitBitSfxRuntime.Land, 1f);
            return;
        }
        if (audioSources != null && audioSources.Length > 2 && audioSources[2] != null)
            audioSources[2].Play();
    }
    public void xiyinEndMusic(){
        source2.PlayOneShot(clipXiyin,1f);
    }
    public  void newCombeMusic(int index){
        // if (index==1)
        // {
        //     source2.pitch = 1.5f;
        //     source2.PlayOneShot(newCombeClip,1f);
        // }
        // if (index==2)
        // {
            source2.pitch = 2;
            source2.PlayOneShot(newCombeClip,1f);
        // }
    }
    public void PlayDownBoom(){
        MitBitSfxRuntime.EnsureLoaded();
        AudioClip clip = MitBitSfxRuntime.Clear != null ? MitBitSfxRuntime.Clear : clipBoom;
        if (clip != null && source2 != null)
            source2.PlayOneShot(clip, 1f);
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
        audioSources[5].Play();
    }
    public void BlockbreakingMusic(){
        MitBitSfxRuntime.EnsureLoaded();
        if (MitBitSfxRuntime.Clear != null && source2 != null)
        {
            source2.PlayOneShot(MitBitSfxRuntime.Clear, 1f);
            return;
        }
        if (audioSources != null && audioSources.Length > 9 && audioSources[9] != null)
            audioSources[9].Play();
    }
    public void NoWayMusic(){
        audioSources[10].Play();
    }
    public void ButtonChioseMusic(){
        audioSources[11].Play();
    }
    public void ShakeMusic(){
        sourceCut.PlayOneShot(clipBoom, 1f);
    }
    public void donotMusic(){
        audioSources[13].Play();
    }
    public void speedDownMusic(){
        source2.PlayOneShot(clip,1f);
        
    }
    public void changeCubeMusic(){
        MitBitSfxRuntime.EnsureLoaded();
        AudioClip clip = MitBitSfxRuntime.Transform != null ? MitBitSfxRuntime.Transform : changeCubeClip;
        if (clip != null && source2 != null)
            source2.PlayOneShot(clip, 1f);
    }
    public void FlyMusic(){
        audioSources[6].Play();
    }
    public void CountdownMusic(){
        
        audioSources[7].Play();
    }
    public void PlayDownMusic2(){
        
        audioSources[8].Play();
    }
    public void DownMusic(){
        
        audioSources[1].Play();
    }
    public void KillMusic(int combo)
    {
        MitBitSfxRuntime.EnsureLoaded();
        float combePit= 1+.8f*combo;
        if (combePit>6)
        {
            combePit = 6;
        }
        sourceBoom.pitch = combePit;
        AudioClip clip = MitBitSfxRuntime.Clear != null ? MitBitSfxRuntime.Clear : clipCut;
        sourceBoom.PlayOneShot(clip, 1f);
    }
    public void PlayMoveMusic(){
        MitBitSfxRuntime.EnsureLoaded();
        if (MitBitSfxRuntime.Move != null && source2 != null)
        {
            source2.PlayOneShot(MitBitSfxRuntime.Move, 0.85f);
            return;
        }
        if (audioSources != null && audioSources.Length > 3 && audioSources[3] != null)
            audioSources[3].Play();
    }
        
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
