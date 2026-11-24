using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public enum EnemyType { Boss, Jobmob }

// 보스가 소환한 오브젝트(얼음꽃, 빙성, 분신, 구체, 수하 등)
[Serializable]
public class Summon
{
    public string name;
    public CharacterStatsSO data;
    public BossSkillSO source;      // 소환한 스킬 (수하는 null)
    public float hp;
    public float maxHp;
    public float defense;
    public int turnsAlive;
    public bool isClone;
    public bool isMinion;
    public bool IsAlive => hp > 0f;
}

public class EnemyController : BattleCharacter
{
    [SerializeField] private EnemyType enemyType = EnemyType.Boss;

    [Header("=== 보스 AI 런타임 ===")]
    [SerializeField] private BossPhase phase = BossPhase.Phase1;
    [SerializeField] private List<Summon> summons = new();
    [SerializeField] private List<BossTraitSO> activeTraits = new();

    public bool IsStunned { get; private set; }
    public bool IsBoss => statsData is BossDataSO || enemyType == EnemyType.Boss;
    public BossDataSO Boss => statsData as BossDataSO;
    public BossPhase Phase => phase;
    public IReadOnlyList<Summon> Summons => summons;
    public BossSkillSO LastSkill { get; private set; }
    public BossSkillSO CounterStance => counterSkill;
    public bool IsCharging => chargingSkill != null;

    // UI 갱신용
    public event Action<EnemyController, BossSkillSO> SkillUsed;
    public event Action<EnemyController> SummonsChanged;
    public event Action<EnemyController, BossPhase> PhaseChanged;

    private BattleManager bm;
    private PlayerBattleStat player;
    private readonly Dictionary<BossSkillSO, int> cooldowns = new();
    private readonly HashSet<BossSkillSO> usedSkills = new();
    private readonly HashSet<BossTraitSO> firedHpTraits = new();
    private readonly HashSet<StatusEffectType> blockedStatuses = new();

    private BossSkillSO counterSkill;
    private BossSkillSO restSkill;
    private bool hitSinceRest;
    private BossSkillSO chargingSkill;
    private int chargeTurnsLeft;
    private float chargeDamageTaken;
    private int selfDefeatTurns;

    public void OverrideStats(CharacterStatsSO data)
    {
        if (data != null)
        {
            statsData = data;
            enemyType = data is BossDataSO ? EnemyType.Boss : EnemyType.Jobmob;
        }
    }

    public override void Init()
    {
        base.Init();
        IsStunned = false;
        phase = BossPhase.Phase1;
        summons.Clear();
        activeTraits.Clear();
        cooldowns.Clear();
        usedSkills.Clear();
        firedHpTraits.Clear();
        blockedStatuses.Clear();
        counterSkill = restSkill = chargingSkill = null;
        selfDefeatTurns = 0;
        LastSkill = null;

        if (Boss != null)
            foreach (var t in Boss.traits)
                if (t != null && t.trigger is TraitTrigger.Passive or TraitTrigger.OnHit) activeTraits.Add(t);
    }

    public void Setup(BattleManager battleManager, PlayerBattleStat target)
    {
        bm = battleManager;
        player = target;
    }

    // ───────── 능력치 보정 ─────────

    public override float DefensePower
        => base.DefensePower * Mathf.Max(0f, 1f + activeTraits.Sum(t => t.defenseBonus));

    public bool ActsFirst => activeTraits.Any(t => t.actsFirst);
    public float PlayerHealReduction => activeTraits.Sum(t => t.playerHealReduction);
    private float LifeSteal => activeTraits.Sum(t => t.lifeSteal);
    private bool MinionsTakeDamage => activeTraits.Any(t => t.minionsTakeDamage);

    public float DamageMultiplier
    {
        get
        {
            float m = 1f + activeTraits.Sum(t => t.damageBonus)
                         + statuses.Sum(StatusEffectType.DamageUp)
                         - statuses.Sum(StatusEffectType.DamageDown);
            foreach (var s in summons)
                if (s.IsAlive && s.source != null) m += s.source.summonAliveDamageBonus;
            return Mathf.Max(0f, m);
        }
    }

    public float DamageTakenMultiplier
        => Mathf.Max(0f, 1f + activeTraits.Sum(t => t.damageTakenBonus) + statuses.Sum(StatusEffectType.DamageTakenUp));

    // ───────── 전투 시작 / 특성 ─────────

    public void OnBattleStart()
    {
        if (Boss == null) return;

        // 수하(보스가 아닌 동료)는 소환물로 배치
        foreach (var c in Boss.companions)
            if (c != null && c is not BossDataSO) AddSummon(c, null, isMinion: true);

        foreach (var t in Boss.traits)
            if (t != null && t.trigger == TraitTrigger.OnBattleStart) FireTrait(t);
    }

