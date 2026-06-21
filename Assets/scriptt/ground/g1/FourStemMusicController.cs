using UnityEngine;
using System.Collections;
using DG.Tweening;

public class FourStemMusicController : MonoBehaviour,IAtmosphereController
{
    public static FourStemMusicController Instance;
    public DrumMaterialResponder drumMaterialResponder;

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

    [Header("当前档位")]
    public int musicLevel = 0; // 0~4

    private Coroutine[] fadeRoutines = new Coroutine[4];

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
    //========================= 动态加载关卡音轨 =========================//
    /// <summary>
    /// 根据关卡ID加载四条音轨，缺少的音频用空音频占位
    /// </summary>
    public void LoadLevelTracks(int levelID)
    {
        string[] paths = new string[4] {
            $"Music/Level_{levelID}/Voice_Audio", // track0 人声
            $"Music/Level_{levelID}/Bass_Audio",  // track1 贝斯
            $"Music/Level_{levelID}/Drums_Audio", // track2 鼓
            $"Music/Level_{levelID}/Other_Audio"  // track3 其他
        };

        for(int i=0;i<4;i++)
        {
            AudioClip clip = Resources.Load<AudioClip>(paths[i]);
            if(clip == null)
            {
                // 如果没有音频，创建空音频占位
                clip = AudioClip.Create($"Empty{i}", 1, 1, 44100, false);
                Debug.LogWarning($"音轨{i}未找到，使用空音频占位: {paths[i]}");
            }
            Debug.LogWarning($"音轨{88888}未找到，使用空音频占位: {7868787878}");
            if(tracks[i] == null)
                tracks[i] = gameObject.AddComponent<AudioSource>();

            tracks[i].clip = clip;
            tracks[i].loop = true;
            tracks[i].playOnAwake = false;
            tracks[i].volume = 0f;

            if(!tracks[i].isPlaying)
                tracks[i].Play();
        }
        ParticleBreath.Instance.SetParticles(0);
        BeatAnalyzer.Instance.SetMusicSource(tracks[2]);
        // 设置初始档位
        musicLevel = 0;
        ApplyLevel();
    }

    //========================= 档位控制 =========================//
    public void EnterIntense()
    {
        musicLevel = Mathf.Clamp(musicLevel + 1, 0, 4);
        ApplyLevel();
        SceneLightManager1.Instance.EnterIntense();
    }

    public void ExitIntense()
    {
        musicLevel = Mathf.Clamp(musicLevel - 1, 0, 4);
        ApplyLevel();
        SceneLightManager1.Instance.ExitIntense();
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
            SceneLightManager1.Instance.EnterIntense();
        }

        // 降档
        while(musicLevel > targetLevel)
        {
            musicLevel--;
            ApplyLevel();
            SceneLightManager1.Instance.ExitIntense();
        }
    }

    //========================= 核心淡入淡出 =========================//
    private void ApplyLevel()
    {
        for(int i=0;i<4;i++)
        {
            FadeTrack(i, levelVolumes[musicLevel,i]);
        }
    }

    private void FadeTrack(int index, float target)
    {
        if(tracks[index] == null) return;

        if(fadeRoutines[index] != null)
            StopCoroutine(fadeRoutines[index]);

        fadeRoutines[index] = StartCoroutine(FadeRoutine(tracks[index], target));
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
    public void OnDrum()
    {
        drumMaterialResponder.OnBeat();
        //  if (ParticleBreath.Instance != null)
        // ParticleBreath.Instance.FlashParticles();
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

        musicLevel = 0;
        ApplyLevel();
    }
    public void VictoryFinish()
    {
        // 1️⃣ 瞬间升到最高档
        // SetMusicLevel(4);

        // 2️⃣ 稍等一下让玩家爽到
        DOVirtual.DelayedCall(0.5f, () =>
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
    public void SetTheme(Color color)
    {
        
    }
}
