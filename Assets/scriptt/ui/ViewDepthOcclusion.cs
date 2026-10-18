// SPDX-License-Identifier: MIT
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// 俯仰 = 0° 时：下落列所在相机等距竖切不透明；更近 / 更远的块半透明。
/// 消行过程沿用下落深度带，镜头更近的排保持半透明，其它排透明度不变。
/// 第 2 关打开的前排以外整排隐藏。转镜头时每帧跟着相机前向重算。
/// </summary>
public class ViewDepthOcclusion : MonoBehaviour
{
    const float FadeAlpha = 0.32f;
    const float FadeSeconds = 0.15f;
    const float DepthPad = 0.55f;
    const float OpaqueEps = 0.99f;
    const float GlowBright = 1.28f;
    const float GlowWhiteMix = 0.14f;
    const float GlowEmission = 1.85f;
    public const string FaceFrameRootName = "ViewDepthFaceFrame";

    static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
    static readonly int ColorId = Shader.PropertyToID("_Color");
    static readonly int EmissionId = Shader.PropertyToID("_EmissionColor");
    static readonly MaterialPropertyBlock Mpb = new MaterialPropertyBlock();
    static readonly HashSet<GameObject> Skip = new HashSet<GameObject>();
    static readonly HashSet<GameObject> Applied = new HashSet<GameObject>();
    static readonly HashSet<GameObject> MergeOver10Keep = new HashSet<GameObject>();
    static bool mergeOver10Hold;
    static readonly HashSet<GameObject> Clearing = new HashSet<GameObject>();
    static readonly HashSet<int> ClearingDepthCoords = new HashSet<int>();
    static bool clearAlongZ = true;
    static float lastBandMin;
    static float lastBandMax;
    static bool haveLastBand;
    static float clearBandMin;
    static float clearBandMax;
    static bool haveClearBand;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Bootstrap()
    {
        if (FindObjectOfType<ViewDepthOcclusion>() != null)
            return;
        var go = new GameObject(nameof(ViewDepthOcclusion));
        DontDestroyOnLoad(go);
        go.AddComponent<ViewDepthOcclusion>();
    }

    public static void ClearFromBlock(Transform blockRoot)
    {
        if (blockRoot == null) return;
        ViewDepthFadeState state = blockRoot.GetComponent<ViewDepthFadeState>();
        if (state == null)
        {
            RestoreHiddenRenderers(blockRoot);
            return;
        }
        state.SetFrontHidden(false);
        state.current = 1f;
        state.Apply(1f, forceOpaque: true, glowT: 0f);
        RestoreHiddenRenderers(blockRoot);
    }

    public static void BeginMergeOver10Hold(IList<GameObject> keep)
    {
        mergeOver10Hold = true;
        MergeOver10Keep.Clear();
        if (keep == null)
            return;
        for (int i = 0; i < keep.Count; i++)
        {
            if (keep[i] != null)
                MergeOver10Keep.Add(keep[i]);
        }
    }

    public static void EndMergeOver10Hold()
    {
        mergeOver10Hold = false;
        MergeOver10Keep.Clear();
        PlayerController pc = PlayerController.Instance;
        if (pc == null)
            return;
        SnapListOpaque(pc.blocks);
        SnapListOpaque(pc.clones);
        SnapListOpaque(pc.clonesFront);
        if (PlayerController.AllBlocks != null)
        {
            foreach (GameObject b in PlayerController.AllBlocks)
                SnapOpaque(b);
        }
    }

    static void SnapListOpaque(IList<GameObject> list)
    {
        if (list == null)
            return;
        for (int i = 0; i < list.Count; i++)
            SnapOpaque(list[i]);
    }

    public static void InvalidateFade(Transform blockRoot)
    {
        if (blockRoot == null) return;
        ViewDepthFadeState state = blockRoot.GetComponent<ViewDepthFadeState>();
        if (state == null) return;
        state.InvalidateAfterRecolor();
    }

