using UnityEngine;
using System.Collections.Generic;

[RequireComponent(typeof(AudioSource))]
public class MusicAnalyzer11 : MonoBehaviour,MusicInterface
{   
    public GameObject barPrefab;
    public int barCount = 64;
    public float scaleMultiplier = 100f;
    private GameObject[] bars;
    public int id { get; set; }
    private  Dictionary<int, float> timeEventMap = new Dictionary<int, float>()
    {
        { 0, .2f },
        { 11, 10f },
        { 32, 4f },
        { 44, 4f },
        { 64, 2f },

        { 67, 3f },
        { 72, 10f },
        { 88, 10f },
        { 113, 10f },
        { 134, 3f },
        { 153, 10f },
        // { 50, 4 },
        // { 56, 4 },
        // { 101, 4 },
        // { 106, 4 },
        // { 112, 4 },
        // { 118, 4 },
        // { 124, 4 },
        // { 130, 4 },
        // { 135, 4 },
        // { 141, 4 },
        // { 146, 4 },
        // { 151, 4 },
        // { 156, 4 },
        // { 202, 4 },
        // { 208, 4 },
        // { 214, 4 },
        // { 220, 4 },
        // { 226, 4 },
        // { 232, 4 },
    };
    public DrawHighlightLines gameManager;
    public PlayerController playerController;
    public AudioSource audioSource;  // 音频源
    private float[] spectrum = new float[256];  // 频谱数据
    private float[] previousSpectrum = new float[256];  // 上一帧的频谱数据
    private float lastBeatTime = 0f;  // 上一个节奏点的时间
    private float bpm = 0f;  // 当前的 BPM
    int mstime = -10;
    public AudioSource[] audioSources;
    private bool isMusicStopped = false;
    void Start(){
        // bars = new GameObject[barCount];

        // for (int i = 0; i < barCount; i++)
        // {
        //     GameObject bar = Instantiate(barPrefab, transform);

        //     // 水平排列柱子（在 X 轴上），初始 Y 为 0（底部贴在父节点）
        //     bar.transform.localPosition = new Vector3(i / 10f, 0, 0);

        //     bars[i] = bar;
        // }
        id = 11;
        audioSources = GetComponentsInChildren<AudioSource>();
        TryResolveGameplayRefs();
    }

    void TryResolveGameplayRefs()
    {
        if (gameManager == null)
        {
            GameObject highlight = GameObject.FindWithTag("heightLight");
            if (highlight != null)
                gameManager = highlight.GetComponent<DrawHighlightLines>();
        }

        if (playerController == null)
        {
            GameObject player = GameObject.FindWithTag("Player");
            if (player != null)
                playerController = player.GetComponent<PlayerController>();
        }
    }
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
        audioSources[2].Play();
    }
    public void PlayDownMusic2(){
        AudioSource[] audioSources = GetComponentsInChildren<AudioSource>(includeInactive: true);
        audioSources[2].Play();
    }
    public void KillMusic(int index){
        AudioSource[] audioSources = GetComponentsInChildren<AudioSource>(includeInactive: true);
        audioSources[4].Play();
    }
    public void PlayBoomMusic(){
        AudioSource[] audioSources = GetComponentsInChildren<AudioSource>(includeInactive: true);
        audioSources[2].Play();
    }
    public void PlayMoveMusic(){
        audioSources[2].Play();
    }
    public void KillflyMusic(){
        AudioSource[] audioSources = GetComponentsInChildren<AudioSource>(includeInactive: true);
        audioSources[5].Play();
    }
    public void PlayAllAudio()
    {
        AudioSource[] audioSources = GetComponentsInChildren<AudioSource>(includeInactive: true);
        // foreach (AudioSource audioSource in audioSources)
        // {
        //     audioSource.Play();
        // }
        audioSources[0].Play();
        // isMusicStopped = false;
        // playerController.down1_speed = 0.001f;
        // playerController.downType = 3;
        // playerController.moveType = 2;
        
        // playerController.mangDownType = 2;
        
    }
     void OnMusicStopped()
    {
        
        // 音乐停止时调用的方法
        Debug.Log("音乐已停止，调用其他方法！");
        // playerController.main();
        // 在这里可以执行其他操作
    }
    void Update()
    {
        if (audioSources == null || audioSources.Length < 2 || audioSources[1] == null)
            return;

        if (audioSources[1].isPlaying && bars != null)
        {
            float[] spectrum = new float[barCount];
            audioSources[1].GetSpectrumData(spectrum, 0, FFTWindow.BlackmanHarris);

            for (int i = 0; i < barCount; i++)
            {
                if (bars[i] == null)
                    continue;

                float height = Mathf.Clamp(spectrum[i] * scaleMultiplier, 0.1f, 20f);

                Vector3 scale = bars[i].transform.localScale;
                scale.y = height;
                bars[i].transform.localScale = scale;

                Vector3 pos = bars[i].transform.localPosition;
                pos.y = height / 2f;
                bars[i].transform.localPosition = pos;
            }
        }

        if (!audioSources[1].isPlaying && !isMusicStopped)
        {
            isMusicStopped = true;
            OnMusicStopped();
        }

        if (!audioSources[1].isPlaying)
            return;

        TryResolveGameplayRefs();

        audioSources[1].GetSpectrumData(spectrum, 0, FFTWindow.BlackmanHarris);

        float lowFrequencyEnergy = GetLowFrequencyEnergy();
        if (lowFrequencyEnergy > 0.2f && Time.time - lastBeatTime > 0.2f)
        {
            float timeBetweenBeats = Time.time - lastBeatTime;
            bpm = 60f / timeBetweenBeats;
            lastBeatTime = Time.time;
            if (playerController != null)
                playerController.MusicDong();
        }

        if (gameManager == null || audioSources[0] == null)
            return;

        int currentSecond = Mathf.FloorToInt(audioSources[0].time);
        foreach (var (time, eventId) in timeEventMap)
        {
            if (currentSecond == time && currentSecond != mstime)
            {
                mstime = time;
                gameManager.changeMusColor(eventId);
            }
        }
        // Debug.Log(currentSecond);
        
        // 可以通过其他方式显示或使用 BPM，比如控制游戏中物体的运动速度
    }

    // 获取低频能量，用于检测节奏
    private float GetLowFrequencyEnergy()
    {
        float energy = 0f;
        // 关注频谱中的前几个频段，通常包含节奏和低音信息
        for (int i = 0; i < 5; i++) // 频谱前 10 个索引一般包含低频
        {
            energy += spectrum[i];
        }
        return energy;
    }
}