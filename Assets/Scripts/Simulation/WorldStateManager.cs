using System;
using System.Collections.Generic;
using UnityEngine;
using WW1GrandStrategy.Core;

namespace WW1GrandStrategy.Simulation
{
    public struct TroopSlice
    {
        public int Infantry;
        public int Cavalry;
        public int Artillery;
        public int Tank;
        public int Total => Infantry + Cavalry + Artillery + Tank;
    }

    public class ProvinceRuntimeState
    {
        public ProvinceData Data;
        public string OriginalOwnerCountryId;
        public string OwnerCountryId;
        public int Troops;
        public int InfantryCount;
        public int CavalryCount;
        public int ArtilleryCount;
        public int TankCount;
        public int PublicOrder = 40;
        public int TrenchLevel = 0;
        public int EconomyLevel = 0;
        public bool HasArtilleryBattery;
        public bool HasCoastalFortress;
        public bool HasObservationBalloon;
        public bool HasFieldHospital;
        public int EntrenchMonths = 0;
        public int ScoutedUntilTurn = 0;
        public bool IsSupplyBlocked;
        public bool IsTradeBlocked;
        public bool IsNavalBlockaded;
        public string BlockadedByCountryId;
        public string AssignedGeneralId;
        public string GarrisonCommander;
        public bool HasPort => Data.is_coastal;

        public void InitializeGarrison(int totalTroops, bool hasArtilleryTech)
        {
            int total = Mathf.Max(0, totalTroops);
            if (hasArtilleryTech && total >= 200)
            {
                ArtilleryCount = Mathf.RoundToInt(total * 0.10f);
                CavalryCount = Mathf.RoundToInt(total * 0.15f);
                InfantryCount = total - ArtilleryCount - CavalryCount;
            }
            else
            {
                ArtilleryCount = 0;
                CavalryCount = Mathf.RoundToInt(total * 0.15f);
                InfantryCount = total - CavalryCount;
            }
            TankCount = 0;
            RecalculateTotalTroops();
        }

        public void RecalculateTotalTroops()
        {
            InfantryCount = Mathf.Max(0, InfantryCount);
            CavalryCount = Mathf.Max(0, CavalryCount);
            ArtilleryCount = Mathf.Max(0, ArtilleryCount);
            TankCount = Mathf.Max(0, TankCount);
            Troops = InfantryCount + CavalryCount + ArtilleryCount + TankCount;
        }

        public TroopSlice ExtractTroopSlice(int requestedAmount)
        {
            RecalculateTotalTroops();
            int amount = Mathf.Clamp(requestedAmount, 0, Troops);
            if (amount <= 0 || Troops <= 0) return default;

            float ratio = (float)amount / Troops;
            var slice = new TroopSlice
            {
                Infantry = Mathf.Min(InfantryCount, Mathf.RoundToInt(InfantryCount * ratio)),
                Cavalry = Mathf.Min(CavalryCount, Mathf.RoundToInt(CavalryCount * ratio)),
                Artillery = Mathf.Min(ArtilleryCount, Mathf.RoundToInt(ArtilleryCount * ratio)),
                Tank = Mathf.Min(TankCount, Mathf.RoundToInt(TankCount * ratio))
            };

            int diff = amount - slice.Total;
            if (diff != 0)
            {
                int take = Mathf.Clamp(slice.Infantry + diff, 0, InfantryCount);
                diff -= (take - slice.Infantry);
                slice.Infantry = take;
            }
            if (diff > 0 && CavalryCount > slice.Cavalry)
            {
                int add = Mathf.Min(diff, CavalryCount - slice.Cavalry);
                slice.Cavalry += add;
                diff -= add;
            }
            if (diff > 0 && ArtilleryCount > slice.Artillery)
            {
                int add = Mathf.Min(diff, ArtilleryCount - slice.Artillery);
                slice.Artillery += add;
                diff -= add;
            }
            if (diff > 0 && TankCount > slice.Tank)
            {
                int add = Mathf.Min(diff, TankCount - slice.Tank);
                slice.Tank += add;
            }

            InfantryCount -= slice.Infantry;
            CavalryCount -= slice.Cavalry;
            ArtilleryCount -= slice.Artillery;
            TankCount -= slice.Tank;
            RecalculateTotalTroops();
            return slice;
        }

        public void AddTroopSlice(TroopSlice slice)
        {
            InfantryCount += Mathf.Max(0, slice.Infantry);
            CavalryCount += Mathf.Max(0, slice.Cavalry);
            ArtilleryCount += Mathf.Max(0, slice.Artillery);
            TankCount += Mathf.Max(0, slice.Tank);
            RecalculateTotalTroops();
        }

        public void RemoveTroopsProportionally(int casualties)
        {
            ExtractTroopSlice(casualties);
        }
    }

    public class CountryRuntimeState
    {
        public CountryData Data;
        public string DisplayName;
        public string ActiveFlagKey;
        public Color MapColor;
        public int Treasury;
        public int Manpower;
        public int LastMonthlyIncome;
        public int LastTradeIncome;
        public string PuppetMasterId;
        public float PuppetGoldTributePct = 0.50f;
        public float PuppetManpowerTributePct = 0.50f;
        public int PuppetHappiness = 65;
        public bool IsExtinct;
        public int ReliabilityScore = 100;
        public string ActiveResearchTechId = string.Empty;
        public int ResearchTurnsRemaining = 0;
        public HashSet<string> FormedNationIds = new();
        public HashSet<string> UnlockedTechs = new();
        public HashSet<string> AtWarWith = new();
        public HashSet<string> AlliedWith = new();
        public Dictionary<string, int> Relations = new();
    }

    public class WorldStateManager : MonoBehaviour
    {
        public static WorldStateManager Instance { get; private set; }

        public Dictionary<string, CountryRuntimeState> Countries { get; } = new();
        public Dictionary<string, ProvinceRuntimeState> Provinces { get; } = new();
        public List<ProvinceRuntimeState> ProvinceList { get; } = new();

