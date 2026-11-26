using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// 설정 창 (SettingsScene). 다른 씬 위에 겹쳐 열림 (SettingsController.OpenOverlay)
// 이어하기 → 설정 씬만 닫고 원래 화면으로, 포기하기 → 메인으로 돌아가 다음 판, 나가기 → 타이틀
public class SettingsController : MonoBehaviour
{
    public const string SceneName = "SettingsScene";

    [Tooltip("같은 씬 안의 패널 방식일 때 설정 창 루트 (겹쳐 여는 방식이면 비워 둠)")]
    [SerializeField] private GameObject settingsPanel;
    [Tooltip("설정 창이 열려 있는 동안 게임 일시정지")]
    [SerializeField] private bool pauseWhileOpen = true;

    [Header("=== 볼륨 바 (1~10단계) ===")]
    [SerializeField] private Scrollbar bgmBar;
    [SerializeField] private Scrollbar sfxBar;

    public int BgmVolume => SoundManager.Instance.BgmVolume;
    public int SfxVolume => SoundManager.Instance.SfxVolume;

    public static bool IsOpen => SceneManager.GetSceneByName(SceneName).isLoaded;

    private static float timeScaleBeforeOpen = 1f;

    // 설정 버튼에서 호출: 지금 화면 위에 설정 씬을 겹쳐 염
    public static void OpenOverlay()
    {
        if (IsOpen) return;
        SceneManager.LoadSceneAsync(SceneName, LoadSceneMode.Additive);
    }

    // 다른 씬 위에 겹쳐 열린 상태인지 (설정 씬을 단독 실행한 경우는 false)
    private bool IsOverlay => gameObject.scene.name == SceneName && SceneManager.GetActiveScene() != gameObject.scene;

    private void Awake()
    {
        if (!IsOverlay) return;

        // 아래 씬을 가리지 않도록 설정 씬의 카메라/오디오 리스너는 끔
        foreach (var root in gameObject.scene.GetRootGameObjects())
        {
            foreach (var cam in root.GetComponentsInChildren<Camera>(true)) cam.enabled = false;
            foreach (var al in root.GetComponentsInChildren<AudioListener>(true)) al.enabled = false;
        }
        // EventSystem이 둘이면 입력이 꼬이므로 아래 씬 것이 있으면 설정 씬 것은 끔
        foreach (var es in FindObjectsByType<EventSystem>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
            if (es.gameObject.scene == gameObject.scene && EventSystem.current != null && EventSystem.current != es)
                es.gameObject.SetActive(false);

        if (pauseWhileOpen)
        {
            timeScaleBeforeOpen = Time.timeScale;
            Time.timeScale = 0f;
        }
    }

    private void Start()
    {
        InitBar(bgmBar, BgmVolume, OnBgmBarChanged);
        InitBar(sfxBar, SfxVolume, OnSfxBarChanged);
    }

    private static void InitBar(Scrollbar bar, int volume, UnityEngine.Events.UnityAction<float> onChanged)
    {
        if (bar == null) return;
        bar.numberOfSteps = 10;
        bar.SetValueWithoutNotify((volume - 1) / 9f);
        bar.onValueChanged.AddListener(onChanged);
    }

    public void OnClickOpen()
    {
        if (settingsPanel) settingsPanel.SetActive(true);
        else OpenOverlay();
        if (settingsPanel && pauseWhileOpen) Time.timeScale = 0f;
    }

    // 이어하기
    public void OnClickContinue()
    {
        if (IsOverlay)
        {
            if (pauseWhileOpen) Time.timeScale = timeScaleBeforeOpen;
            SceneManager.UnloadSceneAsync(gameObject.scene);
            return;
        }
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

    // 스크롤바(0~1, 10단계) → 볼륨 1~10
    public void OnBgmBarChanged(float value) => SoundManager.Instance.SetBgmVolume(1 + Mathf.RoundToInt(value * 9f));
    public void OnSfxBarChanged(float value) => SoundManager.Instance.SetSfxVolume(1 + Mathf.RoundToInt(value * 9f));

    // Slider(1~10, Whole Numbers) OnValueChanged에 연결
    public void OnBgmSliderChanged(float value) => SoundManager.Instance.SetBgmVolume(Mathf.RoundToInt(value));
    public void OnSfxSliderChanged(float value) => SoundManager.Instance.SetSfxVolume(Mathf.RoundToInt(value));

    // +/- 버튼 방식일 때
    public void OnClickBgmUp() => SoundManager.Instance.SetBgmVolume(BgmVolume + 1);
    public void OnClickBgmDown() => SoundManager.Instance.SetBgmVolume(BgmVolume - 1);
    public void OnClickSfxUp() => SoundManager.Instance.SetSfxVolume(SfxVolume + 1);
    public void OnClickSfxDown() => SoundManager.Instance.SetSfxVolume(SfxVolume - 1);
}