    public void OnAllyDefeated(EnemyController ally)
    {
        if (Boss == null || IsDead) return;
        foreach (var t in Boss.traits)
            if (t != null && t.trigger == TraitTrigger.OnAllyDeath) FireTrait(t);
    }

    private void FireTrait(BossTraitSO t)
    {
        Debug.Log($"<color=magenta>[{CharacterName}] 특성 발동: {t.traitName}</color>");
        if (!activeTraits.Contains(t)) activeTraits.Add(t);
        if (t.healPercent > 0f) Heal(MaxHp * t.healPercent);
        if (t.maxHpBonus < 0f) SetHp(currentHp + MaxHp * t.maxHpBonus);
        if (t.blocksStatus != StatusEffectType.None) blockedStatuses.Add(t.blocksStatus);
        if (t.trigger != TraitTrigger.OnHit && t.trigger != TraitTrigger.Passive)
            foreach (var s in t.statusEffects ?? Array.Empty<StatusApply>())
                ApplyStatusFromSelf(s);
    }

    private void CheckHpTraits()
    {
        if (Boss == null || IsDead) return;
        foreach (var t in Boss.traits)
            if (t != null && t.trigger == TraitTrigger.OnHpBelow && !firedHpTraits.Contains(t) && HpRatio <= t.conditionValue)
            {
                firedHpTraits.Add(t);
                FireTrait(t);
            }
    }

    // 보스 공격 명중 시 OnHit 특성 (감전 등)
    public void OnHitPlayer(float damageDealt)
    {
        foreach (var t in activeTraits)
            if (t.trigger == TraitTrigger.OnHit)
                foreach (var s in t.statusEffects ?? Array.Empty<StatusApply>())
                    ApplyStatusFromSelf(s);
        if (LifeSteal > 0f && damageDealt > 0f) Heal(damageDealt * LifeSteal);
    }

    // ───────── 피해 ─────────

    public override void TakeDamage(float amount)
    {
        if (IsDead || amount <= 0f) return;
        if (statuses.Has(StatusEffectType.Invincible))
        {
            Debug.Log($"<color=grey>{CharacterName} 무적 상태! 피해 무효</color>");
            return;
        }

        amount *= DamageTakenMultiplier;

        // 흑영: 수하가 대신 피해를 받음
        if (MinionsTakeDamage)
        {
            var minion = summons.FirstOrDefault(s => s.isMinion && s.IsAlive);
            if (minion != null)
            {
                Debug.Log($"<color=grey>흑영! {minion.name}이(가) 대신 피해를 받음</color>");
                DamageSummon(summons.IndexOf(minion), amount, ignoreDefense: true);
                return;
            }
        }

        hitSinceRest = true;
        if (chargingSkill != null) chargeDamageTaken += amount;

        base.TakeDamage(amount);
        CheckHpTraits();
    }

    // 소환물 공격. 파괴되면 true
    public bool DamageSummon(int index, float amount, bool ignoreDefense = false)
    {
        if (index < 0 || index >= summons.Count) return false;
        var s = summons[index];
        if (!s.IsAlive) return false;

        float dmg = ignoreDefense ? amount : amount * 100f / (100f + Mathf.Max(0f, s.defense));
        s.hp = Mathf.Max(0f, s.hp - dmg);
        Debug.Log($"{s.name}이(가) {dmg:F1} 피해 (남은 HP {s.hp:F1}/{s.maxHp})");
        if (!s.IsAlive) OnSummonDestroyed(s);
        SummonsChanged?.Invoke(this);
        return !s.IsAlive;
    }

    private void OnSummonDestroyed(Summon s)
    {
        Debug.Log($"<color=cyan>{s.name} 파괴!</color>");
        if (s.source?.onSummonDestroyed == null) return;
        foreach (var e in s.source.onSummonDestroyed)
        {
            if (e.target == StatusTarget.Player) player?.ApplyStatus(e);
            else ApplyStatusFromSelf(e);
        }
    }

    // 분신이 있을 때 본체를 맞힘 → 큰 피해 + 분신 소멸. 반환: 추가 피해 배율
    public float OnBodyHitWithClones()
    {
        bool hadClones = summons.Any(s => s.isClone && s.IsAlive);
        if (!hadClones) return 1f;
        summons.RemoveAll(s => s.isClone);
        Debug.Log("<color=yellow>본체를 찾아냈다! 분신이 모두 사라짐</color>");
        SummonsChanged?.Invoke(this);
        return 2f;
    }

