using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

[Serializable]
public class CardFrameSprite
{
    public CardType type;
    [Tooltip("그림이 없는 카드 틀 (Card_X_on)")]
    public Sprite frame;
    public string displayName;
}

// 이벤트(대장간/강화) 씬
// 왼쪽 칸: 강화할 카드(그림 없는 카드 틀) 또는 장비 / 오른쪽 칸: 강화의 돌(카드) 또는 신비한 깃털(장비)
// 두 칸을 채우고 강화하기 → 카드는 그림이 들어간 궁극기 카드로 바뀜 (종류별 1회, 총 3장), 장비는 단계 +1
public class EventUI : MonoBehaviour
{
    private enum PickMode { Target, Material }

    [Header("=== 모루 칸 ===")]
    [SerializeField] private Button targetSlot;     // Button_Plus_L
    [SerializeField] private Image targetIcon;
    [SerializeField] private TMP_Text targetLabel;
    [SerializeField] private Button materialSlot;   // Button_Plus_R
    [SerializeField] private Image materialIcon;
    [SerializeField] private TMP_Text materialLabel;

    [Header("=== 강화하기 / 안내 ===")]
    [SerializeField] private Button upgradeButton;
    [SerializeField] private TMP_Text messageText;

    [Header("=== 선택창 ===")]
    [SerializeField] private GameObject pickerPanel;
    [SerializeField] private TMP_Text pickerTitle;
    [SerializeField] private Transform pickerGrid;
    [SerializeField] private EventPickEntry entryTemplate;
    [SerializeField] private Button pickerPrev;
    [SerializeField] private Button pickerNext;
    [SerializeField] private Button pickerClose;
    [SerializeField] private int entriesPerPage = 8;

    [Header("=== 결과창 ===")]
    [SerializeField] private GameObject resultPanel;
    [SerializeField] private Image resultImage;
    [SerializeField] private TMP_Text resultTitle;
    [SerializeField] private TMP_Text resultDesc;
    [SerializeField] private Button resultConfirm;

    [Header("=== 그림 ===")]
    [SerializeField] private List<CardFrameSprite> cardFrames = new();

    [Header("런타임 (UI에서 선택)")]
    [SerializeField] private CardData selectedCard;
    [SerializeField] private ItemData selectedEquipment;
    [SerializeField] private ItemData selectedMaterial;

    // 성공 여부, 해금된 궁극기 카드(장비 강화면 null), 강화된 장비(카드면 null)
    public event Action<bool, CardData, ItemData> UpgradeFinished;

    public CardData SelectedCard => selectedCard;
    public ItemData SelectedEquipment => selectedEquipment;
    public ItemData SelectedMaterial => selectedMaterial;

    private readonly List<(Sprite sprite, string label, bool enabled, Action pick)> options = new();
    private readonly List<EventPickEntry> entries = new();
    private PickMode mode;
    private int page;

    private GameBalance B => GameBalance.Instance;
    private bool HasTarget => selectedCard || selectedEquipment;

    private void Awake()
    {
        if (targetSlot) targetSlot.onClick.AddListener(() => OpenPicker(PickMode.Target));
        if (materialSlot) materialSlot.onClick.AddListener(() => OpenPicker(PickMode.Material));
        if (upgradeButton) upgradeButton.onClick.AddListener(OnClickUpgrade);
        if (pickerPrev) pickerPrev.onClick.AddListener(() => ShowPage(page - 1));
        if (pickerNext) pickerNext.onClick.AddListener(() => ShowPage(page + 1));
        if (pickerClose) pickerClose.onClick.AddListener(ClosePicker);
        if (resultConfirm) resultConfirm.onClick.AddListener(CloseResult);
        if (entryTemplate) entryTemplate.gameObject.SetActive(false);
    }

    private void Start()
    {
        GameManager.Ensure();
        if (pickerPanel) pickerPanel.SetActive(false);
        if (resultPanel) resultPanel.SetActive(false);
        Refresh();
    }

    // ───────── 선택 (코드에서도 호출 가능) ─────────

    // 강화 슬롯에 카드 올리기
    public void SelectCard(CardData card)
    {
        selectedCard = card;
        selectedEquipment = null;
        if (selectedMaterial && selectedMaterial != B.enhanceStone) selectedMaterial = null;
        Refresh();
    }

    // 강화 슬롯에 장비 올리기
    public void SelectEquipment(ItemData item)
    {
        selectedEquipment = item;
        selectedCard = null;
        if (selectedMaterial && selectedMaterial != B.mysticFeather) selectedMaterial = null;
        Refresh();
    }

    public void SelectMaterial(ItemData material)
    {
        selectedMaterial = material;
        // 재료와 맞지 않는 대상은 내림
        if (material == B.enhanceStone) selectedEquipment = null;
        else if (material == B.mysticFeather) selectedCard = null;
        Refresh();
    }

    public void ClearSlots()
    {
        selectedCard = null;
        selectedEquipment = null;
        selectedMaterial = null;
        Refresh();
    }

