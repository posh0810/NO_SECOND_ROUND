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

    public override void Init()
    {
        base.Init();
        IsStunned = false;
    }

    public void Stun() => IsStunned = true;
    public void ClearStun() => IsStunned = false;
}
