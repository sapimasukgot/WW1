using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using WW1GrandStrategy.Core;
using WW1GrandStrategy.Modding;

namespace WW1GrandStrategy.UI
{

    public class MainMenuUI : MonoBehaviour
    {
        [SerializeField] private Canvas rootCanvas;
        [SerializeField] private GameAssetBank assetBank;

        private RectTransform _homePanel;
        private RectTransform _modsPanel;
        private RectTransform _modsListContent;
        private TMP_InputField _jsonEditorField;
        private TMP_InputField _newModNameField;
        private TMP_Dropdown _fileDropdown;
        private TextMeshProUGUI _editorStatusText;
        private TextMeshProUGUI _activeModLabel;

        private ModEntryInfo _selectedMod;
        private string _selectedFile = "combat_config.json";

        public void AssignReferences(Canvas canvas, GameAssetBank bank)
        {
            rootCanvas = canvas;
            assetBank = bank;
        }

        private void Start()
        {
            if (rootCanvas == null) rootCanvas = FindAnyObjectByType<Canvas>();
            BuildUI();
            ShowHomeTab();
        }

        private void BuildUI()
        {
            var root = rootCanvas.transform;

            var bg = UIBuilderHelper.CreatePanel(root, "Backdrop", new Color(0.18f, 0.15f, 0.12f, 1f), false);
            UIBuilderHelper.StretchFill(bg);

            var header = UIBuilderHelper.CreatePanel(root, "HeaderBar", UIBuilderHelper.ParchmentDark);
            header.anchorMin = new Vector2(0f, 1f);
            header.anchorMax = new Vector2(1f, 1f);
            header.pivot = new Vector2(0.5f, 1f);
            header.anchoredPosition = Vector2.zero;
            header.sizeDelta = new Vector2(0f, 96f);

            var title = UIBuilderHelper.CreateText(header, "GameTitle",
                "THE GREAT WAR 1914: COUNTRYBALL GRAND STRATEGY", 30f, UIBuilderHelper.InkDark, FontStyles.Bold, TextAlignmentOptions.Left);
            title.rectTransform.anchorMin = new Vector2(0f, 0f);
            title.rectTransform.anchorMax = new Vector2(0.7f, 1f);
            title.rectTransform.offsetMin = new Vector2(32f, 12f);
            title.rectTransform.offsetMax = new Vector2(-12f, -12f);

            var sub = UIBuilderHelper.CreateText(header, "SubTitle",
                "290+ Historical 1914 Regions  |  Full AI Sandbox  |  Data-Driven Modding", 15f, UIBuilderHelper.InkMuted, FontStyles.Normal, TextAlignmentOptions.Right);
            sub.rectTransform.anchorMin = new Vector2(0.55f, 0f);
            sub.rectTransform.anchorMax = new Vector2(1f, 1f);
            sub.rectTransform.offsetMin = new Vector2(0f, 12f);
            sub.rectTransform.offsetMax = new Vector2(-32f, -12f);

            BuildHomePanel(root);
            BuildModsPanel(root);
        }

