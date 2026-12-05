using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using WW1GrandStrategy.Core;
using WW1GrandStrategy.Simulation;

namespace WW1GrandStrategy.UI
{

    public class PuppetTreatyModalUI : MonoBehaviour
    {
        public static PuppetTreatyModalUI Instance { get; private set; }

        [SerializeField] private Canvas rootCanvas;

        private RectTransform _conquestModal;
        private TextMeshProUGUI _conquestTitle;
        private TextMeshProUGUI _conquestSummary;
        private string _pendingDefeatedId;
        private ProvinceRuntimeState _pendingLastProv;

        private RectTransform _scrollModal;
        private TextMeshProUGUI _scrollHeader;
        private TextMeshProUGUI _scrollPartiesText;
        private TextMeshProUGUI _scrollClausesText;
        private TextMeshProUGUI _scrollChanceText;
        private RectTransform _returnProvListContent;
        private Button _signTreatyBtn;

        private string _treatyTargetId;
        private bool _treatyFromCombat;
        private ProvinceRuntimeState _treatyConqueredProv;
        private readonly HashSet<string> _selectedReturnProvIds = new();

        private RectTransform _revoltModal;
        private TextMeshProUGUI _revoltHeadline;
        private TextMeshProUGUI _revoltBody;

        private bool _built;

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
            if (rootCanvas == null) rootCanvas = GetComponent<Canvas>();
            if (rootCanvas == null) rootCanvas = FindAnyObjectByType<Canvas>();
            EnsureBuilt();

            if (WorldStateManager.Instance != null)
            {
                WorldStateManager.Instance.OnLastProvinceConquered += HandleLastProvinceConquered;
                WorldStateManager.Instance.OnPuppetRevolted += HandlePuppetRevolted;
            }
        }

        private void OnDestroy()
        {
            if (WorldStateManager.Instance != null)
            {
                WorldStateManager.Instance.OnLastProvinceConquered -= HandleLastProvinceConquered;
                WorldStateManager.Instance.OnPuppetRevolted -= HandlePuppetRevolted;
            }
            if (Instance == this) Instance = null;
        }

        public void AssignCanvas(Canvas canvas) => rootCanvas = canvas;

        private void EnsureBuilt()
        {
            if (_built || rootCanvas == null) return;
            _built = true;
            BuildConquestChoiceModal();
            BuildScrollTreatyModal();
            BuildRevoltNewsModal();
        }

        private void BuildConquestChoiceModal()
        {
            _conquestModal = UIBuilderHelper.CreatePanel(rootCanvas.transform, "LastProvinceConquestModal", UIBuilderHelper.ParchmentBg);
            _conquestModal.anchorMin = new Vector2(0.5f, 0.5f);
            _conquestModal.anchorMax = new Vector2(0.5f, 0.5f);
            _conquestModal.sizeDelta = new Vector2(600f, 320f);

            _conquestTitle = UIBuilderHelper.CreateText(_conquestModal, "Title", "TOTAL CONQUEST!",
                21f, UIBuilderHelper.AccentCrimson, FontStyles.Bold, TextAlignmentOptions.Center);
            _conquestTitle.rectTransform.anchorMin = new Vector2(0.05f, 0.78f);
            _conquestTitle.rectTransform.anchorMax = new Vector2(0.95f, 0.94f);
            _conquestTitle.rectTransform.offsetMin = Vector2.zero;
            _conquestTitle.rectTransform.offsetMax = Vector2.zero;

            _conquestSummary = UIBuilderHelper.CreateText(_conquestModal, "Summary", "",
                14.5f, UIBuilderHelper.InkDark, FontStyles.Normal, TextAlignmentOptions.Center);
            _conquestSummary.enableAutoSizing = true;
            _conquestSummary.fontSizeMin = 10.5f;
            _conquestSummary.fontSizeMax = 14.5f;
            _conquestSummary.rectTransform.anchorMin = new Vector2(0.06f, 0.30f);
            _conquestSummary.rectTransform.anchorMax = new Vector2(0.94f, 0.76f);
            _conquestSummary.rectTransform.offsetMin = Vector2.zero;
            _conquestSummary.rectTransform.offsetMax = Vector2.zero;

            var puppetBtn = UIBuilderHelper.CreateButton(_conquestModal, "ChoosePuppetBtn", "MAKE PUPPET STATE\n<size=11>(Open Treaty Scroll)</size>",
                UIBuilderHelper.AccentOlive, UIBuilderHelper.InkLight, OnChoosePuppetFromConquest, 14f);
            var pRt = puppetBtn.GetComponent<RectTransform>();
            pRt.anchorMin = new Vector2(0.05f, 0.06f);
            pRt.anchorMax = new Vector2(0.48f, 0.26f);
            pRt.offsetMin = Vector2.zero;
            pRt.offsetMax = Vector2.zero;

            var annexBtn = UIBuilderHelper.CreateButton(_conquestModal, "ChooseAnnexBtn", "FULL ANNEXATION\n<size=11>(Nation Becomes Extinct)</size>",
                UIBuilderHelper.AccentCrimson, UIBuilderHelper.InkLight, OnChooseAnnexFromConquest, 14f);
            var aRt = annexBtn.GetComponent<RectTransform>();
            aRt.anchorMin = new Vector2(0.52f, 0.06f);
            aRt.anchorMax = new Vector2(0.95f, 0.26f);
            aRt.offsetMin = Vector2.zero;
            aRt.offsetMax = Vector2.zero;

            _conquestModal.gameObject.SetActive(false);
        }

