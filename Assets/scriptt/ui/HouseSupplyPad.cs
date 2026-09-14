using System.Collections;
using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// 房子补给点。第六关 1 格，第七关 2 格。落到该格的方块贴房子，消除后触发技能补给。
/// </summary>
public static class HouseSupplyPad
{
    public const string FaceRootName = "HouseSupplyFace";
    const string FloorRootName = "HouseSupplyFloor";
    const float CellCenterOffset = -0.5f;
    const float FloorY = 0.12f;
    const float IconLift = 0.08f;
    const float FloorSize = 0.94f;
    const int PadX = 5;
    const int PadZ = 0;
    static readonly List<(int x, int z)> pads = new List<(int x, int z)>();
    const int IconVersion = 5;
    const int IconSize = 1024;

    static Transform s_floorRoot;
    static Texture2D s_tex;
    static Sprite s_sprite;
    static bool s_buildingTex;
    static readonly HashSet<GameObject> popping = new HashSet<GameObject>();
    static readonly HashSet<GameObject> readyToPool = new HashSet<GameObject>();
    const string ClearPopTweenId = "HouseClearPop";
    const float ClearPopScale = 2f;
    const float ClearPopDuration = 0.24f;

    public static bool Active { get; private set; }

    public static void Begin()
    {
        Clear();
        if (EndlessMode.Active)
            return;
        if (StatusContant.levelIndex == 6)
            pads.Add((PadX, PadZ));
        else if (StatusContant.levelIndex == 7)
            PickLevel7Pads(2);
        else
            return;
        Active = true;
        SpawnFloor();
        StampExistingBoard();
    }

    public static void Clear()
    {
        Active = false;
        pads.Clear();
        KillClearPops();
        if (s_floorRoot != null)
        {
            Object.Destroy(s_floorRoot.gameObject);
            s_floorRoot = null;
        }
    }

    public static bool MatchesPad(Vector3 worldPos)
    {
        if (!Active || pads.Count == 0) return false;
        int x = Mathf.RoundToInt(worldPos.x);
        int z = Mathf.RoundToInt(worldPos.z);
        for (int i = 0; i < pads.Count; i++)
        {
            if (pads[i].x == x && pads[i].z == z)
                return true;
        }
        return false;
    }

    static void PickLevel7Pads(int count)
    {
        pads.Clear();
        var pool = new List<(int x, int z)>(100);
        for (int x = GoldLaneRound.MinCoord; x <= GoldLaneRound.MaxCoord; x++)
        {
            for (int z = GoldLaneRound.MinCoord; z <= GoldLaneRound.MaxCoord; z++)
            {
                if (GoldLaneRound.OccupiesCell(x, z))
                    continue;
                pool.Add((x, z));
            }
        }
        count = Mathf.Clamp(count, 1, pool.Count);
        for (int n = 0; n < count && pool.Count > 0; n++)
        {
            int pick = Random.Range(0, pool.Count);
            pads.Add(pool[pick]);
            pool.RemoveAt(pick);
        }
    }

    public static bool IsStamped(GameObject block)
    {
        if (block == null) return false;
        Cube cube = block.GetComponent<Cube>();
        if (cube != null && cube.houseStamped)
            return true;
        Transform root = GameUtils.FindDirectChild(block.transform, FaceRootName);
        return root != null && root.gameObject.activeSelf;
    }

    public static void StampLanded(IList<GameObject> clones)
    {
        if (!Active || clones == null) return;
        var hits = new List<GameObject>();
        for (int i = 0; i < clones.Count; i++)
        {
            GameObject clone = clones[i];
            if (clone == null) continue;
            if (!MatchesPad(clone.transform.position)) continue;
            Cube cube = clone.GetComponent<Cube>();
            if (cube != null && cube.houseStamped)
            {
                Transform existing = GameUtils.FindDirectChild(clone.transform, FaceRootName);
                if (existing != null && existing.gameObject.activeSelf)
                    continue;
            }
            hits.Add(clone);
        }
        if (hits.Count == 0) return;

        GameUtils.StampWithFlash(hits, () =>
        {
            Texture2D tex = GetHouseTexture();
            if (tex == null) return;
            for (int i = 0; i < hits.Count; i++)
            {
                GameObject b = hits[i];
                if (b == null) continue;
                if (!MatchesPad(b.transform.position)) continue;
                GameUtils.ApplyBlockFaceDecals(b.transform, FaceRootName, tex, 0.98f, 0.016f);
                Cube cube = b.GetComponent<Cube>();
                if (cube != null)
                    cube.houseStamped = true;
            }
        });
    }

