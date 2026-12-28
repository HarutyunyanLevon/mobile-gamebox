using System;
using UnityEditor;
using UnityEditor.AddressableAssets.Settings;
using UnityEditor.Build.Reporting;

namespace Gamebox.Hub.Editor
{
    // Builds to Builds/. From the command line: -executeMethod Gamebox.Hub.Editor.Builds.AndroidDevelopment -buildTarget Android
    public static class Builds
    {
        [MenuItem("Gamebox/Build Android (development)")]
        public static void AndroidDevelopment() => Android(BuildOptions.Development);

        [MenuItem("Gamebox/Build Android (release)")]
        public static void AndroidRelease() => Android(BuildOptions.None);

        // Always from scratch: Unity patches an old .apk, and one with other bundles in it did not start ("Not enough storage space").
        static void Android(BuildOptions options)
        {
            AddressableAssetSettings.BuildPlayerContent(out var content);
            if (!string.IsNullOrEmpty(content.Error)) throw new Exception(content.Error);
            var report = BuildPipeline.BuildPlayer(EditorBuildSettings.scenes, "Builds/MobileGamebox.apk", BuildTarget.Android, options | BuildOptions.CleanBuildCache);
            if (report.summary.result != BuildResult.Succeeded) throw new Exception($"Build: {report.summary.result}");
        }
    }
}
