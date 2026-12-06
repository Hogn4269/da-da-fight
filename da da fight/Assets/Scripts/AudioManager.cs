using UnityEngine;

public class AudioManager : MonoBehaviour
{
    public enum Sfx
    {
        Shoot,
        EnemyHit,
        PlayerHit,
        Explosion,
        Victory,
        GameOver,
        BossSpawn,
        LevelUp
    }

    public static AudioManager Instance;

    [Header("BGM")]
    public AudioClip bgmClip;
    private AudioSource audioSource;
    private bool isBGMOn = true;

    [Header("SFX placeholders")]
    [Tooltip("Assign a short attack clip. No shoot clip is in the repo yet.")]
    public AudioClip shootClip;
    [Tooltip("Assign a hit clip. No enemy-hit clip is in the repo yet.")]
    public AudioClip enemyHitClip;
    [Tooltip("Assign a player hurt clip. No player-hit clip is in the repo yet.")]
    public AudioClip playerHitClip;
    [Tooltip("Assign a death / nova clip. No explosion clip is in the repo yet.")]
    public AudioClip explosionClip;
    [Tooltip("Assign a victory sting. No victory clip is in the repo yet.")]
    public AudioClip victoryClip;
    [Tooltip("Assign a game-over sting. No game-over clip is in the repo yet.")]
    public AudioClip gameOverClip;
    [Tooltip("Assign a boss entrance clip. No boss-spawn clip is in the repo yet.")]
    public AudioClip bossSpawnClip;
    [Tooltip("Assign a level-up clip. No level-up clip is in the repo yet.")]
    public AudioClip levelUpClip;

    [SerializeField] private float sfxCooldown = 0.08f;
    private float[] _nextSfxTime;
    private AudioSource _sfxSource;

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
        if (audioSource == null)
            audioSource = gameObject.AddComponent<AudioSource>();

        _sfxSource = gameObject.AddComponent<AudioSource>();
        _sfxSource.playOnAwake = false;
        _sfxSource.loop = false;
        _sfxSource.spatialBlend = 0f;

        _nextSfxTime = new float[System.Enum.GetValues(typeof(Sfx)).Length];

        if (bgmClip != null)
        {
            audioSource.clip = bgmClip;
            audioSource.loop = true;
            PlayBGM();
        }
    }

    public static void Play(Sfx sfx)
    {
        if (Instance == null)
            Instance = FindAnyObjectByType<AudioManager>();
        if (Instance == null) return;
        Instance.PlaySfx(sfx);
    }

    public void PlaySfx(Sfx sfx)
    {
        if (_sfxSource == null) return;

        int index = (int)sfx;
        if (_nextSfxTime != null && index >= 0 && index < _nextSfxTime.Length)
        {
            if (Time.unscaledTime < _nextSfxTime[index])
                return;
            _nextSfxTime[index] = Time.unscaledTime + sfxCooldown;
        }

        AudioClip clip = ClipFor(sfx);
        if (clip == null) return;
        _sfxSource.PlayOneShot(clip);
    }

    private AudioClip ClipFor(Sfx sfx)
    {
        switch (sfx)
        {
            case Sfx.Shoot: return shootClip;
            case Sfx.EnemyHit: return enemyHitClip;
            case Sfx.PlayerHit: return playerHitClip;
            case Sfx.Explosion: return explosionClip;
            case Sfx.Victory: return victoryClip;
            case Sfx.GameOver: return gameOverClip;
            case Sfx.BossSpawn: return bossSpawnClip;
            case Sfx.LevelUp: return levelUpClip;
            default: return null;
        }
    }

    public void PlayBGM()
    {
        if (audioSource == null || bgmClip == null) return;
        if (isBGMOn && !audioSource.isPlaying)
            audioSource.Play();
    }

    public void StopBGM()
    {
        if (audioSource != null)
            audioSource.Stop();
    }

    public void ToggleBGM()
    {
        isBGMOn = !isBGMOn;

        if (isBGMOn)
            PlayBGM();
        else
            StopBGM();
    }

    public void SetBGM(bool on)
    {
        isBGMOn = on;
        if (on)
            PlayBGM();
        else
            StopBGM();
    }
}
