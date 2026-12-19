using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace SunkenCurse.EditorTools
{
    /// <summary>
    /// Produces Windows 64-bit standalone player builds from the command line or the menu.
    /// </summary>
    public static class SunkenCurseBuild
    {
        private const string OutputDir = "Build/Windows";
        private const string OutputExe = "TheSunkenCurse.exe";

        [MenuItem("SunkenCurse/Build/Windows 64-bit (Judge Fix Plus)")]
        public static void BuildWindowsJudgeFixPlus()
        {
            Build(new[] { "Assets/Scenes/SunkenCurse.unity" }, "Judge Fix Plus", "Build/JudgeFixPlus");
        }

        [MenuItem("SunkenCurse/Build/Windows 64-bit (Judge Fix)")]
        public static void BuildWindowsJudgeFix()
        {
            Build(new[] { "Assets/Scenes/SunkenCurse.unity" }, "Judge Fix", "Build/JudgeFix");
        }

        [MenuItem("SunkenCurse/Build/Windows 64-bit (Judge Playable)")]
        public static void BuildWindowsJudgePlayable()
        {
            Build(new[] { "Assets/Scenes/SunkenCurse.unity" }, "Judge Playable", "Build/JudgePlayable");
        }

        [MenuItem("SunkenCurse/Build/Windows 64-bit (Judges Final)")]
        public static void BuildWindowsJudgesFinal()
        {
            Build(new[] { "Assets/Scenes/SunkenCurse.unity" }, "Judges Final", "Build/JudgesFinal");
        }

        [MenuItem("SunkenCurse/Build/Windows 64-bit (Competition Polished)")]
        public static void BuildWindowsCompetitionPolished()
        {
            Build(new[] { "Assets/Scenes/SunkenCurse.unity" }, "Competition Polished", "Build/CompetitionPolished");
        }

        [MenuItem("SunkenCurse/Build/Windows 64-bit (Competition Ultimate)")]
        public static void BuildWindowsCompetitionUltimate()
        {
            Build(new[] { "Assets/Scenes/SunkenCurse.unity" }, "Competition Ultimate", "Build/CompetitionUltimate");
        }

        [MenuItem("SunkenCurse/Build/Windows 64-bit (Competition Final Plus)")]
        public static void BuildWindowsCompetitionFinalPlus()
        {
            Build(new[] { "Assets/Scenes/SunkenCurse.unity" }, "Competition Final Plus", "Build/CompetitionFinalPlus");
        }

        [MenuItem("SunkenCurse/Build/Windows 64-bit (Final Release)")]
        public static void BuildWindowsReleaseFinal()
        {
            Build(new[] { "Assets/Scenes/SunkenCurse.unity" }, "SunkenCurse Final", "Build/ReleaseFinal");
        }

        [MenuItem("SunkenCurse/Build/Windows 64-bit (Visual Release)")]
        public static void BuildWindowsVisual()
        {
            Build(new[] { "Assets/Scenes/SunkenCurse.unity" }, "SunkenCurse Visual", "Build/ReleaseVisual");
        }

        [MenuItem("SunkenCurse/Build/Windows 64-bit (Release Copy)")]
        public static void BuildWindowsRelease()
        {
            Build(new[] { "Assets/Scenes/SunkenCurse.unity" }, "SunkenCurse Release", "Build/Release");
        }

        [MenuItem("SunkenCurse/Build/Windows 64-bit (Final Scene)")]
        public static void BuildWindowsFinal()
        {
            Build(new[] { "Assets/Scenes/SunkenCurse.unity" }, "SunkenCurse");
        }

        [MenuItem("SunkenCurse/Build/Windows 64-bit (Test Scene)")]
        public static void BuildWindows()
        {
            Build(new[] { "Assets/Scenes/TestScene.unity" }, "TestScene");
        }

        [MenuItem("SunkenCurse/Build/Windows 64-bit (Gameplay Greybox)")]
        public static void BuildWindowsGreybox()
        {
            Build(new[] { "Assets/Scenes/GameplayGreybox.unity" }, "GameplayGreybox");
        }

        private static void Build(string[] scenes, string label, string outputDir = OutputDir)
        {
            try
            {
                PlayerSettings.companyName = "SunkenCurse";
                PlayerSettings.productName = "The Sunken Curse";

                string outputPath = Path.Combine(outputDir, OutputExe);
                Directory.CreateDirectory(outputDir);

                var options = new BuildPlayerOptions
                {
                    scenes = scenes,
                    locationPathName = outputPath,
                    target = BuildTarget.StandaloneWindows64,
                    targetGroup = BuildTargetGroup.Standalone,
                    options = BuildOptions.None
                };

                Debug.Log($"[SunkenCurse] Building {label} -> {outputPath}");

                BuildReport report = BuildPipeline.BuildPlayer(options);
                BuildSummary summary = report.summary;

                Debug.Log($"[SunkenCurse] Build result: {summary.result}, errors: {summary.totalErrors}, " +
                          $"size: {summary.totalSize} bytes, time: {summary.totalTime}, output: {summary.outputPath}");

                if (summary.result == BuildResult.Succeeded)
                {
                    EditorApplication.Exit(0);
                }
                else
                {
                    Debug.LogError("[SunkenCurse] Windows build FAILED.");
                    EditorApplication.Exit(1);
                }
            }
            catch (Exception ex)
            {
                Debug.LogError($"[SunkenCurse] Windows build failed ({label}): {ex}");
                EditorApplication.Exit(1);
            }
        }
    }
}
