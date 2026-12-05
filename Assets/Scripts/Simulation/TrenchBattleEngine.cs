using System;
using System.Collections.Generic;
using UnityEngine;
using WW1GrandStrategy.Core;

namespace WW1GrandStrategy.Simulation
{
    public enum TrenchStance
    {
        Garrison,
        Defend,
        Attack
    }

    public enum TrenchUnitAnimState
    {
        InsideBunker,
        DefendingMG,
        Charging,
        AttackingClose,
        ArtillerySetup,
        ManualControl,
        Surrendered
    }

    public class TrenchUnitInstance
    {
        public int InstanceId;
        public bool IsAttacker;
        public UnitCategory Category;
        public int SoldiersRepresented;
        public float PositionX;
        public float LaneOffsetY;
        public float Hp;
        public float MaxHp;
        public float AttackCooldown;
        public float SpecialCooldown;
        public bool IsInsideTrench;
        public bool IsFiringFlash;
        public float FlashTimer;
        public TrenchUnitAnimState AnimState;
    }

    public class TrenchProjectile
    {
        public bool IsAttacker;
        public bool IsArtilleryShell;
        public bool IsGrenade;
        public float StartX;
        public float StartY;
        public float TargetX;
        public float TargetY;
        public float CurrentX;
        public float CurrentY;
        public float Progress;
        public float Duration;
        public float Damage;
        public float SplashRadius;
        public bool HitProcessed;
    }

    public class TrainOrder
    {
        public UnitCategory Category;
        public int SoldiersNeeded;
        public float Elapsed;
        public float Duration;
    }

    public enum AiDilemmaOutcome
    {
        None,
        Thinking,
        DesperateLastStand,
        OfferedSurrender,
        SurrenderAccepted,
        FightToTheDeath
    }

    public class TrenchBattleSession
    {
        public const int MaxActiveBallsPerSide = 14;
        public const int MaxTrainQueue = 5;

        public ProvinceRuntimeState FromProvince;
        public ProvinceRuntimeState TargetProvince;
        public string AttackerCountryId;
        public string DefenderCountryId;
        public bool PlayerIsAttacker = true;
        public GeneralRuntimeState AttackerGeneral;
        public GeneralRuntimeState DefenderGeneral;

        public int AttackerExpeditionInitial;
        public int AttackerPoolRemaining;
        public int AttackerNationalReserveDrawn;
        public int AttackerDeployedTotal;
        public int AttackerSoldiersLost;

        public int DefenderPoolInitial;
        public int DefenderPoolRemaining;
        public int DefenderReserveDrawn;
        public int DefenderDeployedTotal;
        public int DefenderSoldiersLost;

        public float AttackerHqHp = 1800f;
        public float AttackerHqMaxHp = 1800f;
        public float DefenderHqHp = 2200f;
        public float DefenderHqMaxHp = 2200f;
        public float BunkerGunCooldownAtk;
        public float BunkerGunCooldownDef;

        public readonly float[] TrenchPositions = { 0.24f, 0.50f, 0.76f };
        public readonly int[] TrenchOwners = { 1, 0, -1 };
        public int DefenderTrenchLevel;
        public bool DefenderHasArtilleryBattery;
        public bool DefenderHasObservationBalloon;
        public bool DefenderHasFieldHospital;
        private float _defBatterySalvoTimer = 3.5f;

        public float AttackerMorale = 100f;
        public float DefenderMorale = 100f;
        public TrenchStance AttackerStance = TrenchStance.Defend;
        public TrenchStance DefenderStance = TrenchStance.Defend;

        public readonly List<TrenchUnitInstance> Units = new();
        public readonly List<TrenchProjectile> Projectiles = new();
        public readonly List<TrainOrder> AttackerQueue = new();
        public readonly List<TrainOrder> DefenderQueue = new();

        public int ControlledUnitId = -1;
        public float BattleElapsedSeconds;
        public AiDilemmaOutcome AiDilemma = AiDilemmaOutcome.None;
        public float AiDilemmaTimer;
        public string AiDilemmaMessage = string.Empty;

        public bool IsFinished;
        public bool AttackerWon;
        public bool EndedBySurrender;
        public bool PlayerRetreated;
        public string ResultHeadline = string.Empty;
        public BattleOutcomeReport FinalReport;

        public event Action<string> OnBattleEventLog;
        public event Action<string> OnAudioCueRequested;
        public event Action OnAiSurrenderOffered;

        private int _nextUnitId = 1;
        private float _aiDecisionTimer;
        private readonly System.Random _rng = new();

        public static int GetSoldiersPerBall(UnitCategory cat) => cat switch
        {
            UnitCategory.Infantry => 1000,
            UnitCategory.Cavalry => 500,
            UnitCategory.Artillery => 250,
            UnitCategory.Tank => 100,
            _ => 1000
        };

        public static float GetTrainDuration(UnitCategory cat) => cat switch
        {
            UnitCategory.Infantry => 2.0f,
            UnitCategory.Cavalry => 2.5f,
            UnitCategory.Artillery => 3.5f,
            UnitCategory.Tank => 5.0f,
            _ => 2.0f
        };