        private void BuildHomePanel(Transform root)
        {
            _homePanel = UIBuilderHelper.CreatePanel(root, "HomePanel", UIBuilderHelper.ParchmentBg);
            _homePanel.anchorMin = new Vector2(0.5f, 0.5f);
            _homePanel.anchorMax = new Vector2(0.5f, 0.5f);
            _homePanel.sizeDelta = new Vector2(560f, 0f);
            _homePanel.anchoredPosition = new Vector2(0f, -24f);

            var csf = _homePanel.gameObject.AddComponent<UnityEngine.UI.ContentSizeFitter>();
            csf.horizontalFit = UnityEngine.UI.ContentSizeFitter.FitMode.Unconstrained;
            csf.verticalFit = UnityEngine.UI.ContentSizeFitter.FitMode.PreferredSize;

            var vlg = _homePanel.gameObject.AddComponent<UnityEngine.UI.VerticalLayoutGroup>();
            vlg.padding = new RectOffset(36, 36, 28, 28);
            vlg.spacing = 14f;
            vlg.childControlWidth = true;
            vlg.childControlHeight = false;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;

            var cardTitle = UIBuilderHelper.CreateText(_homePanel, "MenuHeading", "MAIN CAMPAIGN (JULY 28, 1914)",
                22f, UIBuilderHelper.InkDark, FontStyles.Bold, TextAlignmentOptions.Center);
            cardTitle.gameObject.AddComponent<UnityEngine.UI.LayoutElement>().preferredHeight = 38f;

            string latestSave = CampaignSaveManager.GetLatestSavePath();
            if (!string.IsNullOrEmpty(latestSave))
            {
                var contBtn = UIBuilderHelper.CreateButton(_homePanel, "ContinueCampaignBtn", "CONTINUE SAVED CAMPAIGN",
                    UIBuilderHelper.AccentBrass, UIBuilderHelper.InkDark, () =>
                    {
                        if (GameSessionContext.Instance != null)
                        {
                            GameSessionContext.Instance.ResetForNewCampaign();
                            GameSessionContext.Instance.PendingLoadSavePath = latestSave;
                        }
                        SceneManager.LoadScene("WorldMap");
                    }, 19f);
                contBtn.gameObject.AddComponent<UnityEngine.UI.LayoutElement>().preferredHeight = 58f;
            }

            var startBtn = UIBuilderHelper.CreateButton(_homePanel, "StartCampaignBtn", "NEW CAMPAIGN (WORLD MAP)",
                UIBuilderHelper.AccentCrimson, UIBuilderHelper.InkLight, OnStartCampaignClicked, 20f);
            startBtn.gameObject.AddComponent<UnityEngine.UI.LayoutElement>().preferredHeight = 64f;

            var modsBtn = UIBuilderHelper.CreateButton(_homePanel, "ModsTabBtn", "MODS & IN-GAME DATA EDITOR",
                UIBuilderHelper.AccentOlive, UIBuilderHelper.InkLight, ShowModsTab, 20f);
            modsBtn.gameObject.AddComponent<UnityEngine.UI.LayoutElement>().preferredHeight = 64f;

            var quitBtn = UIBuilderHelper.CreateButton(_homePanel, "QuitBtn", "EXIT TO DESKTOP",
                UIBuilderHelper.ParchmentDark, UIBuilderHelper.InkDark, OnQuitClicked, 18f);
            quitBtn.gameObject.AddComponent<UnityEngine.UI.LayoutElement>().preferredHeight = 52f;

            var info = UIBuilderHelper.CreateText(_homePanel, "InfoFoot",
                "Tip: Buka tab Mods untuk mempelajari struktur JSON game atau membuat Mod tanpa menyentuh file inti.",
                14f, UIBuilderHelper.InkMuted, FontStyles.Italic, TextAlignmentOptions.Center);
            info.gameObject.AddComponent<UnityEngine.UI.LayoutElement>().preferredHeight = 48f;
        }

