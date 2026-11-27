using System;
using System.Collections.Generic;
using UnityEngine;
using WW1GrandStrategy.Core;

namespace WW1GrandStrategy.Simulation
{
    /// <summary>
    /// Status runtime setiap provinsi di peta selama kampanye berlangsung.
    /// </summary>
    public class ProvinceRuntimeState
    {
        public ProvinceData Data;
        public string OwnerCountryId;
        public int Troops;
        public int PublicOrder = 40; // Rentang -100 s/d +100
        public bool IsSupplyBlocked;
        public bool IsTradeBlocked;
        public bool HasPort => Data.is_coastal;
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
                var pState = new ProvinceRuntimeState
                {
                    Data = p,
                    OwnerCountryId = p.owner_id,
                    Troops = p.starting_garrison,
                    PublicOrder = p.is_capital ? 65 : 35
                };
                Provinces[p.id] = pState;
                ProvinceList.Add(pState);
            }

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
