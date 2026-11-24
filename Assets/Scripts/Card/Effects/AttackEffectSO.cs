using UnityEngine;

// 플레이어 공격력 비례 공격 (다단히트, 방어력 무시, 체력 비례 트루데미지, 마지막 타 출혈)
[CreateAssetMenu(menuName = "Card Effects/Attack")]
public class AttackEffectSO : CardEffectSO
{
    [Tooltip("이 공격의 스킬 식별자 (스킬 강화 버프 적용 대상)")]
    public CardSkill skill = CardSkill.None;

    [Header("기본 공격")]
    [Tooltip("플레이어 공격력 대비 1타 데미지 배율 (0.8 = 80%)")]
    public float attackPercent = 1f;
    [Min(1)] public int hitCount = 1;
    [Tooltip("상대 방어력 무시 비율 (0.1 = 10%)")]
    [Range(0f, 1f)] public float ignoreDefensePercent = 0f;

    [Header("체력 비례 트루데미지 (첫 타 적중 시)")]
    [Tooltip("상대 현재 체력 대비 트루데미지 비율 (0.05 = 5%)")]
    [Range(0f, 1f)] public float targetHpTrueDamagePercent = 0f;

    [Header("출혈 (마지막 타 적중 시)")]
    [Range(0f, 1f)] public float lastHitBleedChance = 0f;
    public int bleedTurns = 1;
    [Tooltip("출혈 1턴당 데미지 = 플레이어 공격력 × 이 값 (0이면 아래 비율 사용)")]
    public float bleedAttackPercent = 0f;
    [Tooltip("출혈 1턴당 데미지 = 대상 최대 체력 × 이 값 (문서 기준 4%)")]
    public float bleedTargetMaxHpPercent = 0.04f;

    public override void Apply(BattleManager bm, PlayerBattleStat player)
    {
        float bonus = player.GetSkillBonus(skill);
        float upgrade = bm.CurrentCardDamageBonus;
        float perHit = player.AttackPower * attackPercent * (1f + bonus + upgrade);
        if (bonus > 0f) Debug.Log($"<color=orange>{skill} 강화 +{bonus * 100f:F0}%</color>");
        if (upgrade > 0f) Debug.Log($"<color=orange>카드 강화 +{upgrade * 100f:F0}%</color>");

        for (int i = 0; i < hitCount; i++)
        {
            bool hit = bm.AttackBoss(perHit, ignoreDefensePercent);
            if (!hit) continue;

            if (i == 0 && targetHpTrueDamagePercent > 0f)
                bm.AttackBoss(bm.BossHp * targetHpTrueDamagePercent, trueDamage: true, rollHit: false);

            if (i == hitCount - 1 && lastHitBleedChance > 0f && Random.value < lastHitBleedChance)
            {
                var target = bm.CurrentTarget;
                float bleed = bleedAttackPercent > 0f
                    ? player.AttackPower * bleedAttackPercent
                    : (target ? target.MaxHp * bleedTargetMaxHpPercent : 0f);
                bm.BleedBoss(bleed, bleedTurns);
            }
        }
    }
}