        private void HandleLastProvinceConquered(string defeatedCountryId, ProvinceRuntimeState lastProv, int garrison)
        {
            EnsureBuilt();
            _pendingDefeatedId = defeatedCountryId;
            _pendingLastProv = lastProv;

            var world = WorldStateManager.Instance;
            string foeName = world != null && world.Countries.TryGetValue(defeatedCountryId, out var c) ? c.DisplayName : defeatedCountryId;
            _conquestTitle.text = $"{foeName.ToUpper()} HAS FALLEN!";
            _conquestSummary.text =
                $"You have captured <b>{lastProv.Data.name}</b>, the final province of <b>{foeName}</b>!\n\n" +
                "Choose the fate of this defeated nation:\n" +
                "• <b>PUPPET</b>: Becomes your Ally and sends 50% Gold & 50% Manpower monthly (return provinces for higher Gold% & happiness).\n" +
                "• <b>ANNEX</b>: Keep the province permanently. The nation becomes <b>EXTINCT</b>.";

            AudioManager.Instance?.PlaySfx("sfx_newspaper");
            _conquestModal.gameObject.SetActive(true);
            _conquestModal.SetAsLastSibling();
        }

        private void OnChooseAnnexFromConquest()
        {
            _conquestModal.gameObject.SetActive(false);
            if (!string.IsNullOrEmpty(_pendingDefeatedId))
            {
                WorldStateManager.Instance?.FinalizeAnnexExtinction(_pendingDefeatedId);
                AudioManager.Instance?.PlaySfx("sfx_stamp");
            }
            _pendingDefeatedId = null;
            _pendingLastProv = null;
        }

        private void OnChoosePuppetFromConquest()
        {
            _conquestModal.gameObject.SetActive(false);
            if (!string.IsNullOrEmpty(_pendingDefeatedId))
                OpenPuppetTreatyScroll(_pendingDefeatedId, fromCombat: true, conqueredLastProv: _pendingLastProv);
        }

        public void OpenPuppetTreatyScroll(string targetCountryId, bool fromCombat, ProvinceRuntimeState conqueredLastProv = null)
        {
            EnsureBuilt();
            _treatyTargetId = targetCountryId;
            _treatyFromCombat = fromCombat;
            _treatyConqueredProv = conqueredLastProv;
            _selectedReturnProvIds.Clear();

            RefreshScrollTreatyContent();
            AudioManager.Instance?.PlaySfx("sfx_newspaper");
            _scrollModal.gameObject.SetActive(true);
            _scrollModal.SetAsLastSibling();
        }

