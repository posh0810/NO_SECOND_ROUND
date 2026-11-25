using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

// 씬을 넘어 유지되는 게임 진행 관리 (라운드, 노드 기록, 플레이어 런 데이터, 보상)
public class GameManager : MonoBehaviour
{
    public static GameManager Instance;

    public int roundNumber = 1;
    public CharacterStatsSO pendingEnemy;

    [Header("Node Runtime Data")]
    [Tooltip("지나온 노드의 nodeIndex 기록 (0 = 시작 노드)")]
    public List<int> nodeHistory = new List<int>();
    [Tooltip("이번 라운드의 랜덤 노드 배치 (메인 씬에 다시 들어와도 유지)")]
    public List<NodeData> randomNodeLayout = new List<NodeData>();

    [Header("Player Run Data")]
    public PlayerRunData run = new PlayerRunData();

    // UI 갱신용 이벤트
    public event Action RunDataChanged;
    public event Action<int> GoldChanged;
    public event Action<int> LevelChanged;

    public static GameBalance Balance => GameBalance.Instance;

    // 씬에 GameManager가 없을 때(전투 씬 단독 실행 등) 자동 생성
    public static GameManager Ensure()
    {
        if (Instance != null) return Instance;
        var go = new GameObject("GameManager (Auto)");
        return go.AddComponent<GameManager>();
    }

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
            NewRun();
        }
        else
        {
            Destroy(gameObject);
        }
    }

    // ───────── 런 ─────────

    // 새 게임 시작: 라운드 1, 체력/골드/가방/카드 초기화
    public void NewRun()
    {
        roundNumber = 1;
        pendingEnemy = null;
        ClearNodeHistory();
        randomNodeLayout.Clear();

        run = new PlayerRunData
        {
            currentHp = -1f,
            gold = 0,
            level = Balance.startLevel,
        };
        run.inventory.Init(Balance.inventorySlots);
        run.ownedCardTypes.AddRange(Balance.startingCardTypes);
        run.inventory.Changed += NotifyRunChanged;
        NotifyRunChanged();
    }

    public void NextRound()
    {
        roundNumber++;
        ClearNodeHistory();
        randomNodeLayout.Clear();
        Debug.Log("Round: " + roundNumber);
    }

    public void ClearNodeHistory()
    {
        nodeHistory.Clear();
        nodeHistory.Add(0); // 시작 노드 인덱스 추가
    }

    public int CurrentNodeIndex => nodeHistory.Count > 0 ? nodeHistory[^1] : 0;

    private void NotifyRunChanged() => RunDataChanged?.Invoke();

    // ───────── 플레이어 능력치 ─────────

    private CharacterStatsSO BaseStats => Balance.playerBaseStats;

    public float EquipStat(ItemData item, Func<ItemData, float> stat)
    {
        if (item == null) return 0f;
        int lv = run.EquipUpgradeLevel(item);
        return stat(item) * (1f + lv * Balance.equipUpgradeStatBonus);
    }

    public float PlayerMaxHp => (BaseStats ? BaseStats.maxHp : 100f)
        + EquipStat(run.weapon, i => i.maxHpBonus) + EquipStat(run.armor, i => i.maxHpBonus);
    public float PlayerAttack => (BaseStats ? BaseStats.attackPower : 20f)
        + EquipStat(run.weapon, i => i.attackBonus) + EquipStat(run.armor, i => i.attackBonus);
    public float PlayerDefense => (BaseStats ? BaseStats.defensePower : 10f)
        + EquipStat(run.weapon, i => i.defenseBonus) + EquipStat(run.armor, i => i.defenseBonus);

    public float PlayerCurrentHp
    {
        get => run.currentHp < 0f ? PlayerMaxHp : Mathf.Min(run.currentHp, PlayerMaxHp);
        set { run.currentHp = Mathf.Clamp(value, 0f, PlayerMaxHp); NotifyRunChanged(); }
    }

    public void HealPlayerPercent(float percent)
    {
        PlayerCurrentHp = PlayerCurrentHp + PlayerMaxHp * percent;
        Debug.Log($"<color=green>플레이어 체력 {percent * 100f:F0}% 회복 → {PlayerCurrentHp:F0}/{PlayerMaxHp:F0}</color>");
    }

    // ───────── 골드 / 레벨 ─────────

    public void AddGold(int amount)
    {
        run.gold = Mathf.Max(0, run.gold + amount);
        GoldChanged?.Invoke(run.gold);
        NotifyRunChanged();
    }

    public bool TrySpendGold(int amount)
    {
        if (run.gold < amount) return false;
        AddGold(-amount);
        return true;
    }

    public void AddLevel(int amount)
    {
        run.level = Mathf.Clamp(run.level + amount, 1, Balance.maxLevel);
        LevelChanged?.Invoke(run.level);
        NotifyRunChanged();
    }

    public bool IsMaxLevel => run.level >= Balance.maxLevel;
    // 메인 인터페이스 레벨 표시용: "Lv.7" / "Lv.15(Max)"
    public string LevelText => IsMaxLevel ? $"Lv.{run.level}(Max)" : $"Lv.{run.level}";

    // ───────── 장비 / 카드 ─────────

    public void Equip(ItemData item)
    {
        if (item == null || !item.IsEquipment) return;
        float hpBefore = PlayerMaxHp;
        if (item.itemType == ItemType.Weapon) run.weapon = item; else run.armor = item;
        // 최대 체력이 늘면 늘어난 만큼 현재 체력도 증가
        if (run.currentHp >= 0f) run.currentHp += Mathf.Max(0f, PlayerMaxHp - hpBefore);
        Debug.Log($"장비 착용: {item.itemName}");
        NotifyRunChanged();
    }

    public bool OwnsCardType(CardType type) => run.ownedCardTypes.Contains(type);

    public void UnlockCardType(CardType type)
    {
        if (OwnsCardType(type)) return;
        run.ownedCardTypes.Add(type);
        Debug.Log($"<color=cyan>{type} 카드 해금</color>");
        NotifyRunChanged();
    }

    public bool IsUltimateUnlocked(CardType type) => run.unlockedUltimates.Contains(type);

    public void UnlockUltimate(CardType type)
    {
        if (IsUltimateUnlocked(type)) return;
        run.unlockedUltimates.Add(type);
        NotifyRunChanged();
    }

    // ───────── 전투 ─────────

    public void StartBattle(CharacterStatsSO enemy)
    {
        pendingEnemy = enemy;
        SceneManager.LoadScene(Balance.battleScene);
    }

    // 전투 승리 처리: 보상 지급, 체력 저장, 보스면 다음 라운드
    public BattleReward OnBattleWon(CharacterStatsSO enemy, float playerHpLeft)
    {
        PlayerCurrentHp = playerHpLeft;
        var reward = new BattleReward();

        if (enemy is BossDataSO boss)
        {
            reward.gold = boss.goldReward;
            reward.enhanceStones = boss.enhanceStoneReward;
            reward.levels = boss.levelReward;
            reward.isBoss = true;
            reward.gameCleared = boss.isFinalBoss;
            run.bossesDefeated++;
        }
        else
        {
            reward.gold = Balance.mobGold;
            reward.feathers = Balance.mobFeather;
        }

        if (reward.gold > 0) AddGold(reward.gold);
        if (reward.levels > 0) AddLevel(reward.levels);
        if (reward.enhanceStones > 0 && Balance.enhanceStone) run.inventory.Add(Balance.enhanceStone, reward.enhanceStones);
        if (reward.feathers > 0 && Balance.mysticFeather) run.inventory.Add(Balance.mysticFeather, reward.feathers);

        Debug.Log($"<color=yellow>전투 보상: 골드 {reward.gold}, 강화의 돌 {reward.enhanceStones}, 신비한 깃털 {reward.feathers}, 레벨 +{reward.levels}</color>");

        if (reward.isBoss && !reward.gameCleared) NextRound();
        return reward;
    }

    // 전투 패배 / 포기: 새 판 시작 후 메인으로
    public void OnBattleLost()
    {
        Debug.Log("<color=red>패배 — 새 판을 시작합니다.</color>");
        NewRun();
    }

    public void GiveUp()
    {
        OnBattleLost();
        SceneManager.LoadScene(Balance.mainScene);
    }

    public void ReturnToMain() => SceneManager.LoadScene(Balance.mainScene);

    public void OnGameCleared()
    {
        Debug.Log("<color=magenta>게임 클리어!</color>");
        string scene = string.IsNullOrEmpty(Balance.endingScene) ? Balance.titleScene : Balance.endingScene;
        NewRun();
        SceneManager.LoadScene(scene);
    }
}

[Serializable]
public class BattleReward
{
    public int gold;
    public int enhanceStones;
    public int feathers;
    public int levels;
    public bool isBoss;
    public bool gameCleared;
}
