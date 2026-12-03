using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;

public enum BattleState { PlayerTurn, EnemyTurn, WaveEnd, Victory, Defeat, Action }

public class BattleManager : MonoBehaviour
{
    public static BattleManager Instance { get; private set; }

    private void Awake()
    {
        if (Instance != null) { Destroy(gameObject); return; }
        Instance = this;
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    [Header("=== References ===")]
    [SerializeField] private PlayerBattleStat player;
    [SerializeField] private EnemyController enemy;

    [Header("=== Battle Settings ===")]
    [SerializeField] private float baseHitRate = 0.95f;
    [SerializeField] private float enemyActionDelay = 0.5f;

    [Header("=== Battle State ===")]
    public BattleState currentState;
    public int currentWave = 0;

    [Header("=== UI ===")]
    [SerializeField] private TMP_Text waveText;
    [SerializeField] private string waveTextFormat = "Wave {0}";

    // ───────── UI 연결용 이벤트 ─────────
    public event Action<int> PlayerTurnStarted;            // 웨이브 번호
    public event Action EnemyTurnStarted;
    public event Action<bool, BattleReward> BattleEnded;   // 승리 여부, 보상(패배 시 null)
    public event Action<EnemyController, int> TargetChanged; // 대상, 소환물 인덱스(-1 = 본체)
    public event Action<int> ExchangeCountChanged;

    private readonly List<EnemyController> enemies = new();
    public IReadOnlyList<EnemyController> Enemies => enemies;
    public PlayerBattleStat Player => player;
    public EnemyController PrimaryEnemy => enemy;

    public EnemyController CurrentTarget { get; private set; }
    public int TargetSummonIndex { get; private set; } = -1;
    public CardData CurrentCard { get; private set; }
    public BattleReward LastReward { get; private set; }
    public int ExchangesLeft { get; private set; }

    public float BossHp => CurrentTarget ? CurrentTarget.CurrentHp : 0f;
    public float PlayerHealReduction => enemies.Where(e => !e.IsDead).Select(e => e.PlayerHealReduction).DefaultIfEmpty(0f).Max();

    // ───────── 궁극기 (전용 자리) ─────────
    // SP가 차면 해금된 궁극기 카드 목록, 아니면 빈 목록을 보냄
    public event Action<IReadOnlyList<CardData>> UltimatesAvailable;
    private readonly List<CardData> availableUltimates = new();
    public IReadOnlyList<CardData> AvailableUltimates => availableUltimates;

    private void RefreshUltimates()
    {
        var gm = GameManager.Instance;
        var next = new List<CardData>();
        if (player.IsUltimateReady && gm != null)
            foreach (var c in GameBalance.Instance.ultimateCards)
                if (c != null && gm.IsUltimateUnlocked(c.cardType)) next.Add(c);

        if (next.SequenceEqual(availableUltimates)) return;
        availableUltimates.Clear();
        availableUltimates.AddRange(next);
        if (availableUltimates.Count > 0)
            Debug.Log($"<color=magenta>궁극기 등장: {string.Join(", ", availableUltimates.Select(c => $"{c.cardType} {c.cardName}"))}</color>");
        UltimatesAvailable?.Invoke(availableUltimates);
    }

    // 궁극기 전용 자리의 카드를 눌렀을 때 호출
    public bool TryUseUltimate(CardData card)
    {
        if (currentState != BattleState.PlayerTurn || battleOver) return false;
        if (card == null || !availableUltimates.Contains(card))
        {
            Debug.LogWarning("사용할 수 없는 궁극기입니다.");
            return false;
        }
        if (player.currentAp < card.apCost)
        {
            Debug.LogWarning("AP 부족!");
            return false;
        }

        player.currentAp -= card.apCost;
        player.currentSp = 0;
        QueueCard(card);
        RefreshUltimates();
        return true;
    }

    // ───────── 사용 예약 (효과는 BattleActionScene에서 적용) ─────────
    public event Action<CardData> CardQueued;
    private readonly List<CardData> queuedCards = new();
    public IReadOnlyList<CardData> QueuedCards => queuedCards;

    private void QueueCard(CardData card)
    {
        queuedCards.Add(card);
        Debug.Log($"<color=cyan>사용 예약: {card.cardName} (예약 {queuedCards.Count}장)</color>");
        CardQueued?.Invoke(card);
    }

    private bool battleOver;

    // ───────── 시작 ─────────

    private void Start()
    {
        var gm = GameManager.Ensure();
        baseHitRate = GameBalance.Instance.baseHitRate;
        currentWave = 0;
        battleOver = false;
        pendingResult = null;
        queuedCards.Clear();

        if (gm.pendingEnemy != null)
        {
            enemy.OverrideStats(gm.pendingEnemy);
            gm.pendingEnemy = null;
        }

        enemies.Clear();
        enemies.Add(enemy);
        SpawnCompanionBosses();

        // 적 전용 배경음이 있으면 그것으로 (없으면 씬 기본 배경음 유지)
        var bgm = enemy.StatsData != null ? enemy.StatsData.battleBgm : null;
        if (bgm) SoundManager.Instance.PlayBgm(bgm);

        player.Init();
        foreach (var e in enemies)
        {
            e.Init();
            e.Setup(this, player);
        }
        foreach (var e in enemies) e.OnBattleStart();

        SetTarget(enemy);
        RefreshUltimates();
        ExchangesLeft = GameBalance.Instance.exchangeLimit;
        CardHandManager.Instance?.InitDeck();

        if (enemies.Any(e => e.ActsFirst))
        {
            Debug.Log("<color=yellow>광속! 적이 선공권을 가져갑니다.</color>");
            StartCoroutine(ResolveTurn(playerActed: false));
        }
        else StartPlayerTurn();
    }

    // 함께 싸우는 보스(쌍둥이 등)를 추가 생성
    private void SpawnCompanionBosses()
    {
        if (enemy.Boss == null) return;
        foreach (var c in enemy.Boss.companions)
        {
            if (c is not BossDataSO) continue;
            var go = new GameObject($"Enemy_{c.name}");
            go.transform.SetParent(enemy.transform.parent, false);
            var ec = go.AddComponent<EnemyController>();
            ec.OverrideStats(c);
            enemies.Add(ec);
            Debug.Log($"<color=yellow>{c.characterName}도 함께 전투에 참여합니다.</color>");
        }
    }

    // ───────── 대상 선택 (UI에서 호출) ─────────

    public void SetTarget(EnemyController target, int summonIndex = -1)
    {
        if (target == null || target.IsDead) target = enemies.FirstOrDefault(e => !e.IsDead);
        CurrentTarget = target;
        TargetSummonIndex = summonIndex;
        TargetChanged?.Invoke(CurrentTarget, TargetSummonIndex);
    }

    public void SetTargetEnemyIndex(int enemyIndex)
    {
        if (enemyIndex >= 0 && enemyIndex < enemies.Count) SetTarget(enemies[enemyIndex]);
    }

    public void SetTargetSummon(int summonIndex) => SetTarget(CurrentTarget, summonIndex);

    // ───────── 플레이어 턴 ─────────

    public void StartPlayerTurn()
    {
        if (battleOver) return;
        currentState = BattleState.PlayerTurn;
        currentWave++;
        player.currentAp = player.maxAp;
        player.ResetTurnBuffs();
        if (GameBalance.Instance.exchangeResetsEachTurn) SetExchanges(GameBalance.Instance.exchangeLimit);
        UpdateWaveText();
        Debug.Log($"<color=cyan>[웨이브 {currentWave}] 플레이어 턴 시작</color>");
        PlayerTurnStarted?.Invoke(currentWave);

        // 스턴/감전이면 턴 넘김
        if (player.skipNextTurn || player.Statuses.Has(StatusEffectType.Shock))
        {
            Debug.Log($"<color=cyan>{(player.skipNextTurn ? "기절" : "감전")} 상태! 플레이어 턴을 넘깁니다.</color>");
            player.skipNextTurn = false;
            EndPlayerTurn();
            return;
        }

        var hand = CardHandManager.Instance;
        if (hand != null)
        {
            bool ok = currentWave == 1 ? hand.DrawOpeningHand() : hand.DrawForTurn();
            if (!ok)
            {
                Debug.Log("<color=cyan>덱에 카드가 없어 턴을 넘기고, 다음 턴에 카드를 다시 뽑습니다.</color>");
                EndPlayerTurn();
            }
        }
    }

    private void UpdateWaveText()
    {
        if (waveText) waveText.text = string.Format(waveTextFormat, currentWave);
    }

    // 카드 사용 (CardHandManager에서 호출)
    public bool TryUseCard(CardData card)
    {
        if (currentState != BattleState.PlayerTurn || battleOver) return false;
        if (player.currentAp < card.apCost)
        {
            Debug.LogWarning("AP 부족!");
            return false;
        }
        bool isUltimate = card.category == CardCategory.Ultimate;
        if (isUltimate && !player.IsUltimateReady)
        {
            Debug.LogWarning("SP가 부족해 궁극기를 사용할 수 없습니다.");
            return false;
        }

        player.currentAp -= card.apCost;
        if (isUltimate) player.currentSp = 0;
        else player.AddSp(1);

        QueueCard(card);
        RefreshUltimates();
        return true;
    }

    public bool CanUseCard(CardData card)
        => card != null && currentState == BattleState.PlayerTurn && !battleOver
           && player.currentAp >= card.apCost
           && (card.category != CardCategory.Ultimate || player.IsUltimateReady);

    public void DiscardCard()
    {
        player.AddSp(1);
        Debug.Log("카드 버림 (SP +1)");
        RefreshUltimates();
    }

    // 카드 교체 횟수 사용 (CardHandManager에서 호출)
    public bool TryConsumeExchange()
    {
        if (currentState != BattleState.PlayerTurn) return false;
        if (ExchangesLeft <= 0) { Debug.LogWarning("카드 교체 횟수를 모두 사용했습니다."); return false; }
        SetExchanges(ExchangesLeft - 1);
        return true;
    }

    private void SetExchanges(int n)
    {
        ExchangesLeft = n;
        ExchangeCountChanged?.Invoke(n);
    }

    // 가방 아이템 사용 (포션)
    public bool UseItem(ItemData item)
    {
        var gm = GameManager.Instance;
        if (item == null || gm == null || currentState != BattleState.PlayerTurn) return false;
        if (item.itemType != ItemType.Consumable || !gm.run.inventory.Has(item)) return false;

        if (item.healPercent > 0f) player.Heal(player.MaxHp * item.healPercent);
        if (item.apRestore > 0) player.RestoreAp(item.apRestore);
        gm.run.inventory.Remove(item);
        Debug.Log($"<color=green>{item.itemName} 사용</color>");
        return true;
    }

    public void OnClickEndTurnButton()
    {
        if (currentState != BattleState.PlayerTurn || battleOver) return;
        EndPlayerTurn();
    }

    private void EndPlayerTurn()
    {
        StartCoroutine(ResolveTurn(playerActed: true));
    }

    // ───────── 턴 정산 (BattleActionScene) ─────────
    // 예약한 카드 → 플레이어 모션 + 효과 적용, 그다음 적 행동 + 모션, 끝나면 BattleScene으로 복귀

    public event Action ActionPhaseStarted;
    public event Action ActionPhaseEnded;
    public bool IsResolving { get; private set; }

    private bool? pendingResult; // 정산 중 전투가 끝나면 복귀 후 처리
    private BattleActionDirector director;
    private readonly List<GameObject> hiddenRoots = new();

    private IEnumerator ResolveTurn(bool playerActed)
    {
        IsResolving = true;
        currentState = BattleState.Action;
        ActionPhaseStarted?.Invoke();

        yield return OpenActionScene();
        var gap = new WaitForSeconds(Mathf.Max(0.01f, GameBalance.Instance.actionGapSeconds));

        // 1. 플레이어 카드
        foreach (var card in queuedCards.ToList())
        {
            if (battleOver) break;
            var target = CurrentTarget;
            if (director) yield return director.PlayPlayerCard(card, target, () => ApplyCard(card));
            else
            {
                // 연출 씬 없이 진행할 때도 효과음은 재생
                BattleSfx.CardUse(card);
                BattleSfx.CardHit(card);
                ApplyCard(card);
            }
            yield return gap;
        }
        queuedCards.Clear();

        if (playerActed && !battleOver)
        {
            player.ResetEndOfTurnBuffs();
            player.EndTurnTick();
            CheckBattleEnd();
        }

        // 2. 적 행동
        if (!battleOver)
        {
            currentState = BattleState.EnemyTurn;
            EnemyTurnStarted?.Invoke();
            foreach (var e in enemies.ToList())
            {
                if (battleOver) break;
                if (e.IsDead) continue;

                e.TickBleed();
                if (CheckBattleEnd()) break;
                if (e.IsDead) continue;

                BossSkillSO used = null;
                void OnUsed(EnemyController _, BossSkillSO s) => used = s;
                e.SkillUsed += OnUsed;
                player.LastReaction = HitReaction.None;
                yield return e.TakeTurn();
                e.SkillUsed -= OnUsed;

                if (director) yield return director.PlayEnemyAction(e, used, player.LastReaction);
                else
                {
                    BattleSfx.EnemyUse(e, used);
                    BattleSfx.EnemyResult(e, used, player.LastReaction);
                    yield return new WaitForSeconds(enemyActionDelay);
                }
                CheckBattleEnd();
                yield return gap;
            }
            foreach (var e in enemies) if (!e.IsDead) e.TickDebuffs();
        }

        yield return CloseActionScene();
        IsResolving = false;
        ActionPhaseEnded?.Invoke();

        if (pendingResult.HasValue) { EndBattle(pendingResult.Value); yield break; }
        currentState = BattleState.WaveEnd;
        if (CheckBattleEnd()) yield break;
        StartPlayerTurn();
    }

    private void ApplyCard(CardData card)
    {
        CurrentCard = card;
        card.Use(this, player);
        CurrentCard = null;
        CheckBattleEnd();
    }

    private IEnumerator OpenActionScene()
    {
        director = null;
        var b = GameBalance.Instance;
        if (!b.useBattleActionScene || string.IsNullOrEmpty(b.battleActionScene)) yield break;
        if (!Application.CanStreamedLevelBeLoaded(b.battleActionScene))
        {
            Debug.LogWarning($"{b.battleActionScene}을(를) 불러올 수 없어 연출 없이 진행합니다. (Build Settings 확인)");
            yield break;
        }

        // BattleScene 화면(카메라/캔버스/이벤트시스템)만 숨김 — 전투 상태는 그대로 유지
        hiddenRoots.Clear();
        foreach (var root in gameObject.scene.GetRootGameObjects())
        {
            if (!root.activeSelf) continue;
            if (root.GetComponent<Canvas>() || root.GetComponent<Camera>() || root.GetComponent<UnityEngine.EventSystems.EventSystem>())
            {
                root.SetActive(false);
                hiddenRoots.Add(root);
            }
        }

        if (!UnityEngine.SceneManagement.SceneManager.GetSceneByName(b.battleActionScene).isLoaded)
        {
            var op = UnityEngine.SceneManagement.SceneManager.LoadSceneAsync(b.battleActionScene, UnityEngine.SceneManagement.LoadSceneMode.Additive);
            while (!op.isDone) yield return null;
        }

        var scene = UnityEngine.SceneManagement.SceneManager.GetSceneByName(b.battleActionScene);
        var go = new GameObject("BattleActionDirector");
        UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(go, scene);
        director = go.AddComponent<BattleActionDirector>();
        // 전투 씬 카메라(오디오 리스너 포함)를 숨겼으므로, 연출 중에도 소리가 들리도록 리스너가 없으면 하나 둠
        if (FindObjectsByType<AudioListener>(FindObjectsInactive.Exclude, FindObjectsSortMode.None).Length == 0)
            go.AddComponent<AudioListener>();
        director.Init(scene, this);
        yield return null;
    }

    private IEnumerator CloseActionScene()
    {
        var b = GameBalance.Instance;
        director = null;
        var scene = UnityEngine.SceneManagement.SceneManager.GetSceneByName(b.battleActionScene);
        if (scene.isLoaded)
        {
            var op = UnityEngine.SceneManagement.SceneManager.UnloadSceneAsync(scene);
            while (op != null && !op.isDone) yield return null;
        }
        foreach (var r in hiddenRoots) if (r) r.SetActive(true);
        hiddenRoots.Clear();
    }

    // 일반 공격 (스킬이 없는 잡몹)
    public void EnemyBasicAttack(EnemyController attacker)
    {
        float power = attacker.AttackPower * attacker.DamageMultiplier;
        Debug.Log($"{attacker.CharacterName} 공격! 위력: {power:F1}");
        if (!RollEnemyHit(attacker))
        {
            Debug.Log($"<color=grey>{attacker.CharacterName} 공격 빗나감!</color>");
            return;
        }
        float before = player.CurrentHp;
        if (player.TakeEnemyHit(attacker, power, 0f, false, this))
            attacker.OnHitPlayer(before - player.CurrentHp);
    }

    // 스킬 공격
    public void EnemySkillAttack(EnemyController attacker, BossSkillSO s)
    {
        int hits = Mathf.Max(1, s.hitCount);
        if (s.extraHitsIfTargetHas != StatusEffectType.None && player.Statuses.Has(s.extraHitsIfTargetHas)) hits += s.extraHits;
        if (s.extraHitPerSummonOf != null) hits += attacker.AliveCountFrom(s.extraHitPerSummonOf);

        float power = attacker.AttackPower * s.damagePercent * attacker.DamageMultiplier;
        if (s.scaleWithMinionCount && attacker.TotalMinionCount > 0)
            power *= (float)attacker.AliveMinionCount / attacker.TotalMinionCount;

        bool anyHit = false;
        float before = player.CurrentHp;
        for (int i = 0; i < hits && !player.IsDead; i++)
        {
            if (!s.instantKill && !RollEnemyHit(attacker))
            {
                Debug.Log($"<color=grey>{s.skillName} 빗나감!</color>");
                continue;
            }
            if (player.TakeEnemyHit(attacker, power, s.ignoreDefensePercent, s.instantKill, this)) anyHit = true;
        }

        foreach (var st in s.statusEffects ?? Array.Empty<StatusApply>())
        {
            if (st.target == StatusTarget.Player && !anyHit) continue;
            if (s.healIfNotHit && st.target == StatusTarget.Self) continue;
            attacker.ApplyStatusFromSelf(st);
        }
        if (anyHit) attacker.OnHitPlayer(before - player.CurrentHp);
    }

    private bool RollEnemyHit(EnemyController attacker)
    {
        if (player.isCounter) return true; // 카운터 상태면 적 공격은 빗나가지 않음
        float rate = baseHitRate - attacker.Statuses.Sum(StatusEffectType.AccuracyDown);
        return UnityEngine.Random.value <= rate;
    }

    private bool RollPlayerHit()
    {
        float rate = baseHitRate - player.Statuses.Sum(StatusEffectType.AccuracyDown);
        return UnityEngine.Random.value <= rate;
    }

    // ───────── 플레이어 → 적 ─────────

    public void DamageBoss(float amount) => AttackBoss(amount);

    // 현재 대상 공격 (카드 효과에서 호출). 명중 시 true. trueDamage면 방어력 무시
    public bool AttackBoss(float amount, float ignoreDefensePercent = 0f, bool trueDamage = false, bool rollHit = true)
    {
        var target = CurrentTarget;
        if (target == null || target.IsDead) { SetTarget(null); target = CurrentTarget; }
        if (target == null) return false;

        if (rollHit && !RollPlayerHit())
        {
            Debug.Log("<color=grey>플레이어 공격 빗나감!</color>");
            return false;
        }

        // 소환물을 노린 경우
        if (TargetSummonIndex >= 0)
        {
            if (TargetSummonIndex < target.Summons.Count && target.Summons[TargetSummonIndex].IsAlive)
            {
                target.DamageSummon(TargetSummonIndex, amount, trueDamage);
                if (!target.Summons[TargetSummonIndex].IsAlive) SetTarget(target);
                return true;
            }
            SetTarget(target);
        }

        // 카운터 자세: 공격을 막고 반격
        var counter = target.ConsumeCounterStance();
        if (counter != null)
        {
            Debug.Log($"<color=red>[{target.CharacterName}] 카운터! 공격이 막혔다</color>");
            if (counter.damagePercent > 0f) EnemySkillAttack(target, counter);
            else foreach (var st in counter.statusEffects ?? Array.Empty<StatusApply>()) target.ApplyStatusFromSelf(st);
            return false;
        }

        // 분신이 있을 때 본체 명중 → 큰 피해
        amount *= target.OnBodyHitWithClones();
        DamageEnemy(target, amount, ignoreDefensePercent, trueDamage);
        return true;
    }

    // 명중 판정 없이 피해 (반사, 반격 등)
    public void DamageEnemy(EnemyController target, float amount, float ignoreDefensePercent, bool trueDamage)
    {
        if (target == null || target.IsDead) return;
        float dmg = trueDamage ? amount : target.ApplyDefense(amount, ignoreDefensePercent);
        target.TakeDamage(dmg);
        if (target.IsDead) OnEnemyDefeated(target);
    }

    private readonly HashSet<EnemyController> defeatedHandled = new();

    private void OnEnemyDefeated(EnemyController dead)
    {
        if (!defeatedHandled.Add(dead)) return;
        Debug.Log($"<color=green>{dead.CharacterName} 쓰러짐!</color>");
        foreach (var e in enemies) if (e != dead && !e.IsDead) e.OnAllyDefeated(dead);
        if (CurrentTarget == dead) SetTarget(null);
    }

    public void BleedBoss(float damagePerTurn, int turns) => CurrentTarget?.ApplyBleed(damagePerTurn, turns);
    public void DefenseDownBoss(float percent, int turns) => CurrentTarget?.ApplyDefenseDown(percent, turns);
    public void StunBoss() => CurrentTarget?.Stun();

    // ───────── 종료 ─────────

    private bool CheckBattleEnd()
    {
        if (battleOver) return true;

        // 지속 피해 등으로 죽은 적 처리
        foreach (var e in enemies.ToList())
            if (e.IsDead) OnEnemyDefeated(e);

        bool? result = player.IsDead ? false : enemies.All(e => e.IsDead) ? true : (bool?)null;
        if (!result.HasValue) return false;

        // 연출 중이면 BattleScene으로 돌아온 뒤 처리
        if (IsResolving) { battleOver = true; pendingResult = result; return true; }
        EndBattle(result.Value);
        return true;
    }

    private void EndBattle(bool won)
    {
        battleOver = true;
        StopAllCoroutines();
        currentState = won ? BattleState.Victory : BattleState.Defeat;
        var gm = GameManager.Instance;

        if (won)
        {
            Debug.Log("<color=green> 승리! </color>");
            LastReward = gm ? gm.OnBattleWon(enemy.StatsData, player.CurrentHp) : null;
        }
        else
        {
            Debug.Log("<color=red> 패배! </color>");
            LastReward = null;
        }
        BattleEnded?.Invoke(won, LastReward);

        float delay = GameBalance.Instance.returnToMainDelay;
        if (delay > 0f) StartCoroutine(ReturnAfter(delay, won));
    }

    private IEnumerator ReturnAfter(float delay, bool won)
    {
        yield return new WaitForSeconds(delay);
        ContinueAfterBattle();
    }

    // 결과 화면의 확인 버튼 등에 연결 (자동 복귀를 끈 경우)
    // 최종 보스 처치 → 해피/노말 엔딩, 패배 → 배드 엔딩, 그 외 승리 → 잡은 적의 스토리 (비어 있으면 바로 메인)
    public void ContinueAfterBattle()
    {
        GameManager.Ensure();
        if (currentState == BattleState.Victory && LastReward != null && LastReward.gameCleared) StoryFlow.PlayEnding(defeated: false);
        else if (currentState == BattleState.Defeat) StoryFlow.PlayEnding(defeated: true);
        else StoryFlow.PlayVictory(enemy != null ? enemy.StatsData : null);
    }

    // 설정 창의 포기하기
    public void OnClickGiveUp()
    {
        battleOver = true;
        StopAllCoroutines();
        GameManager.Ensure().GiveUp();
    }
}