        public static TrenchBattleSession Create(ProvinceRuntimeState from, ProvinceRuntimeState target, int committedExpeditionTroops)
        {
            var world = WorldStateManager.Instance;
            int atkSlice = Mathf.Clamp(committedExpeditionTroops, 200, Mathf.Max(200, from.Troops));
            from.RemoveTroopsProportionally(atkSlice);

            string playerId = GameSessionContext.Instance != null ? GameSessionContext.Instance.PlayerCountryId : from.OwnerCountryId;
            var session = new TrenchBattleSession
            {
                FromProvince = from,
                TargetProvince = target,
                AttackerCountryId = from.OwnerCountryId,
                DefenderCountryId = target.OwnerCountryId,
                PlayerIsAttacker = from.OwnerCountryId == playerId,
                AttackerGeneral = GeneralManager.Instance?.GetGeneralInProvince(from.Data.id),
                DefenderGeneral = GeneralManager.Instance?.GetGeneralInProvince(target.Data.id),
                AttackerExpeditionInitial = atkSlice,
                AttackerPoolRemaining = atkSlice,
                DefenderPoolInitial = target.Troops,
                DefenderPoolRemaining = target.Troops,
                DefenderTrenchLevel = Mathf.Clamp(target.TrenchLevel, 0, WorldStateManager.MaxTrenchLevel),
                DefenderHasArtilleryBattery = target.HasArtilleryBattery,
                DefenderHasObservationBalloon = target.HasObservationBalloon,
                DefenderHasFieldHospital = target.HasFieldHospital
            };

            float terrainHqScale = target.Data.terrain switch
            {
                "Mountains" => 1.35f,
                "Hills" => 1.18f,
                "Forest" or "Jungle" => 1.15f,
                _ => 1.0f
            };
            float trenchHqScale = session.DefenderTrenchLevel switch
            {
                1 => 1.20f,
                2 => 1.45f,
                >= 3 => 1.75f,
                _ => 1.0f
            };
            session.DefenderHqMaxHp = Mathf.Round(2000f * terrainHqScale * trenchHqScale);
            session.DefenderHqHp = session.DefenderHqMaxHp;

            if (session.DefenderTrenchLevel >= 3)
            {
                session.TrenchOwners[1] = -1;
            }

            if (target.IsSupplyBlocked || target.IsNavalBlockaded)
                session.DefenderMorale = 76f;
            if (session.DefenderHasFieldHospital)
                session.DefenderMorale = Mathf.Min(100f, session.DefenderMorale + 12f);
            if (session.DefenderGeneral != null)
                session.DefenderMorale = Mathf.Min(100f, session.DefenderMorale + 10f);
            if (session.AttackerGeneral != null)
                session.AttackerMorale = 100f;

            session.SpawnInitialVanguard(isAttacker: true);
            session.SpawnInitialVanguard(isAttacker: false);
            return session;
        }

        private void SpawnInitialVanguard(bool isAttacker)
        {
            int targetCount = 4;
            for (int i = 0; i < targetCount; i++)
            {
                int pool = isAttacker ? AttackerPoolRemaining : DefenderPoolRemaining;
                if (pool < 200) break;

                UnitCategory cat = (i == 3 && pool >= 500) ? UnitCategory.Artillery : UnitCategory.Infantry;
                int batch = Mathf.Min(pool, GetSoldiersPerBall(cat));
                if (isAttacker) AttackerPoolRemaining -= batch;
                else DefenderPoolRemaining -= batch;

                SpawnUnitOnField(isAttacker, cat, batch);
            }
        }

        public bool CanDrawNationalReserves(bool isAttacker, int amount, out string reason)
        {
            var world = WorldStateManager.Instance;
            string cid = isAttacker ? AttackerCountryId : DefenderCountryId;
            if (world == null || !world.Countries.TryGetValue(cid, out var c))
            {
                reason = "Country data unavailable.";
                return false;
            }
            if (c.Manpower < 500)
            {
                reason = "National manpower reserves exhausted.";
                return false;
            }
            reason = string.Empty;
            return true;
        }

        public int DrawNationalReserves(bool isAttacker, int requestedAmount)
        {
            var world = WorldStateManager.Instance;
            string cid = isAttacker ? AttackerCountryId : DefenderCountryId;
            if (world == null || !world.Countries.TryGetValue(cid, out var c) || c.Manpower <= 0)
                return 0;

            int take = Mathf.Min(requestedAmount, c.Manpower);
            c.Manpower -= take;
            if (isAttacker)
            {
                AttackerPoolRemaining += take;
                AttackerNationalReserveDrawn += take;
                OnBattleEventLog?.Invoke($"Mobilized +{take:N0} national reserves to front.");
            }
            else
            {
                DefenderPoolRemaining += take;
                DefenderReserveDrawn += take;
            }
            return take;
        }

        public int GetActiveUnitCount(bool isAttacker)
        {
            int c = 0;
            foreach (var u in Units)
                if (u.IsAttacker == isAttacker && u.Hp > 0f) c++;
            return c;
        }

        public bool QueueTrainReinforcement(bool isAttacker, UnitCategory cat, out string reason)
        {
            if (IsFinished)
            {
                reason = "Battle already ended.";
                return false;
            }

            var queue = isAttacker ? AttackerQueue : DefenderQueue;
            if (queue.Count >= MaxTrainQueue)
            {
                reason = "Training queue is full.";
                return false;
            }

            string cid = isAttacker ? AttackerCountryId : DefenderCountryId;
            var world = WorldStateManager.Instance;
            if (cat == UnitCategory.Tank && world != null && world.Countries.TryGetValue(cid, out var cs) &&
                !cs.UnlockedTechs.Contains("armored_tank") &&
                (isAttacker ? FromProvince.TankCount <= 0 : TargetProvince.TankCount <= 0))
            {
                reason = "Requires Armored Tank tech.";
                return false;
            }

            int pool = isAttacker ? AttackerPoolRemaining : DefenderPoolRemaining;
            if (pool <= 0)
            {

                int autoDrawn = DrawNationalReserves(isAttacker, GetSoldiersPerBall(cat));
                pool = isAttacker ? AttackerPoolRemaining : DefenderPoolRemaining;
                if (autoDrawn <= 0 && pool <= 0)
                {
                    reason = "No soldiers remaining in army or national reserves.";
                    return false;
                }
            }

            int need = Mathf.Min(pool, GetSoldiersPerBall(cat));
            if (isAttacker) AttackerPoolRemaining -= need;
            else DefenderPoolRemaining -= need;

            queue.Add(new TrainOrder
            {
                Category = cat,
                SoldiersNeeded = need,
                Elapsed = 0f,
                Duration = GetTrainDuration(cat)
            });

            reason = string.Empty;
            return true;
        }

