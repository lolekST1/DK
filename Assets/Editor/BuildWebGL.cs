using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace DK.EditorTools
{
    /// <summary>
    /// WebGL build entry point. Usable from the menu, or headless from CI/CLI:
    ///
    ///   Unity -quit -batchmode -nographics -projectPath . -executeMethod DK.EditorTools.BuildWebGL.Build
    /// </summary>
    public static class BuildWebGL
    {
        const string OutputPath = "Builds/WebGL";

        [MenuItem("Grimburrow/Build WebGL")]
        public static void Build()
        {
            // The asset is usually created on first Editor load, long before a build, so tune
            // it here as well: this is the run where the settings actually show.
            ProjectAutoSetup.TuneRendering(UnityEngine.Rendering.GraphicsSettings.defaultRenderPipeline);

            var scenes = EditorBuildSettings.scenes
                .Where(scene => scene.enabled)
                .Select(scene => scene.path)
                .ToArray();

            if (scenes.Length == 0)
            {
                Debug.LogError("[DK] No enabled scenes in Build Settings — nothing to build.");
                if (InBatchMode) EditorApplication.Exit(1);
                return;
            }

            ApplyPlayerSettings();
            Directory.CreateDirectory(OutputPath);

            var options = new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = OutputPath,
                target = BuildTarget.WebGL,
                targetGroup = BuildTargetGroup.WebGL,
                options = BuildOptions.None,
            };

            // Only for the build: the project keeps its own number, or every build would leave a change behind.
            string kept = PlayerSettings.bundleVersion;
            PlayerSettings.bundleVersion = Version(kept);
            Debug.Log("[DK] Version " + PlayerSettings.bundleVersion);
            BuildReport report;
            try { report = BuildPipeline.BuildPlayer(options); }
            finally { PlayerSettings.bundleVersion = kept; }

            var summary = report.summary;

            if (summary.result == BuildResult.Succeeded)
            {
                Debug.Log($"[DK] WebGL build succeeded: {summary.totalSize / (1024 * 1024)} MB in {OutputPath}");
                return;
            }

            Debug.LogError($"[DK] WebGL build failed: {summary.result} ({summary.totalErrors} errors)");
            if (InBatchMode) EditorApplication.Exit(1);
        }

        /// <summary>
        /// Day and commit the build is made from, with a plus when there was more in the folder than that
        /// commit. The menu shows it, so that one look tells which build a page is serving.
        /// </summary>
        static string Version(string otherwise)
        {
            string commit = Git("log -1 --date=format:%Y.%m.%d --format=\"%cd %h\"");
            return commit == "" ? otherwise : commit + (Git("status --porcelain -- Assets Packages") == "" ? "" : "+");
        }

        static string Git(string arguments)
        {
            try
            {
                using var git = System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo("git", arguments)
                {
                    UseShellExecute = false,
                    CreateNoWindow = true,
                    RedirectStandardOutput = true,
                });
                string said = git.StandardOutput.ReadToEnd().Trim();
                git.WaitForExit();
                return git.ExitCode == 0 ? said : "";
            }
            catch (System.ComponentModel.Win32Exception)
            {
                return "";
            }
        }

        static void ApplyPlayerSettings()
        {
            PlayerSettings.companyName = "DK Prototype";
            PlayerSettings.productName = "Grimburrow";

            // Brotli, unpacked by the loader itself. It costs a moment at startup and in return
            // the build still serves straight off any static host (and off `python -m
            // http.server`) with no Content-Encoding configuration.
            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Brotli;
            PlayerSettings.WebGL.decompressionFallback = true;
            // Off on purpose. It caches the data file in IndexedDB, and a rebuilt player
            // served from the same URL can come back with the previous build's contents —
            // which is indistinguishable from "the fix did not work".
            PlayerSettings.WebGL.dataCaching = false;
            // Keeping thrown exceptions costs a little size but means a misbehaving build
            // reports something in the browser console instead of failing silently.
            PlayerSettings.WebGL.exceptionSupport = WebGLExceptionSupport.ExplicitlyThrownExceptionsOnly;
            PlayerSettings.WebGL.template = "PROJECT:DK";
            PlayerSettings.runInBackground = true;

            PlayerSettings.SetScriptingBackend(NamedBuildTarget.WebGL, ScriptingImplementation.IL2CPP);
            PlayerSettings.SetIl2CppCompilerConfiguration(NamedBuildTarget.WebGL, Il2CppCompilerConfiguration.Master);
            PlayerSettings.SetIl2CppCodeGeneration(NamedBuildTarget.WebGL, Il2CppCodeGeneration.OptimizeSize);
            PlayerSettings.SetManagedStrippingLevel(NamedBuildTarget.WebGL, ManagedStrippingLevel.High);
            PlayerSettings.stripEngineCode = true;
        }

        static bool InBatchMode => Application.isBatchMode;
    }
}
