using System;
using System.Collections.Generic;
using ArcaneTowers.Core;
using ArcaneTowers.Data;
using UnityEngine;

namespace ArcaneTowers.Systems
{
    /// <summary>
    /// Cyclic 6-card deck with 4 active hand slots and a 2-card waiting queue.
    /// Playing a card moves it to the back of the queue and draws the front card into that slot.
    /// </summary>
    public class CardDeck : MonoBehaviour
    {
        public const int HandSize = 4;

        [Header("Owner & Config")]
        [SerializeField] private Team ownerTeam = Team.Player;
        [SerializeField] private DeckConfig deckConfig;

        private readonly CardData[] hand = new CardData[HandSize];
        private readonly Queue<CardData> drawQueue = new Queue<CardData>(4);
        private bool initialized;

        public Team OwnerTeam => ownerTeam;
        public DeckConfig DeckConfig => deckConfig;
        public int QueueCount => drawQueue.Count;

        public event Action OnHandChanged;

        private void Awake()
        {
            if (deckConfig != null && !initialized)
            {
                Initialize(deckConfig);
            }
        }

        public void Initialize(DeckConfig config)
        {
            deckConfig = config;
            drawQueue.Clear();
            for (int i = 0; i < HandSize; i++)
            {
                hand[i] = null;
            }

            if (deckConfig == null || deckConfig.cards == null || deckConfig.cards.Length == 0)
            {
                initialized = false;
                OnHandChanged?.Invoke();
                return;
            }

            for (int i = 0; i < deckConfig.cards.Length; i++)
            {
                CardData card = deckConfig.cards[i];
                if (card == null) continue;

                if (i < HandSize)
                {
                    hand[i] = card;
                }
                else
                {
                    drawQueue.Enqueue(card);
                }
            }

            initialized = true;
            OnHandChanged?.Invoke();
        }

        public CardData GetHandCard(int slotIndex)
        {
            if (slotIndex < 0 || slotIndex >= HandSize)
            {
                return null;
            }

            return hand[slotIndex];
        }

        public CardData PeekNextCard()
        {
            return drawQueue.Count > 0 ? drawQueue.Peek() : null;
        }

        public CardData[] GetQueuedCards()
        {
            return drawQueue.ToArray();
        }

        public bool CanPlaySlot(int slotIndex, EnergySystem energy)
        {
            CardData card = GetHandCard(slotIndex);
            if (card == null || energy == null)
            {
                return false;
            }

            return energy.CanAfford(card.energyCost);
        }

        public bool TryPlayCard(int slotIndex, EnergySystem energy, out CardData playedCard)
        {
            playedCard = null;
            CardData card = GetHandCard(slotIndex);
            if (card == null || energy == null)
            {
                return false;
            }

            if (!energy.TrySpend(card.energyCost))
            {
                return false;
            }

            playedCard = card;

            if (drawQueue.Count > 0)
            {
                drawQueue.Enqueue(card);
                hand[slotIndex] = drawQueue.Dequeue();
            }

            OnHandChanged?.Invoke();
            return true;
        }
    }
}
