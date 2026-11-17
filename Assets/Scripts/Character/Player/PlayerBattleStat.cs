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

    private float shield = 0f;
    public float Shield => shield;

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

    public override void Init()
    {
        base.Init();
        currentAp = maxAp;
        currentSp = 0;
        shield = 0f;
        skillBuffs.Clear();
        ResetTurnBuffs();
    }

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
        currentSp = Mathf.Min(maxSp, currentSp + amount);
        if (currentSp >= maxSp)
            Debug.Log("<color=magenta>SP 5 충전! 궁극기 카드 사용 가능 상태</color>");
    }

    // 플레이어 전용 TakeDamage: 회피/카운터/가드/실드 로직 포함
    public void TakeDamage(float rawDamage, bool isBoss, BattleManager battleManager)
    {
        if (isEvasion && Random.value < evasionChance)
        {
            Debug.Log("<color=green>플레이어가 공격을 회피했습니다!</color>");
            if (counterAttackPercent > 0f)
            {
                float counter = rawDamage * counterAttackPercent;
                Debug.Log($"<color=yellow>회피 반격 하이킥! {counter:F1}</color>");
                battleManager.AttackBoss(counter, rollHit: false);
            }
            return;
        }

        if (isCounter)
        {
            float reflectRate = isBoss ? 0.50f : 0.80f;
            float reflectDamage = rawDamage * reflectRate;
            Debug.Log($"<color=yellow>카운터 발동! {reflectDamage:F1} 반사!</color>");
        }

        float finalDamage = isGuarding ? rawDamage * 0.20f : rawDamage;
        if (isGuarding)
        {
            isGuarding = false; // 방어 상태는 피격 후 해제
            Debug.Log("<color=cyan>방어로 피해 80% 감소 (방어 해제)</color>");
        }

        if (shield > 0)
        {
            if (shield >= finalDamage) { shield -= finalDamage; finalDamage = 0; }
            else { finalDamage -= shield; shield = 0; }
        }

        currentHp = Mathf.Max(0f, currentHp - finalDamage);
        Debug.Log($"<color=red>플레이어 피격! {finalDamage:F1} 피해 (남은 HP: {currentHp:F1}/{MaxHp})</color>");
    }
}
