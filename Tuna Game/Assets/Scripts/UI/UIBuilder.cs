using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using TunaGame.Core;
using TunaGame.Audio;

namespace TunaGame.UI
{
    /// <summary>
    /// Adds tactile hover/press scale animation and UI SFX to any uGUI Button.
    /// </summary>
    public class UIButtonPolish : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler, ISelectHandler
    {
        private Vector3 baseScale = Vector3.one;
        private Vector3 targetScale = Vector3.one;
        private bool initialized = false;

        private void Awake()
        {
            baseScale = transform.localScale;
            targetScale = baseScale;
            initialized = true;
        }

        private void Update()
        {
            if (!initialized) return;
            transform.localScale = Vector3.Lerp(transform.localScale, targetScale, Time.unscaledDeltaTime * 18f);
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            targetScale = baseScale * 1.025f;
            ProceduralAudio.Instance?.PlayUIHover();
        }

        public void OnPointerExit(PointerEventData eventData) => targetScale = baseScale;

        public void OnPointerDown(PointerEventData eventData)
        {
            targetScale = baseScale * 0.97f;
            ProceduralAudio.Instance?.PlayUIClick();
        }

        public void OnPointerUp(PointerEventData eventData) => targetScale = baseScale * 1.015f;
        public void OnSelect(BaseEventData eventData) => ProceduralAudio.Instance?.PlayUIHover();
    }

    /// <summary>
    /// Shared Elven Forest uGUI theme palette and crisp, pixel-aligned component builders.
    /// Uses native OS ClearType TrueType fonts + hollow 9-slice borders for zero blur and zero color bleed.
    /// </summary>
    public static class UIBuilder
    {
        public static readonly Color BgOverlay = new Color(0.015f, 0.045f, 0.065f, 0.80f);
        public static readonly Color PanelDark = new Color(0.04f, 0.095f, 0.13f, 0.96f);
        public static readonly Color CardBg = new Color(0.065f, 0.145f, 0.19f, 0.97f);
        public static readonly Color BorderTeal = new Color(0.20f, 0.88f, 0.76f, 0.85f);
        public static readonly Color Gold = new Color(1f, 0.88f, 0.42f, 1f);
        public static readonly Color Emerald = new Color(0.22f, 0.96f, 0.68f, 1f);
        public static readonly Color Cyan = new Color(0.32f, 0.88f, 1f, 1f);
        public static readonly Color Purple = new Color(0.76f, 0.50f, 1f, 1f);
        public static readonly Color Blue = new Color(0.38f, 0.72f, 1f, 1f);
        public static readonly Color Warning = new Color(1f, 0.82f, 0.28f, 1f);
        public static readonly Color Danger = new Color(1f, 0.34f, 0.34f, 1f);
        public static readonly Color TextLight = new Color(0.96f, 0.99f, 1f, 1f);
        public static readonly Color TextMuted = new Color(0.76f, 0.87f, 0.90f, 1f);

        public static readonly Color BtnNormal = new Color(0.085f, 0.21f, 0.27f, 0.98f);
        public static readonly Color BtnHover = new Color(0.14f, 0.34f, 0.42f, 1f);
        public static readonly Color BtnPrimary = new Color(0.09f, 0.46f, 0.36f, 0.99f);
        public static readonly Color BtnPrimaryHover = new Color(0.14f, 0.58f, 0.45f, 1f);

        private static Font cachedFont;

        public static Font DefaultFont
        {
            get
            {
                if (cachedFont == null)
                {
#if !UNITY_WEBGL || UNITY_EDITOR
                    // Prefer crisp OS TrueType font (ClearType-hinted) on desktop platforms.
                    // WebGL does not support OS dynamic fonts and may return an empty font object.
                    try
                    {
                        cachedFont = Font.CreateDynamicFontFromOSFont(
                            new[] { "Segoe UI Semibold", "Segoe UI", "Trebuchet MS", "Verdana", "Arial" },
                            28
                        );
                    }
                    catch
                    {
                        cachedFont = null;
                    }
#endif

                    if (cachedFont == null)
                    {
                        cachedFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                    }
                }
                return cachedFont;
            }
        }

        public static GameObject CreateUIObject(string name, Transform parent)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return go;
        }

        public static RectTransform StretchFull(GameObject go, float padLeft = 0f, float padBottom = 0f, float padRight = 0f, float padTop = 0f)
        {
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(padLeft, padBottom);
            rt.offsetMax = new Vector2(-padRight, -padTop);
            return rt;
        }

        public static Image CreatePanel(string name, Transform parent, Color bgColor, Color? borderColor = null)
        {
            GameObject go = CreateUIObject(name, parent);
            Image img = go.AddComponent<Image>();
            img.sprite = SpriteLibrary.Instance.GetRoundedPanelSprite();
            img.type = Image.Type.Sliced;
            img.color = bgColor;

            if (borderColor.HasValue)
            {
                AddHollowBorder(go.transform, borderColor.Value);
            }
            return img;
        }

        public static Image AddHollowBorder(Transform parent, Color borderColor)
        {
            GameObject borderGo = CreateUIObject("CrispBorder", parent);
            StretchFull(borderGo);
            Image borderImg = borderGo.AddComponent<Image>();
            borderImg.sprite = SpriteLibrary.Instance.GetRoundedBorderSprite();
            borderImg.type = Image.Type.Sliced;
            borderImg.color = borderColor;
            borderImg.raycastTarget = false;
            return borderImg;
        }

