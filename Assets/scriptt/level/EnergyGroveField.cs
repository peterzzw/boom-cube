// SPDX-License-Identifier: MIT
// Copyright (c) 2026 boom-cube contributors
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 程序化能量树苗林 + 上飘光球。对齐 demo/glowing-energy-leaf，仅第二章使用。
/// </summary>
public class EnergyGroveField : MonoBehaviour
{
    const int PlantCount = 16;
    const int MaxOrbs = 40;
    const float FieldRadius = 5.5f;

    struct Plant
    {
        public Transform root;
        public Transform core;
        public Transform halo;
        public Material coreMat;
        public Material haloMat;
        public Material leafMat;
        public Material stemMat;
        public Material rootMat;
        public float phase;
        public float scale;
        public bool isCenter;
        public Vector3 crownLocal;
    }

    struct Orb
    {
        public Transform t;
        public Material mat;
        public float life;
        public float speed;
        public float rise;
        public float swayAmp;
        public float swayFreq;
        public float swayPhase;
        public float zAmp;
        public float size;
        public int originIdx;
    }

    readonly List<Plant> plants = new List<Plant>(PlantCount);
    readonly List<Vector3> crowns = new List<Vector3>(PlantCount);
    Orb[] orbs;
    Mesh leafMesh;
    Mesh tubeMesh;
    bool built;
    float masterGrow = 1f;

    static Shader glowShader;
    static Shader leafShader;
    static Shader stemShader;

    public void SetMasterGrow(float g) => masterGrow = Mathf.Clamp01(g);

    public void EnsureBuilt()
    {
        if (built) return;
        CacheShaders();
        leafMesh = BuildLeafMesh(36);
        tubeMesh = BuildTubeMesh(8, 10);
        BuildPlants();
        BuildOrbs();
        built = true;
    }

    void CacheShaders()
    {
        if (glowShader == null) glowShader = Shader.Find("BoomCube/EnergyGroveGlow");
        if (leafShader == null) leafShader = Shader.Find("BoomCube/EnergyGroveLeaf");
        if (stemShader == null) stemShader = Shader.Find("BoomCube/EnergyGroveStem");
    }

    void Update()
    {
        if (!built || !isActiveAndEnabled) return;
        float t = Time.time;
        float dt = Time.deltaTime;

        for (int i = 0; i < plants.Count; i++)
        {
            var p = plants[i];
            float breath = 1f + Mathf.Sin(t * 1.35f + p.phase) * 0.045f;
            if (p.core != null)
                p.core.localScale = Vector3.one * (0.16f * breath * masterGrow);
            if (p.halo != null)
                p.halo.localScale = Vector3.one * (0.38f * (1f + Mathf.Sin(t * 1.1f + p.phase) * 0.06f) * masterGrow);
            if (p.coreMat != null)
                p.coreMat.SetFloat("_Opacity", (0.55f + Mathf.Sin(t * 2f + p.phase) * 0.1f) * masterGrow);
            if (p.haloMat != null)
                p.haloMat.SetFloat("_Opacity", 0.28f * masterGrow);
            if (p.leafMat != null)
                p.leafMat.SetFloat("_Grow", masterGrow);
            if (p.stemMat != null)
                p.stemMat.SetFloat("_Grow", masterGrow);
            if (p.rootMat != null)
                p.rootMat.SetFloat("_Grow", masterGrow);

            p.root.localRotation = Quaternion.Euler(
                Mathf.Sin(t * 0.09f + p.phase) * 1.2f,
                Mathf.Sin(t * 0.12f + p.phase) * 3.5f,
                Mathf.Sin(t * 0.09f + p.phase * 0.7f) * 1.1f);
        }

        UpdateOrbs(t, dt);
    }

