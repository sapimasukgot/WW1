using System.Collections;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using WW1GrandStrategy.Core;
using WW1GrandStrategy.Simulation;

namespace WW1GrandStrategy.UI
{
    /// <summary>
    /// Arena 2D Tactical Clash (Best-of-5 RPS + Gamble Upsets) berlatar medan parit 1914.
    /// Menampilkan kedua Countryball beserta aksesoris jenderal, animasi bentrokan parit,
    /// efek suara tembakan/meriam/peluit, log ronde, dan ringkasan pasca-pertempuran.
    /// </summary>
    public class TacticalClashUI : MonoBehaviour
    {
        public static TacticalClashUI Instance { get; private set; }

        [SerializeField] private Canvas rootCanvas;
        [SerializeField] private GameAssetBank assetBank;

        private RectTransform _overlayRoot;
        private RectTransform _arenaPanel;
        private AudioSource _sfxSource;

        // Top & Scoreboard
        private TextMeshProUGUI _battleTitleText;
        private TextMeshProUGUI _scoreText;
        private TextMeshProUGUI _upsetBannerText;

        // Combatant Visuals
        private RectTransform _atkBallRt;
        private RectTransform _defBallRt;
        private Image _atkBallImg;
        private Image _defBallImg;
        private Image _atkPortraitImg;
        private Image _defPortraitImg;
        private TextMeshProUGUI _atkStatsText;
        private TextMeshProUGUI _defStatsText;
        private RectTransform _atkHpFill;
        private RectTransform _defHpFill;
        private TextMeshProUGUI _clashCenterText;

        // Controls & Log
        private TextMeshProUGUI _roundLogText;
        private RectTransform _stanceBar;
        private RectTransform _postBattleBar;
        private Button _offBtn;
        private Button _defBtn;
        private Button _spyBtn;
        private Button _autoFinishBtn;
        private Vector2 _atkBasePos;
        private Vector2 _defBasePos;

        private TacticalClashSession _session;
        private int _savedSpeedBeforeBattle;
        private bool _isAnimatingRound;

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

