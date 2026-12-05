using System;
using System.Collections.Generic;
using UnityEngine;
using WW1GrandStrategy.Core;

namespace WW1GrandStrategy.Simulation
{
    public enum TacticalStance
    {
        Offensive,
        Defensive,
        Spy
    }

    public enum RoundOutcome
    {
        AttackerWin,
        DefenderWin,
        Draw
    }

    public class TacticalRoundResult
    {
        public int RoundNumber;
        public TacticalStance AttackerStance;
        public TacticalStance DefenderStance;
        public RoundOutcome Outcome;
        public string UpsetTag;
        public int AttackerCasualties;
        public int DefenderCasualties;
        public string Narrative;
    }

    public class BattleOutcomeReport
    {
        public string AttackerCountryId;
        public string DefenderCountryId;
        public string ProvinceId;
        public string ProvinceName;
        public bool AttackerWon;
        public bool EndedByAnnihilation;
        public int AttackerPoints;
        public int DefenderPoints;
        public int AttackerTotalLosses;
        public int DefenderTotalLosses;
        public int AttackerSurvivors;
        public int DefenderSurvivors;
        public GeneralRuntimeState PromotedAttackerGeneral;
        public GeneralRuntimeState PromotedDefenderGeneral;
        public List<TacticalRoundResult> Rounds = new();
    }

    public class TacticalClashSession
    {
        public ProvinceRuntimeState FromProvince;
        public ProvinceRuntimeState TargetProvince;
        public string AttackerCountryId;
        public string DefenderCountryId;
        public TroopSlice AttackerArmy;
        public int AttackerInitialTroops;
        public int DefenderInitialTroops;
        public GeneralRuntimeState AttackerGeneral;
        public GeneralRuntimeState DefenderGeneral;
        public int CurrentRound;
        public int MaxRounds;
        public int PointsToWin;
        public int AttackerPoints;
        public int DefenderPoints;
        public bool IsFinished;
        public bool AttackerWon;
        public bool EndedByAnnihilation;
        public readonly List<TacticalStance> AttackerHistory = new();
        public readonly List<TacticalStance> DefenderHistory = new();
        public readonly List<TacticalRoundResult> RoundLogs = new();
        public BattleOutcomeReport FinalReport;
    }

    public static class CombatResolver
    {
        private static readonly System.Random Rng = new();

        public static TacticalClashConfig GetConfig()
        {
            var cfg = GameDataLoader.Instance?.CombatConfigDb?.tactical_clash;
            if (cfg != null) return cfg;

            return new TacticalClashConfig
            {
                max_rounds = 5,
                points_to_win = 3,
                allow_early_annihilation_win = true,
                gamble_upset = new GambleUpsetConfig
                {
                    brute_force_troop_ratio = 2.0f,
                    brute_force_tank_tech_id = "armored_tank",
                    brute_force_base_chance = 0.45f,
                    brute_force_pyrrhic_casualty_multiplier = 1.65f,
                    general_aura_upset_chance = 0.35f
                },
                casualties = new CasualtiesConfig
                {
                    winner_base_loss_rate = 0.08f,
                    loser_base_loss_rate = 0.20f,
                    draw_base_loss_rate = 0.14f,
                    minimum_casualties_per_round = 5
                },
                strategic_ai = new StrategicAiConfig
                {
                    base_weight = 1.0f,
                    pattern_counter_weight = 1.4f,
                    ratio_advantage_offensive_weight = 1.5f,
                    ratio_disadvantage_defensive_weight = 1.6f,
                    general_specialty_weight = 1.35f
                }
            };
        }

        public static TacticalClashSession BeginSession(ProvinceRuntimeState from, ProvinceRuntimeState target, int attackingTroops)
        {
            var cfg = GetConfig();
            TroopSlice slice = from.ExtractTroopSlice(attackingTroops);
            GeneralRuntimeState atkGen = GeneralManager.Instance?.GetGeneralInProvince(from.Data.id);
            GeneralRuntimeState defGen = GeneralManager.Instance?.GetGeneralInProvince(target.Data.id);

            return new TacticalClashSession
            {
                FromProvince = from,
                TargetProvince = target,
                AttackerCountryId = from.OwnerCountryId,
                DefenderCountryId = target.OwnerCountryId,
                AttackerArmy = slice,
                AttackerInitialTroops = slice.Total,
                DefenderInitialTroops = target.Troops,
                AttackerGeneral = atkGen,
                DefenderGeneral = defGen,
                CurrentRound = 0,
                MaxRounds = Mathf.Max(1, cfg.max_rounds),
                PointsToWin = Mathf.Max(1, cfg.points_to_win)
            };
        }

