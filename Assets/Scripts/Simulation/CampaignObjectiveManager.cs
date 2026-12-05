using System;
using System.Collections.Generic;
using UnityEngine;
using WW1GrandStrategy.Core;

namespace WW1GrandStrategy.Simulation
{
    public enum ObjectiveGoalType
    {
        SurviveUntilTurn,
        ControlProvince,
        OwnProvinceCount,
        BuildTrenchesCount,
        UpgradeEconomyCount,
        UnlockTechCount,
        AccumulateTreasury
    }

    public class ObjectiveTask
    {
        public string Id;
        public string Title;
        public bool IsPrimary;
        public ObjectiveGoalType GoalType;
        public string TargetProvinceId;
        public int TargetValue;
        public int RewardGold;
        public int RewardManpower;
        public bool IsCompleted;
        public bool IsExpired;
    }

    public class ChapterObjectiveSet
    {
        public int ChapterNumber;
        public string ChapterTitle;
        public int DeadlineTurn;
        public string DeadlineDateLabel;
        public ObjectiveTask Primary;
        public List<ObjectiveTask> Bonuses = new();
    }

    public class CampaignObjectiveManager : MonoBehaviour
    {
        public static CampaignObjectiveManager Instance { get; private set; }

        public List<ChapterObjectiveSet> Chapters { get; } = new();
        public int CurrentChapterIndex { get; private set; }
        public ChapterObjectiveSet ActiveChapter =>
            CurrentChapterIndex >= 0 && CurrentChapterIndex < Chapters.Count ? Chapters[CurrentChapterIndex] : null;

        public event Action<string> OnObjectiveNotification;
        public event Action OnObjectivesUpdated;

        private string _builtForCountryId = string.Empty;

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
            if (WorldStateManager.Instance != null)
                WorldStateManager.Instance.OnWorldStateChanged += HandleWorldChanged;
        }

        private void OnDestroy()
        {
            if (GameClock.Instance != null)
                GameClock.Instance.OnMonthTurnChanged -= HandleMonthTurn;
            if (WorldStateManager.Instance != null)
                WorldStateManager.Instance.OnWorldStateChanged -= HandleWorldChanged;
            if (Instance == this) Instance = null;
        }

        public void ResetObjectives()
        {
            _builtForCountryId = string.Empty;
            Chapters.Clear();
            CurrentChapterIndex = 0;
            EnsureBuiltForCurrentPlayer();
        }

