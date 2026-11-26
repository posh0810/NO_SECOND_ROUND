using UnityEngine;

// 보스 스킬 1개. BossDataSO의 skills 목록에 넣고 빼서 관리
[CreateAssetMenu(fileName = "BossSkill", menuName = "Scriptable Objects/Boss/Skill")]
public class BossSkillSO : ScriptableObject
{
    public string skillName;
    [TextArea(2, 6)] public string description;
    public BossSkillType skillType = BossSkillType.Attack;
    public BossPhase phase = BossPhase.Any;

    [Header("데미지")]
    [Tooltip("보스 공격력(마력) 대비 배율 (0.45 = 45%). 0 = 데미지 없음")]
    public float damagePercent = 0f;
    public int hitCount = 1;
    [Range(0f, 1f)] public float ignoreDefensePercent = 0f;
    [Tooltip("맞으면 즉사")]
    public bool instantKill = false;
    [Tooltip("플레이어가 이 상태면 추가 타격")]
    public StatusEffectType extraHitsIfTargetHas = StatusEffectType.None;
    public int extraHits = 0;
    [Tooltip("이 스킬로 소환된 소환물 1개당 추가 타격 (예: 분신이 같이 공격)")]
    public BossSkillSO extraHitPerSummonOf;
    [Tooltip("남아 있는 수하(소환물) 수에 비례해 위력 감소 (흑뢰연계)")]
    public bool scaleWithMinionCount = false;

    [Header("상태이상 (명중 시 적용, Self/Ally는 항상 적용)")]
    public StatusApply[] statusEffects;

    [Header("소환")]
    public CharacterStatsSO summonData;
    public int summonCount = 0;
    public int summonMaxCount = 0;
    [Tooltip("소환물 지속 턴 (0 = 파괴될 때까지). 조건 스킬의 진화/발동 턴으로도 사용")]
    public int summonDurationTurns = 0;
    [Tooltip("분신: 본체를 공격하면 큰 피해를 입고 분신이 모두 사라짐")]
    public bool summonIsClone = false;
    [Tooltip("소환물이 살아 있는 동안 보스 데미지 증가 (1개당)")]
    public float summonAliveDamageBonus = 0f;
    [Tooltip("소환물이 파괴되면 적용 (Player = 플레이어, Self = 소환한 보스)")]
    public StatusApply[] onSummonDestroyed;

    [Header("특수 행동")]
    [Tooltip("사용 시 보스 형태 전환 (Any = 변화 없음)")]
    public BossPhase switchToPhase = BossPhase.Any;
    [Tooltip("다음 보스 턴까지 카운터 자세. 플레이어가 공격하면 공격을 막고 이 스킬로 반격")]
    public bool counterStance = false;
    [Tooltip("휴식: 다음 보스 턴까지 명중당하지 않으면 statusEffects의 Self 회복 적용")]
    public bool healIfNotHit = false;
    [Tooltip("축적 턴 수 (0 = 없음). 축적이 끝나면 데미지, 도중 일정 피해를 받으면 실패 후 기절")]
    public int chargeTurns = 0;
    [Tooltip("축적 실패 기준: 최대 체력 대비 받은 피해 비율")]
    public float chargeBreakHpPercent = 0.1f;
    [Tooltip("지정 턴 후 스스로 쓰러짐 (0 = 없음, 최후의 종언)")]
    public int selfDefeatAfterTurns = 0;
    [Tooltip("전투당 1회만 사용")]
    public bool oncePerBattle = false;

    [Header("사용 조건")]
    public SkillCondition condition = SkillCondition.Always;
    public float conditionValue = 0f;
    public StatusEffectType conditionStatus = StatusEffectType.None;
    public BossSkillSO requiredSkill;
    [Tooltip("requiredSkill로 소환된 소환물이 이 개수 이상 있어야 사용")]
    public int requiredSummonCount = 0;
    [Tooltip("플레이어가 이 상태면 진화/발동 턴 -1 (흑뢰옥 + 낙뢰 표식)")]
    public StatusEffectType fasterIfTargetHas = StatusEffectType.None;

    [Header("선택 비율")]
    [Tooltip("행동 선택 가중치. 일반 공격은 높게, 궁극기는 낮게")]
    [Min(0)] public int selectionWeight = 10;
    [Tooltip("사용 후 재사용 대기 턴")]
    [Min(0)] public int cooldownTurns = 0;

    [Header("연출")]
    public RuntimeAnimatorController motion;
    [Tooltip("BattleActionScene에서 재생할 오브젝트 이름 (보스 actionGroup 기준)")]
    public string actionMotion;

    [Header("효과음")]
    public SkillSfx sfx = new();
}
