// SPDX-License-Identifier: MIT
// Copyright (c) 2026 boom-cube contributors
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// 第二章能量林地气氛：深墨绿背景 + 程序化发光树苗林。
/// 运行时生成，不改 SampleScene；第一章完全不启用。
/// </summary>
public class EnergyGroveAtmosphere : MonoBehaviour
{
    static EnergyGroveAtmosphere instance;
    static bool wantActive;

    CameraClearFlags savedFlags;
    Color savedBg;
    Color savedAmbient;
    AmbientMode savedAmbientMode;
    bool savedFog;
    Material savedSkybox;
    Color savedFogColor;
    bool envSaved;

    Transform groveRoot;
    EnergyGroveField field;
    Camera cam;
    bool built;

    static readonly Color BgColor = new Color(0.008f, 0.039f, 0.024f, 1f); // ~#020a06
    static readonly Color AmbientColor = new Color(0.08f, 0.2f, 0.14f, 1f);

    const float OverlayDistanceBias = 2.2f;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Bootstrap()
    {
        if (instance != null) return;
        var go = new GameObject("EnergyGroveAtmosphere");
        Object.DontDestroyOnLoad(go);
        instance = go.AddComponent<EnergyGroveAtmosphere>();
    }

    public static void SetActive(bool on)
    {
        if (instance == null) Bootstrap();
        wantActive = on;
        if (on)
            instance.Activate();
        else
            instance.Deactivate();
    }

    void LateUpdate()
    {
        if (!wantActive) return;
        EnforceCameraAndEnv();
        FollowCamera();
    }

    void Activate()
    {
        EnsureBuilt();
        if (groveRoot != null)
            groveRoot.gameObject.SetActive(true);
        if (field != null)
            field.enabled = true;
        SaveEnvOnce();
        EnforceCameraAndEnv();
        FollowCamera();
        Debug.Log("[EnergyGroveAtmosphere] active");
    }

    void Deactivate()
    {
        if (groveRoot != null)
            groveRoot.gameObject.SetActive(false);
        if (field != null)
            field.enabled = false;
        RestoreEnv();
        Debug.Log("[EnergyGroveAtmosphere] inactive");
    }

    void EnsureBuilt()
    {
        if (built) return;
        cam = FindMainCam();
        if (cam == null) return;

        float dist = ResolveBackdropDistance(cam);
        groveRoot = new GameObject("EnergyGroveRoot").transform;
        groveRoot.SetParent(transform, false);

        // Sit in a plane behind gameplay, slightly below center so roots hang under board
        var fieldGo = new GameObject("EnergyGroveField");
        fieldGo.transform.SetParent(groveRoot, false);
        field = fieldGo.AddComponent<EnergyGroveField>();
        field.EnsureBuilt();
        field.SetMasterGrow(1f);

        // Scale / place relative to camera framing
        fieldGo.transform.localPosition = new Vector3(0f, -0.6f, dist);
        fieldGo.transform.localRotation = Quaternion.identity;
        fieldGo.transform.localScale = Vector3.one * 0.55f;

        built = true;
    }

    void FollowCamera()
    {
        if (groveRoot == null) return;
        cam = FindMainCam();
        if (cam == null) return;

        // Keep grove locked in camera space so it always fills backdrop
        float dist = ResolveBackdropDistance(cam);
        groveRoot.position = cam.transform.position;
        groveRoot.rotation = cam.transform.rotation;
        if (field != null)
        {
            field.transform.localPosition = new Vector3(0f, -0.55f, dist);
            field.transform.localRotation = Quaternion.identity;
        }
    }

    static float ResolveBackdropDistance(Camera cam)
    {
        float d = 8f;
        // Prefer slightly in front of far clip / behind typical board
        if (cam != null)
            d = Mathf.Clamp(cam.farClipPlane * 0.15f, 6f, 14f);
        return Mathf.Max(5.5f, d - OverlayDistanceBias);
    }

    void EnforceCameraAndEnv()
    {
        cam = FindMainCam();
        if (cam != null)
        {
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = BgColor;
        }
        RenderSettings.skybox = null;
        RenderSettings.fog = false;
        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.ambientLight = AmbientColor;
        RenderSettings.ambientIntensity = 1f;
        RenderSettings.reflectionIntensity = 0f;
    }

    void SaveEnvOnce()
    {
        if (envSaved) return;
        cam = FindMainCam();
        if (cam != null)
        {
            savedFlags = cam.clearFlags;
            savedBg = cam.backgroundColor;
        }
        savedAmbientMode = RenderSettings.ambientMode;
        savedAmbient = RenderSettings.ambientLight;
        savedFog = RenderSettings.fog;
        savedFogColor = RenderSettings.fogColor;
        savedSkybox = RenderSettings.skybox;
        envSaved = true;
    }

    void RestoreEnv()
    {
        if (!envSaved) return;
        cam = FindMainCam();
        if (cam != null)
        {
            cam.clearFlags = savedFlags;
            cam.backgroundColor = savedBg;
        }
        RenderSettings.ambientMode = savedAmbientMode;
        RenderSettings.ambientLight = savedAmbient;
        RenderSettings.fog = savedFog;
        RenderSettings.fogColor = savedFogColor;
        RenderSettings.skybox = savedSkybox;
        envSaved = false;
    }

    static Camera FindMainCam()
    {
        Camera c = Camera.main;
        if (c != null) return c;
        var cams = Object.FindObjectsOfType<Camera>();
        for (int i = 0; i < cams.Length; i++)
        {
            if (cams[i] != null && cams[i].CompareTag("MainCamera"))
                return cams[i];
        }
        return cams != null && cams.Length > 0 ? cams[0] : null;
    }
}
