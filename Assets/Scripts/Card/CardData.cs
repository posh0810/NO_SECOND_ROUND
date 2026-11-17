using UnityEngine;

public enum CardType
{
    Aikido,
    Boxing,
    Instinct,
}

[CreateAssetMenu(fileName = "CardData", menuName = "Scriptable Objects/CardData")]
public class CardData : ScriptableObject
{
    public string cardName;
    [TextArea(2, 4)]
    public string description;
    public CardType cardType;
    public int apCost;
    public CardEffectSO[] effects;
    [Header("Card Art")]
    public Sprite cardArt;

    public void Use(BattleManager bm, PlayerBattleStat player)
    {
        Debug.Log($"Ä«µå »ç¿ëµÊ: {cardName}");
        foreach (var effect in effects)
            effect?.Apply(bm, player);
    }
}
