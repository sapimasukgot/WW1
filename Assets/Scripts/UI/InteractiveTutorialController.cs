using TMPro;
using UnityEngine;
using UnityEngine.UI;
using WW1GrandStrategy.Core;
using WW1GrandStrategy.Map;
using WW1GrandStrategy.Simulation;

namespace WW1GrandStrategy.UI
{

    public class InteractiveTutorialController : MonoBehaviour
    {
        public static InteractiveTutorialController Instance { get; private set; }

        [SerializeField] private Canvas rootCanvas;

        private RectTransform _bannerPanel;
        private TextMeshProUGUI _stepTitleText;
        private TextMeshProUGUI _stepInstructionText;
        private Button _skipBtn;
        private Button _finishResetBtn;

        private bool _isActive;
        private int _step;
        private int _initialTreasury;
        private int _initialOwnedTrenchSum;
        private int _initialOwnedEcoSum;
        private int _initialOwnedTroops;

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
            UnsubscribeEvents();
            if (Instance == this) Instance = null;
        }

        public void AssignCanvas(Canvas canvas) => rootCanvas = canvas;

        public void StartInteractiveTutorial()
        {
            if (rootCanvas == null) rootCanvas = GetComponent<Canvas>();
            if (rootCanvas == null) rootCanvas = FindAnyObjectByType<Canvas>();
            EnsureBuilt();

            _isActive = true;
            _step = 0;
            GameClock.Instance?.SetSpeed(0);
            FocusCameraOnPlayerCapital();
            CapturePlayerBaseline();
            SubscribeEvents();
            RefreshBanner();
            _bannerPanel.gameObject.SetActive(true);
            _bannerPanel.SetAsLastSibling();
        }

        public void NotifyModalOpened(string modalName)
        {
            if (!_isActive) return;
            if (_step == 2 && modalName == "Generals") AdvanceToStep(3);
            else if (_step == 4 && modalName == "Diplomacy") AdvanceToStep(5);
            else if (_step == 5 && modalName == "Objectives") AdvanceToStep(6);
        }

        private void EnsureBuilt()
        {
            if (_bannerPanel != null || rootCanvas == null) return;

            _bannerPanel = UIBuilderHelper.CreatePanel(rootCanvas.transform, "InteractiveTutorialBanner", UIBuilderHelper.ParchmentBg);
            _bannerPanel.anchorMin = new Vector2(0.5f, 1f);
            _bannerPanel.anchorMax = new Vector2(0.5f, 1f);
            _bannerPanel.pivot = new Vector2(0.5f, 1f);
            _bannerPanel.anchoredPosition = new Vector2(0f, -120f);
            _bannerPanel.sizeDelta = new Vector2(840f, 92f);

            _stepTitleText = UIBuilderHelper.CreateText(_bannerPanel, "StepTitle", "", 13.5f,
                UIBuilderHelper.AccentCrimson, FontStyles.Bold, TextAlignmentOptions.Left);
            _stepTitleText.enableAutoSizing = true;
            _stepTitleText.fontSizeMin = 10f;
            _stepTitleText.fontSizeMax = 14f;
            _stepTitleText.rectTransform.anchorMin = new Vector2(0.02f, 0.56f);
            _stepTitleText.rectTransform.anchorMax = new Vector2(0.75f, 0.94f);
            _stepTitleText.rectTransform.offsetMin = Vector2.zero;
            _stepTitleText.rectTransform.offsetMax = Vector2.zero;

            _stepInstructionText = UIBuilderHelper.CreateText(_bannerPanel, "StepInstr", "", 13f,
                UIBuilderHelper.InkDark, FontStyles.Normal, TextAlignmentOptions.Left);
            _stepInstructionText.enableAutoSizing = true;
            _stepInstructionText.fontSizeMin = 9.5f;
            _stepInstructionText.fontSizeMax = 13f;
            _stepInstructionText.rectTransform.anchorMin = new Vector2(0.02f, 0.08f);
            _stepInstructionText.rectTransform.anchorMax = new Vector2(0.75f, 0.54f);
            _stepInstructionText.rectTransform.offsetMin = Vector2.zero;
            _stepInstructionText.rectTransform.offsetMax = Vector2.zero;

            _skipBtn = UIBuilderHelper.CreateButton(_bannerPanel, "SkipTutBtn", "SKIP TUTORIAL",
                UIBuilderHelper.ParchmentDark, UIBuilderHelper.InkDark, SkipTutorial, 12f);
            var skLbl = _skipBtn.GetComponentInChildren<TextMeshProUGUI>();
            if (skLbl != null) { skLbl.enableAutoSizing = true; skLbl.fontSizeMin = 9.5f; skLbl.fontSizeMax = 12f; }
            var skRt = _skipBtn.GetComponent<RectTransform>();
            skRt.anchorMin = new Vector2(0.77f, 0.18f);
            skRt.anchorMax = new Vector2(0.98f, 0.82f);
            skRt.offsetMin = Vector2.zero;
            skRt.offsetMax = Vector2.zero;

            _finishResetBtn = UIBuilderHelper.CreateButton(_bannerPanel, "FinishResetTutBtn", "RESET & START GAME",
                UIBuilderHelper.AccentOlive, UIBuilderHelper.InkLight, CompleteTutorialAndResetCampaign, 12f);
            var finLbl = _finishResetBtn.GetComponentInChildren<TextMeshProUGUI>();
            if (finLbl != null) { finLbl.enableAutoSizing = true; finLbl.fontSizeMin = 9.5f; finLbl.fontSizeMax = 12f; }
            var finRt = _finishResetBtn.GetComponent<RectTransform>();
            finRt.anchorMin = new Vector2(0.77f, 0.18f);
            finRt.anchorMax = new Vector2(0.98f, 0.82f);
            finRt.offsetMin = Vector2.zero;
            finRt.offsetMax = Vector2.zero;
            _finishResetBtn.gameObject.SetActive(false);

            _bannerPanel.gameObject.SetActive(false);
        }

