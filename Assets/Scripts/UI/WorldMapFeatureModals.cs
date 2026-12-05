using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using WW1GrandStrategy.Core;
using WW1GrandStrategy.Simulation;

namespace WW1GrandStrategy.UI
{

    public class WorldMapFeatureModals : MonoBehaviour
    {
        public static WorldMapFeatureModals Instance { get; private set; }

        [SerializeField] private Canvas rootCanvas;

        private RectTransform _techModal;
        private RectTransform _techGraphRoot;
        private TextMeshProUGUI _techActiveBanner;

        private RectTransform _objModal;
        private RectTransform _objListContent;

        private RectTransform _fortifyModal;
        private RectTransform _fortifyListContent;
        private TextMeshProUGUI _fortifyHeaderText;
        private ProvinceRuntimeState _fortifyTargetProv;

        private RectTransform _diploModal;
        private RectTransform _diploListContent;

        private RectTransform _defenseModal;
        private TextMeshProUGUI _defenseSummaryText;
        private IncomingAiAttack _currentDefense;

        private RectTransform _newsModal;
        private TextMeshProUGUI _newsHeadline;
        private TextMeshProUGUI _newsBody;
        private Button _newsOptABtn;
        private Button _newsOptBBtn;
        private NewspaperEventData _currentNews;

        private RectTransform _endModal;
        private TextMeshProUGUI _endTitle;
        private TextMeshProUGUI _endSummary;

        private RectTransform _warNewsModal;
        private TextMeshProUGUI _warNewsHeadline;
        private TextMeshProUGUI _warNewsBody;

        private RectTransform _tutorialModal;
        private TextMeshProUGUI _tutTitleText;
        private TextMeshProUGUI _tutPageBadgeText;
        private TextMeshProUGUI _tutBodyText;
        private Button _tutPrevBtn;
        private Button _tutNextBtn;
        private int _tutPageIndex;

        private static readonly (string Title, string Body)[] TutorialPages =
        {
            (
                "STEP 1/5 — MAP & CAMERA CONTROLS",
                "<b>Navigating the 1914 World Map:</b>\n\n" +
                "• <b>Hold Left-Click (Drag)</b> or <b>WASD / Arrow Keys</b>: Pan across the map.\n" +
                "• <b>Mouse Scroll Wheel</b>: Zoom in and out.\n" +
                "• <b>Left-Click a Province</b>: Open the Province Inspector panel (bottom-left) to view terrain, economy, garrison, public order, and capital buffs.\n" +
                "• <b>Esc</b> or click the ocean: Deselect the current province.\n" +
                "• <b>Map Modes (Bottom-Right)</b>: Switch between <b>Political</b>, <b>Terrain</b>, <b>Diplomacy</b>, and <b>Logistics</b> views anytime."
            ),
            (
                "STEP 2/5 — TOP BAR, TIME & SAVING",
                "<b>Your National Command Bar (Top of Screen):</b>\n\n" +
                "• <b>Gold & Manpower</b>: Monthly income comes from province taxes, trade routes, and controlled capitals.\n" +
                "• <b>GENERALS</b>: Open your officer roster and assign historical commanders to frontline provinces.\n" +
                "• <b>TECH TREE</b>: Research WW1 technologies (Artillery, Trench Warfare, Poison Gas, Armored Tanks).\n" +
                "• <b>DIPLOMACY</b>: Manage wars, sign Peace Treaties, forge Alliances, send War Aid, or proclaim <b>Formable Nations</b>.\n" +
                "• <b>SAVE & SFX ON/MUTED</b>: Quick-save your campaign anytime (Autosave also runs every month) and toggle audio.\n" +
                "• <b>Speed Controls (Top-Right)</b>: Press <b>Space</b> to Pause/Resume or <b>1–5</b> to change simulation speed."
            ),
            (
                "STEP 3/5 — PROVINCES, TRENCHES & ECONOMY",
                "<b>When You Click One of Your Own Provinces:</b>\n\n" +
                "• <b>Recruit Row</b>: Train <b>Infantry (90g)</b>, <b>Cavalry (110g)</b>, <b>Artillery (150g)</b>, or <b>Tank (240g)</b>.\n" +
                "• <b>MOVE / ATK</b>: Click this button to show green (friendly) and red (enemy) movement arrows, then click a neighboring province to move or attack.\n" +
                "• <b>TRENCH Lv1–Lv3</b>: Dig directional WW1 trenches facing the enemy border! Higher levels grant bunker HP, cover, barbed wire, and map diorama icons.\n" +
                "• <b>ECO Lv1–Lv3</b>: Upgrade city industry for <b>+25% tax & manpower</b> per level.\n" +
                "• <b>GENERAL</b> & <b>ORDER</b>: Assign a general or spend 80g to restore Public Order and prevent rebellions."
            ),
            (
                "STEP 4/5 — DIPLOMACY, WAR & CONQUEST BUFFS",
                "<b>Strategic Warfare & Historical Capital Bonuses:</b>\n\n" +
                "• <b>DECLARE WAR</b>: Click a foreign province (or open Diplomacy) -> Declare War. A special <b>War Chronicle Newspaper</b> announces your declaration.\n" +
                "• <b>NAVAL BLOCKADE (-90g)</b>: Blockade enemy coastal ports to cripple their supply and trade income.\n" +
                "• <b>Historical Capital Conquest Buffs</b>: Every nation's capital grants a unique 1914 bonus to whoever controls it! For example:\n" +
                "   - <b>Berlin (Germany)</b>: -1 Research Turn & +10% Combat\n" +
                "   - <b>Switzerland</b>: +400g capture bounty & +65g/month\n" +
                "   - <b>London / New York / Moscow / Paris</b>: Finance, Industry, Manpower & Combat buffs!"
            ),
            (
                "STEP 5/5 — REAL-TIME 2D BATTLE (STICK WAR STYLE)",
                "<b>Commanding Your Troops in 2D Combat:</b>\n\n" +
                "• When attacking (or defending against AI), choose <b>AUTO-RESOLVE</b> (instant) or <b>COMMAND BATTLE</b> (real-time 2D).\n" +
                "• <b>Terrain & Trenches</b>: Fighting in a Lv 0 province is an <b>Open Field Battle</b> (Desert/Jungle/Forest/Snow); Lv 1–3 adds trenches, barbed wire, and concrete bunkers.\n" +
                "• <b>Train Bar (Top-Left)</b>: Deploy reinforcements from your army pool or click <b>Call Reserves</b> for national manpower.\n" +
                "• <b>Stances (Bottom-Left)</b>: <b>[1] Garrison</b> (bunker MG), <b>[2] Defend</b> (hold trenches), <b>[3] Attack</b> (Over the Top!).\n" +
                "• <b>Manual Control</b>: Click any friendly Countryball -> <b>A/D</b> to move, <b>Space</b> to fire/throw grenades, <b>Esc</b> to release. Click <b>RETREAT</b> to pull back."
            )
        };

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

            if (StrategicAiManager.Instance != null)
                StrategicAiManager.Instance.OnPlayerProvinceAttacked += HandleIncomingAttack;
            if (HistoricalEventManager.Instance != null)
                HistoricalEventManager.Instance.OnNewspaperEventTriggered += HandleNewspaperEvent;
            if (WorldStateManager.Instance != null)
            {
                WorldStateManager.Instance.OnCampaignEnded += HandleCampaignEnded;
                WorldStateManager.Instance.OnWarDeclared += HandleWarDeclared;
            }
        }

        private void OnDestroy()
        {
            if (StrategicAiManager.Instance != null)
                StrategicAiManager.Instance.OnPlayerProvinceAttacked -= HandleIncomingAttack;
            if (HistoricalEventManager.Instance != null)
                HistoricalEventManager.Instance.OnNewspaperEventTriggered -= HandleNewspaperEvent;
            if (WorldStateManager.Instance != null)
            {
                WorldStateManager.Instance.OnCampaignEnded -= HandleCampaignEnded;
                WorldStateManager.Instance.OnWarDeclared -= HandleWarDeclared;
            }
            if (Instance == this) Instance = null;
        }

        public void AssignCanvas(Canvas canvas)
        {
            rootCanvas = canvas;
        }

        private void EnsureBuilt()
        {
            if (_built || rootCanvas == null) return;
            _built = true;
            BuildTechModal();
            BuildObjectivesModal();
            BuildFortifyModal();
            BuildDiplomacyModal();
            BuildDefenseModal();
            BuildNewspaperModal();
            BuildWarDeclarationNewspaperModal();
            BuildNewGameTutorialModal();
            BuildCampaignEndModal();
        }

        public void CloseAllModals()
        {
            if (_techModal != null) _techModal.gameObject.SetActive(false);
            if (_objModal != null) _objModal.gameObject.SetActive(false);
            if (_fortifyModal != null) _fortifyModal.gameObject.SetActive(false);
            if (_diploModal != null) _diploModal.gameObject.SetActive(false);
            if (_newsModal != null) _newsModal.gameObject.SetActive(false);
            if (_warNewsModal != null) _warNewsModal.gameObject.SetActive(false);
            if (_defenseModal != null) _defenseModal.gameObject.SetActive(false);
        }

