using UnityEngine;

public class AudioManager : MonoBehaviour
{
    public static AudioManager Instance;

    [Header("BGM")]
    public AudioClip bgmClip;
    private AudioSource audioSource;
    private bool isBGMOn = true;

    void Awake()
    {
        
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }
        else
        {
            Destroy(gameObject);
            return;
        }

        audioSource = GetComponent<AudioSource>();
        audioSource.clip = bgmClip;
        audioSource.loop = true;
        PlayBGM();
    }

    public void PlayBGM()
    {
        if (isBGMOn && !audioSource.isPlaying)
        {
            audioSource.Play();
        }
    }

    public void StopBGM()
    {
        audioSource.Stop();
    }

    // 切換開關
    public void ToggleBGM()
    {
        isBGMOn = !isBGMOn;

        if (isBGMOn)
        {
            audioSource.Play();
        }
        else
        {
            audioSource.Stop();
        }
    }

    // 直接設定開關（給按鈕用）
    public void SetBGM(bool on)
    {
        isBGMOn = on;
        if (on)
            audioSource.Play();
        else
            audioSource.Stop();
    }
}