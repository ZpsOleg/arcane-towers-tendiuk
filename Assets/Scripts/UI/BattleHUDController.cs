using System;
using ArcaneTowers.Audio;
using ArcaneTowers.Data;
using ArcaneTowers.Gameplay;
using ArcaneTowers.Systems;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace ArcaneTowers.UI
{
    /// <summary>
    /// Full HD 1920x1080 Side-Panel HUD Controller:
    /// - Match timer, double-energy badge, Menu & Mute controls
    /// - 10-segment Energy gauge + numeric readout
    /// - 2x2 interactive illustrated CardView slots + keyboard hotkeys 1-4
    /// - "ДАЛІ" next-2 queued cards preview
    /// </summary>
    public class BattleHUDController : MonoBehaviour
    {
        [Header("Navigation")]
        [SerializeField] private string mainMenuSceneName = "MainMenu";
        [SerializeField] private Button menuButton;
        [SerializeField] private Button muteButton;
        [SerializeField] private Text muteButtonText;

        [Header("Gameplay References")]
        [SerializeField] private Building playerMainFortress;
        [SerializeField] private Building aiMainFortress;
        [SerializeField] private EnergySystem playerEnergy;
        [SerializeField] private CardDeck playerDeck;

        [Header("HUD Elements")]
        [SerializeField] private Text timerText;
        [SerializeField] private Text doubleEnergyBadge;
        [SerializeField] private Text playerFortressHpText;
        [SerializeField] private Text aiFortressHpText;
        [SerializeField] private Text energyText;
        [SerializeField] private RectTransform energyFillRect;
        [SerializeField] private Image[] energySegments = new Image[10];
        [SerializeField] private CardView[] cardSlots = new CardView[CardDeck.HandSize];

        [Header("Next Queue Preview (ДАЛІ)")]
        [SerializeField] private Image[] nextQueueIcons = new Image[2];
        [SerializeField] private Text[] nextQueueCosts = new Text[2];

        [Header("Energy Segment Colors")]
        [SerializeField] private Color segmentFilledColor = new Color(0.08f, 0.78f, 0.94f, 1f);
        [SerializeField] private Color segmentChargingColor = new Color(0.08f, 0.78f, 0.94f, 0.35f);
        [SerializeField] private Color segmentEmptyColor = new Color(0.10f, 0.12f, 0.19f, 0.85f);
        [SerializeField] private Color doubleEnergySegmentColor = new Color(0.95f, 0.74f, 0.28f, 1f);

        private int selectedSlotIndex = -1;

        public int SelectedSlotIndex => selectedSlotIndex;
        public CardData SelectedCard => selectedSlotIndex >= 0 && playerDeck != null
            ? playerDeck.GetHandCard(selectedSlotIndex)
            : null;

        public event Action<int, CardData> OnCardSelectionChanged;

        private void Awake()
        {
            if (menuButton != null)
            {
                menuButton.onClick.AddListener(ReturnToMainMenu);
            }

            if (muteButton != null)
            {
                muteButton.onClick.AddListener(HandleToggleMute);
            }

            if (cardSlots != null)
            {
                for (int i = 0; i < cardSlots.Length; i++)
                {
                    if (cardSlots[i] != null)
                    {
                        cardSlots[i].OnClicked += HandleCardClicked;
                    }
                }
            }
        }

        private void OnEnable()
        {
            if (playerMainFortress != null && playerMainFortress.Health != null)
            {
                playerMainFortress.Health.OnHealthChanged += HandlePlayerFortressHp;
                HandlePlayerFortressHp(playerMainFortress.Health.CurrentHealth, playerMainFortress.Health.MaxHealth);
            }

            if (aiMainFortress != null && aiMainFortress.Health != null)
            {
                aiMainFortress.Health.OnHealthChanged += HandleAiFortressHp;
                HandleAiFortressHp(aiMainFortress.Health.CurrentHealth, aiMainFortress.Health.MaxHealth);
            }

            if (playerEnergy != null)
            {
                playerEnergy.OnEnergyChanged += HandleEnergyChanged;
                playerEnergy.OnDoubleRegenChanged += HandleDoubleRegenChanged;
                HandleEnergyChanged(playerEnergy.CurrentEnergy, playerEnergy.MaxEnergy);
            }

            if (playerDeck != null)
            {
                playerDeck.OnHandChanged += RefreshHandUI;
                RefreshHandUI();
            }

            if (doubleEnergyBadge != null)
            {
                doubleEnergyBadge.gameObject.SetActive(false);
            }

            RefreshMuteLabel();
        }

        private void Start()
        {
            RefreshMuteLabel();
        }

        private void OnDisable()
        {
            if (playerMainFortress != null && playerMainFortress.Health != null)
            {
                playerMainFortress.Health.OnHealthChanged -= HandlePlayerFortressHp;
            }

            if (aiMainFortress != null && aiMainFortress.Health != null)
            {
                aiMainFortress.Health.OnHealthChanged -= HandleAiFortressHp;
            }

            if (playerEnergy != null)
            {
                playerEnergy.OnEnergyChanged -= HandleEnergyChanged;
                playerEnergy.OnDoubleRegenChanged -= HandleDoubleRegenChanged;
            }

            if (playerDeck != null)
            {
                playerDeck.OnHandChanged -= RefreshHandUI;
            }
        }

        private void OnDestroy()
        {
            if (menuButton != null) menuButton.onClick.RemoveListener(ReturnToMainMenu);
            if (muteButton != null) muteButton.onClick.RemoveListener(HandleToggleMute);

            if (cardSlots != null)
            {
                for (int i = 0; i < cardSlots.Length; i++)
                {
                    if (cardSlots[i] != null)
                    {
                        cardSlots[i].OnClicked -= HandleCardClicked;
                    }
                }
            }
        }

        private void Update()
        {
            if (Time.timeScale <= 0f) return;

            Keyboard kb = Keyboard.current;
            if (kb == null) return;

            if (kb.digit1Key.wasPressedThisFrame) SelectSlot(0);
            else if (kb.digit2Key.wasPressedThisFrame) SelectSlot(1);
            else if (kb.digit3Key.wasPressedThisFrame) SelectSlot(2);
            else if (kb.digit4Key.wasPressedThisFrame) SelectSlot(3);
        }

        public void SelectSlot(int slotIndex)
        {
            if (slotIndex < 0 || slotIndex >= CardDeck.HandSize || playerDeck == null || playerEnergy == null)
            {
                ClearSelection();
                return;
            }

            if (selectedSlotIndex == slotIndex)
            {
                ClearSelection();
                return;
            }

            if (!playerDeck.CanPlaySlot(slotIndex, playerEnergy))
            {
                AudioManager.Instance?.PlaySfx(SfxType.InvalidClick);
                return;
            }

            selectedSlotIndex = slotIndex;
            RefreshCardStates();
            OnCardSelectionChanged?.Invoke(selectedSlotIndex, SelectedCard);
        }

        public void ClearSelection()
        {
            if (selectedSlotIndex == -1)
            {
                return;
            }

            selectedSlotIndex = -1;
            RefreshCardStates();
            OnCardSelectionChanged?.Invoke(-1, null);
        }

        public void SetTimerDisplay(float remainingSeconds)
        {
            if (timerText == null) return;
            float clamped = Mathf.Max(0f, remainingSeconds);
            int minutes = Mathf.FloorToInt(clamped / 60f);
            int seconds = Mathf.FloorToInt(clamped % 60f);
            timerText.text = $"{minutes:00}:{seconds:00}";
        }

        public void ReturnToMainMenu()
        {
            Time.timeScale = 1f;
            TargetingUtility.Clear();
            AudioManager.Instance?.SetDoubleTimeMusic(false);
            SceneManager.LoadScene(mainMenuSceneName);
        }

        private void HandleToggleMute()
        {
            if (AudioManager.Instance == null) return;
            AudioManager.Instance.ToggleMute();
            RefreshMuteLabel();
        }

        private void RefreshMuteLabel()
        {
            if (muteButtonText != null && AudioManager.Instance != null)
            {
                muteButtonText.text = AudioManager.Instance.IsMuted ? "ТИША" : "ЗВУК";
            }
        }

        private void HandleCardClicked(int slotIndex)
        {
            SelectSlot(slotIndex);
        }

        private void RefreshHandUI()
        {
            if (playerDeck == null || cardSlots == null)
            {
                return;
            }

            for (int i = 0; i < cardSlots.Length; i++)
            {
                if (cardSlots[i] != null)
                {
                    cardSlots[i].SetCard(playerDeck.GetHandCard(i));
                }
            }

            // Refresh "ДАЛІ" next 2 cards in queue
            CardData[] queued = playerDeck.GetQueuedCards();
            for (int i = 0; i < 2; i++)
            {
                CardData qCard = (queued != null && i < queued.Length) ? queued[i] : null;
                if (nextQueueIcons != null && i < nextQueueIcons.Length && nextQueueIcons[i] != null)
                {
                    nextQueueIcons[i].sprite = qCard != null ? qCard.icon : null;
                    nextQueueIcons[i].enabled = qCard != null && qCard.icon != null;
                }
                if (nextQueueCosts != null && i < nextQueueCosts.Length && nextQueueCosts[i] != null)
                {
                    nextQueueCosts[i].text = qCard != null ? qCard.energyCost.ToString() : "";
                }
            }

            if (selectedSlotIndex >= 0 && (playerEnergy == null || !playerDeck.CanPlaySlot(selectedSlotIndex, playerEnergy)))
            {
                selectedSlotIndex = -1;
                OnCardSelectionChanged?.Invoke(-1, null);
            }

            RefreshCardStates();
        }

        private void RefreshCardStates()
        {
            if (cardSlots == null) return;

            for (int i = 0; i < cardSlots.Length; i++)
            {
                if (cardSlots[i] == null) continue;
                bool affordable = playerDeck != null && playerEnergy != null && playerDeck.CanPlaySlot(i, playerEnergy);
                cardSlots[i].SetState(affordable, i == selectedSlotIndex);
            }
        }

        private void HandleEnergyChanged(float current, float max)
        {
            bool isDouble = playerEnergy != null && playerEnergy.IsDoubleRegen;

            if (energyFillRect != null)
            {
                float ratio = max > 0f ? Mathf.Clamp01(current / max) : 0f;
                energyFillRect.anchorMax = new Vector2(ratio, 1f);
            }

            // Update 10-segment bar (matching reference HUD)
            if (energySegments != null && energySegments.Length > 0)
            {
                int fullSegments = Mathf.FloorToInt(current);
                float frac = current - fullSegments;
                Color activeCol = isDouble ? doubleEnergySegmentColor : segmentFilledColor;

                for (int i = 0; i < energySegments.Length; i++)
                {
                    if (energySegments[i] == null) continue;
                    if (i < fullSegments)
                    {
                        energySegments[i].color = activeCol;
                    }
                    else if (i == fullSegments && frac > 0.05f)
                    {
                        energySegments[i].color = Color.Lerp(segmentEmptyColor, segmentChargingColor, frac);
                    }
                    else
                    {
                        energySegments[i].color = segmentEmptyColor;
                    }
                }
            }

            if (energyText != null)
            {
                energyText.text = $"{Mathf.FloorToInt(current)} / {Mathf.RoundToInt(max)}";
            }

            RefreshCardStates();
        }

        private void HandleDoubleRegenChanged(bool isDouble)
        {
            if (doubleEnergyBadge != null)
            {
                doubleEnergyBadge.gameObject.SetActive(isDouble);
            }

            if (playerEnergy != null)
            {
                HandleEnergyChanged(playerEnergy.CurrentEnergy, playerEnergy.MaxEnergy);
            }
        }

        private void HandlePlayerFortressHp(float current, float max)
        {
            if (playerFortressHpText != null)
            {
                playerFortressHpText.text = $"Фортеця: {Mathf.CeilToInt(current)}/{Mathf.CeilToInt(max)}";
            }
        }

        private void HandleAiFortressHp(float current, float max)
        {
            if (aiFortressHpText != null)
            {
                aiFortressHpText.text = $"Ворог: {Mathf.CeilToInt(current)}/{Mathf.CeilToInt(max)}";
            }
        }
    }
}