        public void SetStance(bool isAttacker, TrenchStance newStance)
        {
            TrenchStance prev = isAttacker ? AttackerStance : DefenderStance;
            if (prev == newStance) return;

            if (isAttacker) AttackerStance = newStance;
            else DefenderStance = newStance;

            bool isPlayer = isAttacker == PlayerIsAttacker;
            if (newStance == TrenchStance.Attack)
            {
                OnAudioCueRequested?.Invoke("sfx_whistle");
                OnBattleEventLog?.Invoke(isPlayer ? "WHISTLE! Troops charging Over the Top!" : "Enemy launched counter-charge!");
            }
            else if (newStance == TrenchStance.Defend)
            {
                OnBattleEventLog?.Invoke(isPlayer ? "Troops holding trenches with machine guns." : "Enemy holding trench line.");
            }
            else
            {
                OnBattleEventLog?.Invoke(isPlayer ? "Retreating inside main bunker!" : "Enemy garrisoned inside bunker.");
            }
        }

        public void SelectManualUnit(int unitId)
        {
            foreach (var u in Units)
            {
                if (u.InstanceId == unitId && u.IsAttacker == PlayerIsAttacker && u.Hp > 0f)
                {
                    ControlledUnitId = unitId;
                    OnBattleEventLog?.Invoke($"Manual Control: {u.Category} ({u.SoldiersRepresented} soldiers) [A/D Move, Space Fire]");
                    return;
                }
            }
        }

        public void ReleaseManualUnit()
        {
            ControlledUnitId = -1;
        }

        public void Step(float dt, float manualMoveAxis, bool manualFirePressed)
        {
            if (IsFinished) return;
            if (AiDilemma == AiDilemmaOutcome.OfferedSurrender) return;

            dt = Mathf.Clamp(dt, 0f, 0.08f);
            BattleElapsedSeconds += dt;

            ProcessTrainingQueue(true, dt);
            ProcessTrainingQueue(false, dt);

            UpdateDefenderAi(dt);
            UpdateTrenchOwnership();
            UpdateUnits(dt, manualMoveAxis, manualFirePressed);
            UpdateBunkerMachineGuns(dt);
            UpdateProjectiles(dt);
            CleanupDeadUnits();
            UpdateMoraleAndCheckEnd();
        }

        private void ProcessTrainingQueue(bool isAttacker, float dt)
        {
            var queue = isAttacker ? AttackerQueue : DefenderQueue;
            if (queue.Count == 0) return;

            if (GetActiveUnitCount(isAttacker) >= MaxActiveBallsPerSide) return;

            var order = queue[0];
            order.Elapsed += dt;
            if (order.Elapsed >= order.Duration)
            {
                queue.RemoveAt(0);
                SpawnUnitOnField(isAttacker, order.Category, order.SoldiersNeeded);
            }
        }

        private void SpawnUnitOnField(bool isAttacker, UnitCategory cat, int soldiers)
        {
            int stdSize = Mathf.Max(1, GetSoldiersPerBall(cat));
            float ratio = Mathf.Clamp((float)soldiers / stdSize, 0.2f, 1f);
            float baseHp = cat switch
            {
                UnitCategory.Tank => 420f,
                UnitCategory.Cavalry => 145f,
                UnitCategory.Artillery => 95f,
                _ => 125f
            } * ratio;

            var u = new TrenchUnitInstance
            {
                InstanceId = _nextUnitId++,
                IsAttacker = isAttacker,
                Category = cat,
                SoldiersRepresented = soldiers,
                PositionX = isAttacker ? 0.08f : 0.92f,
                LaneOffsetY = (float)(_rng.NextDouble() * 1.4 - 0.7),
                Hp = baseHp,
                MaxHp = baseHp,
                AttackCooldown = (float)_rng.NextDouble() * 0.4f
            };
            Units.Add(u);

            if (isAttacker) AttackerDeployedTotal += soldiers;
            else DefenderDeployedTotal += soldiers;
        }

        private void UpdateDefenderAi(float dt)
        {
            _aiDecisionTimer -= dt;
            bool aiIsAttacker = !PlayerIsAttacker;

            if (!aiIsAttacker)
            {
                if (AiDilemma == AiDilemmaOutcome.None)
                {
                    int defActiveSoldiers = SumActiveSoldiers(false);
                    int defTotalLost = DefenderSoldiersLost;
                    int defTotalBaseline = Mathf.Max(1000, DefenderPoolInitial + DefenderReserveDrawn);
                    float lossRatio = (float)defTotalLost / defTotalBaseline;

                    bool heavyAttrition = lossRatio >= 0.48f || (DefenderPoolRemaining == 0 && defActiveSoldiers <= 2500);
                    if (heavyAttrition && DefenderMorale <= 35f && BattleElapsedSeconds >= 8f)
                    {
                        TriggerAiCommandDilemma(lossRatio);
                        return;
                    }
                }
                else if (AiDilemma == AiDilemmaOutcome.Thinking)
                {
                    AiDilemmaTimer -= dt;
                    if (AiDilemmaTimer <= 0f)
                        ResolveAiDilemmaChoice();
                    return;
                }
            }

            if (_aiDecisionTimer > 0f) return;
            _aiDecisionTimer = 1.6f;

            var aiQueue = aiIsAttacker ? AttackerQueue : DefenderQueue;
            int aiPool = aiIsAttacker ? AttackerPoolRemaining : DefenderPoolRemaining;
            int aiReserveDrawn = aiIsAttacker ? AttackerNationalReserveDrawn : DefenderReserveDrawn;
            float aiMorale = aiIsAttacker ? AttackerMorale : DefenderMorale;
            string aiCid = aiIsAttacker ? AttackerCountryId : DefenderCountryId;

            int maxAiReserveDraw = WorldStateManager.Instance != null &&
                                   WorldStateManager.Instance.Countries.TryGetValue(aiCid, out var aiCountry)
                ? Mathf.RoundToInt(aiCountry.Manpower * 0.25f) : 0;

            if (aiQueue.Count < 2 && GetActiveUnitCount(aiIsAttacker) < MaxActiveBallsPerSide)
            {
                if (aiPool <= 0 && aiReserveDrawn < maxAiReserveDraw && aiMorale > 30f)
                {
                    DrawNationalReserves(aiIsAttacker, 2000);
                    aiPool = aiIsAttacker ? AttackerPoolRemaining : DefenderPoolRemaining;
                }

                if (aiPool > 0)
                {
                    UnitCategory pick = PickAiUnitToTrain();
                    QueueTrainReinforcement(aiIsAttacker, pick, out _);
                }
            }

            int aiOnField = GetActiveUnitCount(aiIsAttacker);
            int foeOnField = GetActiveUnitCount(!aiIsAttacker);
            if (aiIsAttacker)
            {

                if (aiOnField <= 2 && aiPool > 0 && foeOnField >= 5)
                    SetStance(true, TrenchStance.Defend);
                else
                    SetStance(true, TrenchStance.Attack);
            }
            else if (AiDilemma == AiDilemmaOutcome.DesperateLastStand)
            {
                SetStance(false, TrenchStance.Attack);
            }
            else if (aiOnField <= 2 && aiPool > 0 && foeOnField >= 5)
            {
                SetStance(false, TrenchStance.Garrison);
            }
            else if (aiOnField >= foeOnField + 3 && aiMorale >= 55f)
            {
                SetStance(false, TrenchStance.Attack);
            }
            else
            {
                SetStance(false, TrenchStance.Defend);
            }
        }