        public event Action OnWorldStateChanged;
        public event Action<string> OnCampaignNotification;
        public event Action<string, string> OnWarDeclared;
        public event Action<string, ProvinceRuntimeState, int> OnLastProvinceConquered;
        public event Action<string, string> OnPuppetRevolted;
        public event Action<bool, string> OnCampaignEnded;
        public bool CampaignEnded { get; set; }
        private bool _initialized;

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
            EnsureInitialized();

            if (GameClock.Instance != null)
            {
                GameClock.Instance.OnMonthTurnChanged += HandleMonthTurn;
            }
        }

        public void EnsureInitialized()
        {
            if (_initialized) return;
            _initialized = true;
            GameDataLoader.Instance?.EnsureLoaded();
            Modding.ModManager.Instance?.EnsureInitialized();
            InitializeNewWorld();
        }

        private void OnDestroy()
        {
            if (GameClock.Instance != null)
            {
                GameClock.Instance.OnMonthTurnChanged -= HandleMonthTurn;
            }
            if (Instance == this) Instance = null;
        }

        public void InitializeNewWorld()
        {
            CampaignEnded = false;
            var loader = GameDataLoader.Instance;
            if (loader == null || loader.CountriesDb == null || loader.ProvincesDb == null)
            {
                Debug.LogError("[WorldStateManager] GameDataLoader belum siap.");
                return;
            }

            Countries.Clear();
            Provinces.Clear();
            ProvinceList.Clear();

            foreach (var c in loader.CountriesDb.countries)
            {
                ColorUtility.TryParseHtmlString(c.map_color_hex, out Color parsedCol);
                var state = new CountryRuntimeState
                {
                    Data = c,
                    DisplayName = c.name,
                    ActiveFlagKey = c.flag_key,
                    MapColor = parsedCol,
                    Treasury = c.starting_treasury,
                    Manpower = c.starting_manpower,
                    PuppetMasterId = c.puppet_master_id
                };
                if (c.starting_techs != null)
                {
                    foreach (var t in c.starting_techs) state.UnlockedTechs.Add(t);
                }
                Countries[c.id] = state;
            }

            foreach (var a in Countries.Values)
            {
                foreach (var b in Countries.Values)
                {
                    if (a.Data.id != b.Data.id)
                        a.Relations[b.Data.id] = 0;
                }
            }

            if (loader.CountriesDb.initial_alliances != null)
            {
                foreach (var pair in loader.CountriesDb.initial_alliances)
                {
                    if (Countries.TryGetValue(pair.country_a, out var ca) &&
                        Countries.TryGetValue(pair.country_b, out var cb))
                    {
                        ca.AlliedWith.Add(cb.Data.id);
                        cb.AlliedWith.Add(ca.Data.id);
                        ca.Relations[cb.Data.id] = 65;
                        cb.Relations[ca.Data.id] = 65;
                    }
                }
            }

            if (loader.CountriesDb.initial_wars != null)
            {
                foreach (var war in loader.CountriesDb.initial_wars)
                {
                    if (Countries.TryGetValue(war.attacker_id, out var atk) &&
                        Countries.TryGetValue(war.defender_id, out var def))
                    {
                        atk.AtWarWith.Add(def.Data.id);
                        def.AtWarWith.Add(atk.Data.id);
                        atk.Relations[def.Data.id] = -90;
                        def.Relations[atk.Data.id] = -90;
                    }
                }
            }

            foreach (var p in loader.ProvincesDb.provinces)
            {
                bool hasArtillery = Countries.TryGetValue(p.owner_id, out var cState) &&
                                    (cState.UnlockedTechs.Contains("heavy_howitzers") || cState.UnlockedTechs.Contains("field_artillery_75"));
                var pState = new ProvinceRuntimeState
                {
                    Data = p,
                    OriginalOwnerCountryId = p.owner_id,
                    OwnerCountryId = p.owner_id,
                    PublicOrder = p.is_capital ? 65 : 35
                };
                pState.InitializeGarrison(p.starting_garrison, hasArtillery);
                Provinces[p.id] = pState;
                ProvinceList.Add(pState);
            }

            GeneralManager.Instance?.InitializeFromDatabase();

            if (LogisticsManager.Instance != null)
            {
                LogisticsManager.Instance.RecalculateAllLogistics();
            }

            if (GameClock.Instance != null)
            {
                GameClock.Instance.ResetToStartDate(loader.CountriesDb.start_date);
            }

            EvaluateCampaignEndConditions();
            OnWorldStateChanged?.Invoke();
        }

        public bool DeclareWar(string attackerId, string defenderId)
        {
            if (string.IsNullOrEmpty(attackerId) || string.IsNullOrEmpty(defenderId) || attackerId == defenderId)
                return false;
            if (!Countries.TryGetValue(attackerId, out var atk) || !Countries.TryGetValue(defenderId, out var def))
                return false;
            if (atk.AtWarWith.Contains(defenderId)) return false;

            atk.AlliedWith.Remove(defenderId);
            def.AlliedWith.Remove(attackerId);
            atk.AtWarWith.Add(defenderId);
            def.AtWarWith.Add(attackerId);
            atk.Relations[defenderId] = -100;
            def.Relations[attackerId] = -100;

            LogisticsManager.Instance?.RecalculateAllLogistics();
            OnWarDeclared?.Invoke(attackerId, defenderId);
            OnWorldStateChanged?.Invoke();
            return true;
        }

        public const int MaxTrenchLevel = 3;
        public const int MaxEconomyLevel = 3;

        public static int GetEconomyUpgradeCost(int currentLevel) => currentLevel switch
        {
            0 => 100,
            1 => 180,
            2 => 280,
            _ => 0
        };

        public const int ArtilleryBatteryCost = 160;
        public const int CoastalFortressCost = 150;
        public const int ObservationBalloonCost = 110;
        public const int FieldHospitalCost = 140;

