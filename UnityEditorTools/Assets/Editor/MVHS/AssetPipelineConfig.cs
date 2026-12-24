
using System.IO;
using UnityEngine;

namespace MVHS
{
    public enum AssetPackageURLCheckMode
    {
        HTTPS,
        GoogleDrive,
        None
    }

    public static class AssetPipelineConfig
    {
        public const string LibrariesFolder = "Assets/Project/Libraries";
        public const string LibraryRegistryFileName = "library.json";
        public const string LibraryRegistryPath = LibrariesFolder + "/" + LibraryRegistryFileName;


        public static AssetPackageURLCheckMode assetPackageURLCheckMode = AssetPackageURLCheckMode.GoogleDrive;

        public static string[] projectFolders =
        {
            "Assets/Project/",

            LibrariesFolder + "/",

            "Assets/Project/Art/",
            "Assets/Project/Art/Animations/",
            "Assets/Project/Art/Animators/",
            "Assets/Project/Art/Materials/",
            "Assets/Project/Art/Models/",
            "Assets/Project/Art/Shaders/",
            "Assets/Project/Art/Sprites/",
            "Assets/Project/Art/Textures/",
            "Assets/Project/Art/VFX/",
            "Assets/Project/Art/Fonts/",

            "Assets/Project/Audio/",
            "Assets/Project/Audio/Music/",
            "Assets/Project/Audio/SFX/",

            "Assets/Project/PhysicsMaterials/",
            "Assets/Project/Prefabs/",
            "Assets/Project/Scenes/",
            "Assets/Project/ScriptableObjects/",
            "Assets/Project/Scripts/",
            "Assets/Project/UI/"
        };

        public static string[] binaryExtensions =
        {
            // Textures
            ".png", ".jpg", ".jpeg", ".tga", ".psd", ".bmp", ".exr", ".hdr", ".tiff", ".tif",

            // Audio
            ".wav", ".mp3", ".ogg", ".aiff", ".aif", ".flac", ".m4a", ".wma",

            // 3D Models
            ".fbx", ".obj", ".blend", ".dae", ".3ds",

            // Fonts
            ".ttf", ".otf",

            // Video
            ".mp4", ".mov", ".avi", ".webm", ".m4v", ".wmv", ".mpg", ".mpeg",

            // Other
            ".gif", ".webp", ".psb", ".dds", ".glb", ".ma", ".mb", ".max", ".c4d"
        };

        // Folders the Asset Structure Validator skips. Third-party libraries keep their own
        // internal layout, so their files are not held to the MVHS folder rules.
        // Do not modify without asking Mr. Petrek!!!
        public static string[] validatorExcludedFolders =
        {
            LibrariesFolder + "/"
        };

        /// <summary>
        /// True if the asset lives in a folder the validator should skip.
        /// These sould be the folders listed in validatorExcludedFolders
        /// </summary>
        public static bool IsValidatorExcluded(string assetPath)
        {
            if (string.IsNullOrEmpty(assetPath))
            {
                return false;
            }

            string normalizedPath = assetPath.Replace('\\', '/');
            foreach (string folder in validatorExcludedFolders)
            {
                if (normalizedPath.StartsWith(folder, System.StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }
            return false;
        }


        public static string GetManifestFolderAssetPath()
        {
            return "Assets/Editor/MVHS/AssetPipelineManager/AssetManifests";
        }

        public static string GetDiskPath(string folder)
        {
            string projectRoot = Path.GetDirectoryName(Application.dataPath);
            string diskPath = Path.Combine(projectRoot, folder);
            diskPath = diskPath.Replace("\\", "/");
            return diskPath;
        }

        // Get the directory in projectFolders that are parent to path
        public static string GetOwningProjectFolder(string path)
        {
            string best = null;
            foreach (string folder in projectFolders)
            {
                if (path.StartsWith(folder, System.StringComparison.Ordinal) && (best == null || folder.Length > best.Length))
                {
                    best = folder;
                }
            }
            return best;
        }
    }
}
