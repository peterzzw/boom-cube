// SPDX-License-Identifier: MIT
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
    public const float DefaultDistance = 10f;
    const float TweenSec = 0.34f;
    /// <summary>再近会扎进方块堆。</summary>
    const float MinRemain = 8f;

    static HoldZoomCamera instance;
    static float s_distance = DefaultDistance;
    bool held;
    bool keyHeld;
    bool uiHeld;
    bool prefsLoaded;
    Quaternion homeLocalRot = Quaternion.identity;
    bool homeRotCaptured;

    public static bool IsHeld => instance != null && instance.held;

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
        Object.DontDestroyOnLoad(go);
        instance = go.AddComponent<HoldZoomCamera>();
        return instance;
    }

    /// <summary>外部把相机钉回常位时，清掉按住状态，避免松开时再拉一次。</summary>
    public static void NotifyExternalSnapHome()
    {
        if (instance == null) return;
        DOTween.Kill(TweenId);
        Camera cam = Camera.main;
        if (cam != null && instance.homeRotCaptured)
            cam.transform.localRotation = instance.homeLocalRot;
        instance.keyHeld = false;
        instance.uiHeld = false;
        instance.held = false;
        instance.homeRotCaptured = false;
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
    }

    void Update()
    {
        if (uiHeld && !PointerStillDown())
            uiHeld = false;

        bool can = CanZoom();
        if (!can)
        {
            keyHeld = false;
            uiHeld = false;
            if (held)
                EndZoom(immediate: true);
            return;
        }

        keyHeld = ZoomKeyHeld();
        SyncHeld();
    }

    void OnApplicationFocus(bool focus)
    {
        if (focus) return;
        keyHeld = false;
        uiHeld = false;
        if (held)
            EndZoom(immediate: true);
    }

    /// <summary>放大镜按钮按住 / 松开。</summary>
    public static void SetUiHeld(bool on)
    {
        Ensure();
        instance.uiHeld = on && CanZoom();
        instance.SyncHeld();
    }

    void SyncHeld(bool immediate = false)
    {
        bool want = CanZoom() && (keyHeld || uiHeld);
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
        held = true;
        homeLocalRot = cam.transform.localRotation;
        homeRotCaptured = true;
        DOTween.Kill("CamClearMove");
        DOTween.Kill("CamClearHold");
        TweenToZoomed();
    }

    void EndZoom(bool immediate)
    {
        held = false;
        Camera cam = Camera.main;
        if (cam == null)
        {
            homeRotCaptured = false;
            return;
        }
        Vector3 home = HomeLocal(cam);
        Quaternion rot = homeRotCaptured ? homeLocalRot : cam.transform.localRotation;
        homeRotCaptured = false;
        if (immediate)
        {
            DOTween.Kill(TweenId);
            cam.transform.localPosition = home;
            cam.transform.localRotation = rot;
            return;
        }
        TweenPose(cam, home, rot);
    }

    void TweenToZoomed()
    {
        Camera cam = Camera.main;
        if (cam == null) return;
        ComputeZoomPose(cam, Distance, out Vector3 localPos, out Quaternion localRot);
        TweenPose(cam, localPos, localRot);
    }

    static Vector3 HomeLocal(Camera cam)
    {
        if (PlayerController.Instance != null)
            return PlayerController.Instance.CameraHomeLocalPos;
        return cam.transform.localPosition;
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

    static void TweenPose(Camera cam, Vector3 localPos, Quaternion localRot)
    {
        DOTween.Kill(TweenId);
        Sequence seq = DOTween.Sequence().SetUpdate(true).SetId(TweenId);
        seq.Join(cam.transform.DOLocalMove(localPos, TweenSec).SetEase(Ease.InOutCubic));
        seq.Join(cam.transform.DOLocalRotateQuaternion(localRot, TweenSec).SetEase(Ease.InOutCubic));
    }
}
