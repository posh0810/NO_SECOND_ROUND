using UnityEngine;

// 지정한 스킬의 데미지를 N턴간 강화
[CreateAssetMenu(menuName = "Card Effects/Skill Buff")]
public class SkillBuffEffectSO : CardEffectSO
{
    public CardSkill targetSkill = CardSkill.None;
    [Tooltip("데미지 증가 비율 (0.1 = 10%)")]
    public float damageBonus = 0.1f;
    [Tooltip("지속 턴 수 (사용한 턴 포함)")]
    [Min(1)] public int turns = 1;

    public override void Apply(BattleManager bm, PlayerBattleStat player)
        => player.AddSkillBuff(targetSkill, damageBonus, turns);
}