        private UnitCategory PickAiUnitToTrain()
        {
            int foeTanks = 0;
            int foeInf = 0;
            foreach (var u in Units)
            {
                if (u.IsAttacker != PlayerIsAttacker || u.Hp <= 0f) continue;
                if (u.Category == UnitCategory.Tank) foeTanks++;
                else foeInf++;
            }

            int aiPool = PlayerIsAttacker ? DefenderPoolRemaining : AttackerPoolRemaining;
            var foeStance = PlayerIsAttacker ? AttackerStance : DefenderStance;
            double r = _rng.NextDouble();
            if ((foeStance == TrenchStance.Defend || foeInf >= 5) && r < 0.30 && aiPool >= 250)
                return UnitCategory.Artillery;
            if (foeTanks > 0 && r < 0.35 && aiPool >= 250)
                return UnitCategory.Artillery;
            if (r < 0.18 && aiPool >= 500)
                return UnitCategory.Cavalry;
            return UnitCategory.Infantry;
        }

        private void TriggerAiCommandDilemma(float lossRatio)
        {
            AiDilemma = AiDilemmaOutcome.Thinking;
            AiDilemmaTimer = 2.0f;
            AiDilemmaMessage = $"ENEMY COMMAND DILEMMA ({lossRatio * 100f:0}% casualties!)";
            OnBattleEventLog?.Invoke(AiDilemmaMessage);
        }

        private void ResolveAiDilemmaChoice()
        {
            string personality = WorldStateManager.Instance != null &&
                                 WorldStateManager.Instance.Countries.TryGetValue(DefenderCountryId, out var c)
                ? c.Data.ai_personality : "Neutral";

            float surrenderChance = 0.62f;
            if (personality.Contains("Aggressive") || personality.Contains("Imperial")) surrenderChance -= 0.18f;
            if (DefenderGeneral != null) surrenderChance -= 0.15f;
            if (TargetProvince.IsSupplyBlocked || TargetProvince.IsNavalBlockaded) surrenderChance += 0.22f;
            if (DefenderHqHp < DefenderHqMaxHp * 0.5f) surrenderChance += 0.18f;

            if (_rng.NextDouble() < Mathf.Clamp(surrenderChance, 0.25f, 0.90f))
            {
                AiDilemma = AiDilemmaOutcome.OfferedSurrender;
                AiDilemmaMessage = "WHITE FLAG RAISED! Enemy Garrison offers to SURRENDER.";
                OnAudioCueRequested?.Invoke("sfx_stamp");
                OnBattleEventLog?.Invoke(AiDilemmaMessage);
                OnAiSurrenderOffered?.Invoke();
            }
            else
            {
                AiDilemma = AiDilemmaOutcome.DesperateLastStand;
                AiDilemmaMessage = "Enemy Commander refuses to yield: DESPERATE LAST STAND!";
                DefenderMorale = Mathf.Max(DefenderMorale, 38f);
                OnAudioCueRequested?.Invoke("sfx_whistle");
                OnBattleEventLog?.Invoke(AiDilemmaMessage);
            }
        }

        public void RespondToAiSurrender(bool accept)
        {
            if (AiDilemma != AiDilemmaOutcome.OfferedSurrender || IsFinished) return;

            if (accept)
            {
                AiDilemma = AiDilemmaOutcome.SurrenderAccepted;
                foreach (var u in Units)
                    if (!u.IsAttacker) u.AnimState = TrenchUnitAnimState.Surrendered;

                EndedBySurrender = true;
                ResultHeadline = "ENEMY SURRENDERED! Garrison laid down arms.";
                FinalizeBattle(attackerWon: true);
            }
            else
            {
                AiDilemma = AiDilemmaOutcome.FightToTheDeath;
                AiDilemmaMessage = "NO QUARTER! Enemy forced to fight to the death.";
                DefenderMorale = 25f;
                SetStance(false, TrenchStance.Defend);
                OnBattleEventLog?.Invoke(AiDilemmaMessage);
            }
        }