        private void BuildScrollTreatyModal()
        {

            _scrollModal = UIBuilderHelper.CreatePanel(rootCanvas.transform, "PuppetScrollTreatyModal", new Color(0.95f, 0.90f, 0.78f, 1f), true);
            _scrollModal.anchorMin = new Vector2(0.5f, 0.5f);
            _scrollModal.anchorMax = new Vector2(0.5f, 0.5f);
            _scrollModal.sizeDelta = new Vector2(700f, 590f);

            var topRoller = UIBuilderHelper.CreatePanel(_scrollModal, "TopScrollRoller", new Color(0.36f, 0.24f, 0.14f, 1f), false);
            topRoller.anchorMin = new Vector2(-0.03f, 0.96f);
            topRoller.anchorMax = new Vector2(1.03f, 1.02f);
            topRoller.offsetMin = Vector2.zero;
            topRoller.offsetMax = Vector2.zero;

            var botRoller = UIBuilderHelper.CreatePanel(_scrollModal, "BottomScrollRoller", new Color(0.36f, 0.24f, 0.14f, 1f), false);
            botRoller.anchorMin = new Vector2(-0.03f, -0.02f);
            botRoller.anchorMax = new Vector2(1.03f, 0.04f);
            botRoller.offsetMin = Vector2.zero;
            botRoller.offsetMax = Vector2.zero;

            _scrollHeader = UIBuilderHelper.CreateText(_scrollModal, "ScrollHeader", "TREATY OF VASSALAGE & PROTECTORATE",
                20f, UIBuilderHelper.AccentCrimson, FontStyles.Bold, TextAlignmentOptions.Center);
            _scrollHeader.rectTransform.anchorMin = new Vector2(0.05f, 0.87f);
            _scrollHeader.rectTransform.anchorMax = new Vector2(0.95f, 0.95f);
            _scrollHeader.rectTransform.offsetMin = Vector2.zero;
            _scrollHeader.rectTransform.offsetMax = Vector2.zero;

            _scrollPartiesText = UIBuilderHelper.CreateText(_scrollModal, "Parties", "",
                13.5f, UIBuilderHelper.InkDark, FontStyles.Bold, TextAlignmentOptions.Center);
            _scrollPartiesText.enableAutoSizing = true;
            _scrollPartiesText.fontSizeMin = 10f;
            _scrollPartiesText.fontSizeMax = 14f;
            _scrollPartiesText.rectTransform.anchorMin = new Vector2(0.06f, 0.74f);
            _scrollPartiesText.rectTransform.anchorMax = new Vector2(0.94f, 0.86f);
            _scrollPartiesText.rectTransform.offsetMin = Vector2.zero;
            _scrollPartiesText.rectTransform.offsetMax = Vector2.zero;

            _scrollClausesText = UIBuilderHelper.CreateText(_scrollModal, "Clauses", "",
                13f, UIBuilderHelper.InkDark, FontStyles.Normal, TextAlignmentOptions.TopLeft);
            _scrollClausesText.enableAutoSizing = true;
            _scrollClausesText.fontSizeMin = 10f;
            _scrollClausesText.fontSizeMax = 13f;
            _scrollClausesText.rectTransform.anchorMin = new Vector2(0.06f, 0.50f);
            _scrollClausesText.rectTransform.anchorMax = new Vector2(0.94f, 0.73f);
            _scrollClausesText.rectTransform.offsetMin = Vector2.zero;
            _scrollClausesText.rectTransform.offsetMax = Vector2.zero;

            var retLbl = UIBuilderHelper.CreateText(_scrollModal, "ReturnLbl",
                "OPTIONAL — RETURN ANNEXED PROVINCES (More Gold Tribute%, Less Manpower Tribute%, Higher Loyalty & Acceptance):",
                11.5f, UIBuilderHelper.AccentOlive, FontStyles.Bold, TextAlignmentOptions.Left);
            retLbl.rectTransform.anchorMin = new Vector2(0.06f, 0.43f);
            retLbl.rectTransform.anchorMax = new Vector2(0.94f, 0.49f);
            retLbl.rectTransform.offsetMin = Vector2.zero;
            retLbl.rectTransform.offsetMax = Vector2.zero;

            var retScroll = UIBuilderHelper.CreateScrollView(_scrollModal, "ReturnProvsScroll", out _returnProvListContent);
            retScroll.anchorMin = new Vector2(0.06f, 0.22f);
            retScroll.anchorMax = new Vector2(0.94f, 0.43f);
            retScroll.offsetMin = Vector2.zero;
            retScroll.offsetMax = Vector2.zero;

            _scrollChanceText = UIBuilderHelper.CreateText(_scrollModal, "ChanceText", "",
                14f, UIBuilderHelper.AccentCrimson, FontStyles.Bold, TextAlignmentOptions.Center);
            _scrollChanceText.rectTransform.anchorMin = new Vector2(0.06f, 0.14f);
            _scrollChanceText.rectTransform.anchorMax = new Vector2(0.94f, 0.21f);
            _scrollChanceText.rectTransform.offsetMin = Vector2.zero;
            _scrollChanceText.rectTransform.offsetMax = Vector2.zero;

            var cancelBtn = UIBuilderHelper.CreateButton(_scrollModal, "CancelScrollBtn", "CANCEL / BACK",
                UIBuilderHelper.ParchmentDark, UIBuilderHelper.InkDark, OnCancelScrollClicked, 13.5f);
            var cRt = cancelBtn.GetComponent<RectTransform>();
            cRt.anchorMin = new Vector2(0.06f, 0.05f);
            cRt.anchorMax = new Vector2(0.42f, 0.13f);
            cRt.offsetMin = Vector2.zero;
            cRt.offsetMax = Vector2.zero;

            _signTreatyBtn = UIBuilderHelper.CreateButton(_scrollModal, "SignScrollBtn", "SIGN & SEAL PUPPET TREATY",
                UIBuilderHelper.AccentCrimson, UIBuilderHelper.InkLight, OnSignTreatyClicked, 14f);
            var sRt = _signTreatyBtn.GetComponent<RectTransform>();
            sRt.anchorMin = new Vector2(0.46f, 0.05f);
            sRt.anchorMax = new Vector2(0.94f, 0.13f);
            sRt.offsetMin = Vector2.zero;
            sRt.offsetMax = Vector2.zero;

            _scrollModal.gameObject.SetActive(false);
        }

