// SPDX-License-Identifier: MIT
// Copyright (c) 2026 boom-cube contributors
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// 第 1 关纯黑背景：只改相机/天空/雾，不隐藏墙、地面、house4 玩法几何。
/// 冷启动时存一份 baseline，避免 L2 赛博污染后再 Apply 时把脏状态当成还原基线。
/// </summary>
public class Level1BlackBackdrop : MonoBehaviour
{
    static Level1BlackBackdrop instance;
    static bool wantActive;

    CameraClearFlags coldFlags;
    Color coldBg;
    Color coldAmbient;
    AmbientMode coldAmbientMode;
    bool coldFog;
    Material coldSkybox;
    Color coldFogColor;
    bool coldBaselineSaved;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Bootstrap()
    {
        if (instance != null) return;
        var go = new GameObject("Level1BlackBackdrop");
        Object.DontDestroyOnLoad(go);
        instance = go.AddComponent<Level1BlackBackdrop>();
        instance.CaptureColdBaseline();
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
        if (!coldBaselineSaved)
            CaptureColdBaseline();
        EnforceCameraAndEnv();
    }

    void RestoreNow()
    {
        if (!coldBaselineSaved) return;

        Camera cam = FindMainCam();
        if (cam != null)
        {
            cam.clearFlags = coldFlags;
            cam.backgroundColor = coldBg;
        }
        RenderSettings.ambientMode = coldAmbientMode;
        RenderSettings.ambientLight = coldAmbient;
        RenderSettings.fog = coldFog;
        RenderSettings.fogColor = coldFogColor;
        RenderSettings.skybox = coldSkybox;
    }

    void CaptureColdBaseline()
    {
        if (coldBaselineSaved) return;
        Camera cam = FindMainCam();
        if (cam != null)
        {
            coldFlags = cam.clearFlags;
            coldBg = cam.backgroundColor;
        }
        else
        {
            coldFlags = CameraClearFlags.Skybox;
            coldBg = Color.black;
        }
        coldAmbientMode = RenderSettings.ambientMode;
        coldAmbient = RenderSettings.ambientLight;
        coldFog = RenderSettings.fog;
        coldFogColor = RenderSettings.fogColor;
        coldSkybox = RenderSettings.skybox;
        coldBaselineSaved = true;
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
        // 第二章黑底需要更亮环境光，否则金属块容易「融进」背景
        if (ChapterUtil.IsChapter2)
            RenderSettings.ambientLight = new Color(0.55f, 0.55f, 0.6f, 1f);
        else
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