        public bool CanBuildDefense(string countryId, ProvinceRuntimeState prov, string defenseKey, out int cost, out string reason)
        {
            cost = 0;
            if (prov == null) { reason = "No province selected."; return false; }
            if (prov.OwnerCountryId != countryId) { reason = "Not your province."; return false; }
            if (!Countries.TryGetValue(countryId, out var c)) { reason = "Country missing."; return false; }

            switch (defenseKey)
            {
                case "artillery_battery":
                    cost = ArtilleryBatteryCost;
                    if (prov.HasArtilleryBattery) { reason = "Already built."; return false; }
                    break;
                case "coastal_fortress":
                    cost = CoastalFortressCost;
                    if (!prov.HasPort) { reason = "Coastal provinces only."; return false; }
                    if (prov.HasCoastalFortress) { reason = "Already built."; return false; }
                    break;
                case "observation_balloon":
                    cost = ObservationBalloonCost;
                    if (prov.HasObservationBalloon) { reason = "Already built."; return false; }
                    break;
                case "field_hospital":
                    cost = FieldHospitalCost;
                    if (prov.HasFieldHospital) { reason = "Already built."; return false; }
                    break;
                default:
                    reason = "Unknown defense.";
                    return false;
            }

            if (c.Treasury < cost) { reason = $"Need {cost}g (have {c.Treasury}g)."; return false; }
            reason = string.Empty;
            return true;
        }

        public bool BuildProvinceDefense(string countryId, string provinceId, string defenseKey, out string message)
        {
            if (!Provinces.TryGetValue(provinceId, out var prov)) { message = "Province not found."; return false; }
            if (!CanBuildDefense(countryId, prov, defenseKey, out int cost, out string reason)) { message = reason; return false; }

            Countries[countryId].Treasury -= cost;
            string label;
            switch (defenseKey)
            {
                case "artillery_battery": prov.HasArtilleryBattery = true; label = "Artillery Battery"; break;
                case "coastal_fortress": prov.HasCoastalFortress = true; prov.IsNavalBlockaded = false; prov.BlockadedByCountryId = string.Empty; label = "Coastal Fortress"; break;
                case "observation_balloon": prov.HasObservationBalloon = true; label = "Observation Balloon"; break;
                case "field_hospital": prov.HasFieldHospital = true; label = "Field Hospital & Supply Depot"; break;
                default: message = "Unknown defense."; return false;
            }

            LogisticsManager.Instance?.RecalculateAllLogistics();
            message = $"Constructed {label} in {prov.Data.name} (-{cost}g).";
            OnWorldStateChanged?.Invoke();
            return true;
        }

        public bool CanUpgradeEconomy(string countryId, ProvinceRuntimeState prov, out string reason)
        {
            if (prov == null) { reason = "No province selected."; return false; }
            if (prov.OwnerCountryId != countryId) { reason = "Province belongs to another nation."; return false; }
            if (prov.EconomyLevel >= MaxEconomyLevel) { reason = "Economy already at Lv 3 (Max)."; return false; }
            if (!Countries.TryGetValue(countryId, out var c)) { reason = "Country state missing."; return false; }
            int cost = GetEconomyUpgradeCost(prov.EconomyLevel);
            if (c.Treasury < cost) { reason = $"Need {cost} Gold (have {c.Treasury})."; return false; }
            reason = string.Empty;
            return true;
        }

        public bool UpgradeProvinceEconomy(string countryId, string provinceId, out string message)
        {
            if (!Provinces.TryGetValue(provinceId, out var prov)) { message = "Province not found."; return false; }
            if (!CanUpgradeEconomy(countryId, prov, out string reason)) { message = reason; return false; }
            int cost = GetEconomyUpgradeCost(prov.EconomyLevel);
            Countries[countryId].Treasury -= cost;
            prov.EconomyLevel++;
            message = $"Upgraded {prov.Data.name} Economy to Lv {prov.EconomyLevel} (-{cost}g, +25% tax & manpower).";
            OnWorldStateChanged?.Invoke();
            return true;
        }

        public bool CanStartResearch(string countryId, string techId, out string reason)
        {
            if (!Countries.TryGetValue(countryId, out var c)) { reason = "Country missing."; return false; }
            var tech = FindTech(techId);
            if (tech == null) { reason = "Technology not found."; return false; }
            if (c.UnlockedTechs.Contains(techId)) { reason = "Already researched."; return false; }
            if (!string.IsNullOrEmpty(c.ActiveResearchTechId)) { reason = "Already researching another technology."; return false; }
            if (tech.prerequisites != null)
            {
                foreach (var pre in tech.prerequisites)
                {
                    if (!c.UnlockedTechs.Contains(pre)) { reason = $"Requires prerequisite: {pre}."; return false; }
                }
            }
            if (c.Treasury < tech.cost_money) { reason = $"Need {tech.cost_money} Gold (have {c.Treasury})."; return false; }
            reason = string.Empty;
            return true;
        }

        public bool StartResearch(string countryId, string techId, out string message)
        {
            if (!CanStartResearch(countryId, techId, out string reason)) { message = reason; return false; }
            var tech = FindTech(techId);
            var c = Countries[countryId];
            var buffs = NationalBuffDatabase.EvaluateCountryBuffs(countryId, this);
            c.Treasury -= tech.cost_money;
            c.ActiveResearchTechId = tech.id;
            c.ResearchTurnsRemaining = Mathf.Max(1, tech.research_turns - buffs.ResearchTurnReduction);
            string speedNote = buffs.ResearchTurnReduction > 0 ? $" (National Buff -{buffs.ResearchTurnReduction}m!)" : "";
            message = $"Started researching {tech.name} ({c.ResearchTurnsRemaining} months{speedNote}, -{tech.cost_money}g).";
            OnWorldStateChanged?.Invoke();
            return true;
        }

        public static TechData FindTech(string techId)
        {
            var db = GameDataLoader.Instance?.TechTreeDb;
            if (db == null || db.technologies == null) return null;
            foreach (var t in db.technologies)
                if (t.id == techId) return t;
            return null;
        }

