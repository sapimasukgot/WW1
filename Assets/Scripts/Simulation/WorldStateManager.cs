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

    /// <summary>
    /// Status runtime setiap provinsi di peta selama kampanye berlangsung.
    /// </summary>
    public class ProvinceRuntimeState
    {
        public ProvinceData Data;
        public string OwnerCountryId;
        public int Troops;
        public int InfantryCount;
        public int CavalryCount;
        public int ArtilleryCount;
        public int TankCount;
        public int PublicOrder = 40; // Rentang -100 s/d +100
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

            // Sesuaikan selisih pembulatan dengan unit terbanyak.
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

    /// <summary>
    /// Status runtime setiap negara (pemain maupun AI).
    /// </summary>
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
        public int ReliabilityScore = 100; // 100=Steadfast .. 0=Treacherous
        public HashSet<string> UnlockedTechs = new();
        public HashSet<string> AtWarWith = new();
        public HashSet<string> AlliedWith = new();
        public Dictionary<string, int> Relations = new();
    }

    /// <summary>
    /// Mengelola seluruh state dunia 1914 (negara, provinsi, perang awal, dan pendapatan bulanan).
    /// </summary>
    public class WorldStateManager : MonoBehaviour
    {
        public static WorldStateManager Instance { get; private set; }

        public Dictionary<string, CountryRuntimeState> Countries { get; } = new();
        public Dictionary<string, ProvinceRuntimeState> Provinces { get; } = new();
        public List<ProvinceRuntimeState> ProvinceList { get; } = new();

        public event Action OnWorldStateChanged;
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
            var loader = GameDataLoader.Instance;
            if (loader == null || loader.CountriesDb == null || loader.ProvincesDb == null)
            {
                Debug.LogError("[WorldStateManager] GameDataLoader belum siap.");
                return;
            }

            Countries.Clear();
            Provinces.Clear();
            ProvinceList.Clear();

            // 1. Inisialisasi seluruh negara dari countries.json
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

            // Hubungan diplomatik awal (netral = 0, sekutu = +60, musuh = -80)
            foreach (var a in Countries.Values)
            {
                foreach (var b in Countries.Values)
                {
                    if (a.Data.id != b.Data.id)
                        a.Relations[b.Data.id] = 0;
                }
            }

            // 2. Terapkan aliansi & perang awal Juli 1914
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

            // 3. Inisialisasi 290+ provinsi
            foreach (var p in loader.ProvincesDb.provinces)
            {
                bool hasArtillery = Countries.TryGetValue(p.owner_id, out var cState) &&
                                    (cState.UnlockedTechs.Contains("heavy_howitzers") || cState.UnlockedTechs.Contains("field_artillery_75"));
                var pState = new ProvinceRuntimeState
                {
                    Data = p,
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
            OnWorldStateChanged?.Invoke();
            return true;
        }

        public void TransferProvinceOwnership(ProvinceRuntimeState prov, string newOwnerId, int newGarrisonTroops, bool isConquest = true)
        {
            if (prov == null || !Countries.ContainsKey(newOwnerId)) return;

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
                int penalty = PublicOrderManager.Instance != null
                    ? PublicOrderManager.Instance.GetConfig().conquest_instability_penalty
                    : -25;
                int minOrder = PublicOrderManager.Instance != null
                    ? PublicOrderManager.Instance.GetConfig().min_value
                    : -100;
                prov.PublicOrder = Mathf.Max(minOrder, prov.PublicOrder + penalty);
            }

            LogisticsManager.Instance?.RecalculateAllLogistics();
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

            // Hitung pemasukan pajak dan tenaga kerja bulanan untuk seluruh negara
            foreach (var kv in Countries)
            {
                kv.Value.LastMonthlyIncome = 0;
                kv.Value.LastTradeIncome = 0;
            }

            foreach (var p in ProvinceList)
            {
                if (Countries.TryGetValue(p.OwnerCountryId, out var owner))
                {
                    float orderFactor = p.PublicOrder >= 0 ? 1.0f : Mathf.Max(0.3f, 1.0f + p.PublicOrder / 200f);
                    int tax = Mathf.RoundToInt(p.Data.economy * 1.4f * orderFactor);
                    owner.LastMonthlyIncome += tax;
                    owner.Manpower += Mathf.RoundToInt(p.Data.manpower * 0.12f);
                }
            }

            // Tambahkan pemasukan Trade Routes yang tidak terblokade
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
                c.Treasury += c.LastMonthlyIncome;
            }

            OnWorldStateChanged?.Invoke();
        }

        public void NotifyWorldChanged() => OnWorldStateChanged?.Invoke();
    }
}