    /// <summary>每一消（含连消每一步）记下当前这一排的格子坐标，消行动画里整面墙都不隐藏。</summary>
    public static void NotifyClearing(IList<GameObject> blocks)
    {
        Clearing.Clear();
        ClearingDepthCoords.Clear();
        haveClearBand = false;
        if (blocks == null) return;
        Camera cam = Camera.main;
        PlayerController pc = PlayerController.Instance;
        bool flat = pc != null && pc.IsFlatViewPitch();
        if (cam != null)
            clearAlongZ = DepthAxisIsZ(cam);
        bool any = false;
        float minD = 0f;
        float maxD = 0f;
        for (int i = 0; i < blocks.Count; i++)
        {
            GameObject b = blocks[i];
            if (b == null) continue;
            Clearing.Add(b);
            ClearingDepthCoords.Add(GridDepthCoord(b.transform.position, clearAlongZ));
            if (!flat || cam == null) continue;
            float d = PlanarCamDepth(cam, b.transform.position);
            if (!any)
            {
                minD = maxD = d;
                any = true;
            }
            else
            {
                if (d < minD) minD = d;
                if (d > maxD) maxD = d;
            }
        }
        if (!flat || !any) return;
        clearBandMin = minD - DepthPad;
        clearBandMax = maxD + DepthPad;
        haveClearBand = true;
        lastBandMin = clearBandMin;
        lastBandMax = clearBandMax;
        haveLastBand = true;
    }

    public static void EndClearing()
    {
        Clearing.Clear();
        ClearingDepthCoords.Clear();
        haveClearBand = false;
    }

    static void RestoreHiddenRenderers(Transform blockRoot)
    {
        if (blockRoot == null) return;
        Renderer[] rs = blockRoot.GetComponentsInChildren<Renderer>(true);
        for (int i = 0; i < rs.Length; i++)
        {
            Renderer r = rs[i];
            if (r == null || r is ParticleSystemRenderer || r is TrailRenderer)
                continue;
            r.forceRenderingOff = false;
        }
        Renderer[] visual = GameUtils.GetBlockVisualRenderers(blockRoot);
        for (int i = 0; i < visual.Length; i++)
        {
            Renderer r = visual[i];
            if (r == null || r is ParticleSystemRenderer || r is TrailRenderer)
                continue;
            r.enabled = true;
            r.forceRenderingOff = false;
        }
    }

    void LateUpdate()
    {
        PlayerController pc = PlayerController.Instance;
        if (pc == null) return;

        Camera cam = Camera.main;
        if (cam == null) return;

        bool fadeOn = pc.IsFlatViewPitch();
        float minDepth = 0f;
        float maxDepth = 0f;
        bool haveBand = false;
        if (fadeOn && TryGetClearingDepthBand(cam, out minDepth, out maxDepth))
        {
            haveBand = true;
            lastBandMin = minDepth;
            lastBandMax = maxDepth;
            haveLastBand = true;
        }
        else if (fadeOn && haveClearBand)
        {
            minDepth = clearBandMin;
            maxDepth = clearBandMax;
            haveBand = true;
        }
        else
        {
            haveBand = fadeOn && TryGetFallingDepthBand(pc, cam, out minDepth, out maxDepth);
            if (haveBand)
            {
                lastBandMin = minDepth;
                lastBandMax = maxDepth;
                haveLastBand = true;
            }
            else if (fadeOn && haveLastBand)
            {
                minDepth = lastBandMin;
                maxDepth = lastBandMax;
                haveBand = true;
            }
            else if (!fadeOn)
                haveLastBand = false;
        }

        float visMin = 0f;
        float visMax = 0f;
        bool haveVisible = Level2StageReveal.TryGetVisibleDepthBand(cam, out visMin, out visMax);

        FillSkip(pc);
        Applied.Clear();

        float step = Time.unscaledDeltaTime / FadeSeconds;
        ApplyToList(pc.blocks, fadeOn, haveBand, minDepth, maxDepth, haveVisible, visMin, visMax, cam, step);
        ApplyToSet(PlayerController.AllBlocks, fadeOn, haveBand, minDepth, maxDepth, haveVisible, visMin, visMax, cam, step);
    }

    void ApplyToList(
        List<GameObject> list,
        bool fadeOn,
        bool haveBand, float minDepth, float maxDepth,
        bool haveVisible, float visMin, float visMax,
        Camera cam, float step)
    {
        if (list == null) return;
        for (int i = 0; i < list.Count; i++)
            ApplyOne(list[i], fadeOn, haveBand, minDepth, maxDepth, haveVisible, visMin, visMax, cam, step);
    }

