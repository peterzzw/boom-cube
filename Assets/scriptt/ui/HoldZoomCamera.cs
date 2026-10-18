// SPDX-License-Identifier: MIT
using System;
using DG.Tweening;
using UnityEngine;

/// <summary>
/// 按住绑定键或放大镜按钮：镜头对着操作台中心拉近；松开收回。滑条只改距离。
/// </summary>
public class HoldZoomCamera : MonoBehaviour
{
    public const string PrefKey = "HoldZoomDistance";
    public const string TweenId = "HoldZoomCam";
    public const float MinDistance = 2f;
    public const float MaxDistance = 24f;
    public const float DefaultDistance = 15.6f;
    public const float FxDistance = 15.6f;
    const float TweenSec = 0.34f;
    const float ReturnTweenSec = 0.2f;
    const float FxHoldAfterSec = 0.3f;
    const string FxReleaseId = "HoldZoomFxRelease";
    /// <summary>再近会扎进方块堆。</summary>
    const float MinRemain = 8f;

    static HoldZoomCamera instance;
    static float s_distance = DefaultDistance;
    bool held;
    bool keyHeld;
    bool uiHeld;
    bool fxHeld;
    bool prefsLoaded;
    Quaternion homeLocalRot = Quaternion.identity;
    bool homeRotCaptured;
    Action pendingFxReady;
    Action pendingHomeReady;
    bool returning;
    static float s_releaseDeferUntil;

    /// <summary>拉近、回位途中都算占用机位，避免震镜把回家 tween 挤掉。</summary>
    public static bool IsHeld =>
        instance != null && (instance.held || instance.returning || instance.fxHeld);

    /// <summary>已在常位、不在拉近/收回。</summary>
    public static bool IsAtHome =>
        instance == null
        || (!instance.held
            && !instance.returning
            && !instance.fxHeld
            && !DOTween.IsTweening(TweenId)
            && !DOTween.IsTweening(FxReleaseId)
            && !IsPoseAwayFromHome());

