using UnityEngine;

public class PlayerBattleStat : MonoBehaviour
{
    [Header("=== 스탯 데이터 (ScriptableObject) ===")]
    [SerializeField] private CharacterStatsSO statsData;

    [Header("=== 런타임 변수 ===")]
    private float currentHp;
    private float shield = 0f;

    [Header("=== 자원 ===")]
    public int maxAp = 3;
    public int currentAp = 3;
    public int maxSp = 5;
    public int currentSp = 0;

    [Header("=== 버프 및 상태 이상 ===")]
    public bool isGuarding = false;
    public bool isEvasion = false;
    public bool isCounter = false;
    public bool hasStraightBuff = false;

    public float MaxHp => statsData != null ? statsData.maxHp : 100f;
    public float CurrentHp => currentHp;
    public float AttackPower => statsData != null ? statsData.attackPower : 20f;
    public float DefensePower => statsData != null ? statsData.defensePower : 10f;
    public float Shield => shield;

    public void Init()
    {
        currentHp = statsData.maxHp;
        currentAp = maxAp;
        currentSp = 0;
        ResetTurnBuffs();
        shield = 0f;
    }


    public void ResetTurnBuffs()
    {
        isGuarding = false;
        isEvasion = false;
        isCounter = false;
    }

    public void ResetEndOfTurnBuffs()
    {
        hasStraightBuff = false;
    }

    public void AddShield(float amount)
    {
        shield += amount;
    }

    public void Heal(float amount)
    {
        currentHp = Mathf.Min(MaxHp, currentHp + amount);
    }

    public void AddSp(int amount)
    {
        currentSp = Mathf.Min(maxSp, currentSp + amount);
        if (currentSp >= maxSp)
        {
            Debug.Log("<color=magenta>★ SP 5 도달! 궁극기 카드 지급 대기 ★</color>");
        }
    }

    public void TakeDamage(float rawDamage, bool isBoss, BattleManager battleManager)
    {
        if (isEvasion && Random.value < 0.90f)
        {
            Debug.Log("<color=green>플레이어가 공격을 회피했습니다!</color>");
            return;
        }

        if (isCounter)
        {
            float reflectRate = isBoss ? 0.50f : 0.80f;
            float reflectDamage = rawDamage * reflectRate;
            //battleManager.DamageBoss(reflectDamage);
            Debug.Log($"<color=yellow>카운터 발동! {reflectDamage:F1} 반사!</color>");
        }

        float finalDamage = isGuarding ? rawDamage * 0.20f : rawDamage;

        if (shield > 0)
        {
            if (shield >= finalDamage)
            {
                shield -= finalDamage;
                finalDamage = 0;
            }
            else
            {
                finalDamage -= shield;
                shield = 0;
            }
        }

        currentHp -= finalDamage;
        Debug.Log($"<color=red>플레이어 피격! {finalDamage:F1} 피해 (남은 HP: {currentHp:F1}/{MaxHp})</color>");
    }
}
