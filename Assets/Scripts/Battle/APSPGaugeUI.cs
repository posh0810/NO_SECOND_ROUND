using UnityEngine;
using UnityEngine.UI;

public class APSPGaugeUI : MonoBehaviour
{
    [SerializeField] private PlayerBattleStat player;

    [Header("=== Gauge Containers ===")]
    [SerializeField] private Transform apGauge;  // cost_AP/gauge
    [SerializeField] private Transform spGauge;  // cost_SP/gauge

    private Image[] apPips;
    private Image[] spPips;
    private int prevAp = -1;
    private int prevSp = -1;

    private void Start()
    {
        apPips = GetPips(apGauge);
        spPips = GetPips(spGauge);
        Refresh();
    }

    private void Update()
    {
        if (player == null) return;
        if (prevAp == player.currentAp && prevSp == player.currentSp) return;

        prevAp = player.currentAp;
        prevSp = player.currentSp;
        Refresh();
    }

    private void Refresh()
    {
        UpdatePips(apPips, player.currentAp);
        UpdatePips(spPips, player.currentSp);
    }

    // 칸을 반투명으로 만드는 대신 Image를 꺼서 즉시 숨김.
    // GameObject를 끄면 LayoutGroup 때문에 남은 칸들이 당겨지므로 Image만 끈다.
    private void UpdatePips(Image[] pips, int current)
    {
        for (int i = 0; i < pips.Length; i++)
            pips[i].enabled = i < current;
    }

    private Image[] GetPips(Transform container)
    {
        if (container == null) return new Image[0];
        var list = new System.Collections.Generic.List<Image>();
        foreach (Transform child in container)
        {
            var img = child.GetComponent<Image>();
            if (img) list.Add(img);
        }
        return list.ToArray();
    }
}