        public bool OfferPeaceTreaty(string countryId, string targetId, out string message)
        {
            if (!Countries.TryGetValue(countryId, out var c) || !Countries.TryGetValue(targetId, out var foe))
            { message = "Country not found."; return false; }
            if (!c.AtWarWith.Contains(targetId)) { message = "Not currently at war."; return false; }
            const int peaceCost = 120;
            if (c.Treasury < peaceCost) { message = $"Need {peaceCost} Gold for diplomatic settlement."; return false; }

            c.Treasury -= peaceCost;
            c.AtWarWith.Remove(targetId);
            foe.AtWarWith.Remove(countryId);
            c.Relations[targetId] = -20;
            foe.Relations[countryId] = -20;

            foreach (var p in ProvinceList)
            {
                if ((p.OwnerCountryId == countryId && p.BlockadedByCountryId == targetId) ||
                    (p.OwnerCountryId == targetId && p.BlockadedByCountryId == countryId))
                {
                    p.IsNavalBlockaded = false;
                    p.BlockadedByCountryId = string.Empty;
                }
            }

            LogisticsManager.Instance?.RecalculateAllLogistics();
            message = $"Peace Treaty signed with {foe.DisplayName} (-{peaceCost}g).";
            OnWorldStateChanged?.Invoke();
            return true;
        }

        public bool RequestAlliance(string countryId, string targetId, out string message)
        {
            if (!Countries.TryGetValue(countryId, out var c) || !Countries.TryGetValue(targetId, out var other))
            { message = "Country not found."; return false; }
            if (c.AtWarWith.Contains(targetId)) { message = "Cannot ally while at war."; return false; }
            if (c.AlliedWith.Contains(targetId)) { message = "Already allied."; return false; }
            const int pactCost = 150;
            if (c.Treasury < pactCost) { message = $"Need {pactCost} Gold to seal alliance pact."; return false; }

            c.Treasury -= pactCost;
            c.AlliedWith.Add(targetId);
            other.AlliedWith.Add(countryId);
            c.Relations[targetId] = 75;
            other.Relations[countryId] = 75;
            message = $"Military Alliance forged with {other.DisplayName} (-{pactCost}g)!";
            OnWorldStateChanged?.Invoke();
            return true;
        }

        public bool SendGoldAid(string countryId, string targetId, int amount, out string message)
        {
            if (!Countries.TryGetValue(countryId, out var c) || !Countries.TryGetValue(targetId, out var other))
            { message = "Country not found."; return false; }
            if (c.AtWarWith.Contains(targetId)) { message = "Cannot send aid to an enemy."; return false; }
            if (c.Treasury < amount) { message = $"Need {amount} Gold."; return false; }

            c.Treasury -= amount;
            other.Treasury += amount;
            int rel = c.Relations.TryGetValue(targetId, out int cur) ? cur : 0;
            c.Relations[targetId] = Mathf.Clamp(rel + 25, -100, 100);
            other.Relations[countryId] = c.Relations[targetId];
            message = $"Sent {amount}g War Aid to {other.DisplayName} (+25 Relations).";
            OnWorldStateChanged?.Invoke();
            return true;
        }

        public bool CanFormNation(string countryId, FormableNationData formable, out int ownedCount, out int totalReq)
        {
            ownedCount = 0;
            totalReq = formable?.required_province_ids?.Count ?? 0;
            if (formable == null || !Countries.TryGetValue(countryId, out var c)) return false;
            if (c.FormedNationIds.Contains(formable.id)) return false;
            if (!string.IsNullOrEmpty(formable.source_country_id) && formable.source_country_id != countryId) return false;

            foreach (var pid in formable.required_province_ids)
            {
                if (Provinces.TryGetValue(pid, out var p) && p.OwnerCountryId == countryId)
                    ownedCount++;
            }
            return totalReq > 0 && ownedCount >= totalReq;
        }

        public bool FormNation(string countryId, string formableId, out string message)
        {
            var db = GameDataLoader.Instance?.FormablesDb;
            FormableNationData target = null;
            if (db?.formables != null)
            {
                foreach (var f in db.formables)
                    if (f.id == formableId) { target = f; break; }
            }
            if (target == null) { message = "Formable nation not found."; return false; }
            if (!CanFormNation(countryId, target, out int owned, out int total))
            { message = $"Requires {owned}/{total} key provinces."; return false; }

            var c = Countries[countryId];
            c.FormedNationIds.Add(target.id);
            c.DisplayName = target.new_name;
            if (!string.IsNullOrEmpty(target.new_flag_key)) c.ActiveFlagKey = target.new_flag_key;
            if (!string.IsNullOrEmpty(target.new_map_color_hex) && ColorUtility.TryParseHtmlString(target.new_map_color_hex, out var col))
                c.MapColor = col;
            c.Manpower += target.bonus_manpower;

            foreach (var p in GetOwnedProvinces(countryId))
                p.PublicOrder = Mathf.Clamp(p.PublicOrder + target.bonus_public_order, -100, 100);

            message = $"PROCLAIMED {target.new_name.ToUpper()}! (+{target.bonus_manpower:N0} Manpower, +{target.bonus_public_order} Order)";
            OnCampaignNotification?.Invoke(message);
            OnWorldStateChanged?.Invoke();
            return true;
        }

