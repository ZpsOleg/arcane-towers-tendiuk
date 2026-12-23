using UnityEngine;

namespace ArcaneTowers.Data
{
    public enum CardType
    {
        Unit = 0,
        Spell = 1
    }

    [CreateAssetMenu(fileName = "CardData", menuName = "Arcane Towers/Card Data")]
    public class CardData : ScriptableObject
    {
        [Header("Card Info")]
        public string cardId = "card_warrior";
        public string displayName = "Воїн";
        [TextArea(2, 3)] public string description = "Ближній бій, атакує наземні цілі.";
        public CardType cardType = CardType.Unit;
        [Range(1, 10)] public int energyCost = 3;
        public Sprite icon;

        [Header("Payload")]
        public UnitData unitData;
        public SpellData spellData;
    }
}
