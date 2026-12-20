using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Lumines.Editor
{
    /// <summary>
    /// Configures WebGL settings for static web hosting (GitHub Pages / Netlify / itch.io),
    /// refreshes all per-level prefabs & Shadertoy presets via LuminesProjectSetup, and builds WebGL.
    /// Invoked by GitHub Actions or from Unity menu: Lumines/Build WebGL.
    /// </summary>
    public static class WebGLBuildScript
    {
        private const string DefaultOutputDir = "build/WebGL";

        [MenuItem("Lumines/Build WebGL")]
        public static void BuildWebGLFromMenu()
        {
            PerformWebGLBuild(DefaultOutputDir);
        }

        /// <summary>
        /// Batchmode entry point for CI (`unity build --target WebGL --execute-method Lumines.Editor.WebGLBuildScript.BuildWebGL`).
        /// </summary>
        public static void BuildWebGL()
        {
            string outputDir = ResolveOutputPath();
            PerformWebGLBuild(outputDir);
        }

        private static void PerformWebGLBuild(string outputDir)
        {
            // Ensure all replaceable block prefabs, Shadertoy materials/presets, and LuminesMain.unity are fresh
            LuminesProjectSetup.SetupCompleteProject();

            // Configure WebGL settings that work out of the box on GitHub Pages & any static host
            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Gzip;
            PlayerSettings.WebGL.decompressionFallback = true;
            PlayerSettings.WebGL.dataCaching = true;
            PlayerSettings.defaultWebScreenWidth = 1280;
            PlayerSettings.defaultWebScreenHeight = 720;
            PlayerSettings.runInBackground = true;

            if (!Directory.Exists(outputDir))
            {
                Directory.CreateDirectory(outputDir);
            }

            string[] scenes = { "Assets/Scenes/LuminesMain.unity" };

            var options = new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = outputDir,
                target = BuildTarget.WebGL,
                options = BuildOptions.None
            };

            Debug.Log($"[WebGLBuildScript] Building WebGL player to: {outputDir}");
            BuildReport report = BuildPipeline.BuildPlayer(options);
            BuildSummary summary = report.summary;

            if (summary.result != BuildResult.Succeeded)
            {
                throw new Exception($"[WebGLBuildScript] WebGL build failed with result: {summary.result} (errors: {summary.totalErrors})");
            }

            Debug.Log($"[WebGLBuildScript] WebGL build succeeded! Output: {summary.outputPath} ({summary.totalSize / (1024f * 1024f):F2} MB)");
        }

        private static string ResolveOutputPath()
        {
            string[] args = Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length - 1; i++)
            {
                if (args[i] == "-buildOutput" || args[i] == "--output" || args[i] == "-customBuildPath")
                {
                    return args[i + 1];
                }
            }

            string envOut = Environment.GetEnvironmentVariable("WEBGL_BUILD_OUTPUT");
            if (!string.IsNullOrEmpty(envOut)) return envOut;

            return DefaultOutputDir;
        }
    }
}