    void ApplyToSet(
        HashSet<GameObject> set,
        bool fadeOn,
        bool haveBand, float minDepth, float maxDepth,
        bool haveVisible, float visMin, float visMax,
        Camera cam, float step)
    {
        if (set == null) return;
        foreach (GameObject block in set)
            ApplyOne(block, fadeOn, haveBand, minDepth, maxDepth, haveVisible, visMin, visMax, cam, step);
    }

    void ApplyOne(
        GameObject block,
        bool fadeOn,
        bool haveBand, float minDepth, float maxDepth,
        bool haveVisible, float visMin, float visMax,
        Camera cam, float step)
    {
        if (block == null || !block.activeInHierarchy) return;
        if (!Applied.Add(block))
            return;
        if (mergeOver10Hold && MergeOver10Keep.Contains(block))
        {
            SnapOpaque(block, fadeOn);
            SyncFaceDecalsForPitch(block, fadeOn);
            return;
        }
        if (mergeOver10Hold)
        {
            ViewDepthFadeState hold = block.GetComponent<ViewDepthFadeState>();
            if (hold == null)
                hold = block.AddComponent<ViewDepthFadeState>();
            hold.SetFrontHidden(true);
            hold.current = 0f;
            return;
        }
        if (Skip.Contains(block))
        {
            SnapOpaque(block, fadeOn);
            SyncFaceDecalsForPitch(block, fadeOn);
            return;
        }

        float target = 1f;
        bool hideFront = false;
        bool onClearWall = Clearing.Contains(block)
            || (ClearingDepthCoords.Count > 0
                && ClearingDepthCoords.Contains(GridDepthCoord(block.transform.position, clearAlongZ)));
        bool inPlayBand = false;
        if (haveBand || haveVisible)
        {
            float d = PlanarCamDepth(cam, block.transform.position);
            inPlayBand = haveBand && d >= minDepth && d <= maxDepth;
            if (onClearWall || (ClearingDepthCoords.Count > 0 && inPlayBand))
            {
                hideFront = false;
                target = 1f;
                onClearWall = true;
            }
            else if (haveVisible && d > visMax && !Level2StageReveal.IsVisiblePlayRow(block.transform.position, cam))
                hideFront = true;
            else if (haveBand && d < minDepth)
                target = FadeAlpha;
            else if (haveVisible && d < visMin)
                target = FadeAlpha;
            else if (haveBand && d > maxDepth)
                target = FadeAlpha;
        }
        else if (onClearWall)
        {
            hideFront = false;
            target = 1f;
        }

        ViewDepthFadeState state = block.GetComponent<ViewDepthFadeState>();
        if (state == null)
            state = block.AddComponent<ViewDepthFadeState>();
        state.SetFrontHidden(hideFront);
        if (hideFront)
        {
            state.current = 0f;
            SyncFaceDecalsForPitch(block, fadeOn);
            return;
        }

        if (onClearWall)
        {
            state.current = 1f;
            state.Apply(1f, forceOpaque: true, glowT: 0f, fadeOn: fadeOn);
            SyncFaceDecalsForPitch(block, fadeOn);
            return;
        }

        state.current = Mathf.MoveTowards(state.current, target, step);
        float glowT = 0f;
        if (haveBand && target >= OpaqueEps)
            glowT = Mathf.InverseLerp(FadeAlpha, 1f, state.current);
        state.Apply(state.current, forceOpaque: state.current >= OpaqueEps && target >= OpaqueEps, glowT, fadeOn);
        SyncFaceDecalsForPitch(block, fadeOn);
    }

