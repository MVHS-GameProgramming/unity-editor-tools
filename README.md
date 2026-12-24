# MVHS Unity Editor Tools

A collection of Unity Editor tools to support group projects and collaborative game development workflows. These tools handle project setup, asset validation, and asset distribution for teams using Git.

All tools live under `Assets/Editor/MVHS/` and share a common configuration through `AssetPipelineConfig.cs`. They are accessed from the Unity menu at **Tools > MVHS**.

## Setup
 
The tools depend on a specific repository layout and on the `.gitignore` and `.gitattributes` that comes with each release. Set both up before you import the tools.

### Repository layout
 
The Unity project lives in a **subfolder** of the repository, and the `.gitignore` goes in the **repository root**, next to that subfolder:
 
```
MyGameRepo/                 <- repository root
├── .gitignore              <- from the release
└── MyGame/                 <- the Unity project
    ├── Assets/
    ├── Packages/
    └── ProjectSettings/
```
Do not create the Unity project directly in the repository root.

### Steps
 
1. Create the repository and clone it to your computer
2. Download the `.gitignore` from the latest release and put it in the repository root. Do this **before your first commit** — Git keeps tracking files it already tracks, so adding ignore rules later does not remove them
3. Create the Unity project **inside** the cloned folder (in Unity Hub, set the project location to the cloned repository folder)
4. Download the `.unitypackage` from the latest release
5. Open your Unity project and import the `.unitypackage` from previous step
6. Import all files — the tools will be placed in `Assets/Editor/MVHS/` automatically
8. The tools are now available under **Tools > MVHS**. Run **Project Directory Creator** first. The tool is listed under `utilities`

## Tools

### Project Directory Creator

**Menu:** Tools > MVHS > Utilities > Project Directory Creator

Creates the standard project folder structure needed for these editor tools. Only missing folders and files are created — running it on an existing project is safe. This should be the first tool run when setting up a new project.

---

### Pre-PR Checklist

**Menu:** Tools > MVHS > Pre-PR Checklist

The main workflow tool — complete all five steps before opening a Pull Request. Steps must be done in order; each one unlocks the next.