    public bool CanUpgrade => selectedCard
        ? selectedMaterial == B.enhanceStone && UpgradeService.CanUpgradeCard(selectedCard)
        : selectedEquipment && selectedMaterial == B.mysticFeather && UpgradeService.CanUpgradeEquipment(selectedEquipment);

    // ───────── 강화하기 ─────────

    public void OnClickUpgrade()
    {
        if (!HasTarget) { SetMessage("강화할 카드나 장비를 올려주세요."); return; }
        if (!selectedMaterial) { SetMessage(selectedCard ? "강화의 돌을 올려주세요." : "신비한 깃털을 올려주세요."); return; }

        if (selectedCard)
        {
            if (selectedMaterial != B.enhanceStone) { SetMessage("카드는 강화의 돌로 강화합니다."); return; }
            var ultimate = UpgradeService.TryUpgradeCard(selectedCard);
            UpgradeFinished?.Invoke(ultimate != null, ultimate, null);
            if (ultimate == null) { SetMessage(CardFailReason(selectedCard.cardType)); return; }

            // 강화한 카드에 그림이 들어간 궁극기 카드로 교체
            if (targetIcon) { targetIcon.sprite = ultimate.cardArt; targetIcon.enabled = ultimate.cardArt; }
            ShowResult(ultimate.cardArt, $"{FrameOf(ultimate.cardType)?.displayName ?? ultimate.cardType.ToString()} 궁극기 획득!",
                string.IsNullOrEmpty(ultimate.description) ? "강화한 카드가 궁극기 능력을 가진 카드가 되었습니다." : ultimate.description);
        }
        else
        {
            if (selectedMaterial != B.mysticFeather) { SetMessage("장비는 신비한 깃털로 강화합니다."); return; }
            var item = selectedEquipment;
            bool ok = UpgradeService.TryUpgradeEquipment(item);
            UpgradeFinished?.Invoke(ok, null, ok ? item : null);
            if (!ok) { SetMessage(EquipFailReason(item)); return; }

            int lv = UpgradeService.EquipLevel(item);
            float mul = 1f + lv * B.equipUpgradeStatBonus;
            ShowResult(item.iconSelected ? item.iconSelected : item.icon, $"{item.itemName} +{lv} 강화 성공!",
                StatLine(item, mul));
        }
    }

    public void OnClickExit()
    {
        SceneManager.LoadScene(GameBalance.Instance.mainScene);
    }

    // ───────── 선택창 ─────────

    private void OpenPicker(PickMode m)
    {
        mode = m;
        options.Clear();
        var gm = GameManager.Ensure();

        if (m == PickMode.Target)
        {
            if (pickerTitle) pickerTitle.text = "강화할 카드 / 장비 선택";
            foreach (var type in UpgradeService.OwnedCardTypes())
            {
                var card = UpgradeService.UltimateCardOf(type);
                var f = FrameOf(type);
                bool done = gm.IsUltimateUnlocked(type);
                string name = f?.displayName ?? type.ToString();
                options.Add((f?.frame, done ? $"{name}\n(강화 완료)" : name, !done && card, () => SelectCard(card)));
            }
            foreach (var item in UpgradeService.OwnedEquipment())
            {
                int lv = UpgradeService.EquipLevel(item);
                bool max = UpgradeService.IsEquipMaxed(item);
                options.Add((item.icon, max ? $"{item.itemName} +{lv}\n(최대)" : $"{item.itemName} +{lv}", !max, () => SelectEquipment(item)));
            }
            if (options.Count == 0) SetMessage("강화할 수 있는 카드나 장비가 없습니다.");
        }
        else
        {
            if (pickerTitle) pickerTitle.text = "재료 선택";
            // 대상이 정해졌으면 그에 맞는 재료만
            if (!selectedEquipment) AddMaterialOption(B.enhanceStone);
            if (!selectedCard) AddMaterialOption(B.mysticFeather);
        }

        if (pickerPanel) pickerPanel.SetActive(true);
        ShowPage(0);
    }

    private void AddMaterialOption(ItemData mat)
    {
        if (mat == null) return;
        int have = GameManager.Ensure().run.inventory.CountOf(mat);
        options.Add((mat.icon, $"{mat.itemName} x{have}", have > 0, () => SelectMaterial(mat)));
    }

    private void ShowPage(int p)
    {
        int pages = Mathf.Max(1, Mathf.CeilToInt(options.Count / (float)Mathf.Max(1, entriesPerPage)));
        page = Mathf.Clamp(p, 0, pages - 1);

        // 필요한 만큼 칸 만들기
        while (entries.Count < entriesPerPage && entryTemplate && pickerGrid)
        {
            var e = Instantiate(entryTemplate, pickerGrid);
            e.name = $"Entry_{entries.Count}";
            entries.Add(e);
        }

        for (int i = 0; i < entries.Count; i++)
        {
            int idx = page * entriesPerPage + i;
            bool has = idx < options.Count;
            entries[i].gameObject.SetActive(has);
            if (!has) continue;
            var o = options[idx];
            entries[i].Set(o.sprite, o.label, o.enabled, () => { o.pick(); ClosePicker(); });
        }

        if (pickerPrev) pickerPrev.gameObject.SetActive(page > 0);
        if (pickerNext) pickerNext.gameObject.SetActive(page < pages - 1);
    }

