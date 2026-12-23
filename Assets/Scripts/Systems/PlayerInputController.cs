using ArcaneTowers.Audio;
using ArcaneTowers.Core;
using ArcaneTowers.Data;
using ArcaneTowers.Gameplay;
using ArcaneTowers.UI;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace ArcaneTowers.Systems
{
    /// <summary>
    /// Handles player card placement on the arena via New Input System:
    /// - Unit cards: highlights the two valid player spawn zones; rejects clicks outside them without spending energy.
    /// - Spell cards: previews exact spell radius anywhere on the arena; casts on click.
    /// - Right-click or Escape cancels selection.
    /// </summary>
    public class PlayerInputController : MonoBehaviour
    {
        [Header("Core References")]
        [SerializeField] private Camera mainCamera;
        [SerializeField] private MatchManager matchManager;
        [SerializeField] private BattleHUDController hudController;
        [SerializeField] private EnergySystem playerEnergy;
        [SerializeField] private CardDeck playerDeck;
        [SerializeField] private UnitSpawner unitSpawner;
        [SerializeField] private SpellCaster spellCaster;

        [Header("Placement Visuals")]
        [SerializeField] private SpriteRenderer leftZoneRenderer;
        [SerializeField] private SpriteRenderer rightZoneRenderer;
        [SerializeField] private Transform previewRoot;
        [SerializeField] private SpriteRenderer previewCircleRenderer;
        [SerializeField] private Sprite defaultPreviewSprite;
        [SerializeField] private Sprite fireballPreviewSprite;
        [SerializeField] private Text feedbackText;

        [Header("Colors")]
        [SerializeField] private Color idleZoneColor = new Color(0f, 0.71f, 0.85f, 0.35f);
        [SerializeField] private Color activeZoneColor = new Color(0.25f, 0.90f, 1f, 0.85f);
        [SerializeField] private Color validUnitPreviewColor = new Color(0.25f, 0.92f, 1f, 0.55f);
        [SerializeField] private Color invalidPreviewColor = new Color(0.95f, 0.25f, 0.28f, 0.55f);

        private float feedbackTimer;

        private void Awake()
        {
            if (mainCamera == null)
            {
                mainCamera = Camera.main;
            }
        }

        private void OnEnable()
        {
            if (hudController != null)
            {
                hudController.OnCardSelectionChanged += HandleSelectionChanged;
            }

            SetZoneHighlight(false);
            SetPreviewVisible(false);
            if (feedbackText != null) feedbackText.text = "";
        }

        private void OnDisable()
        {
            if (hudController != null)
            {
                hudController.OnCardSelectionChanged -= HandleSelectionChanged;
            }
        }

        private void Update()
        {
            if (feedbackTimer > 0f)
            {
                feedbackTimer -= Time.unscaledDeltaTime;
                if (feedbackTimer <= 0f && feedbackText != null)
                {
                    feedbackText.text = "";
                }
            }

            if (matchManager != null && !matchManager.IsMatchPlaying)
            {
                SetZoneHighlight(false);
                SetPreviewVisible(false);
                return;
            }

            CardData selected = hudController != null ? hudController.SelectedCard : null;
            if (selected == null)
            {
                SetPreviewVisible(false);
                return;
            }

            Keyboard kb = Keyboard.current;
            Mouse mouse = Mouse.current;

            if ((kb != null && kb.escapeKey.wasPressedThisFrame) ||
                (mouse != null && mouse.rightButton.wasPressedThisFrame))
            {
                hudController.ClearSelection();
                return;
            }

            if (mouse == null || mainCamera == null)
            {
                return;
            }

            Vector2 screenPos = mouse.position.ReadValue();
            Vector3 worldPos = mainCamera.ScreenToWorldPoint(new Vector3(screenPos.x, screenPos.y, -mainCamera.transform.position.z));
            worldPos.z = 0f;

            bool overUI = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
            if (overUI)
            {
                SetPreviewVisible(false);
                return;
            }

            UpdatePreviewVisual(selected, worldPos);

            if (mouse.leftButton.wasPressedThisFrame)
            {
                TryPlaySelectedCardAt(worldPos);
            }
        }

        public bool TryPlaySelectedCardAt(Vector2 worldPos)
        {
            if (matchManager != null && !matchManager.IsMatchPlaying)
            {
                return false;
            }

            if (hudController == null || playerDeck == null || playerEnergy == null)
            {
                return false;
            }

            int slotIndex = hudController.SelectedSlotIndex;
            CardData card = hudController.SelectedCard;
            if (slotIndex < 0 || card == null)
            {
                return false;
            }

            if (!playerEnergy.CanAfford(card.energyCost))
            {
                ShowFeedback("Недостатньо ефіру!");
                return false;
            }

            if (card.cardType == CardType.Unit)
            {
                if (unitSpawner == null || !unitSpawner.TryFindValidSpawnLane(Team.Player, worldPos, out LaneWaypoints lane))
                {
                    ShowFeedback("Оберіть зону на своїй половині!");
                    return false;
                }

                if (!playerDeck.TryPlayCard(slotIndex, playerEnergy, out CardData played))
                {
                    ShowFeedback("Недостатньо ефіру!");
                    return false;
                }

                unitSpawner.SpawnUnit(played.unitData, Team.Player, lane, worldPos);
                hudController.ClearSelection();
                return true;
            }

            if (card.cardType == CardType.Spell)
            {
                if (unitSpawner == null || !unitSpawner.IsInsideArena(worldPos))
                {
                    ShowFeedback("Застосуйте заклинання в межах арени!");
                    return false;
                }

                if (!playerDeck.TryPlayCard(slotIndex, playerEnergy, out CardData played))
                {
                    ShowFeedback("Недостатньо ефіру!");
                    return false;
                }

                if (spellCaster != null)
                {
                    spellCaster.CastSpell(played.spellData, Team.Player, worldPos);
                }

                hudController.ClearSelection();
                return true;
            }

            return false;
        }

        private void HandleSelectionChanged(int slotIndex, CardData card)
        {
            bool unitSelected = card != null && card.cardType == CardType.Unit;
            SetZoneHighlight(unitSelected);
            if (card != null)
            {
                AudioManager.Instance?.PlaySfx(SfxType.CardSelect);
            }
            else
            {
                SetPreviewVisible(false);
            }
        }

        private void UpdatePreviewVisual(CardData card, Vector3 worldPos)
        {
            if (previewRoot == null || previewCircleRenderer == null || unitSpawner == null)
            {
                return;
            }

            previewRoot.position = worldPos;
            SetPreviewVisible(true);

            if (card.cardType == CardType.Spell && card.spellData != null)
            {
                float diameter = card.spellData.radius * 2f;
                previewRoot.localScale = Vector3.one * diameter;
                bool useGear = card.spellData.castDelay > 0.01f && fireballPreviewSprite != null;
                if (useGear)
                {
                    previewCircleRenderer.sprite = fireballPreviewSprite;
                    previewRoot.Rotate(0f, 0f, -45f * Time.unscaledDeltaTime);
                }
                else if (defaultPreviewSprite != null)
                {
                    previewCircleRenderer.sprite = defaultPreviewSprite;
                    previewRoot.localRotation = Quaternion.identity;
                }

                bool valid = unitSpawner.IsInsideArena(worldPos);
                Color c = valid ? card.spellData.effectColor : invalidPreviewColor;
                previewCircleRenderer.color = new Color(c.r, c.g, c.b, useGear ? 0.68f : 0.42f);
            }
            else
            {
                if (defaultPreviewSprite != null)
                {
                    previewCircleRenderer.sprite = defaultPreviewSprite;
                    previewRoot.localRotation = Quaternion.identity;
                }
                previewRoot.localScale = Vector3.one * 0.95f;
                bool valid = unitSpawner.TryFindValidSpawnLane(Team.Player, worldPos, out _);
                previewCircleRenderer.color = valid ? validUnitPreviewColor : invalidPreviewColor;
            }
        }

        private void SetZoneHighlight(bool highlighted)
        {
            Color target = highlighted ? activeZoneColor : idleZoneColor;
            if (leftZoneRenderer != null) leftZoneRenderer.color = target;
            if (rightZoneRenderer != null) rightZoneRenderer.color = target;
        }

        private void SetPreviewVisible(bool visible)
        {
            if (previewRoot != null && previewRoot.gameObject.activeSelf != visible)
            {
                previewRoot.gameObject.SetActive(visible);
            }
        }

        private void ShowFeedback(string message)
        {
            AudioManager.Instance?.PlaySfx(SfxType.InvalidClick);
            if (feedbackText != null)
            {
                feedbackText.text = message;
                feedbackTimer = 1.6f;
            }
        }
    }
}