        public void OpenFortifyModal(ProvinceRuntimeState prov)
        {
            if (prov == null) return;
            EnsureBuilt();
            _fortifyTargetProv = prov;
            _techModal.gameObject.SetActive(false);
            _diploModal.gameObject.SetActive(false);
            if (_objModal != null) _objModal.gameObject.SetActive(false);

            RefreshFortifyModal();
            _fortifyModal.gameObject.SetActive(true);
            _fortifyModal.SetAsLastSibling();
        }

        private void BuildFortifyModal()
        {
            _fortifyModal = CreateCenteredModal("FortifyProvinceModal", new Vector2(760f, 540f), "STRENGTHEN & FORTIFY PROVINCE",
                () => _fortifyModal.gameObject.SetActive(false));

            _fortifyHeaderText = UIBuilderHelper.CreateText(_fortifyModal, "FortifySub", "", 13.5f,
                UIBuilderHelper.AccentOlive, FontStyles.Bold, TextAlignmentOptions.Left);
            _fortifyHeaderText.rectTransform.anchorMin = new Vector2(0.03f, 0.84f);
            _fortifyHeaderText.rectTransform.anchorMax = new Vector2(0.97f, 0.90f);
            _fortifyHeaderText.rectTransform.offsetMin = Vector2.zero;
            _fortifyHeaderText.rectTransform.offsetMax = Vector2.zero;

            var scroll = UIBuilderHelper.CreateScrollView(_fortifyModal, "FortifyScroll", out _fortifyListContent);
            scroll.anchorMin = new Vector2(0.03f, 0.04f);
            scroll.anchorMax = new Vector2(0.97f, 0.83f);
            scroll.offsetMin = Vector2.zero;
            scroll.offsetMax = Vector2.zero;
            _fortifyModal.gameObject.SetActive(false);
        }

        private void RefreshFortifyModal()
        {
            ClearChildren(_fortifyListContent);
            var world = WorldStateManager.Instance;
            if (world == null || _fortifyTargetProv == null) return;

            string playerId = GameSessionContext.Instance != null ? GameSessionContext.Instance.PlayerCountryId : "GER";
            if (!world.Countries.TryGetValue(playerId, out var c)) return;

            _fortifyHeaderText.text = $"Province: {_fortifyTargetProv.Data.name} ({_fortifyTargetProv.Data.terrain})  |  Treasury: {c.Treasury:N0}g";

            bool trenchMax = _fortifyTargetProv.TrenchLevel >= WorldStateManager.MaxTrenchLevel;
            bool canTrench = world.CanBuildOrUpgradeTrench(playerId, _fortifyTargetProv, out _);
            int trenchCost = WorldStateManager.GetTrenchUpgradeCost(_fortifyTargetProv.TrenchLevel);
            AddFortifyRow(
                $"WW1 Trench Line — {WorldStateManager.GetTrenchLabel(_fortifyTargetProv.TrenchLevel)}",
                "Adds directional map trench diorama, +20/+45/+75% Bunker HP, cover, barbed wire (Lv2+), & concrete line (Lv3).",
                trenchMax ? "MAX (Lv 3)" : $"BUILD Lv{_fortifyTargetProv.TrenchLevel + 1} ({trenchCost}g)",
                trenchMax, canTrench,
                () =>
                {
                    world.BuildOrUpgradeTrench(playerId, _fortifyTargetProv.Data.id, out string msg);
                    AudioManager.Instance?.PlaySfx("sfx_stamp");
                    NotifyHud(msg);
                    RefreshFortifyModal();
                });

            bool ecoMax = _fortifyTargetProv.EconomyLevel >= WorldStateManager.MaxEconomyLevel;
            bool canEco = world.CanUpgradeEconomy(playerId, _fortifyTargetProv, out _);
            int ecoCost = WorldStateManager.GetEconomyUpgradeCost(_fortifyTargetProv.EconomyLevel);
            AddFortifyRow(
                $"Industrial & City Economy — Lv {_fortifyTargetProv.EconomyLevel}/{WorldStateManager.MaxEconomyLevel}",
                "Increases province tax revenue and monthly manpower output by +25% per level.",
                ecoMax ? "MAX (Lv 3)" : $"UPGRADE Lv{_fortifyTargetProv.EconomyLevel + 1} ({ecoCost}g)",
                ecoMax, canEco,
                () =>
                {
                    world.UpgradeProvinceEconomy(playerId, _fortifyTargetProv.Data.id, out string msg);
                    AudioManager.Instance?.PlaySfx("sfx_stamp");
                    NotifyHud(msg);
                    RefreshFortifyModal();
                });

            bool canArt = world.CanBuildDefense(playerId, _fortifyTargetProv, "artillery_battery", out int artCost, out _);
            AddFortifyRow(
                "Artillery Battery (Howitzer Emplacement)",
                "Fires automatic defensive artillery salvos in 2D Battle and increases attacker casualties by +18% in Auto-Resolve.",
                _fortifyTargetProv.HasArtilleryBattery ? "BUILT" : $"BUILD ({artCost}g)",
                _fortifyTargetProv.HasArtilleryBattery, canArt,
                () => BuildDefenseAndRefresh(playerId, "artillery_battery"));

            bool canCoast = world.CanBuildDefense(playerId, _fortifyTargetProv, "coastal_fortress", out int coastCost, out string coastErr);
            string coastBtn = _fortifyTargetProv.HasCoastalFortress ? "BUILT" : (_fortifyTargetProv.HasPort ? $"BUILD ({coastCost}g)" : "COASTAL ONLY");
            AddFortifyRow(
                "Coastal Fortress (Naval Guns)",
                "Blocks enemy Naval Blockades on this port and inflicts +25% casualties on amphibious sea invasions.",
                coastBtn,
                _fortifyTargetProv.HasCoastalFortress, canCoast,
                () => BuildDefenseAndRefresh(playerId, "coastal_fortress"));

            bool canBal = world.CanBuildDefense(playerId, _fortifyTargetProv, "observation_balloon", out int balCost, out _);
            AddFortifyRow(
                "Observation Balloon & Watchtower",
                "Automatically scouts all adjacent enemy provinces every month for free (reveals enemy garrison numbers!).",
                _fortifyTargetProv.HasObservationBalloon ? "BUILT" : $"BUILD ({balCost}g)",
                _fortifyTargetProv.HasObservationBalloon, canBal,
                () => BuildDefenseAndRefresh(playerId, "observation_balloon"));

            bool canHosp = world.CanBuildDefense(playerId, _fortifyTargetProv, "field_hospital", out int hospCost, out _);
            AddFortifyRow(
                "Field Hospital & Supply Depot",
                "Regenerates +300 garrison troops every month (from national manpower) and grants +12 starting Morale in 2D Battle.",
                _fortifyTargetProv.HasFieldHospital ? "BUILT" : $"BUILD ({hospCost}g)",
                _fortifyTargetProv.HasFieldHospital, canHosp,
                () => BuildDefenseAndRefresh(playerId, "field_hospital"));
        }

        private void BuildDefenseAndRefresh(string playerId, string defenseKey)
        {
            if (WorldStateManager.Instance == null || _fortifyTargetProv == null) return;
            WorldStateManager.Instance.BuildProvinceDefense(playerId, _fortifyTargetProv.Data.id, defenseKey, out string msg);
            AudioManager.Instance?.PlaySfx("sfx_stamp");
            NotifyHud(msg);
            RefreshFortifyModal();
        }

        private void AddFortifyRow(string title, string desc, string btnLabel, bool isDone, bool canBuild, System.Action onClick)
        {
            var row = UIBuilderHelper.CreatePanel(_fortifyListContent, $"FortRow_{title}", UIBuilderHelper.ParchmentDark);
            row.gameObject.AddComponent<LayoutElement>().preferredHeight = 68f;

            var info = UIBuilderHelper.CreateText(row, "Info",
                $"<b>{title}</b>\n<size=11.5>{desc}</size>", 13f, UIBuilderHelper.InkDark);
            info.enableAutoSizing = true;
            info.fontSizeMin = 9.5f;
            info.fontSizeMax = 13f;
            info.rectTransform.anchorMin = new Vector2(0.02f, 0.08f);
            info.rectTransform.anchorMax = new Vector2(0.72f, 0.92f);
            info.rectTransform.offsetMin = Vector2.zero;
            info.rectTransform.offsetMax = Vector2.zero;

            Color bg = isDone ? UIBuilderHelper.AccentOlive : (canBuild ? UIBuilderHelper.AccentCrimson : new Color(0.66f, 0.62f, 0.56f, 0.85f));
            Color fg = (isDone || canBuild) ? UIBuilderHelper.InkLight : UIBuilderHelper.InkDark;
            var btn = UIBuilderHelper.CreateButton(row, "BuildBtn", btnLabel, bg, fg, onClick, 12f);
            btn.interactable = !isDone && canBuild;
            var bLbl = btn.GetComponentInChildren<TextMeshProUGUI>();
            if (bLbl != null) { bLbl.enableAutoSizing = true; bLbl.fontSizeMin = 9f; bLbl.fontSizeMax = 12f; }
            var bRt = btn.GetComponent<RectTransform>();
            bRt.anchorMin = new Vector2(0.74f, 0.14f);
            bRt.anchorMax = new Vector2(0.98f, 0.86f);
            bRt.offsetMin = Vector2.zero;
            bRt.offsetMax = Vector2.zero;
        }

