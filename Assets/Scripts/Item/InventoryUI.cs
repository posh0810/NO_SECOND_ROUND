using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// 가방 화면 (InventoryScene). 메인/전투 화면 위에 겹쳐 열림 (InventoryUI.OpenOverlay)
// 칸을 누르면 아래에 이름/설명, 장비는 '장착', 포션은 전투 중 내 턴에 '사용'
public class InventoryUI : MonoBehaviour
{
    public const string SceneName = "InventoryScene";

    [Header("=== 칸 ===")]
    [SerializeField] private Transform grid;
    [SerializeField] private InventorySlotUI slotTemplate;
    [SerializeField] private int slotsPerPage = 15;
    [SerializeField] private Button prevButton;
    [SerializeField] private Button nextButton;

    [Header("=== 정보 ===")]
    [SerializeField] private TMP_Text goldText;
    [SerializeField] private TMP_Text nameText;
    [SerializeField] private TMP_Text descText;
    [SerializeField] private Button actionButton;
    [SerializeField] private TMP_Text actionLabel;

    [Header("=== 닫기 ===")]
    [SerializeField] private Button closeButton;
    [SerializeField] private bool pauseWhileOpen = true;

    private readonly List<InventorySlotUI> slots = new();
    private int page;
    private int selected = -1;
    private static float timeScaleBeforeOpen = 1f;

    public static bool IsOpen => SceneManager.GetSceneByName(SceneName).isLoaded;

    public static void OpenOverlay()
    {
        if (IsOpen) return;
        SceneManager.LoadSceneAsync(SceneName, LoadSceneMode.Additive);
    }

    private bool IsOverlay => gameObject.scene.name == SceneName && SceneManager.GetActiveScene() != gameObject.scene;
    private Inventory Bag => GameManager.Ensure().run.inventory;

