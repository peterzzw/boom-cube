using UnityEngine;

public class BeatAnalyzer : MonoBehaviour
{
    public static BeatAnalyzer Instance;

    [Header("Beat Detect")]
    public float beatThreshold = 0.2f;
    public float minBeatInterval = 0.2f;

    private AudioSource musicSource;
    private float[] spectrum = new float[256];
    private float lastBeatTime = 0f;
    private float bpm = 0f;

    //==================== 生命周期 ====================
    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);
    }

    private void Update()
    {
        if (musicSource == null || !musicSource.isPlaying)
            return;

        DetectBeat();
    }

    //==================== 对外接口 ====================
    /// <summary>
    /// 注入需要分析的音乐源
    /// </summary>
    public void SetMusicSource(AudioSource source)
    {
        musicSource = source;
        lastBeatTime = 0f;
    }

    /// <summary>
    /// 停止分析（不影响音乐播放）
    /// </summary>
    public void ClearMusicSource()
    {
        musicSource = null;
    }

    //==================== 核心节奏检测 ====================
    private void DetectBeat()
    {
        musicSource.GetSpectrumData(spectrum, 0, FFTWindow.BlackmanHarris);

        float lowEnergy = 0f;
        for (int i = 0; i < 5; i++)
            lowEnergy += spectrum[i];

        if (lowEnergy > beatThreshold &&
            Time.time - lastBeatTime > minBeatInterval)
        {
            float interval = Time.time - lastBeatTime;
            bpm = 60f / interval;
            lastBeatTime = Time.time;

            OnBeat();
        }
    }

    //==================== Beat 回调 ====================
    public void OnBeat()
    {
        // 所有音乐驱动的系统从这里扩散
        // Debug.Log($"Beat  BPM ≈ {bpm:F1}");
        AtmosphereProxy.OnDrum();
        // 示例（你后面随便接）
        // EnergySystem.Instance.OnBeat();
        // FourStemMusicController.Instance.OnBeat();
        // SceneLightManager.Instance.Pulse();
    }
}
