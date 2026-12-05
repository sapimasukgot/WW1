using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using WW1GrandStrategy.Core;
using WW1GrandStrategy.Simulation;

namespace WW1GrandStrategy.UI
{

    public class TacticalClashUI : MonoBehaviour
    {
        public static TacticalClashUI Instance { get; private set; }

        [SerializeField] private Canvas rootCanvas;
        [SerializeField] private GameAssetBank assetBank;

        private RectTransform _overlayRoot;
        private RectTransform _arenaPanel;
        private RectTransform _battlefieldRt;
        private AudioSource _sfxSource;

        private TextMeshProUGUI _battleTitleText;
        private TextMeshProUGUI _reserveStatusText;
        private readonly List<Button> _trainButtons = new();
        private readonly List<RectTransform> _trainProgressFills = new();
        private readonly List<TextMeshProUGUI> _trainQueueTexts = new();
        private RectTransform _atkHqFill;
        private RectTransform _defHqFill;
        private RectTransform _atkMoraleFill;
        private RectTransform _defMoraleFill;
        private TextMeshProUGUI _atkStatsText;
        private TextMeshProUGUI _defStatsText;
        private TextMeshProUGUI _dilemmaBannerText;
        private Image _atkBunkerFlag;
        private Image _defBunkerFlag;
        private Image _atkBunkerImg;
        private Image _defBunkerImg;
        private Image _battlefieldSkyImg;
        private Image _groundImg;
        private Image _horizonImg;
        private RectTransform _defWhiteFlagIcon;
        private readonly List<GameObject> _trenchLineRoots = new();
        private readonly List<Image> _trenchLineImgs = new();
        private readonly List<Image> _trenchSandbagImgs = new();
        private readonly List<GameObject> _trenchWireRoots = new();
        private readonly List<Image> _trenchBannerImgs = new();
        private readonly Dictionary<string, Sprite> _horizonSpriteCache = new();
        private Sprite _barbedWireSprite;
        private Sprite _selectionRingSprite;
        private Sprite _horseMountSprite;
        private Sprite _artilleryCannonSprite;
        private Sprite _ww1TankSprite;

        private Button _garrisonBtn;
        private Button _defendBtn;
        private Button _attackBtn;
        private TextMeshProUGUI _manualHintText;
        private Button _manualFireBtn;
        private Button _releaseManualBtn;
        private TextMeshProUGUI _eventLogText;

        private RectTransform _surrenderModal;
        private TextMeshProUGUI _surrenderSummaryText;
        private RectTransform _postBattleModal;
        private TextMeshProUGUI _postBattleSummaryText;

        private class UnitVisualSlot
        {
            public GameObject Root;
            public RectTransform Rt;
            public Button ClickBtn;
            public Image BallImg;
            public Image MountImg;
            public Image EquipImg;
            public Image RoleIconImg;
            public Image HatImg;
            public RectTransform HpFill;
            public GameObject MuzzleFlash;
            public GameObject ManualHalo;
            public int BoundUnitId;
        }

        private readonly Dictionary<int, UnitVisualSlot> _unitVisuals = new();
        private readonly Stack<UnitVisualSlot> _unitPool = new();
        private readonly List<RectTransform> _projPool = new();
        private readonly Queue<string> _recentLogs = new();

        private TrenchBattleSession _session;
        private int _savedSpeedBeforeBattle;
        private float _lastAudioCueTime;
        private bool _queuedUiManualFire;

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

        public void AssignReferences(Canvas canvas, GameAssetBank bank)
        {
            rootCanvas = canvas;
            assetBank = bank;
        }

        public void Initialize(Canvas canvas, GameAssetBank bank)
        {
            rootCanvas = canvas;
            assetBank = bank;
            EnsureBuilt();
        }

        public void OpenBattle(ProvinceRuntimeState from, ProvinceRuntimeState target, int attackingTroops)
        {
            EnsureBuilt();
            if (_overlayRoot == null) return;
            if (assetBank == null) assetBank = GameAssetBank.Instance;

            if (GameClock.Instance != null)
            {
                _savedSpeedBeforeBattle = GameClock.Instance.SpeedLevel;
                GameClock.Instance.SetSpeed(0);
            }

            _recentLogs.Clear();
            ClearAllUnitVisuals();

            _session = TrenchBattleSession.Create(from, target, attackingTroops);
            _session.OnBattleEventLog += PushBattleLog;
            _session.OnAudioCueRequested += HandleAudioCue;
            _session.OnAiSurrenderOffered += HandleAiSurrenderOffered;

            _overlayRoot.gameObject.SetActive(true);
            _surrenderModal.gameObject.SetActive(false);
            _postBattleModal.gameObject.SetActive(false);
            _defWhiteFlagIcon.gameObject.SetActive(false);
            _dilemmaBannerText.text = string.Empty;

            var world = WorldStateManager.Instance;
            if (world != null && assetBank != null)
            {
                if (world.Countries.TryGetValue(_session.AttackerCountryId, out var ac))
                    _atkBunkerFlag.sprite = assetBank.GetSprite(ac.ActiveFlagKey);
                if (world.Countries.TryGetValue(_session.DefenderCountryId, out var dc))
                    _defBunkerFlag.sprite = assetBank.GetSprite(dc.ActiveFlagKey);
            }

            ApplyBattlefieldEnvironment(target.Data.terrain, _session.DefenderTrenchLevel);

            string battleKind = _session.DefenderTrenchLevel switch
            {
                1 => "TRENCH BATTLE (LV 1)",
                2 => "TRENCH BATTLE (LV 2 - BARBED)",
                >= 3 => "FORTIFIED LINE (LV 3)",
                _ => "OPEN FIELD BATTLE"
            };
            _battleTitleText.text = $"{battleKind}: {target.Data.name.ToUpper()} ({target.Data.terrain})";
            PushBattleLog("Click any friendly Countryball to control it manually [A/D + Space].");
            PlayClip("sfx_whistle");
            SyncVisuals();
        }

        private void Update()
        {
            if (_session == null || _overlayRoot == null || !_overlayRoot.gameObject.activeSelf)
                return;

            if (!_session.IsFinished)
            {
                ReadBattleHotkeys(out float moveAxis, out bool firePressed);
                if (_queuedUiManualFire)
                {
                    firePressed = true;
                    _queuedUiManualFire = false;
                }
                _session.Step(Time.deltaTime, moveAxis, firePressed);
                SyncVisuals();

                if (_session.IsFinished)
                    ShowPostBattleSummary();
            }
            else if (_postBattleModal != null && !_postBattleModal.gameObject.activeSelf)
            {
                ShowPostBattleSummary();
            }
        }