        private void SubscribeEvents()
        {
            UnsubscribeEvents();
            if (ProvinceLookup.Instance != null)
                ProvinceLookup.Instance.OnProvinceSelected += HandleProvinceSelected;
            if (WorldStateManager.Instance != null)
                WorldStateManager.Instance.OnWorldStateChanged += HandleWorldChanged;
            if (GameClock.Instance != null)
                GameClock.Instance.OnSpeedChanged += HandleSpeedChanged;
        }

        private void UnsubscribeEvents()
        {
            if (ProvinceLookup.Instance != null)
                ProvinceLookup.Instance.OnProvinceSelected -= HandleProvinceSelected;
            if (WorldStateManager.Instance != null)
                WorldStateManager.Instance.OnWorldStateChanged -= HandleWorldChanged;
            if (GameClock.Instance != null)
                GameClock.Instance.OnSpeedChanged -= HandleSpeedChanged;
        }

        private void CapturePlayerBaseline()
        {
            var world = WorldStateManager.Instance;
            if (world == null) return;
            string pid = GameSessionContext.Instance != null ? GameSessionContext.Instance.PlayerCountryId : "GER";
            if (world.Countries.TryGetValue(pid, out var c)) _initialTreasury = c.Treasury;
            _initialOwnedTrenchSum = 0;
            _initialOwnedEcoSum = 0;
            _initialOwnedTroops = 0;
            foreach (var p in world.GetOwnedProvinces(pid))
            {
                _initialOwnedTrenchSum += p.TrenchLevel;
                _initialOwnedEcoSum += p.EconomyLevel;
                _initialOwnedTroops += p.Troops;
            }
        }

        private void HandleProvinceSelected(ProvinceRuntimeState prov)
        {
            if (!_isActive || prov == null) return;
            string pid = GameSessionContext.Instance != null ? GameSessionContext.Instance.PlayerCountryId : "GER";
            if (_step == 0 && prov.OwnerCountryId == pid)
            {
                CapturePlayerBaseline();
                AdvanceToStep(1);
            }
        }

        private void HandleWorldChanged()
        {
            if (!_isActive || WorldStateManager.Instance == null) return;
            string pid = GameSessionContext.Instance != null ? GameSessionContext.Instance.PlayerCountryId : "GER";
            if (!WorldStateManager.Instance.Countries.TryGetValue(pid, out var c)) return;

            if (_step == 1)
            {
                int tSum = 0, eSum = 0, troops = 0;
                foreach (var p in WorldStateManager.Instance.GetOwnedProvinces(pid))
                {
                    tSum += p.TrenchLevel;
                    eSum += p.EconomyLevel;
                    troops += p.Troops;
                }
                if (tSum > _initialOwnedTrenchSum || eSum > _initialOwnedEcoSum || troops > _initialOwnedTroops || c.Treasury < _initialTreasury)
                    AdvanceToStep(2);
            }
            else if (_step == 3 && !string.IsNullOrEmpty(c.ActiveResearchTechId))
            {
                WorldMapFeatureModals.Instance?.CloseAllModals();
                AdvanceToStep(4);
            }
        }

        private void HandleSpeedChanged(int speed)
        {
            if (!_isActive) return;
            if (_step == 6 && speed > 0)
            {
                GameClock.Instance?.SetSpeed(0);
                AdvanceToStep(7);
            }
        }

        private void AdvanceToStep(int nextStep)
        {
            _step = nextStep;
            AudioManager.Instance?.PlaySfx("sfx_qte_hit", 0.65f);
            RefreshBanner();
            _bannerPanel.SetAsLastSibling();
        }