    private void Awake()
    {
        if (IsOverlay)
        {
            // 아래 씬을 가리지 않도록 이 씬의 카메라/오디오 리스너/중복 EventSystem은 끔
            foreach (var root in gameObject.scene.GetRootGameObjects())
            {
                foreach (var cam in root.GetComponentsInChildren<Camera>(true)) cam.enabled = false;
                foreach (var al in root.GetComponentsInChildren<AudioListener>(true)) al.enabled = false;
            }
            foreach (var es in FindObjectsByType<EventSystem>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
                if (es.gameObject.scene == gameObject.scene && EventSystem.current != null && EventSystem.current != es)
                    es.gameObject.SetActive(false);
            if (pauseWhileOpen) { timeScaleBeforeOpen = Time.timeScale; Time.timeScale = 0f; }
        }

        if (slotTemplate) slotTemplate.gameObject.SetActive(false);
        if (prevButton) prevButton.onClick.AddListener(() => ShowPage(page - 1));
        if (nextButton) nextButton.onClick.AddListener(() => ShowPage(page + 1));
        if (closeButton) closeButton.onClick.AddListener(Close);
        if (actionButton) actionButton.onClick.AddListener(OnClickAction);
    }

    private void Start()
    {
        Bag.Changed += Refresh;
        ShowPage(0);
    }

    private void OnDestroy()
    {
        var gm = GameManager.Instance;
        if (gm) gm.run.inventory.Changed -= Refresh;
    }

    private int PageCount => Mathf.Max(1, Mathf.CeilToInt(Bag.Slots.Count / (float)Mathf.Max(1, slotsPerPage)));

    private void ShowPage(int p)
    {
        page = Mathf.Clamp(p, 0, PageCount - 1);
        Refresh();
    }

    private void Refresh()
    {
        var gm = GameManager.Ensure();
        var bag = Bag.Slots;

        while (slots.Count < slotsPerPage && slotTemplate && grid)
        {
            var s = Instantiate(slotTemplate, grid);
            s.name = $"Slot_{slots.Count}";
            slots.Add(s);
        }

        for (int i = 0; i < slots.Count; i++)
        {
            int index = page * slotsPerPage + i;
            bool exists = index < bag.Count;
            slots[i].gameObject.SetActive(exists);
            if (!exists) continue;
            var s = bag[index];
            slots[i].Set(s.IsEmpty ? null : s.item, s.count, Tag(s.item), index == selected, () => Select(index));
        }

        if (prevButton) prevButton.gameObject.SetActive(page > 0);
        if (nextButton) nextButton.gameObject.SetActive(page < PageCount - 1);
        if (goldText) goldText.text = $"골드 {gm.run.gold}";
        ShowDetail();
    }

    // 칸 오른쪽 위 표시: 장착 중 / 강화 단계
    private string Tag(ItemData item)
    {
        if (item == null) return "";
        var run = GameManager.Ensure().run;
        if (!item.IsEquipment) return "";
        int lv = run.EquipUpgradeLevel(item);
        string up = lv > 0 ? $"+{lv}" : "";
        bool equipped = run.weapon == item || run.armor == item;
        return equipped ? (up.Length > 0 ? $"장착 {up}" : "장착") : up;
    }

    private void Select(int index)
    {
        selected = index;
        Refresh();
    }

    private ItemData SelectedItem
    {
        get
        {
            var bag = Bag.Slots;
            return selected >= 0 && selected < bag.Count && !bag[selected].IsEmpty ? bag[selected].item : null;
        }
    }

    private void ShowDetail()
    {
        var item = SelectedItem;
        if (nameText) nameText.text = item ? item.itemName : "아이템을 눌러 정보를 확인하세요";
        if (descText) descText.text = item ? Describe(item) : "";

        string action = ActionFor(item);
        if (actionButton) actionButton.gameObject.SetActive(action != null);
        if (actionLabel && action != null) actionLabel.text = action;
    }

    private static string Describe(ItemData item)
    {
        var gm = GameManager.Ensure();
        var parts = new List<string>();
        if (item.IsEquipment)
        {
            // 장비는 강화 단계가 반영된 실제 능력치로 표시 (설명 문구 대신)
            var stats = new List<string>();
            if (item.attackBonus != 0) stats.Add($"공격력 +{gm.EquipStat(item, i => i.attackBonus):0.#}");
            if (item.defenseBonus != 0) stats.Add($"방어력 +{gm.EquipStat(item, i => i.defenseBonus):0.#}");
            if (item.maxHpBonus != 0) stats.Add($"최대 체력 +{gm.EquipStat(item, i => i.maxHpBonus):0.#}");
            if (stats.Count > 0) parts.Add(string.Join("   ", stats));
            else if (!string.IsNullOrEmpty(item.description)) parts.Add(item.description);
        }
        else if (!string.IsNullOrEmpty(item.description)) parts.Add(item.description);
        else if (item.itemType == ItemType.Consumable)
        {
            if (item.healPercent > 0) parts.Add($"체력 {item.healPercent * 100f:0}% 회복");
            if (item.apRestore > 0) parts.Add($"AP {item.apRestore} 회복");
        }
        if (item.itemType == ItemType.Consumable && BattleManager.Instance == null) parts.Add("(전투 중 내 턴에 사용할 수 있어요)");
        return string.Join("\n", parts);
    }

    // 버튼 문구. null이면 버튼 숨김
    private static string ActionFor(ItemData item)
    {
        if (item == null) return null;
        var run = GameManager.Ensure().run;
        if (item.IsEquipment) return run.weapon == item || run.armor == item ? null : "장착";
        if (item.itemType == ItemType.Consumable)
        {
            var bm = BattleManager.Instance;
            return bm != null && bm.currentState == BattleState.PlayerTurn ? "사용" : null;
        }
        return null;
    }

    private void OnClickAction()
    {
        var item = SelectedItem;
        if (item == null) return;
        if (item.IsEquipment) GameManager.Ensure().Equip(item);
        else if (item.itemType == ItemType.Consumable && BattleManager.Instance) BattleManager.Instance.UseItem(item);
        if (SelectedItem == null) selected = -1; // 다 쓰면 선택 해제
        Refresh();
    }

    public void Close()
    {
        if (IsOverlay)
        {
            if (pauseWhileOpen) Time.timeScale = timeScaleBeforeOpen;
            SceneManager.UnloadSceneAsync(gameObject.scene);
        }
        else GameManager.Ensure().ReturnToMain();
    }
}