        public void EvaluateCampaignEndConditions()
        {
            if (CampaignEnded || GameSessionContext.Instance == null || !GameSessionContext.Instance.CampaignStarted)
                return;

            string playerId = GameSessionContext.Instance.PlayerCountryId;
            if (!Countries.TryGetValue(playerId, out var player)) return;

            int playerProvs = 0;
            int alliedProvs = 0;
            foreach (var p in ProvinceList)
            {
                if (p.OwnerCountryId == playerId) playerProvs++;
                else if (player.AlliedWith.Contains(p.OwnerCountryId)) alliedProvs++;
            }

            if (playerProvs == 0)
            {
                CampaignEnded = true;
                GameClock.Instance?.SetSpeed(0);
                OnCampaignEnded?.Invoke(false, $"{player.DisplayName} has lost all territories and capitulated.");
                return;
            }

            float coalitionShare = (playerProvs + alliedProvs) / (float)Mathf.Max(1, ProvinceList.Count);
            if (coalitionShare >= 0.55f)
            {
                CampaignEnded = true;
                GameClock.Instance?.SetSpeed(0);
                OnCampaignEnded?.Invoke(true, $"{player.DisplayName} and allies control {Mathf.RoundToInt(coalitionShare * 100f)}% of the world ({playerProvs} own provinces)!");
            }
        }

        public static int GetTrenchUpgradeCost(int currentLevel) => currentLevel switch
        {
            0 => 80,
            1 => 140,
            2 => 220,
            _ => 0
        };

        public static string GetTrenchLabel(int level) => level switch
        {
            1 => "Lv 1 Field Trench",
            2 => "Lv 2 Barbed Trench",
            3 => "Lv 3 Fortified Line",
            _ => "None (Lv 0)"
        };

        public bool CanBuildOrUpgradeTrench(string countryId, ProvinceRuntimeState prov, out string reason)
        {
            if (prov == null)
            {
                reason = "No province selected.";
                return false;
            }
            if (prov.OwnerCountryId != countryId)
            {
                reason = "Province belongs to another nation.";
                return false;
            }
            if (prov.TrenchLevel >= MaxTrenchLevel)
            {
                reason = "Trench already at maximum level (Lv 3).";
                return false;
            }
            if (!Countries.TryGetValue(countryId, out var c))
            {
                reason = "Country state missing.";
                return false;
            }

            int cost = GetTrenchUpgradeCost(prov.TrenchLevel);
            if (c.Treasury < cost)
            {
                reason = $"Need {cost} Gold (have {c.Treasury}).";
                return false;
            }

            reason = string.Empty;
            return true;
        }

        public bool BuildOrUpgradeTrench(string countryId, string provinceId, out string message)
        {
            if (!Provinces.TryGetValue(provinceId, out var prov))
            {
                message = "Province not found.";
                return false;
            }
            if (!CanBuildOrUpgradeTrench(countryId, prov, out string reason))
            {
                message = reason;
                return false;
            }

            int cost = GetTrenchUpgradeCost(prov.TrenchLevel);
            Countries[countryId].Treasury -= cost;
            prov.TrenchLevel = Mathf.Clamp(prov.TrenchLevel + 1, 0, MaxTrenchLevel);
            prov.EntrenchMonths = 0;

            message = $"Built {GetTrenchLabel(prov.TrenchLevel)} in {prov.Data.name} (-{cost}g).";
            OnWorldStateChanged?.Invoke();
            return true;
        }

        public const int ScoutCostGold = 40;
        public const int ScoutDurationTurns = 4;

        public bool IsProvinceScouted(ProvinceRuntimeState prov, string viewerCountryId)
        {
            if (prov == null) return false;
            if (prov.OwnerCountryId == viewerCountryId) return true;
            if (Countries.TryGetValue(viewerCountryId, out var viewer) && viewer.AlliedWith.Contains(prov.OwnerCountryId))
                return true;
            int curTurn = GameClock.Instance != null ? GameClock.Instance.TurnNumber : 1;
            return prov.ScoutedUntilTurn >= curTurn;
        }

        public int CalculateScoutChance(string countryId, ProvinceRuntimeState target)
        {
            if (target == null || !Countries.TryGetValue(countryId, out var c)) return 50;
            int chance = 60;

            bool bordersTarget = false;
            foreach (var adjId in target.Data.adjacent_provinces)
            {
                if (Provinces.TryGetValue(adjId, out var adj) && adj.OwnerCountryId == countryId)
                {
                    bordersTarget = true;
                    break;
                }
            }
            if (bordersTarget) chance += 15;
            if (c.UnlockedTechs.Contains("biplane_recon")) chance += 15;

            if (GeneralManager.Instance != null)
            {
                foreach (var g in GeneralManager.Instance.GetGeneralsForCountry(countryId))
                {
                    if (g.Specialty == "Spy") { chance += 10; break; }
                }
            }
            return Mathf.Clamp(chance, 30, 95);
        }

        public bool ScoutProvince(string countryId, string provinceId, out string message)
        {
            if (!Provinces.TryGetValue(provinceId, out var prov))
            { message = "Province not found."; return false; }
            if (prov.OwnerCountryId == countryId)
            { message = "This is already your province."; return false; }
            if (!Countries.TryGetValue(countryId, out var c))
            { message = "Country not found."; return false; }
            if (c.Treasury < ScoutCostGold)
            { message = $"Need {ScoutCostGold} Gold to send scouts (have {c.Treasury})."; return false; }

            c.Treasury -= ScoutCostGold;
            int chance = CalculateScoutChance(countryId, prov);
            int roll = UnityEngine.Random.Range(0, 100);
            if (roll < chance)
            {
                int curTurn = GameClock.Instance != null ? GameClock.Instance.TurnNumber : 1;
                prov.ScoutedUntilTurn = curTurn + ScoutDurationTurns;
                Core.AudioManager.Instance?.PlaySfx("sfx_qte_hit");
                message = $"SCOUT SUCCESS ({chance}%): Revealed {prov.Troops:N0} troops in {prov.Data.name} for {ScoutDurationTurns} months!";
                OnWorldStateChanged?.Invoke();
                return true;
            }

            Core.AudioManager.Instance?.PlaySfx("sfx_qte_fail");
            message = $"SCOUT FAILED ({chance}%): Our reconnaissance patrol was intercepted in {prov.Data.name} (-{ScoutCostGold}g)!";
            OnWorldStateChanged?.Invoke();
            return false;
        }