        private void ReadBattleHotkeys(out float moveAxis, out bool firePressed)
        {
            moveAxis = 0f;
            firePressed = false;
            var kb = Keyboard.current;
            if (kb == null) return;

            if (_session.ControlledUnitId != -1)
            {
                if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) moveAxis -= 1f;
                if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) moveAxis += 1f;
                if (kb.spaceKey.isPressed || kb.fKey.wasPressedThisFrame) firePressed = true;
                if (kb.escapeKey.wasPressedThisFrame) _session.ReleaseManualUnit();
            }
            else
            {
                if (kb.digit1Key.wasPressedThisFrame) _session.SetStance(_session.PlayerIsAttacker, TrenchStance.Garrison);
                else if (kb.digit2Key.wasPressedThisFrame) _session.SetStance(_session.PlayerIsAttacker, TrenchStance.Defend);
                else if (kb.digit3Key.wasPressedThisFrame) _session.SetStance(_session.PlayerIsAttacker, TrenchStance.Attack);
            }
        }

        private void EnsureBuilt()
        {
            if (_overlayRoot != null) return;
            if (rootCanvas == null) rootCanvas = FindAnyObjectByType<Canvas>();
            if (rootCanvas == null) return;

            _sfxSource = gameObject.GetComponent<AudioSource>();
            if (_sfxSource == null) _sfxSource = gameObject.AddComponent<AudioSource>();
            _sfxSource.playOnAwake = false;
            _sfxSource.volume = 0.4f;

            _overlayRoot = UIBuilderHelper.CreatePanel(rootCanvas.transform, "TacticalClashOverlay", new Color(0.08f, 0.07f, 0.06f, 0.88f), false);
            UIBuilderHelper.StretchFill(_overlayRoot);
            _overlayRoot.gameObject.SetActive(false);

            _arenaPanel = UIBuilderHelper.CreatePanel(_overlayRoot, "ArenaFrame", UIBuilderHelper.ParchmentBg);
            _arenaPanel.anchorMin = new Vector2(0.04f, 0.05f);
            _arenaPanel.anchorMax = new Vector2(0.96f, 0.95f);
            _arenaPanel.offsetMin = Vector2.zero;
            _arenaPanel.offsetMax = Vector2.zero;

            BuildTopTrainingBar();
            BuildTrenchField();
            BuildBottomCommandBar();
            BuildModals();
        }

        private void BuildTopTrainingBar()
        {
            var top = UIBuilderHelper.CreatePanel(_arenaPanel, "TopTrainAndStatusBar", UIBuilderHelper.ParchmentDark, false);
            top.anchorMin = new Vector2(0f, 0.78f);
            top.anchorMax = new Vector2(1f, 1f);
            top.offsetMin = Vector2.zero;
            top.offsetMax = Vector2.zero;

            _battleTitleText = UIBuilderHelper.CreateText(top, "BattleTitle", "TRENCH BATTLE", 18f, UIBuilderHelper.InkDark, FontStyles.Bold);
            _battleTitleText.rectTransform.anchorMin = new Vector2(0.02f, 0.72f);
            _battleTitleText.rectTransform.anchorMax = new Vector2(0.45f, 0.96f);
            _battleTitleText.rectTransform.offsetMin = Vector2.zero;
            _battleTitleText.rectTransform.offsetMax = Vector2.zero;

            _reserveStatusText = UIBuilderHelper.CreateText(top, "ReserveText", "Army Pool: 0", 14f, UIBuilderHelper.AccentCrimson, FontStyles.Bold, TextAlignmentOptions.Right);
            _reserveStatusText.rectTransform.anchorMin = new Vector2(0.45f, 0.72f);
            _reserveStatusText.rectTransform.anchorMax = new Vector2(0.86f, 0.96f);
            _reserveStatusText.rectTransform.offsetMin = Vector2.zero;
            _reserveStatusText.rectTransform.offsetMax = Vector2.zero;

            var retreatBtn = UIBuilderHelper.CreateButton(top, "RetreatBtn", "RETREAT",
                UIBuilderHelper.AccentCrimson, UIBuilderHelper.InkLight, OnRetreatClicked, 13f);
            var rRt = retreatBtn.GetComponent<RectTransform>();
            rRt.anchorMin = new Vector2(0.88f, 0.70f);
            rRt.anchorMax = new Vector2(0.985f, 0.95f);
            rRt.offsetMin = Vector2.zero;
            rRt.offsetMax = Vector2.zero;

            var trainRow = new GameObject("TrainButtonsRow", typeof(RectTransform), typeof(HorizontalLayoutGroup));
            trainRow.transform.SetParent(top, false);
            var trRt = trainRow.GetComponent<RectTransform>();
            trRt.anchorMin = new Vector2(0.015f, 0.08f);
            trRt.anchorMax = new Vector2(0.54f, 0.66f);
            trRt.offsetMin = Vector2.zero;
            trRt.offsetMax = Vector2.zero;
            var hlg = trainRow.GetComponent<HorizontalLayoutGroup>();
            hlg.spacing = 6f;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;

            _trainButtons.Clear();
            _trainProgressFills.Clear();
            _trainQueueTexts.Clear();

            AddTrainButton(trRt, UnitCategory.Infantry, "INFANTRY\n<size=11>1,000 Men (2.0s)</size>");
            AddTrainButton(trRt, UnitCategory.Cavalry, "CAVALRY\n<size=11>500 Men (2.5s)</size>");
            AddTrainButton(trRt, UnitCategory.Artillery, "ARTILLERY\n<size=11>250 Men (3.5s)</size>");
            AddTrainButton(trRt, UnitCategory.Tank, "TANK\n<size=11>100 Men (5.0s)</size>");

            UIBuilderHelper.CreateButton(trRt, "CallReservesBtn", "+10K\nRESERVES",
                UIBuilderHelper.AccentBrass, UIBuilderHelper.InkDark, OnCallReservesClicked, 12f);

            CreateHqStatusMeter(top, "AtkMeters", true, 0.56f, 0.765f, out _atkHqFill, out _atkMoraleFill, out _atkStatsText);
            CreateHqStatusMeter(top, "DefMeters", false, 0.78f, 0.985f, out _defHqFill, out _defMoraleFill, out _defStatsText);
        }

        private void AddTrainButton(Transform parent, UnitCategory cat, string label)
        {
            var btn = UIBuilderHelper.CreateButton(parent, $"Train_{cat}", label,
                UIBuilderHelper.ParchmentBg, UIBuilderHelper.InkDark, () => OnTrainClicked(cat), 12f);
            _trainButtons.Add(btn);

            var fillBg = UIBuilderHelper.CreatePanel(btn.transform, "QueueProgressBg", new Color(0.25f, 0.20f, 0.16f, 0.35f), false);
            fillBg.anchorMin = new Vector2(0.04f, 0.04f);
            fillBg.anchorMax = new Vector2(0.96f, 0.16f);
            fillBg.offsetMin = Vector2.zero;
            fillBg.offsetMax = Vector2.zero;
            fillBg.GetComponent<Image>().raycastTarget = false;

            var fill = UIBuilderHelper.CreatePanel(fillBg, "Fill", UIBuilderHelper.AccentOlive, false);
            fill.anchorMin = Vector2.zero;
            fill.anchorMax = new Vector2(0f, 1f);
            fill.offsetMin = Vector2.zero;
            fill.offsetMax = Vector2.zero;
            fill.GetComponent<Image>().raycastTarget = false;
            _trainProgressFills.Add(fill);

            var qTxt = UIBuilderHelper.CreateText(btn.transform, "QueueCount", "", 11f, UIBuilderHelper.AccentCrimson, FontStyles.Bold, TextAlignmentOptions.TopRight);
            qTxt.rectTransform.anchorMin = new Vector2(0.55f, 0.65f);
            qTxt.rectTransform.anchorMax = new Vector2(0.95f, 0.96f);
            qTxt.rectTransform.offsetMin = Vector2.zero;
            qTxt.rectTransform.offsetMax = Vector2.zero;
            _trainQueueTexts.Add(qTxt);
        }

        private void CreateHqStatusMeter(Transform parent, string name, bool isAttacker, float xMin, float xMax,
            out RectTransform hqFill, out RectTransform moraleFill, out TextMeshProUGUI statsTxt)
        {
            var box = UIBuilderHelper.CreatePanel(parent, name, UIBuilderHelper.ParchmentBg, true);
            box.anchorMin = new Vector2(xMin, 0.08f);
            box.anchorMax = new Vector2(xMax, 0.66f);
            box.offsetMin = Vector2.zero;
            box.offsetMax = Vector2.zero;

            statsTxt = UIBuilderHelper.CreateText(box, "Lbl", "", 11.5f, UIBuilderHelper.InkDark, FontStyles.Bold);
            statsTxt.enableAutoSizing = true;
            statsTxt.fontSizeMin = 8.5f;
            statsTxt.fontSizeMax = 12f;
            statsTxt.rectTransform.anchorMin = new Vector2(0.04f, 0.56f);
            statsTxt.rectTransform.anchorMax = new Vector2(0.96f, 0.95f);
            statsTxt.rectTransform.offsetMin = Vector2.zero;
            statsTxt.rectTransform.offsetMax = Vector2.zero;

            var hqBg = UIBuilderHelper.CreatePanel(box, "HqBg", new Color(0.18f, 0.15f, 0.12f, 0.9f), false);
            hqBg.anchorMin = new Vector2(0.04f, 0.30f);
            hqBg.anchorMax = new Vector2(0.96f, 0.50f);
            hqBg.offsetMin = Vector2.zero;
            hqBg.offsetMax = Vector2.zero;
            hqFill = UIBuilderHelper.CreatePanel(hqBg, "Fill", isAttacker ? UIBuilderHelper.AccentOlive : UIBuilderHelper.AccentCrimson, false);
            UIBuilderHelper.StretchFill(hqFill, 1f);

            var morBg = UIBuilderHelper.CreatePanel(box, "MoraleBg", new Color(0.18f, 0.15f, 0.12f, 0.9f), false);
            morBg.anchorMin = new Vector2(0.04f, 0.08f);
            morBg.anchorMax = new Vector2(0.96f, 0.24f);
            morBg.offsetMin = Vector2.zero;
            morBg.offsetMax = Vector2.zero;
            moraleFill = UIBuilderHelper.CreatePanel(morBg, "Fill", UIBuilderHelper.AccentBrass, false);
            UIBuilderHelper.StretchFill(moraleFill, 1f);
        }

        private void BuildTrenchField()
        {

            _battlefieldRt = UIBuilderHelper.CreatePanel(_arenaPanel, "TrenchBattlefield", new Color(0.36f, 0.34f, 0.30f, 1f), true);
            _battlefieldRt.anchorMin = new Vector2(0.015f, 0.19f);
            _battlefieldRt.anchorMax = new Vector2(0.985f, 0.765f);
            _battlefieldRt.offsetMin = Vector2.zero;
            _battlefieldRt.offsetMax = Vector2.zero;
            _battlefieldSkyImg = _battlefieldRt.GetComponent<Image>();

            var horizonGo = new GameObject("HorizonScenery", typeof(RectTransform), typeof(Image));
            horizonGo.transform.SetParent(_battlefieldRt, false);
            var hRt = horizonGo.GetComponent<RectTransform>();
            hRt.anchorMin = new Vector2(0f, 0.56f);
            hRt.anchorMax = new Vector2(1f, 0.86f);
            hRt.offsetMin = Vector2.zero;
            hRt.offsetMax = Vector2.zero;
            _horizonImg = horizonGo.GetComponent<Image>();
            _horizonImg.raycastTarget = false;

            var ground = UIBuilderHelper.CreatePanel(_battlefieldRt, "BattlefieldGround", new Color(0.28f, 0.22f, 0.16f, 1f), false);
            ground.anchorMin = new Vector2(0f, 0f);
            ground.anchorMax = new Vector2(1f, 0.62f);
            ground.offsetMin = Vector2.zero;
            ground.offsetMax = Vector2.zero;
            _groundImg = ground.GetComponent<Image>();
            _groundImg.raycastTarget = false;

            _trenchLineRoots.Clear();
            _trenchLineImgs.Clear();
            _trenchSandbagImgs.Clear();
            _trenchWireRoots.Clear();
            _trenchBannerImgs.Clear();
            _barbedWireSprite = BuildBarbedWireSprite();

            float[] tx = { 0.24f, 0.50f, 0.76f };
            for (int i = 0; i < tx.Length; i++)
            {
                var trench = UIBuilderHelper.CreatePanel(_battlefieldRt, $"TrenchLine_{i}", new Color(0.20f, 0.15f, 0.11f, 1f), true);
                trench.anchorMin = new Vector2(tx[i] - 0.022f, 0.04f);
                trench.anchorMax = new Vector2(tx[i] + 0.022f, 0.64f);
                trench.offsetMin = Vector2.zero;
                trench.offsetMax = Vector2.zero;
                var trenchImg = trench.GetComponent<Image>();
                trenchImg.raycastTarget = false;
                _trenchLineRoots.Add(trench.gameObject);
                _trenchLineImgs.Add(trenchImg);

                var sandbag = UIBuilderHelper.CreatePanel(trench, "Sandbags", new Color(0.58f, 0.50f, 0.38f, 1f), false);
                sandbag.anchorMin = new Vector2(-0.18f, 0.85f);
                sandbag.anchorMax = new Vector2(1.18f, 1.03f);
                sandbag.offsetMin = Vector2.zero;
                sandbag.offsetMax = Vector2.zero;
                var sbImg = sandbag.GetComponent<Image>();
                sbImg.raycastTarget = false;
                _trenchSandbagImgs.Add(sbImg);

                var wireGo = new GameObject("BarbedWire", typeof(RectTransform), typeof(Image));
                wireGo.transform.SetParent(trench, false);
                var wRt = wireGo.GetComponent<RectTransform>();
                wRt.anchorMin = new Vector2(-0.95f, 0.06f);
                wRt.anchorMax = new Vector2(-0.15f, 0.94f);
                wRt.offsetMin = Vector2.zero;
                wRt.offsetMax = Vector2.zero;
                var wImg = wireGo.GetComponent<Image>();
                wImg.sprite = _barbedWireSprite;
                wImg.raycastTarget = false;
                _trenchWireRoots.Add(wireGo);

                var banner = UIBuilderHelper.CreatePanel(trench, "TrenchOwnerFlag", UIBuilderHelper.AccentBrass, false);
                banner.anchorMin = new Vector2(0.1f, 1.04f);
                banner.anchorMax = new Vector2(0.9f, 1.15f);
                banner.offsetMin = Vector2.zero;
                banner.offsetMax = Vector2.zero;
                _trenchBannerImgs.Add(banner.GetComponent<Image>());
            }

            BuildBunkerVisual(_battlefieldRt, true, out _atkBunkerImg, out _atkBunkerFlag, out _);
            BuildBunkerVisual(_battlefieldRt, false, out _defBunkerImg, out _defBunkerFlag, out _defWhiteFlagIcon);

            _dilemmaBannerText = UIBuilderHelper.CreateText(_battlefieldRt, "DilemmaText", "", 16f,
                new Color(0.98f, 0.85f, 0.35f, 1f), FontStyles.Bold, TextAlignmentOptions.Center);
            _dilemmaBannerText.rectTransform.anchorMin = new Vector2(0.22f, 0.76f);
            _dilemmaBannerText.rectTransform.anchorMax = new Vector2(0.78f, 0.96f);
            _dilemmaBannerText.rectTransform.offsetMin = Vector2.zero;
            _dilemmaBannerText.rectTransform.offsetMax = Vector2.zero;
        }

        private void ApplyBattlefieldEnvironment(string terrain, int trenchLevel)
        {
            string t = string.IsNullOrEmpty(terrain) ? "Plains" : terrain;
            bool hasTrench = trenchLevel > 0;

            Color skyCol;
            Color groundCol;
            switch (t)
            {
                case "Desert":
                    skyCol = new Color(0.82f, 0.69f, 0.48f, 1f);
                    groundCol = new Color(0.76f, 0.61f, 0.37f, 1f);
                    break;
                case "Jungle":
                    skyCol = new Color(0.36f, 0.48f, 0.40f, 1f);
                    groundCol = new Color(0.20f, 0.29f, 0.16f, 1f);
                    break;
                case "Forest":
                    skyCol = new Color(0.45f, 0.53f, 0.56f, 1f);
                    groundCol = hasTrench ? new Color(0.27f, 0.25f, 0.17f, 1f) : new Color(0.25f, 0.34f, 0.20f, 1f);
                    break;
                case "Mountains":
                    skyCol = new Color(0.50f, 0.58f, 0.66f, 1f);
                    groundCol = new Color(0.34f, 0.32f, 0.29f, 1f);
                    break;
                case "Hills":
                    skyCol = new Color(0.58f, 0.54f, 0.46f, 1f);
                    groundCol = hasTrench ? new Color(0.35f, 0.29f, 0.20f, 1f) : new Color(0.42f, 0.38f, 0.24f, 1f);
                    break;
                case "Tundra":
                    skyCol = new Color(0.64f, 0.71f, 0.76f, 1f);
                    groundCol = new Color(0.76f, 0.80f, 0.84f, 1f);
                    break;
                default:
                    skyCol = hasTrench ? new Color(0.38f, 0.36f, 0.32f, 1f) : new Color(0.54f, 0.63f, 0.68f, 1f);
                    groundCol = hasTrench ? new Color(0.30f, 0.24f, 0.17f, 1f) : new Color(0.36f, 0.45f, 0.25f, 1f);
                    break;
            }

            if (_battlefieldSkyImg != null) _battlefieldSkyImg.color = skyCol;
            if (_groundImg != null) _groundImg.color = groundCol;
            if (_horizonImg != null)
            {
                if (!_horizonSpriteCache.TryGetValue(t, out var sp))
                {
                    sp = BuildHorizonScenerySprite(t);
                    _horizonSpriteCache[t] = sp;
                }
                _horizonImg.sprite = sp;
                _horizonImg.color = Color.white;
            }

            for (int i = 0; i < _trenchLineRoots.Count; i++)
            {
                _trenchLineRoots[i].SetActive(hasTrench);
                if (!hasTrench) continue;

                bool isConcrete = trenchLevel >= 3;
                _trenchLineImgs[i].color = isConcrete
                    ? new Color(0.28f, 0.29f, 0.30f, 1f)
                    : (t == "Desert" ? new Color(0.45f, 0.34f, 0.20f, 1f) : new Color(0.20f, 0.15f, 0.11f, 1f));
                _trenchSandbagImgs[i].color = isConcrete
                    ? new Color(0.64f, 0.66f, 0.64f, 1f)
                    : (t == "Tundra" ? new Color(0.84f, 0.87f, 0.90f, 1f) : new Color(0.66f, 0.56f, 0.40f, 1f));

                bool showWire = trenchLevel >= 2 && (trenchLevel >= 3 || i >= 1);
                _trenchWireRoots[i].SetActive(showWire);
            }

            if (_atkBunkerImg != null)
                _atkBunkerImg.color = hasTrench ? new Color(0.24f, 0.22f, 0.19f, 1f) : new Color(0.42f, 0.38f, 0.29f, 1f);
            if (_defBunkerImg != null)
            {
                _defBunkerImg.color = trenchLevel switch
                {
                    0 => new Color(0.44f, 0.38f, 0.28f, 1f),
                    1 => new Color(0.28f, 0.24f, 0.19f, 1f),
                    2 => new Color(0.32f, 0.30f, 0.26f, 1f),
                    _ => new Color(0.46f, 0.48f, 0.47f, 1f)
                };
            }
        }

        private static Sprite BuildHorizonScenerySprite(string terrain)
        {
            const int w = 256;
            const int h = 64;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };
            var px = new Color32[w * h];
            Color32 clear = new Color32(0, 0, 0, 0);
            for (int i = 0; i < px.Length; i++) px[i] = clear;

            Color32 backCol;
            Color32 frontCol;
            Color32 accentCol;
            switch (terrain)
            {
                case "Desert":
                    backCol = new Color32(198, 158, 96, 235);
                    frontCol = new Color32(174, 134, 74, 255);
                    accentCol = new Color32(82, 108, 56, 255);
                    break;
                case "Jungle":
                    backCol = new Color32(36, 62, 34, 240);
                    frontCol = new Color32(24, 46, 22, 255);
                    accentCol = new Color32(52, 86, 44, 255);
                    break;
                case "Forest":
                    backCol = new Color32(46, 64, 44, 235);
                    frontCol = new Color32(32, 48, 30, 255);
                    accentCol = new Color32(26, 40, 24, 255);
                    break;
                case "Mountains":
                    backCol = new Color32(94, 102, 112, 240);
                    frontCol = new Color32(68, 72, 78, 255);
                    accentCol = new Color32(228, 234, 240, 255);
                    break;
                case "Tundra":
                    backCol = new Color32(178, 190, 200, 240);
                    frontCol = new Color32(150, 164, 176, 255);
                    accentCol = new Color32(64, 82, 78, 255);
                    break;
                case "Hills":
                    backCol = new Color32(118, 108, 78, 235);
                    frontCol = new Color32(92, 84, 58, 255);
                    accentCol = new Color32(68, 74, 46, 255);
                    break;
                default:
                    backCol = new Color32(92, 104, 84, 220);
                    frontCol = new Color32(72, 84, 62, 245);
                    accentCol = new Color32(56, 68, 48, 255);
                    break;
            }

            for (int x = 0; x < w; x++)
            {
                float u = x / (float)w;
                float backH;
                float frontH;

                if (terrain == "Mountains")
                {
                    backH = 20f + Mathf.Abs(Mathf.Sin(u * 11f)) * 34f + Mathf.Abs(Mathf.Sin(u * 27f)) * 8f;
                    frontH = 12f + Mathf.Abs(Mathf.Sin(u * 17f + 1.2f)) * 22f;
                }
                else if (terrain == "Desert")
                {
                    backH = 14f + Mathf.Sin(u * 9f) * 10f + Mathf.Sin(u * 19f) * 4f;
                    frontH = 8f + Mathf.Sin(u * 13f + 2.0f) * 7f;
                }
                else if (terrain == "Forest" || terrain == "Jungle")
                {
                    backH = 18f + Mathf.Sin(u * 23f) * 8f + ((x * 13) % 9);
                    frontH = 12f + Mathf.Abs(Mathf.Sin(u * 45f)) * 12f;
                }
                else if (terrain == "Hills")
                {
                    backH = 16f + Mathf.Sin(u * 10f) * 11f + Mathf.Cos(u * 21f) * 5f;
                    frontH = 10f + Mathf.Sin(u * 16f + 1.0f) * 7f;
                }
                else
                {
                    backH = 10f + Mathf.Sin(u * 8f) * 5f;
                    frontH = 6f + Mathf.Sin(u * 15f + 0.7f) * 4f;
                }

                int bTop = Mathf.Clamp(Mathf.RoundToInt(backH), 1, h - 1);
                int fTop = Mathf.Clamp(Mathf.RoundToInt(frontH), 1, h - 1);

                for (int y = 0; y <= bTop; y++)
                {
                    Color32 c = backCol;
                    if (terrain == "Mountains" && y >= bTop - 8 && bTop > 34) c = accentCol;
                    px[y * w + x] = c;
                }
                for (int y = 0; y <= fTop; y++)
                    px[y * w + x] = frontCol;
            }

            if (terrain == "Desert" || terrain == "Forest" || terrain == "Jungle" || terrain == "Tundra")
            {
                int step = terrain == "Desert" ? 54 : 18;
                for (int tx = 14; tx < w - 14; tx += step)
                {
                    int baseY = 8;
                    int trunkH = terrain == "Desert" ? 16 : 12;
                    for (int dy = 0; dy < trunkH; dy++)
                    {
                        int yy = baseY + dy;
                        if (yy < h) px[yy * w + tx] = accentCol;
                    }
                    int crownY = baseY + trunkH;
                    for (int dx = -4; dx <= 4; dx++)
                    {
                        int xx = tx + dx;
                        int yy = crownY - Mathf.Abs(dx) / 2;
                        if (xx >= 0 && xx < w && yy >= 0 && yy < h)
                        {
                            px[yy * w + xx] = accentCol;
                            if (yy + 1 < h && Mathf.Abs(dx) <= 2) px[(yy + 1) * w + xx] = accentCol;
                        }
                    }
                }
            }

            tex.SetPixels32(px);
            tex.Apply(false, true);
            return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f);
        }

        private static Sprite BuildBarbedWireSprite()
        {
            const int w = 24;
            const int h = 96;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };
            var px = new Color32[w * h];
            Color32 clear = new Color32(0, 0, 0, 0);
            for (int i = 0; i < px.Length; i++) px[i] = clear;

            Color32 wire = new Color32(220, 226, 230, 235);
            Color32 post = new Color32(78, 66, 52, 255);
            for (int cy = 8; cy < h - 8; cy += 14)
            {
                for (int d = -6; d <= 6; d++)
                {
                    int x1 = 12 + d, y1 = cy + d;
                    int x2 = 12 + d, y2 = cy - d;
                    if (x1 >= 0 && x1 < w && y1 >= 0 && y1 < h) px[y1 * w + x1] = wire;
                    if (x2 >= 0 && x2 < w && y2 >= 0 && y2 < h) px[y2 * w + x2] = wire;
                }
                for (int dy = -2; dy <= 2; dy++)
                    px[(cy + dy) * w + 12] = post;
            }

            tex.SetPixels32(px);
            tex.Apply(false, true);
            return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f);
        }

        private void BuildBunkerVisual(Transform parent, bool isLeft, out Image bunkerImg, out Image flagImg, out RectTransform whiteFlag)
        {
            var bnk = UIBuilderHelper.CreatePanel(parent, isLeft ? "AttackerBunker" : "DefenderBunker",
                new Color(0.22f, 0.21f, 0.19f, 1f), true);
            bunkerImg = bnk.GetComponent<Image>();
            bnk.anchorMin = isLeft ? new Vector2(0.01f, 0.04f) : new Vector2(0.91f, 0.04f);
            bnk.anchorMax = isLeft ? new Vector2(0.09f, 0.68f) : new Vector2(0.99f, 0.68f);
            bnk.offsetMin = Vector2.zero;
            bnk.offsetMax = Vector2.zero;

            var flagGo = new GameObject("BunkerFlag", typeof(RectTransform), typeof(Image));
            flagGo.transform.SetParent(bnk, false);
            flagImg = flagGo.GetComponent<Image>();
            flagImg.preserveAspect = true;
            flagImg.raycastTarget = false;
            var fRt = flagGo.GetComponent<RectTransform>();
            fRt.anchorMin = new Vector2(0.15f, 0.55f);
            fRt.anchorMax = new Vector2(0.85f, 0.95f);
            fRt.offsetMin = Vector2.zero;
            fRt.offsetMax = Vector2.zero;

            whiteFlag = null;
            if (!isLeft)
            {
                whiteFlag = UIBuilderHelper.CreatePanel(bnk, "WhiteSurrenderFlag", Color.white, true);
                whiteFlag.anchorMin = new Vector2(0.15f, 1.04f);
                whiteFlag.anchorMax = new Vector2(0.85f, 1.24f);
                whiteFlag.offsetMin = Vector2.zero;
                whiteFlag.offsetMax = Vector2.zero;
                var wfTxt = UIBuilderHelper.CreateText(whiteFlag, "Lbl", "SURRENDER", 10f, UIBuilderHelper.InkDark, FontStyles.Bold, TextAlignmentOptions.Center);
                UIBuilderHelper.StretchFill(wfTxt.rectTransform, 1f);
                whiteFlag.gameObject.SetActive(false);
            }
        }

        private void BuildBottomCommandBar()
        {
            var bot = UIBuilderHelper.CreatePanel(_arenaPanel, "BottomCommandBar", UIBuilderHelper.ParchmentDark, false);
            bot.anchorMin = new Vector2(0f, 0f);
            bot.anchorMax = new Vector2(1f, 0.175f);
            bot.offsetMin = Vector2.zero;
            bot.offsetMax = Vector2.zero;

            var stanceGroup = new GameObject("StanceGroup", typeof(RectTransform), typeof(HorizontalLayoutGroup));
            stanceGroup.transform.SetParent(bot, false);
            var sgRt = stanceGroup.GetComponent<RectTransform>();
            sgRt.anchorMin = new Vector2(0.015f, 0.12f);
            sgRt.anchorMax = new Vector2(0.42f, 0.88f);
            sgRt.offsetMin = Vector2.zero;
            sgRt.offsetMax = Vector2.zero;
            var hlg = stanceGroup.GetComponent<HorizontalLayoutGroup>();
            hlg.spacing = 6f;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;

            _garrisonBtn = UIBuilderHelper.CreateButton(sgRt, "StanceGarrison",
                "[1] GARRISON\n<size=11>Bunker & Base MG</size>",
                UIBuilderHelper.ParchmentBg, UIBuilderHelper.InkDark, () => { if (_session != null) _session.SetStance(_session.PlayerIsAttacker, TrenchStance.Garrison); }, 12.5f);
            _defendBtn = UIBuilderHelper.CreateButton(sgRt, "StanceDefend",
                "[2] DEFEND\n<size=11>Hold Trench + MG</size>",
                UIBuilderHelper.AccentOlive, UIBuilderHelper.InkLight, () => { if (_session != null) _session.SetStance(_session.PlayerIsAttacker, TrenchStance.Defend); }, 12.5f);
            _attackBtn = UIBuilderHelper.CreateButton(sgRt, "StanceAttack",
                "[3] ATTACK\n<size=11>Over the Top!</size>",
                UIBuilderHelper.AccentCrimson, UIBuilderHelper.InkLight, () => { if (_session != null) _session.SetStance(_session.PlayerIsAttacker, TrenchStance.Attack); }, 12.5f);

            var manualBox = UIBuilderHelper.CreatePanel(bot, "ManualControlBox", UIBuilderHelper.ParchmentBg, true);
            manualBox.anchorMin = new Vector2(0.435f, 0.12f);
            manualBox.anchorMax = new Vector2(0.735f, 0.88f);
            manualBox.offsetMin = Vector2.zero;
            manualBox.offsetMax = Vector2.zero;

            _manualHintText = UIBuilderHelper.CreateText(manualBox, "ManualHint", "Click a friendly Countryball for Manual Control", 12f,
                UIBuilderHelper.InkDark, FontStyles.Bold, TextAlignmentOptions.Center);
            _manualHintText.rectTransform.anchorMin = new Vector2(0.03f, 0.50f);
            _manualHintText.rectTransform.anchorMax = new Vector2(0.97f, 0.94f);
            _manualHintText.rectTransform.offsetMin = Vector2.zero;
            _manualHintText.rectTransform.offsetMax = Vector2.zero;

            _manualFireBtn = UIBuilderHelper.CreateButton(manualBox, "ManualFireBtn", "FIRE / GRENADE [Space]",
                UIBuilderHelper.AccentCrimson, UIBuilderHelper.InkLight, OnManualFireClicked, 11.5f);
            var mfRt = _manualFireBtn.GetComponent<RectTransform>();
            mfRt.anchorMin = new Vector2(0.03f, 0.08f);
            mfRt.anchorMax = new Vector2(0.62f, 0.46f);
            mfRt.offsetMin = Vector2.zero;
            mfRt.offsetMax = Vector2.zero;

            _releaseManualBtn = UIBuilderHelper.CreateButton(manualBox, "ReleaseBtn", "RELEASE [Esc]",
                UIBuilderHelper.ParchmentDark, UIBuilderHelper.InkDark, () => _session?.ReleaseManualUnit(), 11.5f);
            var rmRt = _releaseManualBtn.GetComponent<RectTransform>();
            rmRt.anchorMin = new Vector2(0.65f, 0.08f);
            rmRt.anchorMax = new Vector2(0.97f, 0.46f);
            rmRt.offsetMin = Vector2.zero;
            rmRt.offsetMax = Vector2.zero;

            var logBox = UIBuilderHelper.CreatePanel(bot, "LiveLogBox", UIBuilderHelper.ParchmentBg, true);
            logBox.anchorMin = new Vector2(0.75f, 0.12f);
            logBox.anchorMax = new Vector2(0.985f, 0.88f);
            logBox.offsetMin = Vector2.zero;
            logBox.offsetMax = Vector2.zero;
            _eventLogText = UIBuilderHelper.CreateText(logBox, "LogText", "", 11.5f, UIBuilderHelper.InkMuted);
            UIBuilderHelper.StretchFill(_eventLogText.rectTransform, 6f);
        }

        private void BuildModals()
        {

            _surrenderModal = UIBuilderHelper.CreatePanel(_arenaPanel, "AiSurrenderModal", UIBuilderHelper.ParchmentBg);
            _surrenderModal.anchorMin = new Vector2(0.28f, 0.28f);
            _surrenderModal.anchorMax = new Vector2(0.72f, 0.72f);
            _surrenderModal.offsetMin = Vector2.zero;
            _surrenderModal.offsetMax = Vector2.zero;
            _surrenderModal.gameObject.SetActive(false);

            var sHdr = UIBuilderHelper.CreateText(_surrenderModal, "Title", "ENEMY OFFERS SURRENDER", 22f,
                UIBuilderHelper.InkDark, FontStyles.Bold, TextAlignmentOptions.Center);
            sHdr.rectTransform.anchorMin = new Vector2(0.05f, 0.78f);
            sHdr.rectTransform.anchorMax = new Vector2(0.95f, 0.95f);
            sHdr.rectTransform.offsetMin = Vector2.zero;
            sHdr.rectTransform.offsetMax = Vector2.zero;

            _surrenderSummaryText = UIBuilderHelper.CreateText(_surrenderModal, "Summary", "", 15f,
                UIBuilderHelper.InkMuted, FontStyles.Normal, TextAlignmentOptions.Center);
            _surrenderSummaryText.rectTransform.anchorMin = new Vector2(0.06f, 0.34f);
            _surrenderSummaryText.rectTransform.anchorMax = new Vector2(0.94f, 0.75f);
            _surrenderSummaryText.rectTransform.offsetMin = Vector2.zero;
            _surrenderSummaryText.rectTransform.offsetMax = Vector2.zero;

            var acceptBtn = UIBuilderHelper.CreateButton(_surrenderModal, "AcceptSurrenderBtn", "ACCEPT SURRENDER\n(Capture Province)",
                UIBuilderHelper.AccentOlive, UIBuilderHelper.InkLight, () => RespondSurrender(true), 14f);
            var aRt = acceptBtn.GetComponent<RectTransform>();
            aRt.anchorMin = new Vector2(0.06f, 0.08f);
            aRt.anchorMax = new Vector2(0.48f, 0.28f);
            aRt.offsetMin = Vector2.zero;
            aRt.offsetMax = Vector2.zero;

            var refuseBtn = UIBuilderHelper.CreateButton(_surrenderModal, "RefuseSurrenderBtn", "NO QUARTER\n(Fight On)",
                UIBuilderHelper.AccentCrimson, UIBuilderHelper.InkLight, () => RespondSurrender(false), 14f);
            var refRt = refuseBtn.GetComponent<RectTransform>();
            refRt.anchorMin = new Vector2(0.52f, 0.08f);
            refRt.anchorMax = new Vector2(0.94f, 0.28f);
            refRt.offsetMin = Vector2.zero;
            refRt.offsetMax = Vector2.zero;

            _postBattleModal = UIBuilderHelper.CreatePanel(_arenaPanel, "PostBattleModal", UIBuilderHelper.ParchmentBg);
            _postBattleModal.anchorMin = new Vector2(0.25f, 0.25f);
            _postBattleModal.anchorMax = new Vector2(0.75f, 0.75f);
            _postBattleModal.offsetMin = Vector2.zero;
            _postBattleModal.offsetMax = Vector2.zero;
            _postBattleModal.gameObject.SetActive(false);

            _postBattleSummaryText = UIBuilderHelper.CreateText(_postBattleModal, "Summary", "", 16f,
                UIBuilderHelper.InkDark, FontStyles.Normal, TextAlignmentOptions.Center);
            _postBattleSummaryText.rectTransform.anchorMin = new Vector2(0.06f, 0.26f);
            _postBattleSummaryText.rectTransform.anchorMax = new Vector2(0.94f, 0.94f);
            _postBattleSummaryText.rectTransform.offsetMin = Vector2.zero;
            _postBattleSummaryText.rectTransform.offsetMax = Vector2.zero;

            var doneBtn = UIBuilderHelper.CreateButton(_postBattleModal, "ReturnMapBtn", "RETURN TO WORLD MAP",
                UIBuilderHelper.AccentCrimson, UIBuilderHelper.InkLight, CloseArena, 17f);
            var dRt = doneBtn.GetComponent<RectTransform>();
            dRt.anchorMin = new Vector2(0.25f, 0.06f);
            dRt.anchorMax = new Vector2(0.75f, 0.22f);
            dRt.offsetMin = Vector2.zero;
            dRt.offsetMax = Vector2.zero;
        }

        private void SyncVisuals()
        {
            if (_session == null) return;

            var world = WorldStateManager.Instance;
            string playerCid = _session.PlayerIsAttacker ? _session.AttackerCountryId : _session.DefenderCountryId;
            int playerPool = _session.PlayerIsAttacker ? _session.AttackerPoolRemaining : _session.DefenderPoolRemaining;
            int nationalMp = world != null && world.Countries.TryGetValue(playerCid, out var pc) ? pc.Manpower : 0;
            string sideTag = _session.PlayerIsAttacker ? "ATTACKING" : "DEFENDING";
            _reserveStatusText.text =
                $"[{sideTag}] Field Reserve: {playerPool:N0}   |   National Manpower: {nationalMp:N0}   |   Active: {_session.GetActiveUnitCount(_session.PlayerIsAttacker)}/{TrenchBattleSession.MaxActiveBallsPerSide}";

            _atkHqFill.anchorMax = new Vector2(Mathf.Clamp01(_session.AttackerHqHp / _session.AttackerHqMaxHp), 1f);
            _defHqFill.anchorMax = new Vector2(Mathf.Clamp01(_session.DefenderHqHp / _session.DefenderHqMaxHp), 1f);
            _atkMoraleFill.anchorMax = new Vector2(Mathf.Clamp01(_session.AttackerMorale / 100f), 1f);
            _defMoraleFill.anchorMax = new Vector2(Mathf.Clamp01(_session.DefenderMorale / 100f), 1f);

            _atkStatsText.text = $"ATTACKER ({_session.AttackerCountryId})  |  Lost: {_session.AttackerSoldiersLost:N0}";
            _defStatsText.text = $"DEFENDER ({_session.DefenderCountryId})  |  Rem: {_session.DefenderPoolRemaining:N0} | Lost: {_session.DefenderSoldiersLost:N0}";

            var playerQueue = _session.PlayerIsAttacker ? _session.AttackerQueue : _session.DefenderQueue;
            UnitCategory[] cats = { UnitCategory.Infantry, UnitCategory.Cavalry, UnitCategory.Artillery, UnitCategory.Tank };
            for (int i = 0; i < cats.Length; i++)
            {
                int qCount = 0;
                float firstProg = 0f;
                foreach (var q in playerQueue)
                {
                    if (q.Category == cats[i])
                    {
                        if (qCount == 0) firstProg = Mathf.Clamp01(q.Elapsed / q.Duration);
                        qCount++;
                    }
                }
                _trainProgressFills[i].anchorMax = new Vector2(firstProg, 1f);
                _trainQueueTexts[i].text = qCount > 0 ? $"x{qCount}" : string.Empty;
            }

            for (int i = 0; i < _trenchBannerImgs.Count && i < _session.TrenchOwners.Length; i++)
            {
                int ow = _session.TrenchOwners[i];
                _trenchBannerImgs[i].color = ow == 1
                    ? UIBuilderHelper.AccentOlive
                    : ow == -1 ? UIBuilderHelper.AccentCrimson : UIBuilderHelper.AccentBrass;
            }

            _dilemmaBannerText.text = _session.AiDilemmaMessage;
            _defWhiteFlagIcon.gameObject.SetActive(
                _session.AiDilemma == AiDilemmaOutcome.OfferedSurrender || _session.EndedBySurrender);

            SyncStanceAndManualUI();
            SyncUnitsAndProjectiles();
        }

        private void SyncStanceAndManualUI()
        {
            var playerStance = _session.PlayerIsAttacker ? _session.AttackerStance : _session.DefenderStance;
            _garrisonBtn.GetComponent<Image>().color = playerStance == TrenchStance.Garrison ? UIBuilderHelper.AccentBrass : UIBuilderHelper.ParchmentBg;
            _defendBtn.GetComponent<Image>().color = playerStance == TrenchStance.Defend ? UIBuilderHelper.AccentOlive : UIBuilderHelper.ParchmentBg;
            _attackBtn.GetComponent<Image>().color = playerStance == TrenchStance.Attack ? UIBuilderHelper.AccentCrimson : UIBuilderHelper.ParchmentBg;

            bool hasManual = _session.ControlledUnitId != -1;
            _manualFireBtn.gameObject.SetActive(hasManual);
            _releaseManualBtn.gameObject.SetActive(hasManual);
            _manualHintText.text = hasManual
                ? "MANUAL CONTROL ACTIVE: [A/D] Move  |  [Space] Fire / Grenade"
                : "Click any friendly Countryball to control manually";
        }

        private void SyncUnitsAndProjectiles()
        {
            var seenIds = new HashSet<int>();
            foreach (var u in _session.Units)
            {
                seenIds.Add(u.InstanceId);
                if (!_unitVisuals.TryGetValue(u.InstanceId, out var slot))
                {
                    slot = AcquireUnitSlot();
                    _unitVisuals[u.InstanceId] = slot;
                    ConfigureUnitSlotAppearance(slot, u);
                }

                slot.BoundUnitId = u.InstanceId;
                slot.Root.SetActive(true);

                float animBob = 0f;
                if (u.AnimState == TrenchUnitAnimState.Charging)
                    animBob = Mathf.Abs(Mathf.Sin(Time.time * 12f + u.InstanceId)) * 0.03f;
                else if (u.AnimState == TrenchUnitAnimState.DefendingMG && u.IsFiringFlash)
                    animBob = -0.01f;

                float yNorm = 0.28f + u.LaneOffsetY * 0.14f + animBob;
                slot.Rt.anchorMin = new Vector2(u.PositionX, yNorm);
                slot.Rt.anchorMax = new Vector2(u.PositionX, yNorm);

                float sizePx = u.Category == UnitCategory.Tank ? 56f : (u.Category == UnitCategory.Cavalry ? 46f : 40f);
                slot.Rt.sizeDelta = new Vector2(sizePx, sizePx);

                slot.HpFill.anchorMax = new Vector2(Mathf.Clamp01(u.Hp / Mathf.Max(1f, u.MaxHp)), 1f);
                slot.MuzzleFlash.SetActive(u.IsFiringFlash);
                slot.ManualHalo.SetActive(u.IsAttacker == _session.PlayerIsAttacker && u.InstanceId == _session.ControlledUnitId);
                slot.BallImg.color = u.AnimState == TrenchUnitAnimState.InsideBunker ? new Color(1f, 1f, 1f, 0.45f) : Color.white;
            }

            var toRemove = new List<int>();
            foreach (var kv in _unitVisuals)
            {
                if (!seenIds.Contains(kv.Key))
                    toRemove.Add(kv.Key);
            }
            foreach (int id in toRemove)
            {
                var slot = _unitVisuals[id];
                _unitVisuals.Remove(id);
                slot.Root.SetActive(false);
                _unitPool.Push(slot);
            }

            int pIdx = 0;
            foreach (var proj in _session.Projectiles)
            {
                RectTransform prt = GetProjectileRect(pIdx++);
                prt.gameObject.SetActive(true);
                float py = 0.30f + proj.CurrentY * 0.14f;
                prt.anchorMin = new Vector2(proj.CurrentX, py);
                prt.anchorMax = new Vector2(proj.CurrentX, py);
                if (proj.IsArtilleryShell)
                {
                    prt.sizeDelta = new Vector2(12f, 12f);
                    prt.GetComponent<Image>().color = new Color(0.18f, 0.16f, 0.14f, 1f);
                }
                else if (proj.IsGrenade)
                {
                    prt.sizeDelta = new Vector2(10f, 10f);
                    prt.GetComponent<Image>().color = UIBuilderHelper.AccentOlive;
                }
                else
                {
                    prt.sizeDelta = new Vector2(14f, 3f);
                    prt.GetComponent<Image>().color = new Color(1f, 0.88f, 0.28f, 1f);
                }
            }
            for (int i = pIdx; i < _projPool.Count; i++)
            {
                if (_projPool[i] != null) _projPool[i].gameObject.SetActive(false);
            }
        }

        private UnitVisualSlot AcquireUnitSlot()
        {
            if (_unitPool.Count > 0) return _unitPool.Pop();

            var go = new GameObject("TrenchUnitBall", typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(_battlefieldRt, false);
            var rt = go.GetComponent<RectTransform>();
            rt.pivot = new Vector2(0.5f, 0.5f);

            EnsureUnitAccessorySprites();

            var mountGo = new GameObject("CavalryMount", typeof(RectTransform), typeof(Image));
            mountGo.transform.SetParent(go.transform, false);
            var mountImg = mountGo.GetComponent<Image>();
            mountImg.sprite = _horseMountSprite;
            mountImg.preserveAspect = true;
            mountImg.raycastTarget = false;
            var mRt = mountGo.GetComponent<RectTransform>();
            mRt.anchorMin = new Vector2(-0.32f, -0.58f);
            mRt.anchorMax = new Vector2(1.32f, 0.28f);
            mRt.offsetMin = Vector2.zero;
            mRt.offsetMax = Vector2.zero;
            mountImg.enabled = false;

            var equipGo = new GameObject("ArtilleryCannon", typeof(RectTransform), typeof(Image));
            equipGo.transform.SetParent(go.transform, false);
            var equipImg = equipGo.GetComponent<Image>();
            equipImg.sprite = _artilleryCannonSprite;
            equipImg.preserveAspect = true;
            equipImg.raycastTarget = false;
            var eRt = equipGo.GetComponent<RectTransform>();
            eRt.anchorMin = new Vector2(0.45f, -0.22f);
            eRt.anchorMax = new Vector2(1.55f, 0.72f);
            eRt.offsetMin = Vector2.zero;
            eRt.offsetMax = Vector2.zero;
            equipImg.enabled = false;

            var haloGo = new GameObject("ManualHalo", typeof(RectTransform), typeof(Image));
            haloGo.transform.SetParent(go.transform, false);
            var haloImg = haloGo.GetComponent<Image>();
            haloImg.sprite = _selectionRingSprite;
            haloImg.color = new Color(1.0f, 0.88f, 0.25f, 0.95f);
            haloImg.preserveAspect = true;
            haloImg.raycastTarget = false;
            var haloRt = haloGo.GetComponent<RectTransform>();
            UIBuilderHelper.StretchFill(haloRt, -8f);
            haloGo.SetActive(false);

            var ballImg = go.GetComponent<Image>();
            ballImg.preserveAspect = true;

            var btn = go.GetComponent<Button>();
            var nav = btn.navigation;
            nav.mode = Navigation.Mode.None;
            btn.navigation = nav;

            var hatGo = new GameObject("Hat", typeof(RectTransform), typeof(Image));
            hatGo.transform.SetParent(go.transform, false);
            var hatImg = hatGo.GetComponent<Image>();
            hatImg.preserveAspect = true;
            hatImg.raycastTarget = false;
            var hRt = hatGo.GetComponent<RectTransform>();
            hRt.anchorMin = new Vector2(0.15f, 0.65f);
            hRt.anchorMax = new Vector2(0.85f, 1.15f);
            hRt.offsetMin = Vector2.zero;
            hRt.offsetMax = Vector2.zero;

            var roleGo = new GameObject("RoleIcon", typeof(RectTransform), typeof(Image));
            roleGo.transform.SetParent(go.transform, false);
            var roleImg = roleGo.GetComponent<Image>();
            roleImg.preserveAspect = true;
            roleImg.raycastTarget = false;
            var rRt = roleGo.GetComponent<RectTransform>();
            rRt.anchorMin = new Vector2(0.60f, -0.10f);
            rRt.anchorMax = new Vector2(1.05f, 0.35f);
            rRt.offsetMin = Vector2.zero;
            rRt.offsetMax = Vector2.zero;

            var hpBg = UIBuilderHelper.CreatePanel(go.transform, "HpBg", new Color(0.12f, 0.10f, 0.08f, 0.9f), false);
            hpBg.anchorMin = new Vector2(0.05f, -0.18f);
            hpBg.anchorMax = new Vector2(0.95f, -0.04f);
            hpBg.offsetMin = Vector2.zero;
            hpBg.offsetMax = Vector2.zero;
            hpBg.GetComponent<Image>().raycastTarget = false;
            var hpFill = UIBuilderHelper.CreatePanel(hpBg, "Fill", UIBuilderHelper.AccentOlive, false);
            UIBuilderHelper.StretchFill(hpFill);
            hpFill.GetComponent<Image>().raycastTarget = false;

            var flash = UIBuilderHelper.CreatePanel(go.transform, "MuzzleFlash", new Color(1f, 0.85f, 0.25f, 0.95f), false);
            flash.anchorMin = new Vector2(0.92f, 0.35f);
            flash.anchorMax = new Vector2(1.28f, 0.65f);
            flash.offsetMin = Vector2.zero;
            flash.offsetMax = Vector2.zero;
            flash.GetComponent<Image>().raycastTarget = false;
            flash.gameObject.SetActive(false);

            var slot = new UnitVisualSlot
            {
                Root = go,
                Rt = rt,
                ClickBtn = btn,
                BallImg = ballImg,
                MountImg = mountImg,
                EquipImg = equipImg,
                RoleIconImg = roleImg,
                HatImg = hatImg,
                HpFill = hpFill,
                MuzzleFlash = flash.gameObject,
                ManualHalo = haloGo
            };
            btn.onClick.AddListener(() => _session?.SelectManualUnit(slot.BoundUnitId));
            return slot;
        }

        private void ConfigureUnitSlotAppearance(UnitVisualSlot slot, TrenchUnitInstance u)
        {
            EnsureUnitAccessorySprites();
            var world = WorldStateManager.Instance;
            string cid = u.IsAttacker ? _session.AttackerCountryId : _session.DefenderCountryId;
            Sprite flagSprite = null;
            if (assetBank != null && world != null && world.Countries.TryGetValue(cid, out var c))
                flagSprite = assetBank.GetSprite(c.ActiveFlagKey);

            slot.MountImg.enabled = false;
            slot.EquipImg.enabled = false;

            if (u.Category == UnitCategory.Tank)
            {

                slot.BallImg.sprite = _ww1TankSprite;
                slot.BallImg.transform.localScale = new Vector3(u.IsAttacker ? 1f : -1f, 1f, 1f);
                slot.RoleIconImg.enabled = flagSprite != null;
                slot.RoleIconImg.sprite = flagSprite;
            }
            else
            {
                slot.BallImg.sprite = flagSprite;
                slot.BallImg.transform.localScale = Vector3.one;

                if (u.Category == UnitCategory.Cavalry)
                {
                    slot.MountImg.enabled = true;
                    slot.MountImg.sprite = _horseMountSprite;
                    slot.MountImg.rectTransform.localScale = new Vector3(u.IsAttacker ? 1f : -1f, 1f, 1f);
                }
                else if (u.Category == UnitCategory.Artillery)
                {
                    slot.EquipImg.enabled = true;
                    slot.EquipImg.sprite = _artilleryCannonSprite;
                    var eRt = slot.EquipImg.rectTransform;
                    eRt.anchorMin = u.IsAttacker ? new Vector2(0.45f, -0.22f) : new Vector2(-0.55f, -0.22f);
                    eRt.anchorMax = u.IsAttacker ? new Vector2(1.55f, 0.72f) : new Vector2(0.55f, 0.72f);
                    eRt.localScale = new Vector3(u.IsAttacker ? 1f : -1f, 1f, 1f);
                }

                string roleKey = u.Category switch
                {
                    UnitCategory.Cavalry => "ui_icon_cavalry",
                    UnitCategory.Artillery => "ui_icon_artillery",
                    _ => "ui_icon_infantry"
                };
                Sprite roleSp = assetBank != null ? assetBank.GetSprite(roleKey) : null;
                slot.RoleIconImg.enabled = roleSp != null;
                slot.RoleIconImg.sprite = roleSp;
            }

            GeneralRuntimeState leadingGen = u.IsAttacker ? _session.AttackerGeneral : _session.DefenderGeneral;
            if (leadingGen != null && u.Category != UnitCategory.Tank && assetBank != null)
            {
                string hatKey = $"acc_hat_{leadingGen.HatAccessory}";
                Sprite hatSp = assetBank.GetSprite(hatKey);
                slot.HatImg.enabled = hatSp != null;
                slot.HatImg.sprite = hatSp;
            }
            else
            {
                slot.HatImg.enabled = false;
            }

            slot.HpFill.GetComponent<Image>().color = (u.IsAttacker == _session.PlayerIsAttacker)
                ? UIBuilderHelper.AccentOlive : UIBuilderHelper.AccentCrimson;

            var fRt = slot.MuzzleFlash.GetComponent<RectTransform>();
            fRt.anchorMin = u.IsAttacker ? new Vector2(0.92f, 0.35f) : new Vector2(-0.28f, 0.35f);
            fRt.anchorMax = u.IsAttacker ? new Vector2(1.28f, 0.65f) : new Vector2(0.08f, 0.65f);
        }

        private void EnsureUnitAccessorySprites()
        {
            if (_selectionRingSprite == null) _selectionRingSprite = BuildSelectionRingSprite();
            if (_horseMountSprite == null) _horseMountSprite = BuildCavalryHorseSprite();
            if (_artilleryCannonSprite == null) _artilleryCannonSprite = BuildArtilleryCannonSprite();
            if (_ww1TankSprite == null) _ww1TankSprite = BuildTankUnitSprite();
        }

        private static Sprite BuildSelectionRingSprite()
        {
            const int s = 64;
            var tex = new Texture2D(s, s, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[s * s];
            float c = (s - 1) * 0.5f;
            for (int y = 0; y < s; y++)
            {
                for (int x = 0; x < s; x++)
                {
                    float d = Mathf.Sqrt((x - c) * (x - c) + (y - c) * (y - c));

                    float alpha = (d >= 24.5f && d <= 30.5f) ? 1f : 0f;
                    px[y * s + x] = new Color32(255, 224, 64, (byte)Mathf.RoundToInt(alpha * 255f));
                }
            }
            tex.SetPixels32(px);
            tex.Apply(false, true);
            return Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), 100f);
        }

        private static Sprite BuildCavalryHorseSprite()
        {
            const int w = 72, h = 44;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[w * h];
            Color32 coat = new Color32(116, 72, 42, 255);
            Color32 dark = new Color32(62, 36, 20, 255);
            Color32 saddle = new Color32(158, 122, 74, 255);

            void RectFill(int x0, int y0, int x1, int y1, Color32 c)
            {
                for (int y = y0; y <= y1; y++)
                    for (int x = x0; x <= x1; x++)
                        if (x >= 0 && x < w && y >= 0 && y < h) px[y * w + x] = c;
            }

            RectFill(16, 16, 52, 30, coat);
            RectFill(26, 26, 42, 32, saddle);
            RectFill(18, 2, 23, 16, dark);
            RectFill(26, 4, 31, 16, coat);
            RectFill(42, 4, 47, 16, coat);
            RectFill(49, 2, 54, 16, dark);
            RectFill(48, 24, 58, 38, coat);
            RectFill(54, 31, 68, 40, coat);
            RectFill(64, 32, 69, 36, dark);
            RectFill(8, 14, 16, 26, dark);

            tex.SetPixels32(px);
            tex.Apply(false, true);
            return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f);
        }

        private static Sprite BuildArtilleryCannonSprite()
        {
            const int w = 64, h = 44;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[w * h];
            Color32 steel = new Color32(66, 72, 74, 255);
            Color32 steelHi = new Color32(110, 118, 120, 255);
            Color32 wood = new Color32(118, 82, 46, 255);
            Color32 dark = new Color32(34, 32, 30, 255);

            void RectFill(int x0, int y0, int x1, int y1, Color32 c)
            {
                for (int y = y0; y <= y1; y++)
                    for (int x = x0; x <= x1; x++)
                        if (x >= 0 && x < w && y >= 0 && y < h) px[y * w + x] = c;
            }

            RectFill(6, 6, 28, 13, wood);
            for (int x = 18; x <= 60; x++)
            {
                int cy = 18 + (x - 18) / 4;
                RectFill(x, cy - 3, x, cy + 3, steel);
                RectFill(x, cy + 1, x, cy + 2, steelHi);
            }

            RectFill(34, 12, 39, 30, steelHi);

            int cx = 28, cyW = 14;
            for (int y = 2; y <= 26; y++)
            {
                for (int x = 16; x <= 40; x++)
                {
                    float d = Mathf.Sqrt((x - cx) * (x - cx) + (y - cyW) * (y - cyW));
                    if (d >= 8.5f && d <= 11.5f) px[y * w + x] = dark;
                    else if (d < 8.5f && (Mathf.Abs(x - cx) <= 1 || Mathf.Abs(y - cyW) <= 1)) px[y * w + x] = wood;
                    else if (d <= 3f) px[y * w + x] = steel;
                }
            }

            tex.SetPixels32(px);
            tex.Apply(false, true);
            return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f);
        }

        private static Sprite BuildTankUnitSprite()
        {
            const int w = 80, h = 48;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[w * h];
            Color32 hull = new Color32(94, 102, 82, 255);
            Color32 hullLight = new Color32(128, 136, 114, 255);
            Color32 tread = new Color32(42, 40, 38, 255);
            Color32 steel = new Color32(62, 66, 68, 255);

            void RectFill(int x0, int y0, int x1, int y1, Color32 c)
            {
                for (int y = y0; y <= y1; y++)
                    for (int x = x0; x <= x1; x++)
                        if (x >= 0 && x < w && y >= 0 && y < h) px[y * w + x] = c;
            }

            RectFill(8, 6, 70, 26, tread);
            RectFill(14, 11, 64, 22, hull);

            RectFill(16, 22, 62, 34, hull);
            RectFill(22, 32, 54, 39, hullLight);

            RectFill(42, 16, 56, 27, steel);
            RectFill(56, 20, 77, 25, steel);
            RectFill(56, 23, 76, 24, hullLight);

            for (int rx = 14; rx <= 64; rx += 10)
                RectFill(rx - 2, 8, rx + 2, 11, hullLight);

            tex.SetPixels32(px);
            tex.Apply(false, true);
            return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f);
        }

        private RectTransform GetProjectileRect(int idx)
        {
            while (_projPool.Count <= idx)
            {
                var p = UIBuilderHelper.CreatePanel(_battlefieldRt, $"Proj_{_projPool.Count}", Color.yellow, false);
                p.GetComponent<Image>().raycastTarget = false;
                _projPool.Add(p);
            }
            return _projPool[idx];
        }

        private void ClearAllUnitVisuals()
        {
            foreach (var slot in _unitVisuals.Values)
            {
                slot.Root.SetActive(false);
                _unitPool.Push(slot);
            }
            _unitVisuals.Clear();
            foreach (var p in _projPool)
                if (p != null) p.gameObject.SetActive(false);
        }

        private void OnTrainClicked(UnitCategory cat)
        {
            if (_session == null) return;
            if (!_session.QueueTrainReinforcement(_session.PlayerIsAttacker, cat, out string err))
                PushBattleLog(err);
        }

        private void OnCallReservesClicked()
        {
            if (_session == null) return;
            int drawn = _session.DrawNationalReserves(_session.PlayerIsAttacker, 10000);
            if (drawn <= 0) PushBattleLog("No national manpower reserves left.");
        }

        private void OnManualFireClicked()
        {
            if (_session == null || _session.ControlledUnitId == -1) return;
            _queuedUiManualFire = true;
        }

        private void OnRetreatClicked()
        {
            if (_session == null || _session.IsFinished) return;
            _session.TriggerPlayerRetreat();
            SyncVisuals();
            ShowPostBattleSummary();
        }

        private void HandleAiSurrenderOffered()
        {
            if (_session == null) return;
            int remainingEnemy = _session.DefenderPoolRemaining;
            foreach (var u in _session.Units)
                if (!u.IsAttacker) remainingEnemy += u.SoldiersRepresented;

            _surrenderSummaryText.text =
                $"Enemy garrison in <b>{_session.TargetProvince.Data.name}</b> has lost <b>{_session.DefenderSoldiersLost:N0}</b> soldiers.\n" +
                $"Remaining defenders (~{remainingEnemy:N0} men) are offering to surrender.\n\n" +
                "Accept surrender to claim the province immediately without further casualties?";
            _surrenderModal.gameObject.SetActive(true);
        }

        private void RespondSurrender(bool accept)
        {
            _surrenderModal.gameObject.SetActive(false);
            _session?.RespondToAiSurrender(accept);
            SyncVisuals();
            if (_session != null && _session.IsFinished) ShowPostBattleSummary();
        }

        private void ShowPostBattleSummary()
        {
            _surrenderModal.gameObject.SetActive(false);
            var rep = _session.FinalReport;
            bool playerWon = _session.PlayerIsAttacker ? _session.AttackerWon : !_session.AttackerWon;
            string verdict = playerWon ? "VICTORY" : "DEFEAT";
            string extra = _session.EndedBySurrender ? "\n(Enemy Surrendered)" : string.Empty;
            var playerPromo = _session.PlayerIsAttacker ? rep?.PromotedAttackerGeneral : rep?.PromotedDefenderGeneral;
            string promoTxt = playerPromo != null
                ? $"\n\n<b>NEW OFFICER PROMOTED:</b> {playerPromo.Name} ({playerPromo.Specialty})"
                : string.Empty;

            _postBattleSummaryText.text =
                $"<b>{verdict}: {_session.TargetProvince.Data.name}</b>{extra}\n" +
                $"{_session.ResultHeadline}\n\n" +
                $"Attacker Losses: <b>{_session.AttackerSoldiersLost:N0}</b> soldiers\n" +
                $"Defender Losses: <b>{_session.DefenderSoldiersLost:N0}</b> soldiers" +
                promoTxt;

            _postBattleModal.gameObject.SetActive(true);
        }

        private void PushBattleLog(string line)
        {
            if (string.IsNullOrEmpty(line)) return;
            _recentLogs.Enqueue(line);
            while (_recentLogs.Count > 3) _recentLogs.Dequeue();
            if (_eventLogText != null)
                _eventLogText.text = string.Join("\n", _recentLogs);
        }

        private void HandleAudioCue(string key)
        {
            if (key == "sfx_machinegun" && Time.unscaledTime - _lastAudioCueTime < 0.18f)
                return;
            _lastAudioCueTime = Time.unscaledTime;
            PlayClip(key);
        }

        private void PlayClip(string key)
        {
            if (AudioManager.Instance != null)
            {
                AudioManager.Instance.PlaySfx(key);
                return;
            }
            if (_sfxSource == null || assetBank == null) return;
            var clip = assetBank.GetAudio(key);
            if (clip != null) _sfxSource.PlayOneShot(clip);
        }

        private void CloseArena()
        {
            if (_session != null)
            {
                _session.OnBattleEventLog -= PushBattleLog;
                _session.OnAudioCueRequested -= HandleAudioCue;
                _session.OnAiSurrenderOffered -= HandleAiSurrenderOffered;
            }
            ClearAllUnitVisuals();
            if (_overlayRoot != null) _overlayRoot.gameObject.SetActive(false);
            if (GameClock.Instance != null && _savedSpeedBeforeBattle > 0)
                GameClock.Instance.SetSpeed(_savedSpeedBeforeBattle);
            _session = null;

            if (StrategicAiManager.Instance != null && StrategicAiManager.Instance.TryDequeueNextPlayerDefense(out var nextAtk))
            {
                GameClock.Instance?.SetSpeed(0);
                WorldMapFeatureModals.Instance?.ShowIncomingAttack(nextAtk);
            }
            WorldStateManager.Instance?.NotifyWorldChanged();
        }
    }
}
