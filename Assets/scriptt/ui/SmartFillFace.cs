using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 智能填充：选中后下落块原地闪烁；再按确认键才高亮飞向能凑满整行/整列的空位，落地后亮度恢复。
/// 先填 1 格就能消的，再 2 格、3 格……剩的随机飞到当前最低可落空位。
/// </summary>
public static class SmartFillFace
{
    public const int SkillIndex = 6;
    const string PulseId = "SmartFillPulse";
    const string FlyId = "SmartFillFly";
    const int MinX = -4;
    const int MaxX = 5;
    const int MinZ = -4;
    const int MaxZ = 5;
    const int LineLen = 10;

    const string HintId = "SmartFillHint";
    const string HintPref = "BoomCube.SmartFillLaunchHint";

    public static bool Armed { get; private set; }
    public static bool Waiting { get; private set; }

    static bool previewing;
    static bool flying;
    static bool hintShownThisEntry;
    static int armFrame;
    static readonly List<GameObject> pulsed = new List<GameObject>(16);
    static List<Assign> pendingAssigns;
    static GameObject hintRoot;
    static Text hintLabel;

    struct Assign
    {
        public GameObject go;
        public Vector3 pos;
    }

    /// <summary>每局开局：第七关第一次用技能再出提示。</summary>
    public static void BeginRound()
    {
        hintShownThisEntry = false;
        HideLaunchHint();
        if (PlayerPrefs.HasKey(HintPref))
            PlayerPrefs.DeleteKey(HintPref);
    }

    public static void Disarm()
    {
        Armed = false;
        Waiting = false;
        flying = false;
        DOTween.Kill(FlyId);
        DOTween.Kill("PassiveSmartFillFly");
        SmartFillSfx.Stop();
        ClearGhosts();
        HideLaunchHint();
        pendingAssigns = null;
        StopPreview();
    }

    /// <summary>选中技能：暂停下落并闪烁，视角旋转仍可用，等按键再飞。</summary>
    public static void Arm(PlayerController pc)
    {
        IList<GameObject> cubes = pc != null ? pc.clones : null;
        if (cubes == null || cubes.Count == 0)
            return;
        var falling = new List<GameObject>(cubes.Count);
        for (int i = 0; i < cubes.Count; i++)
        {
            if (cubes[i] != null)
                falling.Add(cubes[i]);
        }
        if (falling.Count == 0)
            return;

        Armed = true;
        Waiting = true;
        flying = false;
        armFrame = Time.frameCount;
        SetSelectPreview(true, falling);
        pendingAssigns = Plan(pc, falling);
        ShowGhosts(pc, pendingAssigns);
        TryShowFirstLaunchHint();
        SmartFillSfx.PlayArm();
        SmartFillSfx.StartPulse();
    }

    public static bool TryLaunch(PlayerController pc)
    {
        if (!Armed || !Waiting || flying)
            return false;
        if (Time.frameCount <= armFrame)
            return false;
        if (!PressedLaunchKey())
            return false;
        Play(pc);
        return true;
    }

