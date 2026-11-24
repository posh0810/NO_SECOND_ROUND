using UnityEngine;
using UnityEngine.SceneManagement;

public class TitleUI : MonoBehaviour
{
    // 시작하기: 새 판을 시작하고 처음 스토리(컷 만화) → 메인
    public void OnClickStartButton()
    {
        if (GameManager.Instance != null) GameManager.Instance.NewRun();
        var b = GameBalance.Instance;
        StoryUI.ReturnToMainAfterStory = true;
        SceneManager.LoadScene(b.playStoryOnStart && !string.IsNullOrEmpty(b.storyScene) ? b.storyScene : b.mainScene);
    }

    // 나가기: 게임 종료
    public void OnClickExitButton()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}
