using System;
using ArcaneTowers.Data;
using UnityEngine;
using UnityEngine.UI;

namespace ArcaneTowers.UI
{
    public class CardView : MonoBehaviour
    {
        [SerializeField] private int slotIndex;
        [SerializeField] private Button button;
        [SerializeField] private Image iconImage;
        [SerializeField] private Text nameText;
        [SerializeField] private Text costText;
        [SerializeField] private Text hotkeyText;
        [SerializeField] private GameObject selectionHighlight;
        [SerializeField] private Image disabledOverlay;

        private CardData currentCard;
        private bool isAffordable;
        private bool isSelected;

        public int SlotIndex => slotIndex;
        public CardData CurrentCard => currentCard;

        public event Action<int> OnClicked;

        private void Awake()
        {
            if (button == null)
            {
                button = GetComponent<Button>();
            }

            if (button != null)
            {
                button.onClick.AddListener(HandleClick);
            }
        }

        private void OnDestroy()
        {
            if (button != null)
            {
                button.onClick.RemoveListener(HandleClick);
            }
        }

        public void SetCard(CardData card)
        {
            currentCard = card;
            if (card == null)
            {
                if (nameText != null) nameText.text = "-";
                if (costText != null) costText.text = "";
                if (iconImage != null) iconImage.enabled = false;
                return;
            }

            if (nameText != null) nameText.text = card.displayName;
            if (costText != null) costText.text = card.energyCost.ToString();
            if (hotkeyText != null) hotkeyText.text = (slotIndex + 1).ToString();
            if (iconImage != null)
            {
                iconImage.sprite = card.icon;
                iconImage.enabled = card.icon != null;
            }

            RefreshVisualState();
        }

        public void SetState(bool affordable, bool selected)
        {
            isAffordable = affordable;
            isSelected = selected && affordable;
            RefreshVisualState();
        }

        private void RefreshVisualState()
        {
            if (button != null)
            {
                button.interactable = currentCard != null && isAffordable;
            }

            if (selectionHighlight != null)
            {
                selectionHighlight.SetActive(isSelected);
            }

            if (disabledOverlay != null)
            {
                disabledOverlay.enabled = currentCard == null || !isAffordable;
            }
        }

        private void HandleClick()
        {
            if (currentCard != null && isAffordable)
            {
                OnClicked?.Invoke(slotIndex);
            }
        }
    }
}
