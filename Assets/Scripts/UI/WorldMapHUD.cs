using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using WW1GrandStrategy.Core;
using WW1GrandStrategy.Map;
using WW1GrandStrategy.Simulation;

namespace WW1GrandStrategy.UI
{

    public class WorldMapHUD : MonoBehaviour
    {
        [SerializeField] private Canvas rootCanvas;
        [SerializeField] private GameAssetBank assetBank;

        private RectTransform _countrySelectRoot;
        private RectTransform _selectionBackdrop;
        private RectTransform _majorPowersPanel;
        private RectTransform _countryListContent;
        private UnityEngine.UI.Image _selectFlagImg;
        private TextMeshProUGUI _selectNameText;
        private TextMeshProUGUI _selectDetailsText;
        private UnityEngine.UI.Button _pickOnMapBtn;
        private bool _isPickingOnMap;

        private RectTransform _gameplayRoot;
        private UnityEngine.UI.Image _hudFlagImg;
        private TextMeshProUGUI _hudCountryName;
        private TextMeshProUGUI _hudTreasuryText;
        private TextMeshProUGUI _hudManpowerText;
        private TextMeshProUGUI _hudDateText;
        private TextMeshProUGUI _hudSpeedText;
        private readonly List<UnityEngine.UI.Button> _speedButtons = new();
        private readonly List<UnityEngine.UI.Button> _mapModeButtons = new();
        private readonly Dictionary<string, UnityEngine.UI.Button> _countryButtons = new();

        private RectTransform _provincePanel;
        private UnityEngine.UI.Image _provOwnerFlag;
        private TextMeshProUGUI _provTitleText;
        private TextMeshProUGUI _provDetailsText;
        private RectTransform _provOwnRow1;
        private RectTransform _provOwnRow2;
        private RectTransform _provForeignRow;
        private readonly List<UnityEngine.UI.Button> _recruitButtons = new();
        private UnityEngine.UI.Button _moveAttackBtn;
        private UnityEngine.UI.Button _fortifyBtn;
        private UnityEngine.UI.Button _suppressBtn;
        private UnityEngine.UI.Button _declareWarBtn;
        private UnityEngine.UI.Button _attackForeignBtn;
        private UnityEngine.UI.Button _scoutBtn;
        private UnityEngine.UI.Button _blockadeBtn;

        private UnityEngine.UI.Button _generalsBtn;
        private UnityEngine.UI.Button _muteBtn;
        private RectTransform _statusBanner;
        private TextMeshProUGUI _statusBannerText;
        private float _statusTimer;
        private RectTransform _generalsModal;
        private RectTransform _generalsListContent;
        private TextMeshProUGUI _generalsHeaderText;

        private RectTransform _battleChoiceModal;
        private TextMeshProUGUI _battleChoiceSummary;
        private ProvinceRuntimeState _pendingAttackFrom;
        private ProvinceRuntimeState _pendingAttackTarget;
        private float _pendingTroopCommitRatio = 0.75f;
        private readonly List<UnityEngine.UI.Button> _commitRatioButtons = new();
        private UnityEngine.UI.Button _reinforceToggleBtn;
        private readonly List<ProvinceRuntimeState> _pendingReinforcers = new();
        private bool _includeReinforcements = true;

        public void AssignReferences(Canvas canvas, GameAssetBank bank)
        {
            rootCanvas = canvas;
            assetBank = bank;
        }

        private void Start()
        {
            if (rootCanvas == null) rootCanvas = FindAnyObjectByType<Canvas>();
            EnsurePhase3Components();
            WorldStateManager.Instance?.EnsureInitialized();
            GeneralManager.Instance?.EnsureInitialized();

            BuildCountrySelectionUI();
            BuildGameplayHUD();
            BuildGeneralsModal();
            BuildBattleChoiceModal();

            if (ProvinceLookup.Instance != null)
                ProvinceLookup.Instance.OnProvinceSelected += HandleProvinceSelected;
            if (WorldStateManager.Instance != null)
            {
                WorldStateManager.Instance.OnWorldStateChanged += RefreshAllUI;
                WorldStateManager.Instance.OnCampaignNotification += ShowStatusToast;
            }
            if (StrategicAiManager.Instance != null)
                StrategicAiManager.Instance.OnAiSummaryMessage += ShowStatusToast;
            if (CampaignObjectiveManager.Instance != null)
                CampaignObjectiveManager.Instance.OnObjectiveNotification += ShowStatusToast;
            if (GameClock.Instance != null)
            {
                GameClock.Instance.OnDayChanged += HandleDayChanged;
                GameClock.Instance.OnSpeedChanged += HandleSpeedChanged;
            }
            if (ArmyManager.Instance != null)
            {
                ArmyManager.Instance.OnStatusMessage += ShowStatusToast;
                ArmyManager.Instance.OnTacticalBattleRequested += HandleTacticalBattleRequested;
                ArmyManager.Instance.OnAutoBattleResolved += HandleAutoBattleResolved;
            }
            if (GeneralManager.Instance != null)
            {
                GeneralManager.Instance.OnGeneralPromoted += HandleGeneralPromoted;
                GeneralManager.Instance.OnGeneralsChanged += RefreshAllUI;
            }
            if (PublicOrderManager.Instance != null)
                PublicOrderManager.Instance.OnRebelUprising += HandleRebelUprising;

            PopulateCountryList();

            if (GameSessionContext.Instance != null &&
                !string.IsNullOrEmpty(GameSessionContext.Instance.PendingLoadSavePath) &&
                CampaignSaveManager.Instance != null)
            {
                if (CampaignSaveManager.Instance.LoadCampaign(GameSessionContext.Instance.PendingLoadSavePath, out string loadMsg))
                    ShowStatusToast(loadMsg);
            }

            if (_muteBtn != null && AudioManager.Instance != null)
            {
                var lbl = _muteBtn.GetComponentInChildren<TextMeshProUGUI>();
                if (lbl != null) lbl.text = AudioManager.Instance.IsMuted ? "MUTED" : "SFX ON";
            }

            UpdateSelectionModeVisibility();
            RefreshAllUI();
        }

        private void OnDestroy()
        {
            if (ProvinceLookup.Instance != null)
                ProvinceLookup.Instance.OnProvinceSelected -= HandleProvinceSelected;
            if (WorldStateManager.Instance != null)
            {
                WorldStateManager.Instance.OnWorldStateChanged -= RefreshAllUI;
                WorldStateManager.Instance.OnCampaignNotification -= ShowStatusToast;
            }
            if (StrategicAiManager.Instance != null)
                StrategicAiManager.Instance.OnAiSummaryMessage -= ShowStatusToast;
            if (CampaignObjectiveManager.Instance != null)
                CampaignObjectiveManager.Instance.OnObjectiveNotification -= ShowStatusToast;
            if (GameClock.Instance != null)
            {
                GameClock.Instance.OnDayChanged -= HandleDayChanged;
                GameClock.Instance.OnSpeedChanged -= HandleSpeedChanged;
            }
            if (ArmyManager.Instance != null)
            {
                ArmyManager.Instance.OnStatusMessage -= ShowStatusToast;
                ArmyManager.Instance.OnTacticalBattleRequested -= HandleTacticalBattleRequested;
                ArmyManager.Instance.OnAutoBattleResolved -= HandleAutoBattleResolved;
            }
            if (GeneralManager.Instance != null)
            {
                GeneralManager.Instance.OnGeneralPromoted -= HandleGeneralPromoted;
                GeneralManager.Instance.OnGeneralsChanged -= RefreshAllUI;
            }
            if (PublicOrderManager.Instance != null)
                PublicOrderManager.Instance.OnRebelUprising -= HandleRebelUprising;
        }

        private void Update()
        {
            if (_statusTimer > 0f)
            {
                _statusTimer -= Time.deltaTime;
                if (_statusTimer <= 0f && _statusBanner != null)
                    _statusBanner.gameObject.SetActive(false);
            }
        }

        private void EnsurePhase3Components()
        {
            GameObject sysHost = WorldStateManager.Instance != null ? WorldStateManager.Instance.gameObject : gameObject;
            if (GeneralManager.Instance == null) sysHost.AddComponent<GeneralManager>();
            if (PublicOrderManager.Instance == null) sysHost.AddComponent<PublicOrderManager>();
            if (ArmyManager.Instance == null) sysHost.AddComponent<ArmyManager>();
            if (StrategicAiManager.Instance == null) sysHost.AddComponent<StrategicAiManager>();
            if (CampaignSaveManager.Instance == null) sysHost.AddComponent<CampaignSaveManager>();
            if (HistoricalEventManager.Instance == null) sysHost.AddComponent<HistoricalEventManager>();
            if (CampaignObjectiveManager.Instance == null) sysHost.AddComponent<CampaignObjectiveManager>();
            if (AudioManager.Instance == null)
            {
                var audioGo = new GameObject("AudioManager");
                var am = audioGo.AddComponent<AudioManager>();
                am.AssignAssetBank(assetBank);
            }
            if (WorldMapFeatureModals.Instance == null && rootCanvas != null)
            {
                var modals = rootCanvas.gameObject.AddComponent<WorldMapFeatureModals>();
                modals.AssignCanvas(rootCanvas);
            }
            if (InteractiveTutorialController.Instance == null && rootCanvas != null)
            {
                var tut = rootCanvas.gameObject.AddComponent<InteractiveTutorialController>();
                tut.AssignCanvas(rootCanvas);
            }
            if (PuppetTreatyModalUI.Instance == null && rootCanvas != null)
            {
                var pupUi = rootCanvas.gameObject.AddComponent<PuppetTreatyModalUI>();
                pupUi.AssignCanvas(rootCanvas);
            }

            if (MapUnitOverlay.Instance == null && ProvinceLookup.Instance != null)
            {
                var uo = ProvinceLookup.Instance.gameObject.AddComponent<MapUnitOverlay>();
                uo.Initialize(null, null, assetBank);
            }
            else if (MapUnitOverlay.Instance != null)
            {
                MapUnitOverlay.Instance.Initialize(null, null, assetBank);
            }

            if (MapModeRenderer.Instance != null)
                MapModeRenderer.Instance.EnsureAssetBank(assetBank);

            if (TacticalClashUI.Instance == null && rootCanvas != null)
            {
                var tc = rootCanvas.gameObject.AddComponent<TacticalClashUI>();
                tc.AssignReferences(rootCanvas, assetBank);
            }
            else if (TacticalClashUI.Instance != null)
            {
                TacticalClashUI.Instance.AssignReferences(rootCanvas, assetBank);
            }
        }