        public void EnsureBuiltForCurrentPlayer()
        {
            string playerId = GameSessionContext.Instance != null ? GameSessionContext.Instance.PlayerCountryId : "GER";
            if (_builtForCountryId == playerId && Chapters.Count > 0) return;

            _builtForCountryId = playerId;
            Chapters.Clear();
            CurrentChapterIndex = 0;

            var world = WorldStateManager.Instance;
            int startProvs = world != null ? world.GetOwnedProvinces(playerId).Count : 5;
            int startTechs = (world != null && world.Countries.TryGetValue(playerId, out var c)) ? c.UnlockedTechs.Count : 1;

            (string ch1Prov, string ch1Name, string ch2Prov, string ch2Name) = GetHistoricalTargets(playerId, world);

            var ch1 = new ChapterObjectiveSet
            {
                ChapterNumber = 1,
                ChapterTitle = "CHAPTER I: THE OPENING CAMPAIGN (1914–1915)",
                DeadlineTurn = 18,
                DeadlineDateLabel = "Dec 1915 (Turn 18)",
                Primary = new ObjectiveTask
                {
                    Id = "ch1_primary",
                    Title = $"Hold at least {Mathf.Max(2, startProvs + 2)} provinces before Dec 1915",
                    IsPrimary = true,
                    GoalType = ObjectiveGoalType.OwnProvinceCount,
                    TargetValue = Mathf.Max(2, startProvs + 2),
                    RewardGold = 400,
                    RewardManpower = 4000
                }
            };
            ch1.Bonuses.Add(new ObjectiveTask
            {
                Id = "ch1_bonus_1",
                Title = !string.IsNullOrEmpty(ch1Prov)
                    ? $"Capture strategic region: {ch1Name}"
                    : "Fortify 2 provinces with Trenches (Lv 1+)",
                IsPrimary = false,
                GoalType = !string.IsNullOrEmpty(ch1Prov) ? ObjectiveGoalType.ControlProvince : ObjectiveGoalType.BuildTrenchesCount,
                TargetProvinceId = ch1Prov,
                TargetValue = 2,
                RewardGold = 300,
                RewardManpower = 2500
            });
            ch1.Bonuses.Add(new ObjectiveTask
            {
                Id = "ch1_bonus_2",
                Title = $"Research 1 new technology ({startTechs + 1} total)",
                IsPrimary = false,
                GoalType = ObjectiveGoalType.UnlockTechCount,
                TargetValue = startTechs + 1,
                RewardGold = 250,
                RewardManpower = 1500
            });
            Chapters.Add(ch1);

            var ch2 = new ChapterObjectiveSet
            {
                ChapterNumber = 2,
                ChapterTitle = "CHAPTER II: TOTAL WAR OF ATTRITION (1916–1917)",
                DeadlineTurn = 42,
                DeadlineDateLabel = "Dec 1917 (Turn 42)",
                Primary = new ObjectiveTask
                {
                    Id = "ch2_primary",
                    Title = $"Expand your empire to {Mathf.Max(5, startProvs + 6)} provinces",
                    IsPrimary = true,
                    GoalType = ObjectiveGoalType.OwnProvinceCount,
                    TargetValue = Mathf.Max(5, startProvs + 6),
                    RewardGold = 700,
                    RewardManpower = 7500
                }
            };
            ch2.Bonuses.Add(new ObjectiveTask
            {
                Id = "ch2_bonus_1",
                Title = !string.IsNullOrEmpty(ch2Prov)
                    ? $"Seize key stronghold: {ch2Name}"
                    : "Upgrade Economy (Lv 1+) in 3 provinces",
                IsPrimary = false,
                GoalType = !string.IsNullOrEmpty(ch2Prov) ? ObjectiveGoalType.ControlProvince : ObjectiveGoalType.UpgradeEconomyCount,
                TargetProvinceId = ch2Prov,
                TargetValue = 3,
                RewardGold = 450,
                RewardManpower = 3500
            });
            ch2.Bonuses.Add(new ObjectiveTask
            {
                Id = "ch2_bonus_2",
                Title = "Build Trenches (Lv 1+) in 4 provinces",
                IsPrimary = false,
                GoalType = ObjectiveGoalType.BuildTrenchesCount,
                TargetValue = 4,
                RewardGold = 350,
                RewardManpower = 3000
            });
            Chapters.Add(ch2);

            var ch3 = new ChapterObjectiveSet
            {
                ChapterNumber = 3,
                ChapterTitle = "CHAPTER III: HEGEMONY & VICTORY (1918–1919)",
                DeadlineTurn = 66,
                DeadlineDateLabel = "Dec 1919 (Turn 66)",
                Primary = new ObjectiveTask
                {
                    Id = "ch3_primary",
                    Title = $"Control at least {Mathf.Max(12, startProvs + 14)} provinces",
                    IsPrimary = true,
                    GoalType = ObjectiveGoalType.OwnProvinceCount,
                    TargetValue = Mathf.Max(12, startProvs + 14),
                    RewardGold = 1200,
                    RewardManpower = 12000
                }
            };
            ch3.Bonuses.Add(new ObjectiveTask
            {
                Id = "ch3_bonus_1",
                Title = $"Unlock {startTechs + 4} technologies total",
                IsPrimary = false,
                GoalType = ObjectiveGoalType.UnlockTechCount,
                TargetValue = startTechs + 4,
                RewardGold = 600,
                RewardManpower = 5000
            });
            ch3.Bonuses.Add(new ObjectiveTask
            {
                Id = "ch3_bonus_2",
                Title = "Accumulate 2,500 Gold in National Treasury",
                IsPrimary = false,
                GoalType = ObjectiveGoalType.AccumulateTreasury,
                TargetValue = 2500,
                RewardGold = 500,
                RewardManpower = 6000
            });
            Chapters.Add(ch3);

            OnObjectivesUpdated?.Invoke();
        }

        private void HandleWorldChanged()
        {
            if (GameSessionContext.Instance == null || !GameSessionContext.Instance.CampaignStarted) return;
            EnsureBuiltForCurrentPlayer();
            EvaluateActiveChapter(checkDeadline: false);
        }

        private void HandleMonthTurn(DateTime date, int turnNumber)
        {
            if (GameSessionContext.Instance == null || !GameSessionContext.Instance.CampaignStarted) return;
            EnsureBuiltForCurrentPlayer();
            EvaluateActiveChapter(checkDeadline: true);
        }

        public void EvaluateActiveChapter(bool checkDeadline)
        {
            var ch = ActiveChapter;
            var world = WorldStateManager.Instance;
            if (ch == null || world == null) return;

            string playerId = GameSessionContext.Instance != null ? GameSessionContext.Instance.PlayerCountryId : "GER";
            if (!world.Countries.TryGetValue(playerId, out var player)) return;

            int turn = GameClock.Instance != null ? GameClock.Instance.TurnNumber : 1;
            bool changed = false;

            foreach (var b in ch.Bonuses)
            {
                if (b.IsCompleted || b.IsExpired) continue;
                if (IsTaskMet(b, player, world, turn))
                {
                    CompleteTask(b, player);
                    changed = true;
                }
            }

            if (!ch.Primary.IsCompleted && !ch.Primary.IsExpired && IsTaskMet(ch.Primary, player, world, turn))
            {
                CompleteTask(ch.Primary, player);
                changed = true;
            }

            if (checkDeadline && turn > ch.DeadlineTurn)
            {
                if (!ch.Primary.IsCompleted) ch.Primary.IsExpired = true;
                foreach (var b in ch.Bonuses)
                    if (!b.IsCompleted) b.IsExpired = true;

                if (CurrentChapterIndex < Chapters.Count - 1)
                {
                    CurrentChapterIndex++;
                    OnObjectiveNotification?.Invoke($"Chapter deadline reached! Advanced to {ActiveChapter.ChapterTitle}");
                }
                changed = true;
            }
            else if (ch.Primary.IsCompleted && AllBonusesResolved(ch) && CurrentChapterIndex < Chapters.Count - 1)
            {
                CurrentChapterIndex++;
                OnObjectiveNotification?.Invoke($"CHAPTER COMPLETE! Advanced to {ActiveChapter.ChapterTitle}");
                changed = true;
            }

            if (changed) OnObjectivesUpdated?.Invoke();
        }

