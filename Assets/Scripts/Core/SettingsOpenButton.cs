using UnityEngine;
using UnityEngine.UI;

// 설정(톱니바퀴) 버튼에 붙이면 누를 때 SettingsScene을 지금 화면 위에 겹쳐 염
[RequireComponent(typeof(Button))]
public class SettingsOpenButton : MonoBehaviour
{
    private void Awake() => GetComponent<Button>().onClick.AddListener(SettingsController.OpenOverlay);
}
