using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;

// 이벤트 노드 입구 (EventScene_out). 대장장이에 마우스를 올리면 _on 그림, 누르면 대장간(강화) 안으로
// 대장장이 _off 이미지(버튼)에 붙임
public class EventEntranceUI : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    [Tooltip("마우스를 올렸을 때 보여줄 _on 이미지")]
    [SerializeField] private GameObject hoverImage;
    [SerializeField] private string insideScene = "EventScene_in_f";

    private void Start() => SetHover(false);

    public void OnPointerEnter(PointerEventData eventData) => SetHover(true);
    public void OnPointerExit(PointerEventData eventData) => SetHover(false);

    private void SetHover(bool on)
    {
        if (hoverImage) hoverImage.SetActive(on);
    }

    // 대장장이 클릭 → 강화 화면
    public void OnClickEnter() => SceneManager.LoadScene(insideScene);

    // 나가기 → 메인
    public void OnClickExit() => GameManager.Ensure().ReturnToMain();
}
