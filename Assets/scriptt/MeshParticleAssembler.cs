using UnityEngine;
using System.Collections;
using System.Collections.Generic;

public class MeshParticleCrackFall : MonoBehaviour
{
    [Header("模型及粒子预设")]
    public MeshFilter targetMeshFilter;
    public ParticleSystem particleSystemPrefab;
    public GameObject finalModelPrefab;

    [Header("碎裂参数")]
    public float fallDistanceMin = 1.5f;
    public float fallDistanceMax = 3f;
    public float fallTime = 2f;
    public Color particleColor = Color.cyan;
    public float particleSize = 0.05f;

    private List<Vector3> originalVertices = new List<Vector3>();

    public void StartCrackAndFall()
    {
        if (targetMeshFilter == null || targetMeshFilter.sharedMesh == null)
        {
            Debug.LogError("未设置 MeshFilter 或其 Mesh 为空");
            return;
        }

        Mesh mesh = targetMeshFilter.sharedMesh;
        Vector3[] vertices = mesh.vertices;
        Transform meshTransform = targetMeshFilter.transform;

        originalVertices.Clear();

        foreach (Vector3 v in vertices)
        {
            Vector3 worldPos = meshTransform.TransformPoint(v);
            originalVertices.Add(worldPos);
        }

        StartCoroutine(CrackAndFallEffect());
    }

    IEnumerator CrackAndFallEffect()
    {
        ParticleSystem ps = Instantiate(particleSystemPrefab);
        ps.Stop();

        var main = ps.main;
        main.maxParticles = originalVertices.Count;

        ParticleSystem.Particle[] particles = new ParticleSystem.Particle[originalVertices.Count];
        List<Vector3> fallPositions = new List<Vector3>();

        for (int i = 0; i < originalVertices.Count; i++)
        {
            Vector3 downOffset = Vector3.down * Random.Range(fallDistanceMin, fallDistanceMax);
            Vector3 fallTarget = originalVertices[i] + downOffset + Random.insideUnitSphere * 0.1f;
            fallPositions.Add(fallTarget);

            particles[i].position = originalVertices[i];
            particles[i].startColor = particleColor;
            particles[i].startSize = particleSize;
            particles[i].remainingLifetime = float.MaxValue;
        }

        ps.SetParticles(particles, particles.Length);
        ps.Play();

        float elapsed = 0f;
        while (elapsed < fallTime)
        {
            float t = elapsed / fallTime;
            for (int i = 0; i < particles.Length; i++)
            {
                particles[i].position = Vector3.Lerp(originalVertices[i], fallPositions[i], t);
            }

            ps.SetParticles(particles, particles.Length);
            elapsed += Time.deltaTime;
            yield return null;
        }

        ps.Stop();
        Destroy(ps.gameObject);

        if (finalModelPrefab != null)
        {
            Instantiate(finalModelPrefab, targetMeshFilter.transform.position, targetMeshFilter.transform.rotation);
        }

        Destroy(targetMeshFilter.gameObject);
    }
}