        public void ToggleTechModal()
        {
            EnsureBuilt();
            bool open = !_techModal.gameObject.activeSelf;
            if (open)
            {
                _diploModal.gameObject.SetActive(false);
                if (_objModal != null) _objModal.gameObject.SetActive(false);
            }
            _techModal.gameObject.SetActive(open);
            if (open) RefreshTechTreeGraph();
        }

        private void BuildTechModal()
        {
            _techModal = CreateCenteredModal("TechTreeModal", new Vector2(1040f, 640f), "TECHNOLOGY TREE (1914–1918)",
                () => _techModal.gameObject.SetActive(false));

            _techActiveBanner = UIBuilderHelper.CreateText(_techModal, "ActiveResearch", "", 14f,
                UIBuilderHelper.AccentOlive, FontStyles.Bold, TextAlignmentOptions.Left);
            _techActiveBanner.enableAutoSizing = true;
            _techActiveBanner.fontSizeMin = 10f;
            _techActiveBanner.fontSizeMax = 14.5f;
            _techActiveBanner.rectTransform.anchorMin = new Vector2(0.03f, 0.84f);
            _techActiveBanner.rectTransform.anchorMax = new Vector2(0.97f, 0.90f);
            _techActiveBanner.rectTransform.offsetMin = Vector2.zero;
            _techActiveBanner.rectTransform.offsetMax = Vector2.zero;

            string[] tierCols = { "TIER I — 1914 FOUNDATIONS", "TIER II — 1915–1916 TRENCH ERA", "TIER III — 1917–1918 BREAKTHROUGH" };
            for (int t = 0; t < 3; t++)
            {
                var hLbl = UIBuilderHelper.CreateText(_techModal, $"TierHeader_{t}", tierCols[t], 12.5f,
                    UIBuilderHelper.InkMuted, FontStyles.Bold, TextAlignmentOptions.Center);
                hLbl.rectTransform.anchorMin = new Vector2(0.03f + t * 0.32f, 0.78f);
                hLbl.rectTransform.anchorMax = new Vector2(0.33f + t * 0.32f, 0.84f);
                hLbl.rectTransform.offsetMin = Vector2.zero;
                hLbl.rectTransform.offsetMax = Vector2.zero;
            }

            _techGraphRoot = UIBuilderHelper.CreatePanel(_techModal, "TechGraphCanvas", new Color(0.84f, 0.79f, 0.68f, 1f), true);
            _techGraphRoot.anchorMin = new Vector2(0.03f, 0.04f);
            _techGraphRoot.anchorMax = new Vector2(0.97f, 0.78f);
            _techGraphRoot.offsetMin = Vector2.zero;
            _techGraphRoot.offsetMax = Vector2.zero;
            _techModal.gameObject.SetActive(false);
        }

        private void RefreshTechTreeGraph()
        {
            ClearChildren(_techGraphRoot);
            var world = WorldStateManager.Instance;
            var db = GameDataLoader.Instance?.TechTreeDb;
            if (world == null || db?.technologies == null) return;

            string playerId = GameSessionContext.Instance != null ? GameSessionContext.Instance.PlayerCountryId : "GER";
            if (!world.Countries.TryGetValue(playerId, out var c)) return;

            var buffs = NationalBuffDatabase.EvaluateCountryBuffs(playerId, world);
            if (!string.IsNullOrEmpty(c.ActiveResearchTechId))
            {
                var activeTech = WorldStateManager.FindTech(c.ActiveResearchTechId);
                _techActiveBanner.text = $"ACTIVE RESEARCH: {(activeTech != null ? activeTech.name : c.ActiveResearchTechId)}  —  {c.ResearchTurnsRemaining} month(s) left  |  Treasury: {c.Treasury:N0}g";
            }
            else
            {
                string speedBonus = buffs.ResearchTurnReduction > 0 ? $"  |  National Buff: -{buffs.ResearchTurnReduction}m research time" : "";
                _techActiveBanner.text = $"ACTIVE RESEARCH: None  |  Treasury: {c.Treasury:N0}g{speedBonus}  (Click an available node to research)";
            }

            var byTier = new Dictionary<int, List<TechData>> { { 1, new() }, { 2, new() }, { 3, new() } };
            foreach (var tech in db.technologies)
            {
                int tier = Mathf.Clamp(tech.tier, 1, 3);
                byTier[tier].Add(tech);
            }

            const float graphH = 470f;
            const float nodeW = 264f;
            const float nodeH = 62f;
            float[] colCentersX = { 154f, 489f, 824f };

            var nodeCenters = new Dictionary<string, Vector2>();
            for (int tier = 1; tier <= 3; tier++)
            {
                var list = byTier[tier];
                int n = list.Count;
                for (int i = 0; i < n; i++)
                {
                    float yNorm = n == 1 ? 0.5f : (1f - (i + 0.5f) / n);
                    float cy = Mathf.Lerp(42f, graphH - 42f, yNorm);
                    nodeCenters[list[i].id] = new Vector2(colCentersX[tier - 1], cy);
                }
            }

            var linesLayer = new GameObject("BranchLines", typeof(RectTransform));
            linesLayer.transform.SetParent(_techGraphRoot, false);
            UIBuilderHelper.StretchFill(linesLayer.GetComponent<RectTransform>());

            foreach (var tech in db.technologies)
            {
                if (tech.prerequisites == null || !nodeCenters.TryGetValue(tech.id, out var dstCenter)) continue;
                foreach (var preId in tech.prerequisites)
                {
                    if (!nodeCenters.TryGetValue(preId, out var srcCenter)) continue;
                    bool preUnlocked = c.UnlockedTechs.Contains(preId);
                    Color branchCol = preUnlocked ? UIBuilderHelper.AccentOlive : new Color(0.45f, 0.39f, 0.31f, 0.75f);
                    Vector2 pStart = new Vector2(srcCenter.x + nodeW * 0.5f, srcCenter.y);
                    Vector2 pEnd = new Vector2(dstCenter.x - nodeW * 0.5f, dstCenter.y);
                    DrawUiBranchLine(linesLayer.transform, pStart, pEnd, branchCol, preUnlocked ? 4f : 2.5f);
                }
            }

            foreach (var tech in db.technologies)
            {
                if (!nodeCenters.TryGetValue(tech.id, out var center)) continue;
                bool unlocked = c.UnlockedTechs.Contains(tech.id);
                bool active = c.ActiveResearchTechId == tech.id;
                bool canResearch = world.CanStartResearch(playerId, tech.id, out _);

                Color cardCol = unlocked
                    ? UIBuilderHelper.AccentOlive
                    : active
                        ? UIBuilderHelper.AccentBrass
                        : canResearch
                            ? UIBuilderHelper.AccentCrimson
                            : new Color(0.72f, 0.68f, 0.60f, 0.95f);
                Color textCol = (unlocked || canResearch) ? UIBuilderHelper.InkLight : UIBuilderHelper.InkDark;

                int effTurns = Mathf.Max(1, tech.research_turns - buffs.ResearchTurnReduction);
                string statusTxt = unlocked
                    ? "UNLOCKED"
                    : active
                        ? $"RESEARCHING ({c.ResearchTurnsRemaining}m)"
                        : $"{tech.cost_money}g  |  {effTurns} mo";
                string label = $"<b>{tech.name}</b>\n<size=11>[{tech.category}]  {statusTxt}</size>";

                string capturedId = tech.id;
                var btn = UIBuilderHelper.CreateButton(_techGraphRoot, $"TechNode_{tech.id}", label, cardCol, textCol, () =>
                {
                    if (world.StartResearch(playerId, capturedId, out string msg))
                    {
                        AudioManager.Instance?.PlaySfx("sfx_stamp");
                        NotifyHud(msg);
                        RefreshTechTreeGraph();
                    }
                    else
                    {
                        NotifyHud(msg);
                    }
                }, 12.5f);

                btn.interactable = !unlocked && !active;
                var lbl = btn.GetComponentInChildren<TextMeshProUGUI>();
                if (lbl != null)
                {
                    lbl.enableAutoSizing = true;
                    lbl.fontSizeMin = 9.5f;
                    lbl.fontSizeMax = 12.5f;
                }

                var rt = btn.GetComponent<RectTransform>();
                rt.anchorMin = Vector2.zero;
                rt.anchorMax = Vector2.zero;
                rt.pivot = new Vector2(0.5f, 0.5f);
                rt.anchoredPosition = center;
                rt.sizeDelta = new Vector2(nodeW, nodeH);
            }
        }

