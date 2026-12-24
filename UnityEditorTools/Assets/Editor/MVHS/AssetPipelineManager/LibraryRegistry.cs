using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;



namespace MVHS
{

    /// <summary>One library listed in Assets/Project/Libraries/library.json.</summary>
    [Serializable]
    public class LibraryEntry
    {
        public string name = "";     // must match the folder name under Libraries/
        public string source = "";   // link or URL to where the library came from
        public string version = "";
        public string purpose = "";  // why the project uses it
    }

    /// <summary>Wrapper so JsonUtility can read the top-level list.</summary>
    [Serializable]
    public class LibraryRegistryFile
    {
        public List<LibraryEntry> libraries = new List<LibraryEntry>();
    }

    public class LibraryCheckResult
    {
        public List<string> errors = new List<string>();     // block the Pre-PR checklist
        public List<string> warnings = new List<string>();   // shown, but do not block
        public int libraryCount;                              // folders found under Libraries/

        public bool Passed { get { return errors.Count == 0; } }
    }

    /// <summary>
    /// Every folder directly under Assets/Project/Libraries/ must be documented in
    /// Assets/Project/Libraries/library.json. 
    /// Checks completeness, not truth: a reviewer confirms the source is real.
    /// </summary>
    public static class LibraryRegistry
    {

        private const string SeedContent = "{\n    \"libraries\": []\n}\n";

        /// <summary>
        /// Creates an empty library.json if there isn't one. Returns true if it was created.
        /// Call from the Project Directory Creator, before AssetDatabase.Refresh().
        /// </summary>
        public static bool EnsureRegistryExists()
        {
            string folderDisk = AssetPipelineConfig.GetDiskPath(AssetPipelineConfig.LibrariesFolder);
            if (!Directory.Exists(folderDisk))
            {
                Directory.CreateDirectory(folderDisk);
            }

            string fileDisk = AssetPipelineConfig.GetDiskPath(AssetPipelineConfig.LibraryRegistryPath);
            if (File.Exists(fileDisk))
            {
                return false;
            }

            File.WriteAllText(fileDisk, SeedContent);
            return true;
        }

        public static LibraryCheckResult Check()
        {
            LibraryCheckResult result = new LibraryCheckResult();
            string folderDisk = AssetPipelineConfig.GetDiskPath(AssetPipelineConfig.LibrariesFolder);
            string fileDisk = AssetPipelineConfig.GetDiskPath(AssetPipelineConfig.LibraryRegistryPath);

            // 1. What is actually on disk under Libraries/
            List<string> folderNames = new List<string>();
            if (Directory.Exists(folderDisk))
            {
                foreach (string dir in Directory.GetDirectories(folderDisk))
                {
                    string folderName = Path.GetFileName(dir);
                    if (IsHiddenByUnity(folderName))
                    {
                        continue;
                    }
                    folderNames.Add(folderName);
                }

                foreach (string file in Directory.GetFiles(folderDisk))
                {
                    string fileName = Path.GetFileName(file);
                    if (fileName == AssetPipelineConfig.LibraryRegistryFileName || 
                        fileName.EndsWith(".meta", StringComparison.OrdinalIgnoreCase) || 
                        IsHiddenByUnity(fileName))
                    {
                        continue;
                    }
                    result.errors.Add($"Libraries/{fileName}: loose file. Each library must be in its own folder, like Libraries/<LibraryName>/.");
                }
            }
            result.libraryCount = folderNames.Count;

            // 2. The registry file
            if (!File.Exists(fileDisk))
            {
                if (folderNames.Count > 0)
                {
                    result.errors.Add($"{AssetPipelineConfig.LibraryRegistryPath} is missing. Run Tools > MVHS > Project Directory Creator to create it, then add an entry for each library.");
                }
                return result;
            }

            LibraryRegistryFile registry;
            try
            {
                registry = JsonUtility.FromJson<LibraryRegistryFile>(File.ReadAllText(fileDisk));
            }
            catch (Exception e)
            {
                result.errors.Add($"{AssetPipelineConfig.LibraryRegistryFileName} is not valid JSON: {e.Message}");
                return result;
            }

            if (registry == null || registry.libraries == null)
            {
                result.errors.Add($"{AssetPipelineConfig.LibraryRegistryFileName} is empty or has no \"libraries\" list.");
                return result;
            }

            // 3. Index the entries by name
            Dictionary<string, LibraryEntry> entriesByName = new Dictionary<string, LibraryEntry>(StringComparer.OrdinalIgnoreCase);
            foreach (LibraryEntry entry in registry.libraries)
            {
                if (entry == null || IsBlank(entry.name))
                {
                    result.errors.Add($"{AssetPipelineConfig.LibraryRegistryFileName}: an entry has no name.");
                    continue;
                }

                string key = entry.name.Trim();
                if (entriesByName.ContainsKey(key))
                {
                    result.errors.Add($"{AssetPipelineConfig.LibraryRegistryFileName}: '{key}' is listed more than once.");
                    continue;
                }
                entriesByName.Add(key, entry);
            }

            // 4. Every folder needs a complete entry
            foreach (string folderName in folderNames)
            {
                LibraryEntry entry;
                if (!entriesByName.TryGetValue(folderName, out entry))
                {
                    result.errors.Add($"Libraries/{folderName}: no entry named '{folderName}' in {AssetPipelineConfig.LibraryRegistryFileName}. The entry name must match the folder name.");
                    continue;
                }

                List<string> missing = new List<string>();
                if (IsBlank(entry.source)) missing.Add("source");
                if (IsBlank(entry.version)) missing.Add("version");
                if (IsBlank(entry.purpose)) missing.Add("purpose");

                if (missing.Count > 0)
                {
                    result.errors.Add($"Libraries/{folderName}: {AssetPipelineConfig.LibraryRegistryFileName} is missing {string.Join(", ", missing)}.");
                }
                else if (!LooksLikeLink(entry.source))
                {
                    result.errors.Add($"Libraries/{folderName}: source must be a link starting with http:// or https://.");
                }
            }

            // 5. Entries with no folder are leftovers (warning only)
            foreach (string entryName in entriesByName.Keys)
            {
                if (!folderNames.Contains(entryName, StringComparer.OrdinalIgnoreCase))
                {
                    result.warnings.Add($"{AssetPipelineConfig.LibraryRegistryFileName}: '{entryName}' has no folder under Libraries/. Remove the entry if you removed the library.");
                }
            }

            return result;
        }

        private static bool IsBlank(string value)
        {
            return string.IsNullOrWhiteSpace(value);
        }

        private static bool LooksLikeLink(string value)
        {
            string trimmed = value.Trim();
            return trimmed.StartsWith("http://", StringComparison.OrdinalIgnoreCase)
                || trimmed.StartsWith("https://", StringComparison.OrdinalIgnoreCase);
        }

        // Unity ignores folders/files that start with '.' or end with '~'
        private static bool IsHiddenByUnity(string name)
        {
            return name.StartsWith(".") || name.EndsWith("~");
        }
    }



}



