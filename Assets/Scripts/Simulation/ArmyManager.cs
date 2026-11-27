using System;
using UnityEngine;
using WW1GrandStrategy.Core;

namespace WW1GrandStrategy.Simulation
{
    public enum UnitCategory
    {
        Infantry,
        Cavalry,
        Artillery,
        Tank
    }

    /// <summary>
    /// Menangani perekrutan pasukan, pergerakan antar-provinsi (darat & laut),
    /// pemasangan blokade laut pada pelabuhan musuh, serta pemicu pertempuran.
    /// </summary>
    public class ArmyManager : MonoBehaviour
    {
        public static ArmyManager Instance { get; private set; }

        public const int NavalBlockadeCostGold = 90;

        public event Action<string> OnStatusMessage;
        public event Action<ProvinceRuntimeState, ProvinceRuntimeState, int, bool> OnTacticalBattleRequested;
        public event Action<BattleOutcomeReport> OnAutoBattleResolved;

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

        public static void GetUnitCost(UnitCategory unit, out int goldCost, out int manpowerCost, out int headcount, out string requiredTech)
        {
            switch (unit)
            {
                case UnitCategory.Cavalry:
                    goldCost = 85;
                    manpowerCost = 350;
                    headcount = 350;
                    requiredTech = string.Empty;
                    break;
                case UnitCategory.Artillery:
                    goldCost = 130;
                    manpowerCost = 250;
                    headcount = 250;
                    requiredTech = "heavy_howitzers";
                    break;
                case UnitCategory.Tank:
                    goldCost = 220;
                    manpowerCost = 150;
                    headcount = 150;
                    requiredTech = "armored_tank";
                    break;
                default:
                    goldCost = 60;
                    manpowerCost = 500;
                    headcount = 500;
                    requiredTech = string.Empty;
                    break;
            }
        }

        public bool CanRecruit(string countryId, ProvinceRuntimeState prov, UnitCategory unit, out string reason)
        {
            var world = WorldStateManager.Instance;
            if (world == null || prov == null)
            {
                reason = "No province selected.";
                return false;
            }
            if (prov.OwnerCountryId != countryId)
            {
                reason = "Province belongs to another nation.";
                return false;
            }
            if (!world.Countries.TryGetValue(countryId, out var c))
            {
                reason = "Country state missing.";
                return false;
            }

            GetUnitCost(unit, out int gold, out int mp, out _, out string reqTech);

            if (!string.IsNullOrEmpty(reqTech) && !c.UnlockedTechs.Contains(reqTech))
            {
                // Artileri dasar juga boleh dibuka oleh Quick-Firing Field Artillery (field_artillery_75)
                if (!(unit == UnitCategory.Artillery && c.UnlockedTechs.Contains("field_artillery_75")))
                {
                    reason = $"Requires technology: {reqTech}.";
                    return false;
                }
            }
            if (c.Treasury < gold)
            {
                reason = $"Need {gold} Gold (have {c.Treasury}).";
                return false;
            }
            if (c.Manpower < mp)
            {
                reason = $"Need {mp:N0} Manpower (have {c.Manpower:N0}).";
                return false;
            }

            reason = string.Empty;
            return true;
        }

        public bool RecruitUnit(string countryId, string provinceId, UnitCategory unit)
        {
            var world = WorldStateManager.Instance;
            if (world == null || !world.Provinces.TryGetValue(provinceId, out var prov)) return false;
            if (!CanRecruit(countryId, prov, unit, out string reason))
            {
                OnStatusMessage?.Invoke(reason);
                return false;
            }

            var c = world.Countries[countryId];
            GetUnitCost(unit, out int gold, out int mp, out int headcount, out _);

            c.Treasury -= gold;
            c.Manpower -= mp;

            switch (unit)
            {
                case UnitCategory.Infantry: prov.InfantryCount += headcount; break;
                case UnitCategory.Cavalry: prov.CavalryCount += headcount; break;
                case UnitCategory.Artillery: prov.ArtilleryCount += headcount; break;
                case UnitCategory.Tank: prov.TankCount += headcount; break;
            }
            prov.RecalculateTotalTroops();

            OnStatusMessage?.Invoke($"Recruited +{headcount} {unit} in {prov.Data.name}.");
            world.NotifyWorldChanged();
            return true;
        }

        public bool CanReachProvince(ProvinceRuntimeState from, ProvinceRuntimeState to, out bool viaSea, out string reason)
        {
            viaSea = false;
            if (from == null || to == null || from == to)
            {
                reason = "Select a different target province.";
                return false;
            }

            if (from.Data.adjacent_provinces.Contains(to.Data.id))
            {
                reason = string.Empty;
                return true;
            }

            if (from.Data.sea_adjacent_provinces.Contains(to.Data.id))
            {
                if (from.IsNavalBlockaded)
                {
                    reason = "Departure port is under enemy naval blockade.";
                    return false;
                }
                viaSea = true;
                reason = string.Empty;
                return true;
            }

            reason = "Target is not adjacent by land or sea lane.";
            return false;
        }

        public bool IsHostileTarget(string actingCountryId, ProvinceRuntimeState target)
        {
            var world = WorldStateManager.Instance;
            if (world == null || target == null) return false;
            if (target.OwnerCountryId == actingCountryId) return false;
            if (!world.Countries.TryGetValue(actingCountryId, out var actor)) return false;
            return actor.AtWarWith.Contains(target.OwnerCountryId);
        }

