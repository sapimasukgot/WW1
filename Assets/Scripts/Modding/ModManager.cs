using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using UnityEngine;
using WW1GrandStrategy.Core;
using Debug = UnityEngine.Debug;

namespace WW1GrandStrategy.Modding
{
    [Serializable]
    public class ModManifest
    {
        public string id;
        public string name;
        public string author;
        public string version;
        public string description;
    }

    [Serializable]
    public class ModEntryInfo
    {
        public ModManifest manifest;
        public string folderPath;
        public string folderName;
        public bool isEnabled;
    }

    [Serializable]
    public class ModStateSave
    {
        public List<string> enabled_mod_ids = new();
    }

    /// <summary>
    /// Mengelola daftar Mod di folder Mods/, mendukung Enable/Disable, Reload Mods,
    /// Open Mods Folder, Create New Mod Template, serta baca-tulis JSON dari In-Game Editor.
    /// </summary>
    public class ModManager : MonoBehaviour
    {
        public static ModManager Instance { get; private set; }

        public static readonly string[] EditableDataFiles =
        {
            "combat_config.json",
            "countries.json",
            "generals.json",
            "tech_tree.json",
            "formables.json",
            "name_pools.json",
            "provinces.json"
        };

        public List<ModEntryInfo> DiscoveredMods { get; } = new();
        public string ModsRootPath { get; private set; }

        private bool _initialized;
        private string StateFilePath => Path.Combine(ModsRootPath, "mods_state.json");

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }
            Instance = this;
            DontDestroyOnLoad(gameObject);