        private void BuildModsPanel(Transform root)
        {
            _modsPanel = UIBuilderHelper.CreatePanel(root, "ModsPanel", UIBuilderHelper.ParchmentBg);
            _modsPanel.anchorMin = new Vector2(0.04f, 0.05f);
            _modsPanel.anchorMax = new Vector2(0.96f, 0.88f);
            _modsPanel.offsetMin = Vector2.zero;
            _modsPanel.offsetMax = Vector2.zero;

            var leftCol = UIBuilderHelper.CreatePanel(_modsPanel, "ModListColumn", UIBuilderHelper.ParchmentDark);
            leftCol.anchorMin = new Vector2(0f, 0f);
            leftCol.anchorMax = new Vector2(0.36f, 1f);
            leftCol.offsetMin = new Vector2(16f, 16f);
            leftCol.offsetMax = new Vector2(-8f, -16f);

            var leftTitle = UIBuilderHelper.CreateText(leftCol, "Title", "INSTALLED MODS", 18f, UIBuilderHelper.InkDark, FontStyles.Bold);
            leftTitle.rectTransform.anchorMin = new Vector2(0f, 1f);
            leftTitle.rectTransform.anchorMax = new Vector2(1f, 1f);
            leftTitle.rectTransform.pivot = new Vector2(0.5f, 1f);
            leftTitle.rectTransform.sizeDelta = new Vector2(-24f, 34f);
            leftTitle.rectTransform.anchoredPosition = new Vector2(0f, -10f);

            var scrollRt = UIBuilderHelper.CreateScrollView(leftCol, "ModsScroll", out _modsListContent);
            scrollRt.anchorMin = new Vector2(0f, 0.34f);
            scrollRt.anchorMax = new Vector2(1f, 0.92f);
            scrollRt.offsetMin = new Vector2(12f, 8f);
            scrollRt.offsetMax = new Vector2(-12f, -4f);

            _newModNameField = CreateInputField(leftCol, "NewModNameInput", "Nama mod baru...", false);
            var nmRt = _newModNameField.GetComponent<RectTransform>();
            nmRt.anchorMin = new Vector2(0f, 0.25f);
            nmRt.anchorMax = new Vector2(1f, 0.32f);
            nmRt.offsetMin = new Vector2(12f, 2f);
            nmRt.offsetMax = new Vector2(-12f, -2f);

            var createBtn = UIBuilderHelper.CreateButton(leftCol, "CreateModBtn", "CREATE NEW MOD TEMPLATE",
                UIBuilderHelper.AccentOlive, UIBuilderHelper.InkLight, OnCreateModClicked, 15f);
            createBtn.GetComponent<RectTransform>().anchorMin = new Vector2(0f, 0.17f);
            createBtn.GetComponent<RectTransform>().anchorMax = new Vector2(1f, 0.24f);
            createBtn.GetComponent<RectTransform>().offsetMin = new Vector2(12f, 2f);
            createBtn.GetComponent<RectTransform>().offsetMax = new Vector2(-12f, -2f);

            var reloadBtn = UIBuilderHelper.CreateButton(leftCol, "ReloadModsBtn", "RELOAD MODS",
                UIBuilderHelper.AccentBrass, UIBuilderHelper.InkDark, OnReloadModsClicked, 15f);
            reloadBtn.GetComponent<RectTransform>().anchorMin = new Vector2(0f, 0.09f);
            reloadBtn.GetComponent<RectTransform>().anchorMax = new Vector2(0.49f, 0.16f);
            reloadBtn.GetComponent<RectTransform>().offsetMin = new Vector2(12f, 2f);
            reloadBtn.GetComponent<RectTransform>().offsetMax = new Vector2(-4f, -2f);

            var openBtn = UIBuilderHelper.CreateButton(leftCol, "OpenFolderBtn", "OPEN MODS FOLDER",
                UIBuilderHelper.ParchmentBg, UIBuilderHelper.InkDark, () => ModManager.Instance?.OpenModsFolder(), 15f);
            openBtn.GetComponent<RectTransform>().anchorMin = new Vector2(0.51f, 0.09f);
            openBtn.GetComponent<RectTransform>().anchorMax = new Vector2(1f, 0.16f);
            openBtn.GetComponent<RectTransform>().offsetMin = new Vector2(4f, 2f);
            openBtn.GetComponent<RectTransform>().offsetMax = new Vector2(-12f, -2f);

            var backBtn = UIBuilderHelper.CreateButton(leftCol, "BackBtn", "BACK TO MAIN MENU",
                UIBuilderHelper.AccentCrimson, UIBuilderHelper.InkLight, ShowHomeTab, 16f);
            backBtn.GetComponent<RectTransform>().anchorMin = new Vector2(0f, 0.01f);
            backBtn.GetComponent<RectTransform>().anchorMax = new Vector2(1f, 0.08f);
            backBtn.GetComponent<RectTransform>().offsetMin = new Vector2(12f, 4f);
            backBtn.GetComponent<RectTransform>().offsetMax = new Vector2(-12f, -2f);

            var rightCol = UIBuilderHelper.CreatePanel(_modsPanel, "EditorColumn", UIBuilderHelper.ParchmentDark);
            rightCol.anchorMin = new Vector2(0.37f, 0f);
            rightCol.anchorMax = new Vector2(1f, 1f);
            rightCol.offsetMin = new Vector2(8f, 16f);
            rightCol.offsetMax = new Vector2(-16f, -16f);

            _activeModLabel = UIBuilderHelper.CreateText(rightCol, "ActiveModLabel",
                "IN-GAME DATA EDITOR (Pilih mod di kiri untuk mengedit override JSON)", 16f, UIBuilderHelper.InkDark, FontStyles.Bold);
            _activeModLabel.rectTransform.anchorMin = new Vector2(0f, 0.92f);
            _activeModLabel.rectTransform.anchorMax = new Vector2(0.62f, 0.99f);
            _activeModLabel.rectTransform.offsetMin = new Vector2(12f, 4f);
            _activeModLabel.rectTransform.offsetMax = new Vector2(-4f, -4f);

            _fileDropdown = CreateDropdown(rightCol, "FileDropdown", ModManager.EditableDataFiles);
            var ddRt = _fileDropdown.GetComponent<RectTransform>();
            ddRt.anchorMin = new Vector2(0.63f, 0.92f);
            ddRt.anchorMax = new Vector2(0.84f, 0.985f);
            ddRt.offsetMin = Vector2.zero;
            ddRt.offsetMax = Vector2.zero;
            _fileDropdown.onValueChanged.AddListener(OnEditorFileChanged);

            var saveBtn = UIBuilderHelper.CreateButton(rightCol, "SaveJsonBtn", "SAVE TO MOD",
                UIBuilderHelper.AccentOlive, UIBuilderHelper.InkLight, OnSaveEditorClicked, 15f);
            saveBtn.GetComponent<RectTransform>().anchorMin = new Vector2(0.85f, 0.92f);
            saveBtn.GetComponent<RectTransform>().anchorMax = new Vector2(0.99f, 0.985f);
            saveBtn.GetComponent<RectTransform>().offsetMin = new Vector2(4f, 0f);
            saveBtn.GetComponent<RectTransform>().offsetMax = new Vector2(-8f, 0f);

            _jsonEditorField = CreateInputField(rightCol, "JsonEditorInput", "{}", true);
            var edRt = _jsonEditorField.GetComponent<RectTransform>();
            edRt.anchorMin = new Vector2(0f, 0.08f);
            edRt.anchorMax = new Vector2(1f, 0.91f);
            edRt.offsetMin = new Vector2(12f, 4f);
            edRt.offsetMax = new Vector2(-12f, -4f);

            _editorStatusText = UIBuilderHelper.CreateText(rightCol, "EditorStatus",
                "Status: Siap.", 14f, UIBuilderHelper.InkMuted);
            _editorStatusText.rectTransform.anchorMin = new Vector2(0f, 0.01f);
            _editorStatusText.rectTransform.anchorMax = new Vector2(1f, 0.07f);
            _editorStatusText.rectTransform.offsetMin = new Vector2(12f, 4f);
            _editorStatusText.rectTransform.offsetMax = new Vector2(-12f, -2f);
        }