    void UpdateOrbs(float t, float dt)
    {
        crowns.Clear();
        for (int i = 0; i < plants.Count; i++)
        {
            var p = plants[i];
            if (p.root == null) continue;
            crowns.Add(p.root.TransformPoint(p.crownLocal));
        }
        if (crowns.Count == 0 || orbs == null) return;

        int centerIdx = 0;
        float best = float.MaxValue;
        for (int i = 0; i < crowns.Count; i++)
        {
            Vector3 c = crowns[i];
            float d = c.x * c.x + c.z * c.z;
            if (d < best) { best = d; centerIdx = i; }
        }

        for (int i = 0; i < orbs.Length; i++)
        {
            var o = orbs[i];
            o.life += dt * o.speed;
            if (o.life > 1f)
            {
                RespawnOrb(ref o, centerIdx, false);
                orbs[i] = o;
            }

            if (o.life < 0f)
            {
                if (o.t != null) o.t.gameObject.SetActive(false);
                orbs[i] = o;
                continue;
            }

            if (o.originIdx < 0 || o.originIdx >= crowns.Count)
                o.originIdx = Random.Range(0, crowns.Count);

            Vector3 origin = crowns[o.originIdx];
            float p = o.life;
            float appear = Smooth01(Mathf.InverseLerp(0f, 0.08f, p));
            float fade = 1f - Smooth01(Mathf.InverseLerp(0.58f, 1f, p));
            float op = appear * fade * 0.9f * masterGrow;

            float sway = Mathf.Sin(t * o.swayFreq + o.swayPhase) * o.swayAmp * (0.35f + p);
            float swayZ = Mathf.Cos(t * o.swayFreq * 0.8f + o.swayPhase) * o.zAmp * (0.3f + p);

            o.t.gameObject.SetActive(op > 0.01f);
            o.t.position = new Vector3(origin.x + sway, origin.y + p * o.rise, origin.z + swayZ);
            float breath = 1f + Mathf.Sin(t * 1.8f + o.swayPhase) * 0.07f;
            o.t.localScale = Vector3.one * (o.size * Mathf.Lerp(0.45f, 1.25f, appear) * breath);
            if (o.mat != null)
                o.mat.SetFloat("_Opacity", op);

            orbs[i] = o;
        }
    }

    void RespawnOrb(ref Orb o, int centerIdx, bool stagger)
    {
        // 中间株少冒、慢冒
        bool center;
        if (crowns.Count > 1 && Random.value > 0.1f)
        {
            int idx = Random.Range(0, crowns.Count - 1);
            if (idx >= centerIdx) idx++;
            o.originIdx = idx;
            center = false;
        }
        else
        {
            o.originIdx = centerIdx;
            center = true;
        }

        if (center)
        {
            o.life = stagger ? -Random.Range(0f, 6f) : -(1.8f + Random.Range(0f, 3.5f));
            o.speed = 0.016f + Random.Range(0f, 0.02f);
            o.rise = 2.2f + Random.Range(0f, 2.4f);
            o.size = 0.09f + Random.Range(0f, 0.1f);
        }
        else
        {
            o.life = stagger ? -Random.Range(0f, 2.8f) : 0f;
            o.speed = 0.035f + Random.Range(0f, 0.05f);
            o.rise = 2f + Random.Range(0f, 3f);
            o.size = 0.075f + Random.Range(0f, 0.12f);
        }
        o.swayAmp = 0.18f + Random.Range(0f, 0.38f);
        o.swayFreq = 0.35f + Random.Range(0f, 0.6f);
        o.swayPhase = Random.Range(0f, Mathf.PI * 2f);
        o.zAmp = 0.08f + Random.Range(0f, 0.2f);
    }

    void BuildPlants()
    {
        var rng = new System.Random(9001);
        var positions = new List<Vector3> { Vector3.zero };
        for (int ring = 1; ring <= 3; ring++)
        {
            int n = ring == 1 ? 5 : ring == 2 ? 7 : 5;
            float rr = FieldRadius * 0.3f * ring;
            for (int i = 0; i < n; i++)
            {
                float a = (i / (float)n) * Mathf.PI * 2f + (float)rng.NextDouble() * 0.55f + ring * 0.55f;
                float j = ((float)rng.NextDouble() - 0.5f) * rr * 0.42f;
                positions.Add(new Vector3(Mathf.Cos(a) * (rr + j), 0f, Mathf.Sin(a) * (rr + j)));
            }
        }

        int count = Mathf.Min(PlantCount, positions.Count);
        for (int i = 0; i < count; i++)
        {
            bool simple = i != 0;
            float sc = i == 0 ? 0.95f : (0.38f + (float)rng.NextDouble() * 0.42f);
            plants.Add(CreatePlant(positions[i], sc, 1200 + i * 97, simple, i == 0));
        }
    }

