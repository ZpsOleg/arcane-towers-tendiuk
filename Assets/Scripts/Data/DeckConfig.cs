using UnityEngine;

namespace ArcaneTowers.Data
{
    [CreateAssetMenu(fileName = "DeckConfig", menuName = "Arcane Towers/Deck Config")]
    public class DeckConfig : ScriptableObject
    {
        [Tooltip("Exactly 6 cards for standard Arcane Towers deck (4 in hand, 2 in queue).")]
        public CardData[] cards = new CardData[6];
    }
}
