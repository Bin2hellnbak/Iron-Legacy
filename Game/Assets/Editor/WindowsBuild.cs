using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Titanium
{
    public static class WindowsBuild
    {
        // Shared by the Unity CLI and GameCI. Do not depend on the active scene.
        public static void Build()
        {
            if (PlayerSettings.SplashScreen.show || PlayerSettings.SplashScreen.showUnityLogo)
                throw new InvalidOperationException("Disable the Unity splash and logo in Player Settings.");
            PlayerSettings.companyName = "Titanium Man";
            PlayerSettings.productName = "Titanium Man";
            PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
            PlayerSettings.defaultScreenWidth = 1280;
            PlayerSettings.defaultScreenHeight = 720;
            PlayerSettings.resizableWindow = true;

            string[] scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
            if (scenes.Length == 0) throw new InvalidOperationException("No enabled scenes.");
            const string output = "Builds/Windows/TitaniumMan.exe";
            if (Directory.Exists("Builds/Windows") && Directory.GetFileSystemEntries("Builds/Windows").Length != 0)
                throw new IOException("Use an empty Builds/Windows directory to avoid stale binaries.");

            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = scenes,
                target = BuildTarget.StandaloneWindows64,
                locationPathName = output,
                options = BuildOptions.StrictMode
            });
            if (report == null || report.summary.result != BuildResult.Succeeded ||
                report.summary.totalErrors != 0 || !File.Exists(output))
                throw new InvalidOperationException("Windows player build failed. See the first Unity error above.");
            Debug.Log("Windows player built: " + report.summary.outputPath);
        }
    }
}
