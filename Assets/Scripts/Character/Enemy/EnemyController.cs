using UnityEngine;

public enum EnemyType { Boss, Jobmob }

public class EnemyController : BattleCharacter
{
    [SerializeField] private EnemyType enemyType = EnemyType.Boss;

    public bool IsStunned { get; private set; }
    public bool IsBoss => enemyType == EnemyType.Boss;

    public void OverrideStats(CharacterStatsSO data)
    {
        if (data != null)
            statsData = data;
    }

    [Header("=== 상태이상 ===")]
    [SerializeField] private float defenseDownPercent = 0f;
    [SerializeField] private int defenseDownTurns = 0;
    [SerializeField] private float bleedDamage = 0f;
    [SerializeField] private int bleedTurns = 0;

    public override void Init()
    {
        base.Init();
        IsStunned = false;
        defenseDownPercent = 0f; defenseDownTurns = 0;
        bleedDamage = 0f; bleedTurns = 0;
    }

    // 방어력 감소·무시 적용 후 실효 방어력
    public float EffectiveDefense(float ignorePercent)
        => DefensePower * (1f - defenseDownPercent) * (1f - Mathf.Clamp01(ignorePercent));

    // 방어력 적용 데미지: damage × 100 / (100 + 방어력)
    public float ApplyDefense(float damage, float ignorePercent)
        => damage * 100f / (100f + Mathf.Max(0f, EffectiveDefense(ignorePercent)));

    public void ApplyDefenseDown(float percent, int turns)
    {
        defenseDownPercent = Mathf.Max(defenseDownPercent, percent);
        defenseDownTurns = Mathf.Max(defenseDownTurns, turns);
        Debug.Log($"<color=orange>{CharacterName} 방어력 -{percent * 100f:F0}% ({turns}턴)</color>");
    }

    public void ApplyBleed(float damagePerTurn, int turns)
    {
        bleedDamage = Mathf.Max(bleedDamage, damagePerTurn);
        bleedTurns = Mathf.Max(bleedTurns, turns);
        Debug.Log($"<color=red>{CharacterName} 출혈! ({damagePerTurn:F1} × {turns}턴)</color>");
    }

    // 상대 턴 시작 시 호출 — 출혈 데미지
    public void TickBleed()
    {
        if (bleedTurns <= 0) return;
        Debug.Log($"<color=red>{CharacterName} 출혈 피해</color>");
        TakeDamage(bleedDamage);
        if (--bleedTurns <= 0) bleedDamage = 0f;
    }

    // 플레이어 턴 종료 시 호출 — 방어력 감소 남은 턴 감소
    public void TickDebuffs()
    {
        if (defenseDownTurns > 0 && --defenseDownTurns <= 0) defenseDownPercent = 0f;
    }

    public void Stun() => IsStunned = true;
    public void ClearStun() => IsStunned = false;
}