        private void EnsureBuilt()
        {
            if (_overlayRoot != null) return;
            if (rootCanvas == null) rootCanvas = FindAnyObjectByType<Canvas>();
            if (rootCanvas == null) return;

            _sfxSource = gameObject.GetComponent<AudioSource>();
            if (_sfxSource == null) _sfxSource = gameObject.AddComponent<AudioSource>();
            _sfxSource.playOnAwake = false;
            _sfxSource.volume = 0.45f;

            _overlayRoot = UIBuilderHelper.CreatePanel(rootCanvas.transform, "TacticalClashOverlay", new Color(0.08f, 0.07f, 0.06f, 0.84f), false);
            UIBuilderHelper.StretchFill(_overlayRoot);
            _overlayRoot.gameObject.SetActive(false);

            _arenaPanel = UIBuilderHelper.CreatePanel(_overlayRoot, "ArenaFrame", UIBuilderHelper.ParchmentBg);
            _arenaPanel.anchorMin = new Vector2(0.08f, 0.08f);
            _arenaPanel.anchorMax = new Vector2(0.92f, 0.92f);
            _arenaPanel.offsetMin = Vector2.zero;
            _arenaPanel.offsetMax = Vector2.zero;

            // Header Pertempuran
            var hdrBar = UIBuilderHelper.CreatePanel(_arenaPanel, "ArenaHeader", UIBuilderHelper.ParchmentDark, false);
            hdrBar.anchorMin = new Vector2(0f, 0.87f);
            hdrBar.anchorMax = new Vector2(1f, 1f);
            hdrBar.offsetMin = Vector2.zero;
            hdrBar.offsetMax = Vector2.zero;

            _battleTitleText = UIBuilderHelper.CreateText(hdrBar, "BattleTitle", "TACTICAL CLASH", 22f,
                UIBuilderHelper.InkDark, FontStyles.Bold, TextAlignmentOptions.Left);
            _battleTitleText.rectTransform.anchorMin = new Vector2(0.02f, 0.1f);
            _battleTitleText.rectTransform.anchorMax = new Vector2(0.62f, 0.9f);
            _battleTitleText.rectTransform.offsetMin = Vector2.zero;
            _battleTitleText.rectTransform.offsetMax = Vector2.zero;

            _scoreText = UIBuilderHelper.CreateText(hdrBar, "Scoreboard", "ROUND 1/5   |   0 - 0", 21f,
                UIBuilderHelper.AccentCrimson, FontStyles.Bold, TextAlignmentOptions.Right);
            _scoreText.rectTransform.anchorMin = new Vector2(0.62f, 0.1f);
            _scoreText.rectTransform.anchorMax = new Vector2(0.98f, 0.9f);
            _scoreText.rectTransform.offsetMin = Vector2.zero;
            _scoreText.rectTransform.offsetMax = Vector2.zero;

            // Battlefield Trench Viewport (tengah-atas)
            var field = UIBuilderHelper.CreatePanel(_arenaPanel, "TrenchBattlefield", new Color(0.24f, 0.22f, 0.18f, 1f), true);
            field.anchorMin = new Vector2(0.02f, 0.44f);
            field.anchorMax = new Vector2(0.98f, 0.85f);
            field.offsetMin = Vector2.zero;
            field.offsetMax = Vector2.zero;

            // Garis tanah parit sederhana
            var ground = UIBuilderHelper.CreatePanel(field, "NoMansLandGround", new Color(0.32f, 0.27f, 0.21f, 1f), false);
            ground.anchorMin = new Vector2(0f, 0f);
            ground.anchorMax = new Vector2(1f, 0.34f);
            ground.offsetMin = Vector2.zero;
            ground.offsetMax = Vector2.zero;

            // Attacker side (Kiri)
            _atkBallRt = CreateCombatantNode(field, "AttackerNode", isLeft: true, out _atkBallImg, out _atkPortraitImg, out _atkStatsText, out _atkHpFill);
            _atkBasePos = _atkBallRt.anchoredPosition;

            // Defender side (Kanan)
            _defBallRt = CreateCombatantNode(field, "DefenderNode", isLeft: false, out _defBallImg, out _defPortraitImg, out _defStatsText, out _defHpFill);
            _defBasePos = _defBallRt.anchoredPosition;

            _clashCenterText = UIBuilderHelper.CreateText(field, "ClashCenterLabel", "CHOOSE STANCE", 20f,
                UIBuilderHelper.InkLight, FontStyles.Bold, TextAlignmentOptions.Center);
            _clashCenterText.rectTransform.anchorMin = new Vector2(0.32f, 0.45f);
            _clashCenterText.rectTransform.anchorMax = new Vector2(0.68f, 0.80f);
            _clashCenterText.rectTransform.offsetMin = Vector2.zero;
            _clashCenterText.rectTransform.offsetMax = Vector2.zero;

            _upsetBannerText = UIBuilderHelper.CreateText(field, "UpsetBanner", "", 17f,
                new Color(0.95f, 0.80f, 0.32f, 1f), FontStyles.Bold, TextAlignmentOptions.Center);
            _upsetBannerText.rectTransform.anchorMin = new Vector2(0.24f, 0.12f);
            _upsetBannerText.rectTransform.anchorMax = new Vector2(0.76f, 0.40f);
            _upsetBannerText.rectTransform.offsetMin = Vector2.zero;
            _upsetBannerText.rectTransform.offsetMax = Vector2.zero;

            // Log Pertempuran (tengah-bawah)
            var logBox = UIBuilderHelper.CreatePanel(_arenaPanel, "RoundLogBox", UIBuilderHelper.ParchmentDark, true);
            logBox.anchorMin = new Vector2(0.02f, 0.21f);
            logBox.anchorMax = new Vector2(0.98f, 0.42f);
            logBox.offsetMin = Vector2.zero;
            logBox.offsetMax = Vector2.zero;

            _roundLogText = UIBuilderHelper.CreateText(logBox, "RoundLog", "", 14f, UIBuilderHelper.InkDark, FontStyles.Normal, TextAlignmentOptions.TopLeft);
            UIBuilderHelper.StretchFill(_roundLogText.rectTransform, 12f);

            // Tombol Stance RPS (bawah)
            _stanceBar = new GameObject("StanceControls", typeof(RectTransform)).GetComponent<RectTransform>();
            _stanceBar.SetParent(_arenaPanel, false);
            _stanceBar.anchorMin = new Vector2(0.02f, 0.03f);
            _stanceBar.anchorMax = new Vector2(0.98f, 0.19f);
            _stanceBar.offsetMin = Vector2.zero;
            _stanceBar.offsetMax = Vector2.zero;

            var hlg = _stanceBar.gameObject.AddComponent<HorizontalLayoutGroup>();
            hlg.spacing = 12f;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;

            _offBtn = UIBuilderHelper.CreateButton(_stanceBar, "StanceOffensive",
                "OFFENSIVE\n<size=12>Beats Spy  |  Loses to Defensive</size>",
                UIBuilderHelper.AccentCrimson, UIBuilderHelper.InkLight, () => OnPickStance(TacticalStance.Offensive), 16f);
            _defBtn = UIBuilderHelper.CreateButton(_stanceBar, "StanceDefensive",
                "DEFENSIVE\n<size=12>Beats Offensive  |  Loses to Spy</size>",
                UIBuilderHelper.AccentOlive, UIBuilderHelper.InkLight, () => OnPickStance(TacticalStance.Defensive), 16f);
            _spyBtn = UIBuilderHelper.CreateButton(_stanceBar, "StanceSpy",
                "SPY / INFILTRATE\n<size=12>Beats Defensive  |  Loses to Offensive</size>",
                UIBuilderHelper.AccentBrass, UIBuilderHelper.InkDark, () => OnPickStance(TacticalStance.Spy), 16f);
            _autoFinishBtn = UIBuilderHelper.CreateButton(_stanceBar, "AutoFinishBtn",
                "AUTO-FINISH\n<size=12>Resolve remaining rounds</size>",
                UIBuilderHelper.ParchmentDark, UIBuilderHelper.InkDark, OnAutoFinishClicked, 15f);

            // Tombol selesai pasca-pertempuran
            _postBattleBar = new GameObject("PostBattleControls", typeof(RectTransform)).GetComponent<RectTransform>();
            _postBattleBar.SetParent(_arenaPanel, false);
            _postBattleBar.anchorMin = new Vector2(0.28f, 0.04f);
            _postBattleBar.anchorMax = new Vector2(0.72f, 0.18f);
            _postBattleBar.offsetMin = Vector2.zero;
            _postBattleBar.offsetMax = Vector2.zero;

            var closeBtn = UIBuilderHelper.CreateButton(_postBattleBar, "ReturnToMapBtn", "RETURN TO WORLD MAP",
                UIBuilderHelper.AccentCrimson, UIBuilderHelper.InkLight, CloseArena, 18f);
            UIBuilderHelper.StretchFill(closeBtn.GetComponent<RectTransform>());
            _postBattleBar.gameObject.SetActive(false);
        }