        private static void DrawUiBranchLine(Transform parent, Vector2 a, Vector2 b, Color color, float thickness)
        {
            var go = new GameObject("Branch", typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var img = go.GetComponent<Image>();
            img.color = color;
            img.raycastTarget = false;

            Vector2 diff = b - a;
            float dist = diff.magnitude;
            float angle = Mathf.Atan2(diff.y, diff.x) * Mathf.Rad2Deg;

            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.zero;
            rt.pivot = new Vector2(0f, 0.5f);
            rt.anchoredPosition = a;
            rt.sizeDelta = new Vector2(dist, thickness);
            rt.localRotation = Quaternion.Euler(0f, 0f, angle);
        }

        public void ToggleObjectivesModal()
        {
            EnsureBuilt();
            bool open = !_objModal.gameObject.activeSelf;
            if (open)
            {
                _techModal.gameObject.SetActive(false);
                _diploModal.gameObject.SetActive(false);
                InteractiveTutorialController.Instance?.NotifyModalOpened("Objectives");
            }
            _objModal.gameObject.SetActive(open);
            if (open) RefreshObjectivesList();
        }

        private void BuildObjectivesModal()
        {
            _objModal = CreateCenteredModal("ObjectivesModal", new Vector2(860f, 560f), "CAMPAIGN CHAPTER OBJECTIVES (DEADLINES & REWARDS)",
                () => _objModal.gameObject.SetActive(false));

            var scroll = UIBuilderHelper.CreateScrollView(_objModal, "ObjectivesScroll", out _objListContent);
            scroll.anchorMin = new Vector2(0.03f, 0.04f);
            scroll.anchorMax = new Vector2(0.97f, 0.88f);
            scroll.offsetMin = Vector2.zero;
            scroll.offsetMax = Vector2.zero;
            _objModal.gameObject.SetActive(false);
        }

        private void RefreshObjectivesList()
        {
            ClearChildren(_objListContent);
            var mgr = CampaignObjectiveManager.Instance;
            if (mgr == null) return;
            mgr.EnsureBuiltForCurrentPlayer();
            mgr.EvaluateActiveChapter(checkDeadline: false);

            int curTurn = GameClock.Instance != null ? GameClock.Instance.TurnNumber : 1;

            for (int ci = 0; ci < mgr.Chapters.Count; ci++)
            {
                var ch = mgr.Chapters[ci];
                bool isCurrent = ci == mgr.CurrentChapterIndex;
                int turnsLeft = Mathf.Max(0, ch.DeadlineTurn - curTurn);
                string statusTag = isCurrent
                    ? $"ACTIVE  |  Deadline: {ch.DeadlineDateLabel} ({turnsLeft} months left)"
                    : (ci < mgr.CurrentChapterIndex ? "PAST CHAPTER" : $"UPCOMING  |  Deadline: {ch.DeadlineDateLabel}");

                AddSectionHeader(_objListContent, $"{ch.ChapterTitle}  —  {statusTag}");

                AddObjectiveCard(ch.Primary, mgr, isCurrent);
                foreach (var bonus in ch.Bonuses)
                    AddObjectiveCard(bonus, mgr, isCurrent);
            }
        }

        private void AddObjectiveCard(ObjectiveTask task, CampaignObjectiveManager mgr, bool isCurrentChapter)
        {
            Color bg = task.IsCompleted
                ? new Color(0.76f, 0.86f, 0.74f, 1f)
                : task.IsExpired
                    ? new Color(0.84f, 0.74f, 0.72f, 0.85f)
                    : UIBuilderHelper.ParchmentDark;

            var row = UIBuilderHelper.CreatePanel(_objListContent, $"Obj_{task.Id}", bg);
            row.gameObject.AddComponent<LayoutElement>().preferredHeight = 62f;

            string kind = task.IsPrimary ? "[PRIMARY]" : "[BONUS]";
            string progress = isCurrentChapter || task.IsCompleted || task.IsExpired ? mgr.GetProgressText(task) : "LOCKED";
            var info = UIBuilderHelper.CreateText(row, "Info",
                $"<b>{kind} {task.Title}</b>\n" +
                $"<size=12>Reward: <b>+{task.RewardGold}g</b>, <b>+{task.RewardManpower:N0} Manpower</b></size>",
                13.5f, UIBuilderHelper.InkDark);
            info.enableAutoSizing = true;
            info.fontSizeMin = 10f;
            info.fontSizeMax = 13.5f;
            info.rectTransform.anchorMin = new Vector2(0.02f, 0.08f);
            info.rectTransform.anchorMax = new Vector2(0.76f, 0.92f);
            info.rectTransform.offsetMin = Vector2.zero;
            info.rectTransform.offsetMax = Vector2.zero;

            Color pCol = task.IsCompleted ? UIBuilderHelper.AccentOlive : (task.IsExpired ? UIBuilderHelper.AccentCrimson : UIBuilderHelper.InkDark);
            var progTxt = UIBuilderHelper.CreateText(row, "Prog", progress, 13.5f, pCol, FontStyles.Bold, TextAlignmentOptions.Right);
            progTxt.enableAutoSizing = true;
            progTxt.fontSizeMin = 10f;
            progTxt.fontSizeMax = 13.5f;
            progTxt.rectTransform.anchorMin = new Vector2(0.77f, 0.1f);
            progTxt.rectTransform.anchorMax = new Vector2(0.98f, 0.9f);
            progTxt.rectTransform.offsetMin = Vector2.zero;
            progTxt.rectTransform.offsetMax = Vector2.zero;
        }

        public void ToggleDiplomacyModal()
        {
            EnsureBuilt();
            bool open = !_diploModal.gameObject.activeSelf;
            if (open)
            {
                _techModal.gameObject.SetActive(false);
                if (_objModal != null) _objModal.gameObject.SetActive(false);
                InteractiveTutorialController.Instance?.NotifyModalOpened("Diplomacy");
            }
            _diploModal.gameObject.SetActive(open);
            if (open) RefreshDiplomacyList();
        }

        private void BuildDiplomacyModal()
        {
            _diploModal = CreateCenteredModal("DiplomacyModal", new Vector2(860f, 580f), "DIPLOMACY & FORMABLE NATIONS",
                () => _diploModal.gameObject.SetActive(false));

            var scroll = UIBuilderHelper.CreateScrollView(_diploModal, "DiploScroll", out _diploListContent);
            scroll.anchorMin = new Vector2(0.03f, 0.04f);
            scroll.anchorMax = new Vector2(0.97f, 0.88f);
            scroll.offsetMin = Vector2.zero;
            scroll.offsetMax = Vector2.zero;
            _diploModal.gameObject.SetActive(false);
        }

        private void RefreshDiplomacyList()
        {
            ClearChildren(_diploListContent);
            var world = WorldStateManager.Instance;
            if (world == null) return;

            string playerId = GameSessionContext.Instance != null ? GameSessionContext.Instance.PlayerCountryId : "GER";
            if (!world.Countries.TryGetValue(playerId, out var player)) return;

            var myBuffs = NationalBuffDatabase.EvaluateCountryBuffs(playerId, world);
            var myOwnBuff = NationalBuffDatabase.GetByCountryId(playerId);
            string ownBuffName = myOwnBuff != null ? myOwnBuff.Title : "None";
            AddSectionHeader(_diploListContent, $"YOUR ACTIVE CAPITAL BUFFS ({myBuffs.ControlledCapitalsCount} capitals)");
            AddSimpleNote(_diploListContent,
                $"Homeland: {ownBuffName}  |  Total: +{myBuffs.MonthlyGold}g/mo, +{myBuffs.MonthlyManpower:N0} MP/mo, -{myBuffs.ResearchTurnReduction} Research Turn, +{Mathf.RoundToInt(myBuffs.CombatPowerBonusPct * 100f)}% Combat");

            var formDb = GameDataLoader.Instance?.FormablesDb;
            if (formDb?.formables != null)
            {
                AddSectionHeader(_diploListContent, "FORMABLE NATIONS (PROCLAMATION)");
                bool anyFormable = false;
                foreach (var f in formDb.formables)
                {
                    if (!string.IsNullOrEmpty(f.source_country_id) && f.source_country_id != playerId) continue;
                    anyFormable = true;

                    bool alreadyFormed = player.FormedNationIds.Contains(f.id);
                    bool canForm = world.CanFormNation(playerId, f, out int owned, out int total);
                    var row = UIBuilderHelper.CreatePanel(_diploListContent, $"Form_{f.id}", UIBuilderHelper.ParchmentDark);
                    row.gameObject.AddComponent<LayoutElement>().preferredHeight = 64f;

                    var info = UIBuilderHelper.CreateText(row, "Info",
                        $"<b>{f.new_name}</b>  ({owned}/{total} key provinces)\n" +
                        $"<size=12>Bonus: +{f.bonus_manpower:N0} Manpower, +{f.bonus_public_order} Public Order</size>",
                        14f, UIBuilderHelper.InkDark);
                    info.rectTransform.anchorMin = new Vector2(0.02f, 0.08f);
                    info.rectTransform.anchorMax = new Vector2(0.70f, 0.92f);
                    info.rectTransform.offsetMin = Vector2.zero;
                    info.rectTransform.offsetMax = Vector2.zero;

                    string fid = f.id;
                    var btn = UIBuilderHelper.CreateButton(row, "FormBtn",
                        alreadyFormed ? "PROCLAIMED" : (canForm ? "FORM NATION" : $"NEED {total - owned} MORE"),
                        alreadyFormed ? UIBuilderHelper.AccentOlive : (canForm ? UIBuilderHelper.AccentBrass : new Color(0.65f, 0.62f, 0.56f, 0.85f)),
                        alreadyFormed ? UIBuilderHelper.InkLight : UIBuilderHelper.InkDark,
                        () =>
                        {
                            if (world.FormNation(playerId, fid, out string msg))
                            {
                                AudioManager.Instance?.PlaySfx("sfx_stamp");
                                NotifyHud(msg);
                                RefreshDiplomacyList();
                            }
                            else NotifyHud(msg);
                        }, 13f);
                    btn.interactable = !alreadyFormed && canForm;
                    var bRt = btn.GetComponent<RectTransform>();
                    bRt.anchorMin = new Vector2(0.72f, 0.16f);
                    bRt.anchorMax = new Vector2(0.98f, 0.84f);
                    bRt.offsetMin = Vector2.zero;
                    bRt.offsetMax = Vector2.zero;
                }
                if (!anyFormable)
                    AddSimpleNote(_diploListContent, "No special formable nation defined for this country.");
            }

            var myPuppets = new List<CountryRuntimeState>();
            foreach (var kv in world.Countries)
                if (kv.Value.PuppetMasterId == playerId && !kv.Value.IsExtinct && world.GetOwnedProvinces(kv.Key).Count > 0)
                    myPuppets.Add(kv.Value);

            AddSectionHeader(_diploListContent, $"PUPPET STATES / VASSALS ({myPuppets.Count})");
            if (myPuppets.Count == 0)
            {
                AddSimpleNote(_diploListContent, "No puppet states. Conquer a nation's last province or demand vassalage below.");
            }
            else
            {
                foreach (var pup in myPuppets)
                {
                    int happy = pup.PuppetHappiness;
                    string mood = happy <= 20 ? "<color=#9E2A2B>REVOLT RISK!</color>" : (happy < 45 ? "<color=#B5741E>Restless</color>" : "<color=#2D6A4F>Loyal</color>");
                    var row = UIBuilderHelper.CreatePanel(_diploListContent, $"Puppet_{pup.Data.id}", UIBuilderHelper.ParchmentDark);
                    row.gameObject.AddComponent<LayoutElement>().preferredHeight = 64f;

                    var info = UIBuilderHelper.CreateText(row, "Info",
                        $"<b>{world.GetFormattedCountryName(pup.Data.id)}</b>\n" +
                        $"<size=11.5>Happiness: <b>{happy}/100</b> ({mood})  |  Tribute: <b>{Mathf.RoundToInt(pup.PuppetGoldTributePct * 100)}% Gold</b>, <b>{Mathf.RoundToInt(pup.PuppetManpowerTributePct * 100)}% MP</b></size>",
                        13f, UIBuilderHelper.InkDark);
                    info.enableAutoSizing = true;
                    info.fontSizeMin = 9.5f;
                    info.fontSizeMax = 13f;
                    info.rectTransform.anchorMin = new Vector2(0.02f, 0.08f);
                    info.rectTransform.anchorMax = new Vector2(0.71f, 0.92f);
                    info.rectTransform.offsetMin = Vector2.zero;
                    info.rectTransform.offsetMax = Vector2.zero;

                    string pupId = pup.Data.id;
                    var appBtn = UIBuilderHelper.CreateButton(row, "AppeaseBtn", "APPEASE (-100g)\n<size=10>+22 Happiness</size>",
                        UIBuilderHelper.AccentOlive, UIBuilderHelper.InkLight, () =>
                        {
                            world.AppeasePuppet(playerId, pupId, out string msg);
                            AudioManager.Instance?.PlaySfx("sfx_stamp");
                            NotifyHud(msg);
                            RefreshDiplomacyList();
                        }, 11.5f);
                    var aRt = appBtn.GetComponent<RectTransform>();
                    aRt.anchorMin = new Vector2(0.73f, 0.12f);
                    aRt.anchorMax = new Vector2(0.98f, 0.88f);
                    aRt.offsetMin = Vector2.zero;
                    aRt.offsetMax = Vector2.zero;
                }
            }

            AddSectionHeader(_diploListContent, $"ACTIVE WARS ({player.AtWarWith.Count})");
            if (player.AtWarWith.Count == 0)
                AddSimpleNote(_diploListContent, "Currently at peace with all nations.");
            else
            {
                foreach (var foeId in new List<string>(player.AtWarWith))
                {
                    if (!world.Countries.TryGetValue(foeId, out var foe)) continue;
                    int foeProvs = world.GetOwnedProvinces(foeId).Count;
                    var foeBuff = NationalBuffDatabase.GetByCountryId(foeId);
                    string foeBuffTxt = foeBuff != null ? $"\n<size=11.5><color=#4A4236>Buff: <b>{foeBuff.Title}</b> ({foeBuff.Description})</color></size>" : "";
                    var row = UIBuilderHelper.CreatePanel(_diploListContent, $"War_{foeId}", UIBuilderHelper.ParchmentDark);
                    row.gameObject.AddComponent<LayoutElement>().preferredHeight = 62f;

                    var info = UIBuilderHelper.CreateText(row, "Info",
                        $"<b>{foe.DisplayName}</b>  —  {foeProvs} provinces  |  AT WAR{foeBuffTxt}", 13.5f, UIBuilderHelper.AccentCrimson);
                    info.rectTransform.anchorMin = new Vector2(0.02f, 0.1f);
                    info.rectTransform.anchorMax = new Vector2(0.70f, 0.9f);
                    info.rectTransform.offsetMin = Vector2.zero;
                    info.rectTransform.offsetMax = Vector2.zero;

                    string capturedFoe = foeId;
                    var btn = UIBuilderHelper.CreateButton(row, "PeaceBtn", "PEACE TREATY (-120g)",
                        UIBuilderHelper.AccentOlive, UIBuilderHelper.InkLight, () =>
                        {
                            world.OfferPeaceTreaty(playerId, capturedFoe, out string msg);
                            AudioManager.Instance?.PlaySfx("sfx_stamp");
                            NotifyHud(msg);
                            RefreshDiplomacyList();
                        }, 12.5f);
                    var bRt = btn.GetComponent<RectTransform>();
                    bRt.anchorMin = new Vector2(0.72f, 0.14f);
                    bRt.anchorMax = new Vector2(0.98f, 0.86f);
                    bRt.offsetMin = Vector2.zero;
                    bRt.offsetMax = Vector2.zero;
                }
            }

            AddSectionHeader(_diploListContent, $"ALLIES ({player.AlliedWith.Count})");
            if (player.AlliedWith.Count == 0)
                AddSimpleNote(_diploListContent, "No active military alliances.");
            else
            {
                foreach (var allyId in new List<string>(player.AlliedWith))
                {
                    if (!world.Countries.TryGetValue(allyId, out var ally)) continue;
                    var allyBuff = NationalBuffDatabase.GetByCountryId(allyId);
                    string allyBuffTxt = allyBuff != null ? $"\n<size=11.5><color=#4A4236>Buff: <b>{allyBuff.Title}</b> ({allyBuff.Description})</color></size>" : "";
                    var row = UIBuilderHelper.CreatePanel(_diploListContent, $"Ally_{allyId}", UIBuilderHelper.ParchmentDark);
                    row.gameObject.AddComponent<LayoutElement>().preferredHeight = 62f;

                    var info = UIBuilderHelper.CreateText(row, "Info",
                        $"<b>{ally.DisplayName}</b>  —  Treasury: {ally.Treasury:N0}g  |  ALLY{allyBuffTxt}", 13.5f, UIBuilderHelper.AccentOlive);
                    info.rectTransform.anchorMin = new Vector2(0.02f, 0.1f);
                    info.rectTransform.anchorMax = new Vector2(0.70f, 0.9f);
                    info.rectTransform.offsetMin = Vector2.zero;
                    info.rectTransform.offsetMax = Vector2.zero;

                    string capturedAlly = allyId;
                    var btn = UIBuilderHelper.CreateButton(row, "AidBtn", "SEND AID (-100g)",
                        UIBuilderHelper.AccentBrass, UIBuilderHelper.InkDark, () =>
                        {
                            world.SendGoldAid(playerId, capturedAlly, 100, out string msg);
                            NotifyHud(msg);
                            RefreshDiplomacyList();
                        }, 12.5f);
                    var bRt = btn.GetComponent<RectTransform>();
                    bRt.anchorMin = new Vector2(0.72f, 0.14f);
                    bRt.anchorMax = new Vector2(0.98f, 0.86f);
                    bRt.offsetMin = Vector2.zero;
                    bRt.offsetMax = Vector2.zero;
                }
            }

            AddSectionHeader(_diploListContent, "NEUTRAL / FOREIGN NATIONS & CAPITAL BUFFS");
            foreach (var kv in world.Countries)
            {
                string cid = kv.Key;
                var other = kv.Value;
                if (cid == playerId || cid == "REB" || player.AtWarWith.Contains(cid) || player.AlliedWith.Contains(cid))
                    continue;
                int provCount = world.GetOwnedProvinces(cid).Count;
                if (provCount <= 0) continue;

                var otherBuff = NationalBuffDatabase.GetByCountryId(cid);
                string otherBuffTxt = otherBuff != null
                    ? $"\n<size=11.5><color=#2D6A4F>Buff: <b>{otherBuff.Title}</b> ({otherBuff.Description})</color></size>"
                    : "";

                var row = UIBuilderHelper.CreatePanel(_diploListContent, $"Other_{cid}", UIBuilderHelper.ParchmentDark);
                row.gameObject.AddComponent<LayoutElement>().preferredHeight = 62f;

                var info = UIBuilderHelper.CreateText(row, "Info",
                    $"<b>{world.GetFormattedCountryName(cid)}</b>  ({provCount} provinces){otherBuffTxt}", 13f, UIBuilderHelper.InkDark);
                info.enableAutoSizing = true;
                info.fontSizeMin = 9.5f;
                info.fontSizeMax = 13f;
                info.rectTransform.anchorMin = new Vector2(0.02f, 0.08f);
                info.rectTransform.anchorMax = new Vector2(0.50f, 0.92f);
                info.rectTransform.offsetMin = Vector2.zero;
                info.rectTransform.offsetMax = Vector2.zero;

                string capturedId = cid;
                var allyBtn = UIBuilderHelper.CreateButton(row, "AllyBtn", "ALLY\n(-150g)",
                    UIBuilderHelper.AccentOlive, UIBuilderHelper.InkLight, () =>
                    {
                        world.RequestAlliance(playerId, capturedId, out string msg);
                        AudioManager.Instance?.PlaySfx("sfx_stamp");
                        NotifyHud(msg);
                        RefreshDiplomacyList();
                    }, 11f);
                var aRt = allyBtn.GetComponent<RectTransform>();
                aRt.anchorMin = new Vector2(0.51f, 0.12f);
                aRt.anchorMax = new Vector2(0.66f, 0.88f);
                aRt.offsetMin = Vector2.zero;
                aRt.offsetMax = Vector2.zero;

                var pupBtn = UIBuilderHelper.CreateButton(row, "PuppetDemandBtn", "PUPPET\n(Scroll)",
                    UIBuilderHelper.AccentBrass, UIBuilderHelper.InkDark, () =>
                    {
                        _diploModal.gameObject.SetActive(false);
                        PuppetTreatyModalUI.Instance?.OpenPuppetTreatyScroll(capturedId, fromCombat: false);
                    }, 11f);
                pupBtn.interactable = string.IsNullOrEmpty(other.PuppetMasterId);
                var pRt = pupBtn.GetComponent<RectTransform>();
                pRt.anchorMin = new Vector2(0.67f, 0.12f);
                pRt.anchorMax = new Vector2(0.82f, 0.88f);
                pRt.offsetMin = Vector2.zero;
                pRt.offsetMax = Vector2.zero;

                var warBtn = UIBuilderHelper.CreateButton(row, "WarBtn", "DECLARE\nWAR",
                    UIBuilderHelper.AccentCrimson, UIBuilderHelper.InkLight, () =>
                    {
                        if (world.DeclareWar(playerId, capturedId))
                        {
                            AudioManager.Instance?.PlaySfx("sfx_whistle");
                            NotifyHud($"WAR DECLARED on {other.DisplayName}!");
                            RefreshDiplomacyList();
                        }
                    }, 11f);
                var wRt = warBtn.GetComponent<RectTransform>();
                wRt.anchorMin = new Vector2(0.83f, 0.12f);
                wRt.anchorMax = new Vector2(0.98f, 0.88f);
                wRt.offsetMin = Vector2.zero;
                wRt.offsetMax = Vector2.zero;
            }
        }

        private void BuildDefenseModal()
        {
            _defenseModal = UIBuilderHelper.CreatePanel(rootCanvas.transform, "IncomingAttackModal", UIBuilderHelper.ParchmentBg);
            _defenseModal.anchorMin = new Vector2(0.5f, 0.5f);
            _defenseModal.anchorMax = new Vector2(0.5f, 0.5f);
            _defenseModal.sizeDelta = new Vector2(560f, 290f);

            var title = UIBuilderHelper.CreateText(_defenseModal, "Title", "ENEMY OFFENSIVE DETECTED!",
                21f, UIBuilderHelper.AccentCrimson, FontStyles.Bold, TextAlignmentOptions.Center);
            title.rectTransform.anchorMin = new Vector2(0.05f, 0.78f);
            title.rectTransform.anchorMax = new Vector2(0.95f, 0.94f);
            title.rectTransform.offsetMin = Vector2.zero;
            title.rectTransform.offsetMax = Vector2.zero;

            _defenseSummaryText = UIBuilderHelper.CreateText(_defenseModal, "Summary", "", 15f,
                UIBuilderHelper.InkDark, FontStyles.Normal, TextAlignmentOptions.Center);
            _defenseSummaryText.rectTransform.anchorMin = new Vector2(0.06f, 0.34f);
            _defenseSummaryText.rectTransform.anchorMax = new Vector2(0.94f, 0.76f);
            _defenseSummaryText.rectTransform.offsetMin = Vector2.zero;
            _defenseSummaryText.rectTransform.offsetMax = Vector2.zero;

            var manualBtn = UIBuilderHelper.CreateButton(_defenseModal, "DefendManualBtn", "COMMAND BATTLE",
                UIBuilderHelper.AccentCrimson, UIBuilderHelper.InkLight, OnDefendManuallyClicked, 15f);
            var mRt = manualBtn.GetComponent<RectTransform>();
            mRt.anchorMin = new Vector2(0.06f, 0.08f);
            mRt.anchorMax = new Vector2(0.48f, 0.27f);
            mRt.offsetMin = Vector2.zero;
            mRt.offsetMax = Vector2.zero;

            var autoBtn = UIBuilderHelper.CreateButton(_defenseModal, "DefendAutoBtn", "AUTO-RESOLVE",
                UIBuilderHelper.AccentOlive, UIBuilderHelper.InkLight, OnDefendAutoClicked, 15f);
            var aRt = autoBtn.GetComponent<RectTransform>();
            aRt.anchorMin = new Vector2(0.52f, 0.08f);
            aRt.anchorMax = new Vector2(0.94f, 0.27f);
            aRt.offsetMin = Vector2.zero;
            aRt.offsetMax = Vector2.zero;

            _defenseModal.gameObject.SetActive(false);
        }

        public void ShowIncomingAttack(IncomingAiAttack atk) => HandleIncomingAttack(atk);

        private void HandleIncomingAttack(IncomingAiAttack atk)
        {
            EnsureBuilt();
            _currentDefense = atk;
            var world = WorldStateManager.Instance;
            string foeName = world != null && world.Countries.TryGetValue(atk.FromProvince.OwnerCountryId, out var c)
                ? c.DisplayName : atk.FromProvince.OwnerCountryId;

            _defenseSummaryText.text =
                $"<b>{foeName}</b> is attacking <b>{atk.TargetProvince.Data.name}</b> from {atk.FromProvince.Data.name}!\n\n" +
                $"Incoming Force: <b>{atk.AttackingTroops:N0}</b>  vs  Your Garrison: <b>{atk.TargetProvince.Troops:N0}</b>\n" +
                $"Terrain: {atk.TargetProvince.Data.terrain}  |  Fortification: <b>{WorldStateManager.GetTrenchLabel(atk.TargetProvince.TrenchLevel)}</b>";

            AudioManager.Instance?.PlaySfx("sfx_whistle");
            _defenseModal.gameObject.SetActive(true);
            _defenseModal.SetAsLastSibling();
        }

        private void OnDefendManuallyClicked()
        {
            _defenseModal.gameObject.SetActive(false);
            if (_currentDefense == null) return;
            var atk = _currentDefense;
            _currentDefense = null;
            TacticalClashUI.Instance?.OpenBattle(atk.FromProvince, atk.TargetProvince, atk.AttackingTroops);
        }

        private void OnDefendAutoClicked()
        {
            _defenseModal.gameObject.SetActive(false);
            if (_currentDefense == null) return;
            var atk = _currentDefense;
            _currentDefense = null;

            var report = CombatResolver.AutoResolveBattle(atk.FromProvince, atk.TargetProvince, atk.AttackingTroops);
            if (report != null)
            {
                string res = report.AttackerWon
                    ? $"DEFEAT! {atk.TargetProvince.Data.name} fell to enemy assault."
                    : $"HELD! {atk.TargetProvince.Data.name} repelled enemy attack!";
                NotifyHud(res);
            }

            if (StrategicAiManager.Instance != null && StrategicAiManager.Instance.TryDequeueNextPlayerDefense(out var next))
                HandleIncomingAttack(next);
        }

        private void BuildNewspaperModal()
        {
            _newsModal = UIBuilderHelper.CreatePanel(rootCanvas.transform, "NewspaperEventModal", UIBuilderHelper.ParchmentBg);
            _newsModal.anchorMin = new Vector2(0.5f, 0.5f);
            _newsModal.anchorMax = new Vector2(0.5f, 0.5f);
            _newsModal.sizeDelta = new Vector2(620f, 340f);

            var masthead = UIBuilderHelper.CreateText(_newsModal, "Masthead", "THE GREAT WAR CHRONICLE — SPECIAL DISPATCH",
                13f, UIBuilderHelper.InkMuted, FontStyles.Bold, TextAlignmentOptions.Center);
            masthead.rectTransform.anchorMin = new Vector2(0.05f, 0.86f);
            masthead.rectTransform.anchorMax = new Vector2(0.95f, 0.95f);
            masthead.rectTransform.offsetMin = Vector2.zero;
            masthead.rectTransform.offsetMax = Vector2.zero;

            _newsHeadline = UIBuilderHelper.CreateText(_newsModal, "Headline", "", 22f,
                UIBuilderHelper.InkDark, FontStyles.Bold, TextAlignmentOptions.Center);
            _newsHeadline.rectTransform.anchorMin = new Vector2(0.05f, 0.72f);
            _newsHeadline.rectTransform.anchorMax = new Vector2(0.95f, 0.86f);
            _newsHeadline.rectTransform.offsetMin = Vector2.zero;
            _newsHeadline.rectTransform.offsetMax = Vector2.zero;

            _newsBody = UIBuilderHelper.CreateText(_newsModal, "Body", "", 15f,
                UIBuilderHelper.InkDark, FontStyles.Normal, TextAlignmentOptions.Center);
            _newsBody.rectTransform.anchorMin = new Vector2(0.07f, 0.36f);
            _newsBody.rectTransform.anchorMax = new Vector2(0.93f, 0.70f);
            _newsBody.rectTransform.offsetMin = Vector2.zero;
            _newsBody.rectTransform.offsetMax = Vector2.zero;

            _newsOptABtn = UIBuilderHelper.CreateButton(_newsModal, "OptABtn", "Option A",
                UIBuilderHelper.AccentOlive, UIBuilderHelper.InkLight, () => ResolveNews(true), 13.5f);
            var aRt = _newsOptABtn.GetComponent<RectTransform>();
            aRt.anchorMin = new Vector2(0.06f, 0.18f);
            aRt.anchorMax = new Vector2(0.94f, 0.32f);
            aRt.offsetMin = Vector2.zero;
            aRt.offsetMax = Vector2.zero;

            _newsOptBBtn = UIBuilderHelper.CreateButton(_newsModal, "OptBBtn", "Option B",
                UIBuilderHelper.AccentBrass, UIBuilderHelper.InkDark, () => ResolveNews(false), 13.5f);
            var bRt = _newsOptBBtn.GetComponent<RectTransform>();
            bRt.anchorMin = new Vector2(0.06f, 0.04f);
            bRt.anchorMax = new Vector2(0.94f, 0.16f);
            bRt.offsetMin = Vector2.zero;
            bRt.offsetMax = Vector2.zero;

            _newsModal.gameObject.SetActive(false);
        }

        private void HandleNewspaperEvent(NewspaperEventData evt)
        {
            EnsureBuilt();
            _currentNews = evt;
            _newsHeadline.text = evt.Headline;
            _newsBody.text = evt.Body;
            var lblA = _newsOptABtn.GetComponentInChildren<TextMeshProUGUI>();
            var lblB = _newsOptBBtn.GetComponentInChildren<TextMeshProUGUI>();
            if (lblA != null) lblA.text = evt.OptionA.Label;
            if (lblB != null) lblB.text = evt.OptionB.Label;

            _newsModal.gameObject.SetActive(true);
            _newsModal.SetAsLastSibling();
        }

        private void ResolveNews(bool chooseA)
        {
            _newsModal.gameObject.SetActive(false);
            if (_currentNews == null || HistoricalEventManager.Instance == null) return;
            string msg = HistoricalEventManager.Instance.ApplyOption(chooseA ? _currentNews.OptionA : _currentNews.OptionB);
            _currentNews = null;
            AudioManager.Instance?.PlaySfx("sfx_stamp");
            if (!string.IsNullOrEmpty(msg)) NotifyHud(msg);
        }

        private void BuildWarDeclarationNewspaperModal()
        {
            _warNewsModal = UIBuilderHelper.CreatePanel(rootCanvas.transform, "WarDeclarationNewsModal", UIBuilderHelper.ParchmentBg);
            _warNewsModal.anchorMin = new Vector2(0.5f, 0.5f);
            _warNewsModal.anchorMax = new Vector2(0.5f, 0.5f);
            _warNewsModal.sizeDelta = new Vector2(620f, 320f);

            var masthead = UIBuilderHelper.CreateText(_warNewsModal, "Masthead", "THE GREAT WAR CHRONICLE — EXTRA EDITION",
                13.5f, UIBuilderHelper.AccentCrimson, FontStyles.Bold, TextAlignmentOptions.Center);
            masthead.rectTransform.anchorMin = new Vector2(0.05f, 0.84f);
            masthead.rectTransform.anchorMax = new Vector2(0.95f, 0.94f);
            masthead.rectTransform.offsetMin = Vector2.zero;
            masthead.rectTransform.offsetMax = Vector2.zero;

            _warNewsHeadline = UIBuilderHelper.CreateText(_warNewsModal, "Headline", "WAR DECLARED!",
                22f, UIBuilderHelper.InkDark, FontStyles.Bold, TextAlignmentOptions.Center);
            _warNewsHeadline.rectTransform.anchorMin = new Vector2(0.05f, 0.64f);
            _warNewsHeadline.rectTransform.anchorMax = new Vector2(0.95f, 0.83f);
            _warNewsHeadline.rectTransform.offsetMin = Vector2.zero;
            _warNewsHeadline.rectTransform.offsetMax = Vector2.zero;

            _warNewsBody = UIBuilderHelper.CreateText(_warNewsModal, "Body", "",
                15f, UIBuilderHelper.InkDark, FontStyles.Normal, TextAlignmentOptions.Center);
            _warNewsBody.rectTransform.anchorMin = new Vector2(0.07f, 0.28f);
            _warNewsBody.rectTransform.anchorMax = new Vector2(0.93f, 0.62f);
            _warNewsBody.rectTransform.offsetMin = Vector2.zero;
            _warNewsBody.rectTransform.offsetMax = Vector2.zero;

            var okBtn = UIBuilderHelper.CreateButton(_warNewsModal, "AckWarBtn", "TO ARMS!",
                UIBuilderHelper.AccentCrimson, UIBuilderHelper.InkLight, () => _warNewsModal.gameObject.SetActive(false), 16f);
            var rt = okBtn.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.28f, 0.06f);
            rt.anchorMax = new Vector2(0.72f, 0.22f);
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            _warNewsModal.gameObject.SetActive(false);
        }

