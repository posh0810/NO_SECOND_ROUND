using UnityEngine;

public enum EnemyType { Boss, Jobmob }

public class EnemyController : MonoBehaviour
{
    [SerializeField] private CharacterStatsSO enemyStatsData;

    private float currentHp;
    public bool isStunned = false;

    public float MaxHp => enemyStatsData != null ? enemyStatsData.maxHp : 100f;
    public float CurrentHp => currentHp;
    public float AttackPower => enemyStatsData != null ? enemyStatsData.attackPower : 15f;
    public string EnemyName => enemyStatsData != null ? enemyStatsData.characterName : "Enemy";

    public void Init()
    {
        if (enemyStatsData != null)
        {
            currentHp = enemyStatsData.maxHp;
        }
        isStunned = false;
    }

    public void TakeDamage(float amount)
    {
        currentHp -= amount;
        Debug.Log($"{EnemyName}이(가) {amount:F1} 피해를 입음 (남은 HP: {currentHp:F1}/{MaxHp})");
    }
}