    static void SyncFaceDecalsForPitch(GameObject block, bool fadeOn)
    {
        if (block == null) return;
        bool chainGlow = GameUtils.FindDirectChild(block.transform, ChainClearFace.GlowName) != null;
        ViewDepthFadeState state = block.GetComponent<ViewDepthFadeState>();
        if (state != null && state.decalSynced && state.lastDecalFadeOn == fadeOn && state.lastDecalChain == chainGlow)
        {
            if (fadeOn && !chainGlow)
                BlockFaceDigit.ShowForFlatView(block);
            return;
        }
        if (state != null)
        {
            state.decalSynced = true;
            state.lastDecalFadeOn = fadeOn;
            state.lastDecalChain = chainGlow;
        }
        if (fadeOn || chainGlow)
            GameUtils.HideFaceDecals(block.transform);
        else
            GameUtils.RevealFaceDecals(block.transform);
        if (fadeOn && !chainGlow)
            BlockFaceDigit.ShowForFlatView(block);
    }

    static void SnapOpaque(GameObject block, bool fadeOn = false)
    {
        if (block == null) return;
        ViewDepthFadeState state = block.GetComponent<ViewDepthFadeState>();
        if (state == null)
        {
            RestoreHiddenRenderers(block.transform);
            return;
        }
        bool wasHidden = state.FrontHidden;
        state.SetFrontHidden(false);
        if (wasHidden)
            RestoreHiddenRenderers(block.transform);
        if (state.current >= OpaqueEps && !state.transparentMode && state.glowT <= 0.01f)
        {
            state.Apply(1f, forceOpaque: true, glowT: 0f, fadeOn: fadeOn);
            return;
        }
        state.current = 1f;
        state.Apply(1f, forceOpaque: true, glowT: 0f, fadeOn: fadeOn);
    }

    static void FillSkip(PlayerController pc)
    {
        Skip.Clear();
        AddSkip(pc.clones);
        AddSkip(pc.clonesFront);
        AddSkip(pc.tsCubes);
        Level2RowWalls.AddToSkip(Skip);
    }

    static void AddSkip(List<GameObject> list)
    {
        if (list == null) return;
        for (int i = 0; i < list.Count; i++)
        {
            if (list[i] != null)
                Skip.Add(list[i]);
        }
    }

    static bool TryGetFallingDepthBand(PlayerController pc, Camera cam, out float minDepth, out float maxDepth)
    {
        minDepth = 0f;
        maxDepth = 0f;
        List<GameObject> clones = pc.clones;
        if (clones == null || clones.Count == 0)
            return false;

        bool any = false;
        for (int i = 0; i < clones.Count; i++)
        {
            GameObject c = clones[i];
            if (c == null || !c.activeInHierarchy) continue;
            float d = PlanarCamDepth(cam, c.transform.position);
            if (!any)
            {
                minDepth = maxDepth = d;
                any = true;
            }
            else
            {
                if (d < minDepth) minDepth = d;
                if (d > maxDepth) maxDepth = d;
            }
        }
        if (!any) return false;
        minDepth -= DepthPad;
        maxDepth += DepthPad;
        return true;
    }

    static bool TryGetClearingDepthBand(Camera cam, out float minDepth, out float maxDepth)
    {
        minDepth = 0f;
        maxDepth = 0f;
        if (cam == null || ClearingDepthCoords.Count == 0)
            return false;
        bool any = false;
        foreach (int coord in ClearingDepthCoords)
        {
            Vector3 p = clearAlongZ
                ? new Vector3(0f, 0f, coord)
                : new Vector3(coord, 0f, 0f);
            float d = PlanarCamDepth(cam, p);
            if (!any)
            {
                minDepth = maxDepth = d;
                any = true;
            }
            else
            {
                if (d < minDepth) minDepth = d;
                if (d > maxDepth) maxDepth = d;
            }
        }
        if (!any) return false;
        minDepth -= DepthPad;
        maxDepth += DepthPad;
        return true;
    }

    static bool DepthAxisIsZ(Camera cam)
    {
        Vector3 fwd = cam.transform.forward;
        fwd.y = 0f;
        if (fwd.sqrMagnitude < 0.0001f)
            return true;
        return Mathf.Abs(fwd.z) >= Mathf.Abs(fwd.x);
    }

    static int GridDepthCoord(Vector3 world, bool alongZ)
    {
        float v = alongZ ? world.z : world.x;
        return Mathf.RoundToInt(v);
    }

