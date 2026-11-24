using System;
using UnityEngine;
using UnityEngine.Serialization;

public abstract class BattleCharacter : MonoBehaviour
{
    [Header("=== Stats Data ===")]
    [FormerlySerializedAs("enemyStatsData")]
    [SerializeField] protected CharacterStatsSO statsData;

    [SerializeField] protected float currentHp;

    [Header("=== 상태이상 ===")]
    [SerializeField] protected StatusHolder statuses = new();

    // UI 갱신용
    public event Action<BattleCharacter> HpChanged;
    public event Action<BattleCharacter, float> Damaged;

    public CharacterStatsSO StatsData => statsData;
    public StatusHolder Statuses => statuses;

    public virtual float MaxHp => statsData != null ? statsData.maxHp : 100f;
    public float CurrentHp => currentHp;
    public float HpRatio => MaxHp > 0f ? currentHp / MaxHp : 0f;
    public bool IsDead => currentHp <= 0f;
    public virtual float AttackPower => statsData != null ? statsData.attackPower : 20f;
    public virtual float DefensePower => statsData != null ? statsData.defensePower : 0f;
    public string CharacterName => statsData != null ? statsData.characterName : "Unknown";

    public virtual void Init()
    {
        currentHp = MaxHp;
        statuses.Clear();
        RaiseHpChanged();
    }

    // 방어력 감소·무시 적용 후 실효 방어력
    public float EffectiveDefense(float ignorePercent)
    {
        float down = Mathf.Clamp01(statuses.Sum(StatusEffectType.DefenseDown));
        return DefensePower * (1f - down) * (1f - Mathf.Clamp01(ignorePercent));
    }

    // 방어력 적용 데미지: damage × 100 / (100 + 방어력)
    public float ApplyDefense(float damage, float ignorePercent)
        => damage * 100f / (100f + Mathf.Max(0f, EffectiveDefense(ignorePercent)));

    public virtual void TakeDamage(float amount)
    {
        if (amount <= 0f) return;
        currentHp = Mathf.Max(0f, currentHp - amount);
        Debug.Log($"{CharacterName}이(가) {amount:F1} 피해를 입음 (남은 HP: {currentHp:F1}/{MaxHp})");
        Damaged?.Invoke(this, amount);
        RaiseHpChanged();
    }

    public virtual void Heal(float amount)
    {
        if (amount <= 0f || IsDead) return;
        currentHp = Mathf.Min(MaxHp, currentHp + amount);
        RaiseHpChanged();
    }

    public void Kill()
    {
        currentHp = 0f;
        RaiseHpChanged();
    }

    protected void SetHp(float hp)
    {
        currentHp = Mathf.Clamp(hp, 0f, MaxHp);
        RaiseHpChanged();
    }

    protected void RaiseHpChanged() => HpChanged?.Invoke(this);
}
