using System.Collections;
using UnityEngine;

public enum BattleState { PlayerTurn, EnemyTurn, WaveEnd, Victory, Defeat }

public class BattleManager : MonoBehaviour
{
    [Header("=== References ===")]
    [SerializeField] private PlayerBattleStat player;
    [SerializeField] private EnemyController enemy;

    [Header("=== Battle Settings ===")]
    [SerializeField] private float evasionValue = 0.05f;

    [Header("=== Battle State ===")]
    public BattleState currentState;
    public int currentWave = 1;

    [Header("=== Boss Stats ===")]
    [SerializeField] private float bossMaxHp = 200f;
    private float bossHp;
    [SerializeField] private float bossAtk = 15f;
    private bool isBossStunned = false;

    public float BossHp => bossHp;

    private void Start()
    {
        bossHp = bossMaxHp;
        player.Init();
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

        // 카드 스스로가 자신의 효과를 실행하도록 위임 (OCP)
        //card.Use(this, player);
        //TODO : 카드 사용 시 카드 효과를 실행하는 로직을 구현해야 함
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
        StartCoroutine(EnemyTurnRoutine());
    }

    private IEnumerator EnemyTurnRoutine()
    {
        // 1. 보스 턴
        currentState = BattleState.EnemyTurn;
        yield return new WaitForSeconds(0.5f);

        if (isBossStunned)
        {
            Debug.Log("<color=yellow>보스 기절! 턴 스킵</color>");
            isBossStunned = false;
        }
        else
        {
            Debug.Log($"보스 공격! 데미지: {bossAtk}");
            player.TakeDamage(bossAtk, isBoss: true, this);
        }

        yield return new WaitForSeconds(0.5f);

        // 2. 잡몹 턴
        currentState = BattleState.EnemyTurn;
        float minionDmg = 8f;
        Debug.Log($"잡몹 공격! 데미지: {minionDmg}");
        player.TakeDamage(minionDmg, isBoss: false, this);

        yield return new WaitForSeconds(0.5f);

        // 3. 웨이브 정산
        currentState = BattleState.WaveEnd;
        currentWave++;

        if (bossHp <= 0)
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

    public void DamageBoss(float amount)
    {
        bossHp -= amount;
        Debug.Log($"보스가 {amount:F1} 피해를 입음 (보스 남은 HP: {bossHp:F1})");
    }

    public void StunBoss()
    {
        isBossStunned = true;
    }
}