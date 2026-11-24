using UnityEngine;
using UnityEngine.SceneManagement;

// 스토리(컷 만화) 씬. 마지막 컷의 다음/건너뛰기 버튼에 OnClickFinish 연결
public class StoryUI : MonoBehaviour
{
    public static bool ReturnToMainAfterStory = true;

    [Tooltip("컷 이미지들 (순서대로). 비워 두면 컷 넘기기 없이 OnClickFinish만 사용")]
    [SerializeField] private GameObject[] cuts;
    private int index;

    private void Start() => ShowCut(0);

    private void ShowCut(int i)
    {
        index = i;
        if (cuts == null) return;
        for (int c = 0; c < cuts.Length; c++)
            if (cuts[c]) cuts[c].SetActive(c == i);
    }

    // 다음 컷. 마지막 컷이면 메인으로
    public void OnClickNext()
    {
        if (cuts == null || index >= cuts.Length - 1) OnClickFinish();
        else ShowCut(index + 1);
    }

    public void OnClickFinish()
    {
        SceneManager.LoadScene(GameBalance.Instance.mainScene);
    }
}
