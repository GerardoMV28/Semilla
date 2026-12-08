using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace MisionBotanica.Core
{
    public static class UIFactory
    {
        public static readonly Color PanelDark = new Color(0.14f, 0.18f, 0.21f, 0.94f);
        public static readonly Color PanelCard = new Color(0.20f, 0.25f, 0.29f, 0.95f);
        public static readonly Color GreenPrimary = new Color(0.35f, 0.72f, 0.34f, 1f);
        public static readonly Color GreenBright = new Color(0.55f, 0.85f, 0.34f, 1f);
        public static readonly Color YellowAccent = new Color(0.98f, 0.82f, 0.26f, 1f);
        public static readonly Color BlueAccent = new Color(0.20f, 0.65f, 0.92f, 1f);
        public static readonly Color RedDanger = new Color(0.84f, 0.29f, 0.29f, 1f);
        public static readonly Color GreyMuted = new Color(0.34f, 0.39f, 0.44f, 1f);

        public static void EnsureEventSystem()
        {
            if (UnityEngine.Object.FindObjectOfType<EventSystem>() != null) return;
            var es = new GameObject("EventSystem");
            es.AddComponent<EventSystem>();
            es.AddComponent<StandaloneInputModule>();
        }

        public static Canvas CreateCanvas(string name = "GameCanvas", int sortOrder = 10)
        {
            EnsureEventSystem();

            var go = new GameObject(name);
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = sortOrder;

            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280f, 720f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            go.AddComponent<GraphicRaycaster>();
            return canvas;
        }

        public static RectTransform CreatePanel(Transform parent, string name, Color color, Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax, bool rounded = true)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.offsetMin = offsetMin;
            rt.offsetMax = offsetMax;

            var img = go.AddComponent<Image>();
            img.color = color;
            if (rounded)
            {
                Sprite sp = GameAssets.GetSprite("ui_rounded");
                if (sp != null) img.sprite = sp;
            }
            return rt;
        }

        public static RectTransform CreateCenteredPanel(Transform parent, string name, Color color, Vector2 size, Vector2 anchoredPos = default)
        {
            var rt = CreatePanel(parent, name, color, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero, true);
            rt.sizeDelta = size;
            rt.anchoredPosition = anchoredPos;
            return rt;
        }

        public static Text CreateText(Transform parent, string name, string content, int fontSize, Color color, TextAnchor alignment = TextAnchor.MiddleCenter, FontStyle style = FontStyle.Normal)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            var txt = go.AddComponent<Text>();
            txt.font = GameAssets.DefaultFont;
            txt.text = content;
            txt.fontSize = fontSize;
            txt.color = color;
            txt.alignment = alignment;
            txt.fontStyle = style;
            txt.horizontalOverflow = HorizontalWrapMode.Wrap;
            txt.verticalOverflow = VerticalWrapMode.Overflow;
            return txt;
        }

        public static Text CreateFixedText(Transform parent, string name, string content, int fontSize, Color color, Vector2 size, Vector2 anchoredPos, TextAnchor alignment = TextAnchor.MiddleCenter, FontStyle style = FontStyle.Normal)
        {
            var txt = CreateText(parent, name, content, fontSize, color, alignment, style);
            var rt = txt.rectTransform;
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = size;
            rt.anchoredPosition = anchoredPos;
            return txt;
        }

        public static Image CreateImage(Transform parent, string name, string spriteName, Vector2 size, Vector2 anchoredPos, Color? tint = null)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = size;
            rt.anchoredPosition = anchoredPos;

            var img = go.AddComponent<Image>();
            img.sprite = GameAssets.GetSprite(spriteName);
            img.preserveAspect = true;
            img.color = tint ?? Color.white;
            return img;
        }

        public static Button CreateButton(Transform parent, string name, string label, Vector2 size, Vector2 anchoredPos, Color bgColor, Action onClick, int fontSize = 22)
        {
            var rt = CreateCenteredPanel(parent, name, bgColor, size, anchoredPos);
            var img = rt.GetComponent<Image>();
            var btn = rt.gameObject.AddComponent<Button>();
            btn.targetGraphic = img;

            var colors = btn.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1.08f, 1.08f, 1.08f, 1f);
            colors.pressedColor = new Color(0.82f, 0.82f, 0.82f, 1f);
            colors.disabledColor = new Color(0.45f, 0.45f, 0.45f, 0.6f);
            btn.colors = colors;

            var txt = CreateText(rt, "Label", label, fontSize, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold);
            txt.rectTransform.offsetMin = new Vector2(8, 4);
            txt.rectTransform.offsetMax = new Vector2(-8, -4);

            btn.onClick.AddListener(() =>
            {
                AudioManager.EnsureInstance().PlaySfx("sfx_ui_click");
                onClick?.Invoke();
            });

            return btn;
        }

        public static Slider CreateLabeledSlider(Transform parent, string labelText, Vector2 anchoredPos, float initialValue, Action<float> onValueChanged)
        {
            var container = CreateCenteredPanel(parent, "Slider_" + labelText, new Color(1, 1, 1, 0.05f), new Vector2(440, 74), anchoredPos);

            var lbl = CreateFixedText(container, "Label", labelText, 20, Color.white, new Vector2(280, 30), new Vector2(-70, 18), TextAnchor.MiddleLeft, FontStyle.Bold);
            var valTxt = CreateFixedText(container, "Value", Mathf.RoundToInt(initialValue * 100f) + "%", 20, YellowAccent, new Vector2(90, 30), new Vector2(165, 18), TextAnchor.MiddleRight, FontStyle.Bold);

            var sliderGo = new GameObject("Slider");
            sliderGo.transform.SetParent(container, false);
            var sRt = sliderGo.AddComponent<RectTransform>();
            sRt.anchorMin = new Vector2(0.5f, 0.5f);
            sRt.anchorMax = new Vector2(0.5f, 0.5f);
            sRt.sizeDelta = new Vector2(400, 24);
            sRt.anchoredPosition = new Vector2(0, -14);

            var bg = CreatePanel(sRt, "Background", new Color(0.10f, 0.13f, 0.15f, 1f), new Vector2(0, 0.25f), new Vector2(1, 0.75f), Vector2.zero, Vector2.zero, true);

            var fillArea = new GameObject("Fill Area");
            fillArea.transform.SetParent(sRt, false);
            var faRt = fillArea.AddComponent<RectTransform>();
            faRt.anchorMin = new Vector2(0, 0.25f);
            faRt.anchorMax = new Vector2(1, 0.75f);
            faRt.offsetMin = new Vector2(4, 0);
            faRt.offsetMax = new Vector2(-4, 0);

            var fill = CreatePanel(faRt, "Fill", GreenBright, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, true);

            var handleArea = new GameObject("Handle Slide Area");
            handleArea.transform.SetParent(sRt, false);
            var haRt = handleArea.AddComponent<RectTransform>();
            haRt.anchorMin = Vector2.zero;
            haRt.anchorMax = Vector2.one;
            haRt.offsetMin = new Vector2(10, 0);
            haRt.offsetMax = new Vector2(-10, 0);

            var handle = CreateCenteredPanel(haRt, "Handle", YellowAccent, new Vector2(24, 24), Vector2.zero);

            var slider = sliderGo.AddComponent<Slider>();
            slider.minValue = 0f;
            slider.maxValue = 1f;
            slider.value = initialValue;
            slider.fillRect = fill;
            slider.handleRect = handle;
            slider.targetGraphic = handle.GetComponent<Image>();

            slider.onValueChanged.AddListener(v =>
            {
                valTxt.text = Mathf.RoundToInt(v * 100f) + "%";
                onValueChanged?.Invoke(v);
            });

            return slider;
        }

        public static string FormatTime(float seconds)
        {
            int total = Mathf.Max(0, Mathf.FloorToInt(seconds));
            int mins = total / 60;
            int secs = total % 60;
            return string.Format("{0:00}:{1:00}", mins, secs);
        }
    }
}