    // 카운터 자세 소모 (플레이어가 공격했을 때 BattleManager가 호출)
    public BossSkillSO ConsumeCounterStance()
    {
        var s = counterSkill;
        counterSkill = null;
        return s;
    }

    // ───────── 상태이상 ─────────

    // 보스 자신(Self)/아군(Ally)/플레이어(Player)에게 상태 적용
    public void ApplyStatusFromSelf(StatusApply s)
    {
        if (UnityEngine.Random.value > s.chance) return;
        switch (s.target)
        {
            case StatusTarget.Player:
                if (blockedStatuses.Contains(s.type)) return;
                player?.ApplyStatus(s);
                break;
            case StatusTarget.Self:
                ApplyOwnStatus(s);
                break;
            case StatusTarget.Ally:
                var allies = bm ? bm.Enemies.Where(e => e != this && !e.IsDead).ToList() : new List<EnemyController>();
                if (allies.Count == 0) Debug.Log($"(아군이 없어 {s.type.ToKorean()} 적용 안 됨)");
                foreach (var a in allies) a.ApplyOwnStatus(s);
                break;
        }
    }

    public void ApplyOwnStatus(StatusApply s)
    {
        switch (s.type)
        {
            case StatusEffectType.Heal: Heal(MaxHp * s.value); return;
            case StatusEffectType.Cleanse: statuses.ClearDebuffs(); return;
            case StatusEffectType.HpDamage: TakeDamage(MaxHp * s.value); return;
        }
        if (statuses.Add(s.type, s.turns, s.value, s.stackable))
            Debug.Log($"<color=orange>[{CharacterName}] {s.type.ToKorean()} {(s.value != 0 ? $"{s.value * 100f:F0}% " : "")}({s.turns}턴)</color>");
    }

    // 카드 효과용 (이전 API 유지)
    public void ApplyDefenseDown(float percent, int turns)
    {
        statuses.Add(StatusEffectType.DefenseDown, turns, percent, false);
        Debug.Log($"<color=orange>{CharacterName} 방어력 -{percent * 100f:F0}% ({turns}턴)</color>");
    }

    public void ApplyBleed(float damagePerTurn, int turns)
    {
        float ratio = MaxHp > 0f ? damagePerTurn / MaxHp : 0f;
        if (statuses.Add(StatusEffectType.Bleed, turns, ratio, false))
            Debug.Log($"<color=red>{CharacterName} 출혈! ({damagePerTurn:F1} × {turns}턴)</color>");
    }

    public void Stun() => IsStunned = true;
    public void ClearStun() => IsStunned = false;

    // 상대(적) 턴 시작 시 — 출혈/화상 지속 데미지
    public void TickBleed()
    {
        foreach (var s in new List<ActiveStatus>(statuses.All))
        {
            if (s.type is StatusEffectType.Bleed or StatusEffectType.Burn)
            {
                Debug.Log($"<color=red>{CharacterName} {s.type.ToKorean()} 피해</color>");
                base.TakeDamage(MaxHp * s.value);
            }
        }
    }

    // 상대(적) 턴 종료 시 — 상태이상/쿨타임/소환물 턴 진행
    public void TickDebuffs()
    {
        statuses.Tick();
        foreach (var k in cooldowns.Keys.ToList())
            if (cooldowns[k] > 0) cooldowns[k]--;

        bool changed = false;
        foreach (var s in summons)
            if (s.IsAlive) s.turnsAlive++;
        // 지속 턴이 지난 소환물 소멸 (파괴 효과 없음)
        changed |= summons.RemoveAll(s => s.IsAlive && s.source != null && s.source.summonDurationTurns > 0
                                          && s.turnsAlive > s.source.summonDurationTurns) > 0;
        changed |= summons.RemoveAll(s => !s.IsAlive) > 0;
        if (changed) SummonsChanged?.Invoke(this);
    }

    // ───────── 행동 ─────────

