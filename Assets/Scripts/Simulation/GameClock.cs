using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace WW1GrandStrategy.Simulation
{
    /// <summary>
    /// Kalender Perang Dunia 1 (mulai 28 Juli 1914) dengan sistem Real-Time with Pause (1x - 5x).
    /// Memancarkan event harian dan bulanan (turn) untuk ekonomi, suplai, dan riset.
    /// </summary>
    public class GameClock : MonoBehaviour
    {
        public static GameClock Instance { get; private set; }

        [Header("Clock Settings")]
        [SerializeField] private float baseSecondsPerDay = 1.2f;

        public DateTime CurrentDate { get; private set; } = new DateTime(1914, 7, 28);
        public int SpeedLevel { get; private set; } = 0; // 0 = Pause, 1..5 = Kecepatan
        public bool IsPaused => SpeedLevel == 0;
        public int TurnNumber { get; private set; } = 1;

        public event Action<DateTime> OnDayChanged;
        public event Action<DateTime, int> OnMonthTurnChanged;
        public event Action<int> OnSpeedChanged;

        private float _dayTimer;
        private int _lastMonth = 7;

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

        public void ResetToStartDate(string isoDate = "1914-07-28")
        {
            if (!DateTime.TryParse(isoDate, out var parsed))
                parsed = new DateTime(1914, 7, 28);

            CurrentDate = parsed;
            _lastMonth = CurrentDate.Month;
            TurnNumber = 1;
            _dayTimer = 0f;
            SetSpeed(0);
            OnDayChanged?.Invoke(CurrentDate);
        }

        public void SetSpeed(int level)
        {
            SpeedLevel = Mathf.Clamp(level, 0, 5);
            OnSpeedChanged?.Invoke(SpeedLevel);
        }

        public void TogglePause()
        {
            SetSpeed(IsPaused ? 1 : 0);
        }

        private void Update()
        {
            HandleKeyboardShortcuts();

            if (IsPaused || !Core.GameSessionContext.Instance || !Core.GameSessionContext.Instance.CampaignStarted)
                return;

            // Skala kecepatan eksponensial ringan agar 5x terasa sigap untuk strategi global
            float speedMultiplier = SpeedLevel switch
            {
                1 => 1.0f,
                2 => 2.0f,
                3 => 3.5f,
                4 => 6.0f,
                5 => 10.0f,
                _ => 0f
            };

            _dayTimer += Time.deltaTime * speedMultiplier;
            while (_dayTimer >= baseSecondsPerDay)
            {
                _dayTimer -= baseSecondsPerDay;
                AdvanceOneDay();
            }
        }

        private void HandleKeyboardShortcuts()
        {
            var kb = Keyboard.current;
            if (kb == null) return;

            if (kb.spaceKey.wasPressedThisFrame) TogglePause();
            else if (kb.digit1Key.wasPressedThisFrame) SetSpeed(1);
            else if (kb.digit2Key.wasPressedThisFrame) SetSpeed(2);
            else if (kb.digit3Key.wasPressedThisFrame) SetSpeed(3);
            else if (kb.digit4Key.wasPressedThisFrame) SetSpeed(4);
            else if (kb.digit5Key.wasPressedThisFrame) SetSpeed(5);
        }

        private void AdvanceOneDay()
        {
            CurrentDate = CurrentDate.AddDays(1);
            OnDayChanged?.Invoke(CurrentDate);

            // Pergantian bulan memicu turn simulasi ekonomi, suplai, AI, dan koran dunia
            if (CurrentDate.Month != _lastMonth)
            {
                _lastMonth = CurrentDate.Month;
                TurnNumber++;
                OnMonthTurnChanged?.Invoke(CurrentDate, TurnNumber);
            }
        }
    }
}
