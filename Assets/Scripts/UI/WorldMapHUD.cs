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
    /// <summary>
    /// Mengelola dua fase antarmuka di scene WorldMap:
    /// 1. Country Selection Screen (memilih negara dari daftar atau klik langsung di peta 1914).
    /// 2. Gameplay HUD (Bar atas: Bendera, Kas, Manpower, Kalender 28 Juli 1914, Speed 1x-5x/Pause,
    ///    tombol Map Modes, serta Panel Inspeksi Provinsi).
    /// </summary>
    public class WorldMapHUD : MonoBehaviour
    {
        [SerializeField] private Canvas rootCanvas;
        [SerializeField] private GameAssetBank assetBank;

        // Country Selection UI
        private RectTransform _countrySelectRoot;
        private RectTransform _selectionBackdrop;
        private RectTransform _majorPowersPanel;
        private RectTransform _countryListContent;
        private UnityEngine.UI.Image _selectFlagImg;
        private TextMeshProUGUI _selectNameText;
        private TextMeshProUGUI _selectDetailsText;
        private UnityEngine.UI.Button _pickOnMapBtn;
        private bool _isPickingOnMap;

        // Gameplay HUD UI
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

        // Province Inspector (Bottom-Left)
        private RectTransform _provincePanel;
        private UnityEngine.UI.Image _provOwnerFlag;
        private TextMeshProUGUI _provTitleText;
        private TextMeshProUGUI _provDetailsText;
        private RectTransform _provOwnRow1;
        private RectTransform _provOwnRow2;
        private RectTransform _provForeignRow;
        private readonly List<UnityEngine.UI.Button> _recruitButtons = new();
        private UnityEngine.UI.Button _moveAttackBtn;
        private UnityEngine.UI.Button _suppressBtn;
        private UnityEngine.UI.Button _declareWarBtn;
        private UnityEngine.UI.Button _attackForeignBtn;
        private UnityEngine.UI.Button _blockadeBtn;

        // Phase 3 Top Bar, Toast, Generals & Battle Choice Modals
        private UnityEngine.UI.Button _generalsBtn;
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
                WorldStateManager.Instance.OnWorldStateChanged += RefreshAllUI;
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
            UpdateSelectionModeVisibility();
            RefreshAllUI();
        }

        private void OnDestroy()
        {
            if (ProvinceLookup.Instance != null)
                ProvinceLookup.Instance.OnProvinceSelected -= HandleProvinceSelected;
            if (WorldStateManager.Instance != null)
                WorldStateManager.Instance.OnWorldStateChanged -= RefreshAllUI;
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

            // Latar redup penuh saat layar Pilih Negara dibuka pertama kali (ala HOI4)
            _selectionBackdrop = UIBuilderHelper.CreatePanel(_countrySelectRoot, "SelectionBackdrop", new Color(0.10f, 0.09f, 0.08f, 0.78f), false);
            UIBuilderHelper.StretchFill(_selectionBackdrop);

            // Panel kiri: Daftar seluruh 49 negara era 1914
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

            // Panel Tengah-Kanan: Showcase 10 Kekuatan Besar PD1 (1914)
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

            // Panel kanan-bawah: Kartu pratinjau negara terpilih, tombol Pick On Map & Start Campaign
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

            // Top Bar (68px tinggi)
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

            _hudCountryName = UIBuilderHelper.CreateText(topBar, "CountryName", "Germany", 19f, UIBuilderHelper.InkDark, FontStyles.Bold);
            _hudCountryName.rectTransform.anchorMin = new Vector2(0f, 0f);
            _hudCountryName.rectTransform.anchorMax = new Vector2(0f, 1f);
            _hudCountryName.rectTransform.pivot = new Vector2(0f, 0.5f);
            _hudCountryName.rectTransform.anchoredPosition = new Vector2(76f, 0f);
            _hudCountryName.rectTransform.sizeDelta = new Vector2(210f, 0f);

            _hudTreasuryText = CreateIconStat(topBar, "TreasuryStat", "ui_icon_gold", "1800", 300f, 160f);
            _hudManpowerText = CreateIconStat(topBar, "ManpowerStat", "ui_icon_manpower", "45,000", 470f, 170f);

            _generalsBtn = UIBuilderHelper.CreateButton(topBar, "GeneralsRosterBtn", "GENERALS",
                UIBuilderHelper.AccentBrass, UIBuilderHelper.InkDark, ToggleGeneralsModal, 14f);
            var gbRt = _generalsBtn.GetComponent<RectTransform>();
            gbRt.anchorMin = new Vector2(0f, 0.16f);
            gbRt.anchorMax = new Vector2(0f, 0.84f);
            gbRt.pivot = new Vector2(0f, 0.5f);
            gbRt.anchoredPosition = new Vector2(655f, 0f);
            gbRt.sizeDelta = new Vector2(165f, 0f);

            // Status Toast Banner di bawah Top Bar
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

            // Kalender & Kecepatan Real-Time with Pause (kanan atas)
            _hudDateText = UIBuilderHelper.CreateText(topBar, "DateLabel", "28 Jul 1914", 19f, UIBuilderHelper.InkDark, FontStyles.Bold, TextAlignmentOptions.Right);
            _hudDateText.rectTransform.anchorMin = new Vector2(1f, 0.5f);
            _hudDateText.rectTransform.anchorMax = new Vector2(1f, 1f);
            _hudDateText.rectTransform.pivot = new Vector2(1f, 1f);
            _hudDateText.rectTransform.anchoredPosition = new Vector2(-240f, -6f);
            _hudDateText.rectTransform.sizeDelta = new Vector2(200f, 28f);

            _hudSpeedText = UIBuilderHelper.CreateText(topBar, "SpeedStatus", "PAUSED", 13f, UIBuilderHelper.AccentCrimson, FontStyles.Bold, TextAlignmentOptions.Right);
            _hudSpeedText.rectTransform.anchorMin = new Vector2(1f, 0f);
            _hudSpeedText.rectTransform.anchorMax = new Vector2(1f, 0.5f);
            _hudSpeedText.rectTransform.pivot = new Vector2(1f, 0f);
            _hudSpeedText.rectTransform.anchoredPosition = new Vector2(-240f, 6f);
            _hudSpeedText.rectTransform.sizeDelta = new Vector2(200f, 22f);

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

            // Bottom-Right Map Modes Bar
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

            // Bottom-Left Province Inspector (termasuk manajemen pasukan, jenderal, dan ketertiban)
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

            _provDetailsText = UIBuilderHelper.CreateText(_provincePanel, "ProvDetails", "", 13.5f, UIBuilderHelper.InkMuted);
            _provDetailsText.rectTransform.anchorMin = new Vector2(0.04f, 0.36f);
            _provDetailsText.rectTransform.anchorMax = new Vector2(0.96f, 0.76f);
            _provDetailsText.rectTransform.offsetMin = Vector2.zero;
            _provDetailsText.rectTransform.offsetMax = Vector2.zero;

            // Baris Aksi 1 (Milik Sendiri): Rekrutmen Unit
            _provOwnRow1 = CreateActionRow(_provincePanel, "OwnRecruitRow", 0.20f, 0.34f);
            _recruitButtons.Clear();
            AddRecruitBtn(_provOwnRow1, "+Inf (60g)", UnitCategory.Infantry);
            AddRecruitBtn(_provOwnRow1, "+Cav (85g)", UnitCategory.Cavalry);
            AddRecruitBtn(_provOwnRow1, "+Art (130g)", UnitCategory.Artillery);
            AddRecruitBtn(_provOwnRow1, "+Tank (220g)", UnitCategory.Tank);

            // Baris Aksi 2 (Milik Sendiri): Gerak/Serang, Jenderal, Ketertiban
            _provOwnRow2 = CreateActionRow(_provincePanel, "OwnOpsRow", 0.04f, 0.18f);
            _moveAttackBtn = UIBuilderHelper.CreateButton(_provOwnRow2, "MoveAttackBtn", "MOVE / ATTACK",
                UIBuilderHelper.AccentOlive, UIBuilderHelper.InkLight, OnMoveAttackClicked, 13f);
            UIBuilderHelper.CreateButton(_provOwnRow2, "AssignGenBtn", "GENERAL",
                UIBuilderHelper.AccentBrass, UIBuilderHelper.InkDark, () => OpenGeneralsModalForSelected(), 13f);
            _suppressBtn = UIBuilderHelper.CreateButton(_provOwnRow2, "SuppressBtn", "SUPPRESS (-80g)",
                UIBuilderHelper.ParchmentDark, UIBuilderHelper.InkDark, OnSuppressUnrestClicked, 12.5f);

            // Baris Aksi Provinsi Asing: Deklarasi Perang / Serang / Blokade Laut
            _provForeignRow = CreateActionRow(_provincePanel, "ForeignOpsRow", 0.06f, 0.24f);
            _declareWarBtn = UIBuilderHelper.CreateButton(_provForeignRow, "DeclareWarBtn", "DECLARE WAR",
                UIBuilderHelper.AccentCrimson, UIBuilderHelper.InkLight, OnDeclareWarClicked, 14f);
            _attackForeignBtn = UIBuilderHelper.CreateButton(_provForeignRow, "AttackForeignBtn", "ATTACK PROVINCE",
                UIBuilderHelper.AccentCrimson, UIBuilderHelper.InkLight, OnAttackForeignProvinceClicked, 14f);
            _blockadeBtn = UIBuilderHelper.CreateButton(_provForeignRow, "BlockadeBtn", "NAVAL BLOCKADE (-90g)",
                UIBuilderHelper.AccentBrass, UIBuilderHelper.InkDark, OnBlockadeClicked, 12.5f);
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
                UIBuilderHelper.ParchmentDark, UIBuilderHelper.InkDark, () => OnRecruitClicked(category), 12.5f);
            _recruitButtons.Add(btn);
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
            _provTitleText.text = $"{prov.Data.name}\n<size=13>({owner?.DisplayName ?? prov.OwnerCountryId})</size>";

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

            _provDetailsText.text =
                $"Terrain: {prov.Data.terrain}  |  Eco: {prov.Data.economy}  |  Pool: {prov.Data.manpower:N0}\n" +
                $"Garrison: <b>{prov.Troops:N0}</b>  (Inf {prov.InfantryCount} / Cav {prov.CavalryCount} / Art {prov.ArtilleryCount} / Tank {prov.TankCount})\n" +
                $"Public Order: <b>{prov.PublicOrder:+0;-0;0}</b> ({orderDelta:+0;-0;0}/mo)  |  Supply: {supplyTxt}\n" +
                $"Cmd: {cmdLine}\n" +
                $"Land Borders: {prov.Data.adjacent_provinces.Count}  |  Sea Lanes: {prov.Data.sea_adjacent_provinces.Count}";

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
            _selectDetailsText.text =
                $"Government: {c.Data.government}  |  Faction: {c.Data.faction}\n" +
                $"Regions: {provCount}  |  Treasury: {c.Treasury:N0}  |  Manpower: {c.Manpower:N0}\n" +
                $"Allies: {c.AlliedWith.Count}  |  Active Wars: {c.AtWarWith.Count}";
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

        // ==================== PHASE 3 ACTIONS & MODALS ====================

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
            if (next) RefreshGeneralsModal();
        }

        private void OpenGeneralsModalForSelected()
        {
            if (_generalsModal == null) return;
            _generalsModal.gameObject.SetActive(true);
            RefreshGeneralsModal();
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
                15f, UIBuilderHelper.InkDark, FontStyles.Normal, TextAlignmentOptions.Center);
            _battleChoiceSummary.rectTransform.anchorMin = new Vector2(0.05f, 0.42f);
            _battleChoiceSummary.rectTransform.anchorMax = new Vector2(0.95f, 0.80f);
            _battleChoiceSummary.rectTransform.offsetMin = Vector2.zero;
            _battleChoiceSummary.rectTransform.offsetMax = Vector2.zero;

            var ratioRow = CreateActionRow(_battleChoiceModal, "CommitRatioRow", 0.26f, 0.39f);
            _commitRatioButtons.Clear();
            float[] ratios = { 0.50f, 0.75f, 0.92f };
            string[] rLabels = { "SEND 50%", "SEND 75%", "ALL AVAILABLE" };
            for (int i = 0; i < ratios.Length; i++)
            {
                float r = ratios[i];
                var rb = UIBuilderHelper.CreateButton(ratioRow, $"Ratio_{i}", rLabels[i],
                    UIBuilderHelper.ParchmentDark, UIBuilderHelper.InkDark, () => SetCommitRatio(r), 13f);
                _commitRatioButtons.Add(rb);
            }

            var cmdRow = CreateActionRow(_battleChoiceModal, "BattleCommandRow", 0.06f, 0.22f);
            UIBuilderHelper.CreateButton(cmdRow, "TacticalBtn", "2D TACTICAL CLASH",
                UIBuilderHelper.AccentCrimson, UIBuilderHelper.InkLight, () => ConfirmLaunchBattle(true), 14f);
            UIBuilderHelper.CreateButton(cmdRow, "AutoResolveBtn", "AUTO-RESOLVE",
                UIBuilderHelper.AccentOlive, UIBuilderHelper.InkLight, () => ConfirmLaunchBattle(false), 14f);
            UIBuilderHelper.CreateButton(cmdRow, "CancelBattleBtn", "CANCEL",
                UIBuilderHelper.ParchmentDark, UIBuilderHelper.InkDark, () => _battleChoiceModal.gameObject.SetActive(false), 14f);
        }

        private void OpenBattleChoiceModal(ProvinceRuntimeState from, ProvinceRuntimeState target)
        {
            _pendingAttackFrom = from;
            _pendingAttackTarget = target;
            _pendingTroopCommitRatio = 0.75f;
            _battleChoiceModal.gameObject.SetActive(true);
            RefreshBattleChoiceModal();
        }

        private void SetCommitRatio(float ratio)
        {
            _pendingTroopCommitRatio = ratio;
            RefreshBattleChoiceModal();
        }

        private void RefreshBattleChoiceModal()
        {
            if (_pendingAttackFrom == null || _pendingAttackTarget == null) return;

            int maxSend = Mathf.Max(50, _pendingAttackFrom.Troops - 100);
            int sendTroops = Mathf.Clamp(Mathf.RoundToInt(_pendingAttackFrom.Troops * _pendingTroopCommitRatio), 50, maxSend);

            var atkGen = GeneralManager.Instance?.GetGeneralInProvince(_pendingAttackFrom.Data.id);
            var defGen = GeneralManager.Instance?.GetGeneralInProvince(_pendingAttackTarget.Data.id);
            string atkCmd = atkGen?.Name ?? (!string.IsNullOrEmpty(_pendingAttackFrom.GarrisonCommander) ? _pendingAttackFrom.GarrisonCommander : "Lieutenant");
            string defCmd = defGen?.Name ?? (!string.IsNullOrEmpty(_pendingAttackTarget.GarrisonCommander) ? _pendingAttackTarget.GarrisonCommander : "Lieutenant");

            _battleChoiceSummary.text =
                $"<b>{_pendingAttackFrom.Data.name}</b>  ->  <b>{_pendingAttackTarget.Data.name}</b> ({_pendingAttackTarget.Data.terrain})\n\n" +
                $"Attacking Force: <b>{sendTroops:N0}</b> troops  (Cmd: {atkCmd})\n" +
                $"Enemy Garrison: <b>{_pendingAttackTarget.Troops:N0}</b> troops  (Cmd: {defCmd})";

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

            var from = _pendingAttackFrom;
            var target = _pendingAttackTarget;
            _battleChoiceModal.gameObject.SetActive(false);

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