        private RectTransform CreateCombatantNode(Transform parent, string name, bool isLeft,
            out Image ballImg, out Image portraitImg, out TextMeshProUGUI statsText, out RectTransform hpFill)
        {
            var container = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            container.SetParent(parent, false);
            container.anchorMin = isLeft ? new Vector2(0.03f, 0.08f) : new Vector2(0.67f, 0.08f);
            container.anchorMax = isLeft ? new Vector2(0.33f, 0.94f) : new Vector2(0.97f, 0.94f);
            container.offsetMin = Vector2.zero;
            container.offsetMax = Vector2.zero;

            var portraitGo = new GameObject("GeneralPortrait", typeof(RectTransform), typeof(Image));
            portraitGo.transform.SetParent(container, false);
            portraitImg = portraitGo.GetComponent<Image>();
            portraitImg.preserveAspect = true;
            portraitImg.raycastTarget = false;
            var pRt = portraitGo.GetComponent<RectTransform>();
            pRt.anchorMin = isLeft ? new Vector2(0f, 0.42f) : new Vector2(0.68f, 0.42f);
            pRt.anchorMax = isLeft ? new Vector2(0.32f, 0.95f) : new Vector2(1f, 0.95f);
            pRt.offsetMin = Vector2.zero;
            pRt.offsetMax = Vector2.zero;

            var ballGo = new GameObject("Countryball", typeof(RectTransform), typeof(Image));
            ballGo.transform.SetParent(container, false);
            ballImg = ballGo.GetComponent<Image>();
            ballImg.preserveAspect = true;
            ballImg.raycastTarget = false;
            var bRt = ballGo.GetComponent<RectTransform>();
            bRt.anchorMin = isLeft ? new Vector2(0.34f, 0.36f) : new Vector2(0.06f, 0.36f);
            bRt.anchorMax = isLeft ? new Vector2(0.94f, 0.96f) : new Vector2(0.66f, 0.96f);
            bRt.offsetMin = Vector2.zero;
            bRt.offsetMax = Vector2.zero;

            // HP / Troop bar
            var hpBg = UIBuilderHelper.CreatePanel(container, "TroopBarBg", new Color(0.12f, 0.10f, 0.09f, 0.9f), true);
            hpBg.anchorMin = new Vector2(0.02f, 0.24f);
            hpBg.anchorMax = new Vector2(0.98f, 0.34f);
            hpBg.offsetMin = Vector2.zero;
            hpBg.offsetMax = Vector2.zero;

            hpFill = UIBuilderHelper.CreatePanel(hpBg, "Fill", isLeft ? UIBuilderHelper.AccentOlive : UIBuilderHelper.AccentCrimson, false);
            hpFill.anchorMin = new Vector2(0f, 0f);
            hpFill.anchorMax = new Vector2(1f, 1f);
            hpFill.offsetMin = new Vector2(2f, 2f);
            hpFill.offsetMax = new Vector2(-2f, -2f);

            statsText = UIBuilderHelper.CreateText(container, "Stats", "", 13f, UIBuilderHelper.InkLight,
                FontStyles.Bold, isLeft ? TextAlignmentOptions.Left : TextAlignmentOptions.Right);
            statsText.rectTransform.anchorMin = new Vector2(0.02f, 0f);
            statsText.rectTransform.anchorMax = new Vector2(0.98f, 0.23f);
            statsText.rectTransform.offsetMin = Vector2.zero;
            statsText.rectTransform.offsetMax = Vector2.zero;

            return bRt;
        }

