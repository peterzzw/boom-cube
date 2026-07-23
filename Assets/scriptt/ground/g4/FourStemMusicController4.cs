using UnityEngine;
using System.Collections;
using DG.Tweening;

public class FourStemMusicController4 : MonoBehaviour,IAtmosphereController
{
    public static FourStemMusicController4 Instance;

    [Header("四条音阶音轨")]
    public AudioSource[] tracks = new AudioSource[4]; // 0=人声,1=鼓,2=贝斯,3=其他

    [Header("淡入淡出速度")]
    public float fadeSpeed = 2f;

    [Header("档位控制音量")]
    // 档位 0~4 对应四条音轨音量
    private readonly float[,] levelVolumes = new float[5,4] {
        {0f, 0f, 0f, 0f},         // 档位0
        {0.25f,0.25f,0f,0f},      // 档位1
        {0.5f,0.5f,0f,0f},        // 档位2：鼓音量0
        {0.75f,0.75f,0.5f,0.25f}, // 档位3
        {1f,1f,1f,0.5f}           // 档位4
    };

    private readonly float[,] singleTrackVolumes = new float[5, 4] {
        {0f, 0f, 0f, 0f},
        {0.25f, 0f, 0f, 0f},
        {0.5f, 0f, 0f, 0f},
        {0.75f, 0f, 0f, 0f},
        {1f, 0f, 0f, 0f}
    };

    [Header("当前档位")]
    public int musicLevel = 0; // 0~4

    private Coroutine[] fadeRoutines = new Coroutine[4];
    public MetallicPulse metallicPulse;
    public BeatLight beatLight;
    float volumeScale = 1f;
    Tween volumeScaleTween;
    bool useSingleTrack;

    private void Awake()
    {
        
        Instance = this;
        AtmosphereProxy.Register(this);
        if(tracks == null || tracks.Length != 4)
        {
            tracks = new AudioSource[4]; // 确保四条音轨数组
        }
    }
    public void SetTracksPitch(float pitch)
    {
        if (tracks == null) return;

        for (int i = 0; i < tracks.Length; i++)
        {
            if (tracks[i] != null)
                tracks[i].pitch = pitch;
        }
    }

    public void FadeMasterVolume(float targetScale, float duration)
    {
        targetScale = Mathf.Clamp01(targetScale);
        duration = Mathf.Max(0.05f, duration);
        volumeScaleTween?.Kill();
        volumeScaleTween = DOTween.To(
                () => volumeScale,
                x =>
                {
                    volumeScale = x;
                    ApplyLevelVolumesNow();
                },
                targetScale,
                duration)
            .SetEase(Ease.InOutSine)
            .SetUpdate(true)
            .SetId("AtmosphereMasterVolume");
    }

    public void RestoreMasterVolume(float duration = 0.35f)
    {
        FadeMasterVolume(1f, duration);
    }

    void ApplyLevelVolumesNow()
    {
        for (int i = 0; i < 4; i++)
        {
            if (tracks[i] == null) continue;
            if (fadeRoutines[i] != null)
            {
                StopCoroutine(fadeRoutines[i]);
                fadeRoutines[i] = null;
            }
            tracks[i].volume = (useSingleTrack
                ? singleTrackVolumes[musicLevel, i]
                : levelVolumes[musicLevel, i]) * volumeScale;
        }
    }
    //========================= 动态加载关卡音轨 =========================//
    /// <summary>
    /// 根据关卡ID加载四条音轨，缺少的音频用空音频占位
    /// </summary>
    public void LoadLevelTracks(int levelID)
    {
        StartCoroutine(LoadLevelTracksAsync(levelID));
    }
    IEnumerator LoadLevelTracksAsync(int levelID)
    {
        useSingleTrack = false;
        ResourceRequest mainReq = Resources.LoadAsync<AudioClip>($"music/Level_{levelID}/Main_Audio");
        yield return mainReq;
        AudioClip mainClip = mainReq.asset as AudioClip;
        if (mainClip == null)
        {
            mainReq = Resources.LoadAsync<AudioClip>($"Music/Level_{levelID}/Main_Audio");
            yield return mainReq;
            mainClip = mainReq.asset as AudioClip;
        }
        if (mainClip != null)
        {
            Debug.Log($"[FourStem4] 单曲模式 Main_Audio → Level_{levelID} ({mainClip.name})");
            LoadSingleTrack(mainClip);
            yield break;
        }

        Debug.LogWarning($"[FourStem4] 未找到 Main_Audio，回退四分轨 Level_{levelID}");
        string[] paths = new string[4] {
            $"music/Level_{levelID}/Voice_Audio",
            $"music/Level_{levelID}/Bass_Audio",
            $"music/Level_{levelID}/Drums_Audio",
            $"music/Level_{levelID}/Other_Audio"
        };

        for (int i = 0; i < 4; i++)
        {
            ResourceRequest request = Resources.LoadAsync<AudioClip>(paths[i]);
            yield return request;

            AudioClip clip = request.asset as AudioClip;
            if (clip == null)
            {
                request = Resources.LoadAsync<AudioClip>(paths[i].Replace("music/", "Music/"));
                yield return request;
                clip = request.asset as AudioClip;
            }

            if (clip == null)
            {
                clip = AudioClip.Create($"Empty{i}", 1, 1, 44100, false);
                Debug.LogWarning($"音轨{i}未找到，使用空音频占位: {paths[i]}");
            }

            if (tracks[i] == null)
                tracks[i] = gameObject.AddComponent<AudioSource>();

            tracks[i].clip = clip;
            tracks[i].loop = true;
            tracks[i].playOnAwake = false;
            tracks[i].volume = 0f;

            if (!tracks[i].isPlaying)
                tracks[i].Play();
        }

        // ParticleBreath.Instance.SetParticles(0);
        if (BeatAnalyzer.Instance != null)
            BeatAnalyzer.Instance.SetMusicSource(tracks[2]);

        musicLevel = 0;
        ApplyLevel();
    }

