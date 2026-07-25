// SPDX-License-Identifier: MIT
// Copyright (c) 2026 boom-cube contributors
#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>
/// MIT 本地配乐生成窗口：预设 / prompt → 预听 → 导出到 Resources/music/Level_X/Main_Audio.wav
/// </summary>
public class MitMusicGenWindow : EditorWindow
{
    int musicLevelId = 2;
    MitProceduralMusicGen.Preset preset = MitProceduralMusicGen.Preset.BoomCubeEnergy;
    string prompt = "energy arcade boom cube";
    float durationSec = 16f;
    int seed = 20260724;
    int sampleRate = 44100;

    AudioClip previewClip;
    AudioSource previewSource;
    string lastStatus = "";

    [MenuItem("Tools/MIT MusicGen/Open Generator")]
    public static void Open()
    {
        var win = GetWindow<MitMusicGenWindow>("MIT MusicGen");
        win.minSize = new Vector2(420, 360);
        win.Show();
    }

    [MenuItem("Tools/MIT MusicGen/Export Level 2 BoomCubeEnergy")]
    public static void ExportLevel2Quick()
    {
        var settings = MitProceduralMusicGen.Settings.Default(MitProceduralMusicGen.Preset.BoomCubeEnergy);
        settings.durationSec = 16f;
        settings.seed = 20260724;
        settings.prompt = "energy arcade boom cube";
        string rel = ExportMainAudio(2, settings, out string abs);
        AssetDatabase.Refresh();
        Debug.Log($"[MIT MusicGen] Exported Level_2 Main_Audio → {abs}");
        EditorUtility.DisplayDialog("MIT MusicGen", "已导出第二关 Main_Audio.wav\n" + rel, "OK");
    }

    [MenuItem("Tools/MIT MusicGen/Export Level 2 Cyberpunk")]
    public static void ExportLevel2Cyberpunk()
    {
        var settings = MitProceduralMusicGen.Settings.Default(MitProceduralMusicGen.Preset.Cyberpunk);
        settings.durationSec = 16f;
        settings.seed = 20260724;
        settings.prompt = "cyberpunk neon rain";
        string rel = ExportMainAudio(2, settings, out string abs);
        AssetDatabase.Refresh();
        Debug.Log($"[MIT MusicGen] Exported Level_2 Cyberpunk Main_Audio → {abs}");
        EditorUtility.DisplayDialog("MIT MusicGen", "已导出第二关赛博朋克 Main_Audio.wav\n" + rel, "OK");
    }

    [MenuItem("Tools/MIT MusicGen/Export 8-bit SFX (Land/Transform/Move/Clear/Wall)")]
    public static void ExportBitSfx()
    {
        string absDir = Path.Combine(Application.dataPath, "Resources", "Sfx", "8bit");
        if (!Directory.Exists(absDir))
            Directory.CreateDirectory(absDir);

        ExportOneSfx(MitBitSfxGen.Kind.Land, Path.Combine(absDir, "land.wav"));
        ExportOneSfx(MitBitSfxGen.Kind.Transform, Path.Combine(absDir, "transform.wav"));
        ExportOneSfx(MitBitSfxGen.Kind.Move, Path.Combine(absDir, "move.wav"));
        ExportOneSfx(MitBitSfxGen.Kind.Clear, Path.Combine(absDir, "clear.wav"));
        ExportOneSfx(MitBitSfxGen.Kind.ClearChord, Path.Combine(absDir, "clear_chord.wav"));
        ExportOneSfx(MitBitSfxGen.Kind.ClearGain, Path.Combine(absDir, "clear_gain.wav"));
        ExportOneSfx(MitBitSfxGen.Kind.Wall, Path.Combine(absDir, "wall.wav"));
        ExportOneSfx(MitBitSfxGen.Kind.Ui, Path.Combine(absDir, "ui.wav"));

        AssetDatabase.Refresh();
        EditorUtility.DisplayDialog(
            "MIT MusicGen",
            "已导出科技风 SFX 到 Assets/Resources/Sfx/8bit/\n运行时默认走生成器，不依赖旧 wav。",
            "OK");
    }

    static void ExportOneSfx(MitBitSfxGen.Kind kind, string absPath)
    {
        float[] pcm = MitBitSfxGen.GeneratePcm(kind);
        WavWriter.WriteMono16(absPath, pcm, MitBitSfxGen.GetSampleRate());
        Debug.Log("[MitBitSfx] " + absPath);
    }

    void OnDisable()
    {
        StopPreview();
        if (previewSource != null)
        {
            DestroyImmediate(previewSource.gameObject);
            previewSource = null;
        }
    }