        public void OpenBattle(ProvinceRuntimeState from, ProvinceRuntimeState target, int attackingTroops)
        {
            EnsureBuilt();
            if (_overlayRoot == null) return;

            if (GameClock.Instance != null)
            {
                _savedSpeedBeforeBattle = GameClock.Instance.SpeedLevel;
                GameClock.Instance.SetSpeed(0);
            }

            _session = CombatResolver.BeginSession(from, target, attackingTroops);
            _isAnimatingRound = false;

            _overlayRoot.gameObject.SetActive(true);
            _stanceBar.gameObject.SetActive(true);
            _postBattleBar.gameObject.SetActive(false);
            _upsetBannerText.text = string.Empty;
            _clashCenterText.text = "SELECT TACTICAL STANCE";

            PlayClip("sfx_whistle");
            RefreshArenaUI();
        }

        private void OnPickStance(TacticalStance playerStance)
        {
            if (_session == null || _session.IsFinished || _isAnimatingRound) return;

            bool playerIsAttacker = GameSessionContext.Instance == null ||
                                    _session.AttackerCountryId == GameSessionContext.Instance.PlayerCountryId;

            TacticalStance atkStance = playerIsAttacker ? playerStance : CombatResolver.PickStrategicAiStance(_session, true);
            TacticalStance defStance = playerIsAttacker ? CombatResolver.PickStrategicAiStance(_session, false) : playerStance;

            var res = CombatResolver.ResolveNextRound(_session, atkStance, defStance);
            StartCoroutine(AnimateRoundRoutine(res));
        }