        private void RefreshScrollTreatyContent()
        {
            var world = WorldStateManager.Instance;
            if (world == null) return;
            string playerId = GameSessionContext.Instance != null ? GameSessionContext.Instance.PlayerCountryId : "GER";
            string atkName = world.Countries.TryGetValue(playerId, out var ov) ? ov.DisplayName : playerId;
            string defName = world.Countries.TryGetValue(_treatyTargetId, out var pup) ? pup.DisplayName : _treatyTargetId;
            string dateTxt = GameClock.Instance != null ? GameClock.Instance.CurrentDate.ToString("dd MMMM yyyy") : "28 July 1914";

            _scrollPartiesText.text =
                $"Overlord (Signatory I): <b>{atkName}</b>   |   Vassal (Signatory II): <b>{defName}</b>\n" +
                $"Date Signed: <b>{dateTxt}</b>";

            int retCount = _selectedReturnProvIds.Count;
            WorldStateManager.ComputePuppetTributeRates(retCount, out float goldPct, out float mpPct);
            int startHappy = Mathf.Clamp(60 + retCount * 12, 50, 100);

            _scrollClausesText.text =
                $"<b>ARTICLES OF PROTECTORATE:</b>\n" +
                $"1. <b>{defName}</b> shall be styled <i>{defName} (Puppet of {atkName})</i> and immediately becomes an <b>Ally</b> of {atkName}.\n" +
                $"2. Monthly Tribute: <b>{Mathf.RoundToInt(goldPct * 100)}% of Gold Income</b> and <b>{Mathf.RoundToInt(mpPct * 100)}% of Manpower</b> transferred to {atkName}.\n" +
                $"3. Initial Puppet Loyalty/Happiness: <b>{startHappy}/100</b> (If Happiness drops to ≤ 20, the puppet may revolt for independence!).";

            if (_treatyFromCombat)
            {
                _scrollChanceText.text = "ACCEPTANCE: 100% (UNCONDITIONAL SURRENDER — DEFENDER MUST ACCEPT)";
                _scrollChanceText.color = UIBuilderHelper.AccentOlive;
            }
            else
            {
                int chance = world.CalculateDiplomaticPuppetChance(playerId, _treatyTargetId, retCount);
                _scrollChanceText.text = $"DIPLOMATIC ACCEPTANCE CHANCE: {chance}%  (+18% per returned province)";
                _scrollChanceText.color = chance >= 60 ? UIBuilderHelper.AccentOlive : UIBuilderHelper.AccentCrimson;
            }

            for (int i = _returnProvListContent.childCount - 1; i >= 0; i--)
                Destroy(_returnProvListContent.GetChild(i).gameObject);

            string excludeId = _treatyConqueredProv != null ? _treatyConqueredProv.Data.id : null;
            var annexed = world.GetAnnexedProvincesOf(playerId, _treatyTargetId, excludeId);
            if (annexed.Count == 0)
            {
                var none = UIBuilderHelper.CreateText(_returnProvListContent, "None",
                    "No other previously annexed provinces of this nation are currently held.", 12.5f, UIBuilderHelper.InkMuted, FontStyles.Italic);
                none.gameObject.AddComponent<LayoutElement>().preferredHeight = 28f;
            }
            else
            {
                foreach (var p in annexed)
                {
                    string pid = p.Data.id;
                    bool isChecked = _selectedReturnProvIds.Contains(pid);
                    var btn = UIBuilderHelper.CreateButton(_returnProvListContent, $"Ret_{pid}",
                        $"{(isChecked ? "[X] RETURN:" : "[  ] KEEP:")}  {p.Data.name}  (Eco {p.Data.economy})",
                        isChecked ? UIBuilderHelper.AccentOlive : UIBuilderHelper.ParchmentDark,
                        isChecked ? UIBuilderHelper.InkLight : UIBuilderHelper.InkDark,
                        () =>
                        {
                            if (_selectedReturnProvIds.Contains(pid)) _selectedReturnProvIds.Remove(pid);
                            else _selectedReturnProvIds.Add(pid);
                            RefreshScrollTreatyContent();
                        }, 12.5f);
                    btn.gameObject.AddComponent<LayoutElement>().preferredHeight = 32f;
                }
            }
        }

