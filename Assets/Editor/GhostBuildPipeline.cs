using System;
using System.IO;
using System.IO.Compression;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Ghost.EditorTools
{
    public static class GhostBuildPipeline
    {
        const string BuildExePath = "Builds/Windows/GhostInTheSuite.exe";
        const string AssetsZipPath = "Builds/GhostInTheSuite_Assets.zip";

        [MenuItem("Ghost/Verify Score & Systems")]
        public static void VerifySystems()
        {
            ScoreRules.Verify();

            Loadout[] bundles = BundleGenerator.RollThree();
            if (bundles == null || bundles.Length != 3)
                throw new Exception("BundleGenerator.RollThree() did not return 3 bundles.");

            AudioCatalog audioCatalog = Resources.Load<AudioCatalog>("AudioCatalog");
            if (audioCatalog == null)
                throw new Exception("Resources/AudioCatalog.asset is missing. Run Ghost/Rebuild UI Scenes & Prefabs.");

            if (EditorBuildSettings.scenes == null || EditorBuildSettings.scenes.Length < 2)
                throw new Exception("EditorBuildSettings must include Main Menu and Mission scenes.");

            Debug.Log("[Ghost] Verification PASSED: ScoreRules, BundleGenerator (3 bundles), AudioCatalog, and BuildSettings OK.");
        }

        [MenuItem("Ghost/Build Windows (.exe)")]
        public static void BuildWindows()
        {
            VerifySystems();

            string buildFolder = Path.GetDirectoryName(BuildExePath);
            if (!string.IsNullOrEmpty(buildFolder)) Directory.CreateDirectory(buildFolder);

            string[] scenes = new string[EditorBuildSettings.scenes.Length];
            for (int i = 0; i < scenes.Length; i++)
                scenes[i] = EditorBuildSettings.scenes[i].path;

            var options = new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = BuildExePath,
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.None
            };

            BuildReport report = BuildPipeline.BuildPlayer(options);
            BuildSummary summary = report.summary;

            if (summary.result != BuildResult.Succeeded)
                throw new Exception($"Windows build failed: {summary.result} (errors: {summary.totalErrors})");

            Debug.Log($"[Ghost] Windows build SUCCEEDED: {BuildExePath} ({summary.totalSize / (1024f * 1024f):F1} MB, {summary.totalTime.TotalSeconds:F1}s)");
        }

        [MenuItem("Ghost/Export Assets ZIP")]
        public static void ExportAssetsZip()
        {
            Directory.CreateDirectory("Builds");
            if (File.Exists(AssetsZipPath)) File.Delete(AssetsZipPath);

            using (var archive = ZipFile.Open(AssetsZipPath, ZipArchiveMode.Create))
            {
                AddDirectoryToZip(archive, "Assets", "Assets");
                AddDirectoryToZip(archive, "ProjectSettings", "ProjectSettings");
                AddFileToZip(archive, "Packages/manifest.json", "Packages/manifest.json");
                AddFileToZip(archive, "Packages/packages-lock.json", "Packages/packages-lock.json");
            }

            long archiveSize = new FileInfo(AssetsZipPath).Length;
            Debug.Log($"[Ghost] Assets ZIP exported: {AssetsZipPath} ({archiveSize / (1024f * 1024f):F2} MB)");
        }

        public static void VerifyAndBuildCli()
        {
            GhostSceneBuilder.RebuildAll();
            BuildWindows();
            ExportAssetsZip();
        }

        static void AddFileToZip(ZipArchive archive, string filePath, string entryName)
        {
            if (!File.Exists(filePath)) return;
            archive.CreateEntryFromFile(filePath, entryName.Replace('\\', '/'), System.IO.Compression.CompressionLevel.Optimal);
        }

        static void AddDirectoryToZip(ZipArchive archive, string sourceDir, string entryPrefix)
        {
            if (!Directory.Exists(sourceDir)) return;
            foreach (string file in Directory.GetFiles(sourceDir, "*", SearchOption.AllDirectories))
            {
                string relativePath = Path.GetRelativePath(sourceDir, file);
                string archivePath = Path.Combine(entryPrefix, relativePath).Replace('\\', '/');
                archive.CreateEntryFromFile(file, archivePath, System.IO.Compression.CompressionLevel.Optimal);
            }
        }
    }
}
