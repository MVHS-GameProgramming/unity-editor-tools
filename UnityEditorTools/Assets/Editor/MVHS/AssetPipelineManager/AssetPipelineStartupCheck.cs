using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace MVHS
{
    /// <summary>
    /// Runs automatically when Unity opens the project.
    ///
    /// Reads all manifest files to build a combined picture of what assets
    /// should exist, then compares against what's actually on disk.
    ///
    /// - Folder is empty + manifest says it should have files = WARN (needs import)
    /// - Folder is empty + no manifest mentions it = FINE (no one has added assets yet)
    ///
    /// This prevents students from accidentally saving scenes with broken
    /// references before importing the asset package.
    /// </summary>
    [InitializeOnLoad]
    public static class AssetPipelineStartupCheck
    {
        [MenuItem("Tools/MVHS/Utilities/Asset Pipeline Startup Check", false, 101)]
        public static void RunCheck()
        {
            RunStartupCheck(true);
        }

        static AssetPipelineStartupCheck()
        {
            EditorApplication.delayCall += () => RunStartupCheck(false);
        }

        private static void RunStartupCheck(bool showNoMissingDialog)
        {
            var expectedFiles = ManifestLoader.LoadCombinedManifest();
            var foldersNeedingImport = new List<string>();
            int totalExpectedFiles = 0;

            foreach (string folder in AssetPipelineConfig.projectFolders)
            {

                // Only flag it if a manifest says files should be here.
                bool hasManifestEntry = expectedFiles.ContainsKey(folder);

                if (hasManifestEntry)
                {
                    int missingCount = 0;

                    foreach (string expectedFile in expectedFiles[folder])
                    {
                        string root = Path.GetDirectoryName(Application.dataPath);
                        string fullFilePath = Path.Combine(root, expectedFile);

                        if (!File.Exists(fullFilePath))
                        {
                            missingCount++;
                        }
                    }

                    if (missingCount > 0)
                    {
                        foldersNeedingImport.Add($"  ⬇  {folder}  ({missingCount} missing file(s))");
                        totalExpectedFiles += missingCount;
                    }
                }
            }

            // Nothing missing — all clear.
            if (foldersNeedingImport.Count == 0)
            {
                if (showNoMissingDialog)
                {
                    EditorUtility.DisplayDialog(
                        title: "Asset Pipeline Startup Check",
                        message: "All assets in pipeline manifest accounted for.",
                        ok: "OK"
                        );
                }
                return;
            }


            string folderList = string.Join("\n", foldersNeedingImport);

            string message =
                "This project has asset folders that should contain files " +
                "according to the export manifests, but they are currently empty.\n\n" +
                folderList + "\n\n" +
                $"{totalExpectedFiles} total file(s) need to be imported.\n\n" +
                "DO NOT save any scenes or prefabs until you have imported " +
                "the asset package. Saving now will break asset references.\n\n" +
                "Go to Tools > Asset Package Manager to import.";

            bool openManager = EditorUtility.DisplayDialog(
                "⚠ Asset Import Required",
                message,
                "Open Pipeline Manager",
                "I Understand the Risk");

            if (openManager)
            {
                AssetPipelineManager.ShowWindow();
            }

            Debug.LogWarning(
                $"[AssetPackageStartupCheck] {foldersNeedingImport.Count} folder(s) need " +
                $"asset import ({totalExpectedFiles} files expected). " +
                "Do not save scenes until assets are imported.");
        }

    }
}