        public static void SetPanelBorderColor(Transform panelTransform, Color newColor)
        {
            Transform border = panelTransform.Find("CrispBorder");
            if (border != null)
            {
                Image img = border.GetComponent<Image>();
                if (img != null) img.color = newColor;
            }
        }

        public static Text CreateText(string name, Transform parent, string content, int fontSize, Color color,
            TextAnchor alignment = TextAnchor.MiddleLeft, FontStyle style = FontStyle.Normal)
        {
            GameObject go = CreateUIObject(name, parent);
            Text t = go.AddComponent<Text>();
            t.font = DefaultFont;
            t.text = content;
            t.fontSize = fontSize;
            t.fontStyle = style;
            t.color = color;
            t.alignment = alignment;
            t.lineSpacing = 1.12f;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.raycastTarget = false;

            // Only apply subtle drop shadow to large headings so small body text stays razor-sharp
            if (fontSize >= 22)
            {
                Shadow sh = go.AddComponent<Shadow>();
                sh.effectColor = new Color(0f, 0f, 0f, 0.55f);
                sh.effectDistance = new Vector2(1f, -1f);
            }
            return t;
        }

        public static Button CreateButton(string name, Transform parent, string label, int fontSize, bool primary,
            UnityEngine.Events.UnityAction onClick, out Text labelText)
        {
            GameObject go = CreateUIObject(name, parent);
            Image img = go.AddComponent<Image>();
            img.sprite = SpriteLibrary.Instance.GetRoundedPanelSprite();
            img.type = Image.Type.Sliced;
            img.color = Color.white;

            AddHollowBorder(go.transform, primary ? Gold : BorderTeal);

            Button btn = go.AddComponent<Button>();
            ColorBlock cb = btn.colors;
            cb.normalColor = primary ? BtnPrimary : BtnNormal;
            cb.highlightedColor = primary ? BtnPrimaryHover : BtnHover;
            cb.selectedColor = primary ? BtnPrimaryHover : BtnHover;
            cb.pressedColor = Emerald;
            cb.disabledColor = new Color(0.08f, 0.12f, 0.15f, 0.65f);
            cb.fadeDuration = 0.08f;
            btn.colors = cb;
            btn.targetGraphic = img;

            if (onClick != null) btn.onClick.AddListener(onClick);
            go.AddComponent<UIButtonPolish>();

            labelText = CreateText("Label", go.transform, label, fontSize, primary ? Gold : TextLight, TextAnchor.MiddleCenter, FontStyle.Bold);
            StretchFull(labelText.gameObject, 8f, 3f, 8f, 3f);

            return btn;
        }

        public static Slider CreateSliderRow(string name, Transform parent, string label, float min, float max, float initial,
            UnityEngine.Events.UnityAction<float> onValueChanged, out Text titleLabel, out Text valueLabel)
        {
            GameObject row = CreateUIObject(name, parent);
            LayoutElement le = row.AddComponent<LayoutElement>();
            le.preferredHeight = 36f;

            titleLabel = CreateText("Title", row.transform, label, 15, TextLight, TextAnchor.MiddleLeft, FontStyle.Bold);
            RectTransform trt = titleLabel.rectTransform;
            trt.anchorMin = new Vector2(0f, 0f);
            trt.anchorMax = new Vector2(0.42f, 1f);
            trt.offsetMin = Vector2.zero;
            trt.offsetMax = Vector2.zero;

            valueLabel = CreateText("Value", row.transform, "", 15, Gold, TextAnchor.MiddleRight, FontStyle.Bold);
            RectTransform vrt = valueLabel.rectTransform;
            vrt.anchorMin = new Vector2(0.86f, 0f);
            vrt.anchorMax = new Vector2(1f, 1f);
            vrt.offsetMin = Vector2.zero;
            vrt.offsetMax = Vector2.zero;

            GameObject sliderGo = CreateUIObject("Slider", row.transform);
            RectTransform srt = sliderGo.GetComponent<RectTransform>();
            srt.anchorMin = new Vector2(0.44f, 0.22f);
            srt.anchorMax = new Vector2(0.85f, 0.78f);
            srt.offsetMin = Vector2.zero;
            srt.offsetMax = Vector2.zero;

            Image bg = CreatePanel("Background", sliderGo.transform, new Color(0.025f, 0.06f, 0.085f, 1f));
            StretchFull(bg.gameObject, 0f, 5f, 0f, 5f);

            GameObject fillArea = CreateUIObject("Fill Area", sliderGo.transform);
            StretchFull(fillArea, 3f, 5f, 3f, 5f);
            Image fill = CreatePanel("Fill", fillArea.transform, Emerald);
            StretchFull(fill.gameObject);

            GameObject handleArea = CreateUIObject("Handle Slide Area", sliderGo.transform);
            StretchFull(handleArea, 6f, 0f, 6f, 0f);
            GameObject handleGo = CreateUIObject("Handle", handleArea.transform);
            RectTransform hrt = handleGo.GetComponent<RectTransform>();
            hrt.sizeDelta = new Vector2(18f, 18f);
            Image handleImg = handleGo.AddComponent<Image>();
            handleImg.sprite = SpriteLibrary.Instance.GetSoftCircleSprite();
            handleImg.color = Gold;

            Slider slider = sliderGo.AddComponent<Slider>();
            slider.fillRect = fill.rectTransform;
            slider.handleRect = hrt;
            slider.targetGraphic = handleImg;
            slider.minValue = min;
            slider.maxValue = max;
            slider.value = initial;
            if (onValueChanged != null) slider.onValueChanged.AddListener(onValueChanged);

            return slider;
        }
    }
}
