using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using MisionBotanica.Core;

namespace MisionBotanica.Level3
{
    /// <summary>
    /// Interactive tile for the 30-piece (6x5) Level 3 jigsaw puzzle.
    /// Supports both Click-to-Swap and Drag-and-Drop, with locked state,
    /// sap-flow wave glow, and educational hint highlights.
    /// </summary>
    public class JigsawTileUI : MonoBehaviour, IPointerClickHandler, IBeginDragHandler, IDragHandler, IEndDragHandler, IDropHandler
    {
        public int slotIndex;
        public int pieceId;
        public bool isLocked;

        public Action<JigsawTileUI> OnTileClicked;
        public Action<JigsawTileUI, JigsawTileUI> OnTileDraggedOnto;

        private Image borderImage;
        private Image pieceImage;
        private Image glowOverlay;
        private Text numberHintText;

        private bool isSelected;
        private bool isHintSource;
        private bool isHintTarget;
        private float flashTimer;
        private Color flashColor;

        private static JigsawTileUI activeDragTile;
        private GameObject dragGhost;

        public void Initialize(int index, RectTransform root)
        {
            slotIndex = index;
            borderImage = root.GetComponent<Image>();
            borderImage.color = new Color(0.24f, 0.29f, 0.34f, 1f);

            // Inner artwork image
            var artGo = new GameObject("PieceArt");
            artGo.transform.SetParent(root, false);
            var artRt = artGo.AddComponent<RectTransform>();
            artRt.anchorMin = Vector2.zero;
            artRt.anchorMax = Vector2.one;
            artRt.offsetMin = new Vector2(2f, 2f);
            artRt.offsetMax = new Vector2(-2f, -2f);
            pieceImage = artGo.AddComponent<Image>();
            pieceImage.raycastTarget = false;

            // Translucent glow overlay for sap wave / hint flash
            var glowGo = new GameObject("GlowOverlay");
            glowGo.transform.SetParent(root, false);
            var glowRt = glowGo.AddComponent<RectTransform>();
            glowRt.anchorMin = Vector2.zero;
            glowRt.anchorMax = Vector2.one;
            glowRt.offsetMin = new Vector2(2f, 2f);
            glowRt.offsetMax = new Vector2(-2f, -2f);
            glowOverlay = glowGo.AddComponent<Image>();
            glowOverlay.color = new Color(1f, 1f, 1f, 0f);
            glowOverlay.raycastTarget = false;

            // Subtle corner badge (only shown when piece is unlocked to help orientation if desired)
            numberHintText = UIFactory.CreateText(root, "CornerMark", "", 11, new Color(1f, 1f, 1f, 0.85f), TextAnchor.UpperLeft, FontStyle.Bold);
            numberHintText.rectTransform.offsetMin = new Vector2(5f, 3f);
            numberHintText.rectTransform.offsetMax = new Vector2(-4f, -3f);
            numberHintText.raycastTarget = false;
        }

        public void SetPiece(int newPieceId, Sprite sprite, bool lockIfCorrect)
        {
            pieceId = newPieceId;
            pieceImage.sprite = sprite;
            isLocked = lockIfCorrect && (pieceId == slotIndex);
            isSelected = false;
            ClearHints();
            RefreshVisual();
        }

        public void SetSelected(bool selected)
        {
            isSelected = selected;
            RefreshVisual();
        }

        public void SetHint(bool asSource, bool asTarget)
        {
            isHintSource = asSource;
            isHintTarget = asTarget;
            RefreshVisual();
        }

        public void ClearHints()
        {
            isHintSource = false;
            isHintTarget = false;
            RefreshVisual();
        }

        public void TriggerFlash(Color color, float duration = 0.45f)
        {
            flashColor = color;
            flashTimer = duration;
            if (glowOverlay != null)
            {
                glowOverlay.color = new Color(color.r, color.g, color.b, 0.55f);
            }
        }

        public void SetSapWaveLit(bool lit)
        {
            if (glowOverlay == null) return;
            glowOverlay.color = lit
                ? new Color(0.58f, 0.98f, 0.42f, 0.42f)
                : new Color(1f, 1f, 1f, 0f);
            if (lit && borderImage != null)
                borderImage.color = UIFactory.GreenBright;
        }

        private void Update()
        {
            if (flashTimer > 0f)
            {
                flashTimer = Mathf.Max(0f, flashTimer - Time.deltaTime);
                if (glowOverlay != null)
                {
                    float a = (flashTimer / 0.45f) * 0.50f;
                    glowOverlay.color = new Color(flashColor.r, flashColor.g, flashColor.b, a);
                }
            }

            if (isHintSource || isHintTarget)
            {
                float pulse = 0.55f + 0.45f * Mathf.Sin(Time.time * 7f);
                Color baseCol = isHintSource ? UIFactory.BlueAccent : UIFactory.YellowAccent;
                borderImage.color = Color.Lerp(Color.white, baseCol, pulse);
                if (glowOverlay != null && flashTimer <= 0f)
                {
                    glowOverlay.color = new Color(baseCol.r, baseCol.g, baseCol.b, 0.28f * pulse);
                }
            }
        }

        public void RefreshVisual()
        {
            if (borderImage == null) return;

            if (isHintSource)
            {
                borderImage.color = UIFactory.BlueAccent;
                transform.localScale = Vector3.one * 1.03f;
            }
            else if (isHintTarget)
            {
                borderImage.color = UIFactory.YellowAccent;
                transform.localScale = Vector3.one * 1.03f;
            }
            else if (isSelected)
            {
                borderImage.color = UIFactory.YellowAccent;
                transform.localScale = Vector3.one * 1.05f;
            }
            else if (isLocked)
            {
                borderImage.color = new Color(0.36f, 0.78f, 0.36f, 0.9f);
                transform.localScale = Vector3.one;
            }
            else
            {
                borderImage.color = new Color(0.24f, 0.29f, 0.34f, 1f);
                transform.localScale = Vector3.one;
            }

            if (glowOverlay != null && !isHintSource && !isHintTarget && flashTimer <= 0f)
            {
                glowOverlay.color = new Color(1f, 1f, 1f, 0f);
            }

            if (numberHintText != null)
            {
                numberHintText.text = isLocked ? "✓" : "";
                numberHintText.color = UIFactory.GreenBright;
            }
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            if (eventData.button != PointerEventData.InputButton.Left) return;
            OnTileClicked?.Invoke(this);
        }

        public void OnBeginDrag(PointerEventData eventData)
        {
            if (eventData.button != PointerEventData.InputButton.Left || isLocked) return;
            activeDragTile = this;

            var canvas = GetComponentInParent<Canvas>();
            if (canvas != null)
            {
                dragGhost = new GameObject("DragGhost");
                dragGhost.transform.SetParent(canvas.transform, false);
                var rt = dragGhost.AddComponent<RectTransform>();
                rt.sizeDelta = new Vector2(96f, 96f);
                var img = dragGhost.AddComponent<Image>();
                img.sprite = pieceImage.sprite;
                img.raycastTarget = false;
                img.color = new Color(1f, 1f, 1f, 0.88f);
                rt.position = eventData.position;
            }
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (dragGhost != null)
                dragGhost.transform.position = eventData.position;
        }

        public void OnEndDrag(PointerEventData eventData)
        {
            if (dragGhost != null)
            {
                Destroy(dragGhost);
                dragGhost = null;
            }
            activeDragTile = null;
        }

        public void OnDrop(PointerEventData eventData)
        {
            if (activeDragTile != null && activeDragTile != this && !isLocked)
            {
                OnTileDraggedOnto?.Invoke(activeDragTile, this);
            }
        }
    }
}