        private void RefreshBanner()
        {
            if (_stepTitleText == null || _stepInstructionText == null) return;

            bool isFinished = _step >= 7;
            if (_skipBtn != null) _skipBtn.gameObject.SetActive(!isFinished);
            if (_finishResetBtn != null) _finishResetBtn.gameObject.SetActive(isFinished);

            switch (_step)
            {
                case 0:
                    _stepTitleText.text = "TUTORIAL 1/7 — MAP & CAMERA CONTROLS";
                    _stepInstructionText.text = "Drag mouse or WASD to pan, Scroll Wheel to zoom. Click any of your own provinces on the map to inspect it.";
                    break;
                case 1:
                    _stepTitleText.text = "TUTORIAL 2/7 — TROOPS, FORTIFY & ECONOMY";
                    _stepInstructionText.text = "In the bottom-left panel, click +2k Inf to recruit, or click FORTIFY to build Trenches, Defenses & Economy.";
                    break;
                case 2:
                    _stepTitleText.text = "TUTORIAL 3/7 — HISTORICAL GENERALS";
                    _stepInstructionText.text = "Click GENERALS in the Top Bar (provinces led by a General wear a commander hat and get combat bonuses!).";
                    break;
                case 3:
                    _stepTitleText.text = "TUTORIAL 4/7 — BRANCHING TECH TREE";
                    _stepInstructionText.text = "Click TECH TREE in the Top Bar and select any Tier 1 node to start researching WW1 technology.";
                    break;
                case 4:
                    _stepTitleText.text = "TUTORIAL 5/7 — DIPLOMACY, BUFFS & PUPPETS";
                    _stepInstructionText.text = "Click DIPLOMACY in the Top Bar to view National Capital Buffs, Formable Nations, Treaties, and Puppet States.";
                    break;
                case 5:
                    _stepTitleText.text = "TUTORIAL 6/7 — CHAPTER OBJECTIVES (DEADLINES & REWARDS)";
                    _stepInstructionText.text = "Click OBJECTIVES in the Top Bar to inspect your Chapter Primary/Bonus goals, deadlines, and Gold/MP rewards.";
                    break;
                case 6:
                    _stepTitleText.text = "TUTORIAL 7/7 — TIME & HYBRID 2D COMBAT";
                    _stepInstructionText.text = "Press Space (or 1x–5x at top-right) to run time! Tip: In 2D Battle use [1/2/3] Stance & click a Countryball for Manual Control.";
                    break;
                default:
                    _stepTitleText.text = "ALL 7 TUTORIALS COMPLETE!";
                    _stepInstructionText.text = "Click RESET & START GAME to reset the map cleanly back to 28 July 1914 and begin your real campaign!";
                    break;
            }
        }

        public void SkipTutorial()
        {
            _isActive = false;
            UnsubscribeEvents();
            if (_bannerPanel != null) _bannerPanel.gameObject.SetActive(false);
            AudioManager.Instance?.PlaySfx("sfx_stamp");
        }

        private void CompleteTutorialAndResetCampaign()
        {
            _isActive = false;
            UnsubscribeEvents();
            if (_bannerPanel != null) _bannerPanel.gameObject.SetActive(false);

            WorldMapFeatureModals.Instance?.CloseAllModals();
            ProvinceLookup.Instance?.DeselectProvince();
            MapUnitOverlay.Instance?.CancelTargeting();

            WorldStateManager.Instance?.InitializeNewWorld();
            GeneralManager.Instance?.InitializeFromDatabase();
            LogisticsManager.Instance?.RecalculateAllLogistics();
            CampaignObjectiveManager.Instance?.ResetObjectives();

            if (GameSessionContext.Instance != null)
            {
                GameSessionContext.Instance.IsCountrySelected = true;
                GameSessionContext.Instance.CampaignStarted = true;
            }

            FocusCameraOnPlayerCapital();
            MapModeRenderer.Instance?.RefreshMapVisuals();
            MapUnitOverlay.Instance?.RefreshUnitMarkers();
            AudioManager.Instance?.PlaySfx("sfx_stamp");

            var hud = FindAnyObjectByType<WorldMapHUD>();
            hud?.ShowExternalToast("All tutorials completed! Campaign reset cleanly to 28 July 1914.");
        }

        private static void FocusCameraOnPlayerCapital()
        {
            var world = WorldStateManager.Instance;
            if (world == null || ProvinceLookup.Instance == null || GameSessionContext.Instance == null) return;
            string pid = GameSessionContext.Instance.PlayerCountryId;
            if (world.Countries.TryGetValue(pid, out var c) &&
                world.Provinces.TryGetValue(c.Data.capital_province_id, out var cap))
            {
                var cam = FindAnyObjectByType<MapCameraController>();
                cam?.FocusOnWorldPoint(ProvinceLookup.Instance.PixelCenterToWorld(cap.Data.center_px), 4.0f);
            }
        }
    }
}
