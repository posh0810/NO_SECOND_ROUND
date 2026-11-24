using UnityEngine;
using UnityEngine.SceneManagement;

// 설정 창 버튼/슬라이더 연결용 (턴제 설정 / 메인 인터페이스 설정 공용)
// 이어하기 → 창 닫기, 포기하기 → 메인으로 돌아가 다음 판, 나가기 → 타이틀
public class SettingsController : MonoBehaviour
{
    [Tooltip("설정 창 루트 (이어하기 누르면 닫힘)")]
    [SerializeField] private GameObject settingsPanel;
    [Tooltip("설정 창이 열려 있는 동안 게임 일시정지")]
    [SerializeField] private bool pauseWhileOpen = false;

    public int BgmVolume => SoundManager.Instance.BgmVolume;
    public int SfxVolume => SoundManager.Instance.SfxVolume;

    public void OnClickOpen()
    {
        if (settingsPanel) settingsPanel.SetActive(true);
        if (pauseWhileOpen) Time.timeScale = 0f;
    }

    // 이어하기
    public void OnClickContinue()
    {
        if (settingsPanel) settingsPanel.SetActive(false);
        if (pauseWhileOpen) Time.timeScale = 1f;
    }

    // 포기하기 (턴제 설정)
    public void OnClickGiveUp()
    {
        Time.timeScale = 1f;
        if (BattleManager.Instance) BattleManager.Instance.OnClickGiveUp();
        else GameManager.Ensure().GiveUp();
    }

    // 나가기 (메인 인터페이스 설정)
    public void OnClickExitToTitle()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(GameBalance.Instance.titleScene);
    }

    // Slider(1~10, Whole Numbers) OnValueChanged에 연결
    public void OnBgmSliderChanged(float value) => SoundManager.Instance.SetBgmVolume(Mathf.RoundToInt(value));
    public void OnSfxSliderChanged(float value) => SoundManager.Instance.SetSfxVolume(Mathf.RoundToInt(value));

    // +/- 버튼 방식일 때
    public void OnClickBgmUp() => SoundManager.Instance.SetBgmVolume(BgmVolume + 1);
    public void OnClickBgmDown() => SoundManager.Instance.SetBgmVolume(BgmVolume - 1);
    public void OnClickSfxUp() => SoundManager.Instance.SetSfxVolume(SfxVolume + 1);
    public void OnClickSfxDown() => SoundManager.Instance.SetSfxVolume(SfxVolume - 1);
}
