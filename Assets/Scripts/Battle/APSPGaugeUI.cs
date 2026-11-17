using UnityEngine;
using UnityEngine.UI;

public class APSPGaugeUI : MonoBehaviour
{
    [SerializeField] private PlayerBattleStat player;

    [Header("=== Gauge Containers ===")]
    [SerializeField] private Transform apGauge;  // cost_AP/gauge
    [SerializeField] private Transform spGauge;  // cost_SP/gauge

    [Header("=== Colors ===")]
    [SerializeField] private Color apFilled  = Color.white;
    [SerializeField] private Color apEmpty   = new Color(1f, 1f, 1f, 0.2f);
    [SerializeField] private Color spFilled  = Color.white;
    [SerializeField] private Color spEmpty   = new Color(1f, 1f, 1f, 0.2f);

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
        UpdatePips(apPips, player.currentAp, apFilled, apEmpty);
        UpdatePips(spPips, player.currentSp, spFilled, spEmpty);
    }

    private void UpdatePips(Image[] pips, int current, Color filled, Color empty)
    {
        for (int i = 0; i < pips.Length; i++)
            pips[i].color = i < current ? filled : empty;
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
