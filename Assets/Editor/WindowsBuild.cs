using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;

namespace BalanceBall.Editor
{
    public static class WindowsBuild
    {
        [MenuItem("Balance Ball/Build Windows")]
        public static void Build()
        {
            const string output = "Builds/Windows/BalanceBall.exe";
            Directory.CreateDirectory(Path.GetDirectoryName(output));
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = Array.ConvertAll(Array.FindAll(EditorBuildSettings.scenes, scene => scene.enabled),
                    scene => scene.path),
                locationPathName = output,
                target = BuildTarget.StandaloneWindows64
            });
            if (report.summary.result != BuildResult.Succeeded)
                throw new BuildFailedException($"Windows build finished with {report.summary.result}.");
        }

    }
}