        private void OnCancelScrollClicked()
        {
            _scrollModal.gameObject.SetActive(false);
            if (_treatyFromCombat && !string.IsNullOrEmpty(_pendingDefeatedId))
            {
                _conquestModal.gameObject.SetActive(true);
                _conquestModal.SetAsLastSibling();
            }
        }

        private void OnSignTreatyClicked()
        {
            _scrollModal.gameObject.SetActive(false);
            var world = WorldStateManager.Instance;
            if (world == null) return;

            string playerId = GameSessionContext.Instance != null ? GameSessionContext.Instance.PlayerCountryId : "GER";
            var returnedList = new List<string>(_selectedReturnProvIds);
            world.EstablishPuppetTreaty(playerId, _treatyTargetId, returnedList, _treatyFromCombat, _treatyConqueredProv, out string msg);
            AudioManager.Instance?.PlaySfx("sfx_stamp");

            var hud = FindAnyObjectByType<WorldMapHUD>();
            hud?.ShowExternalToast(msg);

            _pendingDefeatedId = null;
            _pendingLastProv = null;
            _treatyConqueredProv = null;
        }

        private void BuildRevoltNewsModal()
        {
            _revoltModal = UIBuilderHelper.CreatePanel(rootCanvas.transform, "PuppetRevoltNewsModal", UIBuilderHelper.ParchmentBg);
            _revoltModal.anchorMin = new Vector2(0.5f, 0.5f);
            _revoltModal.anchorMax = new Vector2(0.5f, 0.5f);
            _revoltModal.sizeDelta = new Vector2(620f, 320f);

            var mast = UIBuilderHelper.CreateText(_revoltModal, "Mast", "THE GREAT WAR CHRONICLE — URGENT DISPATCH",
                13f, UIBuilderHelper.AccentCrimson, FontStyles.Bold, TextAlignmentOptions.Center);
            mast.rectTransform.anchorMin = new Vector2(0.05f, 0.84f);
            mast.rectTransform.anchorMax = new Vector2(0.95f, 0.94f);
            mast.rectTransform.offsetMin = Vector2.zero;
            mast.rectTransform.offsetMax = Vector2.zero;

            _revoltHeadline = UIBuilderHelper.CreateText(_revoltModal, "Headline", "PUPPET INDEPENDENCE REVOLT!",
                21f, UIBuilderHelper.InkDark, FontStyles.Bold, TextAlignmentOptions.Center);
            _revoltHeadline.rectTransform.anchorMin = new Vector2(0.05f, 0.64f);
            _revoltHeadline.rectTransform.anchorMax = new Vector2(0.95f, 0.83f);
            _revoltHeadline.rectTransform.offsetMin = Vector2.zero;
            _revoltHeadline.rectTransform.offsetMax = Vector2.zero;

            _revoltBody = UIBuilderHelper.CreateText(_revoltModal, "Body", "",
                14.5f, UIBuilderHelper.InkDark, FontStyles.Normal, TextAlignmentOptions.Center);
            _revoltBody.rectTransform.anchorMin = new Vector2(0.07f, 0.28f);
            _revoltBody.rectTransform.anchorMax = new Vector2(0.93f, 0.62f);
            _revoltBody.rectTransform.offsetMin = Vector2.zero;
            _revoltBody.rectTransform.offsetMax = Vector2.zero;

            var okBtn = UIBuilderHelper.CreateButton(_revoltModal, "AckRevoltBtn", "CRUSH THE REBELLION!",
                UIBuilderHelper.AccentCrimson, UIBuilderHelper.InkLight, () => _revoltModal.gameObject.SetActive(false), 15f);
            var oRt = okBtn.GetComponent<RectTransform>();
            oRt.anchorMin = new Vector2(0.24f, 0.06f);
            oRt.anchorMax = new Vector2(0.76f, 0.22f);
            oRt.offsetMin = Vector2.zero;
            oRt.offsetMax = Vector2.zero;

            _revoltModal.gameObject.SetActive(false);
        }

        private void HandlePuppetRevolted(string puppetId, string formerOverlordId)
        {
            string playerId = GameSessionContext.Instance != null ? GameSessionContext.Instance.PlayerCountryId : "GER";
            if (formerOverlordId != playerId) return;

            EnsureBuilt();
            var world = WorldStateManager.Instance;
            string pupName = world != null && world.Countries.TryGetValue(puppetId, out var p) ? p.DisplayName : puppetId;
            string ovName = world != null && world.Countries.TryGetValue(formerOverlordId, out var o) ? o.DisplayName : formerOverlordId;

            _revoltHeadline.text = $"{pupName.ToUpper()} REVOLTS FOR INDEPENDENCE!";
            _revoltBody.text =
                $"Unhappy under imperial tribute, <b>{pupName}</b> has torn up the Protectorate Treaty, " +
                $"severed its alliance with <b>{ovName}</b>, mobilized independence militias, and declared WAR!";

            GameClock.Instance?.SetSpeed(0);
            AudioManager.Instance?.PlaySfx("sfx_newspaper");
            _revoltModal.gameObject.SetActive(true);
            _revoltModal.SetAsLastSibling();
        }
    }
}