        public void TriggerPlayerRetreat()
        {
            if (IsFinished) return;
            PlayerRetreated = true;
            ResultHeadline = PlayerIsAttacker
                ? "RETREAT ORDERED! Expeditionary force pulled back."
                : $"RETREAT ORDERED! Garrison withdrew from {TargetProvince.Data.name}.";

            FinalizeBattle(attackerWon: !PlayerIsAttacker);
        }

        private void UpdateTrenchOwnership()
        {
            for (int t = 0; t < TrenchPositions.Length; t++)
            {
                float tx = TrenchPositions[t];
                int atkNear = 0, defNear = 0;
                foreach (var u in Units)
                {
                    if (u.Hp <= 0f) continue;
                    if (Mathf.Abs(u.PositionX - tx) <= 0.055f)
                    {
                        if (u.IsAttacker) atkNear++;
                        else defNear++;
                    }
                }
                if (atkNear > defNear && atkNear > 0) TrenchOwners[t] = 1;
                else if (defNear > atkNear && defNear > 0) TrenchOwners[t] = -1;
            }
        }

        private float GetHoldTrenchX(bool isAttacker)
        {
            if (isAttacker)
            {
                float best = 0.24f;
                for (int i = TrenchPositions.Length - 1; i >= 0; i--)
                {
                    if (TrenchOwners[i] == 1)
                    {
                        best = TrenchPositions[i];
                        break;
                    }
                }
                return best;
            }
            else
            {
                float best = 0.76f;
                for (int i = 0; i < TrenchPositions.Length; i++)
                {
                    if (TrenchOwners[i] == -1)
                    {
                        best = TrenchPositions[i];
                        break;
                    }
                }
                return best;
            }
        }

        private void UpdateUnits(float dt, float manualMoveAxis, bool manualFirePressed)
        {
            float holdAtkX = GetHoldTrenchX(true);
            float holdDefX = GetHoldTrenchX(false);

            foreach (var u in Units)
            {
                if (u.Hp <= 0f) continue;
                u.AttackCooldown = Mathf.Max(0f, u.AttackCooldown - dt);
                u.SpecialCooldown = Mathf.Max(0f, u.SpecialCooldown - dt);
                if (u.FlashTimer > 0f)
                {
                    u.FlashTimer -= dt;
                    if (u.FlashTimer <= 0f) u.IsFiringFlash = false;
                }

                bool isManual = u.IsAttacker == PlayerIsAttacker && u.InstanceId == ControlledUnitId;
                float speed = GetMoveSpeed(u.Category) * (isManual ? 1.40f : 1.0f);

                if (u.IsAttacker && DefenderTrenchLevel >= 2 &&
                    u.PositionX > 0.28f &&
                    (u.Category == UnitCategory.Infantry || u.Category == UnitCategory.Cavalry))
                {
                    speed *= DefenderTrenchLevel >= 3 ? 0.65f : 0.75f;
                }
                TrenchStance stance = u.IsAttacker ? AttackerStance : DefenderStance;
                int dir = u.IsAttacker ? 1 : -1;

                u.IsInsideTrench = IsNearFriendlyTrench(u);

                if (isManual)
                {
                    u.AnimState = TrenchUnitAnimState.ManualControl;
                    u.PositionX = Mathf.Clamp(u.PositionX + manualMoveAxis * speed * dt, 0.07f, 0.93f);
                    if (manualFirePressed && u.AttackCooldown <= 0f)
                    {
                        FireUnitWeapon(u, isManualSpecial: true);
                    }
                    continue;
                }

                if (stance == TrenchStance.Garrison)
                {
                    float bunkerX = u.IsAttacker ? 0.06f : 0.94f;
                    MoveToward(u, bunkerX, speed * 1.25f, dt);
                    u.AnimState = TrenchUnitAnimState.InsideBunker;
                    continue;
                }

                float enemyX = FindNearestTargetX(u, out TrenchUnitInstance enemyUnit);
                float range = GetRange(u.Category, stance == TrenchStance.Defend && u.IsInsideTrench);
                float distToEnemy = Mathf.Abs(enemyX - u.PositionX);

                if (stance == TrenchStance.Defend)
                {
                    float holdX = u.IsAttacker ? holdAtkX : holdDefX;
                    if (u.Category == UnitCategory.Artillery)
                        holdX = u.IsAttacker ? Mathf.Max(0.14f, holdAtkX - 0.12f) : Mathf.Min(0.86f, holdDefX + 0.12f);

                    if (Mathf.Abs(u.PositionX - holdX) > 0.02f)
                    {
                        MoveToward(u, holdX, speed, dt);
                        u.AnimState = u.Category == UnitCategory.Artillery ? TrenchUnitAnimState.ArtillerySetup : TrenchUnitAnimState.Charging;
                    }
                    else
                    {
                        u.AnimState = u.Category == UnitCategory.Artillery ? TrenchUnitAnimState.ArtillerySetup : TrenchUnitAnimState.DefendingMG;
                    }

                    if (distToEnemy <= range && u.AttackCooldown <= 0f && (enemyUnit != null || distToEnemy <= range))
                        FireUnitWeapon(u, isManualSpecial: false);
                }
                else
                {
                    float hqTargetX = u.IsAttacker ? 0.93f : 0.07f;
                    float desiredDist = u.Category == UnitCategory.Artillery ? range * 0.85f : range * 0.72f;
                    float enemyStopDist = Mathf.Abs(enemyX - u.PositionX);

                    if (u.Category == UnitCategory.Artillery)
                    {
                        float artSpot = u.IsAttacker ? Mathf.Min(0.60f, holdAtkX + 0.04f) : Mathf.Max(0.40f, holdDefX - 0.04f);
                        MoveToward(u, artSpot, speed, dt);
                        u.AnimState = TrenchUnitAnimState.ArtillerySetup;
                        if (enemyStopDist <= range && u.AttackCooldown <= 0f)
                            FireUnitWeapon(u, isManualSpecial: false);
                    }
                    else if (enemyStopDist > desiredDist)
                    {
                        MoveToward(u, hqTargetX, speed, dt);
                        u.AnimState = TrenchUnitAnimState.Charging;
                        if (enemyStopDist <= range && u.AttackCooldown <= 0f)
                            FireUnitWeapon(u, isManualSpecial: false);
                    }
                    else
                    {
                        u.AnimState = TrenchUnitAnimState.AttackingClose;
                        if (u.AttackCooldown <= 0f)
                            FireUnitWeapon(u, isManualSpecial: false);
                    }
                }
            }
        }

