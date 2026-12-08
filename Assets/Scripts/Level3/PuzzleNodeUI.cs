using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using MisionBotanica.Core;

namespace MisionBotanica.Level3
{
    public struct GrowthPhaseData
    {
        public int orderIndex;
        public string title;
        public string roleDesc;
        public string spriteName;
        public string causeEffectHint;
    }

    public class PuzzleSlotView : MonoBehaviour, IPointerClickHandler, IBeginDragHandler, IDragHandler, IEndDragHandler, IDropHandler
    {
        public int slotIndex;
        public GrowthPhaseData phaseData;
        public int rotationSteps; // 0 or 2 => horizontal (aligned); 1 or 3 => vertical (blocked)

        public Action<PuzzleSlotView> OnLeftClicked;
        public Action<PuzzleSlotView> OnRightClicked;
        public Action<PuzzleSlotView, PuzzleSlotView> OnDraggedOnto;

        private Image borderImage;
        private Image cardBgImage;
        private Image iconImage;
        private Image pipeBarImage;
        private Text titleText;
        private Text descText;
        private Text rotText;

        private bool isSelected;
        private static PuzzleSlotView draggingSlot;
        private GameObject dragGhost;

        public bool IsAligned => (rotationSteps % 2) == 0;

        public void BuildVisuals(int index, RectTransform root)
        {
            slotIndex = index;

            borderImage = root.GetComponent<Image>();
            borderImage.color = new Color(0.32f, 0.38f, 0.43f, 1f);

            var inner = UIFactory.CreatePanel(root, "Inner", UIFactory.PanelCard, Vector2.zero, Vector2.one, new Vector2(5, 5), new Vector2(-5, -5), true);
            cardBgImage = inner.GetComponent<Image>();

            // Conductive sap pipe bar running across middle behind icon
            var pipeRt = UIFactory.CreateCenteredPanel(inner, "SapPipe", new Color(0.30f, 0.36f, 0.40f, 1f), new Vector2(146, 20), new Vector2(0, 14));
            pipeBarImage = pipeRt.GetComponent<Image>();

            iconImage = UIFactory.CreateImage(inner, "Icon", "puzzle_semilla", new Vector2(88, 88), new Vector2(0, 18));
            titleText = UIFactory.CreateFixedText(inner, "Title", "FASE", 18, Color.white, new Vector2(150, 28), new Vector2(0, -48), TextAnchor.MiddleCenter, FontStyle.Bold);
            descText = UIFactory.CreateFixedText(inner, "Desc", "", 13, new Color(0.80f, 0.87f, 0.83f), new Vector2(150, 42), new Vector2(0, -78), TextAnchor.MiddleCenter);
            rotText = UIFactory.CreateFixedText(inner, "Rot", "Conducto: ↔", 12, UIFactory.YellowAccent, new Vector2(146, 22), new Vector2(0, -106), TextAnchor.MiddleCenter, FontStyle.Bold);

            // Step number pill at top
            UIFactory.CreateFixedText(inner, "SlotNum", "PASO " + (index + 1), 13, new Color(0.75f, 0.82f, 0.78f), new Vector2(120, 22), new Vector2(0, 96), TextAnchor.MiddleCenter, FontStyle.Bold);
        }

        public void SetContent(GrowthPhaseData data, int rotSteps)
        {
            phaseData = data;
            rotationSteps = ((rotSteps % 4) + 4) % 4;
            RefreshVisual();
        }

        public void RotatePipe()
        {
            rotationSteps = (rotationSteps + 1) % 4;
            RefreshVisual();
        }

        public void SetSelected(bool selected)
        {
            isSelected = selected;
            borderImage.color = selected ? UIFactory.YellowAccent : new Color(0.32f, 0.38f, 0.43f, 1f);
            transform.localScale = selected ? Vector3.one * 1.05f : Vector3.one;
        }

        public void SetFlowState(int state) // 0 = neutral, 1 = glowing valid, 2 = error highlight
        {
            if (state == 0)
            {
                borderImage.color = isSelected ? UIFactory.YellowAccent : new Color(0.32f, 0.38f, 0.43f, 1f);
                pipeBarImage.color = IsAligned ? new Color(0.34f, 0.46f, 0.38f, 1f) : new Color(0.32f, 0.34f, 0.38f, 1f);
                cardBgImage.color = UIFactory.PanelCard;
            }
            else if (state == 1)
            {
                borderImage.color = UIFactory.GreenBright;
                pipeBarImage.color = new Color(0.55f, 0.96f, 0.40f, 1f);
                cardBgImage.color = new Color(0.18f, 0.34f, 0.23f, 0.96f);
            }
            else
            {
                borderImage.color = UIFactory.RedDanger;
                pipeBarImage.color = UIFactory.RedDanger;
                cardBgImage.color = new Color(0.34f, 0.18f, 0.18f, 0.96f);
            }
        }

        public void RefreshVisual()
        {
            if (iconImage != null) iconImage.sprite = GameAssets.GetSprite(phaseData.spriteName);
            if (titleText != null) titleText.text = phaseData.title;
            if (descText != null) descText.text = phaseData.roleDesc;
            if (pipeBarImage != null)
            {
                pipeBarImage.rectTransform.localRotation = Quaternion.Euler(0f, 0f, rotationSteps * 90f);
                pipeBarImage.color = IsAligned ? new Color(0.34f, 0.46f, 0.38f, 1f) : new Color(0.32f, 0.34f, 0.38f, 1f);
            }
            if (rotText != null)
            {
                rotText.text = IsAligned ? "Conducto: ↔ Alineado" : "Conducto: ↕ Girado [R]";
                rotText.color = IsAligned ? UIFactory.GreenBright : UIFactory.YellowAccent;
            }
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            if (eventData.button == PointerEventData.InputButton.Right)
            {
                OnRightClicked?.Invoke(this);
            }
            else if (eventData.button == PointerEventData.InputButton.Left)
            {
                OnLeftClicked?.Invoke(this);
            }
        }

        public void OnBeginDrag(PointerEventData eventData)
        {
            if (eventData.button != PointerEventData.InputButton.Left) return;
            draggingSlot = this;

            var canvas = GetComponentInParent<Canvas>();
            if (canvas != null)
            {
                dragGhost = new GameObject("DragGhost");
                dragGhost.transform.SetParent(canvas.transform, false);
                var rt = dragGhost.AddComponent<RectTransform>();
                rt.sizeDelta = new Vector2(110, 110);
                var img = dragGhost.AddComponent<Image>();
                img.sprite = GameAssets.GetSprite(phaseData.spriteName);
                img.preserveAspect = true;
                img.raycastTarget = false;
                img.color = new Color(1f, 1f, 1f, 0.85f);
                rt.position = eventData.position;
            }
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (dragGhost != null)
            {
                dragGhost.transform.position = eventData.position;
            }
        }

        public void OnEndDrag(PointerEventData eventData)
        {
            if (dragGhost != null)
            {
                Destroy(dragGhost);
                dragGhost = null;
            }
            draggingSlot = null;
        }

        public void OnDrop(PointerEventData eventData)
        {
            if (draggingSlot != null && draggingSlot != this)
            {
                OnDraggedOnto?.Invoke(draggingSlot, this);
            }
        }
    }
}
