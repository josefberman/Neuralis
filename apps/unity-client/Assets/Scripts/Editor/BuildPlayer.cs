#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Neuralis.Editor
{
    public static class BuildPlayer
    {
        public static void WebGL()
        {
            ProjectSetup.Configure();
            var dest = WebRoot();
            Directory.CreateDirectory(dest);
            Switch(BuildTarget.WebGL);
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { "Assets/Scenes/Village.unity" },
                locationPathName = dest,
                target = BuildTarget.WebGL,
                options = BuildOptions.CompressWithLz4,
            });
            Log(report, dest);
        }

        public static void Win64()
        {
            ProjectSetup.Configure();
            var dest = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Builds", "win64"));
            Directory.CreateDirectory(dest);
            Switch(BuildTarget.StandaloneWindows64);
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { "Assets/Scenes/Village.unity" },
                locationPathName = Path.Combine(dest, "Neuralis.exe"),
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.CompressWithLz4,
            });
            Log(report, dest);
        }

        static void Switch(BuildTarget target)
        {
            var group = BuildPipeline.GetBuildTargetGroup(target);
            if (EditorUserBuildSettings.activeBuildTarget != target)
                EditorUserBuildSettings.SwitchActiveBuildTarget(group, target);
        }

        static string WebRoot()
        {
            return Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "server", "public"));
        }

        static void Log(BuildReport report, string dest)
        {
            var summary = report.summary;
            Debug.Log($"BuildPlayer {summary.platform} result={summary.result} size={summary.totalSize} dest={dest}");
            if (summary.result != BuildResult.Succeeded)
                throw new System.Exception("Build failed: " + summary.result);
        }
    }
}
#endif