        private void OnAutoFinishClicked()
        {
            if (_session == null || _session.IsFinished || _isAnimatingRound) return;
            CombatResolver.AutoFinishSession(_session);
            PlayClip("sfx_stamp");
            RefreshArenaUI();
        }

        private IEnumerator AnimateRoundRoutine(TacticalRoundResult res)
        {
            _isAnimatingRound = true;
            SetButtonsInteractable(false);

            PlayClip(res.UpsetTag.Contains("BRUTE") ? "sfx_artillery" : "sfx_machinegun");
            _clashCenterText.text = $"{res.AttackerStance.ToString().ToUpper()}  vs  {res.DefenderStance.ToString().ToUpper()}";
            _upsetBannerText.text = string.IsNullOrEmpty(res.UpsetTag) ? string.Empty : res.UpsetTag;

            float t = 0f;
            while (t < 0.22f)
            {
                t += Time.deltaTime;
                float p = Mathf.Sin((t / 0.22f) * Mathf.PI);
                _atkBallRt.anchoredPosition = _atkBasePos + new Vector2(p * 36f, p * 6f);
                _defBallRt.anchoredPosition = _defBasePos + new Vector2(-p * 36f, p * 6f);
                yield return null;
            }
            _atkBallRt.anchoredPosition = _atkBasePos;
            _defBallRt.anchoredPosition = _defBasePos;

            if (_session.IsFinished)
                PlayClip("sfx_stamp");

            _isAnimatingRound = false;
            SetButtonsInteractable(true);
            RefreshArenaUI();
        }

        private void SetButtonsInteractable(bool interactable)
        {
            if (_offBtn != null) _offBtn.interactable = interactable;
            if (_defBtn != null) _defBtn.interactable = interactable;
            if (_spyBtn != null) _spyBtn.interactable = interactable;
            if (_autoFinishBtn != null) _autoFinishBtn.interactable = interactable;
        }