    public static void StampExistingBoard()
    {
        PlayerController pc = PlayerController.Instance;
        if (pc == null || pc.blocks == null) return;
        StampLanded(pc.blocks);
    }

    public static bool IsClearPopping(GameObject block)
    {
        return block != null && popping.Contains(block);
    }

    public static bool IsHouseClearBlock(GameObject block)
    {
        return IsStamped(block) || IsClearPopping(block);
    }

    public static void PlayClearPopVisual(IList<GameObject> blocks)
    {
        if (blocks == null) return;
        for (int i = 0; i < blocks.Count; i++)
            TryBeginClearPop(blocks[i]);
    }

    public static void ReturnClearedBlock(GameObject block)
    {
        if (block == null) return;
        if (popping.Contains(block))
        {
            readyToPool.Add(block);
            return;
        }
        if (TryBeginClearPop(block))
        {
            readyToPool.Add(block);
            return;
        }
        PlayBlockPool.ReturnCube(block);
    }

    static bool TryBeginClearPop(GameObject block)
    {
        if (block == null || popping.Contains(block)) return false;
        if (!IsStamped(block)) return false;
        popping.Add(block);
        DOTween.Kill(block.transform, ClearPopTweenId);
        block.transform.DOScale(ClearPopScale, ClearPopDuration)
            .SetEase(Ease.OutBack)
            .SetId(ClearPopTweenId)
            .SetUpdate(true)
            .SetTarget(block.transform)
            .OnComplete(() => FinishClearPop(block));
        return true;
    }

    static void FinishClearPop(GameObject block)
    {
        popping.Remove(block);
        if (!readyToPool.Remove(block))
            return;
        if (block == null) return;
        DOTween.Kill(block.transform, ClearPopTweenId);
        block.transform.localScale = Vector3.one;
        PlayBlockPool.ReturnCube(block);
    }

    static void KillClearPops()
    {
        var list = new List<GameObject>(popping);
        popping.Clear();
        for (int i = 0; i < list.Count; i++)
        {
            GameObject b = list[i];
            if (b == null) continue;
            DOTween.Kill(b.transform, ClearPopTweenId);
            b.transform.localScale = Vector3.one;
            if (readyToPool.Contains(b))
                PlayBlockPool.ReturnCube(b);
        }
        readyToPool.Clear();
    }

    public static void ClearFromBlock(GameObject block)
    {
        if (block == null) return;
        Cube cube = block.GetComponent<Cube>();
        if (cube != null)
            cube.houseStamped = false;
        Transform root = GameUtils.FindDirectChild(block.transform, FaceRootName);
        if (root != null)
            root.gameObject.SetActive(false);
    }

    public static void ConsumeStamped(IList<GameObject> blocks)
    {
        if (blocks == null) return;
        for (int i = 0; i < blocks.Count; i++)
        {
            GameObject b = blocks[i];
            if (b == null) continue;
            Cube cube = b.GetComponent<Cube>();
            if (cube != null && cube.houseStamped)
                cube.houseStamped = false;
        }
    }

    public static Vector3 HudFlyWorld(GameObject block)
    {
        if (block == null) return Vector3.zero;
        Camera cam = Camera.main;
        Vector3 camPos = cam != null ? cam.transform.position : Vector3.zero;
        Transform house = block.transform.Find(FaceRootName);
        if (house != null && house.gameObject.activeInHierarchy)
        {
            Vector3 best = house.position;
            float bestD = float.MaxValue;
            bool any = false;
            for (int i = 0; i < house.childCount; i++)
            {
                Transform c = house.GetChild(i);
                if (c == null || !c.gameObject.activeSelf) continue;
                float d = (c.position - camPos).sqrMagnitude;
                if (!any || d < bestD)
                {
                    bestD = d;
                    best = c.position;
                    any = true;
                }
            }
            if (any) return best;
        }
        return GoldLaneRound.HudFlyWorld(block);
    }

