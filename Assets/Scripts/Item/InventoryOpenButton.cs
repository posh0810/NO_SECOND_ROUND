using UnityEngine;
using UnityEngine.UI;

// 가방 버튼에 붙이면 누를 때 InventoryScene을 지금 화면 위에 겹쳐 염
[RequireComponent(typeof(Button))]
public class InventoryOpenButton : MonoBehaviour
{
    private void Awake() => GetComponent<Button>().onClick.AddListener(InventoryUI.OpenOverlay);
}
