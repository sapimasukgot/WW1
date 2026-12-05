using System;
using System.Collections.Generic;
using UnityEngine;
using WW1GrandStrategy.Core;

namespace WW1GrandStrategy.Simulation
{
    public class IncomingAiAttack
    {
        public ProvinceRuntimeState FromProvince;
        public ProvinceRuntimeState TargetProvince;
        public int AttackingTroops;
    }

    public class StrategicAiManager : MonoBehaviour
    {
        public static StrategicAiManager Instance { get; private set; }

        public event Action<IncomingAiAttack> OnPlayerProvinceAttacked;
        public event Action<string> OnAiSummaryMessage;

        private readonly Queue<IncomingAiAttack> _pendingPlayerDefenses = new();
        private readonly System.Random _rng = new();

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
                GameClock.Instance.OnMonthTurnChanged += HandleMonthTurn;
        }

        private void OnDestroy()
        {
            if (GameClock.Instance != null)
                GameClock.Instance.OnMonthTurnChanged -= HandleMonthTurn;
            if (Instance == this) Instance = null;
        }

        public bool TryDequeueNextPlayerDefense(out IncomingAiAttack attack)
        {
            var world = WorldStateManager.Instance;
            string playerId = GameSessionContext.Instance != null ? GameSessionContext.Instance.PlayerCountryId : "GER";
            CountryRuntimeState playerCountry = null;
            if (world != null) world.Countries.TryGetValue(playerId, out playerCountry);

            while (_pendingPlayerDefenses.Count > 0)
            {
                var next = _pendingPlayerDefenses.Dequeue();
                bool stillAtWar = playerCountry == null || playerCountry.AtWarWith.Contains(next.FromProvince.OwnerCountryId);
                if (next.FromProvince != null && next.TargetProvince != null &&
                    next.TargetProvince.OwnerCountryId == playerId &&
                    next.FromProvince.OwnerCountryId != playerId &&
                    stillAtWar &&
                    next.FromProvince.Troops >= 600)
                {
                    attack = next;
                    return true;
                }
            }
            attack = null;
            return false;
        }