        private void HandleWarDeclared(string attackerId, string defenderId)
        {
            if (GameSessionContext.Instance == null || !GameSessionContext.Instance.CampaignStarted) return;
            string playerId = GameSessionContext.Instance.PlayerCountryId;
            if (attackerId != playerId) return;

            EnsureBuilt();
            var world = WorldStateManager.Instance;
            string atkName = world != null && world.Countries.TryGetValue(attackerId, out var ac) ? ac.DisplayName : attackerId;
            string defName = world != null && world.Countries.TryGetValue(defenderId, out var dc) ? dc.DisplayName : defenderId;
            string dateTxt = GameClock.Instance != null ? GameClock.Instance.CurrentDate.ToString("dd MMM yyyy") : "1914";

            _warNewsHeadline.text = $"{atkName.ToUpper()} DECLARES WAR ON {defName.ToUpper()}!";
            _warNewsBody.text =
                $"<b>{dateTxt}</b> — Diplomatic relations have officially collapsed!\n\n" +
                $"High Command of <b>{atkName}</b> has issued full mobilization orders against <b>{defName}</b>. " +
                $"Border garrisons are now authorized to launch offensives and fortify trenches.";

            GameClock.Instance?.SetSpeed(0);
            AudioManager.Instance?.PlaySfx("sfx_newspaper");
            _warNewsModal.gameObject.SetActive(true);
            _warNewsModal.SetAsLastSibling();
        }