        public static BattleOutcomeReport AutoResolveBattle(ProvinceRuntimeState from, ProvinceRuntimeState target, int attackingTroops)
        {
            var session = BeginSession(from, target, attackingTroops);
            AutoFinishSession(session);
            return session.FinalReport;
        }

        public static void AutoFinishSession(TacticalClashSession session)
        {
            if (session == null || session.IsFinished) return;
            while (!session.IsFinished)
            {
                TacticalStance atkStance = PickStrategicAiStance(session, isAttacker: true);
                TacticalStance defStance = PickStrategicAiStance(session, isAttacker: false);
                ResolveNextRound(session, atkStance, defStance);
            }
        }

        public static TacticalStance PickStrategicAiStance(TacticalClashSession session, bool isAttacker)
        {
            var cfg = GetConfig().strategic_ai;
            int myTroops = isAttacker ? session.AttackerArmy.Total : session.TargetProvince.Troops;
            int foeTroops = isAttacker ? session.TargetProvince.Troops : session.AttackerArmy.Total;
            var myGen = isAttacker ? session.AttackerGeneral : session.DefenderGeneral;
            var foeHistory = isAttacker ? session.DefenderHistory : session.AttackerHistory;

            float wOff = cfg.base_weight;
            float wDef = cfg.base_weight;
            float wSpy = cfg.base_weight;

            float ratio = (float)myTroops / Mathf.Max(1, foeTroops);
            if (ratio >= 1.35f) wOff *= cfg.ratio_advantage_offensive_weight;
            else if (ratio <= 0.75f) wDef *= cfg.ratio_disadvantage_defensive_weight;

            if (myGen != null)
            {
                if (myGen.Specialty == "Offensive") wOff *= cfg.general_specialty_weight;
                else if (myGen.Specialty == "Defensive") wDef *= cfg.general_specialty_weight;
                else if (myGen.Specialty == "Spy") wSpy *= cfg.general_specialty_weight;
            }

            if (foeHistory.Count > 0)
            {
                TacticalStance lastFoe = foeHistory[foeHistory.Count - 1];
                if (lastFoe == TacticalStance.Offensive) wDef *= cfg.pattern_counter_weight;
                else if (lastFoe == TacticalStance.Defensive) wSpy *= cfg.pattern_counter_weight;
                else wOff *= cfg.pattern_counter_weight;
            }

            float total = wOff + wDef + wSpy;
            double roll = Rng.NextDouble() * total;
            if (roll < wOff) return TacticalStance.Offensive;
            if (roll < wOff + wDef) return TacticalStance.Defensive;
            return TacticalStance.Spy;
        }