        private void RefreshArenaUI()
        {
            if (_session == null) return;
            var world = WorldStateManager.Instance;

            world.Countries.TryGetValue(_session.AttackerCountryId, out var atkC);
            world.Countries.TryGetValue(_session.DefenderCountryId, out var defC);

            string atkName = atkC != null ? atkC.DisplayName : _session.AttackerCountryId;
            string defName = defC != null ? defC.DisplayName : _session.DefenderCountryId;
            _battleTitleText.text = $"BATTLE FOR {_session.TargetProvince.Data.name.ToUpper()} ({_session.TargetProvince.Data.terrain})";

            int roundDisp = Mathf.Min(_session.CurrentRound + (_session.IsFinished ? 0 : 1), _session.MaxRounds);
            _scoreText.text = $"ROUND {roundDisp}/{_session.MaxRounds}   |   {_session.AttackerPoints} - {_session.DefenderPoints}";

            if (assetBank != null)
            {
                _atkBallImg.sprite = atkC != null ? assetBank.GetSprite(atkC.ActiveFlagKey) : null;
                _defBallImg.sprite = defC != null ? assetBank.GetSprite(defC.ActiveFlagKey) : null;

                var atkPort = _session.AttackerGeneral != null ? assetBank.GetSprite(_session.AttackerGeneral.PortraitId) : null;
                var defPort = _session.DefenderGeneral != null ? assetBank.GetSprite(_session.DefenderGeneral.PortraitId) : null;
                _atkPortraitImg.enabled = atkPort != null;
                _atkPortraitImg.sprite = atkPort;
                _defPortraitImg.enabled = defPort != null;
                _defPortraitImg.sprite = defPort;
            }

            float atkRatio = Mathf.Clamp01((float)_session.AttackerArmy.Total / Mathf.Max(1, _session.AttackerInitialTroops));
            float defRatio = Mathf.Clamp01((float)_session.TargetProvince.Troops / Mathf.Max(1, _session.DefenderInitialTroops));
            _atkHpFill.anchorMax = new Vector2(atkRatio, 1f);
            _defHpFill.anchorMax = new Vector2(defRatio, 1f);

            string atkLt = !string.IsNullOrEmpty(_session.FromProvince?.GarrisonCommander) ? _session.FromProvince.GarrisonCommander : "Lieutenant";
            string defLt = !string.IsNullOrEmpty(_session.TargetProvince?.GarrisonCommander) ? _session.TargetProvince.GarrisonCommander : "Lieutenant";
            string atkGenStr = _session.AttackerGeneral != null ? $"{_session.AttackerGeneral.Name} ({_session.AttackerGeneral.Specialty})" : atkLt;
            string defGenStr = _session.DefenderGeneral != null ? $"{_session.DefenderGeneral.Name} ({_session.DefenderGeneral.Specialty})" : defLt;

            _atkStatsText.text = $"{atkName}\nTroops: {_session.AttackerArmy.Total:N0} | Cmd: {atkGenStr}";
            _defStatsText.text = $"{defName}\nTroops: {_session.TargetProvince.Troops:N0} | Cmd: {defGenStr}";

            var sb = new StringBuilder();
            foreach (var r in _session.RoundLogs)
                sb.AppendLine(r.Narrative);

            if (_session.IsFinished && _session.FinalReport != null)
            {
                var rep = _session.FinalReport;
                string winner = rep.AttackerWon ? $"{atkName} VICTORY!" : $"{defName} HELD THE LINE!";
                sb.AppendLine();
                sb.AppendLine($"<b>{winner}</b>  |  Losses: {rep.AttackerTotalLosses:N0} Atk / {rep.DefenderTotalLosses:N0} Def");
                if (rep.PromotedAttackerGeneral != null)
                    sb.AppendLine($"<b>PROMOTION ({atkName}):</b> {rep.PromotedAttackerGeneral.Name} ({rep.PromotedAttackerGeneral.Specialty})");
                if (rep.PromotedDefenderGeneral != null)
                    sb.AppendLine($"<b>PROMOTION ({defName}):</b> {rep.PromotedDefenderGeneral.Name} ({rep.PromotedDefenderGeneral.Specialty})");

                _clashCenterText.text = rep.AttackerWon ? "TERRITORY CAPTURED" : "ATTACK REPELLED";
                _stanceBar.gameObject.SetActive(false);
                _postBattleBar.gameObject.SetActive(true);
            }

            _roundLogText.text = sb.ToString();
        }

        private void PlayClip(string key)
        {
            if (_sfxSource == null || assetBank == null) return;
            var clip = assetBank.GetAudio(key);
            if (clip != null) _sfxSource.PlayOneShot(clip);
        }

        private void CloseArena()
        {
            if (_overlayRoot != null) _overlayRoot.gameObject.SetActive(false);
            if (GameClock.Instance != null && _savedSpeedBeforeBattle > 0)
                GameClock.Instance.SetSpeed(_savedSpeedBeforeBattle);
            _session = null;
            WorldStateManager.Instance?.NotifyWorldChanged();
        }
    }
}