    void OnGUI()
    {
        EditorGUILayout.LabelField("MIT 本地程序化配乐（可商用）", EditorStyles.boldLabel);
        EditorGUILayout.HelpBox(
            "不使用 Meta MusicGen 权重（CC-BY-NC）。本工具为 MIT 程序化生成，适配 Unity 2021.3。\n导出后会优先被 FourStemMusicController 的 Main_Audio 单曲模式加载。",
            MessageType.Info);

        musicLevelId = EditorGUILayout.IntField("Music Level Id", musicLevelId);
        preset = (MitProceduralMusicGen.Preset)EditorGUILayout.EnumPopup("Preset", preset);
        prompt = EditorGUILayout.TextField("Prompt (optional)", prompt);
        durationSec = EditorGUILayout.Slider("Duration (sec)", durationSec, 4f, 30f);
        seed = EditorGUILayout.IntField("Seed", seed);
        sampleRate = EditorGUILayout.IntPopup("Sample Rate", sampleRate, new[] { "44100", "48000" }, new[] { 44100, 48000 });

        EditorGUILayout.Space(8);
        using (new EditorGUILayout.HorizontalScope())
        {
            if (GUILayout.Button("Use Prompt → Preset", GUILayout.Height(28)))
                preset = MitProceduralMusicGen.PresetFromPrompt(prompt);

            if (GUILayout.Button("Generate + Preview", GUILayout.Height(28)))
                GenerateAndPreview();
        }

        using (new EditorGUILayout.HorizontalScope())
        {
            if (GUILayout.Button("Stop Preview", GUILayout.Height(28)))
                StopPreview();

            GUI.backgroundColor = new Color(0.45f, 0.85f, 0.55f);
            if (GUILayout.Button("Export Main_Audio.wav", GUILayout.Height(28)))
                ExportCurrent();
            GUI.backgroundColor = Color.white;
        }

        if (!string.IsNullOrEmpty(lastStatus))
            EditorGUILayout.HelpBox(lastStatus, MessageType.None);
    }

    MitProceduralMusicGen.Settings BuildSettings()
    {
        return new MitProceduralMusicGen.Settings
        {
            preset = preset,
            durationSec = durationSec,
            sampleRate = sampleRate,
            seed = seed,
            prompt = prompt
        };
    }

    void GenerateAndPreview()
    {
        StopPreview();
        var settings = BuildSettings();
        previewClip = MitProceduralMusicGen.GenerateClip(settings, "MitPreview");
        EnsurePreviewSource();
        previewSource.clip = previewClip;
        previewSource.loop = true;
        previewSource.Play();
        lastStatus = $"Preview playing · {settings.preset} · {settings.durationSec:0.#}s · seed {settings.seed}";
    }

    void ExportCurrent()
    {
        var settings = BuildSettings();
        string rel = ExportMainAudio(musicLevelId, settings, out string abs);
        AssetDatabase.Refresh();
        lastStatus = $"Exported:\n{rel}\n{abs}";
        EditorUtility.DisplayDialog("MIT MusicGen", "导出成功：\n" + rel, "OK");
    }

    static string ExportMainAudio(int levelId, MitProceduralMusicGen.Settings settings, out string absolutePath)
    {
        float[] pcm = MitProceduralMusicGen.GeneratePcm(settings);
        string relDir = $"Assets/Resources/music/Level_{levelId}";
        string relPath = $"{relDir}/Main_Audio.wav";
        string absDir = Path.Combine(Application.dataPath, "Resources", "music", $"Level_{levelId}");
        if (!Directory.Exists(absDir))
            Directory.CreateDirectory(absDir);

        // 避免同名 mp3/wav 冲突：导出 wav 时移除同目录 Main_Audio.mp3
        string mp3Abs = Path.Combine(absDir, "Main_Audio.mp3");
        if (File.Exists(mp3Abs))
            File.Delete(mp3Abs);
        string mp3Meta = mp3Abs + ".meta";
        if (File.Exists(mp3Meta))
            File.Delete(mp3Meta);

        absolutePath = Path.Combine(absDir, "Main_Audio.wav");
        WavWriter.WriteMono16(absolutePath, pcm, settings.sampleRate);
        return relPath;
    }

    void EnsurePreviewSource()
    {
        if (previewSource != null) return;
        var go = EditorUtility.CreateGameObjectWithHideFlags(
            "MitMusicGenPreview",
            HideFlags.HideAndDontSave,
            typeof(AudioSource));
        previewSource = go.GetComponent<AudioSource>();
        previewSource.playOnAwake = false;
    }

    void StopPreview()
    {
        if (previewSource != null && previewSource.isPlaying)
            previewSource.Stop();
    }
}
#endif
