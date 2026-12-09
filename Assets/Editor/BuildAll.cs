using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

public static class BuildAll
{
    [MenuItem("Build/Build Windows + Linux")]
    static void Build()
    {
        string parent = EditorUtility.OpenFolderPanel("Choose where to put the jetgame folder", "", "");
        if (string.IsNullOrEmpty(parent)) return;
        string root = Path.Combine(parent, "jetgame");

        string name = PlayerSettings.productName;
        bool ok = BuildOne(BuildTarget.StandaloneWindows64, Path.Combine(root, "windows", name + ".exe"))
               && BuildOne(BuildTarget.StandaloneLinux64, Path.Combine(root, "linux", name + ".x86_64"));
        if (ok) EditorUtility.RevealInFinder(root);
    }

    static bool BuildOne(BuildTarget target, string path)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path));
        var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
        {
            scenes = EditorBuildSettingsScene.GetActiveSceneList(EditorBuildSettings.scenes),
            locationPathName = path,
            target = target,
            targetGroup = BuildTargetGroup.Standalone,
        });
        bool ok = report.summary.result == BuildResult.Succeeded;
        Debug.Log($"{target} build {report.summary.result}: {path}");
        string burstDebug = Path.Combine(Path.GetDirectoryName(path), Path.GetFileNameWithoutExtension(path) + "_BurstDebugInformation_DoNotShip");
        if (Directory.Exists(burstDebug)) Directory.Delete(burstDebug, true);
        return ok;
    }
}