    /// <summary>XZ 平面上沿相机前向的深度，忽略高度，保证整条竖切同带。</summary>
    static float PlanarCamDepth(Camera cam, Vector3 world)
    {
        Vector3 fwd = cam.transform.forward;
        fwd.y = 0f;
        if (fwd.sqrMagnitude < 0.0001f)
            fwd = cam.transform.forward;
        else
            fwd.Normalize();

        Vector3 origin = cam.transform.position;
        Vector3 planar = new Vector3(world.x - origin.x, 0f, world.z - origin.z);
        return Vector3.Dot(planar, fwd);
    }

    public class ViewDepthFadeState : MonoBehaviour
    {
        public float current = 1f;
        public float glowT;
        public bool transparentMode;
        public bool surfaceDirty;
        public bool FrontHidden { get; private set; }
        public bool decalSynced;
        public bool lastDecalFadeOn;
        public bool lastDecalChain;
        Color restBase = Color.white;
        Color restEmis = Color.black;
        bool restCaptured;
        bool lookSettled;
        bool lastApplyFadeOn;
        bool lastFrameOpaque;
        bool lastHasIcon;
        Texture lastIconTex;
        readonly List<Renderer> hiddenByUs = new List<Renderer>(8);
        Material iconMat;

        public void InvalidateAfterRecolor()
        {
            restCaptured = false;
            surfaceDirty = true;
            lookSettled = false;
            decalSynced = false;
            lastIconTex = null;
        }

        void OnDestroy()
        {
            if (iconMat != null)
            {
                Destroy(iconMat);
                iconMat = null;
            }
        }

        void OnDisable()
        {
            SetFrontHidden(false);
        }

        public void SetFrontHidden(bool hide)
        {
            if (hide == FrontHidden)
                return;
            FrontHidden = hide;
            ApplyFrontHiddenFlags(hide);
        }

        void ApplyFrontHiddenFlags(bool hide)
        {
            hiddenByUs.Clear();
            Renderer[] rs = GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < rs.Length; i++)
            {
                Renderer r = rs[i];
                if (r == null || r is ParticleSystemRenderer || r is TrailRenderer)
                    continue;
                if (GameUtils.IsHouseOrRecycleDecalRenderer(r))
                {
                    PlayerController pc = PlayerController.Instance;
                    if (pc != null && pc.IsFlatViewPitch())
                    {
                        r.forceRenderingOff = false;
                        continue;
                    }
                }
                if (GameUtils.IsFaceDecalRenderer(r))
                {
                    r.forceRenderingOff = hide;
                    continue;
                }
                r.forceRenderingOff = hide;
                if (hide)
                    hiddenByUs.Add(r);
            }
        }

        public void Apply(float alpha, bool forceOpaque, float glowT, bool fadeOn = false)
        {
            this.glowT = glowT;
            bool wantTransparent = !forceOpaque && alpha < OpaqueEps;
            bool settled = !wantTransparent && glowT < 0.01f && alpha >= OpaqueEps && restCaptured && !surfaceDirty;
            if (settled && lookSettled && lastApplyFadeOn == fadeOn)
            {
                SyncFaceFrames(glowT, fadeOn, opaque: true);
                return;
            }

            Renderer[] cached = GetComponentsInChildren<Renderer>(true);
            if (wantTransparent != transparentMode || surfaceDirty)
            {
                transparentMode = wantTransparent;
                surfaceDirty = false;
                for (int i = 0; i < cached.Length; i++)
                    SetSurface(cached[i], wantTransparent);
            }
            else if (wantTransparent)
            {
                for (int i = 0; i < cached.Length; i++)
                    SetSurface(cached[i], true);
            }

            if (glowT < 0.01f || !restCaptured)
                CaptureRest(cached);

            for (int i = 0; i < cached.Length; i++)
                WriteLook(cached[i], alpha, glowT);
            SyncFaceFrames(glowT, fadeOn, opaque: !wantTransparent);
            lookSettled = settled;
            lastApplyFadeOn = fadeOn;
        }