    public IEnumerator TakeTurn()
    {
        if (IsDead) yield break;

        // 카운터 자세는 자기 턴이 오면 해제
        counterSkill = null;

        // 휴식 결과
        if (restSkill != null)
        {
            if (!hitSinceRest)
            {
                Debug.Log($"<color=green>[{CharacterName}] 푹 쉬었다!</color>");
                foreach (var s in restSkill.statusEffects ?? Array.Empty<StatusApply>())
                    if (s.target == StatusTarget.Self) ApplyOwnStatus(s);
            }
            else Debug.Log($"[{CharacterName}] 휴식을 방해받았다.");
            restSkill = null;
        }

        // 최후의 종언 카운트다운
        if (selfDefeatTurns > 0 && --selfDefeatTurns == 0)
        {
            Debug.Log($"<color=magenta>[{CharacterName}] 힘을 다해 쓰러졌다.</color>");
            Kill();
            yield break;
        }

        if (IsStunned)
        {
            Debug.Log($"<color=yellow>{CharacterName} 기절! 턴 스킵</color>");
            ClearStun();
            if (chargingSkill != null) chargingSkill = null;
            yield break;
        }

        // 축적 중
        if (chargingSkill != null)
        {
            if (chargeDamageTaken >= MaxHp * chargingSkill.chargeBreakHpPercent)
            {
                Debug.Log($"<color=yellow>[{CharacterName}] {chargingSkill.skillName} 축적 실패! 기절</color>");
                chargingSkill = null;
                yield break;
            }
            if (--chargeTurnsLeft > 0)
            {
                Debug.Log($"[{CharacterName}] {chargingSkill.skillName} 축적 중... ({chargeTurnsLeft}턴 남음)");
                yield break;
            }
            var release = chargingSkill;
            chargingSkill = null;
            Debug.Log($"<color=red>[{CharacterName}] {release.skillName} 해방!</color>");
            bm.EnemySkillAttack(this, release);
            yield break;
        }

        if (Boss == null || Boss.skills.Count == 0)
        {
            bm.EnemyBasicAttack(this);
            yield break;
        }

        var skill = ChooseSkill();
        if (skill == null) bm.EnemyBasicAttack(this);
        else Execute(skill);
        yield return null;
    }

    private static int TypePriority(BossSkillType t) => t switch
    {
        BossSkillType.Ultimate => 5,
        BossSkillType.Setup => 4,
        BossSkillType.Buff => 3,
        BossSkillType.Summon => 2,
        _ => 1,
    };

    // 같은 편(함께 싸우는 보스 포함)의 소환물 중 source 스킬로 소환된 것
    private IEnumerable<Summon> AliveFrom(BossSkillSO source)
    {
        if (source == null) return Enumerable.Empty<Summon>();
        var team = bm ? bm.Enemies.Where(e => !e.IsDead) : new[] { this };
        return team.SelectMany(e => e.summons).Where(s => s.IsAlive && s.source == source);
    }

    private void RemoveTeamSummons(BossSkillSO source)
    {
        var team = bm ? bm.Enemies : (IReadOnlyList<EnemyController>)new[] { this };
        foreach (var e in team)
            if (e.summons.RemoveAll(x => x.source == source) > 0) e.SummonsChanged?.Invoke(e);
    }

    private int EvolveTurns(BossSkillSO checker, BossSkillSO required)
    {
        int t = required.summonDurationTurns;
        if (checker.fasterIfTargetHas != StatusEffectType.None && player != null && player.Statuses.Has(checker.fasterIfTargetHas)) t--;
        return Mathf.Max(0, t);
    }

    private bool IsSummonSkill(BossSkillSO s) => s != null && (s.summonCount > 0 || s.summonData != null);

    public bool IsUsable(BossSkillSO s)
    {
        if (s == null) return false;
        if (cooldowns.TryGetValue(s, out int cd) && cd > 0) return false;
        if (s.oncePerBattle && usedSkills.Contains(s)) return false;
        if (s.switchToPhase != BossPhase.Any && phase == s.switchToPhase) return false;

        if (IsSummonSkill(s))
        {
            int alive = AliveFrom(s).Count();
            if (s.summonMaxCount > 0 ? alive >= s.summonMaxCount : alive > 0) return false;
        }

        if (s.requiredSummonCount > 0 && (s.requiredSkill == null || AliveFrom(s.requiredSkill).Count() < s.requiredSummonCount))
            return false;

        bool targetOk = s.conditionStatus == StatusEffectType.None || (player != null && player.Statuses.Has(s.conditionStatus));

        switch (s.condition)
        {
            case SkillCondition.Always: return true;
            case SkillCondition.HpBelowPercent: return HpRatio <= s.conditionValue && targetOk;
            case SkillCondition.TargetHasStatus: return targetOk;
            case SkillCondition.SummonAliveTurns:
                return s.requiredSkill != null && AliveFrom(s.requiredSkill).Any(x => x.turnsAlive >= s.conditionValue);
            case SkillCondition.AfterSkill:
                if (s.requiredSkill == null) return false;
                if (IsSummonSkill(s.requiredSkill))
                    return AliveFrom(s.requiredSkill).Any(x => x.turnsAlive >= EvolveTurns(s, s.requiredSkill));
                return LastSkill == s.requiredSkill;
            default: return false; // Special — 직접 호출
        }
    }

