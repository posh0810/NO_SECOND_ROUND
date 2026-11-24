using TMPro;
using UnityEngine;

// 텍스트에 붙이면 골드/레벨/체력 등을 자동 표시 (UI 연결 편의용)
[RequireComponent(typeof(TMP_Text))]
public class RunInfoText : MonoBehaviour
{
    public enum Info { Level, Gold, Hp, Round, EnhanceStones, Feathers, ExchangesLeft, DeckCount }

    [SerializeField] private Info info = Info.Level;
    [Tooltip("{0}에 값이 들어감. Level은 'Lv.15(Max)' 형태 문자열")]
    [SerializeField] private string format = "{0}";

    private TMP_Text text;

    private void Awake() => text = GetComponent<TMP_Text>();

    private void Update()
    {
        var gm = GameManager.Instance;
        if (gm == null || text == null) return;
        var b = GameBalance.Instance;
        string v = info switch
        {
            Info.Level => gm.LevelText,
            Info.Gold => gm.run.gold.ToString(),
            Info.Hp => BattleManager.Instance && BattleManager.Instance.Player
                ? $"{BattleManager.Instance.Player.CurrentHp:F0}/{BattleManager.Instance.Player.MaxHp:F0}"
                : $"{gm.PlayerCurrentHp:F0}/{gm.PlayerMaxHp:F0}",
            Info.Round => gm.roundNumber.ToString(),
            Info.EnhanceStones => b.enhanceStone ? gm.run.inventory.CountOf(b.enhanceStone).ToString() : "0",
            Info.Feathers => b.mysticFeather ? gm.run.inventory.CountOf(b.mysticFeather).ToString() : "0",
            Info.ExchangesLeft => BattleManager.Instance ? BattleManager.Instance.ExchangesLeft.ToString() : "-",
            Info.DeckCount => CardHandManager.Instance ? CardHandManager.Instance.DeckCount.ToString() : "-",
            _ => "",
        };
        string s = string.Format(format, v);
        if (text.text != s) text.text = s;
    }
}