        public string GetFormattedCountryName(string countryId)
        {
            if (string.IsNullOrEmpty(countryId) || !Countries.TryGetValue(countryId, out var c))
                return countryId ?? string.Empty;
            if (!string.IsNullOrEmpty(c.PuppetMasterId) && Countries.TryGetValue(c.PuppetMasterId, out var master))
                return $"{c.DisplayName} (Puppet of {master.DisplayName})";
            return c.DisplayName;
        }

        public List<ProvinceRuntimeState> GetAnnexedProvincesOf(string overlordId, string targetCountryId, string excludeProvinceId = null)
        {
            var result = new List<ProvinceRuntimeState>();
            foreach (var p in ProvinceList)
            {
                if (p.Data.id == excludeProvinceId) continue;
                if (p.OwnerCountryId == overlordId && p.OriginalOwnerCountryId == targetCountryId)
                    result.Add(p);
            }
            return result;
        }

        public static void ComputePuppetTributeRates(int returnedProvinceCount, out float goldPct, out float manpowerPct)
        {

            goldPct = Mathf.Clamp(0.50f + returnedProvinceCount * 0.05f, 0.50f, 0.80f);
            manpowerPct = Mathf.Clamp(0.50f - returnedProvinceCount * 0.06f, 0.20f, 0.50f);
        }

        public int CalculateDiplomaticPuppetChance(string overlordId, string targetId, int returnedProvinceCount)
        {
            if (!Countries.TryGetValue(overlordId, out var ov) || !Countries.TryGetValue(targetId, out var tgt))
                return 0;
            if (!string.IsNullOrEmpty(tgt.PuppetMasterId)) return 0;

            int myProvs = GetOwnedProvinces(overlordId).Count;
            int tgtProvs = Mathf.Max(1, GetOwnedProvinces(targetId).Count);
            float sizeRatio = myProvs / (float)tgtProvs;

            int chance = 15;
            if (sizeRatio >= 4f) chance += 30;
            else if (sizeRatio >= 2f) chance += 18;
            else if (sizeRatio < 1f) chance -= 15;

            if (ov.AtWarWith.Contains(targetId)) chance += 10;
            int rel = ov.Relations.TryGetValue(targetId, out int r) ? r : 0;
            chance += Mathf.RoundToInt(rel * 0.2f);
            chance += returnedProvinceCount * 18;

            return Mathf.Clamp(chance, 5, 95);
        }

        public bool EstablishPuppetTreaty(string overlordId, string puppetId, List<string> returnedProvinceIds,
            bool fromCombat, ProvinceRuntimeState conqueredLastProv, out string message)
        {
            if (!Countries.TryGetValue(overlordId, out var ov) || !Countries.TryGetValue(puppetId, out var pup))
            {
                message = "Country not found.";
                return false;
            }

            int retCount = returnedProvinceIds != null ? returnedProvinceIds.Count : 0;
            if (!fromCombat)
            {
                int chance = CalculateDiplomaticPuppetChance(overlordId, puppetId, retCount);
                int roll = UnityEngine.Random.Range(0, 100);
                if (roll >= chance)
                {
                    message = $"{pup.DisplayName} REJECTED the Puppet Treaty! (Chance was {chance}%)";
                    return false;
                }
            }

            if (fromCombat && conqueredLastProv != null)
            {
                conqueredLastProv.OwnerCountryId = puppetId;
                conqueredLastProv.InitializeGarrison(Mathf.Max(600, conqueredLastProv.Troops / 2), false);
            }

            int actualReturned = 0;
            if (returnedProvinceIds != null)
            {
                foreach (var pid in returnedProvinceIds)
                {
                    if (Provinces.TryGetValue(pid, out var rp) && rp.OwnerCountryId == overlordId)
                    {
                        rp.OwnerCountryId = puppetId;
                        rp.IsNavalBlockaded = false;
                        rp.BlockadedByCountryId = string.Empty;
                        if (rp.Troops < 500) rp.InitializeGarrison(500, false);
                        actualReturned++;
                    }
                }
            }

            ComputePuppetTributeRates(actualReturned, out float goldPct, out float mpPct);
            pup.PuppetMasterId = overlordId;
            pup.PuppetGoldTributePct = goldPct;
            pup.PuppetManpowerTributePct = mpPct;
            pup.PuppetHappiness = Mathf.Clamp(60 + actualReturned * 12, 50, 100);
            pup.IsExtinct = false;

            ov.AtWarWith.Remove(puppetId);
            pup.AtWarWith.Remove(overlordId);
            ov.AlliedWith.Add(puppetId);
            pup.AlliedWith.Add(overlordId);
            ov.Relations[puppetId] = 65;
            pup.Relations[overlordId] = 65;

            LogisticsManager.Instance?.RecalculateAllLogistics();
            message = $"{pup.DisplayName} is now a Puppet of {ov.DisplayName}! Tribute: {Mathf.RoundToInt(goldPct * 100)}% Gold, {Mathf.RoundToInt(mpPct * 100)}% Manpower.";
            OnCampaignNotification?.Invoke(message);
            OnWorldStateChanged?.Invoke();
            return true;
        }

        public void FinalizeAnnexExtinction(string defeatedCountryId)
        {
            if (!Countries.TryGetValue(defeatedCountryId, out var c)) return;
            c.IsExtinct = true;
            c.PuppetMasterId = string.Empty;
            foreach (var foeId in new List<string>(c.AtWarWith))
            {
                if (Countries.TryGetValue(foeId, out var foe)) foe.AtWarWith.Remove(defeatedCountryId);
            }
            foreach (var allyId in new List<string>(c.AlliedWith))
            {
                if (Countries.TryGetValue(allyId, out var ally)) ally.AlliedWith.Remove(defeatedCountryId);
            }
            c.AtWarWith.Clear();
            c.AlliedWith.Clear();

            OnCampaignNotification?.Invoke($"{c.DisplayName} has been completely ANNEXED and is now EXTINCT!");
            EvaluateCampaignEndConditions();
            OnWorldStateChanged?.Invoke();
        }