        private void UpdateBunkerMachineGuns(float dt)
        {
            BunkerGunCooldownAtk = Mathf.Max(0f, BunkerGunCooldownAtk - dt);
            BunkerGunCooldownDef = Mathf.Max(0f, BunkerGunCooldownDef - dt);

            if (AttackerStance == TrenchStance.Garrison && BunkerGunCooldownAtk <= 0f)
            {
                if (TryFireBunkerMg(true))
                    BunkerGunCooldownAtk = 0.42f;
            }

            if (DefenderStance == TrenchStance.Garrison && BunkerGunCooldownDef <= 0f)
            {
                if (TryFireBunkerMg(false))
                {
                    BunkerGunCooldownDef = DefenderTrenchLevel switch
                    {
                        1 => 0.36f,
                        2 => 0.32f,
                        >= 3 => 0.28f,
                        _ => 0.42f
                    };
                }
            }

            if (DefenderHasArtilleryBattery)
            {
                _defBatterySalvoTimer -= dt;
                if (_defBatterySalvoTimer <= 0f)
                {
                    TrenchUnitInstance targetAtk = null;
                    float bestX = -1f;
                    foreach (var u in Units)
                    {
                        if (!u.IsAttacker || u.Hp <= 0f || u.AnimState == TrenchUnitAnimState.InsideBunker) continue;
                        if (u.PositionX > bestX) { bestX = u.PositionX; targetAtk = u; }
                    }
                    if (targetAtk != null)
                    {
                        _defBatterySalvoTimer = 4.6f;
                        Projectiles.Add(new TrenchProjectile
                        {
                            IsAttacker = false,
                            IsArtilleryShell = true,
                            StartX = 0.94f,
                            StartY = 0.15f,
                            TargetX = targetAtk.PositionX,
                            TargetY = targetAtk.LaneOffsetY,
                            CurrentX = 0.94f,
                            CurrentY = 0.15f,
                            Duration = 0.85f,
                            Damage = 48f,
                            SplashRadius = 0.085f
                        });
                        OnAudioCueRequested?.Invoke("sfx_artillery");
                    }
                }
            }
        }

        private bool TryFireBunkerMg(bool isAttackerBunker)
        {
            float originX = isAttackerBunker ? 0.06f : 0.94f;
            TrenchUnitInstance nearest = null;
            float bestDist = 0.48f;
            foreach (var u in Units)
            {
                if (u.IsAttacker == isAttackerBunker || u.Hp <= 0f) continue;
                if (u.AnimState == TrenchUnitAnimState.InsideBunker) continue;
                float d = Mathf.Abs(u.PositionX - originX);
                if (d < bestDist)
                {
                    bestDist = d;
                    nearest = u;
                }
            }
            if (nearest == null) return false;

            Projectiles.Add(new TrenchProjectile
            {
                IsAttacker = isAttackerBunker,
                StartX = originX,
                StartY = 0.1f,
                TargetX = nearest.PositionX,
                TargetY = nearest.LaneOffsetY,
                CurrentX = originX,
                CurrentY = 0.1f,
                Duration = 0.22f,
                Damage = 18f
            });
            OnAudioCueRequested?.Invoke("sfx_machinegun");
            return true;
        }

        private void FireUnitWeapon(TrenchUnitInstance u, bool isManualSpecial)
        {
            float targetX = FindNearestTargetX(u, out TrenchUnitInstance enemyUnit);
            float targetY = enemyUnit != null ? enemyUnit.LaneOffsetY : 0f;

            bool isArt = u.Category == UnitCategory.Artillery;
            bool isGrenade = isManualSpecial && !isArt && u.SpecialCooldown <= 0f && u.Category == UnitCategory.Infantry;

            float dmg = u.Category switch
            {
                UnitCategory.Infantry => (u.AnimState == TrenchUnitAnimState.DefendingMG ? 24f : 16f),
                UnitCategory.Cavalry => 28f,
                UnitCategory.Artillery => 52f,
                UnitCategory.Tank => 44f,
                _ => 16f
            };
            if (isManualSpecial)
            {
                dmg *= 1.45f;
                if (isGrenade) u.SpecialCooldown = 3.0f;
            }

            float cd = u.Category switch
            {
                UnitCategory.Infantry => (u.AnimState == TrenchUnitAnimState.DefendingMG ? 0.45f : 0.72f),
                UnitCategory.Cavalry => 0.65f,
                UnitCategory.Artillery => 2.1f,
                UnitCategory.Tank => 1.35f,
                _ => 0.75f
            };
            if (u.IsAttacker == PlayerIsAttacker && u.InstanceId == ControlledUnitId) cd *= 0.72f;

            u.AttackCooldown = cd;
            u.IsFiringFlash = true;
            u.FlashTimer = 0.12f;

            Projectiles.Add(new TrenchProjectile
            {
                IsAttacker = u.IsAttacker,
                IsArtilleryShell = isArt,
                IsGrenade = isGrenade,
                StartX = u.PositionX,
                StartY = u.LaneOffsetY,
                TargetX = Mathf.Clamp(targetX, 0.04f, 0.96f),
                TargetY = targetY,
                CurrentX = u.PositionX,
                CurrentY = u.LaneOffsetY,
                Duration = isArt ? 0.75f : (isGrenade ? 0.50f : 0.22f),
                Damage = dmg,
                SplashRadius = isArt ? 0.085f : (isGrenade ? 0.065f : 0f)
            });

            OnAudioCueRequested?.Invoke(isArt || u.Category == UnitCategory.Tank ? "sfx_artillery" : "sfx_machinegun");
        }