        public static TacticalRoundResult ResolveNextRound(TacticalClashSession session, TacticalStance atkStance, TacticalStance defStance)
        {
            if (session == null || session.IsFinished) return null;

            var cfg = GetConfig();
            session.CurrentRound++;
            session.AttackerHistory.Add(atkStance);
            session.DefenderHistory.Add(defStance);

            RoundOutcome baseOutcome = EvaluateRps(atkStance, defStance);
            RoundOutcome finalOutcome = baseOutcome;
            string upsetTag = string.Empty;
            bool bruteForcePyrrhic = false;

            int atkTroops = Mathf.Max(1, session.AttackerArmy.Total);
            int defTroops = Mathf.Max(1, session.TargetProvince.Troops);

            if (baseOutcome != RoundOutcome.Draw)
            {
                bool rpsWinnerIsAtk = baseOutcome == RoundOutcome.AttackerWin;
                int rpsLoserTroops = rpsWinnerIsAtk ? defTroops : atkTroops;
                int rpsWinnerTroops = rpsWinnerIsAtk ? atkTroops : defTroops;
                string loserCid = rpsWinnerIsAtk ? session.DefenderCountryId : session.AttackerCountryId;
                GeneralRuntimeState loserGen = rpsWinnerIsAtk ? session.DefenderGeneral : session.AttackerGeneral;
                GeneralRuntimeState winnerGen = rpsWinnerIsAtk ? session.AttackerGeneral : session.DefenderGeneral;
                TacticalStance loserStance = rpsWinnerIsAtk ? defStance : atkStance;
                int loserTanks = rpsWinnerIsAtk ? session.TargetProvince.TankCount : session.AttackerArmy.Tank;

                float ratio = (float)rpsLoserTroops / Mathf.Max(1, rpsWinnerTroops);
                if (ratio >= cfg.gamble_upset.brute_force_troop_ratio)
                {
                    float chance = cfg.gamble_upset.brute_force_base_chance;
                    var world = WorldStateManager.Instance;
                    bool hasTankTech = world != null &&
                                       world.Countries.TryGetValue(loserCid, out var cState) &&
                                       cState.UnlockedTechs.Contains(cfg.gamble_upset.brute_force_tank_tech_id);
                    if (hasTankTech || loserTanks > 0)
                        chance += 0.25f;

                    if (Rng.NextDouble() < Mathf.Clamp(chance, 0f, 0.85f))
                    {
                        finalOutcome = rpsWinnerIsAtk ? RoundOutcome.DefenderWin : RoundOutcome.AttackerWin;
                        upsetTag = "BRUTE FORCE OVERRUN!";
                        bruteForcePyrrhic = true;
                    }
                }

                if (string.IsNullOrEmpty(upsetTag) && loserGen != null)
                {
                    bool specialtyMatch = loserGen.Specialty == loserStance.ToString();
                    int loserScore = GetGeneralStanceBonus(loserGen, loserStance);
                    int winnerScore = winnerGen != null ? GetGeneralStanceBonus(winnerGen, rpsWinnerIsAtk ? atkStance : defStance) : 0;

                    if (specialtyMatch || loserScore >= winnerScore + 10)
                    {
                        if (Rng.NextDouble() < cfg.gamble_upset.general_aura_upset_chance)
                        {
                            finalOutcome = rpsWinnerIsAtk ? RoundOutcome.DefenderWin : RoundOutcome.AttackerWin;
                            upsetTag = $"GENERAL'S AURA ({loserGen.Name})!";
                        }
                    }
                }
            }

            if (finalOutcome == RoundOutcome.AttackerWin) session.AttackerPoints++;
            else if (finalOutcome == RoundOutcome.DefenderWin) session.DefenderPoints++;

            float atkLossRate = cfg.casualties.draw_base_loss_rate;
            float defLossRate = cfg.casualties.draw_base_loss_rate;
            if (finalOutcome == RoundOutcome.AttackerWin)
            {
                atkLossRate = cfg.casualties.winner_base_loss_rate * (bruteForcePyrrhic ? cfg.gamble_upset.brute_force_pyrrhic_casualty_multiplier : 1f);
                defLossRate = cfg.casualties.loser_base_loss_rate;
            }
            else if (finalOutcome == RoundOutcome.DefenderWin)
            {
                defLossRate = cfg.casualties.winner_base_loss_rate * (bruteForcePyrrhic ? cfg.gamble_upset.brute_force_pyrrhic_casualty_multiplier : 1f);
                atkLossRate = cfg.casualties.loser_base_loss_rate;
            }

            float atkPowerMul = ComputeTechAndTerrainMultiplier(session, isAttacker: true, atkStance);
            float defPowerMul = ComputeTechAndTerrainMultiplier(session, isAttacker: false, defStance);

            var worldState = WorldStateManager.Instance;
            if (worldState != null)
            {
                atkPowerMul *= 1f + NationalBuffDatabase.EvaluateCountryBuffs(session.AttackerCountryId, worldState).CombatPowerBonusPct;
                defPowerMul *= 1f + NationalBuffDatabase.EvaluateCountryBuffs(session.DefenderCountryId, worldState).CombatPowerBonusPct;
            }

            float trenchDefReduction = session.TargetProvince.TrenchLevel switch
            {
                1 => 0.88f,
                2 => 0.75f,
                >= 3 => 0.62f,
                _ => 1.0f
            };

            float batteryAtkPenalty = session.TargetProvince.HasArtilleryBattery ? 1.18f : 1.0f;
            bool isSeaInvasion = !session.FromProvince.Data.adjacent_provinces.Contains(session.TargetProvince.Data.id);
            float coastalPenalty = (isSeaInvasion && session.TargetProvince.HasCoastalFortress) ? 1.25f : 1.0f;

            int atkCas = Mathf.Max(cfg.casualties.minimum_casualties_per_round,
                Mathf.RoundToInt(atkTroops * atkLossRate * batteryAtkPenalty * coastalPenalty * Mathf.Clamp(defPowerMul / Mathf.Max(0.4f, atkPowerMul), 0.55f, 1.85f)));
            int defCas = Mathf.Max(cfg.casualties.minimum_casualties_per_round,
                Mathf.RoundToInt(defTroops * defLossRate * trenchDefReduction * Mathf.Clamp(atkPowerMul / Mathf.Max(0.4f, defPowerMul), 0.55f, 1.85f)));

            atkCas = Mathf.Min(atkCas, session.AttackerArmy.Total);
            defCas = Mathf.Min(defCas, session.TargetProvince.Troops);

            DeductFromSlice(ref session.AttackerArmy, atkCas);
            session.TargetProvince.RemoveTroopsProportionally(defCas);

            string outcomeWord = finalOutcome switch
            {
                RoundOutcome.AttackerWin => "Attacker Won Round",
                RoundOutcome.DefenderWin => "Defender Held Round",
                _ => "Stalemate"
            };
            string upsetNote = string.IsNullOrEmpty(upsetTag) ? string.Empty : $" [{upsetTag}]";
            string narrative = $"R{session.CurrentRound}: {atkStance} vs {defStance} -> {outcomeWord}{upsetNote} (-{atkCas} Atk / -{defCas} Def)";

            var result = new TacticalRoundResult
            {
                RoundNumber = session.CurrentRound,
                AttackerStance = atkStance,
                DefenderStance = defStance,
                Outcome = finalOutcome,
                UpsetTag = upsetTag,
                AttackerCasualties = atkCas,
                DefenderCasualties = defCas,
                Narrative = narrative
            };
            session.RoundLogs.Add(result);

            bool annihilated = cfg.allow_early_annihilation_win &&
                               (session.AttackerArmy.Total <= 0 || session.TargetProvince.Troops <= 0);
            bool scoreReached = session.AttackerPoints >= session.PointsToWin || session.DefenderPoints >= session.PointsToWin;
            bool roundsOver = session.CurrentRound >= session.MaxRounds;

            if (annihilated || scoreReached || roundsOver)
            {
                FinalizeSession(session, annihilated);
            }

            return result;
        }

