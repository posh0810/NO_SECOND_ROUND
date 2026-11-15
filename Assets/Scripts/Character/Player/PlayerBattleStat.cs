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

    private float shield = 0f;
    public float Shield => shield;

    public override void Init()
    {
        base.Init();
        currentAp = maxAp;
        currentSp = 0;
        shield = 0f;
        ResetTurnBuffs();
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
        if (isEvasion && Random.value < 0.90f)
        {
            Debug.Log("<color=green>플레이어가 공격을 회피했습니다!</color>");
            return;
        }

        if (isCounter)
        {
            float reflectRate = isBoss ? 0.50f : 0.80f;
            float reflectDamage = rawDamage * reflectRate;
            Debug.Log($"<color=yellow>카운터 발동! {reflectDamage:F1} 반사!</color>");
        }

        float finalDamage = isGuarding ? rawDamage * 0.20f : rawDamage;

        if (shield > 0)
        {
            if (shield >= finalDamage) { shield -= finalDamage; finalDamage = 0; }
            else { finalDamage -= shield; shield = 0; }
        }

        currentHp = Mathf.Max(0f, currentHp - finalDamage);
        Debug.Log($"<color=red>플레이어 피격! {finalDamage:F1} 피해 (남은 HP: {currentHp:F1}/{MaxHp})</color>");
    }
}