    public static Sprite GetHouseSprite()
    {
        Texture2D tex = GetHouseTexture();
        if (tex == null) return null;
        if (s_sprite != null && s_sprite.texture == tex)
            return s_sprite;
        if (s_sprite != null)
            UnityEngine.Object.Destroy(s_sprite);
        s_sprite = Sprite.Create(tex, new Rect(0f, 0f, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f);
        s_sprite.name = "HouseSupplyIcon_v" + IconVersion;
        return s_sprite;
    }

    public static void Prewarm()
    {
        GetHouseSprite();
    }

    /// <summary>分多帧生成房子图标，避免启动白屏动画跟着卡死。</summary>
    public static IEnumerator CoPrewarm()
    {
        string name = "HouseSupplyTex_v" + IconVersion;
        if (s_tex != null && s_tex.name == name)
        {
            GetHouseSprite();
            yield break;
        }
        if (s_buildingTex)
        {
            while (s_buildingTex)
                yield return null;
            GetHouseSprite();
            yield break;
        }

        s_buildingTex = true;
        if (s_tex != null)
            Object.Destroy(s_tex);
        if (s_sprite != null)
        {
            Object.Destroy(s_sprite);
            s_sprite = null;
        }

        int n = IconSize;
        var tex = new Texture2D(n, n, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Bilinear;
        tex.wrapMode = TextureWrapMode.Clamp;
        tex.anisoLevel = 8;
        var px = new Color32[n * n];
        for (int y = 0; y < n; y++)
        {
            float v = (y + 0.5f) / n;
            for (int x = 0; x < n; x++)
            {
                float u = (x + 0.5f) / n;
                px[y * n + x] = SampleIcon(u, v);
            }
            if ((y & 15) == 15)
                yield return null;
        }
        tex.SetPixels32(px);
        tex.Apply(false, false);
        tex.name = name;
        s_tex = tex;
        s_buildingTex = false;
        GetHouseSprite();
    }

    public static Texture2D GetHouseTexture()
    {
        string name = "HouseSupplyTex_v" + IconVersion;
        if (s_tex != null && s_tex.name == name)
            return s_tex;
        if (s_tex != null)
            Object.Destroy(s_tex);
        if (s_sprite != null)
        {
            Object.Destroy(s_sprite);
            s_sprite = null;
        }

        int n = IconSize;
        var tex = new Texture2D(n, n, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Bilinear;
        tex.wrapMode = TextureWrapMode.Clamp;
        tex.anisoLevel = 8;
        var px = new Color32[n * n];
        for (int y = 0; y < n; y++)
        {
            float v = (y + 0.5f) / n;
            for (int x = 0; x < n; x++)
            {
                float u = (x + 0.5f) / n;
                px[y * n + x] = SampleIcon(u, v);
            }
        }
        tex.SetPixels32(px);
        tex.Apply(false, false);
        tex.name = name;
        s_tex = tex;
        return s_tex;
    }

    static readonly Color CircleFill = new Color(0.149f, 0.149f, 0.149f, 1f);
    static readonly Color HouseBlue = new Color(0.259f, 0.522f, 0.957f, 1f);
    static readonly Color RoofShade = new Color(0.62f, 0.64f, 0.67f, 1f);

    static Color32 SampleIcon(float u, float v)
    {
        float dx = u - 0.5f;
        float dy = v - 0.5f;
        float circleA = Cover(Mathf.Sqrt(dx * dx + dy * dy) - 0.478f);
        if (circleA <= 0.001f)
            return new Color32(0, 0, 0, 0);

        Color c = CircleFill;
        Blend(ref c, HouseBlue, Cover(BodySd(u, v)));
        Blend(ref c, Color.white, Cover(WindowSd(u, v)));
        Blend(ref c, HouseBlue, Cover(MullionSd(u, v)));
        Blend(ref c, RoofShade, Cover(RoofSd(u - 0.012f, v + 0.012f)));
        Blend(ref c, Color.white, Cover(RoofSd(u, v)));
        c.a *= circleA;
        return (Color32)c;
    }

    static float Cover(float sd)
    {
        float w = 1.35f / IconSize;
        return Mathf.Clamp01(0.5f - sd / (2f * w));
    }

    static void Blend(ref Color dst, Color src, float a)
    {
        a = Mathf.Clamp01(a) * src.a;
        if (a <= 0.001f) return;
        dst.r = Mathf.Lerp(dst.r, src.r, a);
        dst.g = Mathf.Lerp(dst.g, src.g, a);
        dst.b = Mathf.Lerp(dst.b, src.b, a);
        dst.a = Mathf.Max(dst.a, a);
    }

    static float BodySd(float u, float v)
    {
        return SdRoundRect(u, v, 0.50f, 0.385f, 0.148f, 0.152f, 0.042f);
    }

    static float RoofSd(float u, float v)
    {
        const float r = 0.048f;
        float left = SdCapsule(u, v, 0.268f, 0.512f, 0.50f, 0.738f, r);
        float right = SdCapsule(u, v, 0.732f, 0.512f, 0.50f, 0.738f, r);
        return Mathf.Min(left, right);
    }

    static float WindowSd(float u, float v)
    {
        return SdRoundRect(u, v, 0.50f, 0.408f, 0.052f, 0.052f, 0.006f);
    }

    static float MullionSd(float u, float v)
    {
        if (WindowSd(u, v) > 0.012f)
            return 1f;
        float barV = Mathf.Abs(u - 0.50f) - 0.0075f;
        float barH = Mathf.Abs(v - 0.408f) - 0.0075f;
        return Mathf.Min(barV, barH);
    }

    static float SdRoundRect(float x, float y, float cx, float cy, float hx, float hy, float r)
    {
        float px = Mathf.Abs(x - cx) - (hx - r);
        float py = Mathf.Abs(y - cy) - (hy - r);
        float ox = Mathf.Max(px, 0f);
        float oy = Mathf.Max(py, 0f);
        return Mathf.Min(Mathf.Max(px, py), 0f) + Mathf.Sqrt(ox * ox + oy * oy) - r;
    }

    static float SdCapsule(float x, float y, float ax, float ay, float bx, float by, float r)
    {
        float px = x - ax;
        float py = y - ay;
        float qx = bx - ax;
        float qy = by - ay;
        float den = qx * qx + qy * qy;
        float t = den > 1e-8f ? Mathf.Clamp01((px * qx + py * qy) / den) : 0f;
        float dx = px - qx * t;
        float dy = py - qy * t;
        return Mathf.Sqrt(dx * dx + dy * dy) - r;
    }

    static void SpawnFloor()
    {
        var go = new GameObject(FloorRootName);
        s_floorRoot = go.transform;
        int layer = 0;
        PlayerController pc = PlayerController.Instance;
        if (pc != null && pc.blocks != null)
        {
            for (int i = 0; i < pc.blocks.Count; i++)
            {
                if (pc.blocks[i] == null) continue;
                layer = pc.blocks[i].layer;
                break;
            }
        }
        Sprite sprite = GetHouseSprite();
        if (sprite == null) return;
        for (int i = 0; i < pads.Count; i++)
        {
            Vector3 pos = new Vector3(pads[i].x + CellCenterOffset, FloorY, pads[i].z + CellCenterOffset);
            var icon = new GameObject("HouseIcon");
            icon.layer = layer;
            icon.transform.SetParent(s_floorRoot, false);
            icon.transform.position = pos + Vector3.up * IconLift;
            icon.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            float w = sprite.rect.width / Mathf.Max(1f, sprite.pixelsPerUnit);
            float s = FloorSize / Mathf.Max(0.01f, w);
            icon.transform.localScale = new Vector3(s, s, s);
            var sr = icon.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.color = Color.white;
            sr.sortingOrder = 120;
            sr.shadowCastingMode = ShadowCastingMode.Off;
            sr.receiveShadows = false;
        }
    }
}
