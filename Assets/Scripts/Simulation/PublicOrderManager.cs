using System;
using UnityEngine;
using WW1GrandStrategy.Core;

namespace WW1GrandStrategy.Simulation
{
    /// <summary>
    /// Mengelola stabilitas provinsi (Public Order -100 s/d +100), efek blokade suplai/laut,
    /// aksi pemulihan ketertiban, dan munculnya pemberontakan (REB) saat stabilitas mencapai -100.
    /// </summary>
    public class PublicOrderManager : MonoBehaviour
    {
        public static PublicOrderManager Instance { get; private set; }

        public const int SuppressCostGold = 80;
        public const int SuppressOrderBoost = 22;

        public event Action<ProvinceRuntimeState, string> OnRebelUprising;
        public event Action OnPublicOrderUpdated;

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

        public PublicOrderConfig GetConfig()
        {
            var cfg = GameDataLoader.Instance?.CombatConfigDb?.public_order;
            if (cfg != null) return cfg;

            return new PublicOrderConfig
            {
                min_value = -100,
                max_value = 100,
                riot_threshold = -100,
                supply_blockade_penalty_per_turn = -12,
                war_weariness_penalty_per_turn = -3,
                conquest_instability_penalty = -25,
                garrison_bonus_per_1000_troops = 4,
                supply_intact_bonus_per_turn = 3
            };
        }

        public int CalculateMonthlyDelta(ProvinceRuntimeState prov, CountryRuntimeState owner)
        {
            if (prov == null || owner == null) return 0;
            if (prov.OwnerCountryId == "REB") return 0;

            var cfg = GetConfig();
            int delta = 0;

            if (prov.IsSupplyBlocked || prov.IsNavalBlockaded)
                delta += cfg.supply_blockade_penalty_per_turn;
            else
                delta += cfg.supply_intact_bonus_per_turn;

            if (owner.AtWarWith.Count > 0)
                delta += cfg.war_weariness_penalty_per_turn;

            int garrisonK = prov.Troops / 1000;
            delta += garrisonK * cfg.garrison_bonus_per_1000_troops;

            if (owner.UnlockedTechs.Contains("railway_mobilization"))
                delta += 5;

            return delta;
        }

        public void ProcessMonthlyPublicOrder()
        {
            var world = WorldStateManager.Instance;
            if (world == null) return;
            var cfg = GetConfig();

            foreach (var prov in world.ProvinceList)
            {
                if (!world.Countries.TryGetValue(prov.OwnerCountryId, out var owner)) continue;
                if (prov.OwnerCountryId == "REB") continue;

                // Atrisi ringan untuk pasukan yang terputus suplainya atau sedang diblokade laut.
                if ((prov.IsSupplyBlocked || prov.IsNavalBlockaded) && prov.Troops > 50)
                {
                    int attrition = Mathf.Max(15, Mathf.RoundToInt(prov.Troops * 0.05f));
                    prov.RemoveTroopsProportionally(attrition);
                }

                int delta = CalculateMonthlyDelta(prov, owner);
                prov.PublicOrder = Mathf.Clamp(prov.PublicOrder + delta, cfg.min_value, cfg.max_value);

                if (prov.PublicOrder <= cfg.riot_threshold)
                {
                    TriggerRebelUprising(world, prov);
                }
            }

            OnPublicOrderUpdated?.Invoke();
        }

        public bool CanSuppressUnrest(string countryId, ProvinceRuntimeState prov, out string reason)
        {
            var world = WorldStateManager.Instance;
            if (world == null || prov == null)
            {
                reason = "Invalid province.";
                return false;
            }
            if (prov.OwnerCountryId != countryId)
            {
                reason = "You do not own this province.";
                return false;
            }
            if (!world.Countries.TryGetValue(countryId, out var c) || c.Treasury < SuppressCostGold)
            {
                reason = $"Requires {SuppressCostGold} Gold.";
                return false;
            }
            if (prov.PublicOrder >= GetConfig().max_value)
            {
                reason = "Public Order is already at maximum (+100).";
                return false;
            }

            reason = string.Empty;
            return true;
        }

        public bool SuppressUnrest(string countryId, string provinceId)
        {
            var world = WorldStateManager.Instance;
            if (world == null || !world.Provinces.TryGetValue(provinceId, out var prov)) return false;
            if (!CanSuppressUnrest(countryId, prov, out _)) return false;

            var c = world.Countries[countryId];
            c.Treasury -= SuppressCostGold;
            prov.PublicOrder = Mathf.Clamp(prov.PublicOrder + SuppressOrderBoost, GetConfig().min_value, GetConfig().max_value);

            OnPublicOrderUpdated?.Invoke();
            world.NotifyWorldChanged();
            return true;
        }

        private void TriggerRebelUprising(WorldStateManager world, ProvinceRuntimeState prov)
        {
            string formerOwnerId = prov.OwnerCountryId;
            if (!world.Countries.ContainsKey("REB")) return;

            int rebelStrength = Mathf.Clamp(Mathf.RoundToInt(prov.Data.manpower * 0.45f), 600, 3500);

            // Jika garnisun lokal jauh lebih lemah dari massa pemberontak, wilayah jatuh ke REB.
            // Jika garnisun kuat, bentrokan memukul pemberontak dan memangkas garnisun.
            if (rebelStrength >= prov.Troops)
            {
                int survivingRebels = Mathf.Max(400, rebelStrength - prov.Troops / 2);
                world.TransferProvinceOwnership(prov, "REB", survivingRebels, isConquest: false);
                prov.PublicOrder = 0;

                if (world.Countries.TryGetValue(formerOwnerId, out var oldOwner) &&
                    world.Countries.TryGetValue("REB", out var reb))
                {
                    oldOwner.AtWarWith.Add("REB");
                    reb.AtWarWith.Add(formerOwnerId);
                }
                OnRebelUprising?.Invoke(prov, formerOwnerId);
            }
            else
            {
                prov.RemoveTroopsProportionally(Mathf.RoundToInt(rebelStrength * 0.6f));
                prov.PublicOrder = -60;
                OnRebelUprising?.Invoke(prov, formerOwnerId);
            }
        }
    }
}
