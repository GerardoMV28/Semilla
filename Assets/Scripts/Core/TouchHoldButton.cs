using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace MisionBotanica.Core
{
    /// <summary>
    /// Multi-touch friendly on-screen button for mobile & WebGL touchscreens.
    /// Supports both continuous hold (IsPressed) and instant tap callback (OnPressedDown).
    /// </summary>
    public class TouchHoldButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        public bool IsPressed { get; private set; }
        public Action OnPressedDown;

        private Image bgImage;
        private Color normalColor;
        private Color pressedColor;

        public static TouchHoldButton Create(Transform parent, string name, string label, Vector2 size, Vector2 anchor, Vector2 anchoredPos, Color color, int fontSize = 26, Action onDown = null)
        {
            var rt = UIFactory.CreatePanel(parent, name, color, anchor, anchor, Vector2.zero, Vector2.zero, true);
            rt.sizeDelta = size;
            rt.anchoredPosition = anchoredPos;

            var txt = UIFactory.CreateText(rt, "Label", label, fontSize, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold);
            txt.raycastTarget = false;

            var btn = rt.gameObject.AddComponent<TouchHoldButton>();
            btn.bgImage = rt.GetComponent<Image>();
            btn.normalColor = color;
            btn.pressedColor = new Color(
                Mathf.Min(1f, color.r + 0.22f),
                Mathf.Min(1f, color.g + 0.22f),
                Mathf.Min(1f, color.b + 0.22f),
                Mathf.Min(1f, color.a + 0.18f)
            );
            btn.OnPressedDown = onDown;
            return btn;
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            IsPressed = true;
            if (bgImage != null) bgImage.color = pressedColor;
            transform.localScale = Vector3.one * 0.93f;
            OnPressedDown?.Invoke();
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            Release();
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            Release();
        }

        private void OnDisable()
        {
            Release();
        }

        private void Release()
        {
            IsPressed = false;
            if (bgImage != null) bgImage.color = normalColor;
            transform.localScale = Vector3.one;
        }
    }
}
