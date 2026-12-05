using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using WW1GrandStrategy.Simulation;

namespace WW1GrandStrategy.Core
{
    [Serializable]
    public class CampaignSaveData
    {
        public int save_version = 1;
        public string saved_utc;
        public string player_country_id;
        public string current_date_iso;
        public int turn_number;
        public List<SavedCountryState> countries = new();
        public List<SavedProvinceState> provinces = new();
    }

    [Serializable]
    public class SavedCountryState
    {
        public string id;
        public string display_name;
        public string active_flag_key;
        public string map_color_hex;
        public int treasury;
        public int manpower;
        public int reliability;
        public string puppet_master_id;
        public float puppet_gold_tribute_pct = 0.50f;
        public float puppet_manpower_tribute_pct = 0.50f;
        public int puppet_happiness = 65;
        public bool is_extinct;
        public string active_research_tech_id;
        public int research_turns_remaining;
        public List<string> unlocked_techs = new();
        public List<string> formed_nations = new();
        public List<string> at_war_with = new();
        public List<string> allied_with = new();
    }

    [Serializable]
    public class SavedProvinceState
    {
        public string id;
        public string owner_country_id;
        public int infantry;
        public int cavalry;
        public int artillery;
        public int tank;
        public int public_order;
        public int trench_level;
        public int economy_level;
        public bool has_artillery_battery;
        public bool has_coastal_fortress;
        public bool has_observation_balloon;
        public bool has_field_hospital;
        public bool is_naval_blockaded;
        public string blockaded_by;
        public string assigned_general_id;
        public string garrison_commander;
    }

    public class CampaignSaveManager : MonoBehaviour
    {
        public static CampaignSaveManager Instance { get; private set; }