        public void ShowNewGameTutorial()
        {

            if (InteractiveTutorialController.Instance != null)
                InteractiveTutorialController.Instance.StartInteractiveTutorial();
        }

        private void BuildNewGameTutorialModal()
        {
            _tutorialModal = UIBuilderHelper.CreatePanel(rootCanvas.transform, "NewGameTutorialModal", UIBuilderHelper.ParchmentBg);
            _tutorialModal.anchorMin = new Vector2(0.5f, 0.5f);
            _tutorialModal.anchorMax = new Vector2(0.5f, 0.5f);
            _tutorialModal.sizeDelta = new Vector2(760f, 480f);

            _tutTitleText = UIBuilderHelper.CreateText(_tutorialModal, "Title", "",
                19f, UIBuilderHelper.AccentCrimson, FontStyles.Bold, TextAlignmentOptions.Left);
            _tutTitleText.rectTransform.anchorMin = new Vector2(0.04f, 0.86f);
            _tutTitleText.rectTransform.anchorMax = new Vector2(0.82f, 0.96f);
            _tutTitleText.rectTransform.offsetMin = Vector2.zero;
            _tutTitleText.rectTransform.offsetMax = Vector2.zero;

            _tutPageBadgeText = UIBuilderHelper.CreateText(_tutorialModal, "PageBadge", "1 / 5",
                14f, UIBuilderHelper.InkMuted, FontStyles.Bold, TextAlignmentOptions.Right);
            _tutPageBadgeText.rectTransform.anchorMin = new Vector2(0.82f, 0.86f);
            _tutPageBadgeText.rectTransform.anchorMax = new Vector2(0.96f, 0.96f);
            _tutPageBadgeText.rectTransform.offsetMin = Vector2.zero;
            _tutPageBadgeText.rectTransform.offsetMax = Vector2.zero;

            _tutBodyText = UIBuilderHelper.CreateText(_tutorialModal, "Body", "",
                14.5f, UIBuilderHelper.InkDark, FontStyles.Normal, TextAlignmentOptions.TopLeft);
            _tutBodyText.rectTransform.anchorMin = new Vector2(0.05f, 0.19f);
            _tutBodyText.rectTransform.anchorMax = new Vector2(0.95f, 0.84f);
            _tutBodyText.rectTransform.offsetMin = Vector2.zero;
            _tutBodyText.rectTransform.offsetMax = Vector2.zero;

            var skipBtn = UIBuilderHelper.CreateButton(_tutorialModal, "SkipTutBtn", "SKIP TUTORIAL",
                UIBuilderHelper.ParchmentDark, UIBuilderHelper.InkDark, CloseTutorialModal, 13.5f);
            var skRt = skipBtn.GetComponent<RectTransform>();
            skRt.anchorMin = new Vector2(0.04f, 0.04f);
            skRt.anchorMax = new Vector2(0.28f, 0.15f);
            skRt.offsetMin = Vector2.zero;
            skRt.offsetMax = Vector2.zero;

            _tutPrevBtn = UIBuilderHelper.CreateButton(_tutorialModal, "PrevTutBtn", "< PREVIOUS",
                UIBuilderHelper.AccentBrass, UIBuilderHelper.InkDark, () =>
                {
                    if (_tutPageIndex > 0) { _tutPageIndex--; RefreshTutorialPage(); }
                }, 14f);
            var pRt = _tutPrevBtn.GetComponent<RectTransform>();
            pRt.anchorMin = new Vector2(0.46f, 0.04f);
            pRt.anchorMax = new Vector2(0.69f, 0.15f);
            pRt.offsetMin = Vector2.zero;
            pRt.offsetMax = Vector2.zero;

            _tutNextBtn = UIBuilderHelper.CreateButton(_tutorialModal, "NextTutBtn", "NEXT >",
                UIBuilderHelper.AccentOlive, UIBuilderHelper.InkLight, () =>
                {
                    if (_tutPageIndex < TutorialPages.Length - 1)
                    {
                        _tutPageIndex++;
                        RefreshTutorialPage();
                    }
                    else
                    {
                        CloseTutorialModal();
                    }
                }, 14.5f);
            var nRt = _tutNextBtn.GetComponent<RectTransform>();
            nRt.anchorMin = new Vector2(0.71f, 0.04f);
            nRt.anchorMax = new Vector2(0.96f, 0.15f);
            nRt.offsetMin = Vector2.zero;
            nRt.offsetMax = Vector2.zero;

            _tutorialModal.gameObject.SetActive(false);
        }

