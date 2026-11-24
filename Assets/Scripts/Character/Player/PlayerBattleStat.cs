using System.Collections.Generic;
using UnityEngine;

public class PlayerBattleStat : BattleCharacter
{
    [Header("=== 자원 ===")]
    public int maxAp = 3;
    public int currentAp = 3;
    public int maxSp = 5;
    public int currentSp = 0;

    [Header("=== 턴 중 버프 상태 ===")]
    public bool isGuarding = false;
    public bool isEvasion = false;
    public bool isCounter = false;
    public bool hasStraightBuff = false;

    [Header("=== 회피 (궁극기) ===")]
    public float evasionChance = 0f;
    public float counterAttackPercent = 0f;

    [Header("=== 모션 ===")]
    [SerializeField] private PlayerAnimator playerAnimator;
    public PlayerAnimator Anim => playerAnimator;

    [Header("=== 런타임 ===")]
    [Tooltip("스턴/감전으로 다음 턴을 건너뜀")]
    public bool skipNextTurn = false;

    private float shield = 0f;
    public float Shield => shield;

    public bool IsUltimateReady => currentSp >= maxSp;

    // 능력치: GameManager 런 데이터(장비 포함)가 있으면 그것을 사용
    private GameManager GM => GameManager.Instance;
    public override float MaxHp => GM ? GM.PlayerMaxHp : base.MaxHp;
    public override float AttackPower => GM ? GM.PlayerAttack : base.AttackPower;
    public override float DefensePower => GM ? GM.PlayerDefense : base.DefensePower;

    // 스킬별 데미지 강화 버프 (남은 턴 수 포함)
    private class SkillBuff { public float bonus; public int turnsLeft; }
    private readonly Dictionary<CardSkill, SkillBuff> skillBuffs = new();

    public void AddSkillBuff(CardSkill skill, float bonus, int turns)
    {
        if (skill == CardSkill.None) return;
        if (skillBuffs.TryGetValue(skill, out var b))
        {
            b.bonus = Mathf.Max(b.bonus, bonus);
            b.turnsLeft = Mathf.Max(b.turnsLeft, turns);
        }
        else skillBuffs[skill] = new SkillBuff { bonus = bonus, turnsLeft = turns };
        Debug.Log($"<color=orange>{skill} 데미지 +{bonus * 100f:F0}% ({turns}턴)</color>");
    }

    public float GetSkillBonus(CardSkill skill)
        => skill != CardSkill.None && skillBuffs.TryGetValue(skill, out var b) ? b.bonus : 0f;

    // 플레이어 턴 종료 시 호출 — 버프 남은 턴 감소
    public void TickSkillBuffs()
    {
        var expired = new List<CardSkill>();
        foreach (var kv in skillBuffs)
            if (--kv.Value.turnsLeft <= 0) expired.Add(kv.Key);
        foreach (var k in expired) skillBuffs.Remove(k);
    }

    public void SetEvasion(float chance, float counterPercent)
    {
        isEvasion = true;
        evasionChance = chance;
        counterAttackPercent = counterPercent;
        Debug.Log($"<color=green>회피 상태 ({chance * 100f:F0}%)</color>");
    }

    public void SetCounter()
    {
        isCounter = true;
        Debug.Log("<color=yellow>카운터 상태</color>");
    }

    public override void Init()
    {
        base.Init();
        // 런 데이터의 현재 체력 이어받기
        if (GM) SetHp(GM.PlayerCurrentHp);
        currentAp = maxAp;
        currentSp = 0;
        shield = 0f;
        skipNextTurn = false;
        skillBuffs.Clear();
        ResetTurnBuffs();
    }

    // 플레이어 턴 시작 시 — 방어/회피/카운터는 1턴이 지나면 해제
    public void ResetTurnBuffs()
    {
        isGuarding = false;
        isEvasion = false;
        evasionChance = 0f;
        counterAttackPercent = 0f;
        isCounter = false;
    }

    public void ResetEndOfTurnBuffs()
    {
        hasStraightBuff = false;
    }

    public void AddShield(float amount) => shield += amount;

    public void AddSp(int amount)
    {
        currentSp = Mathf.Clamp(currentSp + amount, 0, maxSp);
        if (amount > 0 && currentSp >= maxSp)
            Debug.Log("<color=magenta>SP 5 충전! 궁극기 카드 사용 가능 상태</color>");
    }

    public void RestoreAp(int amount) => currentAp = Mathf.Clamp(currentAp + amount, 0, maxAp);

    // 회복 (적 특성 '이명'의 회복 감소 적용)
    public override void Heal(float amount)
    {
        float reduce = BattleManager.Instance ? BattleManager.Instance.PlayerHealReduction : 0f;
        base.Heal(amount * (1f - Mathf.Clamp01(reduce)));
    }

