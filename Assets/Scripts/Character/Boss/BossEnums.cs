using System;
using UnityEngine;

// 보스 스킬/특성이 거는 상태이상 종류
public enum StatusEffectType
{
    None,
    Stun,            // 스턴: 피격 시 확률적으로 턴 스킵
    Burn,            // 화상: 플레이어 턴 종료 시 고정 데미지
    Bleed,           // 출혈: 체력 비례 지속 데미지
    Shock,           // 감전: 확률적으로 턴을 넘김
    PreyMark,        // 먹잇감 표식 (인외)
    LightningMark,   // 낙뢰 표식 (파이널): 회피 불가
    AccuracyDown,    // 명중률 감소
    DamageTakenUp,   // 받는 데미지 증가
    DefenseDown,     // 방어력 감소
    DamageUp,        // 데미지 증가 (보스 자신/아군 버프)
    Invincible,      // 무적
    Cleanse,         // 모든 디버프 해제
    Heal,            // 체력 회복 (value = 최대 체력 대비 비율)
    ImmuneBurn,      // 화상 면역
    ImmuneStun,      // 스턴 면역
    ImmuneShock,     // 감전 면역
    HpDamage,        // 즉시 최대 체력 비례 데미지 (value = 비율)
    DamageDown,      // 데미지 감소 (value = 비율)
}

public static class StatusEffectTypeExt
{
    public static bool IsDebuff(this StatusEffectType t) => t switch
    {
        StatusEffectType.Stun or StatusEffectType.Burn or StatusEffectType.Bleed or StatusEffectType.Shock or
        StatusEffectType.PreyMark or StatusEffectType.LightningMark or StatusEffectType.AccuracyDown or
        StatusEffectType.DamageTakenUp or StatusEffectType.DefenseDown or StatusEffectType.DamageDown => true,
        _ => false,
    };

    // 즉시 처리되고 지속 상태로 남지 않는 타입
    public static bool IsInstant(this StatusEffectType t)
        => t is StatusEffectType.Heal or StatusEffectType.Cleanse or StatusEffectType.HpDamage or StatusEffectType.None;

    public static string ToKorean(this StatusEffectType t) => t switch
    {
        StatusEffectType.Stun => "스턴",
        StatusEffectType.Burn => "화상",
        StatusEffectType.Bleed => "출혈",
        StatusEffectType.Shock => "감전",
        StatusEffectType.PreyMark => "먹잇감 표식",
        StatusEffectType.LightningMark => "낙뢰 표식",
        StatusEffectType.AccuracyDown => "명중률 감소",
        StatusEffectType.DamageTakenUp => "받는 데미지 증가",
        StatusEffectType.DefenseDown => "방어력 감소",
        StatusEffectType.DamageUp => "데미지 증가",
        StatusEffectType.DamageDown => "데미지 감소",
        StatusEffectType.Invincible => "무적",
        StatusEffectType.ImmuneBurn => "화상 면역",
        StatusEffectType.ImmuneStun => "스턴 면역",
        StatusEffectType.ImmuneShock => "감전 면역",
        _ => t.ToString(),
    };
}

public enum StatusTarget { Player, Self, Ally }

// 스킬/특성이 거는 상태이상 1건
[Serializable]
public class StatusApply
{
    public StatusEffectType type = StatusEffectType.None;
    public StatusTarget target = StatusTarget.Player;
    [Range(0f, 1f)] public float chance = 1f;
    [Tooltip("지속 턴 수 (0 = 즉시/영구)")]
    public int turns = 1;
    [Tooltip("수치 (예: 화상 0.03 = 3% 고정 데미지, 방어력 감소 0.15 = 15%)")]
    public float value = 0f;
    public bool stackable = false;
}

public enum BossSkillType
{
    Attack,     // 일반 공격
    Special,    // 부가 효과가 있는 공격
    Buff,
    Debuff,
    Defense,
    Counter,    // 플레이어 공격 시 반격
    Summon,     // 소환
    Setup,      // 궁극기 준비
    Ultimate,   // 궁극기
}

// 스킬 사용 조건
public enum SkillCondition
{
    Always,
    HpBelowPercent,     // conditionValue 이하 체력일 때
    TargetHasStatus,    // 플레이어가 conditionStatus 상태일 때
    SummonAliveTurns,   // 소환물이 conditionValue 턴 이상 살아있을 때
    AfterSkill,         // requiredSkill 사용 후
    Special,            // 기타 — 설명 참고
}

// 보스 형태 (인외처럼 변신하는 보스용)
public enum BossPhase { Any, Phase1, Phase2 }

// 특성 발동 시점
public enum TraitTrigger
{
    Passive,        // 상시
    OnBattleStart,
    OnAllyDeath,    // 함께 싸우는 아군 보스 사망 시
    OnHpBelow,      // conditionValue 이하 체력일 때
    OnHit,          // 보스 공격이 플레이어에게 명중할 때마다
}
