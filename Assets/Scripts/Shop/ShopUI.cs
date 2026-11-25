using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 상점 화면. 한 페이지에 아이템 2개
// 1쪽: 갑옷 + 무기 (현재 라운드 단계) / 2쪽: HP·AP 물약 / 3쪽: 카드 2종 / 4쪽: 카드 1종
// 아이템을 한 번 누르면 선택, 선택된 아이템을 다시 누르면 구매
public class ShopUI : MonoBehaviour
{
    [Header("=== 아이템 칸 (한 페이지 2개) ===")]
    [SerializeField] private ShopItemSlot[] slots;

    [Header("=== 페이지 넘기기 ===")]
    [SerializeField] private Button nextButton;
    [SerializeField] private Button prevButton;

    [Header("=== 골드 표시 ===")]
    [SerializeField] private TMP_Text goldText;

    [Header("=== 나가기 ===")]
    [SerializeField] private Button exitButton;

    private readonly List<List<ItemData>> pages = new();
    private int page;
    private ShopItemSlot selected;

    public int Page => page;
    public int PageCount => pages.Count;

    private void Awake()
    {
        foreach (var s in slots) if (s) s.Init(this);
        if (nextButton) nextButton.onClick.AddListener(NextPage);
        if (prevButton) prevButton.onClick.AddListener(PrevPage);
        if (exitButton) exitButton.onClick.AddListener(OnClickExit);
    }

    private void Start()
    {
        GameManager.Ensure();
        BuildPages();
        ShowPage(0);
    }

    private void BuildPages()
    {
        var b = GameBalance.Instance;
        int round = GameManager.Instance.roundNumber;
        ItemData Tier(List<ItemData> list) => list != null && list.Count > 0 ? list[Mathf.Clamp(round - 1, 0, list.Count - 1)] : null;

        var cards = new List<ItemData>();
        if (b.instinctCardUnlock) cards.Add(b.instinctCardUnlock);
        if (b.boxingCardUnlock) cards.Add(b.boxingCardUnlock);
        if (b.aikidoCardUnlock) cards.Add(b.aikidoCardUnlock);

        pages.Clear();
        AddPage(Tier(b.armors), Tier(b.weapons));
        AddPage(b.hpPotion, b.apPotion);
        for (int i = 0; i < cards.Count; i += 2)
            AddPage(cards[i], i + 1 < cards.Count ? cards[i + 1] : null);
    }

    private void AddPage(ItemData a, ItemData b)
    {
        if (a == null && b == null) return;
        pages.Add(new List<ItemData> { a, b });
    }

    public void ShowPage(int index)
    {
        if (pages.Count == 0) return;
        page = Mathf.Clamp(index, 0, pages.Count - 1);
        Deselect();
        var items = pages[page];
        for (int i = 0; i < slots.Length; i++)
            if (slots[i]) slots[i].SetItem(i < items.Count ? items[i] : null);

        if (nextButton) nextButton.interactable = page < pages.Count - 1;
        if (prevButton) prevButton.interactable = page > 0;
        RefreshGold();
    }

    public void NextPage() => ShowPage(page + 1);
    public void PrevPage() => ShowPage(page - 1);

    public void OnSlotClicked(ShopItemSlot slot)
    {
        if (slot == null || slot.Item == null) return;

        // 처음 누르면 선택
        if (selected != slot)
        {
            Deselect();
            selected = slot;
            slot.SetSelected(true);
            return;
        }

        // 선택된 아이템을 다시 누르면 구매 시도
        var item = slot.Item;
        var gm = GameManager.Instance;
        if (ShopService.IsSoldOut(item))
            Debug.Log($"이미 보유한 아이템입니다: {item.itemName}");
        else if (gm.run.gold < item.price)
            Debug.Log($"골드가 부족합니다. ({item.itemName} 가격 {item.price}G / 보유 {gm.run.gold}G)");
        else if (!ShopService.TryBuy(item))
            Debug.Log($"가방에 빈 칸이 없어 구매할 수 없습니다: {item.itemName}");

        Deselect();
        RefreshGold();
    }

    private void Deselect()
    {
        if (selected) selected.SetSelected(false);
        selected = null;
    }

    private void RefreshGold()
    {
        if (goldText && GameManager.Instance) goldText.text = GameManager.Instance.run.gold.ToString();
    }

    public void OnClickExit() => GameManager.Ensure().ReturnToMain();
}