    // 상태이상 적용 (즉시형 포함). 걸렸으면 true
    public bool ApplyStatus(StatusApply s)
    {
        var bal = GameBalance.Instance;
        switch (s.type)
        {
            case StatusEffectType.Heal:
                Heal(MaxHp * s.value);
                Debug.Log($"<color=green>플레이어 체력 {s.value * 100f:F0}% 회복</color>");
                return true;
            case StatusEffectType.Cleanse:
                statuses.ClearDebuffs();
                skipNextTurn = false;
                Debug.Log("<color=green>플레이어 디버프 모두 해제</color>");
                return true;
            case StatusEffectType.HpDamage:
                TakeDamage(MaxHp * s.value);
                return true;
        }

        float value = s.value;
        int turns = s.turns;
        if (value <= 0f)
        {
            value = s.type switch
            {
                StatusEffectType.Burn => bal.defaultBurnPercent,
                StatusEffectType.Bleed => bal.defaultBleedPercent,
                StatusEffectType.AccuracyDown => bal.defaultAccuracyDown,
                StatusEffectType.DamageTakenUp => bal.defaultDamageTakenUp,
                _ => value,
            };
        }
        if (s.type == StatusEffectType.Bleed && turns <= 1) turns = bal.defaultBleedTurns;
        // 감전은 문서상 중첩 가능
        bool stack = s.stackable || s.type == StatusEffectType.Shock;

        // 스턴 value 0 = 즉시 기절(다음 턴 스킵), value > 0 = 피격 시 확률 기절 디버프
        if (s.type == StatusEffectType.Stun && value <= 0f)
        {
            if (statuses.IsImmune(StatusEffectType.Stun)) return false;
            skipNextTurn = true;
            Debug.Log("<color=cyan>플레이어 기절! 다음 턴을 건너뜁니다.</color>");
            return true;
        }

        bool added = statuses.Add(s.type, turns, value, stack);
        if (added) Debug.Log($"<color=red>플레이어 {s.type.ToKorean()} ({(turns > 0 ? turns + "턴" : "영구")})</color>");
        return added;
    }

    // 적 공격 1회를 받음. 반환: 실제로 맞았는지
    public bool TakeEnemyHit(EnemyController attacker, float rawDamage, float ignoreDefense, bool instantKill, BattleManager bm)
    {
        // 즉사기는 회피 불가
        if (instantKill)
        {
            Debug.Log("<color=red>즉사 공격! 플레이어 쓰러짐</color>");
            Kill();
            if (playerAnimator) playerAnimator.Play(PlayerAnim.Hit);
            return true;
        }

        // 회피 (낙뢰 표식이 있으면 회피 불가)
        if (isEvasion && !statuses.Has(StatusEffectType.LightningMark) && Random.value < evasionChance)
        {
            isEvasion = false; // 회피 후 사라짐
            Debug.Log("<color=green>플레이어가 공격을 회피했습니다!</color>");
            if (counterAttackPercent > 0f && attacker)
            {
                float counter = rawDamage * counterAttackPercent;
                Debug.Log($"<color=yellow>회피 반격 하이킥! {counter:F1}</color>");
                bm.DamageEnemy(attacker, counter, 0f, false);
                if (playerAnimator) playerAnimator.PlaySequence(PlayerAnim.Dodge, PlayerAnim.HighKick);
            }
            else if (playerAnimator) playerAnimator.Play(PlayerAnim.Dodge);
            return false;
        }

        float dmg = ApplyDefense(rawDamage, ignoreDefense);
        dmg *= 1f + statuses.Sum(StatusEffectType.DamageTakenUp);

        // 카운터: 받은 피해의 80% (보스 50%) 반사, 피격 후 해제
        if (isCounter && attacker)
        {
            isCounter = false;
            float rate = attacker.IsBoss ? GameBalance.Instance.counterReflectBoss : GameBalance.Instance.counterReflect;
            float reflect = dmg * rate;
            Debug.Log($"<color=yellow>카운터 발동! {reflect:F1} 반사!</color>");
            bm.DamageEnemy(attacker, reflect, 0f, true);
        }

        if (isGuarding)
        {
            dmg *= 1f - GameBalance.Instance.guardDamageReduction;
            isGuarding = false; // 방어 상태는 피격 후 해제
            Debug.Log("<color=cyan>방어로 피해 감소 (방어 해제)</color>");
            if (playerAnimator) playerAnimator.Play(PlayerAnim.Defense);
        }
        else if (playerAnimator) playerAnimator.Play(PlayerAnim.Hit);

        if (shield > 0)
        {
            if (shield >= dmg) { shield -= dmg; dmg = 0; }
            else { dmg -= shield; shield = 0; }
        }

        TakeDamage(dmg);

        // 스턴 디버프 상태에서 맞으면 확률적으로 기절
        if (statuses.Has(StatusEffectType.Stun) && Random.value < statuses.Max(StatusEffectType.Stun))
        {
            skipNextTurn = true;
            Debug.Log("<color=cyan>스턴 발동! 얼어붙어 다음 턴을 건너뜁니다.</color>");
        }
        return true;
    }

    // 이전 버전 호환용 (적 없이 피해만 받을 때)
    public void TakeDamage(float rawDamage, bool isBoss, BattleManager battleManager)
        => TakeEnemyHit(null, rawDamage, 0f, false, battleManager);

    // 플레이어 턴 종료 시 — 화상/출혈 지속 데미지 후 상태이상 턴 감소
    public void EndTurnTick()
    {
        foreach (var s in new List<ActiveStatus>(statuses.All))
        {
            if (s.type == StatusEffectType.Burn)
            {
                Debug.Log("<color=orange>화상 피해</color>");
                TakeDamage(MaxHp * s.value);
            }
            else if (s.type == StatusEffectType.Bleed)
            {
                Debug.Log("<color=red>출혈 피해</color>");
                TakeDamage(MaxHp * s.value);
            }
        }
        statuses.Tick();
        TickSkillBuffs();
    }
}