        private void UpdateProjectiles(float dt)
        {
            for (int i = Projectiles.Count - 1; i >= 0; i--)
            {
                var p = Projectiles[i];
                p.Progress += dt / Mathf.Max(0.05f, p.Duration);
                float t = Mathf.Clamp01(p.Progress);
                p.CurrentX = Mathf.Lerp(p.StartX, p.TargetX, t);
                float arc = (p.IsArtilleryShell || p.IsGrenade) ? Mathf.Sin(t * Mathf.PI) * 0.28f : 0f;
                p.CurrentY = Mathf.Lerp(p.StartY, p.TargetY, t) + arc;

                if (t >= 1f && !p.HitProcessed)
                {
                    p.HitProcessed = true;
                    ApplyProjectileImpact(p);
                    Projectiles.RemoveAt(i);
                }
            }
        }

        private void ApplyProjectileImpact(TrenchProjectile p)
        {
            if (p.SplashRadius > 0f)
            {
                foreach (var u in Units)
                {
                    if (u.IsAttacker == p.IsAttacker || u.Hp <= 0f) continue;
                    if (u.AnimState == TrenchUnitAnimState.InsideBunker) continue;
                    if (Mathf.Abs(u.PositionX - p.TargetX) <= p.SplashRadius)
                        DamageUnit(u, p.Damage, ignoreTrenchCover: true);
                }
                CheckHitHq(p.IsAttacker, p.TargetX, p.Damage * 0.8f);
                return;
            }

            TrenchUnitInstance hitUnit = null;
            float bestDist = 0.06f;
            foreach (var u in Units)
            {
                if (u.IsAttacker == p.IsAttacker || u.Hp <= 0f) continue;
                if (u.AnimState == TrenchUnitAnimState.InsideBunker) continue;
                float d = Mathf.Abs(u.PositionX - p.TargetX);
                if (d < bestDist)
                {
                    bestDist = d;
                    hitUnit = u;
                }
            }

            if (hitUnit != null)
            {
                DamageUnit(hitUnit, p.Damage, ignoreTrenchCover: false);
            }
            else
            {
                CheckHitHq(p.IsAttacker, p.TargetX, p.Damage * 0.7f);
            }
        }

        private void DamageUnit(TrenchUnitInstance target, float rawDamage, bool ignoreTrenchCover)
        {
            float mul = 1.0f;
            if (!ignoreTrenchCover && target.IsInsideTrench)
            {
                mul *= 0.36f;
                if (!target.IsAttacker && DefenderTrenchLevel > 0)
                {
                    mul *= DefenderTrenchLevel switch
                    {
                        1 => 0.85f,
                        2 => 0.75f,
                        >= 3 => 0.65f,
                        _ => 1.0f
                    };
                }
            }
            if (!ignoreTrenchCover && target.Category == UnitCategory.Tank)
                mul *= 0.22f;

            float prevHp = target.Hp;
            target.Hp = Mathf.Max(0f, target.Hp - rawDamage * mul);

            if (prevHp > 0f && target.Hp <= 0f)
            {
                if (target.IsAttacker) AttackerSoldiersLost += target.SoldiersRepresented;
                else DefenderSoldiersLost += target.SoldiersRepresented;
                if (target.InstanceId == ControlledUnitId) ControlledUnitId = -1;
            }
        }

        private void CheckHitHq(bool projectileIsAttacker, float hitX, float damage)
        {
            if (projectileIsAttacker && hitX >= 0.88f)
                DefenderHqHp = Mathf.Max(0f, DefenderHqHp - damage);
            else if (!projectileIsAttacker && hitX <= 0.12f)
                AttackerHqHp = Mathf.Max(0f, AttackerHqHp - damage);
        }

        private void CleanupDeadUnits()
        {
            Units.RemoveAll(u => u.Hp <= 0f);
        }

        private void UpdateMoraleAndCheckEnd()
        {
            int atkBase = Mathf.Max(1000, AttackerExpeditionInitial + AttackerNationalReserveDrawn);
            int defBase = Mathf.Max(1000, DefenderPoolInitial + DefenderReserveDrawn);

            float atkLossPct = (float)AttackerSoldiersLost / atkBase;
            float defLossPct = (float)DefenderSoldiersLost / defBase;
            float defHqPct = DefenderHqHp / Mathf.Max(1f, DefenderHqMaxHp);
            float atkHqPct = AttackerHqHp / Mathf.Max(1f, AttackerHqMaxHp);

            AttackerMorale = Mathf.Clamp(100f - atkLossPct * 80f - (1f - atkHqPct) * 35f, 5f, 100f);
            float supplyPenalty = (TargetProvince.IsSupplyBlocked || TargetProvince.IsNavalBlockaded) ? 20f : 0f;
            DefenderMorale = Mathf.Clamp(100f - supplyPenalty - defLossPct * 85f - (1f - defHqPct) * 40f, 0f, 100f);

            if (DefenderHqHp <= 0f)
            {
                ResultHeadline = PlayerIsAttacker
                    ? $"VICTORY! Enemy Bunker in {TargetProvince.Data.name} destroyed!"
                    : $"DEFEAT! Our bunker in {TargetProvince.Data.name} was destroyed!";
                FinalizeBattle(attackerWon: true);
            }
            else if (AttackerHqHp <= 0f)
            {
                ResultHeadline = PlayerIsAttacker
                    ? "DEFEAT! Attacker trench line collapsed."
                    : $"VICTORY! Enemy assault on {TargetProvince.Data.name} crushed!";
                FinalizeBattle(attackerWon: false);
            }
            else if (DefenderPoolRemaining <= 0 && DefenderQueue.Count == 0 && GetActiveUnitCount(false) == 0)
            {
                ResultHeadline = PlayerIsAttacker
                    ? $"VICTORY! All defenders in {TargetProvince.Data.name} neutralized."
                    : $"DEFEAT! Our garrison in {TargetProvince.Data.name} was wiped out.";
                FinalizeBattle(attackerWon: true);
            }
            else if (AttackerPoolRemaining <= 0 && AttackerQueue.Count == 0 && GetActiveUnitCount(true) == 0)
            {
                ResultHeadline = PlayerIsAttacker
                    ? "DEFEAT! Assault force exhausted."
                    : $"VICTORY! Enemy assault force on {TargetProvince.Data.name} exhausted!";
                FinalizeBattle(attackerWon: false);
            }
        }