        private static void FinalizeSession(TacticalClashSession session, bool annihilated)
        {
            session.IsFinished = true;
            session.EndedByAnnihilation = annihilated;

            if (session.TargetProvince.Troops <= 0 && session.AttackerArmy.Total > 0)
                session.AttackerWon = true;
            else if (session.AttackerArmy.Total <= 0)
                session.AttackerWon = false;
            else if (session.AttackerPoints != session.DefenderPoints)
                session.AttackerWon = session.AttackerPoints > session.DefenderPoints;
            else
                session.AttackerWon = session.AttackerArmy.Total > session.TargetProvince.Troops;

            int atkTotalLoss = Mathf.Max(0, session.AttackerInitialTroops - session.AttackerArmy.Total);
            int defTotalLoss = Mathf.Max(0, session.DefenderInitialTroops - session.TargetProvince.Troops);

            var world = WorldStateManager.Instance;
            if (world != null)
            {
                if (session.AttackerWon)
                {
                    int garrison = Mathf.Max(50, session.AttackerArmy.Total);
                    world.TransferProvinceOwnership(session.TargetProvince, session.AttackerCountryId, garrison, isConquest: true);
                    session.TargetProvince.InfantryCount = session.AttackerArmy.Infantry;
                    session.TargetProvince.CavalryCount = session.AttackerArmy.Cavalry;
                    session.TargetProvince.ArtilleryCount = session.AttackerArmy.Artillery;
                    session.TargetProvince.TankCount = session.AttackerArmy.Tank;
                    if (session.TargetProvince.InfantryCount + session.TargetProvince.CavalryCount +
                        session.TargetProvince.ArtilleryCount + session.TargetProvince.TankCount < garrison)
                    {
                        session.TargetProvince.InfantryCount += garrison - session.AttackerArmy.Total;
                    }
                    session.TargetProvince.RecalculateTotalTroops();

                    if (session.AttackerGeneral != null)
                        GeneralManager.Instance?.AssignGeneralToProvince(session.AttackerGeneral.Id, session.TargetProvince.Data.id);
                }
                else
                {

                    if (session.AttackerArmy.Total > 0)
                        session.FromProvince.AddTroopSlice(session.AttackerArmy);
                    world.NotifyWorldChanged();
                }
            }

            GeneralRuntimeState promoAtk = GeneralManager.Instance?.RecordBattleAndCheckPromotion(
                session.AttackerCountryId, session.AttackerGeneral?.Id, session.AttackerWon,
                session.AttackerWon ? session.TargetProvince.Data.id : session.FromProvince.Data.id);

            GeneralRuntimeState promoDef = GeneralManager.Instance?.RecordBattleAndCheckPromotion(
                session.DefenderCountryId, session.DefenderGeneral?.Id, !session.AttackerWon,
                session.TargetProvince.Data.id);

            session.FinalReport = new BattleOutcomeReport
            {
                AttackerCountryId = session.AttackerCountryId,
                DefenderCountryId = session.DefenderCountryId,
                ProvinceId = session.TargetProvince.Data.id,
                ProvinceName = session.TargetProvince.Data.name,
                AttackerWon = session.AttackerWon,
                EndedByAnnihilation = session.EndedByAnnihilation,
                AttackerPoints = session.AttackerPoints,
                DefenderPoints = session.DefenderPoints,
                AttackerTotalLosses = atkTotalLoss,
                DefenderTotalLosses = defTotalLoss,
                AttackerSurvivors = session.AttackerArmy.Total,
                DefenderSurvivors = session.TargetProvince.Troops,
                PromotedAttackerGeneral = promoAtk,
                PromotedDefenderGeneral = promoDef,
                Rounds = new List<TacticalRoundResult>(session.RoundLogs)
            };
        }

