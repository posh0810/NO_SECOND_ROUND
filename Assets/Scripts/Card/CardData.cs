using UnityEngine;

public enum CardType { Attack, Defense, Skill, Ultimate }
public enum SkillEffectType { None, Jab, Tackle, HighKick, Straight, Guard, Ultimate }

[CreateAssetMenu(fileName = "CardData", menuName = "Scriptable Objects/CardData")]
public class CardData : ScriptableObject
{
    public string cardName;
    public CardType cardType;
    public SkillEffectType effectType;
    public int apCost;
    public float value;

    public void Use(BattleManager bm, PlayerBattleStat player)
    {
        switch (effectType)
        {
            case SkillEffectType.Jab:      bm.DamageBoss(value); break;
            case SkillEffectType.Tackle:   bm.DamageBoss(value); break;
            case SkillEffectType.HighKick: bm.DamageBoss(value); break;
            case SkillEffectType.Straight: bm.DamageBoss(value); player.hasStraightBuff = true; break;
            case SkillEffectType.Guard:    player.isGuarding = true; break;
            case SkillEffectType.Ultimate: bm.StunBoss(); bm.DamageBoss(value); break;
        }
    }
}