        private void BuildCountrySelectionUI()
        {
            _countrySelectRoot = new GameObject("CountrySelectionOverlay", typeof(RectTransform)).GetComponent<RectTransform>();
            _countrySelectRoot.SetParent(rootCanvas.transform, false);
            UIBuilderHelper.StretchFill(_countrySelectRoot);

            _selectionBackdrop = UIBuilderHelper.CreatePanel(_countrySelectRoot, "SelectionBackdrop", new Color(0.10f, 0.09f, 0.08f, 0.78f), false);
            UIBuilderHelper.StretchFill(_selectionBackdrop);

            var leftPanel = UIBuilderHelper.CreatePanel(_countrySelectRoot, "CountryListPanel", UIBuilderHelper.ParchmentBg);
            leftPanel.anchorMin = new Vector2(0f, 0.04f);
            leftPanel.anchorMax = new Vector2(0f, 0.96f);
            leftPanel.pivot = new Vector2(0f, 0.5f);
            leftPanel.anchoredPosition = new Vector2(20f, 0f);
            leftPanel.sizeDelta = new Vector2(340f, 0f);

            var hdr = UIBuilderHelper.CreateText(leftPanel, "Header", "SELECT A 1914 NATION\n(Pilih dari daftar atau peta)",
                17f, UIBuilderHelper.InkDark, FontStyles.Bold, TextAlignmentOptions.Center);
            hdr.rectTransform.anchorMin = new Vector2(0f, 0.90f);
            hdr.rectTransform.anchorMax = new Vector2(1f, 0.99f);
            hdr.rectTransform.offsetMin = new Vector2(8f, 0f);
            hdr.rectTransform.offsetMax = new Vector2(-8f, -6f);

            var scrollRt = UIBuilderHelper.CreateScrollView(leftPanel, "CountriesScroll", out _countryListContent);
            scrollRt.anchorMin = new Vector2(0f, 0.09f);
            scrollRt.anchorMax = new Vector2(1f, 0.89f);
            scrollRt.offsetMin = new Vector2(10f, 6f);
            scrollRt.offsetMax = new Vector2(-10f, -4f);

            var backBtn = UIBuilderHelper.CreateButton(leftPanel, "BackMainMenuBtn", "MAIN MENU",
                UIBuilderHelper.ParchmentDark, UIBuilderHelper.InkDark, () => SceneManager.LoadScene("MainMenu"), 15f);
            backBtn.GetComponent<RectTransform>().anchorMin = new Vector2(0f, 0.01f);
            backBtn.GetComponent<RectTransform>().anchorMax = new Vector2(1f, 0.08f);
            backBtn.GetComponent<RectTransform>().offsetMin = new Vector2(10f, 6f);
            backBtn.GetComponent<RectTransform>().offsetMax = new Vector2(-10f, -2f);

            _majorPowersPanel = UIBuilderHelper.CreatePanel(_countrySelectRoot, "MajorPowersShowcase", UIBuilderHelper.ParchmentBg);
            _majorPowersPanel.anchorMin = new Vector2(0.24f, 0.30f);
            _majorPowersPanel.anchorMax = new Vector2(0.97f, 0.94f);
            _majorPowersPanel.offsetMin = Vector2.zero;
            _majorPowersPanel.offsetMax = Vector2.zero;

            var mpTitle = UIBuilderHelper.CreateText(_majorPowersPanel, "ShowcaseTitle",
                "JULY 28, 1914: CHOOSE YOUR NATION", 24f, UIBuilderHelper.InkDark, FontStyles.Bold, TextAlignmentOptions.Center);
            mpTitle.rectTransform.anchorMin = new Vector2(0f, 0.86f);
            mpTitle.rectTransform.anchorMax = new Vector2(1f, 0.98f);
            mpTitle.rectTransform.offsetMin = new Vector2(16f, 0f);
            mpTitle.rectTransform.offsetMax = new Vector2(-16f, -6f);

            var gridGo = new GameObject("MajorPowersGrid", typeof(RectTransform), typeof(UnityEngine.UI.GridLayoutGroup));
            gridGo.transform.SetParent(_majorPowersPanel, false);
            var gridRt = gridGo.GetComponent<RectTransform>();
            gridRt.anchorMin = new Vector2(0.03f, 0.06f);
            gridRt.anchorMax = new Vector2(0.97f, 0.84f);
            gridRt.offsetMin = Vector2.zero;
            gridRt.offsetMax = Vector2.zero;

            var grid = gridGo.GetComponent<UnityEngine.UI.GridLayoutGroup>();
            grid.cellSize = new Vector2(215f, 175f);
            grid.spacing = new Vector2(14f, 14f);
            grid.constraint = UnityEngine.UI.GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = 5;
            grid.childAlignment = TextAnchor.MiddleCenter;

            string[] majors = { "GER", "AUH", "OTT", "RUS", "FRA", "ENG", "ITA", "USA", "JAP", "CHI" };
            var world = WorldStateManager.Instance;
            foreach (string mid in majors)
            {
                if (world == null || !world.Countries.TryGetValue(mid, out var mc)) continue;
                string capturedId = mid;
                var card = UIBuilderHelper.CreateButton(gridRt, $"MajorCard_{mid}", "",
                    UIBuilderHelper.ParchmentDark, UIBuilderHelper.InkDark, () => SelectCountry(capturedId), 14f);

                var cFlag = new GameObject("Ball", typeof(RectTransform), typeof(UnityEngine.UI.Image));
                cFlag.transform.SetParent(card.transform, false);
                var cImg = cFlag.GetComponent<UnityEngine.UI.Image>();
                cImg.sprite = assetBank != null ? assetBank.GetSprite(mc.ActiveFlagKey) : null;
                cImg.preserveAspect = true;
                cImg.raycastTarget = false;
                var cfRt = cFlag.GetComponent<RectTransform>();
                cfRt.anchorMin = new Vector2(0.15f, 0.30f);
                cfRt.anchorMax = new Vector2(0.85f, 0.92f);
                cfRt.offsetMin = Vector2.zero;
                cfRt.offsetMax = Vector2.zero;

                var cName = UIBuilderHelper.CreateText(card.transform, "Name", mc.DisplayName, 14f,
                    UIBuilderHelper.InkDark, FontStyles.Bold, TextAlignmentOptions.Center);
                cName.rectTransform.anchorMin = new Vector2(0.04f, 0.04f);
                cName.rectTransform.anchorMax = new Vector2(0.96f, 0.28f);
                cName.rectTransform.offsetMin = Vector2.zero;
                cName.rectTransform.offsetMax = Vector2.zero;
            }

            var preview = UIBuilderHelper.CreatePanel(_countrySelectRoot, "CountryPreviewPanel", UIBuilderHelper.ParchmentBg);
            preview.anchorMin = new Vector2(1f, 0f);
            preview.anchorMax = new Vector2(1f, 0f);
            preview.pivot = new Vector2(1f, 0f);
            preview.anchoredPosition = new Vector2(-24f, 20f);
            preview.sizeDelta = new Vector2(560f, 210f);

            var flagGo = new GameObject("SelectedCountryball", typeof(RectTransform), typeof(UnityEngine.UI.Image));
            flagGo.transform.SetParent(preview, false);
            _selectFlagImg = flagGo.GetComponent<UnityEngine.UI.Image>();
            _selectFlagImg.preserveAspect = true;
            _selectFlagImg.raycastTarget = false;
            var fRt = flagGo.GetComponent<RectTransform>();
            fRt.anchorMin = new Vector2(0f, 0.34f);
            fRt.anchorMax = new Vector2(0f, 0.94f);
            fRt.pivot = new Vector2(0f, 0.5f);
            fRt.anchoredPosition = new Vector2(16f, 0f);
            fRt.sizeDelta = new Vector2(118f, 0f);

            _selectNameText = UIBuilderHelper.CreateText(preview, "CountryName", "German Empire", 22f, UIBuilderHelper.InkDark, FontStyles.Bold);
            _selectNameText.rectTransform.anchorMin = new Vector2(0.26f, 0.74f);
            _selectNameText.rectTransform.anchorMax = new Vector2(0.97f, 0.95f);
            _selectNameText.rectTransform.offsetMin = Vector2.zero;
            _selectNameText.rectTransform.offsetMax = Vector2.zero;

            _selectDetailsText = UIBuilderHelper.CreateText(preview, "Details", "", 14f, UIBuilderHelper.InkMuted);
            _selectDetailsText.rectTransform.anchorMin = new Vector2(0.26f, 0.32f);
            _selectDetailsText.rectTransform.anchorMax = new Vector2(0.97f, 0.73f);
            _selectDetailsText.rectTransform.offsetMin = Vector2.zero;
            _selectDetailsText.rectTransform.offsetMax = Vector2.zero;

            _pickOnMapBtn = UIBuilderHelper.CreateButton(preview, "ToggleMapPickBtn", "PICK ON WORLD MAP",
                UIBuilderHelper.AccentBrass, UIBuilderHelper.InkDark, TogglePickOnMap, 15f);
            _pickOnMapBtn.GetComponent<RectTransform>().anchorMin = new Vector2(0.03f, 0.05f);
            _pickOnMapBtn.GetComponent<RectTransform>().anchorMax = new Vector2(0.45f, 0.28f);
            _pickOnMapBtn.GetComponent<RectTransform>().offsetMin = Vector2.zero;
            _pickOnMapBtn.GetComponent<RectTransform>().offsetMax = Vector2.zero;

            var playBtn = UIBuilderHelper.CreateButton(preview, "BeginCampaignBtn", "START 1914 CAMPAIGN",
                UIBuilderHelper.AccentCrimson, UIBuilderHelper.InkLight, OnBeginCampaignClicked, 17f);
            playBtn.GetComponent<RectTransform>().anchorMin = new Vector2(0.48f, 0.05f);
            playBtn.GetComponent<RectTransform>().anchorMax = new Vector2(0.97f, 0.28f);
            playBtn.GetComponent<RectTransform>().offsetMin = Vector2.zero;
            playBtn.GetComponent<RectTransform>().offsetMax = Vector2.zero;
        }