        public bool AppeasePuppet(string overlordId, string puppetId, out string message)
        {
            if (!Countries.TryGetValue(overlordId, out var ov) || !Countries.TryGetValue(puppetId, out var pup))
            { message = "Country not found."; return false; }
            if (pup.PuppetMasterId != overlordId) { message = "Not your puppet."; return false; }
            const int cost = 100;
            if (ov.Treasury < cost) { message = $"Need {cost} Gold to subsidize puppet."; return false; }

            ov.Treasury -= cost;
            pup.Treasury += 60;
            pup.PuppetHappiness = Mathf.Clamp(pup.PuppetHappiness + 22, 0, 100);
            message = $"Subsidized {pup.DisplayName} (-{cost}g) -> Happiness now {pup.PuppetHappiness}/100.";
            OnWorldStateChanged?.Invoke();
            return true;
        }

        public void TransferProvinceOwnership(ProvinceRuntimeState prov, string newOwnerId, int newGarrisonTroops, bool isConquest = true)
        {
            if (prov == null || !Countries.ContainsKey(newOwnerId)) return;

            string previousOwnerId = prov.OwnerCountryId;
            if (!string.IsNullOrEmpty(prov.AssignedGeneralId))
                GeneralManager.Instance?.UnassignGeneralFromProvince(prov.Data.id);

            prov.OwnerCountryId = newOwnerId;
            prov.IsNavalBlockaded = false;
            prov.BlockadedByCountryId = string.Empty;
            prov.GarrisonCommander = GeneralManager.Instance != null
                ? GeneralManager.Instance.GenerateLocalizedLieutenant(newOwnerId, prov.Data.id)
                : "Lieutenant";

            bool hasArt = Countries.TryGetValue(newOwnerId, out var owner) &&
                          (owner.UnlockedTechs.Contains("heavy_howitzers") || owner.UnlockedTechs.Contains("field_artillery_75"));
            prov.InitializeGarrison(newGarrisonTroops, hasArt);

            if (isConquest)
            {

                prov.TrenchLevel = Mathf.Max(0, prov.TrenchLevel - 1);
                prov.HasArtilleryBattery = false;
                prov.HasObservationBalloon = false;
                prov.EntrenchMonths = 0;

                var capBuff = NationalBuffDatabase.GetByCapitalProvince(prov.Data.id);
                if (capBuff != null && Countries.TryGetValue(newOwnerId, out var conqueror))
                {
                    conqueror.Treasury += capBuff.CaptureGoldBounty;
                    conqueror.Manpower += capBuff.CaptureManpowerBounty;
                    string playerId = Core.GameSessionContext.Instance != null ? Core.GameSessionContext.Instance.PlayerCountryId : "GER";
                    if (newOwnerId == playerId)
                    {
                        OnCampaignNotification?.Invoke($"CAPTURED {prov.Data.name.ToUpper()}! Gained {capBuff.Title}: {capBuff.Description}");
                    }
                }

                int penalty = PublicOrderManager.Instance != null
                    ? PublicOrderManager.Instance.GetConfig().conquest_instability_penalty
                    : -25;
                int minOrder = PublicOrderManager.Instance != null
                    ? PublicOrderManager.Instance.GetConfig().min_value
                    : -100;
                prov.PublicOrder = Mathf.Max(minOrder, prov.PublicOrder + penalty);
            }

            LogisticsManager.Instance?.RecalculateAllLogistics();

            if (isConquest && !string.IsNullOrEmpty(previousOwnerId) && previousOwnerId != newOwnerId && previousOwnerId != "REB")
            {
                int remainingPrev = GetOwnedProvinces(previousOwnerId).Count;
                if (remainingPrev == 0)
                {
                    string playerId = Core.GameSessionContext.Instance != null ? Core.GameSessionContext.Instance.PlayerCountryId : "GER";
                    if (newOwnerId == playerId)
                    {
                        GameClock.Instance?.SetSpeed(0);
                        OnLastProvinceConquered?.Invoke(previousOwnerId, prov, newGarrisonTroops);
                    }
                    else
                    {
                        FinalizeAnnexExtinction(previousOwnerId);
                    }
                }
            }

            EvaluateCampaignEndConditions();
            OnWorldStateChanged?.Invoke();
        }

        public List<ProvinceRuntimeState> GetOwnedProvinces(string countryId)
        {
            var result = new List<ProvinceRuntimeState>();
            foreach (var p in ProvinceList)
            {
                if (p.OwnerCountryId == countryId) result.Add(p);
            }
            return result;
        }