    void LoadSingleTrack(AudioClip mainClip)
    {
        useSingleTrack = true;
        for (int i = 0; i < 4; i++)
        {
            if (tracks[i] == null)
                tracks[i] = gameObject.AddComponent<AudioSource>();

            tracks[i].Stop();
            tracks[i].clip = i == 0 ? mainClip : AudioClip.Create($"Empty{i}", 1, 1, 44100, false);
            tracks[i].loop = true;
            tracks[i].playOnAwake = false;
            tracks[i].volume = 0f;
        }

        if (!tracks[0].isPlaying)
            tracks[0].Play();

        if (BeatAnalyzer.Instance != null)
            BeatAnalyzer.Instance.SetMusicSource(tracks[0]);

        // 单曲模式先给一点底声，消除后气氛再拉满更明显
        musicLevel = 1;
        ApplyLevel();
    }

    float GetLevelVolume(int trackIndex)
    {
        return useSingleTrack
            ? singleTrackVolumes[musicLevel, trackIndex]
            : levelVolumes[musicLevel, trackIndex];
    }

    //========================= 档位控制 =========================//
    public void EnterIntense()
    {
        musicLevel = Mathf.Clamp(musicLevel + 1, 0, 4);
        ApplyLevel();
        SceneLightManager4.Instance.EnterIntense();
    }

    public void ExitIntense()
    {
        musicLevel = Mathf.Clamp(musicLevel - 1, 0, 4);
        ApplyLevel();
        SceneLightManager4.Instance.ExitIntense();
    }

    public void SetMusicLevel(int targetLevel)
    {
        targetLevel = Mathf.Clamp(targetLevel, 0, 4);
        if(targetLevel == musicLevel) return;

        // 升档
        while(musicLevel < targetLevel)
        {
            musicLevel++;
            ApplyLevel();
            SceneLightManager4.Instance.EnterIntense();
        }

        // 降档
        while(musicLevel > targetLevel)
        {
            musicLevel--;
            ApplyLevel();
            SceneLightManager4.Instance.ExitIntense();
        }
    }

    //========================= 核心淡入淡出 =========================//
    private void ApplyLevel()
    {
        for(int i=0;i<4;i++)
        {
            FadeTrack(i, GetLevelVolume(i));
        }
    }

    private void FadeTrack(int index, float target)
    {
        if(tracks[index] == null) return;

        if(fadeRoutines[index] != null)
            StopCoroutine(fadeRoutines[index]);

        fadeRoutines[index] = StartCoroutine(FadeRoutine(tracks[index], target * volumeScale));
    }

    private IEnumerator FadeRoutine(AudioSource source, float target)
    {
        while(!Mathf.Approximately(source.volume, target))
        {
            source.volume = Mathf.Lerp(source.volume, target, Time.deltaTime * fadeSpeed);
            yield return null;
        }
        source.volume = target;
    }
    void Update()
    {
        if (Input.GetKeyDown(KeyCode.L))
        {
            OnDrum();
        }
    }
    public void OnDrum()
    {
        // drumMaterialResponder.OnBeat();
        //  if (ParticleBreath.Instance != null)
        // ParticleBreath.Instance.FlashParticles();
        // metallicPulse.TriggerPulse();
        Color color = Random.ColorHSV(
            0f, 1f,      // Hue 全色相
            0.7f, 1f,    // Saturation 高饱和
            0.8f, 1f     // Value 高亮度
        );
        beatLight.BeatFlash(color);
        SceneLightManager4.Instance.OnDrum(color);
    }
    public void FadeOutToSilence(float stepDelay = 0.25f)
    {
        StartCoroutine(FadeOutRoutine(stepDelay));
    }

    private IEnumerator FadeOutRoutine(float stepDelay)
    {
        // 从当前档位逐级降到 0
        while (musicLevel > 0)
        {
            ExitIntense();   // 使用你已有逻辑
            yield return new WaitForSeconds(stepDelay);
        }

        // 最终完全静音（保险）
        for (int i = 0; i < tracks.Length; i++)
        {
            if (tracks[i] != null)
                tracks[i].DOFade(0f, 0.5f);
        }
    }
    public void RestartMusic()
    {
        for (int i = 0; i < tracks.Length; i++)
        {
            if (tracks[i] != null && !tracks[i].isPlaying)
            {
                tracks[i].Play();
            }
        }
        SetMusicLevel(0);
        // musicLevel = 0;
        // ApplyLevel();
    }   
    public void VictoryFinish()
    {
        // 1️⃣ 瞬间升到最高档
        // SetMusicLevel(4);

        // 2️⃣ 稍等一下让玩家爽到
        DOVirtual.DelayedCall(2f, () =>
        {
            for (int i = 0; i < tracks.Length; i++)
            {
                if (tracks[i] != null)
                    // tracks[i].DOFade(0f, 0.5f);
                    tracks[i].Stop();
                    tracks[i].volume = 0f;
                    tracks[i].pitch = 1f;
            }
            RestartMusic();
        });
    }
    public  void SetTheme(Color color)
    {
        SceneLightManager4.Instance.changeColor(color);
    }
}
