using UnityEngine;

// 보스 특성(패시브) 1개. BossDataSO의 traits 목록에 넣고 빼서 관리
[CreateAssetMenu(fileName = "BossTrait", menuName = "Scriptable Objects/Boss/Trait")]
public class BossTraitSO : ScriptableObject
{
    public string traitName;
    [TextArea(2, 6)] public string description;

    [Header("발동")]
    public TraitTrigger trigger = TraitTrigger.Passive;
    public float conditionValue = 0f;

    [Header("발동 시 보스 자신에게 주는 보정 (0 = 변화 없음, 0.2 = +20%, -0.75 = -75%)")]
    public float damageBonus = 0f;
    public float defenseBonus = 0f;
    public float damageTakenBonus = 0f;
    [Tooltip("최대 체력 대비 현재 체력 변화 (-0.2 = 체력 20% 감소)")]
    public float maxHpBonus = 0f;
    [Tooltip("발동 시 최대 체력 대비 회복 비율")]
    public float healPercent = 0f;

    [Header("특수")]
    [Tooltip("항상 선공 (광속)")]
    public bool actsFirst = false;
    [Tooltip("발동 후 이 상태이상을 더 이상 걸지 못함 (무력감 → 화상)")]
    public StatusEffectType blocksStatus = StatusEffectType.None;
    [Tooltip("수하(소환물)가 살아 있으면 보스 대신 피해를 받음 (흑영)")]
    public bool minionsTakeDamage = false;
    [Tooltip("플레이어 회복량 감소 비율 (이명)")]
    public float playerHealReduction = 0f;
    [Tooltip("보스가 준 데미지 대비 회복 비율 (이명)")]
    public float lifeSteal = 0f;

    [Header("상태이상")]
    [Tooltip("Passive: 설명용 정의 / OnBattleStart·OnAllyDeath·OnHpBelow: 발동 시 적용 / OnHit: 보스 공격 명중 시 적용")]
    public StatusApply[] statusEffects;
}