        private TMP_InputField CreateInputField(Transform parent, string name, string placeholder, bool multiline)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(UnityEngine.UI.Image), typeof(TMP_InputField));
            go.transform.SetParent(parent, false);
            go.GetComponent<UnityEngine.UI.Image>().color = new Color(0.97f, 0.95f, 0.89f, 1f);
            var ol = go.AddComponent<UnityEngine.UI.Outline>();
            ol.effectColor = UIBuilderHelper.PanelBorder;

            var textArea = new GameObject("TextArea", typeof(RectTransform), typeof(UnityEngine.UI.RectMask2D));
            textArea.transform.SetParent(go.transform, false);
            UIBuilderHelper.StretchFill(textArea.GetComponent<RectTransform>(), 8f);

            var ph = UIBuilderHelper.CreateText(textArea.transform, "Placeholder", placeholder, 14f, UIBuilderHelper.InkMuted, FontStyles.Italic);
            UIBuilderHelper.StretchFill(ph.rectTransform);

            var txt = UIBuilderHelper.CreateText(textArea.transform, "Text", "", 14f, UIBuilderHelper.InkDark);
            txt.alignment = multiline ? TextAlignmentOptions.TopLeft : TextAlignmentOptions.MidlineLeft;
            UIBuilderHelper.StretchFill(txt.rectTransform);