        private void TogglePickOnMap()
        {
            _isPickingOnMap = !_isPickingOnMap;
            _selectionBackdrop.gameObject.SetActive(!_isPickingOnMap);
            _majorPowersPanel.gameObject.SetActive(!_isPickingOnMap);
            var lbl = _pickOnMapBtn.GetComponentInChildren<TextMeshProUGUI>();
            if (lbl != null)
                lbl.text = _isPickingOnMap ? "SHOW MAJOR POWERS" : "PICK ON WORLD MAP";
        }

        private void BuildGameplayHUD()
        {
            _gameplayRoot = new GameObject("GameplayHUD", typeof(RectTransform)).GetComponent<RectTransform>();
            _gameplayRoot.SetParent(rootCanvas.transform, false);
            UIBuilderHelper.StretchFill(_gameplayRoot);

            var topBar = UIBuilderHelper.CreatePanel(_gameplayRoot, "TopBar", UIBuilderHelper.ParchmentBg);
            topBar.anchorMin = new Vector2(0f, 1f);
            topBar.anchorMax = new Vector2(1f, 1f);
            topBar.pivot = new Vector2(0.5f, 1f);
            topBar.sizeDelta = new Vector2(0f, 68f);

            var flagGo = new GameObject("PlayerFlag", typeof(RectTransform), typeof(UnityEngine.UI.Image));
            flagGo.transform.SetParent(topBar, false);
            _hudFlagImg = flagGo.GetComponent<UnityEngine.UI.Image>();
            _hudFlagImg.preserveAspect = true;
            _hudFlagImg.raycastTarget = false;
            var fRt = flagGo.GetComponent<RectTransform>();
            fRt.anchorMin = new Vector2(0f, 0.1f);
            fRt.anchorMax = new Vector2(0f, 0.9f);
            fRt.pivot = new Vector2(0f, 0.5f);
            fRt.anchoredPosition = new Vector2(12f, 0f);
            fRt.sizeDelta = new Vector2(54f, 0f);

            _hudCountryName = UIBuilderHelper.CreateText(topBar, "CountryName", "Germany", 17f, UIBuilderHelper.InkDark, FontStyles.Bold);
            _hudCountryName.enableAutoSizing = true;
            _hudCountryName.fontSizeMin = 11f;
            _hudCountryName.fontSizeMax = 17f;
            _hudCountryName.overflowMode = TextOverflowModes.Truncate;
            _hudCountryName.rectTransform.anchorMin = new Vector2(0f, 0f);
            _hudCountryName.rectTransform.anchorMax = new Vector2(0f, 1f);
            _hudCountryName.rectTransform.pivot = new Vector2(0f, 0.5f);
            _hudCountryName.rectTransform.anchoredPosition = new Vector2(72f, 0f);
            _hudCountryName.rectTransform.sizeDelta = new Vector2(170f, 0f);

            _hudTreasuryText = CreateIconStat(topBar, "TreasuryStat", "ui_icon_gold", "1800", 248f, 145f);
            _hudManpowerText = CreateIconStat(topBar, "ManpowerStat", "ui_icon_manpower", "45,000", 398f, 140f);

            _generalsBtn = CreateTopBarActionBtn(topBar, "GeneralsRosterBtn", "GENERALS", UIBuilderHelper.AccentBrass, UIBuilderHelper.InkDark, ToggleGeneralsModal, 545f, 118f);
            CreateTopBarActionBtn(topBar, "TechTreeBtn", "TECH TREE", UIBuilderHelper.AccentOlive, UIBuilderHelper.InkLight, () => WorldMapFeatureModals.Instance?.ToggleTechModal(), 669f, 102f);
            CreateTopBarActionBtn(topBar, "DiplomacyBtn", "DIPLOMACY", UIBuilderHelper.AccentCrimson, UIBuilderHelper.InkLight, () => WorldMapFeatureModals.Instance?.ToggleDiplomacyModal(), 777f, 112f);
            CreateTopBarActionBtn(topBar, "ObjectivesBtn", "OBJECTIVES", UIBuilderHelper.AccentBrass, UIBuilderHelper.InkDark, () => WorldMapFeatureModals.Instance?.ToggleObjectivesModal(), 895f, 114f);
            CreateTopBarActionBtn(topBar, "QuickSaveBtn", "SAVE", UIBuilderHelper.ParchmentDark, UIBuilderHelper.InkDark, OnQuickSaveClicked, 1015f, 68f);
            _muteBtn = CreateTopBarActionBtn(topBar, "MuteAudioBtn", "SFX ON", UIBuilderHelper.ParchmentDark, UIBuilderHelper.InkDark, OnToggleMuteClicked, 1089f, 76f);

            _statusBanner = UIBuilderHelper.CreatePanel(_gameplayRoot, "StatusBanner", UIBuilderHelper.ParchmentBg);
            _statusBanner.anchorMin = new Vector2(0.5f, 1f);
            _statusBanner.anchorMax = new Vector2(0.5f, 1f);
            _statusBanner.pivot = new Vector2(0.5f, 1f);
            _statusBanner.anchoredPosition = new Vector2(0f, -76f);
            _statusBanner.sizeDelta = new Vector2(720f, 40f);
            _statusBannerText = UIBuilderHelper.CreateText(_statusBanner, "Msg", "", 15f,
                UIBuilderHelper.InkDark, FontStyles.Bold, TextAlignmentOptions.Center);
            UIBuilderHelper.StretchFill(_statusBannerText.rectTransform, 8f);
            _statusBanner.gameObject.SetActive(false);

            _hudDateText = UIBuilderHelper.CreateText(topBar, "DateLabel", "28 Jul 1914", 16.5f, UIBuilderHelper.InkDark, FontStyles.Bold, TextAlignmentOptions.Right);
            _hudDateText.rectTransform.anchorMin = new Vector2(1f, 0.52f);
            _hudDateText.rectTransform.anchorMax = new Vector2(1f, 0.96f);
            _hudDateText.rectTransform.pivot = new Vector2(1f, 0.5f);
            _hudDateText.rectTransform.anchoredPosition = new Vector2(-246f, 0f);
            _hudDateText.rectTransform.sizeDelta = new Vector2(215f, 0f);

            _hudSpeedText = UIBuilderHelper.CreateText(topBar, "SpeedStatus", "PAUSED", 12.5f, UIBuilderHelper.AccentCrimson, FontStyles.Bold, TextAlignmentOptions.Right);
            _hudSpeedText.rectTransform.anchorMin = new Vector2(1f, 0.06f);
            _hudSpeedText.rectTransform.anchorMax = new Vector2(1f, 0.46f);
            _hudSpeedText.rectTransform.pivot = new Vector2(1f, 0.5f);
            _hudSpeedText.rectTransform.anchoredPosition = new Vector2(-246f, 0f);
            _hudSpeedText.rectTransform.sizeDelta = new Vector2(215f, 0f);

            string[] spdLabels = { "||", "1x", "2x", "3x", "4x", "5x" };
            for (int i = 0; i < spdLabels.Length; i++)
            {
                int lvl = i;
                var btn = UIBuilderHelper.CreateButton(topBar, $"Speed_{lvl}", spdLabels[i],
                    UIBuilderHelper.ParchmentDark, UIBuilderHelper.InkDark, () => GameClock.Instance?.SetSpeed(lvl), 14f);
                var bRt = btn.GetComponent<RectTransform>();
                bRt.anchorMin = new Vector2(1f, 0.16f);
                bRt.anchorMax = new Vector2(1f, 0.84f);
                bRt.pivot = new Vector2(1f, 0.5f);
                bRt.anchoredPosition = new Vector2(-14f - (5 - i) * 37f, 0f);
                bRt.sizeDelta = new Vector2(34f, 0f);
                _speedButtons.Add(btn);
            }

            var modeBar = UIBuilderHelper.CreatePanel(_gameplayRoot, "MapModeBar", UIBuilderHelper.ParchmentBg);
            modeBar.anchorMin = new Vector2(1f, 0f);
            modeBar.anchorMax = new Vector2(1f, 0f);
            modeBar.pivot = new Vector2(1f, 0f);
            modeBar.anchoredPosition = new Vector2(-18f, 18f);
            modeBar.sizeDelta = new Vector2(460f, 52f);

            var hlg = modeBar.gameObject.AddComponent<UnityEngine.UI.HorizontalLayoutGroup>();
            hlg.padding = new RectOffset(8, 8, 6, 6);
            hlg.spacing = 6f;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;

            AddMapModeButton(modeBar, "Political", MapMode.Political);
            AddMapModeButton(modeBar, "Terrain", MapMode.Terrain);
            AddMapModeButton(modeBar, "Diplomacy", MapMode.Diplomacy);
            AddMapModeButton(modeBar, "Supply", MapMode.LogisticsTrade);

            _provincePanel = UIBuilderHelper.CreatePanel(_gameplayRoot, "ProvinceInspector", UIBuilderHelper.ParchmentBg);
            _provincePanel.anchorMin = new Vector2(0f, 0f);
            _provincePanel.anchorMax = new Vector2(0f, 0f);
            _provincePanel.pivot = new Vector2(0f, 0f);
            _provincePanel.anchoredPosition = new Vector2(18f, 18f);
            _provincePanel.sizeDelta = new Vector2(460f, 330f);
            _provincePanel.gameObject.SetActive(false);

            var pFlagGo = new GameObject("ProvOwnerFlag", typeof(RectTransform), typeof(UnityEngine.UI.Image));
            pFlagGo.transform.SetParent(_provincePanel, false);
            _provOwnerFlag = pFlagGo.GetComponent<UnityEngine.UI.Image>();
            _provOwnerFlag.preserveAspect = true;
            _provOwnerFlag.raycastTarget = false;
            var pfRt = pFlagGo.GetComponent<RectTransform>();
            pfRt.anchorMin = new Vector2(0f, 0.78f);
            pfRt.anchorMax = new Vector2(0f, 0.96f);
            pfRt.pivot = new Vector2(0f, 0.5f);
            pfRt.anchoredPosition = new Vector2(12f, 0f);
            pfRt.sizeDelta = new Vector2(54f, 0f);

            _provTitleText = UIBuilderHelper.CreateText(_provincePanel, "ProvTitle", "", 18f, UIBuilderHelper.InkDark, FontStyles.Bold);
            _provTitleText.rectTransform.anchorMin = new Vector2(0.16f, 0.78f);
            _provTitleText.rectTransform.anchorMax = new Vector2(0.88f, 0.96f);
            _provTitleText.rectTransform.offsetMin = Vector2.zero;
            _provTitleText.rectTransform.offsetMax = Vector2.zero;

            var closeProvBtn = UIBuilderHelper.CreateButton(_provincePanel, "CloseProvBtn", "X",
                UIBuilderHelper.ParchmentDark, UIBuilderHelper.InkDark, () =>
                {
                    MapUnitOverlay.Instance?.CancelTargeting();
                    ProvinceLookup.Instance?.DeselectProvince();
                }, 13f);
            var cpRt = closeProvBtn.GetComponent<RectTransform>();
            cpRt.anchorMin = new Vector2(1f, 1f);
            cpRt.anchorMax = new Vector2(1f, 1f);
            cpRt.pivot = new Vector2(1f, 1f);
            cpRt.anchoredPosition = new Vector2(-8f, -8f);
            cpRt.sizeDelta = new Vector2(28f, 28f);

            _provDetailsText = UIBuilderHelper.CreateText(_provincePanel, "ProvDetails", "", 13f, UIBuilderHelper.InkMuted);
            _provDetailsText.enableAutoSizing = true;
            _provDetailsText.fontSizeMin = 9.5f;
            _provDetailsText.fontSizeMax = 13f;
            _provDetailsText.rectTransform.anchorMin = new Vector2(0.04f, 0.37f);
            _provDetailsText.rectTransform.anchorMax = new Vector2(0.96f, 0.76f);
            _provDetailsText.rectTransform.offsetMin = Vector2.zero;
            _provDetailsText.rectTransform.offsetMax = Vector2.zero;

            _provOwnRow1 = CreateActionRow(_provincePanel, "OwnRecruitRow", 0.20f, 0.34f);
            _recruitButtons.Clear();
            AddRecruitBtn(_provOwnRow1, "+2k Inf (90g)", UnitCategory.Infantry);
            AddRecruitBtn(_provOwnRow1, "+1k Cav (110g)", UnitCategory.Cavalry);
            AddRecruitBtn(_provOwnRow1, "+500 Art (150g)", UnitCategory.Artillery);
            AddRecruitBtn(_provOwnRow1, "+200 Tank (240g)", UnitCategory.Tank);

            _provOwnRow2 = CreateActionRow(_provincePanel, "OwnOpsRow", 0.04f, 0.18f);
            _moveAttackBtn = UIBuilderHelper.CreateButton(_provOwnRow2, "MoveAttackBtn", "MOVE / ATK",
                UIBuilderHelper.AccentOlive, UIBuilderHelper.InkLight, OnMoveAttackClicked, 12f);
            _fortifyBtn = UIBuilderHelper.CreateButton(_provOwnRow2, "FortifyBtn", "FORTIFY",
                UIBuilderHelper.AccentCrimson, UIBuilderHelper.InkLight, OnFortifyClicked, 12f);
            var assignGenBtn = UIBuilderHelper.CreateButton(_provOwnRow2, "AssignGenBtn", "GENERAL",
                UIBuilderHelper.AccentBrass, UIBuilderHelper.InkDark, () => OpenGeneralsModalForSelected(), 12f);
            _suppressBtn = UIBuilderHelper.CreateButton(_provOwnRow2, "SuppressBtn", "ORDER (-80g)",
                UIBuilderHelper.ParchmentDark, UIBuilderHelper.InkDark, OnSuppressUnrestClicked, 11.5f);
            EnableButtonAutoSize(_moveAttackBtn, 9f, 12f);
            EnableButtonAutoSize(_fortifyBtn, 9f, 12f);
            EnableButtonAutoSize(assignGenBtn, 9f, 12f);
            EnableButtonAutoSize(_suppressBtn, 9f, 11.5f);

            _provForeignRow = CreateActionRow(_provincePanel, "ForeignOpsRow", 0.06f, 0.24f);
            _declareWarBtn = UIBuilderHelper.CreateButton(_provForeignRow, "DeclareWarBtn", "DECLARE WAR",
                UIBuilderHelper.AccentCrimson, UIBuilderHelper.InkLight, OnDeclareWarClicked, 12.5f);
            _attackForeignBtn = UIBuilderHelper.CreateButton(_provForeignRow, "AttackForeignBtn", "ATTACK",
                UIBuilderHelper.AccentCrimson, UIBuilderHelper.InkLight, OnAttackForeignProvinceClicked, 12.5f);
            _scoutBtn = UIBuilderHelper.CreateButton(_provForeignRow, "ScoutBtn", "SCOUT (-40g)",
                UIBuilderHelper.AccentOlive, UIBuilderHelper.InkLight, OnScoutProvinceClicked, 12f);
            _blockadeBtn = UIBuilderHelper.CreateButton(_provForeignRow, "BlockadeBtn", "BLOCKADE (-90g)",
                UIBuilderHelper.AccentBrass, UIBuilderHelper.InkDark, OnBlockadeClicked, 11.5f);
            EnableButtonAutoSize(_declareWarBtn, 9f, 12.5f);
            EnableButtonAutoSize(_attackForeignBtn, 9f, 12.5f);
            EnableButtonAutoSize(_scoutBtn, 9f, 12f);
            EnableButtonAutoSize(_blockadeBtn, 9f, 11.5f);
        }