    private void ClosePicker()
    {
        if (pickerPanel) pickerPanel.SetActive(false);
    }

    // ───────── 결과창 ─────────

    private void ShowResult(Sprite sprite, string title, string desc)
    {
        if (resultImage) { resultImage.sprite = sprite; resultImage.enabled = sprite; resultImage.preserveAspect = true; }
        if (resultTitle) resultTitle.text = title;
        if (resultDesc) resultDesc.text = desc;
        if (resultPanel) resultPanel.SetActive(true);
        SetMessage("");
    }

    private void CloseResult()
    {
        if (resultPanel) resultPanel.SetActive(false);
        ClearSlots();
    }

    // ───────── 표시 갱신 ─────────

    private void Refresh()
    {
        // 왼쪽 칸
        Sprite tSprite = null; string tText = "";
        if (selectedCard)
        {
            var f = FrameOf(selectedCard.cardType);
            tSprite = f?.frame;
            tText = f?.displayName ?? selectedCard.cardType.ToString();
        }
        else if (selectedEquipment)
        {
            tSprite = selectedEquipment.icon;
            tText = $"{selectedEquipment.itemName} +{UpgradeService.EquipLevel(selectedEquipment)}";
        }
        SetSlot(targetSlot, targetIcon, targetLabel, tSprite, tText);

        // 오른쪽 칸
        string mText = selectedMaterial
            ? $"{selectedMaterial.itemName} x{GameManager.Ensure().run.inventory.CountOf(selectedMaterial)}" : "";
        SetSlot(materialSlot, materialIcon, materialLabel, selectedMaterial ? selectedMaterial.icon : null, mText);

        if (upgradeButton) upgradeButton.interactable = CanUpgrade;
        SetMessage(Hint());
    }

    // 비어 있으면 + 표시, 채워지면 + 숨기고 아이콘 표시
    private static void SetSlot(Button slot, Image icon, TMP_Text label, Sprite sprite, string text)
    {
        bool filled = sprite != null || !string.IsNullOrEmpty(text);
        if (slot && slot.targetGraphic) slot.targetGraphic.color = filled ? Color.clear : Color.white;
        if (icon)
        {
            icon.sprite = sprite;
            icon.enabled = sprite != null;
            icon.preserveAspect = true;
        }
        if (label) label.text = text;
    }

    private string Hint()
    {
        if (!HasTarget && !selectedMaterial) return "왼쪽에 카드나 장비, 오른쪽에 재료를 올려주세요.";
        if (!HasTarget) return "왼쪽 칸에 강화할 카드나 장비를 올려주세요.";
        if (!selectedMaterial) return selectedCard ? "오른쪽 칸에 강화의 돌을 올려주세요." : "오른쪽 칸에 신비한 깃털을 올려주세요.";
        if (selectedCard) return UpgradeService.CanUpgradeCard(selectedCard) ? "" : CardFailReason(selectedCard.cardType);
        return UpgradeService.CanUpgradeEquipment(selectedEquipment) ? "" : EquipFailReason(selectedEquipment);
    }

    private string CardFailReason(CardType type)
    {
        var gm = GameManager.Ensure();
        if (gm.IsUltimateUnlocked(type)) return "이미 강화한 카드입니다.";
        if (UpgradeService.UltimateCardOf(type) == null) return "이 카드는 강화할 수 없습니다.";
        if (!gm.run.inventory.Has(B.enhanceStone, B.stonePerUltimateUnlock)) return $"강화의 돌이 부족합니다. (필요 {B.stonePerUltimateUnlock}개)";
        return "강화할 수 없습니다.";
    }

    private string EquipFailReason(ItemData item)
    {
        if (UpgradeService.IsEquipMaxed(item)) return "이미 최대 단계까지 강화한 장비입니다.";
        if (!GameManager.Ensure().run.inventory.Has(B.mysticFeather, B.featherPerEquipUpgrade))
            return $"신비한 깃털이 부족합니다. (필요 {B.featherPerEquipUpgrade}개)";
        return "강화할 수 없습니다.";
    }

    private static string StatLine(ItemData item, float mul)
    {
        var parts = new List<string>();
        if (item.attackBonus != 0) parts.Add($"공격력 +{item.attackBonus * mul:0.#}");
        if (item.defenseBonus != 0) parts.Add($"방어력 +{item.defenseBonus * mul:0.#}");
        if (item.maxHpBonus != 0) parts.Add($"최대 체력 +{item.maxHpBonus * mul:0.#}");
        return parts.Count > 0 ? string.Join("   ", parts) : "장비 능력치가 강화되었습니다.";
    }

    private void SetMessage(string s)
    {
        if (messageText) messageText.text = s ?? "";
    }

    private CardFrameSprite FrameOf(CardType type) => cardFrames.Find(f => f != null && f.type == type);
}