        private void HandleMonthTurn(DateTime date, int turnNumber)
        {
            if (LogisticsManager.Instance != null)
            {
                LogisticsManager.Instance.RecalculateAllLogistics();
            }

            PublicOrderManager.Instance?.ProcessMonthlyPublicOrder();

            var monthlyManpowerGain = new Dictionary<string, int>();
            foreach (var kv in Countries)
            {
                kv.Value.LastMonthlyIncome = 0;
                kv.Value.LastTradeIncome = 0;
                monthlyManpowerGain[kv.Key] = 0;
            }

            foreach (var p in ProvinceList)
            {
                if (Countries.TryGetValue(p.OwnerCountryId, out var owner))
                {
                    float orderFactor = p.PublicOrder >= 0 ? 1.0f : Mathf.Max(0.3f, 1.0f + p.PublicOrder / 200f);
                    float ecoUpgradeMul = 1.0f + p.EconomyLevel * 0.25f;
                    int tax = Mathf.RoundToInt(p.Data.economy * 1.4f * orderFactor * ecoUpgradeMul);
                    int mpGain = Mathf.RoundToInt(p.Data.manpower * 0.015f * ecoUpgradeMul);
                    owner.LastMonthlyIncome += tax;
                    owner.Manpower += mpGain;
                    monthlyManpowerGain[p.OwnerCountryId] += mpGain;
                }
            }

            if (LogisticsManager.Instance != null)
            {
                foreach (var route in LogisticsManager.Instance.ActiveTradeRoutes)
                {
                    if (route.IsBlockaded) continue;
                    if (Countries.TryGetValue(route.CountryA, out var ca))
                    {
                        ca.LastTradeIncome += route.TradeValue;
                        ca.LastMonthlyIncome += route.TradeValue;
                    }
                    if (Countries.TryGetValue(route.CountryB, out var cb))
                    {
                        cb.LastTradeIncome += route.TradeValue;
                        cb.LastMonthlyIncome += route.TradeValue;
                    }
                }
            }

            foreach (var c in Countries.Values)
            {

                var buffs = NationalBuffDatabase.EvaluateCountryBuffs(c.Data.id, this);
                c.LastMonthlyIncome += buffs.MonthlyGold;
                c.Manpower += buffs.MonthlyManpower;
                c.Treasury += c.LastMonthlyIncome;

                if (!string.IsNullOrEmpty(c.PuppetMasterId) && Countries.TryGetValue(c.PuppetMasterId, out var overlord) && !c.IsExtinct)
                {
                    int goldTribute = Mathf.RoundToInt(c.LastMonthlyIncome * c.PuppetGoldTributePct);
                    int mpTribute = Mathf.RoundToInt((monthlyManpowerGain.TryGetValue(c.Data.id, out int gMp) ? gMp : 0) * c.PuppetManpowerTributePct);
                    if (goldTribute > 0)
                    {
                        c.Treasury = Mathf.Max(0, c.Treasury - goldTribute);
                        overlord.Treasury += goldTribute;
                        overlord.LastMonthlyIncome += goldTribute;
                    }
                    if (mpTribute > 0)
                    {
                        c.Manpower = Mathf.Max(0, c.Manpower - mpTribute);
                        overlord.Manpower += mpTribute;
                    }

                    int happyDelta = c.PuppetGoldTributePct >= 0.65f ? -4 : -2;
                    if (overlord.AtWarWith.Count > 0) happyDelta -= 2;
                    c.PuppetHappiness = Mathf.Clamp(c.PuppetHappiness + happyDelta, 0, 100);

                    if (c.PuppetHappiness <= 20 && UnityEngine.Random.Range(0, 100) < 45)
                    {
                        string formerMaster = c.PuppetMasterId;
                        c.PuppetMasterId = string.Empty;
                        c.PuppetHappiness = 50;
                        overlord.AlliedWith.Remove(c.Data.id);
                        c.AlliedWith.Remove(formerMaster);
                        DeclareWar(c.Data.id, formerMaster);

                        foreach (var pp in GetOwnedProvinces(c.Data.id))
                            pp.AddTroopSlice(new TroopSlice { Infantry = 1500 });

                        OnPuppetRevolted?.Invoke(c.Data.id, formerMaster);
                    }
                }

                if (!string.IsNullOrEmpty(c.ActiveResearchTechId))
                {
                    c.ResearchTurnsRemaining--;
                    if (c.ResearchTurnsRemaining <= 0)
                    {
                        string finishedId = c.ActiveResearchTechId;
                        c.UnlockedTechs.Add(finishedId);
                        c.ActiveResearchTechId = string.Empty;
                        c.ResearchTurnsRemaining = 0;

                        string playerId = GameSessionContext.Instance != null ? GameSessionContext.Instance.PlayerCountryId : "GER";
                        if (c.Data.id == playerId)
                        {
                            var tech = FindTech(finishedId);
                            string tName = tech != null ? tech.name : finishedId;
                            OnCampaignNotification?.Invoke($"TECHNOLOGY UNLOCKED: {tName}!");
                        }
                    }
                }
            }

            int curTurnNow = GameClock.Instance != null ? GameClock.Instance.TurnNumber : 1;
            string activePlayerId = Core.GameSessionContext.Instance != null ? Core.GameSessionContext.Instance.PlayerCountryId : "GER";
            foreach (var p in ProvinceList)
            {
                if (p.HasObservationBalloon && p.OwnerCountryId == activePlayerId)
                {
                    foreach (var adjId in p.Data.adjacent_provinces)
                    {
                        if (Provinces.TryGetValue(adjId, out var adj) && adj.OwnerCountryId != activePlayerId)
                            adj.ScoutedUntilTurn = Mathf.Max(adj.ScoutedUntilTurn, curTurnNow + 2);
                    }
                }

                if (p.HasFieldHospital && !p.IsSupplyBlocked && Countries.TryGetValue(p.OwnerCountryId, out var hOwner) && hOwner.Manpower >= 300)
                {
                    int regen = Mathf.Min(300, hOwner.Manpower);
                    hOwner.Manpower -= regen;
                    p.AddTroopSlice(new TroopSlice { Infantry = regen });
                }
            }

            foreach (var p in ProvinceList)
            {
                if (p.TrenchLevel > 0)
                {
                    p.EntrenchMonths = 0;
                    continue;
                }
                if (p.Troops < 2000 || !Countries.TryGetValue(p.OwnerCountryId, out var pOwner) || pOwner.AtWarWith.Count == 0)
                {
                    p.EntrenchMonths = 0;
                    continue;
                }

                bool bordersEnemy = false;
                foreach (var adjId in p.Data.adjacent_provinces)
                {
                    if (Provinces.TryGetValue(adjId, out var adj) && pOwner.AtWarWith.Contains(adj.OwnerCountryId))
                    {
                        bordersEnemy = true;
                        break;
                    }
                }

                if (bordersEnemy)
                {
                    p.EntrenchMonths++;
                    if (p.EntrenchMonths >= 2)
                    {
                        p.TrenchLevel = 1;
                        p.EntrenchMonths = 0;
                    }
                }
                else
                {
                    p.EntrenchMonths = 0;
                }
            }

            EvaluateCampaignEndConditions();
            OnWorldStateChanged?.Invoke();
        }

        public void NotifyWorldChanged() => OnWorldStateChanged?.Invoke();
    }
}