1. **Run Project Scan** — verifies all assets in `Assets/Project/` are in the correct folder, and that every library in `Assets/Project/Libraries/` is documented in `library.json` (see [Libraries](#libraries)). Files inside `Libraries/` are skipped by the folder rules; the step reports how many were skipped. A warning appears if you have unsaved scene changes — save first (Ctrl+Shift+S) so results reflect what is on disk. Fix any violations in Asset Structure Validator, and any library problems in `library.json`, before continuing.
2. **Check for Missing References** — scans every prefab and scene in `Assets/Project/` for broken asset references. If a prefab or scene references a file that does not exist on disk, it is listed here. Fix all broken references before continuing.
3. **Generate Manifest** — saves all open scenes and assets, then scans for binary assets and holds the manifest in memory. Nothing is written to disk yet.
4. **Export Package** — exports all binary assets as a `.unitypackage` file. Save it somewhere you can find it.
5. **Upload to Shared Drive** — upload the `.unitypackage` to the shared team folder, then paste the share link into the checklist and click **Save URL**. This writes the manifest to disk and records the Drive URL so teammates can find the package.

After all five steps are complete, commit the manifest and `package_urls.json`, then open your Pull Request.

---

### Asset Pipeline Manager

**Menu:** Tools > MVHS > Asset Pipeline Manager

Shows the status of all asset folders and helps teammates import missing binary assets.

**Folder Status** displays each project folder with one of three states:
- `●` Has assets on disk — good to go
- `⬇` Manifest says files should be here but they are missing — needs import
- `○` No assets yet — nobody has added anything here

**Import** lists each manifest that has missing files, newest first. For each one it shows who exported it, how many files are missing, and an **Open Drive** button that opens the Drive link directly. Download the `.unitypackage` from the shared drive and import it using **Import Package from File…**, or drag it into the Project window.

Click **Refresh** after importing to update the folder status.

**Startup check:** When Unity opens the project, `AssetPipelineStartupCheck` automatically reads all manifests. If any folders are missing assets that a manifest expects, a warning dialog appears before any work is saved. Folders that are empty because no one has added assets there yet are ignored — only folders where a manifest expects files are flagged.

---

### Asset Structure Validator

**Menu:** Tools > MVHS > Asset Structure Validator

Scans scene and GameObject dependencies to verify that assets are in the correct project folders.

**Tabs:**

- **Scene Dependency Viewer** — scans all loaded scenes and checks every referenced asset against the validation rules
- **GameObject Dependency Viewer** — scans a single selected GameObject and its dependencies
- **Rules** — displays the rules for where each asset type must be placed

Assets that fail validation can be moved to the correct folder directly from the tool. **Do not move assets from outside Unity** — always use Unity or this tool to move assets so `.meta` files stay in sync.

---

### Manifest Audit

**Menu:** Tools > MVHS > Utilities > Manifest Audit

A read-only tool that shows every file recorded across all manifests, whether it exists on disk, and whether any scene or prefab in the project references it.

**Columns:**
- **Asset Path** — the file path as recorded in the manifest. Click to ping the asset in the Project window.
- **On Disk** — ✓ if the file exists on disk, ✗ if it is missing (shown in red)
- **Referenced** — ✓ if a scene or prefab depends on this file, ✗ if nothing references it (shown in amber), — if the file is missing from disk and could not be checked
- **In Manifests** — which manifest files list this asset

**Filter toggles** at the top let you show or hide rows by disk and reference status.

Use this tool to identify stale manifest entries — files that appear in a manifest but are no longer referenced anywhere in the project. To clean up, manually edit the relevant manifest JSON files and commit. This tool makes no changes to any file.



## Libraries

`Assets/Project/Libraries/` is for code and tools that **someone else wrote** — plugins, UI kits, utility packages. A library keeps its own internal folder layout, so the Asset Structure Validator skips this folder. Your own scripts and assets never go here; they go in the normal project folders.

Art and audio packs work differently. Do not move a whole pack into the project. Import it, move **only the assets you actually use** into the normal folders (`Art/`, `Audio/`, and so on), and delete the rest. `Libraries/` is for code and tools that only work when kept together.

### Adding a library

1. Import the library. It lands in `Assets/<LibraryName>/`, outside `Assets/Project/`, where Git ignores it.
2. In Unity (never in File Explorer), drag the **whole folder** into `Assets/Project/Libraries/`.
3. Open `Assets/Project/Libraries/library.json` and add an entry for it (see below).
4. Run the **Pre-PR Checklist**. Step 1 fails until every library folder has a complete entry.

### library.json

Each library folder needs one entry. Copy this and edit it:

```json
{
  "libraries": [
    {
      "name": "DebugPhysics",
      "source": "https://github.com/example/debug-physics",
      "version": "1.2.0",
      "purpose": "Draws physics casts in the Scene view for debugging"
    }
  ]
}
```

- **name** — must match the library's folder name
- **source** — a link (`http://` or `https://`) to where you got the library
- **version** — the version you imported
- **purpose** — why this project uses it

Every field is required.

### What gets shared

Scripts and other text assets in a library are committed to Git like the rest of your project. Binary files (textures, audio, models, fonts, video, and native plugins such as `.dll`) are exported with the Pre-PR Checklist and shared through the Drive package, exactly like other binary assets. Teammates need no extra steps — pull, then import the package from **Asset Pipeline Manager**.

Archives and PDFs (`.zip`, `.7z`, `.rar`, `.pdf`) inside `Assets/` are never committed or shared, so do not rely on them.

## Workflow

### Project lead (initial setup)

1. Create a new Unity project
2. Import the MVHS tools `.unitypackage` from the shared Drive folder
3. Run **Tools > MVHS > Utilities > Project Directory Creator**
4. Import assets into the appropriate project folders
5. Run **Asset Structure Validator** to verify placement
6. Run **Pre-PR Checklist** to export the package and record the shared Drive URL
7. Commit and push to Git (the repo contains scripts, scenes, prefabs, and manifests — not binary assets)

### Teammates (after cloning)

1. Clone the repository — the MVHS tools are already in the repo under `Assets/Editor/MVHS/`
2. Open Unity — the startup check warns if binary assets are missing
3. Open **Tools > MVHS > Asset Pipeline Manager**
4. Click **Open Drive** next to the package that has missing files
5. Download the `.unitypackage` from the shared drive and import it using **Import Package from File…**
6. All asset references reconnect automatically

### When new assets are added (before a Pull Request)

1. Add assets to the correct project folders
2. Run **Asset Structure Validator** to verify placement
3. Open **Tools > MVHS > Pre-PR Checklist** and complete all five steps
4. Commit the manifest and `package_urls.json`
5. Open your Pull Request

### When adding a third-party library

1. Import the library, then drag its whole folder into `Assets/Project/Libraries/` inside Unity
2. Add an entry for it in `Assets/Project/Libraries/library.json`
3. Open **Tools > MVHS > Pre-PR Checklist** and complete all five steps
4. Commit `library.json`, the manifest, and `package_urls.json`
5. Open your Pull Request — your reviewer will check the `source` link
