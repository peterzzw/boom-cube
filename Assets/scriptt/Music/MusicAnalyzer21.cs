using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class MusicAnalyzer21 : MonoBehaviour,MusicInterface
{
    public AudioSource audioSource;  // 音频源
    public int id => 21;
    public PlayerController playerController;
    private bool isMusicStopped = false;
    public AudioSource[] audioSources;

     public void stopAllAudio()
    {
        AudioSource[] audioSources = GetComponentsInChildren<AudioSource>(includeInactive: true);
        foreach (AudioSource audioSource in audioSources)
        {
            audioSource.Stop();
        }
    }
    public void PlayDownMusic1(){
        AudioSource[] audioSources = GetComponentsInChildren<AudioSource>(includeInactive: true);
        audioSources[1].Play();
    }
    public void PlayDownMusic2(){
        AudioSource[] audioSources = GetComponentsInChildren<AudioSource>(includeInactive: true);
        audioSources[1].Play();
    }
    public void KillMusic(int index){
        AudioSource[] audioSources = GetComponentsInChildren<AudioSource>(includeInactive: true);
        audioSources[4].Play();
    }
    public void PlayMoveMusic(){
        AudioSource[] audioSources = GetComponentsInChildren<AudioSource>(includeInactive: true);
        audioSources[3].Play();
    }
    public void KillflyMusic(){
        AudioSource[] audioSources = GetComponentsInChildren<AudioSource>(includeInactive: true);
        audioSources[5].Play();
    }
    public void PlayBoomMusic(){
        
        AudioSource[] audioSources = GetComponentsInChildren<AudioSource>(includeInactive: true);
        audioSources[1].Stop();
        audioSources[2].Play();
    }
    public void PlayAllAudio()
    {
        isMusicStopped = false;
        AudioSource[] audioSources = GetComponentsInChildren<AudioSource>(includeInactive: true);
        audioSources[0].Play();
        
        playerController.down1_speed = 0.005f;
        playerController.downType = 1;
        playerController.mangDownType =1;
    }
    void OnMusicStopped()
    {
        // 音乐停止时调用的方法
        Debug.Log("音乐已停止，调用其他方法！");
        TryResolvePlayer();
        if (playerController != null)
            playerController.main();
        // 在这里可以执行其他操作
    }
    // Start is called before the first frame update
    void Start()
    {
        audioSources = GetComponentsInChildren<AudioSource>();
        TryResolvePlayer();
    }

    void TryResolvePlayer()
    {
        if (playerController != null)
            return;

        GameObject player = GameObject.FindWithTag("Player");
        if (player != null)
            playerController = player.GetComponent<PlayerController>();
    }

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
