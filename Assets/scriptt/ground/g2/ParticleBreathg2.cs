using UnityEngine;

[RequireComponent(typeof(ParticleSystem))]
public class ParticleBreathg2 : MonoBehaviour
{
    public Material particleMaterial;
    [Header("粒子数量")]
    public int particleCount = 150;

    [Header("生成范围（世界 or 本地）")]
    public Vector3 rangeMin = new Vector3(-25, 0, -25);
    public Vector3 rangeMax = new Vector3(25, 0, 25);

    [Header("核心区（不生成粒子）")]
    public float coreHalfWidth = 7f;
    public float coreHalfDepth = 7f;

    [Header("圆形边缘衰减")]
    public float fadeRadius = 25f;
    [Range(0f, 1f)]
    public float edgeSoftness = 0.5f;

    [Header("呼吸效果")]
    public float breathSpeed = 1.2f;
    public float sizeAmplitude = 0.25f;

    [Header("随机大小")]
    public float minSize = 0.06f;
    public float maxSize = 0.14f;

    [Header("是否使用本地坐标")]
    public bool useLocalSpace = true;

    ParticleSystem ps;
    ParticleSystem.Particle[] particles;
    float[] particlePhases; // 每个粒子独立呼吸的相位
    Vector3 center;

    void Awake()
    {
        ps = GetComponent<ParticleSystem>();

        var main = ps.main;
        main.simulationSpace = useLocalSpace
            ? ParticleSystemSimulationSpace.Local
            : ParticleSystemSimulationSpace.World;

        particles = new ParticleSystem.Particle[particleCount];
        particlePhases = new float[particleCount];
        particleMaterial.renderQueue = 3000;
    }

    void Start()
    {
        center = useLocalSpace ? Vector3.zero : transform.position;
        InitParticles();
    }

    void InitParticles()
    {
        for (int i = 0; i < particleCount; i++)
        {
            Vector3 pos;
            float weight = 0f; // 初始化，避免 CS0165

            // 循环随机，直到满足“在外围”
            do
            {
                pos = new Vector3(
                    Random.Range(rangeMin.x, rangeMax.x),
                    Random.Range(rangeMin.y, rangeMax.y),
                    Random.Range(rangeMin.z, rangeMax.z)
                );

                // 中央核心区直接丢弃
                if (IsInsideCoreArea(pos))
                    continue;

                float dist = Vector3.Distance(
                    new Vector3(pos.x, center.y, pos.z),
                    new Vector3(center.x, center.y, center.z)
                );

                float t = Mathf.Clamp01(1f - dist / fadeRadius);
                weight = Mathf.Pow(t, Mathf.Lerp(1f, 3f, edgeSoftness));

            } while (Random.value > weight);

            float size = Random.Range(minSize, maxSize);

            particles[i] = new ParticleSystem.Particle
            {
                position = pos,
                startSize = size,
                startColor = Color.white,
                remainingLifetime = float.MaxValue,
                startLifetime = float.MaxValue
            };

            particlePhases[i] = Random.Range(0f, Mathf.PI * 2f); // 每个粒子的随机相位
        }

        ps.SetParticles(particles, particles.Length);
    }

    void Update()
    {
        for (int i = 0; i < particles.Length; i++)
        {
            float baseSize = particles[i].startSize;
            float breath = Mathf.Sin(Time.time * breathSpeed + particlePhases[i]) * sizeAmplitude;
            particles[i].startSize = Mathf.Max(0.01f, baseSize + breath);
        }

        ps.SetParticles(particles, particles.Length);
    }

    // ======================
    // 核心区判断
    // ======================
    bool IsInsideCoreArea(Vector3 pos)
    {
        return
            pos.x > -coreHalfWidth &&
            pos.x < coreHalfWidth &&
            pos.z > -coreHalfDepth &&
            pos.z < coreHalfDepth;
    }
}