        void CaptureRest(Renderer[] cached)
        {
            Cube cube = GetComponent<Cube>();
            if (cube != null && cube.originalColor.maxColorComponent > 0.02f)
                restBase = cube.originalColor;
            else
            {
                restBase = Color.white;
                for (int i = 0; i < cached.Length; i++)
                {
                    Renderer r = cached[i];
                    if (!Usable(r) || r.material == null) continue;
                    Material mat = r.material;
                    if (mat.HasProperty(BaseColorId))
                    {
                        restBase = mat.GetColor(BaseColorId);
                        restBase.a = 1f;
                        break;
                    }
                    if (mat.HasProperty(ColorId))
                    {
                        restBase = mat.GetColor(ColorId);
                        restBase.a = 1f;
                        break;
                    }
                }
            }

            restEmis = Color.black;
            if (cube != null && cube.hasPrefabRestColor)
                restEmis = cube.prefabRestEmission;
            restCaptured = true;
        }

        static void SetSurface(Renderer r, bool transparent)
        {
            if (!Usable(r)) return;
            Material mat = r.material;
            if (mat == null) return;

            if (transparent)
            {
                if (mat.HasProperty("_Surface"))
                    mat.SetFloat("_Surface", 1f);
                if (mat.HasProperty("_ZWrite"))
                    mat.SetFloat("_ZWrite", 0f);
                if (mat.HasProperty("_SrcBlend"))
                    mat.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
                if (mat.HasProperty("_DstBlend"))
                    mat.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
                mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                mat.DisableKeyword("_ALPHAPREMULTIPLY_ON");
                mat.SetOverrideTag("RenderType", "Transparent");
                mat.renderQueue = (int)RenderQueue.Transparent;
            }
            else
            {
                if (mat.HasProperty("_Surface"))
                    mat.SetFloat("_Surface", 0f);
                if (mat.HasProperty("_ZWrite"))
                    mat.SetFloat("_ZWrite", 1f);
                if (mat.HasProperty("_SrcBlend"))
                    mat.SetFloat("_SrcBlend", (float)BlendMode.One);
                if (mat.HasProperty("_DstBlend"))
                    mat.SetFloat("_DstBlend", (float)BlendMode.Zero);
                mat.DisableKeyword("_SURFACE_TYPE_TRANSPARENT");
                mat.SetOverrideTag("RenderType", "Opaque");
                mat.renderQueue = (int)RenderQueue.Geometry;
            }
        }

        void WriteLook(Renderer r, float alpha, float glow)
        {
            if (!Usable(r)) return;
            Material mat = r.material;
            if (mat == null) return;

            Color baseCol = Color.Lerp(restBase, Color.white, GlowWhiteMix * glow);
            baseCol *= Mathf.Lerp(1f, GlowBright, glow);
            baseCol.a = alpha;
            Color emis = restEmis + restBase * (GlowEmission * glow);

            if (mat.HasProperty(BaseColorId))
                mat.SetColor(BaseColorId, baseCol);
            if (mat.HasProperty(ColorId))
                mat.SetColor(ColorId, baseCol);
            if (mat.HasProperty(EmissionId))
            {
                mat.SetColor(EmissionId, emis);
                if (emis.maxColorComponent > 0.02f)
                {
                    mat.EnableKeyword("_EMISSION");
                    mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
                }
                else if (restEmis.maxColorComponent <= 0.02f)
                    mat.DisableKeyword("_EMISSION");
            }

            r.GetPropertyBlock(Mpb);
            if (mat.HasProperty(BaseColorId))
                Mpb.SetColor(BaseColorId, baseCol);
            if (mat.HasProperty(ColorId))
                Mpb.SetColor(ColorId, baseCol);
            if (mat.HasProperty(EmissionId))
                Mpb.SetColor(EmissionId, emis);
            r.SetPropertyBlock(Mpb);
        }

        static bool Usable(Renderer r)
        {
            if (r == null || r is ParticleSystemRenderer || r is TrailRenderer)
                return false;
            if (GameUtils.IsFaceDecalRenderer(r))
                return false;
            Transform t = r.transform;
            while (t != null)
            {
                if (t.name == FaceFrameRootName)
                    return false;
                t = t.parent;
            }
            return true;
        }

