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
        private RectTransform _countryListContent;
        private UnityEngine.UI.Image _selectFlagImg;
        private TextMeshProUGUI _selectNameText;
        private TextMeshProUGUI _selectDetailsText;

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

        public void AssignReferences(Canvas canvas, GameAssetBank bank)
        {
            rootCanvas = canvas;
            assetBank = bank;
        }

        private void Start()
        {
            if (rootCanvas == null) rootCanvas = FindAnyObjectByType<Canvas>();
            WorldStateManager.Instance?.EnsureInitialized();

            BuildCountrySelectionUI();
            BuildGameplayHUD();

            if (ProvinceLookup.Instance != null)
                ProvinceLookup.Instance.OnProvinceSelected += HandleProvinceSelected;
            if (WorldStateManager.Instance != null)
                WorldStateManager.Instance.OnWorldStateChanged += RefreshAllUI;
            if (GameClock.Instance != null)
            {
                GameClock.Instance.OnDayChanged += HandleDayChanged;
                GameClock.Instance.OnSpeedChanged += HandleSpeedChanged;
            }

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
        }

        private void BuildCountrySelectionUI()
        {
            _countrySelectRoot = new GameObject("CountrySelectionOverlay", typeof(RectTransform)).GetComponent<RectTransform>();
            _countrySelectRoot.SetParent(rootCanvas.transform, false);
            UIBuilderHelper.StretchFill(_countrySelectRoot);

            // Panel kiri: Daftar seluruh negara era 1914
            var leftPanel = UIBuilderHelper.CreatePanel(_countrySelectRoot, "CountryListPanel", UIBuilderHelper.ParchmentBg);
            leftPanel.anchorMin = new Vector2(0f, 0.04f);
            leftPanel.anchorMax = new Vector2(0f, 0.96f);
            leftPanel.pivot = new Vector2(0f, 0.5f);
            leftPanel.anchoredPosition = new Vector2(20f, 0f);
            leftPanel.sizeDelta = new Vector2(340f, 0f);

            var hdr = UIBuilderHelper.CreateText(leftPanel, "Header", "SELECT A 1914 NATION\n(Atau klik langsung di peta)",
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

            // Panel kanan-bawah: Kartu pratinjau negara terpilih & tombol mulai perang
            var preview = UIBuilderHelper.CreatePanel(_countrySelectRoot, "CountryPreviewPanel", UIBuilderHelper.ParchmentBg);
            preview.anchorMin = new Vector2(1f, 0f);
            preview.anchorMax = new Vector2(1f, 0f);
            preview.pivot = new Vector2(1f, 0f);
            preview.anchoredPosition = new Vector2(-24f, 24f);
            preview.sizeDelta = new Vector2(460f, 220f);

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
            _selectNameText.rectTransform.anchorMin = new Vector2(0.30f, 0.74f);
            _selectNameText.rectTransform.anchorMax = new Vector2(0.97f, 0.95f);
            _selectNameText.rectTransform.offsetMin = Vector2.zero;
            _selectNameText.rectTransform.offsetMax = Vector2.zero;

            _selectDetailsText = UIBuilderHelper.CreateText(preview, "Details", "", 14f, UIBuilderHelper.InkMuted);
            _selectDetailsText.rectTransform.anchorMin = new Vector2(0.30f, 0.32f);
            _selectDetailsText.rectTransform.anchorMax = new Vector2(0.97f, 0.73f);
            _selectDetailsText.rectTransform.offsetMin = Vector2.zero;
            _selectDetailsText.rectTransform.offsetMax = Vector2.zero;

            var playBtn = UIBuilderHelper.CreateButton(preview, "BeginCampaignBtn", "START CAMPAIGN (JULY 28, 1914)",
                UIBuilderHelper.AccentCrimson, UIBuilderHelper.InkLight, OnBeginCampaignClicked, 17f);
            playBtn.GetComponent<RectTransform>().anchorMin = new Vector2(0.04f, 0.05f);
            playBtn.GetComponent<RectTransform>().anchorMax = new Vector2(0.96f, 0.28f);
            playBtn.GetComponent<RectTransform>().offsetMin = Vector2.zero;
            playBtn.GetComponent<RectTransform>().offsetMax = Vector2.zero;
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
            AddMapModeButton(modeBar, "Logistics/Trade", MapMode.LogisticsTrade);

            // Bottom-Left Province Inspector
            _provincePanel = UIBuilderHelper.CreatePanel(_gameplayRoot, "ProvinceInspector", UIBuilderHelper.ParchmentBg);
            _provincePanel.anchorMin = new Vector2(0f, 0f);
            _provincePanel.anchorMax = new Vector2(0f, 0f);
            _provincePanel.pivot = new Vector2(0f, 0f);
            _provincePanel.anchoredPosition = new Vector2(18f, 18f);
            _provincePanel.sizeDelta = new Vector2(390f, 195f);
            _provincePanel.gameObject.SetActive(false);

            var pFlagGo = new GameObject("ProvOwnerFlag", typeof(RectTransform), typeof(UnityEngine.UI.Image));
            pFlagGo.transform.SetParent(_provincePanel, false);
            _provOwnerFlag = pFlagGo.GetComponent<UnityEngine.UI.Image>();
            _provOwnerFlag.preserveAspect = true;
            _provOwnerFlag.raycastTarget = false;
            var pfRt = pFlagGo.GetComponent<RectTransform>();
            pfRt.anchorMin = new Vector2(0f, 0.62f);
            pfRt.anchorMax = new Vector2(0f, 0.94f);
            pfRt.pivot = new Vector2(0f, 0.5f);
            pfRt.anchoredPosition = new Vector2(12f, 0f);
            pfRt.sizeDelta = new Vector2(56f, 0f);

            _provTitleText = UIBuilderHelper.CreateText(_provincePanel, "ProvTitle", "", 18f, UIBuilderHelper.InkDark, FontStyles.Bold);
            _provTitleText.rectTransform.anchorMin = new Vector2(0.19f, 0.68f);
            _provTitleText.rectTransform.anchorMax = new Vector2(0.96f, 0.94f);
            _provTitleText.rectTransform.offsetMin = Vector2.zero;
            _provTitleText.rectTransform.offsetMax = Vector2.zero;

            _provDetailsText = UIBuilderHelper.CreateText(_provincePanel, "ProvDetails", "", 14f, UIBuilderHelper.InkMuted);
            _provDetailsText.rectTransform.anchorMin = new Vector2(0.04f, 0.06f);
            _provDetailsText.rectTransform.anchorMax = new Vector2(0.96f, 0.64f);
            _provDetailsText.rectTransform.offsetMin = Vector2.zero;
            _provDetailsText.rectTransform.offsetMax = Vector2.zero;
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
            if (prov == null) return;

            if (GameSessionContext.Instance != null && !GameSessionContext.Instance.CampaignStarted)
            {
                GameSessionContext.Instance.PlayerCountryId = prov.OwnerCountryId;
                RefreshCountryPreview();
                HighlightSelectedCountryButton();
                return;
            }

            UpdateProvinceInspector(prov);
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
            if (_provincePanel == null || prov == null) return;
            _provincePanel.gameObject.SetActive(true);

            var world = WorldStateManager.Instance;
            world.Countries.TryGetValue(prov.OwnerCountryId, out var owner);

            _provOwnerFlag.sprite = assetBank != null && owner != null ? assetBank.GetSprite(owner.ActiveFlagKey) : null;
            _provTitleText.text = $"{prov.Data.name}\n<size=13>({owner?.DisplayName ?? prov.OwnerCountryId})</size>";

            string supplyTxt = prov.IsSupplyBlocked ? "<color=#9E2A2B>BLOCKED</color>" : "<color=#2D6A4F>Supplied</color>";
            string tradeTxt = prov.IsTradeBlocked ? "Trade Blockaded" : "Trade Normal";
            _provDetailsText.text =
                $"Terrain: {prov.Data.terrain}  |  Continent: {prov.Data.continent}\n" +
                $"Economy: {prov.Data.economy}  |  Manpower Pool: {prov.Data.manpower:N0}\n" +
                $"Garrison: {prov.Troops:N0}  |  Public Order: {prov.PublicOrder:+0;-0;0}\n" +
                $"Logistics: {supplyTxt} ({tradeTxt})\n" +
                $"Land Borders: {prov.Data.adjacent_provinces.Count}  |  Sea Lanes: {prov.Data.sea_adjacent_provinces.Count}";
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
    }
}