        private void FinalizeBattle(bool attackerWon)
        {
            if (IsFinished) return;
            IsFinished = true;
            AttackerWon = attackerWon;
            OnAudioCueRequested?.Invoke("sfx_stamp");

            int atkSurvivors = Mathf.Max(0, (AttackerExpeditionInitial + AttackerNationalReserveDrawn) - AttackerSoldiersLost);
            int defSurvivors = EndedBySurrender ? 0 : Mathf.Max(0, (DefenderPoolInitial + DefenderReserveDrawn) - DefenderSoldiersLost);

            var world = WorldStateManager.Instance;
            if (world != null)
            {
                if (attackerWon)
                {
                    int garrison = Mathf.Max(500, atkSurvivors);
                    world.TransferProvinceOwnership(TargetProvince, AttackerCountryId, garrison, isConquest: true);
                    if (AttackerGeneral != null)
                        GeneralManager.Instance?.AssignGeneralToProvince(AttackerGeneral.Id, TargetProvince.Data.id);
                }
                else
                {
                    TargetProvince.InitializeGarrison(Mathf.Max(200, defSurvivors),
                        world.Countries.TryGetValue(DefenderCountryId, out var dc) && dc.UnlockedTechs.Contains("heavy_howitzers"));

                    if (atkSurvivors > 0)
                    {
                        var returnSlice = new TroopSlice { Infantry = atkSurvivors };
                        FromProvince.AddTroopSlice(returnSlice);
                    }
                    world.NotifyWorldChanged();
                }
            }

            GeneralRuntimeState promoAtk = GeneralManager.Instance?.RecordBattleAndCheckPromotion(
                AttackerCountryId, AttackerGeneral?.Id, attackerWon,
                attackerWon ? TargetProvince.Data.id : FromProvince.Data.id);

            GeneralRuntimeState promoDef = GeneralManager.Instance?.RecordBattleAndCheckPromotion(
                DefenderCountryId, DefenderGeneral?.Id, !attackerWon,
                TargetProvince.Data.id);

            FinalReport = new BattleOutcomeReport
            {
                AttackerCountryId = AttackerCountryId,
                DefenderCountryId = DefenderCountryId,
                ProvinceId = TargetProvince.Data.id,
                ProvinceName = TargetProvince.Data.name,
                AttackerWon = attackerWon,
                EndedByAnnihilation = !EndedBySurrender && !PlayerRetreated,
                AttackerPoints = attackerWon ? 1 : 0,
                DefenderPoints = attackerWon ? 0 : 1,
                AttackerTotalLosses = AttackerSoldiersLost,
                DefenderTotalLosses = DefenderSoldiersLost,
                AttackerSurvivors = atkSurvivors,
                DefenderSurvivors = defSurvivors,
                PromotedAttackerGeneral = promoAtk,
                PromotedDefenderGeneral = promoDef
            };
        }

        private float FindNearestTargetX(TrenchUnitInstance seeker, out TrenchUnitInstance bestUnit)
        {
            bestUnit = null;
            float bestDist = float.MaxValue;
            foreach (var other in Units)
            {
                if (other.IsAttacker == seeker.IsAttacker || other.Hp <= 0f) continue;
                if (other.AnimState == TrenchUnitAnimState.InsideBunker) continue;
                float d = Mathf.Abs(other.PositionX - seeker.PositionX);
                if (d < bestDist)
                {
                    bestDist = d;
                    bestUnit = other;
                }
            }
            if (bestUnit != null) return bestUnit.PositionX;
            return seeker.IsAttacker ? 0.94f : 0.06f;
        }

        private bool IsNearFriendlyTrench(TrenchUnitInstance u)
        {

            if (DefenderTrenchLevel <= 0) return false;
            int sideFlag = u.IsAttacker ? 1 : -1;
            for (int i = 0; i < TrenchPositions.Length; i++)
            {
                if (TrenchOwners[i] == sideFlag && Mathf.Abs(u.PositionX - TrenchPositions[i]) <= 0.04f)
                    return true;
            }
            return false;
        }

        private int SumActiveSoldiers(bool isAttacker)
        {
            int sum = 0;
            foreach (var u in Units)
                if (u.IsAttacker == isAttacker && u.Hp > 0f) sum += u.SoldiersRepresented;
            return sum;
        }

        private static void MoveToward(TrenchUnitInstance u, float targetX, float speed, float dt)
        {
            float diff = targetX - u.PositionX;
            float step = speed * dt;
            if (Mathf.Abs(diff) <= step) u.PositionX = targetX;
            else u.PositionX += Mathf.Sign(diff) * step;
        }

        private static float GetMoveSpeed(UnitCategory cat) => cat switch
        {
            UnitCategory.Cavalry => 0.095f,
            UnitCategory.Infantry => 0.055f,
            UnitCategory.Artillery => 0.032f,
            UnitCategory.Tank => 0.036f,
            _ => 0.05f
        };

        private static float GetRange(UnitCategory cat, bool inTrenchDefend) => cat switch
        {
            UnitCategory.Artillery => 0.56f,
            UnitCategory.Tank => 0.20f,
            UnitCategory.Cavalry => 0.12f,
            _ => inTrenchDefend ? 0.34f : 0.24f
        };
    }
}
