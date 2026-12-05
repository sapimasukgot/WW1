using System;
using System.Collections.Generic;
using UnityEngine;
using WW1GrandStrategy.Core;

namespace WW1GrandStrategy.Simulation
{
    public class NewspaperEventOption
    {
        public string Label;
        public string EffectSummary;
        public int GoldDelta;
        public int ManpowerDelta;
        public int PublicOrderDelta;
    }

    public class NewspaperEventData
    {
        public string Id;
        public string Headline;
        public string Body;
        public NewspaperEventOption OptionA;
        public NewspaperEventOption OptionB;
    }

    public class HistoricalEventManager : MonoBehaviour
    {
        public static HistoricalEventManager Instance { get; private set; }

        public event Action<NewspaperEventData> OnNewspaperEventTriggered;

        private readonly HashSet<string> _firedIds = new();
        private readonly List<NewspaperEventData> _eventDeck = new();
        private int _nextEventIndex;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }
            Instance = this;
            BuildEventDeck();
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

        private void BuildEventDeck()
        {
            _eventDeck.Clear();
            _eventDeck.Add(new NewspaperEventData
            {
                Id = "war_bonds_1914",
                Headline = "NATIONAL WAR BONDS CAMPAIGN",
                Body = "Patriotic rallies sweep across the nation! Citizens are eager to fund the war effort, though heavy taxation could strain morale.",
                OptionA = new NewspaperEventOption { Label = "Issue War Bonds (+260g, -5 Order)", EffectSummary = "+260 Gold, -5 Public Order", GoldDelta = 260, PublicOrderDelta = -5 },
                OptionB = new NewspaperEventOption { Label = "Volunteer Rally (+3,500 Manpower, +6 Order)", EffectSummary = "+3,500 Manpower, +6 Public Order", ManpowerDelta = 3500, PublicOrderDelta = 6 }
            });
            _eventDeck.Add(new NewspaperEventData
            {
                Id = "christmas_truce_1914",
                Headline = "CHRISTMAS TRUCE ON THE FRONT",
                Body = "Soldiers along the trenches have laid down their rifles to sing carols and exchange rations with the enemy.",
                OptionA = new NewspaperEventOption { Label = "Allow Brief Rest (+10 Order, -60g)", EffectSummary = "+10 Public Order, -60 Gold", GoldDelta = -60, PublicOrderDelta = 10 },
                OptionB = new NewspaperEventOption { Label = "Order Strict Discipline (+2,500 Manpower, -4 Order)", EffectSummary = "+2,500 Manpower, -4 Public Order", ManpowerDelta = 2500, PublicOrderDelta = -4 }
            });
            _eventDeck.Add(new NewspaperEventData
            {
                Id = "shell_crisis_1915",
                Headline = "ARTILLERY SHELL SHORTAGE",
                Body = "High Command warns that factories cannot keep pace with relentless trench bombardments.",
                OptionA = new NewspaperEventOption { Label = "Emergency Munitions Shift (-120g, +4,000 Manpower)", EffectSummary = "-120 Gold, +4,000 Manpower", GoldDelta = -120, ManpowerDelta = 4000 },
                OptionB = new NewspaperEventOption { Label = "Ration Frontline Shells (+180g, -6 Order)", EffectSummary = "+180 Gold, -6 Public Order", GoldDelta = 180, PublicOrderDelta = -6 }
            });
            _eventDeck.Add(new NewspaperEventData
            {
                Id = "industrial_mobilization",
                Headline = "TOTAL WAR INDUSTRIAL MOBILIZATION",
                Body = "Steelworks and railways can be converted full-time to military production to sustain prolonged offensives.",
                OptionA = new NewspaperEventOption { Label = "Fund Heavy Industry (+320g, -8 Order)", EffectSummary = "+320 Gold, -8 Public Order", GoldDelta = 320, PublicOrderDelta = -8 },
                OptionB = new NewspaperEventOption { Label = "Balanced Rationing (+140g, +5 Order)", EffectSummary = "+140 Gold, +5 Public Order", GoldDelta = 140, PublicOrderDelta = 5 }
            });
            _eventDeck.Add(new NewspaperEventData
            {
                Id = "general_conscription",
                Headline = "NEW CONSCRIPTION DRAFT",
                Body = "Frontline commanders request fresh divisions as attrition climbs across Europe.",
                OptionA = new NewspaperEventOption { Label = "Enact Full Draft (+6,000 Manpower, -10 Order)", EffectSummary = "+6,000 Manpower, -10 Public Order", ManpowerDelta = 6000, PublicOrderDelta = -10 },
                OptionB = new NewspaperEventOption { Label = "Limited Call-Up (+2,500 Manpower, +4 Order)", EffectSummary = "+2,500 Manpower, +4 Public Order", ManpowerDelta = 2500, PublicOrderDelta = 4 }
            });
        }

        private void HandleMonthTurn(DateTime date, int turnNumber)
        {
            if (GameSessionContext.Instance == null || !GameSessionContext.Instance.CampaignStarted) return;
            if (WorldStateManager.Instance != null && WorldStateManager.Instance.CampaignEnded) return;

            if (turnNumber < 3 || turnNumber % 3 != 0) return;
            if (_nextEventIndex >= _eventDeck.Count) return;

            var evt = _eventDeck[_nextEventIndex++];
            if (_firedIds.Contains(evt.Id)) return;
            _firedIds.Add(evt.Id);

            GameClock.Instance?.SetSpeed(0);
            AudioManager.Instance?.PlaySfx("sfx_newspaper");
            OnNewspaperEventTriggered?.Invoke(evt);
        }

        public string ApplyOption(NewspaperEventOption opt)
        {
            if (opt == null || WorldStateManager.Instance == null) return string.Empty;
            string playerId = GameSessionContext.Instance != null ? GameSessionContext.Instance.PlayerCountryId : "GER";
            if (!WorldStateManager.Instance.Countries.TryGetValue(playerId, out var c)) return string.Empty;

            c.Treasury = Mathf.Max(0, c.Treasury + opt.GoldDelta);
            c.Manpower = Mathf.Max(0, c.Manpower + opt.ManpowerDelta);
            if (opt.PublicOrderDelta != 0)
            {
                foreach (var p in WorldStateManager.Instance.GetOwnedProvinces(playerId))
                    p.PublicOrder = Mathf.Clamp(p.PublicOrder + opt.PublicOrderDelta, -100, 100);
            }

            WorldStateManager.Instance.NotifyWorldChanged();
            return $"Decision applied: {opt.EffectSummary}";
        }
    }
}