        void SyncFaceFrames(float glow, bool fadeOn, bool opaque)
        {
            Transform root = transform.Find(FaceFrameRootName);
            if (!fadeOn || !opaque)
            {
                if (root != null && root.gameObject.activeSelf)
                    root.gameObject.SetActive(false);
                lastFrameOpaque = false;
                lastHasIcon = false;
                lastIconTex = null;
                return;
            }

            Texture iconTex = null;
            float iconSize = 0.5f;
            bool hasIcon = GameUtils.TryGetFaceStampTexture(transform, out iconTex, out iconSize);
            if (root != null && root.gameObject.activeSelf && lastFrameOpaque && lastHasIcon == hasIcon
                && lastIconTex == iconTex && glow < 0.01f)
                return;
            lastFrameOpaque = true;
            lastHasIcon = hasIcon;
            lastIconTex = iconTex;

            if (root == null)
                root = BuildFaceFrames();
            else
                root.gameObject.SetActive(true);

            Color borderC = new Color(0.07f, 0.08f, 0.1f, hasIcon ? 0.85f : 0.95f * glow);
            Material borderMat = FrameMaterial();
            for (int i = 0; i < root.childCount; i++)
            {
                Transform face = root.GetChild(i);
                if (face == null || face.name.StartsWith("Icon"))
                    continue;
                face.gameObject.SetActive(true);
                face.localScale = new Vector3(0.96f, 0.96f, 0.96f);
                MeshRenderer r = face.GetComponent<MeshRenderer>();
                if (r == null) continue;
                r.sharedMaterial = borderMat;
                r.sortingOrder = 20;
                r.GetPropertyBlock(Mpb);
                Mpb.SetColor(ColorId, borderC);
                Mpb.SetColor(BaseColorId, borderC);
                r.SetPropertyBlock(Mpb);
            }

            string[] sides = { "Z+", "Z-", "X+", "X-" };
            if (hasIcon)
            {
                Material iconDraw = IconFrameMat(iconTex);
                for (int i = 0; i < sides.Length; i++)
                {
                    Transform border = root.Find(sides[i]);
                    if (border == null) continue;
                    Transform icon = root.Find("Icon" + sides[i]);
                    if (icon == null)
                    {
                        icon = PlaceFrame(root, "Icon" + sides[i], iconDraw, FrameQuad(), iconSize,
                            border.localPosition, border.localRotation);
                    }
                    Vector3 outward = border.localRotation * Vector3.forward;
                    icon.localPosition = border.localPosition + outward * 0.01f;
                    icon.localRotation = border.localRotation;
                    icon.localScale = new Vector3(iconSize, iconSize, iconSize);
                    icon.gameObject.SetActive(true);
                    MeshRenderer ir = icon.GetComponent<MeshRenderer>();
                    if (ir == null) continue;
                    ir.sharedMaterial = iconDraw;
                    ir.sortingOrder = 92;
                    ir.GetPropertyBlock(Mpb);
                    Mpb.SetColor(ColorId, Color.white);
                    Mpb.SetColor(BaseColorId, Color.white);
                    ir.SetPropertyBlock(Mpb);
                }
            }
            else
            {
                for (int i = 0; i < sides.Length; i++)
                {
                    Transform icon = root.Find("Icon" + sides[i]);
                    if (icon != null)
                        icon.gameObject.SetActive(false);
                }
            }
        }

        Material IconFrameMat(Texture tex)
        {
            if (iconMat == null)
            {
                Material src = FrameMaterial();
                iconMat = src != null ? new Material(src) { name = "ViewDepthIconMat" } : null;
            }
            if (iconMat == null) return FrameMaterial();
            if (tex != null)
            {
                iconMat.SetTexture("_MainTex", tex);
                iconMat.mainTexture = tex;
            }
            if (iconMat.HasProperty("_Color"))
                iconMat.SetColor("_Color", Color.white);
            if (iconMat.HasProperty("_BaseColor"))
                iconMat.SetColor("_BaseColor", Color.white);
            return iconMat;
        }

