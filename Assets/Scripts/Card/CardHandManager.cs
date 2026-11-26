using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class CardHandManager : MonoBehaviour
{
    public static CardHandManager Instance { get; private set; }

    [Header("=== Card Prefabs ===")]
    [SerializeField] private GameObject aikidoUI;
    [SerializeField] private GameObject boxingUI;
    [SerializeField] private GameObject instinctUI;

    [Header("=== Deck Source ===")]
    [Tooltip("전체 카드 풀. 실제 덱은 해금된 카드 종류(본능/복싱/아이키도)만 사용")]
    [SerializeField] private List<CardData> deckSource;

    [Header("=== Layout ===")]
    [SerializeField] private RectTransform handContainer;   // 카드들의 부모 오브젝트
    [SerializeField] private RectTransform deckSpawnPoint;  // 드로우 애니메이션 시작 위치
    [SerializeField] private float cardSpacing = 160f;
    [SerializeField] private float fanRotation = 20f;       // 손패 전체 회전 범위(도)
    [SerializeField] private int maxHandSize = 10;
    [SerializeField] private int initialDrawCount = 5;      // (미사용: GameBalance.startHandSize 사용)
    [SerializeField] private float initialDrawInterval = 0.15f; // 연속 드로우 간격(초)

    [Header("Runtime")]
    [SerializeField] private CardUI selectedCardUI;

    private List<CardData> deck = new();
    private List<CardData> discardPile = new();
    // 손패 칸. 버린 카드 자리는 null로 비워 둠
    private readonly List<CardData> handData = new();
    private readonly List<CardUI> handCardUIs = new();
    private bool refillNextTurn;

    // UI 연결용
    public event Action HandChanged;
    public int DeckCount => deck.Count;
    public int DiscardCount => discardPile.Count;
    public int HandCount => handData.Count(c => c != null);
    public IReadOnlyList<CardData> Hand => handData;
    public CardUI SelectedCard => selectedCardUI;

    private void Awake()
    {
        if (Instance != null) { Destroy(gameObject); return; }
        Instance = this;
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    // 배틀 시작 시 호출 — 해금된 카드로 덱 구성, 손패 비우고 셔플 (드로우는 BattleManager가 턴 시작에 요청)
    public void InitDeck()
    {
        foreach (var ui in handCardUIs)
            if (ui) Destroy(ui.gameObject);

        // 궁극기 카드는 덱에 넣지 않음 (SP가 차면 전용 자리에 등장)
        var gm = GameManager.Instance;
        bool InDeck(CardData c) => c != null && !c.excludeFromDeck && c.category != CardCategory.Ultimate;
        deck = deckSource.Where(c => InDeck(c) && (gm == null || gm.OwnsCardType(c.cardType))).ToList();
        if (deck.Count == 0) deck = deckSource.Where(InDeck).ToList();

        handData.Clear();
        handCardUIs.Clear();
        discardPile.Clear();
        selectedCardUI = null;
        refillNextTurn = false;
        ShuffleDeck();
        Debug.Log($"<color=cyan>덱 구성: {deck.Count}장</color>");
        HandChanged?.Invoke();
    }

    // 첫 턴: 기본 공격 2 / 스킬 2 / 방어·회피·카운터 1 비율로 시작 손패
    public bool DrawOpeningHand()
    {
        var b = GameBalance.Instance;
        var picks = new List<CardData>();
        PickByCategory(picks, c => c.category == CardCategory.BasicAttack, b.startBasicAttacks);
        PickByCategory(picks, c => c.category == CardCategory.Skill, b.startSkills);
        PickByCategory(picks, c => c.IsDefensive, b.startDefensives);
        while (picks.Count < b.startHandSize && deck.Count > 0)
        {
            picks.Add(deck[0]);
            deck.RemoveAt(0);
        }
        StartCoroutine(DrawRoutine(picks));
        return true;
    }

    private void PickByCategory(List<CardData> into, Func<CardData, bool> match, int count)
    {
        for (int i = 0; i < count; i++)
        {
            int idx = deck.FindIndex(c => match(c));
            if (idx < 0) return;
            into.Add(deck[idx]);
            deck.RemoveAt(idx);
        }
    }

    // 턴 시작 드로우 (기본 3장). 덱이 비어 있으면 버림 더미를 섞어 넣고 false → 턴 넘김
    public bool DrawForTurn()
    {
        if (deck.Count == 0)
        {
            ReshuffleDiscard();
            refillNextTurn = true;
            return false;
        }

        var b = GameBalance.Instance;
        int count = refillNextTurn ? b.startHandSize : b.drawPerTurn;
        refillNextTurn = false;

        var picks = new List<CardData>();
        for (int i = 0; i < count && deck.Count > 0 && HandCount + picks.Count < maxHandSize; i++)
        {
            picks.Add(deck[0]);
            deck.RemoveAt(0);
        }
        StartCoroutine(DrawRoutine(picks));
        return true;
    }

    private IEnumerator DrawRoutine(List<CardData> cards)
    {
        foreach (var c in cards)
        {
            AddToHand(c, -1);
            yield return new WaitForSeconds(initialDrawInterval);
        }
    }

    private void ReshuffleDiscard()
    {
        deck.AddRange(discardPile);
        discardPile.Clear();
        ShuffleDeck();
        Debug.Log("<color=cyan>버림 덱을 섞어 새 덱으로 만들었습니다.</color>");
    }

    // 덱을 무작위 순서로 섞음 (Fisher-Yates)
    private void ShuffleDeck()
    {
        for (int i = deck.Count - 1; i > 0; i--)
        {
            int j = UnityEngine.Random.Range(0, i + 1);
            (deck[i], deck[j]) = (deck[j], deck[i]);
        }
    }

    // 손패에 카드 추가. slot < 0이면 첫 빈 칸(없으면 끝)
    private void AddToHand(CardData card, int slot)
    {
        if (card == null) return;
        if (slot < 0) slot = handData.IndexOf(null);
        if (slot < 0)
        {
            if (handData.Count >= maxHandSize) { Debug.LogWarning("손패가 가득 찼습니다."); deck.Insert(0, card); return; }
            handData.Add(null);
            handCardUIs.Add(null);
            slot = handData.Count - 1;
        }

        handData[slot] = card;
        CardUI cardUI = null;
        var prefab = GetPrefab(card);
        if (prefab && handContainer)
        {
            cardUI = Instantiate(prefab, handContainer).GetComponent<CardUI>();
            cardUI.SetCard(card);
        }
        handCardUIs[slot] = cardUI;

        ArrangeHand();
        if (cardUI) cardUI.AnimateDraw(GetDeckLocalPos());
        Debug.Log($"<color=cyan>드로우: {card.cardName}</color>");
        HandChanged?.Invoke();
    }

    // 카드 교체 버튼 — 선택한 카드를 버리고 덱에서 새 카드로 바꿈 (최대 3회)
    public void OnClickDraw() => OnClickExchange();

    public void OnClickExchange()
    {
        if (selectedCardUI == null) { Debug.LogWarning("교체할 카드를 먼저 선택하세요."); return; }
        if (deck.Count == 0 && discardPile.Count == 0) { Debug.LogWarning("덱에 카드가 없습니다."); return; }
        int slot = handCardUIs.IndexOf(selectedCardUI);
        if (slot < 0) { selectedCardUI = null; return; }
        var bm = BattleManager.Instance;
        if (bm != null && !bm.TryConsumeExchange()) return;
        var old = handData[slot];
        discardPile.Add(old);
        ClearSlot(slot);
        if (deck.Count == 0) ReshuffleDiscard();
        var drawn = deck[0];
        deck.RemoveAt(0);
        AddToHand(drawn, slot);
        Debug.Log($"<color=cyan>카드 교체: {old.cardName} → {drawn.cardName}</color>");
    }

    // CardUI.OnPointerClick에서 호출 — 클릭한 카드 선택, 같은 카드를 다시 누르면 사용
    public void SelectCard(CardUI cardUI)
    {
        if (cardUI == null || !handCardUIs.Contains(cardUI)) return;
        // 연출 중에는 선택 불가
        if (BattleManager.Instance && BattleManager.Instance.currentState != BattleState.PlayerTurn) return;
        if (selectedCardUI == cardUI)
        {
            OnClickUse();
            return;
        }
        if (selectedCardUI != null) selectedCardUI.SetSelected(false);
        selectedCardUI = cardUI;
        cardUI.SetSelected(true);
    }

    // 사용 버튼에 연결 — 선택된 카드를 BattleManager에 전달해 효과 실행, 버림더미로 이동
    public void OnClickUse()
    {
        if (selectedCardUI == null) { Debug.LogWarning("선택된 카드가 없습니다."); return; }
        CardData card = selectedCardUI.CardData;
        int slot = handCardUIs.IndexOf(selectedCardUI);
        if (slot < 0) { selectedCardUI = null; return; }
        if (!BattleManager.Instance.TryUseCard(card)) return;

        discardPile.Add(card);
        // 사용한 카드는 칸을 당겨서 정렬
        ClearSlot(slot);
        handData.RemoveAt(slot);
        handCardUIs.RemoveAt(slot);
        TrimEmptyTail();
        ArrangeHand();
        HandChanged?.Invoke();
    }

    // 버림 버튼에 연결 — 사용하지 않고 버림, SP +1. 버린 카드 자리는 비워 둠
    public void OnClickDiscard()
    {
        if (selectedCardUI == null) { Debug.LogWarning("선택된 카드가 없습니다."); return; }
        if (BattleManager.Instance && BattleManager.Instance.currentState != BattleState.PlayerTurn) return;
        int slot = handCardUIs.IndexOf(selectedCardUI);
        if (slot < 0) { selectedCardUI = null; return; }
        discardPile.Add(handData[slot]);
        ClearSlot(slot);
        TrimEmptyTail();
        ArrangeHand();
        BattleManager.Instance?.DiscardCard();
        HandChanged?.Invoke();
    }

    private void ClearSlot(int slot)
    {
        if (slot < 0 || slot >= handData.Count) return;
        if (handCardUIs[slot]) Destroy(handCardUIs[slot].gameObject);
        handCardUIs[slot] = null;
        handData[slot] = null;
        selectedCardUI = null;
    }

    private void TrimEmptyTail()
    {
        while (handData.Count > 0 && handData[^1] == null)
        {
            handData.RemoveAt(handData.Count - 1);
            handCardUIs.RemoveAt(handCardUIs.Count - 1);
        }
    }

    // 손패 카드들을 칸 순서대로 가로 정렬 (빈 칸도 자리 유지)
    private void ArrangeHand()
    {
        int n = handCardUIs.Count;
        for (int i = 0; i < n; i++)
        {
            if (handCardUIs[i] == null) continue;
            float x = (i - (n - 1) / 2f) * cardSpacing;
            handCardUIs[i].SetBaseTransform(new Vector2(x, 0f), 0f);
        }
    }

    // 덱 스폰 포인트 위치를 handContainer 로컬 좌표로 변환 (드로우 애니메이션 시작점)
    private Vector2 GetDeckLocalPos()
    {
        if (deckSpawnPoint == null || handContainer == null) return new Vector2(-600f, -300f);

        RectTransformUtility.ScreenPointToLocalPointInRectangle(
            handContainer, deckSpawnPoint.position, null, out Vector2 localPos);
        return localPos;
    }

    // CardType에 맞는 카드 프리팹 반환
    private GameObject GetPrefab(CardData data) => data.cardType switch
    {
        CardType.Aikido   => aikidoUI,
        CardType.Boxing   => boxingUI,
        CardType.Instinct => instinctUI,
        _                 => aikidoUI
    };
}