    Plant CreatePlant(Vector3 pos, float scale, int seed, bool simple, bool isCenter)
    {
        var rng = new System.Random(seed);
        var plantGo = new GameObject(isCenter ? "EnergyPlant_Center" : "EnergyPlant");
        plantGo.transform.SetParent(transform, false);
        plantGo.transform.localPosition = pos;
        plantGo.transform.localScale = Vector3.one * scale;

        Vector3 crown = new Vector3(0f, 0.28f, 0f);

        var stemMat = MakeStemMat(new Color(0.78f, 1f, 0.48f), 1f);
        var rootMat = MakeStemMat(new Color(0.78f, 1f, 0.48f), 0.95f);
        var leafMat = MakeLeafMat(rng);

        // Core + halo
        var coreMat = MakeGlowMat(new Color(0.94f, 1f, 0.75f), 0.9f);
        var haloMat = MakeGlowMat(new Color(0.53f, 1f, 0.6f), 0.22f);
        var core = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        core.name = "Core";
        DestroyCollider(core);
        core.transform.SetParent(plantGo.transform, false);
        core.transform.localPosition = crown;
        core.transform.localScale = Vector3.one * 0.16f;
        core.GetComponent<MeshRenderer>().sharedMaterial = coreMat;
        core.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        core.GetComponent<MeshRenderer>().receiveShadows = false;

        var halo = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        halo.name = "Halo";
        DestroyCollider(halo);
        halo.transform.SetParent(plantGo.transform, false);
        halo.transform.localPosition = crown;
        halo.transform.localScale = Vector3.one * 0.38f;
        halo.GetComponent<MeshRenderer>().sharedMaterial = haloMat;
        halo.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        halo.GetComponent<MeshRenderer>().receiveShadows = false;

        // Main stem
        AddTube(plantGo.transform, new Vector3(0f, -0.08f, 0f), crown + new Vector3(0f, -0.02f, 0f), 0.018f, 0.01f, stemMat);

        // Leaves
        int leafN = simple ? 4 : 6;
        float[] yaws = { 0.2f, 1.4f, 2.55f, 3.85f, 5.1f, 5.95f };
        float[] pitches = { -0.4f, -0.38f, -0.36f, -0.4f, -0.34f, -0.62f };
        float[] scales = { 1.28f, 1.22f, 1.18f, 1.25f, 1.1f, 0.95f };
        float[] radials = { 0.18f, 0.2f, 0.19f, 0.21f, 0.17f, 0.08f };
        for (int i = 0; i < leafN; i++)
        {
            float yaw = yaws[i];
            Vector3 basePos = new Vector3(Mathf.Sin(yaw) * radials[i], crown.y + 0.02f, Mathf.Cos(yaw) * radials[i]);
            var leafGo = new GameObject("Leaf");
            leafGo.transform.SetParent(plantGo.transform, false);
            leafGo.transform.localPosition = basePos;
            float ls = scales[i];
            leafGo.transform.localScale = new Vector3(ls * 0.92f, ls * 1.2f, ls);

            Vector3 tipDir = new Vector3(Mathf.Sin(yaw) * 0.95f, 0.75f, Mathf.Cos(yaw) * 0.95f).normalized;
            leafGo.transform.localRotation = Quaternion.FromToRotation(Vector3.up, tipDir)
                * Quaternion.Euler(pitches[i] * Mathf.Rad2Deg * 0.2f, 0f, 0f);

            var mf = leafGo.AddComponent<MeshFilter>();
            mf.sharedMesh = leafMesh;
            var mr = leafGo.AddComponent<MeshRenderer>();
            mr.sharedMaterial = leafMat;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;

            AddTube(plantGo.transform, crown, basePos, 0.0055f, 0.0022f, stemMat);
        }

        // Roots
        int nPrimary = simple ? 4 : 6;
        Vector3 rootOrigin = new Vector3(0f, -0.05f, 0f);
        for (int i = 0; i < nPrimary; i++)
        {
            float a = i / (float)nPrimary * Mathf.PI * 2f + (float)rng.NextDouble() * 0.4f;
            Vector3 dir = new Vector3(Mathf.Cos(a) * 0.45f, -0.85f - (float)rng.NextDouble() * 0.15f, Mathf.Sin(a) * 0.45f).normalized;
            float len = (simple ? 0.4f : 0.55f) + (float)rng.NextDouble() * 0.4f;
            Vector3 tip = rootOrigin + dir * len;
            AddTube(plantGo.transform, rootOrigin, tip, 0.012f, 0.004f, rootMat);

            if (!simple)
            {
                Vector3 mid = Vector3.Lerp(rootOrigin, tip, 0.55f);
                Vector3 fork = (dir + new Vector3((float)rng.NextDouble() - 0.5f, -0.2f, (float)rng.NextDouble() - 0.5f)).normalized;
                AddTube(plantGo.transform, mid, mid + fork * (len * 0.45f), 0.006f, 0.0025f, rootMat);
            }
        }

        return new Plant
        {
            root = plantGo.transform,
            core = core.transform,
            halo = halo.transform,
            coreMat = coreMat,
            haloMat = haloMat,
            leafMat = leafMat,
            stemMat = stemMat,
            rootMat = rootMat,
            phase = (float)rng.NextDouble() * Mathf.PI * 2f,
            scale = scale,
            isCenter = isCenter,
            crownLocal = crown,
        };
    }