    public BossSkillSO ChooseSkill()
    {
        var usable = Boss.SkillsInPhase(phase).Where(IsUsable).ToList();
        if (usable.Count == 0) return null;

        // 조건부 스킬은 조건이 맞으면 우선 사용 (궁극기 > 셋업 > ...)
        var conditional = usable.Where(s => s.condition != SkillCondition.Always)
                                .OrderByDescending(s => TypePriority(s.skillType)).FirstOrDefault();
        if (conditional != null) return conditional;

        int total = usable.Sum(s => s.selectionWeight);
        if (total <= 0) return usable[UnityEngine.Random.Range(0, usable.Count)];
        int roll = UnityEngine.Random.Range(0, total);
        foreach (var s in usable)
        {
            roll -= s.selectionWeight;
            if (roll < 0) return s;
        }
        return usable[^1];
    }

    public void Execute(BossSkillSO s)
    {
        Debug.Log($"<color=#ff8080>[{CharacterName}] {s.skillName}!</color>");
        LastSkill = s;
        usedSkills.Add(s);
        if (s.cooldownTurns > 0) cooldowns[s] = s.cooldownTurns + 1; // 이번 턴 종료 시 1 감소
        SkillUsed?.Invoke(this, s);

        // 조건으로 쓴 소환물 소모 (빙성 → Final Spark, 분신 → 종언의 섬광 등)
        if (s.requiredSkill != null && IsSummonSkill(s.requiredSkill) && s.condition != SkillCondition.Always)
            RemoveTeamSummons(s.requiredSkill);

        if (s.switchToPhase != BossPhase.Any && s.switchToPhase != phase)
        {
            phase = s.switchToPhase;
            Debug.Log($"<color=magenta>[{CharacterName}] 형태 변화! ({phase})</color>");
            PhaseChanged?.Invoke(this, phase);
        }

        if (s.counterStance)
        {
            counterSkill = s;
            Debug.Log($"[{CharacterName}] 카운터 자세… 공격하면 반격당한다!");
        }

        if (s.healIfNotHit)
        {
            restSkill = s;
            hitSinceRest = false;
        }

        if (s.chargeTurns > 0)
        {
            chargingSkill = s;
            chargeTurnsLeft = s.chargeTurns;
            chargeDamageTaken = 0f;
            Debug.Log($"[{CharacterName}] 힘을 축적하기 시작했다 ({s.chargeTurns}턴)");
            return;
        }

        if (s.selfDefeatAfterTurns > 0) selfDefeatTurns = s.selfDefeatAfterTurns + 1;

        if (IsSummonSkill(s))
        {
            int alive = AliveFrom(s).Count();
            int count = Mathf.Max(1, s.summonCount);
            if (s.summonMaxCount > 0) count = Mathf.Min(count, s.summonMaxCount - alive);
            for (int i = 0; i < count; i++) AddSummon(s.summonData, s, false);
        }

        // 카운터 자세는 공격받을 때 데미지가 나감
        bool attacks = !s.counterStance && (s.damagePercent > 0f || s.instantKill);
        if (attacks)
        {
            bm.EnemySkillAttack(this, s);
        }
        else
        {
            foreach (var st in s.statusEffects ?? Array.Empty<StatusApply>())
            {
                if (s.healIfNotHit && st.target == StatusTarget.Self) continue; // 휴식 회복은 다음 턴에
                if (s.counterStance && st.target == StatusTarget.Player) continue; // 반격 시 적용
                ApplyStatusFromSelf(st);
            }
        }
    }

    private void AddSummon(CharacterStatsSO data, BossSkillSO source, bool isMinion)
    {
        var s = new Summon
        {
            name = data ? data.characterName : (source ? source.skillName : "소환물"),
            data = data,
            source = source,
            maxHp = data ? data.maxHp : 1f,
            hp = data ? data.maxHp : 1f,
            defense = data ? data.defensePower : 0f,
            isClone = source != null && source.summonIsClone,
            isMinion = isMinion,
        };
        summons.Add(s);
        Debug.Log($"<color=cyan>[{CharacterName}] {s.name} 소환 (HP {s.hp})</color>");
        SummonsChanged?.Invoke(this);
    }

    public int AliveMinionCount => summons.Count(s => s.isMinion && s.IsAlive);
    public int TotalMinionCount => Boss ? Boss.companions.Count(c => c != null && c is not BossDataSO) : 0;
    public int AliveCountFrom(BossSkillSO source) => AliveFrom(source).Count();
}
