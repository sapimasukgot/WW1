using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace WW1GrandStrategy.UI
{
    /// <summary>
    /// Token warna dan pembangun komponen uGUI bergaya Vintage Military Paper (1914)
    /// dengan kontras tinggi (WCAG AA) dan tata letak responsif.
    /// </summary>
    public static class UIBuilderHelper
    {
        public static readonly Color ParchmentBg = new(0.92f, 0.88f, 0.78f, 0.97f);
        public static readonly Color ParchmentDark = new(0.84f, 0.78f, 0.65f, 0.98f);
        public static readonly Color PanelBorder = new(0.32f, 0.24f, 0.17f, 1f);
        public static readonly Color InkDark = new(0.15f, 0.12f, 0.09f, 1f);
        public static readonly Color InkMuted = new(0.35f, 0.29f, 0.23f, 1f);
        public static readonly Color InkLight = new(0.96f, 0.94f, 0.88f, 1f);
        public static readonly Color AccentCrimson = new(0.55f, 0.16f, 0.16f, 1f);
        public static readonly Color AccentOlive = new(0.24f, 0.36f, 0.24f, 1f);
        public static readonly Color AccentBrass = new(0.68f, 0.52f, 0.20f, 1f);

        public static RectTransform CreatePanel(Transform parent, string name, Color bgColor, bool addOutline = true)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(UnityEngine.UI.Image));
            go.transform.SetParent(parent, false);
            var img = go.GetComponent<UnityEngine.UI.Image>();
            img.color = bgColor;
            img.raycastTarget = true;

            if (addOutline)
            {
                var ol = go.AddComponent<UnityEngine.UI.Outline>();
                ol.effectColor = PanelBorder;
                ol.effectDistance = new Vector2(2f, -2f);
            }
            return go.GetComponent<RectTransform>();
        }

        public static TextMeshProUGUI CreateText(Transform parent, string name, string content, float fontSize,
            Color color, FontStyles style = FontStyles.Normal, TextAlignmentOptions align = TextAlignmentOptions.Left)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
            go.transform.SetParent(parent, false);
            var tmp = go.GetComponent<TextMeshProUGUI>();
            tmp.text = content;
            tmp.fontSize = fontSize;
            tmp.color = color;
            tmp.fontStyle = style;
            tmp.alignment = align;
            tmp.raycastTarget = false;
            return tmp;
        }

        public static UnityEngine.UI.Button CreateButton(Transform parent, string name, string label,
            Color normalColor, Color textColor, Action onClick, float fontSize = 18f)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(UnityEngine.UI.Image), typeof(UnityEngine.UI.Button));
            go.transform.SetParent(parent, false);
            var img = go.GetComponent<UnityEngine.UI.Image>();
            img.color = normalColor;

            var ol = go.AddComponent<UnityEngine.UI.Outline>();
            ol.effectColor = PanelBorder;
            ol.effectDistance = new Vector2(1.5f, -1.5f);

            var btn = go.GetComponent<UnityEngine.UI.Button>();
            // Matikan navigasi keyboard pada tombol agar WASD/Arrow hanya dipakai menggerakkan peta
            var nav = btn.navigation;
            nav.mode = Navigation.Mode.None;
            btn.navigation = nav;

            var cb = btn.colors;
            cb.normalColor = Color.white;
            cb.highlightedColor = new Color(1.12f, 1.10f, 1.05f, 1f);
            cb.pressedColor = new Color(0.82f, 0.80f, 0.76f, 1f);
            cb.disabledColor = new Color(0.6f, 0.6f, 0.6f, 0.6f);
            cb.fadeDuration = 0.12f;
            btn.colors = cb;

            if (onClick != null)
            {
                btn.onClick.AddListener(() =>
                {
                    onClick.Invoke();
                    UnityEngine.EventSystems.EventSystem.current?.SetSelectedGameObject(null);
                });
            }

            var txt = CreateText(go.transform, "Label", label, fontSize, textColor, FontStyles.Bold, TextAlignmentOptions.Center);
            StretchFill(txt.rectTransform, 8f);
            return btn;
        }

        public static RectTransform CreateScrollView(Transform parent, string name, out RectTransform content)
        {
            var scrollGo = new GameObject(name, typeof(RectTransform), typeof(UnityEngine.UI.Image), typeof(UnityEngine.UI.ScrollRect));
            scrollGo.transform.SetParent(parent, false);
            scrollGo.GetComponent<UnityEngine.UI.Image>().color = new Color(0.86f, 0.81f, 0.69f, 0.9f);

            var viewportGo = new GameObject("Viewport", typeof(RectTransform), typeof(UnityEngine.UI.RectMask2D));
            viewportGo.transform.SetParent(scrollGo.transform, false);
            var vpRt = viewportGo.GetComponent<RectTransform>();
            StretchFill(vpRt, 4f);

            var contentGo = new GameObject("Content", typeof(RectTransform), typeof(UnityEngine.UI.VerticalLayoutGroup), typeof(UnityEngine.UI.ContentSizeFitter));
            contentGo.transform.SetParent(viewportGo.transform, false);
            content = contentGo.GetComponent<RectTransform>();
            content.anchorMin = new Vector2(0f, 1f);
            content.anchorMax = new Vector2(1f, 1f);
            content.pivot = new Vector2(0.5f, 1f);
            content.sizeDelta = new Vector2(0f, 0f);

            var vlg = contentGo.GetComponent<UnityEngine.UI.VerticalLayoutGroup>();
            vlg.spacing = 6f;
            vlg.padding = new RectOffset(6, 6, 6, 6);
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;

            var csf = contentGo.GetComponent<UnityEngine.UI.ContentSizeFitter>();
            csf.verticalFit = UnityEngine.UI.ContentSizeFitter.FitMode.PreferredSize;

            var scroll = scrollGo.GetComponent<UnityEngine.UI.ScrollRect>();
            scroll.viewport = vpRt;
            scroll.content = content;
            scroll.horizontal = false;
            scroll.vertical = true;
            scroll.scrollSensitivity = 28f;

            return scrollGo.GetComponent<RectTransform>();
        }

        public static void StretchFill(RectTransform rt, float margin = 0f)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(margin, margin);
            rt.offsetMax = new Vector2(-margin, -margin);
        }
    }
}