        public static string SavesDirectory => Path.Combine(Application.persistentDataPath, "Saves");
        public static string QuickSavePath => Path.Combine(SavesDirectory, "quicksave.json");
        public static string AutoSavePath => Path.Combine(SavesDirectory, "autosave.json");

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }
            Instance = this;
        }

        private void Start()
        {
            if (GameClock.Instance != null)
                GameClock.Instance.OnMonthTurnChanged += HandleAutosaveOnMonth;
        }

        private void OnDestroy()
        {
            if (GameClock.Instance != null)
                GameClock.Instance.OnMonthTurnChanged -= HandleAutosaveOnMonth;
            if (Instance == this) Instance = null;
        }

        private void HandleAutosaveOnMonth(DateTime date, int turnNumber)
        {
            if (GameSessionContext.Instance != null && GameSessionContext.Instance.CampaignStarted)
            {
                SaveCampaign(AutoSavePath, out _);
            }
        }

        public static string GetLatestSavePath()
        {
            bool hasQuick = File.Exists(QuickSavePath);
            bool hasAuto = File.Exists(AutoSavePath);
            if (!hasQuick && !hasAuto) return string.Empty;
            if (hasQuick && !hasAuto) return QuickSavePath;
            if (!hasQuick && hasAuto) return AutoSavePath;
            return File.GetLastWriteTimeUtc(QuickSavePath) >= File.GetLastWriteTimeUtc(AutoSavePath)
                ? QuickSavePath : AutoSavePath;
        }

        public bool SaveCampaign(string path, out string message)
        {
            var world = WorldStateManager.Instance;
            if (world == null)
            {
                message = "World state not initialized.";
                return false;
            }

            try
            {
                Directory.CreateDirectory(SavesDirectory);
                var data = new CampaignSaveData
                {
                    save_version = 1,
                    saved_utc = DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm:ss"),
                    player_country_id = GameSessionContext.Instance != null ? GameSessionContext.Instance.PlayerCountryId : "GER",
                    current_date_iso = GameClock.Instance != null ? GameClock.Instance.CurrentDate.ToString("yyyy-MM-dd") : "1914-07-28",
                    turn_number = GameClock.Instance != null ? GameClock.Instance.TurnNumber : 1
                };

                foreach (var c in world.Countries.Values)
                {
                    data.countries.Add(new SavedCountryState
                    {
                        id = c.Data.id,
                        display_name = c.DisplayName,
                        active_flag_key = c.ActiveFlagKey,
                        map_color_hex = "#" + ColorUtility.ToHtmlStringRGB(c.MapColor),
                        treasury = c.Treasury,
                        manpower = c.Manpower,
                        reliability = c.ReliabilityScore,
                        puppet_master_id = c.PuppetMasterId ?? string.Empty,
                        puppet_gold_tribute_pct = c.PuppetGoldTributePct,
                        puppet_manpower_tribute_pct = c.PuppetManpowerTributePct,
                        puppet_happiness = c.PuppetHappiness,
                        is_extinct = c.IsExtinct,
                        active_research_tech_id = c.ActiveResearchTechId ?? string.Empty,
                        research_turns_remaining = c.ResearchTurnsRemaining,
                        unlocked_techs = new List<string>(c.UnlockedTechs),
                        formed_nations = new List<string>(c.FormedNationIds),
                        at_war_with = new List<string>(c.AtWarWith),
                        allied_with = new List<string>(c.AlliedWith)
                    });
                }

                foreach (var p in world.ProvinceList)
                {
                    data.provinces.Add(new SavedProvinceState
                    {
                        id = p.Data.id,
                        owner_country_id = p.OwnerCountryId,
                        infantry = p.InfantryCount,
                        cavalry = p.CavalryCount,
                        artillery = p.ArtilleryCount,
                        tank = p.TankCount,
                        public_order = p.PublicOrder,
                        trench_level = p.TrenchLevel,
                        economy_level = p.EconomyLevel,
                        has_artillery_battery = p.HasArtilleryBattery,
                        has_coastal_fortress = p.HasCoastalFortress,
                        has_observation_balloon = p.HasObservationBalloon,
                        has_field_hospital = p.HasFieldHospital,
                        is_naval_blockaded = p.IsNavalBlockaded,
                        blockaded_by = p.BlockadedByCountryId ?? string.Empty,
                        assigned_general_id = p.AssignedGeneralId ?? string.Empty,
                        garrison_commander = p.GarrisonCommander ?? string.Empty
                    });
                }

                string json = JsonUtility.ToJson(data, true);
                string tmpPath = path + ".tmp";
                File.WriteAllText(tmpPath, json);
                if (File.Exists(path)) File.Delete(path);
                File.Move(tmpPath, path);

                message = $"Campaign saved ({data.current_date_iso}, Turn {data.turn_number}).";
                return true;
            }
            catch (Exception ex)
            {
                Debug.LogError($"[CampaignSaveManager] Save failed: {ex.Message}");
                message = "Save failed: " + ex.Message;
                return false;
            }
        }

        public bool LoadCampaign(string path, out string message)
        {
            var world = WorldStateManager.Instance;
            if (world == null)
            {
                message = "World state not initialized.";
                return false;
            }
            if (string.IsNullOrEmpty(path) || !File.Exists(path))
            {
                message = "No save file found.";
                return false;
            }

            try
            {
                string json = File.ReadAllText(path);
                var data = JsonUtility.FromJson<CampaignSaveData>(json);
                if (data == null || data.provinces == null || data.provinces.Count == 0)
                {
                    message = "Save file is empty or corrupted.";
                    return false;
                }

                world.EnsureInitialized();
                world.CampaignEnded = false;

                if (GameSessionContext.Instance != null)
                {
                    GameSessionContext.Instance.PlayerCountryId = data.player_country_id;
                    GameSessionContext.Instance.IsCountrySelected = true;
                    GameSessionContext.Instance.CampaignStarted = true;
                    GameSessionContext.Instance.PendingLoadSavePath = string.Empty;
                }

                foreach (var sc in data.countries)
                {
                    if (!world.Countries.TryGetValue(sc.id, out var c)) continue;
                    c.DisplayName = string.IsNullOrEmpty(sc.display_name) ? c.Data.name : sc.display_name;
                    c.ActiveFlagKey = string.IsNullOrEmpty(sc.active_flag_key) ? c.Data.flag_key : sc.active_flag_key;
                    if (!string.IsNullOrEmpty(sc.map_color_hex) && ColorUtility.TryParseHtmlString(sc.map_color_hex, out var col))
                        c.MapColor = col;
                    c.Treasury = sc.treasury;
                    c.Manpower = sc.manpower;
                    c.ReliabilityScore = sc.reliability;
                    c.PuppetMasterId = sc.puppet_master_id ?? string.Empty;
                    c.PuppetGoldTributePct = sc.puppet_gold_tribute_pct > 0f ? sc.puppet_gold_tribute_pct : 0.50f;
                    c.PuppetManpowerTributePct = sc.puppet_manpower_tribute_pct > 0f ? sc.puppet_manpower_tribute_pct : 0.50f;
                    c.PuppetHappiness = sc.puppet_happiness;
                    c.IsExtinct = sc.is_extinct;
                    c.ActiveResearchTechId = sc.active_research_tech_id ?? string.Empty;
                    c.ResearchTurnsRemaining = sc.research_turns_remaining;

                    c.UnlockedTechs.Clear();
                    if (sc.unlocked_techs != null) foreach (var t in sc.unlocked_techs) c.UnlockedTechs.Add(t);
                    c.FormedNationIds.Clear();
                    if (sc.formed_nations != null) foreach (var f in sc.formed_nations) c.FormedNationIds.Add(f);
                    c.AtWarWith.Clear();
                    if (sc.at_war_with != null) foreach (var w in sc.at_war_with) c.AtWarWith.Add(w);
                    c.AlliedWith.Clear();
                    if (sc.allied_with != null) foreach (var a in sc.allied_with) c.AlliedWith.Add(a);
                }

                if (GeneralManager.Instance != null)
                {
                    GeneralManager.Instance.EnsureInitialized();
                    foreach (var g in GeneralManager.Instance.Generals.Values)
                        g.AssignedProvinceId = string.Empty;
                }

                foreach (var sp in data.provinces)
                {
                    if (!world.Provinces.TryGetValue(sp.id, out var p)) continue;
                    p.OwnerCountryId = sp.owner_country_id;
                    p.InfantryCount = sp.infantry;
                    p.CavalryCount = sp.cavalry;
                    p.ArtilleryCount = sp.artillery;
                    p.TankCount = sp.tank;
                    p.RecalculateTotalTroops();
                    p.PublicOrder = sp.public_order;
                    p.TrenchLevel = Mathf.Clamp(sp.trench_level, 0, WorldStateManager.MaxTrenchLevel);
                    p.EconomyLevel = Mathf.Clamp(sp.economy_level, 0, WorldStateManager.MaxEconomyLevel);
                    p.HasArtilleryBattery = sp.has_artillery_battery;
                    p.HasCoastalFortress = sp.has_coastal_fortress;
                    p.HasObservationBalloon = sp.has_observation_balloon;
                    p.HasFieldHospital = sp.has_field_hospital;
                    p.IsNavalBlockaded = sp.is_naval_blockaded;
                    p.BlockadedByCountryId = sp.blockaded_by ?? string.Empty;
                    p.AssignedGeneralId = sp.assigned_general_id ?? string.Empty;
                    if (!string.IsNullOrEmpty(p.AssignedGeneralId) &&
                        GeneralManager.Instance != null &&
                        GeneralManager.Instance.Generals.TryGetValue(p.AssignedGeneralId, out var gen))
                    {
                        gen.AssignedProvinceId = p.Data.id;
                    }
                    if (!string.IsNullOrEmpty(sp.garrison_commander))
                        p.GarrisonCommander = sp.garrison_commander;
                }

                GameClock.Instance?.RestoreDateAndTurn(data.current_date_iso, data.turn_number);
                LogisticsManager.Instance?.RecalculateAllLogistics();
                world.NotifyWorldChanged();

                message = $"Loaded campaign ({data.current_date_iso}, Turn {data.turn_number}).";
                return true;
            }
            catch (Exception ex)
            {
                Debug.LogError($"[CampaignSaveManager] Load failed: {ex.Message}");
                message = "Load failed: " + ex.Message;
                return false;
            }
        }
    }
}
