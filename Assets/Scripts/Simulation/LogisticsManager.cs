using System;
using System.Collections.Generic;
using UnityEngine;
using WW1GrandStrategy.Core;

namespace WW1GrandStrategy.Simulation
{
    public class TradeRouteRuntime
    {
        public string CountryA;
        public string CountryB;
        public string FromProvinceId;
        public string ToProvinceId;
        public List<string> PathProvinceIds = new();
        public int TradeValue;
        public bool IsBlockaded;
    }

    public class SupplyLinkRuntime
    {
        public string CountryId;
        public string FromProvinceId;
        public string ToProvinceId;
        public bool IsSeaLane;
        public bool IsBlocked;
    }

    /// <summary>
    /// Menghitung Supply Routes (dari ibu kota ke seluruh provinsi milik negara)
    /// serta Trade Routes antarnegara yang sedang damai/sekutu.
    /// Jika jalur diputus wilayah atau blokade musuh, provinsi otomatis berstatus Supply Blocked.
    /// </summary>
    public class LogisticsManager : MonoBehaviour
    {
        public static LogisticsManager Instance { get; private set; }

        public List<TradeRouteRuntime> ActiveTradeRoutes { get; } = new();
        public List<SupplyLinkRuntime> ActiveSupplyLinks { get; } = new();

        public event Action OnLogisticsUpdated;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }
            Instance = this;
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        public void RecalculateAllLogistics()
        {
            var world = WorldStateManager.Instance;
            if (world == null) return;

            ActiveSupplyLinks.Clear();
            ActiveTradeRoutes.Clear();

            // 1. Hitung Supply Routes (BFS dari ibu kota negara)
            foreach (var p in world.ProvinceList)
            {
                p.IsSupplyBlocked = true;
                p.IsTradeBlocked = p.IsNavalBlockaded;
            }

            foreach (var country in world.Countries.Values)
            {
                string capId = country.Data.capital_province_id;
                if (string.IsNullOrEmpty(capId) || !world.Provinces.TryGetValue(capId, out var capProv))
                    continue;
                if (capProv.OwnerCountryId != country.Data.id)
                    continue;

                ComputeCountrySupplyBFS(world, country, capProv);
            }

            // 2. Bangun jaringan Trade Routes antar kekuatan utama & tetangga yang berdamai
            BuildInternationalTradeRoutes(world);

            OnLogisticsUpdated?.Invoke();
        }

        private void ComputeCountrySupplyBFS(WorldStateManager world, CountryRuntimeState country, ProvinceRuntimeState capital)
        {
            var visited = new HashSet<string> { capital.Data.id };
            var queue = new Queue<ProvinceRuntimeState>();
            capital.IsSupplyBlocked = false;
            queue.Enqueue(capital);

            while (queue.Count > 0)
            {
                var current = queue.Dequeue();

                // Jalur darat ke provinsi tetangga milik sendiri atau sekutu
                foreach (var adjId in current.Data.adjacent_provinces)
                {
                    if (visited.Contains(adjId)) continue;
                    if (!world.Provinces.TryGetValue(adjId, out var next)) continue;

                    if (CanPassSupply(country, next))
                    {
                        visited.Add(adjId);
                        if (next.OwnerCountryId == country.Data.id)
                            next.IsSupplyBlocked = false;

                        ActiveSupplyLinks.Add(new SupplyLinkRuntime
                        {
                            CountryId = country.Data.id,
                            FromProvinceId = current.Data.id,
                            ToProvinceId = next.Data.id,
                            IsSeaLane = false,
                            IsBlocked = false
                        });
                        queue.Enqueue(next);
                    }
                }

                // Jalur laut (Sea Lanes) jika kedua pelabuhan tidak sedang diblokade laut musuh
                if (!current.IsNavalBlockaded)
                {
                    foreach (var seaId in current.Data.sea_adjacent_provinces)
                    {
                        if (visited.Contains(seaId)) continue;
                        if (!world.Provinces.TryGetValue(seaId, out var next)) continue;

                        if (!next.IsNavalBlockaded && CanPassSupply(country, next))
                        {
                            visited.Add(seaId);
                            if (next.OwnerCountryId == country.Data.id)
                                next.IsSupplyBlocked = false;

                            ActiveSupplyLinks.Add(new SupplyLinkRuntime
                            {
                                CountryId = country.Data.id,
                                FromProvinceId = current.Data.id,
                                ToProvinceId = next.Data.id,
                                IsSeaLane = true,
                                IsBlocked = false
                            });
                            queue.Enqueue(next);
                        }
                    }
                }
            }
        }