    void BuildOrbs()
    {
        orbs = new Orb[MaxOrbs];
        var orbRoot = new GameObject("FloatOrbs").transform;
        orbRoot.SetParent(transform, false);

        for (int i = 0; i < MaxOrbs; i++)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.name = "Orb";
            DestroyCollider(go);
            go.transform.SetParent(orbRoot, false);
            go.SetActive(false);
            var mat = MakeGlowMat(new Color(0.92f, 1f, 0.82f), 0f);
            var mr = go.GetComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;

            orbs[i] = new Orb
            {
                t = go.transform,
                mat = mat,
                life = -Random.Range(0f, 2.5f),
                speed = 0.04f,
                rise = 2f,
                size = 0.08f,
                originIdx = 0,
            };
        }

        // Stagger after plants exist
        int centerIdx = 0;
        for (int i = 0; i < orbs.Length; i++)
        {
            var o = orbs[i];
            RespawnOrb(ref o, centerIdx, true);
            orbs[i] = o;
        }
    }

    void AddTube(Transform parent, Vector3 a, Vector3 b, float r0, float r1, Material mat)
    {
        var go = new GameObject("Tube");
        go.transform.SetParent(parent, false);
        Vector3 mid = (a + b) * 0.5f;
        Vector3 dir = b - a;
        float len = dir.magnitude;
        if (len < 1e-4f) return;
        go.transform.localPosition = mid;
        go.transform.localRotation = Quaternion.FromToRotation(Vector3.up, dir.normalized);
        float r = (r0 + r1) * 0.5f;
        go.transform.localScale = new Vector3(r * 2f, len * 0.5f, r * 2f);

        var mf = go.AddComponent<MeshFilter>();
        mf.sharedMesh = tubeMesh;
        var mr = go.AddComponent<MeshRenderer>();
        mr.sharedMaterial = mat;
        mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        mr.receiveShadows = false;
    }

    Material MakeGlowMat(Color c, float opacity)
    {
        var m = new Material(glowShader != null ? glowShader : Shader.Find("Sprites/Default"));
        m.SetColor("_Color", c);
        m.SetFloat("_Opacity", opacity);
        m.renderQueue = 3100;
        return m;
    }

    Material MakeStemMat(Color c, float brightness)
    {
        var m = new Material(stemShader != null ? stemShader : Shader.Find("Sprites/Default"));
        m.SetColor("_Color", c);
        m.SetFloat("_Brightness", brightness);
        m.SetFloat("_Grow", 1f);
        m.renderQueue = 3000;
        return m;
    }

    Material MakeLeafMat(System.Random rng)
    {
        var m = new Material(leafShader != null ? leafShader : Shader.Find("Sprites/Default"));
        m.SetColor("_Color", new Color(0.24f, 1f, 0.53f));
        m.SetColor("_Vein", new Color(0.85f, 1f, 0.9f));
        m.SetFloat("_Brightness", 1f);
        m.SetFloat("_Grow", 1f);
        m.SetFloat("_Phase", (float)rng.NextDouble() * 10f);
        m.SetFloat("_Bend", ((float)rng.NextDouble() - 0.35f) * 1.15f);
        m.SetFloat("_Curl", 0.25f + (float)rng.NextDouble() * 0.55f);
        m.SetFloat("_Flutter", 0.12f + (float)rng.NextDouble() * 0.22f);
        m.renderQueue = 3050;
        return m;
    }

    static void DestroyCollider(GameObject go)
    {
        var col = go.GetComponent<Collider>();
        if (col != null)
            Object.Destroy(col);
    }

    static float Smooth01(float x)
    {
        x = Mathf.Clamp01(x);
        return x * x * (3f - 2f * x);
    }

    static Mesh BuildTubeMesh(int sides, int segments)
    {
        var mesh = new Mesh { name = "EnergyGroveTube" };
        int vertCount = (segments + 1) * (sides + 1);
        var verts = new Vector3[vertCount];
        var uvs = new Vector2[vertCount];
        var tris = new int[segments * sides * 6];
        int vi = 0;
        for (int y = 0; y <= segments; y++)
        {
            float v = y / (float)segments;
            float py = Mathf.Lerp(-1f, 1f, v);
            for (int x = 0; x <= sides; x++)
            {
                float u = x / (float)sides;
                float ang = u * Mathf.PI * 2f;
                verts[vi] = new Vector3(Mathf.Cos(ang), py, Mathf.Sin(ang));
                uvs[vi] = new Vector2(u, v);
                vi++;
            }
        }
        int ti = 0;
        for (int y = 0; y < segments; y++)
        {
            for (int x = 0; x < sides; x++)
            {
                int i0 = y * (sides + 1) + x;
                int i1 = i0 + 1;
                int i2 = i0 + (sides + 1);
                int i3 = i2 + 1;
                tris[ti++] = i0; tris[ti++] = i2; tris[ti++] = i1;
                tris[ti++] = i1; tris[ti++] = i2; tris[ti++] = i3;
            }
        }
        mesh.vertices = verts;
        mesh.uv = uvs;
        mesh.triangles = tris;
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        return mesh;
    }

    static Mesh BuildLeafMesh(int segments)
    {
        // Approximate leaf silhouette as a flat mesh (tip +Y)
        var mesh = new Mesh { name = "EnergyGroveLeaf" };
        int rings = Mathf.Max(8, segments / 4);
        int spokes = Mathf.Max(10, segments / 3);
        var verts = new List<Vector3>();
        var uvs = new List<Vector2>();
        var tris = new List<int>();

        // Parametric leaf: x width from taper, y from 0..1
        for (int iy = 0; iy <= rings; iy++)
        {
            float v = iy / (float)rings;
            float tip = v * 2f - 1f;
            float taper = Mathf.Pow(Mathf.Clamp01(1f - tip * 0.5f), 0.9f);
            float halfW = 0.42f * taper * (0.5f + 0.5f * Mathf.Sqrt(Mathf.Max(0f, 1f - tip * tip * 0.28f)));
            for (int ix = 0; ix <= spokes; ix++)
            {
                float u = ix / (float)spokes;
                float x = Mathf.Lerp(-halfW, halfW, u);
                float y = v;
                float curl = Mathf.Sin(v * Mathf.PI) * (u - 0.5f) * 0.08f;
                verts.Add(new Vector3(x, y, curl));
                uvs.Add(new Vector2(u, v));
            }
        }
        for (int iy = 0; iy < rings; iy++)
        {
            for (int ix = 0; ix < spokes; ix++)
            {
                int i0 = iy * (spokes + 1) + ix;
                int i1 = i0 + 1;
                int i2 = i0 + (spokes + 1);
                int i3 = i2 + 1;
                tris.Add(i0); tris.Add(i2); tris.Add(i1);
                tris.Add(i1); tris.Add(i2); tris.Add(i3);
            }
        }
        mesh.SetVertices(verts);
        mesh.SetUVs(0, uvs);
        mesh.SetTriangles(tris, 0);
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        return mesh;
    }
}
