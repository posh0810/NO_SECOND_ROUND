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

    public void PlayBgm(AudioClip clip)
    {
        if (clip == null || bgmSource.clip == clip) return;
        bgmSource.clip = clip;
        bgmSource.Play();
    }

    public void PlaySfx(AudioClip clip) => PlaySfx(clip, 1f);

    // volumeScale: 클립별 크기 (설정 효과음 볼륨에 곱해짐)
    public void PlaySfx(AudioClip clip, float volumeScale)
    {
        if (clip) sfxSource.PlayOneShot(clip, SfxLinear * Mathf.Clamp01(volumeScale));
    }
}
