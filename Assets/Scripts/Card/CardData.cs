using UnityEngine;

public enum CardType { Attack, Defense, Skill, Ultimate }
public enum SkillEffectType { None, Jab, Tackle, HighKick, Straight, Guard, Ultimate }

[CreateAssetMenu(fileName = "CardData", menuName = "Scriptable Objects/CardData")]
public class CardData : ScriptableObject
{
    public string cardName;
    public CardType cardType;
    public SkillEffectType effectType;
    public int apCost; // 0, 1, 2
}