            var input = go.GetComponent<TMP_InputField>();
            input.textViewport = textArea.GetComponent<RectTransform>();
            input.textComponent = txt;
            input.placeholder = ph;
            input.lineType = multiline ? TMP_InputField.LineType.MultiLineNewline : TMP_InputField.LineType.SingleLine;
            return input;
        }

        private TMP_Dropdown CreateDropdown(Transform parent, string name, string[] options)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(UnityEngine.UI.Image), typeof(TMP_Dropdown));
            go.transform.SetParent(parent, false);
            go.GetComponent<UnityEngine.UI.Image>().color = UIBuilderHelper.ParchmentBg;
            go.AddComponent<UnityEngine.UI.Outline>().effectColor = UIBuilderHelper.PanelBorder;

            var label = UIBuilderHelper.CreateText(go.transform, "Label", options[0], 14f, UIBuilderHelper.InkDark, FontStyles.Bold, TextAlignmentOptions.Left);
            UIBuilderHelper.StretchFill(label.rectTransform, 8f);

            var template = UIBuilderHelper.CreatePanel(go.transform, "Template", UIBuilderHelper.ParchmentBg);
            template.anchorMin = new Vector2(0f, 0f);
            template.anchorMax = new Vector2(1f, 0f);
            template.pivot = new Vector2(0.5f, 1f);
            template.sizeDelta = new Vector2(0f, 180f);
            var sr = template.gameObject.AddComponent<UnityEngine.UI.ScrollRect>();

            var viewport = new GameObject("Viewport", typeof(RectTransform), typeof(UnityEngine.UI.Image), typeof(UnityEngine.UI.Mask));
            viewport.transform.SetParent(template, false);
            viewport.GetComponent<UnityEngine.UI.Mask>().showMaskGraphic = false;
            var vpRt = viewport.GetComponent<RectTransform>();
            UIBuilderHelper.StretchFill(vpRt, 2f);

            var content = new GameObject("Content", typeof(RectTransform));
            content.transform.SetParent(viewport.transform, false);
            var contentRt = content.GetComponent<RectTransform>();
            contentRt.anchorMin = new Vector2(0f, 1f);
            contentRt.anchorMax = new Vector2(1f, 1f);
            contentRt.pivot = new Vector2(0.5f, 1f);
            contentRt.sizeDelta = new Vector2(0f, 28f);

            var item = new GameObject("Item", typeof(RectTransform), typeof(UnityEngine.UI.Toggle));
            item.transform.SetParent(contentRt, false);
            var itemRt = item.GetComponent<RectTransform>();
            itemRt.anchorMin = new Vector2(0f, 0.5f);
            itemRt.anchorMax = new Vector2(1f, 0.5f);
            itemRt.sizeDelta = new Vector2(0f, 28f);

            var itemBg = new GameObject("Item Background", typeof(RectTransform), typeof(UnityEngine.UI.Image));
            itemBg.transform.SetParent(item.transform, false);
            itemBg.GetComponent<UnityEngine.UI.Image>().color = UIBuilderHelper.ParchmentDark;
            UIBuilderHelper.StretchFill(itemBg.GetComponent<RectTransform>());

            var itemLbl = UIBuilderHelper.CreateText(item.transform, "Item Label", "", 14f, UIBuilderHelper.InkDark);
            UIBuilderHelper.StretchFill(itemLbl.rectTransform, 6f);

            sr.viewport = vpRt;
            sr.content = contentRt;
            sr.horizontal = false;
            template.gameObject.SetActive(false);

            var dd = go.GetComponent<TMP_Dropdown>();
            dd.captionText = label;
            dd.template = template;
            dd.itemText = itemLbl;
            dd.ClearOptions();
            dd.AddOptions(new List<string>(options));
            return dd;
        }

        public void ShowHomeTab()
        {
            _homePanel.gameObject.SetActive(true);
            _modsPanel.gameObject.SetActive(false);
        }

        public void ShowModsTab()
        {
            _homePanel.gameObject.SetActive(false);
            _modsPanel.gameObject.SetActive(true);
            RefreshModsList();
            LoadSelectedFileIntoEditor();
        }

        private void RefreshModsList()
        {
            if (_modsListContent == null || ModManager.Instance == null) return;
            for (int i = _modsListContent.childCount - 1; i >= 0; i--)
                Destroy(_modsListContent.GetChild(i).gameObject);

            foreach (var mod in ModManager.Instance.DiscoveredMods)
            {
                var row = UIBuilderHelper.CreatePanel(_modsListContent, $"Mod_{mod.manifest.id}", UIBuilderHelper.ParchmentBg);
                row.gameObject.AddComponent<UnityEngine.UI.LayoutElement>().preferredHeight = 76f;

                var title = UIBuilderHelper.CreateText(row, "Title",
                    $"{mod.manifest.name} (v{mod.manifest.version})", 15f, UIBuilderHelper.InkDark, FontStyles.Bold);
                title.rectTransform.anchorMin = new Vector2(0f, 0.48f);
                title.rectTransform.anchorMax = new Vector2(0.62f, 0.95f);
                title.rectTransform.offsetMin = new Vector2(8f, 0f);
                title.rectTransform.offsetMax = new Vector2(0f, 0f);

                var desc = UIBuilderHelper.CreateText(row, "Desc", mod.manifest.description, 12f, UIBuilderHelper.InkMuted);
                desc.rectTransform.anchorMin = new Vector2(0f, 0.05f);
                desc.rectTransform.anchorMax = new Vector2(0.62f, 0.48f);
                desc.rectTransform.offsetMin = new Vector2(8f, 2f);
                desc.rectTransform.offsetMax = new Vector2(0f, 0f);

                bool isOn = mod.isEnabled;
                var toggleBtn = UIBuilderHelper.CreateButton(row, "ToggleBtn", isOn ? "ENABLED" : "DISABLED",
                    isOn ? UIBuilderHelper.AccentOlive : UIBuilderHelper.ParchmentDark,
                    isOn ? UIBuilderHelper.InkLight : UIBuilderHelper.InkDark,
                    () =>
                    {
                        ModManager.Instance.SetModEnabled(mod.manifest.id, !mod.isEnabled);
                        ModManager.Instance.ApplyActiveMods();
                        RefreshModsList();
                    }, 12f);
                toggleBtn.GetComponent<RectTransform>().anchorMin = new Vector2(0.64f, 0.52f);
                toggleBtn.GetComponent<RectTransform>().anchorMax = new Vector2(0.98f, 0.92f);
                toggleBtn.GetComponent<RectTransform>().offsetMin = Vector2.zero;
                toggleBtn.GetComponent<RectTransform>().offsetMax = Vector2.zero;

                var editBtn = UIBuilderHelper.CreateButton(row, "EditBtn", "EDIT JSON",
                    UIBuilderHelper.AccentBrass, UIBuilderHelper.InkDark,
                    () =>
                    {
                        _selectedMod = mod;
                        LoadSelectedFileIntoEditor();
                    }, 12f);
                editBtn.GetComponent<RectTransform>().anchorMin = new Vector2(0.64f, 0.08f);
                editBtn.GetComponent<RectTransform>().anchorMax = new Vector2(0.98f, 0.48f);
                editBtn.GetComponent<RectTransform>().offsetMin = Vector2.zero;
                editBtn.GetComponent<RectTransform>().offsetMax = Vector2.zero;
            }
        }

        private void OnEditorFileChanged(int idx)
        {
            _selectedFile = ModManager.EditableDataFiles[idx];
            LoadSelectedFileIntoEditor();
        }

        private void LoadSelectedFileIntoEditor()
        {
            if (ModManager.Instance == null || _jsonEditorField == null) return;
            string content = ModManager.Instance.LoadFileForEditor(_selectedMod, _selectedFile, out bool isOverride);
            _jsonEditorField.text = content;

            if (_selectedMod == null)
            {
                _activeModLabel.text = "MODE BACA SAJA (Pilih Mod di kiri untuk menyimpan perubahan)";
                _editorStatusText.text = $"Menampilkan file dasar game: {_selectedFile}";
            }
            else
            {
                _activeModLabel.text = $"EDITING MOD: {_selectedMod.manifest.name}";
                _editorStatusText.text = isOverride
                    ? $"Mengedit override mod: {_selectedMod.folderName}/Data/{_selectedFile}"
                    : $"Belum ada override; isi dasar {_selectedFile} disalin ke editor.";
            }
        }

        private void OnSaveEditorClicked()
        {
            if (ModManager.Instance == null) return;
            ModManager.Instance.SaveModFile(_selectedMod, _selectedFile, _jsonEditorField.text, out string msg);
            _editorStatusText.text = msg;
        }

        private void OnCreateModClicked()
        {
            if (ModManager.Instance == null) return;
            _selectedMod = ModManager.Instance.CreateNewModTemplate(_newModNameField.text);
            _newModNameField.text = "";
            RefreshModsList();
            LoadSelectedFileIntoEditor();
            _editorStatusText.text = $"Template mod baru dibuat: {_selectedMod.folderName}";
        }

        private void OnReloadModsClicked()
        {
            ModManager.Instance?.ReloadMods();
            RefreshModsList();
            LoadSelectedFileIntoEditor();
            _editorStatusText.text = "Seluruh Mod dimuat ulang.";
        }

        private void OnStartCampaignClicked()
        {
            GameSessionContext.Instance?.ResetForNewCampaign();
            SceneManager.LoadScene("WorldMap");
        }

        private void OnQuitClicked()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
