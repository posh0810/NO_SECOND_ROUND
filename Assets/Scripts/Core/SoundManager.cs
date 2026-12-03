using System;
using UnityEngine;

// 배경음악 / 효과음 볼륨 (1~10). PlayerPrefs에 저장, 씬 넘어가도 유지
public class SoundManager : MonoBehaviour
{
    private static SoundManager instance;
    public static SoundManager Instance
    {
        get
        {
            if (instance == null)
            {
                var go = new GameObject("SoundManager");
                instance = go.AddComponent<SoundManager>();
            }
            return instance;
        }
    }

    private const string BgmKey = "BgmVolume";
    private const string SfxKey = "SfxVolume";

    public event Action<int, int> VolumeChanged; // bgm, sfx

    private AudioSource bgmSource;
    private AudioSource sfxSource;

    public int BgmVolume { get; private set; }
    public int SfxVolume { get; private set; }

    private void Awake()
    {
        if (instance != null && instance != this) { Destroy(gameObject); return; }
        instance = this;
        DontDestroyOnLoad(gameObject);

        bgmSource = gameObject.AddComponent<AudioSource>();
        bgmSource.loop = true;
        bgmSource.playOnAwake = false;
        sfxSource = gameObject.AddComponent<AudioSource>();
        sfxSource.playOnAwake = false;

        var b = GameBalance.Instance;
        BgmVolume = PlayerPrefs.GetInt(BgmKey, b.defaultBgmVolume);
        SfxVolume = PlayerPrefs.GetInt(SfxKey, b.defaultSfxVolume);
        Apply();
    }

    public float BgmLinear => BgmVolume / 10f;
    public float SfxLinear => SfxVolume / 10f;

    public void SetBgmVolume(int v)
    {
        BgmVolume = Mathf.Clamp(v, 1, 10);
        PlayerPrefs.SetInt(BgmKey, BgmVolume);
        Apply();
    }

    public void SetSfxVolume(int v)
    {
        SfxVolume = Mathf.Clamp(v, 1, 10);
        PlayerPrefs.SetInt(SfxKey, SfxVolume);
        Apply();
    }

    private void Apply()
    {
        if (bgmSource) bgmSource.volume = BgmLinear;
        if (sfxSource) sfxSource.volume = SfxLinear;
        VolumeChanged?.Invoke(BgmVolume, SfxVolume);
    }

    // 같은 곡이면 처음부터 다시 틀지 않음. null이면 배경음 끔
    public void PlayBgm(AudioClip clip)
    {
        if (bgmSource.clip == clip && (clip == null || bgmSource.isPlaying)) return;
        bgmSource.clip = clip;
        if (clip) bgmSource.Play();
        else bgmSource.Stop();
    }

    public AudioClip CurrentBgm => bgmSource ? bgmSource.clip : null;

    public void PlaySfx(AudioClip clip) => PlaySfx(clip, 1f);

    // volumeScale: 클립별 크기 (설정 효과음 볼륨은 sfxSource.volume에 이미 반영됨)
    public void PlaySfx(AudioClip clip, float volumeScale)
    {
        if (clip) sfxSource.PlayOneShot(clip, Mathf.Clamp01(volumeScale));
    }

    // ───────── 씬별 배경음 ─────────

    // 게임 시작 시 자동 생성 + 씬이 바뀔 때마다 GameBalance의 씬 배경음 재생
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Boot()
    {
        var sm = Instance;
        UnityEngine.SceneManagement.SceneManager.sceneLoaded -= sm.OnSceneLoaded;
        UnityEngine.SceneManagement.SceneManager.sceneLoaded += sm.OnSceneLoaded;
        sm.PlayBgm(GameBalance.Instance.BgmForScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene().name));
    }

    private void OnSceneLoaded(UnityEngine.SceneManagement.Scene scene, UnityEngine.SceneManagement.LoadSceneMode mode)
    {
        // 설정/가방/전투 연출처럼 겹쳐 여는 씬은 배경음 유지
        if (mode != UnityEngine.SceneManagement.LoadSceneMode.Single) return;
        PlayBgm(GameBalance.Instance.BgmForScene(scene.name));
    }

    private void OnDestroy()
    {
        if (instance == this) UnityEngine.SceneManagement.SceneManager.sceneLoaded -= OnSceneLoaded;
    }
}