        Transform BuildFaceFrames()
        {
            var go = new GameObject(FaceFrameRootName);
            go.layer = gameObject.layer;
            Transform root = go.transform;
            root.SetParent(transform, false);
            root.localPosition = Vector3.zero;
            root.localRotation = Quaternion.identity;
            root.localScale = Vector3.one;

            GameUtils.GetBlockFaceLayout(transform, out Vector3 center, out Vector3 ext);
            float eps = 0.016f;
            const float size = 0.96f;
            Material mat = FrameMaterial();
            Mesh mesh = FrameQuad();
            PlaceFrame(root, "Z+", mat, mesh, size, center + new Vector3(0f, 0f, ext.z + eps), Quaternion.LookRotation(Vector3.forward));
            PlaceFrame(root, "Z-", mat, mesh, size, center + new Vector3(0f, 0f, -ext.z - eps), Quaternion.LookRotation(Vector3.back));
            PlaceFrame(root, "X+", mat, mesh, size, center + new Vector3(ext.x + eps, 0f, 0f), Quaternion.LookRotation(Vector3.right));
            PlaceFrame(root, "X-", mat, mesh, size, center + new Vector3(-ext.x - eps, 0f, 0f), Quaternion.LookRotation(Vector3.left));
            PlaceFrame(root, "Y+", mat, mesh, size, center + new Vector3(0f, ext.y + eps, 0f), Quaternion.LookRotation(Vector3.up));
            PlaceFrame(root, "Y-", mat, mesh, size, center + new Vector3(0f, -ext.y - eps, 0f), Quaternion.LookRotation(Vector3.down));
            return root;
        }

        static Transform PlaceFrame(Transform root, string name, Material mat, Mesh mesh, float size, Vector3 localPos, Quaternion localRot)
        {
            var go = new GameObject(name);
            go.layer = root.gameObject.layer;
            Transform t = go.transform;
            t.SetParent(root, false);
            t.localPosition = localPos;
            t.localRotation = localRot;
            t.localScale = new Vector3(size, size, size);
            var mf = go.AddComponent<MeshFilter>();
            mf.sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;
            mr.sortingOrder = 20;
            return t;
        }

        static Mesh s_frameQuad;
        static Material s_frameMat;
        static Texture2D s_frameTex;

        static Mesh FrameQuad()
        {
            if (s_frameQuad != null) return s_frameQuad;
            var mesh = new Mesh { name = "ViewDepthFaceFrameQuad" };
            mesh.vertices = new[]
            {
                new Vector3(-0.5f, -0.5f, 0f),
                new Vector3( 0.5f, -0.5f, 0f),
                new Vector3(-0.5f,  0.5f, 0f),
                new Vector3( 0.5f,  0.5f, 0f),
            };
            mesh.uv = new[]
            {
                new Vector2(0f, 0f),
                new Vector2(1f, 0f),
                new Vector2(0f, 1f),
                new Vector2(1f, 1f),
            };
            mesh.triangles = new[] { 0, 2, 1, 2, 3, 1 };
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            s_frameQuad = mesh;
            return s_frameQuad;
        }

        static Material FrameMaterial()
        {
            if (s_frameMat != null) return s_frameMat;
            Shader sh = PlayerShaderUtil.GetStampAlpha();
            if (sh == null) sh = Shader.Find("Sprites/Default");
            if (sh == null) sh = Shader.Find("Custom/UnlitStampAlpha");
            s_frameMat = new Material(sh) { name = "ViewDepthFaceFrameMat" };
            s_frameMat.SetTexture("_MainTex", FrameTexture());
            Color ink = new Color(0.07f, 0.08f, 0.1f, 0.95f);
            if (s_frameMat.HasProperty("_Color"))
                s_frameMat.SetColor("_Color", ink);
            if (s_frameMat.HasProperty("_BaseColor"))
                s_frameMat.SetColor("_BaseColor", ink);
            s_frameMat.renderQueue = 3100;
            return s_frameMat;
        }

        static Texture2D FrameTexture()
        {
            if (s_frameTex != null) return s_frameTex;
            const int s = 64;
            const int border = 5;
            s_frameTex = new Texture2D(s, s, TextureFormat.RGBA32, false)
            {
                name = "ViewDepthFaceFrameTex",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };
            for (int y = 0; y < s; y++)
            {
                for (int x = 0; x < s; x++)
                {
                    bool edge = x < border || x >= s - border || y < border || y >= s - border;
                    s_frameTex.SetPixel(x, y, edge ? Color.white : new Color(1f, 1f, 1f, 0f));
                }
            }
            s_frameTex.Apply(false, false);
            return s_frameTex;
        }
    }
}
