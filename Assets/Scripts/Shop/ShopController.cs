using System;
using System.Collections.Generic;
using UnityEngine;

// 상점 씬용. 버튼 OnClick에 OnClickBuy(인덱스) / OnClickExit 연결
public class ShopController : MonoBehaviour
{
    public event Action StockChanged;
    public IReadOnlyList<ItemData> Stock => stock;

    private List<ItemData> stock = new();

    private void Start() => Refresh();

    public void Refresh()
    {
        stock = ShopService.GetStock();
        StockChanged?.Invoke();
    }

    public void OnClickBuy(int index)
    {
        if (index < 0 || index >= stock.Count) return;
        if (ShopService.TryBuy(stock[index])) StockChanged?.Invoke();
    }

    public void OnClickBuyItem(ItemData item)
    {
        if (ShopService.TryBuy(item)) StockChanged?.Invoke();
    }

    public void OnClickExit() => GameManager.Ensure().ReturnToMain();
}
