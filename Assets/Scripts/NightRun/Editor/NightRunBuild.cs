using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace NightRun.EditorTools
{
    /// <summary>
    /// Builds the Windows version of NIGHT//RUN.
    /// Editor only (this file is in an "Editor" folder, so it is not part of the game build).
    ///
    /// Two ways to use it:
    ///   1. In the editor: top menu NIGHT RUN > Build Windows.
    ///   2. Without the editor: double-click "Build NIGHT RUN.bat" in the Cyberpunk Game folder
    ///      (Unity must be closed). It runs BuildWindows() below in batch mode.
    ///
    /// The build goes to: Cyberpunk Game\NIGHT RUN Build\NIGHT RUN.exe
    /// </summary>
    public static class NightRunBuild
    {
        [MenuItem("NIGHT RUN/Build Windows")]
        public static void BuildWindows()
        {
            // Use the scenes ticked in Build Settings; fall back to the NightRun scene if the list is empty.
            string[] scenes = EditorBuildSettings.scenes
                .Where(s => s.enabled && File.Exists(s.path))
                .Select(s => s.path)
                .ToArray();
            if (scenes.Length == 0) scenes = new[] { "Assets/Scenes/NightRun.unity" };

            // Build folder sits next to the project folder (inside Cyberpunk Game).
            string projectFolder = Directory.GetParent(Application.dataPath).FullName;
            string buildFolder = Path.Combine(Directory.GetParent(projectFolder).FullName, "NIGHT RUN Build");
            Directory.CreateDirectory(buildFolder);

            var options = new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = Path.Combine(buildFolder, "NIGHT RUN.exe"),
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.None
            };

            BuildReport report = BuildPipeline.BuildPlayer(options);
            BuildSummary summary = report.summary;

            if (summary.result == BuildResult.Succeeded)
            {
                Debug.Log($"[NIGHT RUN] Build succeeded: {options.locationPathName} " +
                          $"({summary.totalSize / (1024 * 1024)} MB, {summary.totalTime.TotalSeconds:0}s)");
                if (Application.isBatchMode) EditorApplication.Exit(0);
            }
            else
            {
                Debug.LogError($"[NIGHT RUN] Build failed: {summary.result}, {summary.totalErrors} error(s). See the log.");
                if (Application.isBatchMode) EditorApplication.Exit(1);
            }
        }
    }
}
