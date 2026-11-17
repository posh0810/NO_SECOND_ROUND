using System.Collections;
using UnityEngine;

public enum BattleState { PlayerTurn, EnemyTurn, WaveEnd, Victory, Defeat }

public class BattleManager : MonoBehaviour
{
    public static BattleManager Instance { get; private set; }

    private void Awake()
    {
        if (Instance != null) { Destroy(gameObject); return; }
        Instance = this;
    }

    [Header("=== References ===")]
    [SerializeField] private PlayerBattleStat player;
    [SerializeField] private EnemyController enemy;

    [Header("=== Battle Settings ===")]
    [SerializeField] private float baseHitRate = 0.95f;

    [Header("=== Battle State ===")]
    public BattleState currentState;
    public int currentWave = 1;

    public float BossHp => enemy.CurrentHp;

    private bool RollHit() => Random.value <= baseHitRate;

    private void Start()
    {
        if (GameManager.Instance?.pendingEnemy != null)
        {
            enemy.OverrideStats(GameManager.Instance.pendingEnemy);
            GameManager.Instance.pendingEnemy = null;
        }
        enemy.Init();
        player.Init();
        CardHandManager.Instance?.InitDeck();
        StartPlayerTurn();
    }

    public void StartPlayerTurn()
    {
        currentState = BattleState.PlayerTurn;
        player.currentAp = player.maxAp;
        player.ResetTurnBuffs();
        Debug.Log($"<color=cyan>[웨이브 {currentWave}] 플레이어 턴 시작</color>");
    }

    // 외부 UI나 시스템에서 카드를 쓸 때 호출
    public bool TryUseCard(CardData card)
    {
        if (currentState != BattleState.PlayerTurn) return false;
        if (player.currentAp < card.apCost)
        {
            Debug.LogWarning("AP 부족!");
            return false;
        }

        player.currentAp -= card.apCost;
        player.AddSp(1);

        card.Use(this, player);
        return true;
    }

    public void DiscardCard()
    {
        player.AddSp(1);
        Debug.Log("카드 버림 (SP +1)");
    }

    public void OnClickEndTurnButton()
    {
        if (currentState != BattleState.PlayerTurn) return;

        player.ResetEndOfTurnBuffs();
        player.TickSkillBuffs();
        enemy.TickDebuffs();
        StartCoroutine(EnemyTurnRoutine());
    }

    private IEnumerator EnemyTurnRoutine()
    {
        // 1. 보스 턴
        currentState = BattleState.EnemyTurn;
        yield return new WaitForSeconds(0.5f);

        enemy.TickBleed();

        if (enemy.CurrentHp <= 0)
        {
            // 출혈로 사망 — 공격 없이 정산으로
        }
        else if (enemy.IsStunned)
        {
            Debug.Log($"<color=yellow>{enemy.CharacterName} 기절! 턴 스킵</color>");
            enemy.ClearStun();
        }
        else if (!RollHit())
        {
            Debug.Log($"<color=grey>{enemy.CharacterName} 공격 빗나감!</color>");
        }
        else
        {
            Debug.Log($"{enemy.CharacterName} 공격! 데미지: {enemy.AttackPower}");
            player.TakeDamage(enemy.AttackPower, isBoss: enemy.IsBoss, this);
        }

        yield return new WaitForSeconds(0.5f);

        // 2. 웨이브 정산
        currentState = BattleState.WaveEnd;
        currentWave++;

        if (enemy.CurrentHp <= 0)
        {
            currentState = BattleState.Victory;
            Debug.Log("<color=green> 승리! </color>");
        }
        else if (player.CurrentHp <= 0)
        {
            currentState = BattleState.Defeat;
            Debug.Log("<color=red> 패배! </color>");
        }
        else
        {
            StartPlayerTurn();
        }
    }

    public void DamageBoss(float amount) => AttackBoss(amount);

    // 보스 공격. 명중 시 true. trueDamage면 방어력 무시
    public bool AttackBoss(float amount, float ignoreDefensePercent = 0f, bool trueDamage = false, bool rollHit = true)
    {
        if (rollHit && !RollHit())
        {
            Debug.Log("<color=grey>플레이어 공격 빗나감!</color>");
            return false;
        }
        float dmg = trueDamage ? amount : enemy.ApplyDefense(amount, ignoreDefensePercent);
        enemy.TakeDamage(dmg);
        return true;
    }

    public void BleedBoss(float damagePerTurn, int turns) => enemy.ApplyBleed(damagePerTurn, turns);
    public void DefenseDownBoss(float percent, int turns) => enemy.ApplyDefenseDown(percent, turns);
    public void StunBoss() => enemy.Stun();
}