    static bool PressedLaunchKey()
    {
        if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter))
            return true;
        KeyCode drop = GameUtils.GetKeyForAction("fastdrop");
        return drop != KeyCode.None && Input.GetKeyDown(drop);
    }

    public static void StopPreview()
    {
        previewing = false;
        SmartFillSfx.StopPulse();
        GameUtils.KillClearHighlightBlink(PulseId, restore: true);
        GameUtils.RestoreClearHighlight(pulsed);
        pulsed.Clear();
    }

    public static void SetSelectPreview(bool on, IList<GameObject> cubes)
    {
        if (!on)
        {
            StopPreview();
            return;
        }
        if (previewing)
            return;
        StopPreview();
        if (cubes == null || cubes.Count == 0)
            return;

        previewing = true;
        pulsed.Clear();
        for (int i = 0; i < cubes.Count; i++)
        {
            if (cubes[i] != null)
                pulsed.Add(cubes[i]);
        }
        GameUtils.StartClearHighlightBlink(pulsed, PulseId);
        SmartFillSfx.StartPulse();
    }

    public static void Play(PlayerController pc)
    {
        if (flying)
            return;
        previewing = false;
        Waiting = false;
        flying = true;
        Armed = true;
        GameUtils.KillClearHighlightBlink(PulseId, restore: false);
        SmartFillSfx.StopPulse();
        if (pc == null || pc.clones == null || pc.clones.Count == 0)
        {
            Disarm();
            return;
        }

        var falling = new List<GameObject>(pc.clones.Count);
        for (int i = 0; i < pc.clones.Count; i++)
        {
            if (pc.clones[i] != null)
                falling.Add(pc.clones[i]);
        }
        if (falling.Count == 0)
        {
            Disarm();
            return;
        }

        StatusContant.GAMESTATUS = 2;
        Level8PushWall.HideWallForFx();
        HoldZoomCamera.HoldForFx(() =>
        {
            Highlight(falling);
            List<Assign> assigns = pendingAssigns != null && pendingAssigns.Count > 0
                ? pendingAssigns
                : Plan(pc, falling);
            pendingAssigns = null;
            ClearGhosts();
            HideLaunchHint();
            SmartFillSfx.PlayLaunch();

            DOTween.Kill(FlyId);
            Sequence seq = DOTween.Sequence().SetUpdate(true).SetId(FlyId);
            seq.AppendInterval(0.14f);
            float t = 0f;
            int flyIndex = 0;
            for (int i = 0; i < assigns.Count; i++)
            {
                Assign a = assigns[i];
                if (a.go == null) continue;
                int idx = flyIndex++;
                float start = 0.14f + t;
                seq.Insert(start, a.go.transform.DOMove(a.pos, 0.42f).SetEase(Ease.InOutCubic).SetUpdate(true));
                seq.InsertCallback(start, () => SmartFillSfx.PlayFly(idx));
                t += 0.05f;
            }
            seq.OnComplete(() =>
            {
                for (int i = 0; i < assigns.Count; i++)
                {
                    Assign a = assigns[i];
                    if (a.go != null)
                        a.go.transform.position = a.pos;
                }
                SmartFillSfx.PlayLand();
                Disarm();
                pc.FinishSmartFillLanding();
            });
        });
    }

    /// <summary>场上已落地的被动智能填充块飞向凑满整行/整列的空位。</summary>
    public static void FlyBoardBlocks(PlayerController pc, List<GameObject> movers, System.Action onDone)
    {
        if (pc == null || movers == null || movers.Count == 0)
        {
            onDone?.Invoke();
            return;
        }
        var falling = new List<GameObject>(movers.Count);
        for (int i = 0; i < movers.Count; i++)
        {
            if (movers[i] != null)
                falling.Add(movers[i]);
        }
        if (falling.Count == 0)
        {
            onDone?.Invoke();
            return;
        }

        List<Assign> assigns = Plan(pc, falling);
        StatusContant.GAMESTATUS = 2;
        Level8PushWall.HideWallForFx();
        HoldZoomCamera.HoldForFx(() =>
        {
            Highlight(falling);
            SmartFillSfx.PlayLaunch();

            const string PassiveFlyId = "PassiveSmartFillFly";
            DOTween.Kill(PassiveFlyId);
            Sequence seq = DOTween.Sequence().SetUpdate(true).SetId(PassiveFlyId);
            seq.AppendInterval(0.14f);
            float t = 0f;
            int flyIndex = 0;
            for (int i = 0; i < assigns.Count; i++)
            {
                Assign a = assigns[i];
                if (a.go == null) continue;
                int idx = flyIndex++;
                float start = 0.14f + t;
                seq.Insert(start, a.go.transform.DOMove(a.pos, 0.42f).SetEase(Ease.InOutCubic).SetUpdate(true));
                seq.InsertCallback(start, () => SmartFillSfx.PlayFly(idx));
                t += 0.05f;
            }
            seq.OnComplete(() =>
            {
                for (int i = 0; i < assigns.Count; i++)
                {
                    Assign a = assigns[i];
                    if (a.go != null)
                        a.go.transform.position = a.pos;
                }
                GameUtils.KillClearHighlightBlink(PulseId, restore: true);
                GameUtils.RestoreClearHighlight(falling);
                SmartFillSfx.PlayLand();
                onDone?.Invoke();
            });
        });
    }

    static void Highlight(List<GameObject> falling)
    {
        GameUtils.HoldClearHighlight(falling);
    }

    static List<Assign> Plan(PlayerController pc, List<GameObject> falling)
    {
        var occ = new HashSet<(int x, int y, int z)>();
        CollectOccupied(pc, falling, occ);
        var remaining = new List<GameObject>(falling);
        var result = new List<Assign>(falling.Count);
        Vector3 centroid = Centroid(remaining);

        for (int k = 1; k <= remaining.Count; k++)
        {
            while (remaining.Count >= k)
            {
                List<(int x, int y, int z)> holes = BestKHoles(occ, k, centroid);
                if (holes == null)
                    break;
                AssignGroup(remaining, holes, occ, result);
                centroid = Centroid(remaining);
            }
        }

        while (remaining.Count > 0)
        {
            GameObject go = remaining[0];
            remaining.RemoveAt(0);
            var cell = FindLowEmpty(occ);
            occ.Add(cell);
            result.Add(new Assign { go = go, pos = new Vector3(cell.x, cell.y, cell.z) });
        }
        return result;
    }

    static void CollectOccupied(PlayerController pc, List<GameObject> falling, HashSet<(int x, int y, int z)> occ)
    {
        var fallingSet = new HashSet<GameObject>(falling);
        if (pc.blocks == null) return;
        for (int i = 0; i < pc.blocks.Count; i++)
        {
            GameObject b = pc.blocks[i];
            if (b == null || fallingSet.Contains(b))
                continue;
            Vector3 p = b.transform.position;
            occ.Add((Mathf.RoundToInt(p.x), Mathf.RoundToInt(p.y), Mathf.RoundToInt(p.z)));
        }
    }

    static List<(int x, int y, int z)> BestKHoles(
        HashSet<(int x, int y, int z)> occ,
        int k,
        Vector3 centroid)
    {
        int maxY = 0;
        foreach (var cell in occ)
        {
            if (cell.y > maxY) maxY = cell.y;
        }
        maxY = Mathf.Clamp(maxY + 1, 0, 16);

        List<(int x, int y, int z)> best = null;
        int bestY = int.MaxValue;
        float bestDist = float.MaxValue;

        for (int y = 0; y <= maxY; y++)
        {
            for (int x = MinX; x <= MaxX; x++)
            {
                if (!TryXyHoles(occ, x, y, k, out var holes))
                    continue;
                Consider(holes, y, centroid, ref best, ref bestY, ref bestDist);
            }
            for (int z = MinZ; z <= MaxZ; z++)
            {
                if (!TryZyHoles(occ, z, y, k, out var holes))
                    continue;
                Consider(holes, y, centroid, ref best, ref bestY, ref bestDist);
            }
        }
        return best;
    }

    static void Consider(
        List<(int x, int y, int z)> holes,
        int y,
        Vector3 centroid,
        ref List<(int x, int y, int z)> best,
        ref int bestY,
        ref float bestDist)
    {
        if (y > bestY) return;
        float dist = HoleDist(holes, centroid);
        if (y < bestY || dist < bestDist)
        {
            best = holes;
            bestY = y;
            bestDist = dist;
        }
    }

    static bool TryXyHoles(HashSet<(int x, int y, int z)> occ, int x, int y, int k, out List<(int x, int y, int z)> holes)
    {
        holes = null;
        var miss = new List<(int x, int y, int z)>(k);
        int filled = 0;
        for (int z = MinZ; z <= MaxZ; z++)
        {
            if (occ.Contains((x, y, z)))
                filled++;
            else
                miss.Add((x, y, z));
        }
        if (filled + k != LineLen || miss.Count != k)
            return false;
        holes = miss;
        return true;
    }

    static bool TryZyHoles(HashSet<(int x, int y, int z)> occ, int z, int y, int k, out List<(int x, int y, int z)> holes)
    {
        holes = null;
        var miss = new List<(int x, int y, int z)>(k);
        int filled = 0;
        for (int x = MinX; x <= MaxX; x++)
        {
            if (occ.Contains((x, y, z)))
                filled++;
            else
                miss.Add((x, y, z));
        }
        if (filled + k != LineLen || miss.Count != k)
            return false;
        holes = miss;
        return true;
    }

    static void AssignGroup(
        List<GameObject> remaining,
        List<(int x, int y, int z)> holes,
        HashSet<(int x, int y, int z)> occ,
        List<Assign> result)
    {
        var unused = new List<GameObject>(remaining);
        for (int h = 0; h < holes.Count; h++)
        {
            var hole = holes[h];
            Vector3 target = new Vector3(hole.x, hole.y, hole.z);
            int bestI = 0;
            float bestD = float.MaxValue;
            for (int i = 0; i < unused.Count; i++)
            {
                if (unused[i] == null) continue;
                float d = (unused[i].transform.position - target).sqrMagnitude;
                if (d < bestD)
                {
                    bestD = d;
                    bestI = i;
                }
            }
            GameObject go = unused[bestI];
            unused.RemoveAt(bestI);
            remaining.Remove(go);
            occ.Add(hole);
            result.Add(new Assign { go = go, pos = target });
        }
    }

    static (int x, int y, int z) FindLowEmpty(HashSet<(int x, int y, int z)> occ)
    {
        var lows = new List<(int x, int y, int z)>(16);
        int bestY = int.MaxValue;
        for (int y = 0; y <= 16; y++)
        {
            if (y > bestY) break;
            for (int x = MinX; x <= MaxX; x++)
            {
                for (int z = MinZ; z <= MaxZ; z++)
                {
                    var cell = (x, y, z);
                    if (!IsRestable(occ, cell))
                        continue;
                    if (y < bestY)
                    {
                        lows.Clear();
                        bestY = y;
                    }
                    lows.Add(cell);
                }
            }
        }
        if (lows.Count > 0)
            return lows[UnityEngine.Random.Range(0, lows.Count)];
        return (0, 0, 0);
    }

    static bool IsRestable(HashSet<(int x, int y, int z)> occ, (int x, int y, int z) cell)
    {
        if (occ.Contains(cell))
            return false;
        if (cell.y <= 0)
            return true;
        return occ.Contains((cell.x, cell.y - 1, cell.z));
    }

    static float HoleDist(List<(int x, int y, int z)> holes, Vector3 centroid)
    {
        if (holes == null || holes.Count == 0) return float.MaxValue;
        Vector3 c = Vector3.zero;
        for (int i = 0; i < holes.Count; i++)
            c += new Vector3(holes[i].x, holes[i].y, holes[i].z);
        c /= holes.Count;
        return (c - centroid).sqrMagnitude;
    }

    static Vector3 Centroid(List<GameObject> cubes)
    {
        if (cubes == null || cubes.Count == 0)
            return Vector3.zero;
        Vector3 c = Vector3.zero;
        int n = 0;
        for (int i = 0; i < cubes.Count; i++)
        {
            if (cubes[i] == null) continue;
            c += cubes[i].transform.position;
            n++;
        }
        return n > 0 ? c / n : Vector3.zero;
    }

    static void ShowGhosts(PlayerController pc, List<Assign> assigns)
    {
        if (pc == null || assigns == null || assigns.Count == 0)
            return;
        var positions = new List<Vector3>(assigns.Count);
        for (int i = 0; i < assigns.Count; i++)
            positions.Add(assigns[i].pos);
        pc.PlaceYingziGhosts(positions);
    }

    static void ClearGhosts()
    {
        if (PlayerController.Instance != null)
            PlayerController.Instance.HideTsCube();
    }

    static void TryShowFirstLaunchHint()
    {
        if (StatusContant.levelIndex != 7)
            return;
        if (hintShownThisEntry)
            return;
        hintShownThisEntry = true;
        EnsureHintUi();
        if (hintRoot == null || hintLabel == null)
            return;
        string tpl = LocalizationManager.GetText("SmartFill_HintLaunch");
        if (string.IsNullOrEmpty(tpl) || tpl == "SmartFill_HintLaunch")
            tpl = "按下 {0} 飞入空位";
        string key = LaunchKeyGlyph();
        hintLabel.text = string.Format(tpl, "<color=#FFEB04><b><size=34>" + key + "</size></b></color>");
        Font f = LocalizationManager.GetCurrentOsFont(26);
        if (f != null) hintLabel.font = f;
        var rt = hintLabel.rectTransform;
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = Vector2.zero;
        hintRoot.SetActive(true);
        DOTween.Kill(HintId);
        CanvasGroup cg = hintRoot.GetComponent<CanvasGroup>();
        if (cg != null)
            cg.alpha = 1f;
    }

    static void HideLaunchHint()
    {
        DOTween.Kill(HintId);
        if (hintRoot != null)
            hintRoot.SetActive(false);
    }

    static string LaunchKeyGlyph()
    {
        string saved = PlayerPrefs.GetString("KeyBind_fastdrop", "");
        if (!string.IsNullOrEmpty(saved))
            return saved;
        KeyCode key = GameUtils.GetKeyForAction("fastdrop");
        if (key == KeyCode.None)
            key = GameUtils.GetDefaultKeyForAction("fastdrop");
        return TextBlinkTMP.ToSymbol(key);
    }

    static void EnsureHintUi()
    {
        if (hintRoot != null && hintLabel != null)
            return;
        hintRoot = new GameObject("SmartFillHint", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster), typeof(CanvasGroup));
        Object.DontDestroyOnLoad(hintRoot);
        Canvas canvas = hintRoot.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 5600;
        var scaler = hintRoot.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        hintRoot.GetComponent<GraphicRaycaster>().enabled = false;
        var cg = hintRoot.GetComponent<CanvasGroup>();
        cg.blocksRaycasts = false;
        cg.interactable = false;

        var go = new GameObject("Label", typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
        go.transform.SetParent(hintRoot.transform, false);
        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = Vector2.zero;
        rt.sizeDelta = new Vector2(1100f, 80f);
        hintLabel = go.GetComponent<Text>();
        hintLabel.fontSize = 26;
        hintLabel.alignment = TextAnchor.MiddleCenter;
        hintLabel.color = new Color(0.92f, 0.97f, 1f, 1f);
        hintLabel.supportRichText = true;
        hintLabel.raycastTarget = false;
        hintLabel.horizontalOverflow = HorizontalWrapMode.Overflow;
        hintLabel.verticalOverflow = VerticalWrapMode.Overflow;
        hintRoot.SetActive(false);
    }
}
