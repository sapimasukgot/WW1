using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace WW1GrandStrategy.Core
{
    /// <summary>
    /// Memuat seluruh konfigurasi JSON game dari StreamingAssets/Data
    /// dan menimpanya (override) jika ada Mod aktif di folder Mods/.
    /// Pola ini menjaga file utama tetap aman saat belajar modding.
    /// </summary>
    public class GameDataLoader : MonoBehaviour
    {
        public static GameDataLoader Instance { get; private set; }

        [Header("Debug Info")]
        [SerializeField] private int loadedCountriesCount;
        [SerializeField] private int loadedProvincesCount;
        [SerializeField] private int loadedGeneralsCount;

        public CountriesDatabase CountriesDb { get; private set; }
        public ProvincesDatabase ProvincesDb { get; private set; }
        public GeneralsDatabase GeneralsDb { get; private set; }
        public NamePoolsDatabase NamePoolsDb { get; private set; }
        public TechTreeDatabase TechTreeDb { get; private set; }
        public FormablesDatabase FormablesDb { get; private set; }
        public CombatConfigDatabase CombatConfigDb { get; private set; }

        // Lookup cepat berbasis Dictionary agar akses O(1) saat simulasi berjalan.
        public Dictionary<string, CountryData> CountryById { get; } = new();
        public Dictionary<string, ProvinceData> ProvinceById { get; } = new();
        public Dictionary<int, ProvinceData> ProvinceByRgbKey { get; } = new();

        private bool _isLoaded;
        private string BaseDataPath => Path.Combine(Application.streamingAssetsPath, "Data");

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }

            Instance = this;
            DontDestroyOnLoad(gameObject);

            EnsureLoaded();
        }

        public void EnsureLoaded()
        {
            if (!_isLoaded) LoadAllDatabases();
        }

        /// <summary>
        /// Membaca ulang seluruh database JSON. Dapat dipanggil oleh tombol "Reload Mods".
        /// </summary>
        public void LoadAllDatabases(IEnumerable<string> activeModFolders = null)
        {
            _isLoaded = true;
            CountriesDb = LoadWithModOverride<CountriesDatabase>("countries.json", activeModFolders);
            ProvincesDb = LoadWithModOverride<ProvincesDatabase>("provinces.json", activeModFolders);
            GeneralsDb = LoadWithModOverride<GeneralsDatabase>("generals.json", activeModFolders);
            NamePoolsDb = LoadWithModOverride<NamePoolsDatabase>("name_pools.json", activeModFolders);
            TechTreeDb = LoadWithModOverride<TechTreeDatabase>("tech_tree.json", activeModFolders);
            FormablesDb = LoadWithModOverride<FormablesDatabase>("formables.json", activeModFolders);
            CombatConfigDb = LoadWithModOverride<CombatConfigDatabase>("combat_config.json", activeModFolders);

            BuildLookupIndexes();
        }

        private T LoadWithModOverride<T>(string fileName, IEnumerable<string> activeModFolders) where T : new()
        {
            string targetPath = Path.Combine(BaseDataPath, fileName);

            // Jika ada mod aktif yang menyediakan file JSON yang sama, gunakan versi mod.
            if (activeModFolders != null)
            {
                foreach (string modFolder in activeModFolders)
                {
                    string modFile = Path.Combine(modFolder, "Data", fileName);
                    if (File.Exists(modFile))
                    {
                        targetPath = modFile;
                    }
                }
            }

            if (!File.Exists(targetPath))
            {
                Debug.LogWarning($"[GameDataLoader] File JSON tidak ditemukan: {targetPath}");
                return new T();
            }

            string json = File.ReadAllText(targetPath);
            return JsonUtility.FromJson<T>(json);
        }

        private void BuildLookupIndexes()
        {
            CountryById.Clear();
            ProvinceById.Clear();
            ProvinceByRgbKey.Clear();

            if (CountriesDb?.countries != null)
            {
                foreach (var c in CountriesDb.countries)
                {
                    if (!string.IsNullOrEmpty(c.id))
                        CountryById[c.id] = c;
                }
            }

            if (ProvincesDb?.provinces != null)
            {
                foreach (var p in ProvincesDb.provinces)
                {
                    if (string.IsNullOrEmpty(p.id)) continue;

                    ProvinceById[p.id] = p;
                    if (p.rgb_color != null && p.rgb_color.Length == 3)
                    {
                        int key = PackRgb(p.rgb_color[0], p.rgb_color[1], p.rgb_color[2]);
                        ProvinceByRgbKey[key] = p;
                    }
                }
            }

            loadedCountriesCount = CountryById.Count;
            loadedProvincesCount = ProvinceById.Count;
            loadedGeneralsCount = GeneralsDb?.generals?.Count ?? 0;

            Debug.Log($"[GameDataLoader] Dimuat: {loadedCountriesCount} negara, {loadedProvincesCount} provinsi, {loadedGeneralsCount} jenderal.");
        }

        /// <summary>
        /// Menggabungkan R, G, B (0..255) menjadi 1 integer agar pencarian klik peta sangat cepat.
        /// </summary>
        public static int PackRgb(int r, int g, int b) => (r << 16) | (g << 8) | b;
    }
}
