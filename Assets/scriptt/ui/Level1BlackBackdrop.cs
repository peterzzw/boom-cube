// SPDX-License-Identifier: MIT
// Copyright (c) 2026 boom-cube contributors
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// 第 1 关纯黑背景：只改相机/天空/雾，不隐藏墙、地面、house4 玩法几何。
/// </summary>
public class Level1BlackBackdrop : MonoBehaviour
{
    static Level1BlackBackdrop instance;
    static bool wantActive;

    CameraClearFlags savedFlags;
    Color savedBg;
    Color savedAmbient;
    AmbientMode savedAmbientMode;
    bool savedFog;
    Material savedSkybox;
    Color savedFogColor;
    bool envSaved;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Bootstrap()
    {
        if (instance != null) return;
        var go = new GameObject("Level1BlackBackdrop");
        Object.DontDestroyOnLoad(go);
        instance = go.AddComponent<Level1BlackBackdrop>();
    }

    public static void Apply()
    {
        if (instance == null) Bootstrap();
        wantActive = true;
        instance.ApplyNow();
    }

    public static void Clear()
    {
        wantActive = false;
        if (instance != null)
            instance.RestoreNow();
    }

    void LateUpdate()
    {
        if (!wantActive) return;
        EnforceCameraAndEnv();
    }

    void ApplyNow()
    {
        SaveEnvOnce();
        EnforceCameraAndEnv();
    }

    void RestoreNow()
    {
        if (!envSaved) return;

        Camera cam = FindMainCam();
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

    void SaveEnvOnce()
    {
        if (envSaved) return;
        Camera cam = FindMainCam();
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

    void EnforceCameraAndEnv()
    {
        Camera cam = FindMainCam();
        if (cam != null)
        {
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Color.black;
        }

        RenderSettings.skybox = null;
        RenderSettings.fog = false;
        RenderSettings.ambientMode = AmbientMode.Flat;
        // 够照亮墙/方块，背景仍是相机清出的纯黑
        RenderSettings.ambientLight = new Color(0.28f, 0.28f, 0.3f, 1f);
        RenderSettings.ambientIntensity = 1f;
        RenderSettings.reflectionIntensity = 0f;
    }

    static Camera FindMainCam()
    {
        Camera cam = Camera.main;
        if (cam != null) return cam;
        var cams = Object.FindObjectsOfType<Camera>();
        for (int i = 0; i < cams.Length; i++)
        {
            if (cams[i] != null && cams[i].CompareTag("MainCamera"))
                return cams[i];
        }
        return cams != null && cams.Length > 0 ? cams[0] : null;
    }
}
