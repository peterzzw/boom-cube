using UnityEngine;

[RequireComponent(typeof(ParticleSystem))]
public class ParticleBreath : MonoBehaviour
{
    public static ParticleBreath Instance;

    [Header("呼吸控制")]
    public float breathPeriod = 2f;     // 呼吸周期
    public float minSize = 0.8f;        // 最小尺寸
    public float maxSize = 1.2f;        // 最大尺寸

    [Header("粒子数量")]
    [Range(0, 1000)]
    public int particleCount = 50;

    [Header("Box 生成范围")]
    public Vector3 rangeMin = new Vector3(-20, -0.3f, -20);
    public Vector3 rangeMax = new Vector3(20, 0.1f, 20);

    [Header("圆形衰减")]
    public float fadeRadius = 12f;           // 衰减半径
    [Range(0f, 1f)]
    public float edgeSoftness = 0.6f;         // 边缘柔化
    public Vector3 centerOffset = Vector3.zero;

    private ParticleSystem ps;
    private ParticleSystem.Particle[] particles;
    private float[] phases;

    private float timer;
    private int lastCount;

    private void Awake()
    {
        // 单例处理
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
    }

    void Start()
    {
        ps = GetComponent<ParticleSystem>();

        var main = ps.main;
        main.startLifetime = Mathf.Infinity;
        main.maxParticles = 1000;
        main.simulationSpace = ParticleSystemSimulationSpace.Local;

        particles = new ParticleSystem.Particle[main.maxParticles];
        phases = new float[main.maxParticles];

        if (!ps.isPlaying)
            ps.Play();
    }

    void Update()
    {
        timer += Time.deltaTime;

        int count = ps.GetParticles(particles);

        // === 新增粒子（只在数量增加时生成） ===
        if (particleCount > lastCount)
        {
            for (int i = lastCount; i < particleCount; i++)
            {
                Vector3 center = (rangeMin + rangeMax) * 0.5f + centerOffset;
                Vector3 pos;
                float weight;

                do
                {
                    pos = new Vector3(
                        Random.Range(rangeMin.x, rangeMax.x),
                        Random.Range(rangeMin.y, rangeMax.y),
                        Random.Range(rangeMin.z, rangeMax.z)
                    );

                    float dist = Vector3.Distance(
                        new Vector3(pos.x, center.y, pos.z),
                        new Vector3(center.x, center.y, center.z)
                    );

                    float t = Mathf.Clamp01(1f - dist / fadeRadius);
                    weight = Mathf.Pow(t, Mathf.Lerp(1f, 3f, edgeSoftness));
                }
                while (Random.value > weight);

                particles[i].position = pos;
                particles[i].startSize = minSize;
                particles[i].remainingLifetime = Mathf.Infinity;
                particles[i].startLifetime = Mathf.Infinity;

                phases[i] = Random.Range(0f, Mathf.PI * 2f);
            }
        }

        // === 呼吸（仅改变尺寸） ===
        count = Mathf.Min(particleCount, particles.Length);
        for (int i = 0; i < count; i++)
        {
            float t = Mathf.Sin(timer / breathPeriod * Mathf.PI * 2f + phases[i]);
            t = t * 0.5f + 0.5f;
            particles[i].startSize = Mathf.Lerp(minSize, maxSize, t);
        }

        ps.SetParticles(particles, count);
        lastCount = particleCount;
    }

    /// <summary>
    /// 外部方法：增加粒子数量
    /// </summary>
    /// <param name="amount">增加的数量</param>
    public void AddParticles(int amount)
    {
        particleCount = Mathf.Clamp(particleCount + amount, 0, 1000);
    }

    /// <summary>
    /// 外部方法：设置粒子数量
    /// </summary>
    public void SetParticles(int count)
    {
        particleCount = Mathf.Clamp(count, 0, 1000);
    }
}