        private static bool CanPassSupply(CountryRuntimeState country, ProvinceRuntimeState province)
        {
            if (province.OwnerCountryId == country.Data.id) return true;
            if (country.AlliedWith.Contains(province.OwnerCountryId)) return true;
            if (worldHasPuppetRelation(country, province.OwnerCountryId)) return true;
            return false;
        }

        private static bool worldHasPuppetRelation(CountryRuntimeState country, string otherId)
        {
            if (country.PuppetMasterId == otherId) return true;
            if (WorldStateManager.Instance.Countries.TryGetValue(otherId, out var other))
                return other.PuppetMasterId == country.Data.id;
            return false;
        }

        private void BuildInternationalTradeRoutes(WorldStateManager world)
        {
            // Daftar rute dagang historis utama 1914 (otomatis terblokade jika kedua negara berperang)
            var historicalPairs = new (string countryA, string provA, string countryB, string provB, int val)[]
            {
                ("GER", "hanover", "HOL", "holland", 38),
                ("GER", "silesia", "AUH", "bohemia", 42),
                ("GER", "bavaria", "SWI", "switzerland", 30),
                ("GER", "constantinople", "OTT", "constantinople", 32), // Berlin-Baghdad corridor
                ("ENG", "london", "FRA", "picardy", 50),
                ("ENG", "wessex", "USA", "mid_atlantic", 65),
                ("ENG", "london", "CAN", "ontario", 40),
                ("ENG", "cairo", "RAJ", "bombay", 48),
                ("ENG", "malaya", "AST", "new_south_wales", 36),
                ("FRA", "provence", "FRA", "algiers", 30),
                ("FRA", "aquitaine", "SPA", "catalonia", 28),
                ("RUS", "st_petersburg", "SWE", "svealand", 30),
                ("RUS", "odessa", "OTT", "constantinople", 34),
                ("USA", "california", "JAP", "kanto", 46),
                ("JAP", "kyushu", "CHI", "jiangsu", 40),
                ("HOL", "java", "ENG", "malaya", 34),
                ("BRA", "rio_de_janeiro", "ARG", "buenos_aires", 30),
                ("ITA", "lazio", "ENG", "cairo", 28)
            };

            foreach (var (cA, pA, cB, pB, val) in historicalPairs)
            {
                if (!world.Countries.TryGetValue(cA, out var stateA) ||
                    !world.Countries.TryGetValue(cB, out var stateB))
                    continue;
                if (!world.Provinces.TryGetValue(pA, out var provA) ||
                    !world.Provinces.TryGetValue(pB, out var provB))
                    continue;

                bool atWar = stateA.AtWarWith.Contains(cB) ||
                             provA.IsSupplyBlocked ||
                             provB.IsSupplyBlocked;

                if (atWar)
                {
                    provA.IsTradeBlocked = true;
                    provB.IsTradeBlocked = true;
                }

                ActiveTradeRoutes.Add(new TradeRouteRuntime
                {
                    CountryA = cA,
                    CountryB = cB,
                    FromProvinceId = pA,
                    ToProvinceId = pB,
                    PathProvinceIds = new List<string> { pA, pB },
                    TradeValue = val,
                    IsBlockaded = atWar
                });
            }
        }
    }
}