        private void RefreshTutorialPage()
        {
            var page = TutorialPages[Mathf.Clamp(_tutPageIndex, 0, TutorialPages.Length - 1)];
            _tutTitleText.text = page.Title;
            _tutBodyText.text = page.Body;
            _tutPageBadgeText.text = $"{_tutPageIndex + 1} / {TutorialPages.Length}";
            if (_tutPrevBtn != null) _tutPrevBtn.interactable = _tutPageIndex > 0;
            var nextLbl = _tutNextBtn != null ? _tutNextBtn.GetComponentInChildren<TextMeshProUGUI>() : null;
            if (nextLbl != null)
                nextLbl.text = _tutPageIndex >= TutorialPages.Length - 1 ? "START COMMANDING!" : "NEXT >";
        }

        private void CloseTutorialModal()
        {
            AudioManager.Instance?.PlaySfx("sfx_stamp");
            _tutorialModal.gameObject.SetActive(false);
        }

        private void BuildCampaignEndModal()
        {
            _endModal = UIBuilderHelper.CreatePanel(rootCanvas.transform, "CampaignEndModal", UIBuilderHelper.ParchmentBg);
            _endModal.anchorMin = new Vector2(0.5f, 0.5f);
            _endModal.anchorMax = new Vector2(0.5f, 0.5f);
            _endModal.sizeDelta = new Vector2(560f, 280f);

            _endTitle = UIBuilderHelper.CreateText(_endModal, "Title", "CAMPAIGN COMPLETE",
                26f, UIBuilderHelper.AccentOlive, FontStyles.Bold, TextAlignmentOptions.Center);
            _endTitle.rectTransform.anchorMin = new Vector2(0.05f, 0.72f);
            _endTitle.rectTransform.anchorMax = new Vector2(0.95f, 0.92f);
            _endTitle.rectTransform.offsetMin = Vector2.zero;
            _endTitle.rectTransform.offsetMax = Vector2.zero;

            _endSummary = UIBuilderHelper.CreateText(_endModal, "Summary", "", 16f,
                UIBuilderHelper.InkDark, FontStyles.Normal, TextAlignmentOptions.Center);
            _endSummary.rectTransform.anchorMin = new Vector2(0.06f, 0.34f);
            _endSummary.rectTransform.anchorMax = new Vector2(0.94f, 0.70f);
            _endSummary.rectTransform.offsetMin = Vector2.zero;
            _endSummary.rectTransform.offsetMax = Vector2.zero;

            var sandboxBtn = UIBuilderHelper.CreateButton(_endModal, "SandboxBtn", "CONTINUE SANDBOX",
                UIBuilderHelper.AccentOlive, UIBuilderHelper.InkLight, () => _endModal.gameObject.SetActive(false), 14f);
            var sRt = sandboxBtn.GetComponent<RectTransform>();
            sRt.anchorMin = new Vector2(0.06f, 0.08f);
            sRt.anchorMax = new Vector2(0.48f, 0.27f);
            sRt.offsetMin = Vector2.zero;
            sRt.offsetMax = Vector2.zero;

            var menuBtn = UIBuilderHelper.CreateButton(_endModal, "MenuBtn", "MAIN MENU",
                UIBuilderHelper.AccentCrimson, UIBuilderHelper.InkLight, () => SceneManager.LoadScene("MainMenu"), 14f);
            var mRt = menuBtn.GetComponent<RectTransform>();
            mRt.anchorMin = new Vector2(0.52f, 0.08f);
            mRt.anchorMax = new Vector2(0.94f, 0.27f);
            mRt.offsetMin = Vector2.zero;
            mRt.offsetMax = Vector2.zero;

            _endModal.gameObject.SetActive(false);
        }