        private void CompleteTask(ObjectiveTask task, CountryRuntimeState player)
        {
            task.IsCompleted = true;
            player.Treasury += task.RewardGold;
            player.Manpower += task.RewardManpower;
            AudioManager.Instance?.PlaySfx("sfx_stamp");
            OnObjectiveNotification?.Invoke($"OBJECTIVE COMPLETE: {task.Title} (+{task.RewardGold}g, +{task.RewardManpower:N0} MP)!");
        }

        private static bool AllBonusesResolved(ChapterObjectiveSet ch)
        {
            foreach (var b in ch.Bonuses)
                if (!b.IsCompleted && !b.IsExpired) return false;
            return true;
        }

        public string GetProgressText(ObjectiveTask task)
        {
            if (task.IsCompleted) return "COMPLETED";
            if (task.IsExpired) return "EXPIRED";

            var world = WorldStateManager.Instance;
            string playerId = GameSessionContext.Instance != null ? GameSessionContext.Instance.PlayerCountryId : "GER";
            if (world == null || !world.Countries.TryGetValue(playerId, out var c)) return "";

            int cur = MeasureTaskValue(task, c, world);
            return task.GoalType == ObjectiveGoalType.ControlProvince
                ? (cur >= 1 ? "Controlled" : "Not Held")
                : $"{cur:N0} / {task.TargetValue:N0}";
        }

        private static bool IsTaskMet(ObjectiveTask task, CountryRuntimeState c, WorldStateManager world, int turn)
        {
            if (task.GoalType == ObjectiveGoalType.SurviveUntilTurn) return turn >= task.TargetValue;
            return MeasureTaskValue(task, c, world) >= (task.GoalType == ObjectiveGoalType.ControlProvince ? 1 : task.TargetValue);
        }

        private static int MeasureTaskValue(ObjectiveTask task, CountryRuntimeState c, WorldStateManager world)
        {
            var owned = world.GetOwnedProvinces(c.Data.id);
            switch (task.GoalType)
            {
                case ObjectiveGoalType.ControlProvince:
                    return !string.IsNullOrEmpty(task.TargetProvinceId) &&
                           world.Provinces.TryGetValue(task.TargetProvinceId, out var tp) &&
                           tp.OwnerCountryId == c.Data.id ? 1 : 0;
                case ObjectiveGoalType.OwnProvinceCount:
                    return owned.Count;
                case ObjectiveGoalType.BuildTrenchesCount:
                    int tCnt = 0;
                    foreach (var p in owned) if (p.TrenchLevel >= 1) tCnt++;
                    return tCnt;
                case ObjectiveGoalType.UpgradeEconomyCount:
                    int eCnt = 0;
                    foreach (var p in owned) if (p.EconomyLevel >= 1) eCnt++;
                    return eCnt;
                case ObjectiveGoalType.UnlockTechCount:
                    return c.UnlockedTechs.Count;
                case ObjectiveGoalType.AccumulateTreasury:
                    return c.Treasury;
                default:
                    return 0;
            }
        }

        private static (string ch1Prov, string ch1Name, string ch2Prov, string ch2Name) GetHistoricalTargets(string cid, WorldStateManager world)
        {
            string PickName(string pid) =>
                (world != null && !string.IsNullOrEmpty(pid) && world.Provinces.TryGetValue(pid, out var p)) ? p.Data.name : pid;

            (string a, string b) = cid switch
            {
                "GER" => ("flanders_brabant", "ile_de_france"),
                "FRA" => ("alsace_lorraine", "rhineland"),
                "RUS" => ("east_prussia", "lower_austria"),
                "ENG" => ("constantinople", "baghdad"),
                "AUH" => ("belgrade", "lazio"),
                "OTT" => ("cairo", "attica"),
                "ITA" => ("lower_austria", "tunisia"),
                "SER" => ("lower_austria", "sofia"),
                "JAP" => ("zhili", "manchuria"),
                "USA" => ("cuba", "mexico_city"),
                _ => (string.Empty, string.Empty)
            };

            if (!string.IsNullOrEmpty(a) && (world == null || !world.Provinces.ContainsKey(a))) a = string.Empty;
            if (!string.IsNullOrEmpty(b) && (world == null || !world.Provinces.ContainsKey(b))) b = string.Empty;
            return (a, PickName(a), b, PickName(b));
        }
    }
}