        private RectTransform CreateActionRow(Transform parent, string name, float yMin, float yMax)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(UnityEngine.UI.HorizontalLayoutGroup));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.03f, yMin);
            rt.anchorMax = new Vector2(0.97f, yMax);
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            var hlg = go.GetComponent<UnityEngine.UI.HorizontalLayoutGroup>();
            hlg.spacing = 6f;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            return rt;
        }

        private void AddRecruitBtn(Transform parent, string label, UnitCategory category)
        {
            var btn = UIBuilderHelper.CreateButton(parent, $"Recruit_{category}", label,
                UIBuilderHelper.ParchmentDark, UIBuilderHelper.InkDark, () => OnRecruitClicked(category), 12f);
            EnableButtonAutoSize(btn, 9f, 12f);
            _recruitButtons.Add(btn);
        }

        private static UnityEngine.UI.Button CreateTopBarActionBtn(Transform parent, string name, string label, Color bg, Color fg,
            System.Action onClick, float xPos, float width)
        {
            var btn = UIBuilderHelper.CreateButton(parent, name, label, bg, fg, onClick, 13f);
            EnableButtonAutoSize(btn, 9.5f, 13f);
            var rt = btn.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0f, 0.16f);
            rt.anchorMax = new Vector2(0f, 0.84f);
            rt.pivot = new Vector2(0f, 0.5f);
            rt.anchoredPosition = new Vector2(xPos, 0f);
            rt.sizeDelta = new Vector2(width, 0f);
            return btn;
        }

        private static void EnableButtonAutoSize(UnityEngine.UI.Button btn, float minSize, float maxSize)
        {
            if (btn == null) return;
            var lbl = btn.GetComponentInChildren<TextMeshProUGUI>();
            if (lbl != null)
            {
                lbl.enableAutoSizing = true;
                lbl.fontSizeMin = minSize;
                lbl.fontSizeMax = maxSize;
            }
        }

        private TextMeshProUGUI CreateIconStat(Transform parent, string name, string iconKey, string initialVal, float xOffset, float width)
        {
            var container = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            container.SetParent(parent, false);
            container.anchorMin = new Vector2(0f, 0.15f);
            container.anchorMax = new Vector2(0f, 0.85f);
            container.pivot = new Vector2(0f, 0.5f);
            container.anchoredPosition = new Vector2(xOffset, 0f);
            container.sizeDelta = new Vector2(width, 0f);

            var iconGo = new GameObject("Icon", typeof(RectTransform), typeof(UnityEngine.UI.Image));
            iconGo.transform.SetParent(container, false);
            var iconImg = iconGo.GetComponent<UnityEngine.UI.Image>();
            iconImg.sprite = assetBank != null ? assetBank.GetSprite(iconKey) : null;
            iconImg.preserveAspect = true;
            iconImg.raycastTarget = false;
            var iRt = iconGo.GetComponent<RectTransform>();
            iRt.anchorMin = new Vector2(0f, 0.1f);
            iRt.anchorMax = new Vector2(0f, 0.9f);
            iRt.pivot = new Vector2(0f, 0.5f);
            iRt.sizeDelta = new Vector2(32f, 0f);

            var txt = UIBuilderHelper.CreateText(container, "Value", initialVal, 17f, UIBuilderHelper.InkDark, FontStyles.Bold);
            txt.rectTransform.anchorMin = new Vector2(0f, 0f);
            txt.rectTransform.anchorMax = new Vector2(1f, 1f);
            txt.rectTransform.offsetMin = new Vector2(38f, 0f);
            txt.rectTransform.offsetMax = Vector2.zero;
            return txt;
        }

        private void AddMapModeButton(Transform parent, string label, MapMode mode)
        {
            var btn = UIBuilderHelper.CreateButton(parent, $"Mode_{mode}", label,
                UIBuilderHelper.ParchmentDark, UIBuilderHelper.InkDark, () =>
                {
                    MapModeRenderer.Instance?.SetMapMode(mode);
                    RefreshMapModeButtons();
                }, 13f);
            _mapModeButtons.Add(btn);
        }

        private void PopulateCountryList()
        {
            var world = WorldStateManager.Instance;
            if (world == null || _countryListContent == null) return;

            for (int i = _countryListContent.childCount - 1; i >= 0; i--)
                Destroy(_countryListContent.GetChild(i).gameObject);
            _countryButtons.Clear();

            foreach (var c in world.Countries.Values)
            {
                if (!c.Data.is_playable) continue;
                string cid = c.Data.id;

                var row = UIBuilderHelper.CreateButton(_countryListContent, $"Pick_{cid}", $"   {c.DisplayName}",
                    UIBuilderHelper.ParchmentDark, UIBuilderHelper.InkDark, () => SelectCountry(cid), 15f);
                row.gameObject.AddComponent<UnityEngine.UI.LayoutElement>().preferredHeight = 44f;
                _countryButtons[cid] = row;

                var lbl = row.GetComponentInChildren<TextMeshProUGUI>();
                if (lbl != null)
                {
                    lbl.alignment = TextAlignmentOptions.MidlineLeft;
                    lbl.rectTransform.offsetMin = new Vector2(44f, 0f);
                }

                var iconGo = new GameObject("Flag", typeof(RectTransform), typeof(UnityEngine.UI.Image));
                iconGo.transform.SetParent(row.transform, false);
                var img = iconGo.GetComponent<UnityEngine.UI.Image>();
                img.sprite = assetBank != null ? assetBank.GetSprite(c.ActiveFlagKey) : null;
                img.preserveAspect = true;
                img.raycastTarget = false;
                var iRt = iconGo.GetComponent<RectTransform>();
                iRt.anchorMin = new Vector2(0f, 0.1f);
                iRt.anchorMax = new Vector2(0f, 0.9f);
                iRt.pivot = new Vector2(0f, 0.5f);
                iRt.anchoredPosition = new Vector2(8f, 0f);
                iRt.sizeDelta = new Vector2(32f, 0f);
            }
            HighlightSelectedCountryButton();
        }

        private void SelectCountry(string countryId)
        {
            if (GameSessionContext.Instance == null || WorldStateManager.Instance == null) return;
            GameSessionContext.Instance.PlayerCountryId = countryId;

            if (WorldStateManager.Instance.Countries.TryGetValue(countryId, out var c) &&
                WorldStateManager.Instance.Provinces.TryGetValue(c.Data.capital_province_id, out var cap) &&
                ProvinceLookup.Instance != null)
            {
                ProvinceLookup.Instance.SelectProvinceById(c.Data.capital_province_id);
                var cam = FindAnyObjectByType<MapCameraController>();
                cam?.FocusOnWorldPoint(ProvinceLookup.Instance.PixelCenterToWorld(cap.Data.center_px), 4.0f);
            }

            UnityEngine.EventSystems.EventSystem.current?.SetSelectedGameObject(null);
            MapModeRenderer.Instance?.RefreshMapVisuals();
            RefreshCountryPreview();
            HighlightSelectedCountryButton();
        }

        private void HandleProvinceSelected(ProvinceRuntimeState prov)
        {
            if (GameSessionContext.Instance != null && !GameSessionContext.Instance.CampaignStarted)
            {
                if (prov != null)
                {
                    GameSessionContext.Instance.PlayerCountryId = prov.OwnerCountryId;
                    RefreshCountryPreview();
                    HighlightSelectedCountryButton();
                }
                return;
            }

            if (MapUnitOverlay.Instance != null && MapUnitOverlay.Instance.IsTargeting)
            {
                HandleTargetingClick(prov);
                return;
            }

            UpdateProvinceInspector(prov);
        }

        private void HandleTargetingClick(ProvinceRuntimeState target)
        {
            var source = MapUnitOverlay.Instance.TargetingSource;
            MapUnitOverlay.Instance.CancelTargeting();
            if (source == null || target == null || target == source)
            {
                UpdateProvinceInspector(target);
                return;
            }

            string playerId = GameSessionContext.Instance != null ? GameSessionContext.Instance.PlayerCountryId : "GER";
            string reachErr = "Target unreachable.";
            if (ArmyManager.Instance == null || !ArmyManager.Instance.CanReachProvince(source, target, out _, out reachErr))
            {
                ShowStatusToast(reachErr);
                UpdateProvinceInspector(target);
                return;
            }

            if (target.OwnerCountryId == playerId)
            {
                int moveAmt = Mathf.Max(100, Mathf.RoundToInt(source.Troops * 0.65f));
                ArmyManager.Instance.MoveFriendlyTroops(source.Data.id, target.Data.id, moveAmt);
                UpdateProvinceInspector(target);
            }
            else if (ArmyManager.Instance.IsHostileTarget(playerId, target))
            {
                OpenBattleChoiceModal(source, target);
                UpdateProvinceInspector(target);
            }
            else
            {
                string ownerName = WorldStateManager.Instance.Countries.TryGetValue(target.OwnerCountryId, out var c)
                    ? c.DisplayName : target.OwnerCountryId;
                ShowStatusToast($"Not at war with {ownerName}. Select this province and click DECLARE WAR first.");
                UpdateProvinceInspector(target);
            }
        }

        private void HighlightSelectedCountryButton()
        {
            string selectedId = GameSessionContext.Instance != null ? GameSessionContext.Instance.PlayerCountryId : "GER";
            foreach (var kv in _countryButtons)
            {
                if (kv.Value == null) continue;
                var img = kv.Value.GetComponent<UnityEngine.UI.Image>();
                if (img != null)
                    img.color = kv.Key == selectedId ? UIBuilderHelper.AccentBrass : UIBuilderHelper.ParchmentDark;
            }
        }

        private void UpdateProvinceInspector(ProvinceRuntimeState prov)
        {
            if (_provincePanel == null) return;
            if (prov == null)
            {
                _provincePanel.gameObject.SetActive(false);
                return;
            }
            _provincePanel.gameObject.SetActive(true);

            var world = WorldStateManager.Instance;
            world.Countries.TryGetValue(prov.OwnerCountryId, out var owner);
            string playerId = GameSessionContext.Instance != null ? GameSessionContext.Instance.PlayerCountryId : "GER";
            bool isOwn = prov.OwnerCountryId == playerId;
            bool isAtWar = world.Countries.TryGetValue(playerId, out var playerState) && playerState.AtWarWith.Contains(prov.OwnerCountryId);

            _provOwnerFlag.sprite = assetBank != null && owner != null ? assetBank.GetSprite(owner.ActiveFlagKey) : null;
            string ownerLabel = world.GetFormattedCountryName(prov.OwnerCountryId);
            _provTitleText.text = $"{prov.Data.name}\n<size=12>({ownerLabel})</size>";

            string supplyTxt = prov.IsNavalBlockaded
                ? "<color=#9E2A2B>NAVAL BLOCKADE</color>"
                : prov.IsSupplyBlocked ? "<color=#9E2A2B>SUPPLY BLOCKED</color>" : "<color=#2D6A4F>Supplied</color>";

            int orderDelta = PublicOrderManager.Instance != null && owner != null
                ? PublicOrderManager.Instance.CalculateMonthlyDelta(prov, owner) : 0;
            GeneralRuntimeState gen = GeneralManager.Instance?.GetGeneralInProvince(prov.Data.id);
            string ltName = !string.IsNullOrEmpty(prov.GarrisonCommander) ? prov.GarrisonCommander : "Lieutenant";
            string cmdLine = gen != null
                ? $"<b>{gen.Name}</b> ({gen.Specialty})  |  Garrison: {ltName}"
                : $"<b>{ltName}</b> (Garrison Leader)";

            string trenchTxt = WorldStateManager.GetTrenchLabel(prov.TrenchLevel);
            var capBuff = NationalBuffDatabase.GetByCapitalProvince(prov.Data.id);
            string buffLine = capBuff != null ? $"\n<color=#2D6A4F><b>Capital Buff:</b> {capBuff.Title} ({capBuff.Description})</color>" : string.Empty;
            bool scouted = world.IsProvinceScouted(prov, playerId);
            string garrisonLine = scouted
                ? $"Garrison: <b>{prov.Troops:N0}</b>  (Inf {prov.InfantryCount} / Cav {prov.CavalryCount} / Art {prov.ArtilleryCount} / Tank {prov.TankCount})"
                : "Garrison: <b>???</b>  <i>(Click SCOUT to reveal enemy forces)</i>";
            var defs = new List<string>();
            if (prov.HasArtilleryBattery) defs.Add("ArtBattery");
            if (prov.HasCoastalFortress) defs.Add("CoastalFort");
            if (prov.HasObservationBalloon) defs.Add("Balloon");
            if (prov.HasFieldHospital) defs.Add("Hospital");
            string defTxt = defs.Count > 0 ? $"  |  Def: <b>{string.Join(", ", defs)}</b>" : string.Empty;

            _provDetailsText.text =
                $"Terrain: {prov.Data.terrain}  |  Eco: {prov.Data.economy} (Lv {prov.EconomyLevel})  |  Trench: <b>{trenchTxt}</b>{defTxt}\n" +
                $"{garrisonLine}\n" +
                $"Public Order: <b>{prov.PublicOrder:+0;-0;0}</b> ({orderDelta:+0;-0;0}/mo)  |  Supply: {supplyTxt}\n" +
                $"Cmd: {cmdLine}{buffLine}";

            _provOwnRow1.gameObject.SetActive(isOwn);
            _provOwnRow2.gameObject.SetActive(isOwn);
            _provForeignRow.gameObject.SetActive(!isOwn);

            if (isOwn && ArmyManager.Instance != null)
            {
                UnitCategory[] cats = { UnitCategory.Infantry, UnitCategory.Cavalry, UnitCategory.Artillery, UnitCategory.Tank };
                for (int i = 0; i < _recruitButtons.Count && i < cats.Length; i++)
                {
                    bool can = ArmyManager.Instance.CanRecruit(playerId, prov, cats[i], out _);
                    var img = _recruitButtons[i].GetComponent<UnityEngine.UI.Image>();
                    if (img != null)
                        img.color = can ? UIBuilderHelper.ParchmentDark : new Color(0.72f, 0.68f, 0.60f, 0.7f);
                }

                bool canSup = PublicOrderManager.Instance != null && PublicOrderManager.Instance.CanSuppressUnrest(playerId, prov, out _);
                var sImg = _suppressBtn.GetComponent<UnityEngine.UI.Image>();
                if (sImg != null)
                    sImg.color = canSup ? UIBuilderHelper.ParchmentDark : new Color(0.72f, 0.68f, 0.60f, 0.7f);

                bool isTargetingThis = MapUnitOverlay.Instance != null && MapUnitOverlay.Instance.TargetingSource == prov;
                var mLbl = _moveAttackBtn.GetComponentInChildren<TextMeshProUGUI>();
                if (mLbl != null)
                    mLbl.text = isTargetingThis ? "CANCEL TARGET" : "MOVE / ATTACK";
            }
            else if (!isOwn)
            {
                _declareWarBtn.gameObject.SetActive(!isAtWar);
                _attackForeignBtn.gameObject.SetActive(isAtWar);
                if (_scoutBtn != null)
                {
                    bool alreadyScouted = world.IsProvinceScouted(prov, playerId);
                    _scoutBtn.gameObject.SetActive(!alreadyScouted);
                    int chance = world.CalculateScoutChance(playerId, prov);
                    var sLbl = _scoutBtn.GetComponentInChildren<TextMeshProUGUI>();
                    if (sLbl != null) sLbl.text = $"SCOUT {chance}% (-40g)";
                }
                _blockadeBtn.gameObject.SetActive(isAtWar && prov.HasPort);
            }
        }

        private void OnBeginCampaignClicked()
        {
            if (GameSessionContext.Instance != null)
            {
                GameSessionContext.Instance.IsCountrySelected = true;
                GameSessionContext.Instance.CampaignStarted = true;
            }
            UpdateSelectionModeVisibility();
            RefreshAllUI();
            MapUnitOverlay.Instance?.RefreshUnitMarkers();
            WorldMapFeatureModals.Instance?.ShowNewGameTutorial();
        }

        private void UpdateSelectionModeVisibility()
        {
            bool started = GameSessionContext.Instance != null && GameSessionContext.Instance.CampaignStarted;
            _countrySelectRoot.gameObject.SetActive(!started);
            _gameplayRoot.gameObject.SetActive(started);
        }

        private void RefreshAllUI()
        {
            RefreshCountryPreview();
            RefreshTopBar();
            RefreshMapModeButtons();
            if (_generalsModal != null && _generalsModal.gameObject.activeSelf)
                RefreshGeneralsModal();
            if (ProvinceLookup.Instance != null && ProvinceLookup.Instance.SelectedProvince != null)
                UpdateProvinceInspector(ProvinceLookup.Instance.SelectedProvince);
        }

        private void RefreshCountryPreview()
        {
            var world = WorldStateManager.Instance;
            if (world == null || GameSessionContext.Instance == null) return;
            if (!world.Countries.TryGetValue(GameSessionContext.Instance.PlayerCountryId, out var c)) return;

            _selectFlagImg.sprite = assetBank != null ? assetBank.GetSprite(c.ActiveFlagKey) : null;
            _selectNameText.text = c.DisplayName;
            int provCount = world.GetOwnedProvinces(c.Data.id).Count;
            var natBuff = NationalBuffDatabase.GetByCountryId(c.Data.id);
            string buffTxt = natBuff != null ? $"\n<color=#2D6A4F><b>Special Buff:</b> {natBuff.Title} ({natBuff.Description})</color>" : string.Empty;
            _selectDetailsText.text =
                $"Government: {c.Data.government}  |  Faction: {c.Data.faction}\n" +
                $"Regions: {provCount}  |  Treasury: {c.Treasury:N0}  |  Manpower: {c.Manpower:N0}\n" +
                $"Allies: {c.AlliedWith.Count}  |  Active Wars: {c.AtWarWith.Count}{buffTxt}";
        }

        private void RefreshTopBar()
        {
            var world = WorldStateManager.Instance;
            if (world == null || GameSessionContext.Instance == null) return;
            if (!world.Countries.TryGetValue(GameSessionContext.Instance.PlayerCountryId, out var c)) return;

            _hudFlagImg.sprite = assetBank != null ? assetBank.GetSprite(c.ActiveFlagKey) : null;
            _hudCountryName.text = c.DisplayName;
            _hudTreasuryText.text = $"{c.Treasury:N0} (+{c.LastMonthlyIncome})";
            _hudManpowerText.text = $"{c.Manpower:N0}";

            if (_generalsBtn != null && GeneralManager.Instance != null)
            {
                int count = GeneralManager.Instance.GetGeneralsForCountry(c.Data.id).Count;
                var lbl = _generalsBtn.GetComponentInChildren<TextMeshProUGUI>();
                if (lbl != null) lbl.text = $"GENERALS ({count})";
            }

            if (GameClock.Instance != null)
            {
                HandleDayChanged(GameClock.Instance.CurrentDate);
                HandleSpeedChanged(GameClock.Instance.SpeedLevel);
            }
        }

        private void HandleDayChanged(DateTime date)
        {
            if (_hudDateText != null)
                _hudDateText.text = date.ToString("dd MMM yyyy");
        }

        private void HandleSpeedChanged(int speed)
        {
            if (_hudSpeedText != null)
                _hudSpeedText.text = speed == 0 ? "PAUSED" : $"SPEED {speed}x";

            for (int i = 0; i < _speedButtons.Count; i++)
            {
                var img = _speedButtons[i].GetComponent<UnityEngine.UI.Image>();
                if (img != null)
                    img.color = (i == speed) ? UIBuilderHelper.AccentBrass : UIBuilderHelper.ParchmentDark;
            }
        }

        private void RefreshMapModeButtons()
        {
            if (MapModeRenderer.Instance == null) return;
            var current = MapModeRenderer.Instance.CurrentMode;
            for (int i = 0; i < _mapModeButtons.Count; i++)
            {
                var img = _mapModeButtons[i].GetComponent<UnityEngine.UI.Image>();
                if (img != null)
                    img.color = ((int)current == i) ? UIBuilderHelper.AccentBrass : UIBuilderHelper.ParchmentDark;
            }
        }

        private void OnRecruitClicked(UnitCategory unit)
        {
            var prov = ProvinceLookup.Instance?.SelectedProvince;
            string playerId = GameSessionContext.Instance != null ? GameSessionContext.Instance.PlayerCountryId : "GER";
            if (prov != null)
                ArmyManager.Instance?.RecruitUnit(playerId, prov.Data.id, unit);
        }

        private void OnMoveAttackClicked()
        {
            var prov = ProvinceLookup.Instance?.SelectedProvince;
            if (prov == null || MapUnitOverlay.Instance == null) return;

            if (MapUnitOverlay.Instance.TargetingSource == prov)
            {
                MapUnitOverlay.Instance.CancelTargeting();
                UpdateProvinceInspector(prov);
                return;
            }

            if (prov.Troops <= 100)
            {
                ShowStatusToast("Need more than 100 troops in province to march or attack.");
                return;
            }

            MapUnitOverlay.Instance.BeginTargetingFrom(prov);
            ShowStatusToast($"Targeting from {prov.Data.name}: Click an adjacent green/red region on map (ESC to cancel).");
            UpdateProvinceInspector(prov);
        }

        private void OnSuppressUnrestClicked()
        {
            var prov = ProvinceLookup.Instance?.SelectedProvince;
            string playerId = GameSessionContext.Instance != null ? GameSessionContext.Instance.PlayerCountryId : "GER";
            if (prov == null || PublicOrderManager.Instance == null) return;

            if (!PublicOrderManager.Instance.CanSuppressUnrest(playerId, prov, out string err))
            {
                ShowStatusToast(err);
                return;
            }

            if (PublicOrderManager.Instance.SuppressUnrest(playerId, prov.Data.id))
                ShowStatusToast($"Order restored (+{PublicOrderManager.SuppressOrderBoost}) in {prov.Data.name}.");
        }

        private void OnFortifyClicked()
        {
            var prov = ProvinceLookup.Instance?.SelectedProvince;
            if (prov == null) return;
            WorldMapFeatureModals.Instance?.OpenFortifyModal(prov);
        }

        private void OnQuickSaveClicked()
        {
            if (CampaignSaveManager.Instance == null) return;
            CampaignSaveManager.Instance.SaveCampaign(CampaignSaveManager.QuickSavePath, out string msg);
            AudioManager.Instance?.PlaySfx("sfx_stamp");
            ShowStatusToast(msg);
        }

        private void OnToggleMuteClicked()
        {
            if (AudioManager.Instance == null) return;
            AudioManager.Instance.ToggleMute();
            var lbl = _muteBtn != null ? _muteBtn.GetComponentInChildren<TextMeshProUGUI>() : null;
            if (lbl != null) lbl.text = AudioManager.Instance.IsMuted ? "MUTED" : "SFX ON";
        }

        public void ShowExternalToast(string message) => ShowStatusToast(message);

        private void OnDeclareWarClicked()
        {
            var prov = ProvinceLookup.Instance?.SelectedProvince;
            string playerId = GameSessionContext.Instance != null ? GameSessionContext.Instance.PlayerCountryId : "GER";
            if (prov == null || WorldStateManager.Instance == null) return;

            if (WorldStateManager.Instance.DeclareWar(playerId, prov.OwnerCountryId))
            {
                string foeName = WorldStateManager.Instance.Countries.TryGetValue(prov.OwnerCountryId, out var c)
                    ? c.DisplayName : prov.OwnerCountryId;
                ShowStatusToast($"WAR DECLARED on {foeName}!");
            }
        }

        private void OnAttackForeignProvinceClicked()
        {
            var target = ProvinceLookup.Instance?.SelectedProvince;
            string playerId = GameSessionContext.Instance != null ? GameSessionContext.Instance.PlayerCountryId : "GER";
            if (target == null || WorldStateManager.Instance == null || ArmyManager.Instance == null) return;

            ProvinceRuntimeState bestSource = null;
            foreach (var p in WorldStateManager.Instance.GetOwnedProvinces(playerId))
            {
                if (p.Troops <= 150) continue;
                if (ArmyManager.Instance.CanReachProvince(p, target, out _, out _))
                {
                    if (bestSource == null || p.Troops > bestSource.Troops)
                        bestSource = p;
                }
            }

            if (bestSource == null)
            {
                ShowStatusToast("No adjacent friendly province with >150 troops can reach this target.");
                return;
            }

            OpenBattleChoiceModal(bestSource, target);
        }

        private void OnBlockadeClicked()
        {
            var target = ProvinceLookup.Instance?.SelectedProvince;
            string playerId = GameSessionContext.Instance != null ? GameSessionContext.Instance.PlayerCountryId : "GER";
            if (target != null)
                ArmyManager.Instance?.DeployNavalBlockade(playerId, target.Data.id);
        }

        private void OnScoutProvinceClicked()
        {
            var target = ProvinceLookup.Instance?.SelectedProvince;
            string playerId = GameSessionContext.Instance != null ? GameSessionContext.Instance.PlayerCountryId : "GER";
            if (target == null || WorldStateManager.Instance == null) return;
            WorldStateManager.Instance.ScoutProvince(playerId, target.Data.id, out string msg);
            ShowStatusToast(msg, 5f);
        }

        private void BuildGeneralsModal()
        {
            _generalsModal = UIBuilderHelper.CreatePanel(_gameplayRoot, "GeneralsModal", UIBuilderHelper.ParchmentBg);
            _generalsModal.anchorMin = new Vector2(0.24f, 0.14f);
            _generalsModal.anchorMax = new Vector2(0.76f, 0.86f);
            _generalsModal.offsetMin = Vector2.zero;
            _generalsModal.offsetMax = Vector2.zero;
            _generalsModal.gameObject.SetActive(false);

            _generalsHeaderText = UIBuilderHelper.CreateText(_generalsModal, "Title", "HIGH COMMAND & GENERALS",
                20f, UIBuilderHelper.InkDark, FontStyles.Bold, TextAlignmentOptions.Left);
            _generalsHeaderText.rectTransform.anchorMin = new Vector2(0.03f, 0.88f);
            _generalsHeaderText.rectTransform.anchorMax = new Vector2(0.85f, 0.98f);
            _generalsHeaderText.rectTransform.offsetMin = Vector2.zero;
            _generalsHeaderText.rectTransform.offsetMax = Vector2.zero;

            var closeBtn = UIBuilderHelper.CreateButton(_generalsModal, "CloseGenBtn", "CLOSE",
                UIBuilderHelper.AccentCrimson, UIBuilderHelper.InkLight, () => _generalsModal.gameObject.SetActive(false), 14f);
            var cbRt = closeBtn.GetComponent<RectTransform>();
            cbRt.anchorMin = new Vector2(0.84f, 0.89f);
            cbRt.anchorMax = new Vector2(0.97f, 0.97f);
            cbRt.offsetMin = Vector2.zero;
            cbRt.offsetMax = Vector2.zero;

            var scrollRt = UIBuilderHelper.CreateScrollView(_generalsModal, "GeneralsScroll", out _generalsListContent);
            scrollRt.anchorMin = new Vector2(0.03f, 0.04f);
            scrollRt.anchorMax = new Vector2(0.97f, 0.86f);
            scrollRt.offsetMin = Vector2.zero;
            scrollRt.offsetMax = Vector2.zero;
        }

        private void ToggleGeneralsModal()
        {
            if (_generalsModal == null) return;
            bool next = !_generalsModal.gameObject.activeSelf;
            _generalsModal.gameObject.SetActive(next);
            if (next)
            {
                RefreshGeneralsModal();
                InteractiveTutorialController.Instance?.NotifyModalOpened("Generals");
            }
        }

        private void OpenGeneralsModalForSelected()
        {
            if (_generalsModal == null) return;
            _generalsModal.gameObject.SetActive(true);
            RefreshGeneralsModal();
            InteractiveTutorialController.Instance?.NotifyModalOpened("Generals");
        }

        private void RefreshGeneralsModal()
        {
            if (_generalsListContent == null || GeneralManager.Instance == null) return;

            for (int i = _generalsListContent.childCount - 1; i >= 0; i--)
                Destroy(_generalsListContent.GetChild(i).gameObject);

            string playerId = GameSessionContext.Instance != null ? GameSessionContext.Instance.PlayerCountryId : "GER";
            int progress = GeneralManager.Instance.GetBattlesTowardNextPromotion(playerId);
            int thresh = GeneralManager.Instance.PromotionThreshold;

            var selected = ProvinceLookup.Instance?.SelectedProvince;
            string assignTargetId = selected != null && selected.OwnerCountryId == playerId
                ? selected.Data.id
                : WorldStateManager.Instance.Countries.TryGetValue(playerId, out var c) ? c.Data.capital_province_id : string.Empty;
            string assignTargetName = WorldStateManager.Instance.Provinces.TryGetValue(assignTargetId, out var tp)
                ? tp.Data.name : "Capital";

            _generalsHeaderText.text = $"HIGH COMMAND  |  Next Promotion: {progress}/{thresh} Battles  |  Target: {assignTargetName}";

            var generals = GeneralManager.Instance.GetGeneralsForCountry(playerId);
            if (generals.Count == 0)
            {
                var empty = UIBuilderHelper.CreateText(_generalsListContent, "Empty",
                    $"No generals commissioned yet. Fight {thresh} battles to promote your first officer!",
                    16f, UIBuilderHelper.InkMuted, FontStyles.Italic, TextAlignmentOptions.Center);
                empty.gameObject.AddComponent<UnityEngine.UI.LayoutElement>().preferredHeight = 72f;
                return;
            }

            foreach (var g in generals)
            {
                var card = UIBuilderHelper.CreatePanel(_generalsListContent, $"Gen_{g.Id}", UIBuilderHelper.ParchmentDark);
                card.gameObject.AddComponent<UnityEngine.UI.LayoutElement>().preferredHeight = 78f;

                var portGo = new GameObject("Portrait", typeof(RectTransform), typeof(UnityEngine.UI.Image));
                portGo.transform.SetParent(card, false);
                var portImg = portGo.GetComponent<UnityEngine.UI.Image>();
                Sprite sp = assetBank != null ? assetBank.GetSprite(g.PortraitId) : null;
                if (sp == null && assetBank != null && WorldStateManager.Instance.Countries.TryGetValue(playerId, out var mc))
                    sp = assetBank.GetSprite(mc.ActiveFlagKey);
                portImg.sprite = sp;
                portImg.preserveAspect = true;
                portImg.raycastTarget = false;
                var pRt = portGo.GetComponent<RectTransform>();
                pRt.anchorMin = new Vector2(0.01f, 0.08f);
                pRt.anchorMax = new Vector2(0.11f, 0.92f);
                pRt.offsetMin = Vector2.zero;
                pRt.offsetMax = Vector2.zero;

                string loc = !string.IsNullOrEmpty(g.AssignedProvinceId) &&
                             WorldStateManager.Instance.Provinces.TryGetValue(g.AssignedProvinceId, out var lp)
                    ? lp.Data.name : "Reserve HQ";
                var info = UIBuilderHelper.CreateText(card, "Info",
                    $"<b>{g.Name}</b> ({g.Role} | {g.Specialty})\n" +
                    $"Atk +{g.AttackBonus}%  Def +{g.DefenseBonus}%  Spy +{g.SpyBonus}%  |  Record: {g.BattlesWon}W/{g.BattlesFought}B  |  Loc: <b>{loc}</b>",
                    13.5f, UIBuilderHelper.InkDark);
                info.rectTransform.anchorMin = new Vector2(0.13f, 0.08f);
                info.rectTransform.anchorMax = new Vector2(0.76f, 0.92f);
                info.rectTransform.offsetMin = Vector2.zero;
                info.rectTransform.offsetMax = Vector2.zero;

                string capId = g.Id;
                bool alreadyHere = g.AssignedProvinceId == assignTargetId;
                var assignBtn = UIBuilderHelper.CreateButton(card, "AssignBtn",
                    alreadyHere ? "DEPLOYED" : $"ASSIGN TO\n{assignTargetName}",
                    alreadyHere ? UIBuilderHelper.AccentOlive : UIBuilderHelper.AccentBrass,
                    alreadyHere ? UIBuilderHelper.InkLight : UIBuilderHelper.InkDark,
                    () =>
                    {
                        if (!string.IsNullOrEmpty(assignTargetId))
                        {
                            GeneralManager.Instance.AssignGeneralToProvince(capId, assignTargetId);
                            RefreshGeneralsModal();
                        }
                    }, 12.5f);
                var abRt = assignBtn.GetComponent<RectTransform>();
                abRt.anchorMin = new Vector2(0.78f, 0.14f);
                abRt.anchorMax = new Vector2(0.98f, 0.86f);
                abRt.offsetMin = Vector2.zero;
                abRt.offsetMax = Vector2.zero;
            }
        }

        private void BuildBattleChoiceModal()
        {
            _battleChoiceModal = UIBuilderHelper.CreatePanel(_gameplayRoot, "BattleChoiceModal", UIBuilderHelper.ParchmentBg);
            _battleChoiceModal.anchorMin = new Vector2(0.28f, 0.28f);
            _battleChoiceModal.anchorMax = new Vector2(0.72f, 0.72f);
            _battleChoiceModal.offsetMin = Vector2.zero;
            _battleChoiceModal.offsetMax = Vector2.zero;
            _battleChoiceModal.gameObject.SetActive(false);

            var hdr = UIBuilderHelper.CreateText(_battleChoiceModal, "Header", "ENGAGE ENEMY FORCES",
                21f, UIBuilderHelper.AccentCrimson, FontStyles.Bold, TextAlignmentOptions.Center);
            hdr.rectTransform.anchorMin = new Vector2(0.05f, 0.82f);
            hdr.rectTransform.anchorMax = new Vector2(0.95f, 0.96f);
            hdr.rectTransform.offsetMin = Vector2.zero;
            hdr.rectTransform.offsetMax = Vector2.zero;

            _battleChoiceSummary = UIBuilderHelper.CreateText(_battleChoiceModal, "Summary", "",
                14f, UIBuilderHelper.InkDark, FontStyles.Normal, TextAlignmentOptions.Center);
            _battleChoiceSummary.enableAutoSizing = true;
            _battleChoiceSummary.fontSizeMin = 10f;
            _battleChoiceSummary.fontSizeMax = 14.5f;
            _battleChoiceSummary.rectTransform.anchorMin = new Vector2(0.05f, 0.48f);
            _battleChoiceSummary.rectTransform.anchorMax = new Vector2(0.95f, 0.80f);
            _battleChoiceSummary.rectTransform.offsetMin = Vector2.zero;
            _battleChoiceSummary.rectTransform.offsetMax = Vector2.zero;

            _reinforceToggleBtn = UIBuilderHelper.CreateButton(_battleChoiceModal, "ReinforceToggleBtn", "REINFORCEMENTS: OFF",
                UIBuilderHelper.AccentOlive, UIBuilderHelper.InkLight, OnToggleReinforcementsClicked, 12.5f);
            EnableButtonAutoSize(_reinforceToggleBtn, 9.5f, 12.5f);
            var rfRt = _reinforceToggleBtn.GetComponent<RectTransform>();
            rfRt.anchorMin = new Vector2(0.05f, 0.36f);
            rfRt.anchorMax = new Vector2(0.95f, 0.46f);
            rfRt.offsetMin = Vector2.zero;
            rfRt.offsetMax = Vector2.zero;

            var ratioRow = CreateActionRow(_battleChoiceModal, "CommitRatioRow", 0.22f, 0.34f);
            _commitRatioButtons.Clear();
            float[] ratios = { 0.50f, 0.75f, 0.92f };
            string[] rLabels = { "SEND 50%", "SEND 75%", "ALL AVAILABLE" };
            for (int i = 0; i < ratios.Length; i++)
            {
                float r = ratios[i];
                var rb = UIBuilderHelper.CreateButton(ratioRow, $"Ratio_{i}", rLabels[i],
                    UIBuilderHelper.ParchmentDark, UIBuilderHelper.InkDark, () => SetCommitRatio(r), 12.5f);
                EnableButtonAutoSize(rb, 9.5f, 12.5f);
                _commitRatioButtons.Add(rb);
            }

            var cmdRow = CreateActionRow(_battleChoiceModal, "BattleCommandRow", 0.05f, 0.19f);
            UIBuilderHelper.CreateButton(cmdRow, "TacticalBtn", "2D TRENCH BATTLE",
                UIBuilderHelper.AccentCrimson, UIBuilderHelper.InkLight, () => ConfirmLaunchBattle(true), 13.5f);
            UIBuilderHelper.CreateButton(cmdRow, "AutoResolveBtn", "AUTO-RESOLVE",
                UIBuilderHelper.AccentOlive, UIBuilderHelper.InkLight, () => ConfirmLaunchBattle(false), 13.5f);
            UIBuilderHelper.CreateButton(cmdRow, "CancelBattleBtn", "CANCEL",
                UIBuilderHelper.ParchmentDark, UIBuilderHelper.InkDark, () =>
                {
                    _battleChoiceModal.gameObject.SetActive(false);
                    MapUnitOverlay.Instance?.ClearReinforcementLines();
                }, 13.5f);
        }

        private void OpenBattleChoiceModal(ProvinceRuntimeState from, ProvinceRuntimeState target)
        {
            _pendingAttackFrom = from;
            _pendingAttackTarget = target;
            _pendingTroopCommitRatio = 0.75f;

            _pendingReinforcers.Clear();
            var world = WorldStateManager.Instance;
            if (world != null && from != null && target != null)
            {
                foreach (var adjId in target.Data.adjacent_provinces)
                {
                    if (adjId == from.Data.id) continue;
                    if (world.Provinces.TryGetValue(adjId, out var adj) &&
                        adj.OwnerCountryId == from.OwnerCountryId &&
                        adj.Troops > 300)
                    {
                        _pendingReinforcers.Add(adj);
                    }
                }
            }
            _includeReinforcements = _pendingReinforcers.Count > 0;
            _battleChoiceModal.gameObject.SetActive(true);
            RefreshBattleChoiceModal();
        }

        private void OnToggleReinforcementsClicked()
        {
            if (_pendingReinforcers.Count == 0) return;
            _includeReinforcements = !_includeReinforcements;
            RefreshBattleChoiceModal();
        }

        private void SetCommitRatio(float ratio)
        {
            _pendingTroopCommitRatio = ratio;
            RefreshBattleChoiceModal();
        }

        private int ComputeReinforcementTroopTotal()
        {
            if (!_includeReinforcements || _pendingReinforcers.Count == 0) return 0;
            int total = 0;
            foreach (var r in _pendingReinforcers)
                total += Mathf.Max(0, Mathf.RoundToInt(r.Troops * 0.50f));
            return total;
        }

        private void RefreshBattleChoiceModal()
        {
            if (_pendingAttackFrom == null || _pendingAttackTarget == null) return;

            int maxSend = Mathf.Max(50, _pendingAttackFrom.Troops - 100);
            int sendTroops = Mathf.Clamp(Mathf.RoundToInt(_pendingAttackFrom.Troops * _pendingTroopCommitRatio), 50, maxSend);
            int reinTroops = ComputeReinforcementTroopTotal();

            if (_includeReinforcements && _pendingReinforcers.Count > 0)
                MapUnitOverlay.Instance?.ShowReinforcementLines(_pendingAttackTarget, _pendingReinforcers);
            else
                MapUnitOverlay.Instance?.ClearReinforcementLines();

            var atkGen = GeneralManager.Instance?.GetGeneralInProvince(_pendingAttackFrom.Data.id);
            var defGen = GeneralManager.Instance?.GetGeneralInProvince(_pendingAttackTarget.Data.id);
            string atkCmd = atkGen?.Name ?? (!string.IsNullOrEmpty(_pendingAttackFrom.GarrisonCommander) ? _pendingAttackFrom.GarrisonCommander : "Lieutenant");
            string defCmd = defGen?.Name ?? (!string.IsNullOrEmpty(_pendingAttackTarget.GarrisonCommander) ? _pendingAttackTarget.GarrisonCommander : "Lieutenant");

            string playerId = GameSessionContext.Instance != null ? GameSessionContext.Instance.PlayerCountryId : "GER";
            bool scouted = WorldStateManager.Instance != null && WorldStateManager.Instance.IsProvinceScouted(_pendingAttackTarget, playerId);
            string foeTroopTxt = scouted ? $"<b>{_pendingAttackTarget.Troops:N0}</b> troops" : "<b>???</b> (Unscouted)";
            string reinNote = reinTroops > 0 ? $"  <color=#2D6A4F>(+{reinTroops:N0} Reinforcements!)</color>" : "";

            _battleChoiceSummary.text =
                $"<b>{_pendingAttackFrom.Data.name}</b>  ->  <b>{_pendingAttackTarget.Data.name}</b> ({_pendingAttackTarget.Data.terrain})\n\n" +
                $"Attacking Force: <b>{sendTroops:N0}</b>{reinNote}  (Cmd: {atkCmd})\n" +
                $"Enemy Garrison: {foeTroopTxt}  (Cmd: {defCmd})";

            if (_reinforceToggleBtn != null)
            {
                _reinforceToggleBtn.interactable = _pendingReinforcers.Count > 0;
                var rImg = _reinforceToggleBtn.GetComponent<UnityEngine.UI.Image>();
                var rLbl = _reinforceToggleBtn.GetComponentInChildren<TextMeshProUGUI>();
                if (_pendingReinforcers.Count == 0)
                {
                    if (rImg != null) rImg.color = new Color(0.72f, 0.68f, 0.60f, 0.7f);
                    if (rLbl != null) rLbl.text = "NO ADJACENT GARRISONS AVAILABLE TO REINFORCE";
                }
                else
                {
                    if (rImg != null) rImg.color = _includeReinforcements ? UIBuilderHelper.AccentOlive : UIBuilderHelper.ParchmentDark;
                    if (rLbl != null)
                    {
                        rLbl.color = _includeReinforcements ? UIBuilderHelper.InkLight : UIBuilderHelper.InkDark;
                        rLbl.text = _includeReinforcements
                            ? $"GREEN REINFORCE LINES ON: +{_pendingReinforcers.Count} Neighbor(s) (+{reinTroops:N0} troops)"
                            : $"REINFORCEMENTS OFF (Click to call {_pendingReinforcers.Count} neighbor garrison)";
                    }
                }
            }

            float[] ratios = { 0.50f, 0.75f, 0.92f };
            for (int i = 0; i < _commitRatioButtons.Count && i < ratios.Length; i++)
            {
                var img = _commitRatioButtons[i].GetComponent<UnityEngine.UI.Image>();
                if (img != null)
                    img.color = Mathf.Approximately(_pendingTroopCommitRatio, ratios[i])
                        ? UIBuilderHelper.AccentBrass : UIBuilderHelper.ParchmentDark;
            }
        }

        private void ConfirmLaunchBattle(bool useTacticalClash)
        {
            if (_pendingAttackFrom == null || _pendingAttackTarget == null) return;
            int maxSend = Mathf.Max(50, _pendingAttackFrom.Troops - 100);
            int sendTroops = Mathf.Clamp(Mathf.RoundToInt(_pendingAttackFrom.Troops * _pendingTroopCommitRatio), 50, maxSend);

            if (_includeReinforcements && _pendingReinforcers.Count > 0)
            {
                foreach (var r in _pendingReinforcers)
                {
                    int take = Mathf.Max(0, Mathf.RoundToInt(r.Troops * 0.50f));
                    if (take > 0)
                    {
                        var slice = r.ExtractTroopSlice(take);
                        _pendingAttackFrom.AddTroopSlice(slice);
                        sendTroops += slice.Total;
                    }
                }
            }

            var from = _pendingAttackFrom;
            var target = _pendingAttackTarget;
            _battleChoiceModal.gameObject.SetActive(false);
            MapUnitOverlay.Instance?.ClearReinforcementLines();

            ArmyManager.Instance?.LaunchAttack(from.Data.id, target.Data.id, sendTroops, useTacticalClash);
        }

        private void HandleTacticalBattleRequested(ProvinceRuntimeState from, ProvinceRuntimeState target, int troops, bool _)
        {
            if (TacticalClashUI.Instance == null && rootCanvas != null)
                rootCanvas.gameObject.AddComponent<TacticalClashUI>().AssignReferences(rootCanvas, assetBank);

            TacticalClashUI.Instance?.OpenBattle(from, target, troops);
        }

        private void HandleAutoBattleResolved(BattleOutcomeReport rep)
        {
            if (rep == null) return;
            string verdict = rep.AttackerWon ? "VICTORY" : "DEFEAT";
            string msg = $"{verdict} at {rep.ProvinceName} ({rep.AttackerPoints}-{rep.DefenderPoints}) | Losses: {rep.AttackerTotalLosses:N0} vs {rep.DefenderTotalLosses:N0}";
            if (rep.PromotedAttackerGeneral != null)
                msg += $" | NEW GENERAL: {rep.PromotedAttackerGeneral.Name}!";
            ShowStatusToast(msg, 6f);
        }

        private void HandleGeneralPromoted(GeneralRuntimeState gen)
        {
            string playerId = GameSessionContext.Instance != null ? GameSessionContext.Instance.PlayerCountryId : "GER";
            if (gen.CountryId == playerId)
                ShowStatusToast($"OFFICER PROMOTED: {gen.Name} ({gen.Specialty})!", 6f);
        }

        private void HandleRebelUprising(ProvinceRuntimeState prov, string formerOwnerId)
        {
            ShowStatusToast($"REBELLION ERUPTED in {prov.Data.name}!", 5.5f);
        }

        private void ShowStatusToast(string msg) => ShowStatusToast(msg, 4.2f);

        private void ShowStatusToast(string msg, float duration)
        {
            if (_statusBanner == null || _statusBannerText == null) return;
            _statusBannerText.text = msg;
            _statusBanner.gameObject.SetActive(true);
            _statusTimer = duration;
        }
    }
}
