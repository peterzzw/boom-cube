using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

/// <summary>
/// 菜单一键打包；也可命令行：
/// Unity.exe -batchmode -quit -projectPath &lt;proj&gt; -executeMethod BuildPlayerMenu.BuildWindows64Cli
/// </summary>
public static class BuildPlayerMenu
{
    const string WinOut = "Builds/Windows/boomcube.exe";

    [MenuItem("Build/Windows 64 (boomcube)")]
    public static void BuildWindows64()
    {
        BuildWindows64Internal(openFolder: true);
    }

    /// <summary>供 -executeMethod 调用（batchmode）。</summary>
    public static void BuildWindows64Cli()
    {
        bool ok = BuildWindows64Internal(openFolder: false);
        EditorApplication.Exit(ok ? 0 : 1);
    }

    static bool BuildWindows64Internal(bool openFolder)
    {
        string projectRoot = Directory.GetParent(Application.dataPath).FullName;
        string exePath = Path.Combine(projectRoot, WinOut.Replace('/', Path.DirectorySeparatorChar));
        string dir = Path.GetDirectoryName(exePath);
        Directory.CreateDirectory(dir);

        var scenes = EditorBuildSettings.scenes;
        if (scenes == null || scenes.Length == 0)
        {
            Debug.LogError("[Build] EditorBuildSettings 里没有场景。");
            return false;
        }

        var opts = new BuildPlayerOptions
        {
            scenes = GetEnabledScenePaths(scenes),
            locationPathName = exePath,
            target = BuildTarget.StandaloneWindows64,
            options = BuildOptions.None
        };

        Debug.Log("[Build] 开始打包 Windows64 → " + exePath);
        BuildReport report = BuildPipeline.BuildPlayer(opts);
        BuildSummary summary = report.summary;

        if (summary.result == BuildResult.Succeeded)
        {
            Debug.Log("[Build] 成功: " + exePath + "  大小约 " + (summary.totalSize / (1024 * 1024)) + " MB");
            if (openFolder)
                EditorUtility.RevealInFinder(exePath);
            return true;
        }

        Debug.LogError("[Build] 失败: " + summary.result);
        return false;
    }

    static string[] GetEnabledScenePaths(EditorBuildSettingsScene[] scenes)
    {
        var list = new System.Collections.Generic.List<string>();
        for (int i = 0; i < scenes.Length; i++)
        {
            if (scenes[i] != null && scenes[i].enabled)
                list.Add(scenes[i].path);
        }
        return list.ToArray();
    }
}