        public bool IsFriendlyMovementTarget(string actingCountryId, ProvinceRuntimeState target)
        {
            var world = WorldStateManager.Instance;
            if (world == null || target == null) return false;
            if (target.OwnerCountryId == actingCountryId) return true;
            if (!world.Countries.TryGetValue(actingCountryId, out var actor)) return false;
            return actor.AlliedWith.Contains(target.OwnerCountryId);
        }

        public bool MoveFriendlyTroops(string fromProvId, string toProvId, int amount)
        {
            var world = WorldStateManager.Instance;
            if (world == null) return false;
            if (!world.Provinces.TryGetValue(fromProvId, out var from) ||
                !world.Provinces.TryGetValue(toProvId, out var to))
                return false;

            if (!CanReachProvince(from, to, out _, out string reachErr))
            {
                OnStatusMessage?.Invoke(reachErr);
                return false;
            }

            if (from.OwnerCountryId != to.OwnerCountryId)
            {
                OnStatusMessage?.Invoke("Can only transfer troops between your own provinces.");
                return false;
            }

            int movable = Mathf.Clamp(amount, 0, Mathf.Max(0, from.Troops - 100));
            if (movable <= 0)
            {
                OnStatusMessage?.Invoke("Keep at least 100 garrison troops behind.");
                return false;
            }

            var movedSlice = from.ExtractTroopSlice(movable);
            to.AddTroopSlice(movedSlice);

            // Jika jenderal berada di provinsi asal dan mayoritas pasukan dipindahkan, pindahkan jenderal jika tujuan kosong.
            if (!string.IsNullOrEmpty(from.AssignedGeneralId) &&
                string.IsNullOrEmpty(to.AssignedGeneralId) &&
                movable >= from.Troops)
            {
                GeneralManager.Instance?.AssignGeneralToProvince(from.AssignedGeneralId, to.Data.id);
            }

            LogisticsManager.Instance?.RecalculateAllLogistics();
            OnStatusMessage?.Invoke($"Moved {movable:N0} troops from {from.Data.name} to {to.Data.name}.");
            world.NotifyWorldChanged();
            return true;
        }

        public bool CanDeployNavalBlockade(string countryId, ProvinceRuntimeState target, out string reason)
        {
            var world = WorldStateManager.Instance;
            if (world == null || target == null)
            {
                reason = "Invalid target.";
                return false;
            }
            if (!target.HasPort)
            {
                reason = "Target province is landlocked.";
                return false;
            }
            if (!world.Countries.TryGetValue(countryId, out var actor) || !actor.AtWarWith.Contains(target.OwnerCountryId))
            {
                reason = "Must be at war with the province owner.";
                return false;
            }
            if (target.IsNavalBlockaded)
            {
                reason = "Port is already blockaded.";
                return false;
            }
            bool hasOwnPort = false;
            foreach (var p in world.GetOwnedProvinces(countryId))
            {
                if (p.HasPort && !p.IsNavalBlockaded)
                {
                    hasOwnPort = true;
                    break;
                }
            }
            if (!hasOwnPort)
            {
                reason = "Requires an unblockaded friendly port.";
                return false;
            }
            if (actor.Treasury < NavalBlockadeCostGold)
            {
                reason = $"Requires {NavalBlockadeCostGold} Gold.";
                return false;
            }

            reason = string.Empty;
            return true;
        }

        public bool DeployNavalBlockade(string countryId, string targetProvId)
        {
            var world = WorldStateManager.Instance;
            if (world == null || !world.Provinces.TryGetValue(targetProvId, out var target)) return false;
            if (!CanDeployNavalBlockade(countryId, target, out string err))
            {
                OnStatusMessage?.Invoke(err);
                return false;
            }

            world.Countries[countryId].Treasury -= NavalBlockadeCostGold;
            target.IsNavalBlockaded = true;
            target.BlockadedByCountryId = countryId;

            LogisticsManager.Instance?.RecalculateAllLogistics();
            OnStatusMessage?.Invoke($"Naval blockade established on {target.Data.name}!");
            world.NotifyWorldChanged();
            return true;
        }

        public void LaunchAttack(string fromProvId, string targetProvId, int attackingTroops, bool openTacticalClash)
        {
            var world = WorldStateManager.Instance;
            if (world == null) return;
            if (!world.Provinces.TryGetValue(fromProvId, out var from) ||
                !world.Provinces.TryGetValue(targetProvId, out var target))
                return;

            if (!CanReachProvince(from, target, out _, out string reachErr))
            {
                OnStatusMessage?.Invoke(reachErr);
                return;
            }
            if (!IsHostileTarget(from.OwnerCountryId, target))
            {
                OnStatusMessage?.Invoke("Declare war before attacking this nation.");
                return;
            }

            int sendTroops = Mathf.Clamp(attackingTroops, 50, Mathf.Max(0, from.Troops - 100));
            if (sendTroops < 50)
            {
                OnStatusMessage?.Invoke("Insufficient troops in source province to attack.");
                return;
            }

            if (openTacticalClash)
            {
                OnTacticalBattleRequested?.Invoke(from, target, sendTroops, false);
            }
            else
            {
                var report = CombatResolver.AutoResolveBattle(from, target, sendTroops);
                OnAutoBattleResolved?.Invoke(report);
                world.NotifyWorldChanged();
            }
        }
    }
}
