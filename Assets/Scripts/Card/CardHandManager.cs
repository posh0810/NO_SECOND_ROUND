using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class CardHandManager : MonoBehaviour
{
    public static CardHandManager Instance { get; private set; }

    [Header("=== Card Prefabs ===")]
    [SerializeField] private GameObject aikidoUI;
    [SerializeField] private GameObject boxingUI;
    [SerializeField] private GameObject instinctUI;

    [Header("=== Deck Source ===")]
    [SerializeField] private List<CardData> deckSource;

    [Header("=== Layout ===")]
    [SerializeField] private RectTransform handContainer;   // 카드들의 부모 오브젝트
    [SerializeField] private RectTransform deckSpawnPoint;  // 드로우 애니메이션 시작 위치
    [SerializeField] private float cardSpacing = 160f;
    [SerializeField] private float fanRotation = 20f;       // 손패 전체 회전 범위(도)
    [SerializeField] private int maxHandSize = 10;
    [SerializeField] private int initialDrawCount = 5;      // 시작 시 뽑을 카드 수
    [SerializeField] private float initialDrawInterval = 0.15f; // 연속 드로우 간격(초)

    [Header("Runtime")]
    [SerializeField] private CardUI selectedCardUI;

    private List<CardData> deck = new();
    private List<CardData> hand = new();
    private List<CardData> discardPile = new();
    private List<CardUI> handCardUIs = new();


    private void Awake()
    {
        if (Instance != null) { Destroy(gameObject); return; }
        Instance = this;
    }

    // 배틀 시작 시 호출 — 덱 초기화, 기존 손패 오브젝트 제거 후 셔플
    public void InitDeck()
    {
        foreach (var ui in handCardUIs)
            if (ui) Destroy(ui.gameObject);

        deck = new List<CardData>(deckSource);
        hand.Clear();
        discardPile.Clear();
        handCardUIs.Clear();
        selectedCardUI = null;
        ShuffleDeck();
        StartCoroutine(InitialDrawRoutine());
    }

    private IEnumerator InitialDrawRoutine()
    {
        for (int i = 0; i < initialDrawCount; i++)
        {
            OnClickDraw();
            yield return new WaitForSeconds(initialDrawInterval);
        }
    }

    // 덱을 무작위 순서로 섞음 (Fisher-Yates)
    private void ShuffleDeck()
    {
        for (int i = deck.Count - 1; i > 0; i--)
        {
            int j = Random.Range(0, i + 1);
            (deck[i], deck[j]) = (deck[j], deck[i]);
        }
    }

    // 드로우 버튼에 연결 — 덱 맨 위 카드를 손패로 가져옴, 덱 소진 시 버림더미 재활용
    public void OnClickDraw()
    {
        if (hand.Count >= maxHandSize) { Debug.LogWarning("손패가 가득 찼습니다."); return; }

        if (deck.Count == 0)
        {
            if (discardPile.Count == 0) { Debug.Log("덱에 카드가 없습니다."); return; }
            deck.AddRange(discardPile);
            discardPile.Clear();
            ShuffleDeck();
            Debug.Log("<color=cyan>버림 덱을 섞어 새 덱으로 만들었습니다.</color>");
        }

        CardData drawn = deck[0];
        deck.RemoveAt(0);
        hand.Add(drawn);

        GameObject prefab = GetPrefab(drawn);
        CardUI cardUI = Instantiate(prefab, handContainer).GetComponent<CardUI>();
        cardUI.SetCard(drawn);
        handCardUIs.Add(cardUI);

        // 모든 카드 목표 위치 갱신 → 새 카드만 덱에서 날아오도록 덮어씀
        ArrangeHand();
        cardUI.AnimateDraw(GetDeckLocalPos());

        Debug.Log($"<color=cyan>드로우: {drawn.cardName}</color>");
    }

    // CardUI.OnPointerClick에서 호출 — 클릭한 카드 선택/선택 해제 토글
    public void SelectCard(CardUI cardUI)
    {
        if (selectedCardUI == cardUI)
        {
            //selectedCardUI.SetSelected(false);
            OnClickUse(); // 선택된 카드를 사용
            selectedCardUI = null;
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
        if (!BattleManager.Instance.TryUseCard(card)) return;

        discardPile.Add(card);
        RemoveFromHand(card);
    }

    // 버림 버튼에 연결 — 선택된 카드를 사용하지 않고 버림더미로 이동, SP +1
    public void OnClickDiscard()
    {
        if (selectedCardUI == null) { Debug.LogWarning("선택된 카드가 없습니다."); return; }
        CardData card = selectedCardUI.CardData;

        discardPile.Add(card);
        RemoveFromHand(card);
        BattleManager.Instance.DiscardCard();
    }

    // 손패에서 카드 제거 — UI 오브젝트 파괴 후 나머지 카드 재정렬
    private void RemoveFromHand(CardData card)
    {
        int idx = hand.IndexOf(card);
        if (idx < 0) return;

        hand.RemoveAt(idx);
        Destroy(handCardUIs[idx].gameObject);
        handCardUIs.RemoveAt(idx);
        selectedCardUI = null;

        ArrangeHand();
    }

    // 손패 카드들을 일정 간격으로 가로 정렬
    private void ArrangeHand()
    {
        int n = handCardUIs.Count;
        for (int i = 0; i < n; i++)
        {
            float x = (i - (n - 1) / 2f) * cardSpacing;
            handCardUIs[i].SetBaseTransform(new Vector2(x, 0f), 0f);
        }
    }

    // 덱 스폰 포인트 위치를 handContainer 로컬 좌표로 변환 (드로우 애니메이션 시작점)
    private Vector2 GetDeckLocalPos()
    {
        if (deckSpawnPoint == null) return new Vector2(-600f, -300f);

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