            EnsureInitialized();
        }

        public void EnsureInitialized()
        {
            if (_initialized) return;
            _initialized = true;

            // Di Editor mengarah ke <ProjectRoot>/Mods, di build ke folder sebelah executable
            string projectRoot = Directory.GetParent(Application.dataPath)?.FullName ?? Application.persistentDataPath;
            ModsRootPath = Path.Combine(projectRoot, "Mods");
            if (!Directory.Exists(ModsRootPath))
                Directory.CreateDirectory(ModsRootPath);

            ScanMods();
            ApplyActiveMods();
        }

        public void ScanMods()
        {
            DiscoveredMods.Clear();
            var savedEnabled = LoadEnabledSet();

            foreach (string dir in Directory.GetDirectories(ModsRootPath))
            {
                string manifestPath = Path.Combine(dir, "mod.json");
                if (!File.Exists(manifestPath)) continue;

                try
                {
                    var manifest = JsonUtility.FromJson<ModManifest>(File.ReadAllText(manifestPath));
                    if (manifest == null || string.IsNullOrEmpty(manifest.id)) continue;

                    DiscoveredMods.Add(new ModEntryInfo
                    {
                        manifest = manifest,
                        folderPath = dir,
                        folderName = Path.GetFileName(dir),
                        isEnabled = savedEnabled.Contains(manifest.id)
                    });
                }
                catch (Exception ex)
                {
                    Debug.LogWarning($"[ModManager] Gagal membaca mod.json di {dir}: {ex.Message}");
                }
            }
        }

        public void SetModEnabled(string modId, bool enabled)
        {
            foreach (var mod in DiscoveredMods)
            {
                if (mod.manifest.id == modId)
                {
                    mod.isEnabled = enabled;
                    break;
                }
            }
            SaveEnabledSet();
        }

        public void ApplyActiveMods()
        {
            if (GameDataLoader.Instance == null) return;

            var activePaths = new List<string>();
            foreach (var mod in DiscoveredMods)
            {
                if (mod.isEnabled) activePaths.Add(mod.folderPath);
            }
            GameDataLoader.Instance.LoadAllDatabases(activePaths);
        }

        public void ReloadMods()
        {
            ScanMods();
            ApplyActiveMods();
        }

        public void OpenModsFolder()
        {
            if (!Directory.Exists(ModsRootPath))
                Directory.CreateDirectory(ModsRootPath);

#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
            Process.Start("explorer.exe", ModsRootPath.Replace('/', '\\'));
#else
            Application.OpenURL("file://" + ModsRootPath);
#endif
        }

        public ModEntryInfo CreateNewModTemplate(string modDisplayName)
        {
            string safeFolder = string.IsNullOrWhiteSpace(modDisplayName)
                ? $"CustomMod_{DateTime.Now:HHmmss}"
                : modDisplayName.Trim().Replace(" ", "_");

            string modDir = Path.Combine(ModsRootPath, safeFolder);
            string dataDir = Path.Combine(modDir, "Data");
            Directory.CreateDirectory(dataDir);

            var manifest = new ModManifest
            {
                id = safeFolder.ToLowerInvariant(),
                name = string.IsNullOrWhiteSpace(modDisplayName) ? safeFolder : modDisplayName.Trim(),
                author = "Player",
                version = "1.0.0",
                description = "Mod kustom buatan sendiri untuk belajar dan memodifikasi skenario PD1."
            };
            File.WriteAllText(Path.Combine(modDir, "mod.json"), JsonUtility.ToJson(manifest, true));

            // Salin combat_config.json sebagai berkas awal siap edit
            string baseCombat = Path.Combine(Application.streamingAssetsPath, "Data", "combat_config.json");
            if (File.Exists(baseCombat))
                File.Copy(baseCombat, Path.Combine(dataDir, "combat_config.json"), true);

            ScanMods();
            SetModEnabled(manifest.id, true);
            ApplyActiveMods();

            return DiscoveredMods.Find(m => m.manifest.id == manifest.id);
        }

        public string LoadFileForEditor(ModEntryInfo mod, string fileName, out bool isModOverride)
        {
            if (mod != null)
            {
                string modFile = Path.Combine(mod.folderPath, "Data", fileName);
                if (File.Exists(modFile))
                {
                    isModOverride = true;
                    return File.ReadAllText(modFile);
                }
            }

            isModOverride = false;
            string baseFile = Path.Combine(Application.streamingAssetsPath, "Data", fileName);
            return File.Exists(baseFile) ? File.ReadAllText(baseFile) : "{}";
        }

        public bool SaveModFile(ModEntryInfo mod, string fileName, string content, out string message)
        {
            if (mod == null)
            {
                message = "Pilih atau buat Mod terlebih dahulu agar file utama game tetap aman.";
                return false;
            }

            try
            {
                // Validasi JSON sederhana sesuai jenis berkas
                object parsed = fileName switch
                {
                    "combat_config.json" => JsonUtility.FromJson<CombatConfigDatabase>(content),
                    "countries.json" => JsonUtility.FromJson<CountriesDatabase>(content),
                    "generals.json" => JsonUtility.FromJson<GeneralsDatabase>(content),
                    "tech_tree.json" => JsonUtility.FromJson<TechTreeDatabase>(content),
                    "formables.json" => JsonUtility.FromJson<FormablesDatabase>(content),
                    "name_pools.json" => JsonUtility.FromJson<NamePoolsDatabase>(content),
                    "provinces.json" => JsonUtility.FromJson<ProvincesDatabase>(content),
                    _ => null
                };
                if (parsed == null)
                {
                    message = "Format JSON tidak valid atau kosong.";
                    return false;
                }

                string dataDir = Path.Combine(mod.folderPath, "Data");
                Directory.CreateDirectory(dataDir);
                string targetPath = Path.Combine(dataDir, fileName);
                File.WriteAllText(targetPath, content);

                ApplyActiveMods();
                message = $"Berhasil disimpan ke {mod.folderName}/Data/{fileName} dan dimuat ulang.";
                return true;
            }
            catch (Exception ex)
            {
                message = $"JSON Error: {ex.Message}";
                return false;
            }
        }

        private HashSet<string> LoadEnabledSet()
        {
            var set = new HashSet<string>();
            if (!File.Exists(StateFilePath)) return set;

            try
            {
                var save = JsonUtility.FromJson<ModStateSave>(File.ReadAllText(StateFilePath));
                if (save?.enabled_mod_ids != null)
                {
                    foreach (var id in save.enabled_mod_ids) set.Add(id);
                }
            }
            catch { }
            return set;
        }

        private void SaveEnabledSet()
        {
            var save = new ModStateSave();
            foreach (var mod in DiscoveredMods)
            {
                if (mod.isEnabled) save.enabled_mod_ids.Add(mod.manifest.id);
            }
            File.WriteAllText(StateFilePath, JsonUtility.ToJson(save, true));
        }
    }
}