    public static float Distance
    {
        get
        {
            Ensure();
            instance.LoadPrefsIfNeeded();
            return s_distance;
        }
        set
        {
            Ensure();
            instance.LoadPrefsIfNeeded();
            s_distance = Mathf.Clamp(value, MinDistance, MaxDistance);
            PlayerPrefs.SetFloat(PrefKey, s_distance);
            if (instance.held)
                instance.TweenToZoomed();
        }
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot() => Ensure();

    public static HoldZoomCamera Ensure()
    {
        if (instance != null) return instance;
        var go = new GameObject(nameof(HoldZoomCamera));
        UnityEngine.Object.DontDestroyOnLoad(go);
        instance = go.AddComponent<HoldZoomCamera>();
        return instance;
    }

    /// <summary>
    /// 新下落件开始时：还停在近景就拉回常位。
    /// 玩家正按着放大镜/快捷键时不抢。
    /// </summary>
    public static void RestoreIfAwayFromHome()
    {
        Ensure();
        if (instance.keyHeld || instance.uiHeld)
            return;
        instance.fxHeld = false;
        instance.pendingFxReady = null;
        s_releaseDeferUntil = 0f;
        DOTween.Kill(FxReleaseId);
        if (!instance.held && !instance.returning && !IsPoseAwayFromHome())
        {
            Level8PushWall.ShowWallAfterFx();
            instance.FlushPendingHomeReady();
            return;
        }
        instance.EndZoom(immediate: false);
    }

    /// <summary>等消除拉近收回常位后再回调；已在常位则立刻执行。</summary>
    public static void WaitUntilHome(Action onHome)
    {
        if (onHome == null) return;
        Ensure();
        if (IsAtHome)
        {
            onHome();
            return;
        }
        instance.pendingHomeReady += onHome;
        if (instance.returning || DOTween.IsTweening(TweenId))
            return;
        if (!instance.keyHeld && !instance.uiHeld)
            RestoreIfAwayFromHome();
    }

    static bool IsPoseAwayFromHome()
    {
        Camera cam = Camera.main;
        if (cam == null)
            return false;
        Vector3 home = HomeLocal(cam);
        Quaternion rot = instance != null
            ? instance.HomeLocalRot(cam)
            : (PlayerController.Instance != null
                ? PlayerController.Instance.CameraHomeLocalRot
                : cam.transform.localRotation);
        if ((cam.transform.localPosition - home).sqrMagnitude > 0.04f)
            return true;
        return Quaternion.Angle(cam.transform.localRotation, rot) > 1.5f;
    }

    /// <summary>外部把相机钉回常位时，清掉按住状态，避免松开时再拉一次。</summary>
    public static void NotifyExternalSnapHome()
    {
        if (instance == null) return;
        DOTween.Kill(TweenId);
        DOTween.Kill(FxReleaseId);
        Camera cam = Camera.main;
        if (cam != null && instance.homeRotCaptured)
            cam.transform.localRotation = instance.homeLocalRot;
        instance.keyHeld = false;
        instance.uiHeld = false;
        instance.fxHeld = false;
        instance.held = false;
        instance.returning = false;
        instance.homeRotCaptured = false;
        instance.pendingFxReady = null;
        s_releaseDeferUntil = 0f;
        Level8PushWall.ShowWallAfterFx();
        instance.FlushPendingHomeReady();
    }

    void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }
        instance = this;
        LoadPrefsIfNeeded();
    }

    void OnDestroy()
    {
        if (instance == this)
            instance = null;
        DOTween.Kill(TweenId);
        DOTween.Kill(FxReleaseId);
        pendingFxReady = null;
        pendingHomeReady = null;
    }

    void Update()
    {
        if (uiHeld && !PointerStillDown())
            uiHeld = false;

        bool can = CanZoom();
        if (!can)
        {
            DOTween.Kill(FxReleaseId);
            keyHeld = false;
            uiHeld = false;
            fxHeld = false;
            if (held || returning)
                EndZoom(immediate: true);
            FlushPendingFxReady();
            return;
        }

        keyHeld = ZoomKeyHeld();
        SyncHeld();
    }

    void OnApplicationFocus(bool focus)
    {
        if (focus) return;
        DOTween.Kill(FxReleaseId);
        keyHeld = false;
        uiHeld = false;
        fxHeld = false;
        if (held || returning)
            EndZoom(immediate: true);
        FlushPendingFxReady();
    }

    /// <summary>放大镜按钮按住 / 松开。</summary>
    public static void SetUiHeld(bool on)
    {
        Ensure();
        instance.uiHeld = on && CanZoom();
        instance.SyncHeld();
    }

    /// <summary>
    /// 消除 / 技能演出：自动按住拉近，距离 15.6。
    /// 已在近景则立刻回调；正在拉近则等动画结束；正在收回则钉回近景并重算恢复时间。
    /// </summary>
    public static void HoldForFx(Action onReady = null)
    {
        Ensure();
        DOTween.Kill(FxReleaseId);
        instance.LoadPrefsIfNeeded();
        s_distance = Mathf.Clamp(FxDistance, MinDistance, MaxDistance);
        PlayerPrefs.SetFloat(PrefKey, s_distance);
        instance.fxHeld = CanZoom();
        if (!instance.fxHeld)
        {
            onReady?.Invoke();
            return;
        }
        if (instance.returning)
        {
            instance.SnapToZoomed();
            onReady?.Invoke();
            return;
        }
        if (instance.held)
        {
            if (DOTween.IsTweening(TweenId))
            {
                instance.pendingFxReady += onReady;
                return;
            }
            onReady?.Invoke();
            return;
        }
        instance.pendingFxReady += onReady;
        instance.SyncHeld();
        if (!instance.held)
            instance.FlushPendingFxReady();
    }

    /// <summary>停下消除拉近，不把镜头拧回默认角度。</summary>
    public static void DropFxLock()
    {
        if (instance == null)
            return;
        instance.fxHeld = false;
        DOTween.Kill(FxReleaseId);
        if (instance.keyHeld || instance.uiHeld)
            return;
        DOTween.Kill(TweenId);
        instance.held = false;
        instance.returning = false;
    }

    void FlushPendingFxReady()
    {
        Action a = pendingFxReady;
        pendingFxReady = null;
        a?.Invoke();
    }

    void FlushPendingHomeReady()
    {
        Action a = pendingHomeReady;
        pendingHomeReady = null;
        a?.Invoke();
    }

    public static void ReleaseFxHold()
    {
        if (instance == null)
        {
            Level8PushWall.ShowWallAfterFx();
            return;
        }
        DOTween.Kill(FxReleaseId);
        if (ShouldDeferFxRelease())
        {
            if (s_releaseDeferUntil <= 0f)
                s_releaseDeferUntil = Time.unscaledTime + 8f;
            if (Time.unscaledTime < s_releaseDeferUntil)
            {
                DOVirtual.DelayedCall(0.08f, ReleaseFxHold)
                    .SetId(FxReleaseId)
                    .SetUpdate(true);
                return;
            }
        }
        s_releaseDeferUntil = 0f;
        if (!instance.fxHeld && !instance.returning)
        {
            if (!instance.held)
                Level8PushWall.ShowWallAfterFx();
            return;
        }
        instance.fxHeld = true;
        DOVirtual.DelayedCall(FxHoldAfterSec, () =>
        {
            if (instance == null)
            {
                Level8PushWall.ShowWallAfterFx();
                return;
            }
            if (ShouldDeferFxRelease())
            {
                ReleaseFxHold();
                return;
            }
            instance.fxHeld = false;
            instance.SyncHeld();
            if (instance.returning && !DOTween.IsTweening(TweenId))
                instance.EndZoom(immediate: true);
            if (!instance.held && !instance.returning && !DOTween.IsTweening(TweenId))
                Level8PushWall.ShowWallAfterFx();
        }).SetId(FxReleaseId).SetUpdate(true);
    }

    static bool ShouldDeferFxRelease()
    {
        if (HouseSupplyUi.IsOpen)
            return true;
        if (SkillPickPageUi.IsVisible)
            return true;
        if (GoldRecycleCollectFx.IsBusy)
            return true;
        return false;
    }

    void SyncHeld(bool immediate = false)
    {
        bool want = CanZoom() && (keyHeld || uiHeld || fxHeld);
        if (want == held) return;
        if (want)
            BeginZoom();
        else
            EndZoom(immediate);
    }

    static bool ZoomKeyHeld()
    {
        if (!InputStatus.GetKey("holdzoom"))
            return false;
        KeyCode key = GameUtils.GetKeyForAction("holdzoom");
        if (key == KeyCode.None)
            key = KeyCode.LeftControl;
        return Input.GetKey(key);
    }

    static bool PointerStillDown()
    {
        if (Input.GetMouseButton(0)) return true;
        return Input.touchCount > 0;
    }

    static bool CanZoom()
    {
        if (StatusContant.FLAG != 1) return false;
        return Camera.main != null;
    }

    public static bool ShouldShowHud()
    {
        return CanZoom();
    }

    void LoadPrefsIfNeeded()
    {
        if (prefsLoaded) return;
        prefsLoaded = true;
        s_distance = Mathf.Clamp(
            PlayerPrefs.GetFloat(PrefKey, DefaultDistance),
            MinDistance,
            MaxDistance);
    }

    void BeginZoom()
    {
        Camera cam = Camera.main;
        if (cam == null) return;
        returning = false;
        held = true;
        KillForeignCameraTweens();
        homeLocalRot = cam.transform.localRotation;
        homeRotCaptured = true;
        TweenToZoomed();
    }

    void SnapToZoomed()
    {
        Camera cam = Camera.main;
        if (cam == null) return;
        returning = false;
        held = true;
        DOTween.Kill(TweenId);
        KillForeignCameraTweens();
        ComputeZoomPose(cam, Distance, out Vector3 localPos, out Quaternion localRot);
        cam.transform.localPosition = localPos;
        cam.transform.localRotation = localRot;
    }

    void EndZoom(bool immediate)
    {
        held = false;
        Camera cam = Camera.main;
        if (cam == null)
        {
            returning = false;
            homeRotCaptured = false;
            Level8PushWall.ShowWallAfterFx();
            FlushPendingHomeReady();
            return;
        }
        KillForeignCameraTweens();
        Vector3 home = HomeLocal(cam);
        Quaternion rot = HomeLocalRot(cam);
        if (immediate)
        {
            returning = false;
            homeRotCaptured = false;
            DOTween.Kill(TweenId);
            cam.transform.localPosition = home;
            cam.transform.localRotation = rot;
            Level8PushWall.ShowWallAfterFx();
            FlushPendingHomeReady();
            return;
        }
        returning = true;
        TweenPose(cam, home, rot, ReturnTweenSec, () =>
        {
            returning = false;
            homeRotCaptured = false;
            if (cam != null)
            {
                cam.transform.localPosition = home;
                cam.transform.localRotation = rot;
            }
            Level8PushWall.ShowWallAfterFx();
            FlushPendingHomeReady();
        });
    }

    void TweenToZoomed()
    {
        Camera cam = Camera.main;
        if (cam == null) return;
        KillForeignCameraTweens();
        ComputeZoomPose(cam, Distance, out Vector3 localPos, out Quaternion localRot);
        TweenPose(cam, localPos, localRot, TweenSec, FlushPendingFxReady);
    }

    static void KillForeignCameraTweens()
    {
        DOTween.Kill("ClearBackgroundFx");
        DOTween.Kill("WallHitShake");
        DOTween.Kill("LandingScreenShake");
        DOTween.Kill("CamClearMove");
        DOTween.Kill("CamClearHold");
        Camera cam = Camera.main;
        if (cam != null)
            DOTween.Kill(cam.transform);
    }

    static Vector3 HomeLocal(Camera cam)
    {
        if (PlayerController.Instance != null)
            return PlayerController.Instance.CameraHomeLocalPos;
        return cam.transform.localPosition;
    }

    Quaternion HomeLocalRot(Camera cam)
    {
        if (homeRotCaptured)
            return homeLocalRot;
        if (PlayerController.Instance != null)
            return PlayerController.Instance.CameraHomeLocalRot;
        return cam.transform.localRotation;
    }

    /// <summary>操作台外观中心（格子 -4..5，贴面偏 -0.5）。</summary>
    static Vector3 PlayfieldFocus()
    {
        return new Vector3(0f, 1.6f, 0f);
    }

    static Vector3 WorldFromLocal(Camera cam, Vector3 localPos)
    {
        Transform p = cam.transform.parent;
        return p != null ? p.TransformPoint(localPos) : localPos;
    }

    static Vector3 LocalFromWorld(Camera cam, Vector3 worldPos)
    {
        Transform p = cam.transform.parent;
        return p != null ? p.InverseTransformPoint(worldPos) : worldPos;
    }

    /// <summary>对着操作台中心拉近；distance 用滑条区间（最大=最猛）。</summary>
    public static void ComputeZoomPose(Camera cam, float distance, out Vector3 localPos, out Quaternion localRot)
    {
        distance = Mathf.Clamp(distance, MinDistance, MaxDistance);
        Vector3 homeLocal = HomeLocal(cam);
        Vector3 homeWorld = WorldFromLocal(cam, homeLocal);
        Vector3 focus = PlayfieldFocus();
        Vector3 toFocus = focus - homeWorld;
        float homeDist = toFocus.magnitude;
        if (homeDist < 0.05f)
        {
            localPos = homeLocal + Vector3.forward * distance;
            localRot = cam.transform.localRotation;
            return;
        }

        Vector3 dir = toFocus / homeDist;
        float remain = Mathf.Max(MinRemain, homeDist - distance);
        Vector3 zoomedWorld = focus - dir * remain;
        localPos = LocalFromWorld(cam, zoomedWorld);

        Quaternion worldLook = Quaternion.LookRotation(focus - zoomedWorld, Vector3.up);
        Transform p = cam.transform.parent;
        localRot = p != null ? Quaternion.Inverse(p.rotation) * worldLook : worldLook;
    }

    static void TweenPose(Camera cam, Vector3 localPos, Quaternion localRot, float duration, TweenCallback onComplete = null)
    {
        DOTween.Kill(TweenId);
        Sequence seq = DOTween.Sequence().SetUpdate(true).SetId(TweenId);
        seq.Join(cam.transform.DOLocalMove(localPos, duration).SetEase(Ease.InOutCubic));
        seq.Join(cam.transform.DOLocalRotateQuaternion(localRot, duration).SetEase(Ease.InOutCubic));
        if (onComplete != null)
            seq.OnComplete(onComplete);
    }
}