        private static RoundOutcome EvaluateRps(TacticalStance atk, TacticalStance def)
        {
            if (atk == def) return RoundOutcome.Draw;
            if ((atk == TacticalStance.Offensive && def == TacticalStance.Spy) ||
                (atk == TacticalStance.Defensive && def == TacticalStance.Offensive) ||
                (atk == TacticalStance.Spy && def == TacticalStance.Defensive))
                return RoundOutcome.AttackerWin;

            return RoundOutcome.DefenderWin;
        }

        private static int GetGeneralStanceBonus(GeneralRuntimeState gen, TacticalStance stance)
        {
            if (gen == null) return 0;
            return stance switch
            {
                TacticalStance.Offensive => gen.AttackBonus,
                TacticalStance.Defensive => gen.DefenseBonus,
                _ => gen.SpyBonus
            };
        }

        private static float ComputeTechAndTerrainMultiplier(TacticalClashSession session, bool isAttacker, TacticalStance stance)
        {
            float mul = 1.0f;
            var world = WorldStateManager.Instance;
            string cid = isAttacker ? session.AttackerCountryId : session.DefenderCountryId;
            GeneralRuntimeState gen = isAttacker ? session.AttackerGeneral : session.DefenderGeneral;

            if (gen != null)
                mul += GetGeneralStanceBonus(gen, stance) * 0.012f;

            if (world != null && world.Countries.TryGetValue(cid, out var country))
            {
                if (country.UnlockedTechs.Contains("bolt_action_rifles")) mul += 0.08f;
                if (country.UnlockedTechs.Contains("heavy_howitzers")) mul += 0.10f;
                if (country.UnlockedTechs.Contains("trench_warfare") && stance == TacticalStance.Defensive) mul += 0.15f;
                if (country.UnlockedTechs.Contains("poison_gas") && stance == TacticalStance.Offensive) mul += 0.12f;
                if (country.UnlockedTechs.Contains("armored_tank") && isAttacker) mul += 0.15f;
            }

            if (isAttacker && session.AttackerArmy.Artillery > 0) mul += 0.08f;
            if (isAttacker && session.AttackerArmy.Tank > 0) mul += 0.14f;
            if (!isAttacker && session.TargetProvince.ArtilleryCount > 0) mul += 0.08f;

            if (!isAttacker)
            {
                string terr = session.TargetProvince.Data.terrain;
                float terrainBonus = terr switch
                {
                    "Mountains" => 0.28f,
                    "Hills" => 0.16f,
                    "Forest" or "Jungle" => 0.14f,
                    _ => 0f
                };
                if (session.AttackerArmy.Tank > 0) terrainBonus *= 0.7f;
                mul += terrainBonus;
            }

            return mul;
        }

        private static void DeductFromSlice(ref TroopSlice slice, int casualties)
        {
            int total = slice.Total;
            if (casualties <= 0 || total <= 0) return;
            if (casualties >= total)
            {
                slice = default;
                return;
            }

            float keepRatio = (float)(total - casualties) / total;
            slice.Infantry = Mathf.RoundToInt(slice.Infantry * keepRatio);
            slice.Cavalry = Mathf.RoundToInt(slice.Cavalry * keepRatio);
            slice.Artillery = Mathf.RoundToInt(slice.Artillery * keepRatio);
            slice.Tank = Mathf.RoundToInt(slice.Tank * keepRatio);

            int targetTotal = total - casualties;
            int diff = targetTotal - slice.Total;
            slice.Infantry = Mathf.Max(0, slice.Infantry + diff);
        }
    }
}