        private void HandleCampaignEnded(bool isVictory, string summary)
        {
            EnsureBuilt();
            _endTitle.text = isVictory ? "GRAND VICTORY!" : "CAMPAIGN DEFEAT";
            _endTitle.color = isVictory ? UIBuilderHelper.AccentOlive : UIBuilderHelper.AccentCrimson;
            _endSummary.text = summary;
            _endModal.gameObject.SetActive(true);
            _endModal.SetAsLastSibling();
        }

        private RectTransform CreateCenteredModal(string name, Vector2 size, string titleText, System.Action onClose)
        {
            var panel = UIBuilderHelper.CreatePanel(rootCanvas.transform, name, UIBuilderHelper.ParchmentBg);
            panel.anchorMin = new Vector2(0.5f, 0.5f);
            panel.anchorMax = new Vector2(0.5f, 0.5f);
            panel.sizeDelta = size;

            var title = UIBuilderHelper.CreateText(panel, "Title", titleText, 19f, UIBuilderHelper.InkDark, FontStyles.Bold);
            title.rectTransform.anchorMin = new Vector2(0.03f, 0.90f);
            title.rectTransform.anchorMax = new Vector2(0.88f, 0.98f);
            title.rectTransform.offsetMin = Vector2.zero;
            title.rectTransform.offsetMax = Vector2.zero;

            var closeBtn = UIBuilderHelper.CreateButton(panel, "CloseBtn", "X",
                UIBuilderHelper.AccentCrimson, UIBuilderHelper.InkLight, onClose, 14f);
            var cRt = closeBtn.GetComponent<RectTransform>();
            cRt.anchorMin = new Vector2(1f, 1f);
            cRt.anchorMax = new Vector2(1f, 1f);
            cRt.pivot = new Vector2(1f, 1f);
            cRt.anchoredPosition = new Vector2(-10f, -10f);
            cRt.sizeDelta = new Vector2(34f, 34f);
            return panel;
        }

        private static void AddSectionHeader(RectTransform parent, string text)
        {
            var lbl = UIBuilderHelper.CreateText(parent, "SectionHeader", text, 14f, UIBuilderHelper.AccentCrimson, FontStyles.Bold);
            lbl.gameObject.AddComponent<LayoutElement>().preferredHeight = 28f;
        }

        private static void AddSimpleNote(RectTransform parent, string text)
        {
            var lbl = UIBuilderHelper.CreateText(parent, "Note", text, 13f, UIBuilderHelper.InkMuted, FontStyles.Italic);
            lbl.gameObject.AddComponent<LayoutElement>().preferredHeight = 26f;
        }

        private static void ClearChildren(Transform root)
        {
            for (int i = root.childCount - 1; i >= 0; i--)
                Destroy(root.GetChild(i).gameObject);
        }

        private static void NotifyHud(string msg)
        {
            var hud = FindAnyObjectByType<WorldMapHUD>();
            hud?.ShowExternalToast(msg);
        }
    }
}
