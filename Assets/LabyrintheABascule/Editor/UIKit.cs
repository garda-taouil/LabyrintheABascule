using Labyrinthe.UI;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace Labyrinthe.EditorTools
{
    internal enum ButtonStyle
    {
        Primary,
        Secondary,
        Danger,
        Ghost
    }

    /// <summary>
    /// Petits outils pour construire une interface uGUI + TextMeshPro propre et cohérente :
    /// palette de couleurs, cartes arrondies, textes, boutons, piles verticales/horizontales.
    /// </summary>
    internal static class UIKit
    {
        // --- Palette ---
        public static readonly Color Dim = new Color(0.02f, 0.03f, 0.05f, 0.62f);
        public static readonly Color Card = new Color(0.07f, 0.09f, 0.13f, 0.90f);
        public static readonly Color CardLight = new Color(0.13f, 0.16f, 0.22f, 0.95f);
        public static readonly Color Accent = new Color(0.99f, 0.73f, 0.27f, 1f);
        public static readonly Color AccentText = new Color(0.11f, 0.08f, 0.04f, 1f);
        public static readonly Color Secondary = new Color(0.24f, 0.29f, 0.38f, 1f);
        public static readonly Color Danger = new Color(0.86f, 0.33f, 0.33f, 1f);
        public static readonly Color TextMain = new Color(0.96f, 0.97f, 0.99f, 1f);
        public static readonly Color TextMuted = new Color(0.66f, 0.72f, 0.80f, 1f);
        public static readonly Color Gold = new Color(1f, 0.82f, 0.32f, 1f);
        public static readonly Color Green = new Color(0.40f, 0.92f, 0.58f, 1f);

        public static Sprite Rounded;
        public static Sprite SoftCircle;
        public static TMP_FontAsset Font;

        public static void Init(AssetLibrary lib)
        {
            Rounded = lib.RoundedSprite;
            SoftCircle = lib.SoftCircleSprite;
            Font = lib.Font;
        }

        // ------------------------------------------------------------------ Structure

        public static Canvas MakeCanvas(string name, int sortingOrder)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = sortingOrder;
            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            // 1 = on s'aligne sur la HAUTEUR : l'interface garde toujours 1080 unités de haut,
            // donc rien ne se chevauche sur un écran / une vue Game plus large que 16:9.
            scaler.matchWidthOrHeight = 1f;
            go.AddComponent<GraphicRaycaster>();
            return canvas;
        }

        public static EventSystem MakeEventSystem()
        {
            var go = new GameObject("EventSystem");
            var es = go.AddComponent<EventSystem>();
            // Module d'entrée de l'Input System (ses actions UI par défaut sont attribuées au démarrage).
            go.AddComponent<InputSystemUIInputModule>();
            return es;
        }

        public static RectTransform Node(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return (RectTransform)go.transform;
        }

        /// <summary>Ancre un élément sur un point de l'écran (anchor), avec une position et une taille.</summary>
        public static RectTransform Place(RectTransform rt, Vector2 anchor, Vector2 pivot, Vector2 position, Vector2 size)
        {
            rt.anchorMin = anchor;
            rt.anchorMax = anchor;
            rt.pivot = pivot;
            rt.anchoredPosition = position;
            rt.sizeDelta = size;
            return rt;
        }

        /// <summary>Étire un élément sur tout son parent (avec des marges).</summary>
        public static RectTransform Stretch(RectTransform rt, float left = 0f, float right = 0f, float top = 0f, float bottom = 0f)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.offsetMin = new Vector2(left, bottom);
            rt.offsetMax = new Vector2(-right, -top);
            return rt;
        }

        // ------------------------------------------------------------------ Éléments

        public static Image Panel(string name, Transform parent, Color color, bool rounded = true)
        {
            RectTransform rt = Node(name, parent);
            var image = rt.gameObject.AddComponent<Image>();
            image.color = color;
            if (rounded && Rounded != null)
            {
                image.sprite = Rounded;
                image.type = Image.Type.Sliced;
                image.pixelsPerUnitMultiplier = 1.6f;
            }
            return image;
        }

        public static TextMeshProUGUI MakeText(string name, Transform parent, string text, float size, Color color,
            TextAlignmentOptions alignment = TextAlignmentOptions.Center, FontStyles style = FontStyles.Normal)
        {
            RectTransform rt = Node(name, parent);
            var tmp = rt.gameObject.AddComponent<TextMeshProUGUI>();
            if (Font != null) tmp.font = Font;
            tmp.text = text;
            tmp.fontSize = size;
            tmp.color = color;
            tmp.alignment = alignment;
            tmp.fontStyle = style;
            tmp.raycastTarget = false;
            return tmp;
        }

        public static Button MakeButton(string name, Transform parent, string label, ButtonStyle style, out TextMeshProUGUI labelText, float height = 64f)
        {
            Color background, textColor;
            switch (style)
            {
                case ButtonStyle.Primary: background = Accent; textColor = AccentText; break;
                case ButtonStyle.Danger: background = Danger; textColor = TextMain; break;
                case ButtonStyle.Ghost: background = new Color(1f, 1f, 1f, 0.06f); textColor = TextMain; break;
                default: background = Secondary; textColor = TextMain; break;
            }

            Image image = Panel(name, parent, background);
            var button = image.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            ColorBlock colors = button.colors;
            colors.normalColor = new Color(0.86f, 0.86f, 0.86f, 1f);
            colors.highlightedColor = Color.white;
            colors.selectedColor = Color.white;
            colors.pressedColor = new Color(0.70f, 0.70f, 0.70f, 1f);
            colors.disabledColor = new Color(0.5f, 0.5f, 0.5f, 0.5f);
            colors.colorMultiplier = 1.15f;
            colors.fadeDuration = 0.08f;
            button.colors = colors;
            image.gameObject.AddComponent<ButtonFeedback>();
            var layout = image.gameObject.AddComponent<LayoutElement>();
            layout.minHeight = height;
            layout.preferredHeight = height;

            labelText = MakeText("Label", image.transform, label, 28f, textColor, TextAlignmentOptions.Center, FontStyles.Bold);
            Stretch(labelText.rectTransform, 16f, 16f, 0f, 0f);
            return button;
        }

        public static VerticalLayoutGroup VStack(GameObject go, float spacing, int padding, TextAnchor alignment = TextAnchor.UpperCenter)
        {
            var layout = go.AddComponent<VerticalLayoutGroup>();
            layout.spacing = spacing;
            layout.padding = new RectOffset(padding, padding, padding, padding);
            layout.childAlignment = alignment;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
            return layout;
        }

        public static HorizontalLayoutGroup HStack(GameObject go, float spacing, int padding, TextAnchor alignment = TextAnchor.MiddleCenter)
        {
            var layout = go.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = spacing;
            layout.padding = new RectOffset(padding, padding, padding, padding);
            layout.childAlignment = alignment;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = true;
            return layout;
        }

        public static LayoutElement Size(Component c, float preferredWidth = -1f, float preferredHeight = -1f, float flexibleWidth = -1f)
        {
            LayoutElement layout = c.GetComponent<LayoutElement>();
            if (layout == null) layout = c.gameObject.AddComponent<LayoutElement>();
            if (preferredWidth >= 0f) { layout.preferredWidth = preferredWidth; layout.minWidth = preferredWidth; }
            if (preferredHeight >= 0f) { layout.preferredHeight = preferredHeight; layout.minHeight = preferredHeight; }
            if (flexibleWidth >= 0f) layout.flexibleWidth = flexibleWidth;
            return layout;
        }

        /// <summary>Panneau plein écran assombri + carte centrale, géré par un UIPanel (fondu + zoom).</summary>
        public static UIPanel Modal(string name, Transform parent, Vector2 cardSize, out RectTransform card)
        {
            RectTransform root = Node(name, parent);
            Stretch(root);
            root.gameObject.AddComponent<CanvasGroup>();
            Image dim = Panel("Dim", root, Dim, false);
            Stretch(dim.rectTransform);
            dim.raycastTarget = true;

            Image cardImage = Panel("Card", root, Card);
            card = Place(cardImage.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, cardSize);

            var panel = root.gameObject.AddComponent<UIPanel>();
            Inspect.Ref(panel, "content", card);
            Inspect.Bool(panel, "startVisible", false);
            return panel;
        }

        /// <summary>Petite ligne « libellé ……… valeur ».</summary>
        public static TextMeshProUGUI StatRow(Transform parent, string label, string value, Color valueColor, float height = 52f)
        {
            Image row = Panel($"Row_{label}", parent, new Color(1f, 1f, 1f, 0.05f));
            Size(row, -1f, height);
            TextMeshProUGUI l = MakeText("Label", row.transform, label, 26f, TextMuted, TextAlignmentOptions.Left);
            Stretch(l.rectTransform, 22f, 22f, 0f, 0f);
            TextMeshProUGUI v = MakeText("Value", row.transform, value, 30f, valueColor, TextAlignmentOptions.Right, FontStyles.Bold);
            Stretch(v.rectTransform, 22f, 22f, 0f, 0f);
            return v;
        }
    }
}
