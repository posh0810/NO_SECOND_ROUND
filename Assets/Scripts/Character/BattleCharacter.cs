using UnityEngine;
using UnityEngine.Serialization;

public abstract class BattleCharacter : MonoBehaviour
{
    [Header("=== Stats Data ===")]
    [FormerlySerializedAs("enemyStatsData")]
    [SerializeField] protected CharacterStatsSO statsData;

    [SerializeField] protected float currentHp;

    public float MaxHp => statsData != null ? statsData.maxHp : 100f;
    public float CurrentHp => currentHp;
    public float AttackPower => statsData != null ? statsData.attackPower : 20f;
    public float DefensePower => statsData != null ? statsData.defensePower : 0f;
    public string CharacterName => statsData != null ? statsData.characterName : "Unknown";

    public virtual void Init()
    {
        currentHp = MaxHp;
    }

    public virtual void TakeDamage(float amount)
    {
        currentHp = Mathf.Max(0f, currentHp - amount);
        Debug.Log($"{CharacterName}이(가) {amount:F1} 피해를 입음 (남은 HP: {currentHp:F1}/{MaxHp})");
    }

    public void Heal(float amount)
    {
        currentHp = Mathf.Min(MaxHp, currentHp + amount);
    }
}