        private void HandleMonthTurn(DateTime date, int turnNumber)
        {
            var world = WorldStateManager.Instance;
            var army = ArmyManager.Instance;
            if (world == null || army == null) return;
            if (GameSessionContext.Instance != null && !GameSessionContext.Instance.CampaignStarted) return;

            string playerId = GameSessionContext.Instance != null ? GameSessionContext.Instance.PlayerCountryId : "GER";
            int aiBattlesResolved = 0;
            int aiProvincesCaptured = 0;

            foreach (var kv in world.Countries)
            {
                string cid = kv.Key;
                var country = kv.Value;
                if (cid == playerId || cid == "REB") continue;

                var owned = world.GetOwnedProvinces(cid);
                if (owned.Count == 0) continue;

                string personality = string.IsNullOrEmpty(country.Data.ai_personality) ? "Neutral" : country.Data.ai_personality;
                float attackThreshold = personality switch
                {
                    "Aggressive" => 1.15f,
                    "Expansionist" => 1.25f,
                    "Defensive" => 1.55f,
                    _ => 1.38f
                };

                var frontline = new List<ProvinceRuntimeState>();
                var rear = new List<ProvinceRuntimeState>();
                foreach (var p in owned)
                {
                    if (BordersHostile(p, country, world)) frontline.Add(p);
                    else rear.Add(p);
                }

                if (frontline.Count > 0 && country.Treasury >= 180)
                {
                    float trenchChance = personality == "Defensive" ? 0.65f : 0.30f;
                    if (_rng.NextDouble() < trenchChance)
                    {
                        ProvinceRuntimeState weakFront = FindWeakestProvince(frontline);
                        if (weakFront != null && weakFront.TrenchLevel < 2 &&
                            world.CanBuildOrUpgradeTrench(cid, weakFront, out _))
                        {
                            world.BuildOrUpgradeTrench(cid, weakFront.Data.id, out _);
                        }
                    }
                }

                int recruits = 0;
                while (recruits < 2 && country.Treasury >= 120 && country.Manpower >= 1200)
                {
                    ProvinceRuntimeState recruitTarget = frontline.Count > 0
                        ? FindWeakestProvince(frontline)
                        : FindCapitalOrFirst(country, owned, world);
                    if (recruitTarget == null) break;

                    UnitCategory cat = PickAiRecruitCategory(country);
                    if (!army.CanRecruit(cid, recruitTarget, cat, out _))
                        cat = UnitCategory.Infantry;

                    if (army.RecruitUnit(cid, recruitTarget.Data.id, cat))
                        recruits++;
                    else
                        break;
                }

                if (frontline.Count > 0 && rear.Count > 0)
                {
                    foreach (var rProv in rear)
                    {
                        if (rProv.Troops < 2800) continue;
                        foreach (var adjId in rProv.Data.adjacent_provinces)
                        {
                            if (!world.Provinces.TryGetValue(adjId, out var adj)) continue;
                            if (adj.OwnerCountryId == cid && frontline.Contains(adj))
                            {
                                int sendAmt = Mathf.RoundToInt(rProv.Troops * 0.50f);
                                if (sendAmt >= 600)
                                    army.MoveFriendlyTroops(rProv.Data.id, adj.Data.id, sendAmt);
                                break;
                            }
                        }
                    }
                }

                if (country.AtWarWith.Count == 0 || frontline.Count == 0) continue;

                ProvinceRuntimeState bestFrom = null;
                ProvinceRuntimeState bestTarget = null;
                float bestRatio = 0f;

                foreach (var src in frontline)
                {
                    if (src.Troops < 1400) continue;
                    int sendable = Mathf.RoundToInt(src.Troops * 0.70f);
                    foreach (var adjId in src.Data.adjacent_provinces)
                    {
                        if (!world.Provinces.TryGetValue(adjId, out var dst)) continue;
                        if (!country.AtWarWith.Contains(dst.OwnerCountryId)) continue;

                        float trenchPenalty = 1f + dst.TrenchLevel * 0.20f;
                        float effectiveDef = Mathf.Max(400f, dst.Troops * trenchPenalty);
                        float ratio = sendable / effectiveDef;
                        if (ratio >= attackThreshold && ratio > bestRatio)
                        {
                            bestRatio = ratio;
                            bestFrom = src;
                            bestTarget = dst;
                        }
                    }
                }

                if (bestFrom != null && bestTarget != null)
                {
                    int sendTroops = Mathf.Clamp(Mathf.RoundToInt(bestFrom.Troops * 0.70f), 600, bestFrom.Troops - 200);
                    if (bestTarget.OwnerCountryId == playerId)
                    {

                        var incoming = new IncomingAiAttack
                        {
                            FromProvince = bestFrom,
                            TargetProvince = bestTarget,
                            AttackingTroops = sendTroops
                        };
                        _pendingPlayerDefenses.Enqueue(incoming);
                    }
                    else
                    {

                        var report = CombatResolver.AutoResolveBattle(bestFrom, bestTarget, sendTroops);
                        if (report != null)
                        {
                            aiBattlesResolved++;
                            if (report.AttackerWon) aiProvincesCaptured++;
                        }
                    }
                }
            }

            if (aiBattlesResolved > 0)
            {
                OnAiSummaryMessage?.Invoke($"Global Fronts: {aiBattlesResolved} AI battles fought ({aiProvincesCaptured} provinces captured).");
            }

            if (_pendingPlayerDefenses.Count > 0 && TryDequeueNextPlayerDefense(out var nextAtk))
            {
                GameClock.Instance?.SetSpeed(0);
                OnPlayerProvinceAttacked?.Invoke(nextAtk);
            }
        }

        private static bool BordersHostile(ProvinceRuntimeState prov, CountryRuntimeState owner, WorldStateManager world)
        {
            if (owner.AtWarWith.Count == 0) return false;
            foreach (var adjId in prov.Data.adjacent_provinces)
            {
                if (world.Provinces.TryGetValue(adjId, out var adj) && owner.AtWarWith.Contains(adj.OwnerCountryId))
                    return true;
            }
            return false;
        }

        private static ProvinceRuntimeState FindWeakestProvince(List<ProvinceRuntimeState> list)
        {
            ProvinceRuntimeState weakest = null;
            foreach (var p in list)
            {
                if (weakest == null || p.Troops < weakest.Troops) weakest = p;
            }
            return weakest;
        }

        private static ProvinceRuntimeState FindCapitalOrFirst(CountryRuntimeState c, List<ProvinceRuntimeState> owned, WorldStateManager world)
        {
            if (!string.IsNullOrEmpty(c.Data.capital_province_id) &&
                world.Provinces.TryGetValue(c.Data.capital_province_id, out var cap) &&
                cap.OwnerCountryId == c.Data.id)
                return cap;
            return owned.Count > 0 ? owned[0] : null;
        }

        private UnitCategory PickAiRecruitCategory(CountryRuntimeState c)
        {
            double roll = _rng.NextDouble();
            if (roll < 0.14 && c.UnlockedTechs.Contains("armored_tank") && c.Treasury >= 260)
                return UnitCategory.Tank;
            if (roll < 0.34 && (c.UnlockedTechs.Contains("heavy_howitzers") || c.UnlockedTechs.Contains("field_artillery_75")) && c.Treasury >= 180)
                return UnitCategory.Artillery;
            if (roll < 0.50 && c.Treasury >= 130)
                return UnitCategory.Cavalry;
            return UnitCategory.Infantry;
        }
    }
}
