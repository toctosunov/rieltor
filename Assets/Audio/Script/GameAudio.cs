using UnityEngine;

/// <summary>
/// Central sound bank. Put ONE of these on an empty GameObject in each scene
/// (House and Shop) and drag the clips from Assets/Audio/Sounds into the slots
/// in the Inspector. Every slot is optional: an empty slot is simply silent.
/// </summary>
public class GameAudio : MonoBehaviour
{
    public static GameAudio Instance { get; private set; }

    [Header("Ambient (House scene)")]
    public AudioClip ambientLoop;
    [Range(0f, 1f)] public float ambientVolume = 0.35f;

    [Header("Ghosts (3D, played from each ghost)")]
    public AudioClip ghostWanderer;
    public AudioClip ghostStalker;
    public AudioClip ghostPoltergeist;
    public AudioClip ghostBanished;
    [Range(0f, 1f)] public float ghostVolume = 0.8f;
    [Tooltip("Distance at which a ghost's voice becomes inaudible.")]
    public float ghostHearingRange = 18f;
    public float ghostVoiceMinInterval = 6f;
    public float ghostVoiceMaxInterval = 14f;

    [Header("Gameplay (House scene)")]
    public AudioClip scareStinger;
    public AudioClip cleanLoop;        // while holding E on dirt
    public AudioClip exorciseLoop;     // while holding E on a ghost
    public AudioClip dirtCleaned;
    public AudioClip furnitureThrow;
    [Range(0f, 1f)] public float sfxVolume = 0.9f;

    [Header("UI (Shop scene)")]
    public AudioClip uiClick;
    public AudioClip purchase;
    [Range(0f, 1f)] public float uiVolume = 0.8f;

    private AudioSource _ambient;
    private AudioSource _sfx;
    private AudioSource _ui;
    private AudioSource _loop;

    private void Awake()
    {
        Instance = this;

        _ambient = NewSource(true);
        _ambient.clip = ambientLoop;
        _ambient.volume = ambientVolume;

        _sfx = NewSource(false);
        _ui = NewSource(false);
        _ui.ignoreListenerPause = true;   // menu clicks still sound while the game is paused
        _loop = NewSource(true);
    }

    private void Start()
    {
        if (ambientLoop != null) _ambient.Play();
    }

    private void Update()
    {
        // Lets you tune the ambient volume while the game is running.
        _ambient.volume = ambientVolume;
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    private AudioSource NewSource(bool loop)
    {
        var s = gameObject.AddComponent<AudioSource>();
        s.playOnAwake = false;
        s.loop = loop;
        s.spatialBlend = 0f;
        return s;
    }

    private void Shot(AudioClip clip, float volume)
    {
        if (clip != null) _sfx.PlayOneShot(clip, volume);
    }

    private void ShotUi(AudioClip clip, float volume)
    {
        if (clip != null) _ui.PlayOneShot(clip, volume);
    }

    private static void At(AudioClip clip, Vector3 position, float volume)
    {
        if (clip != null) AudioSource.PlayClipAtPoint(clip, position, volume);
    }

    private void SetLoop(AudioClip clip)
    {
        if (clip == null)
        {
            _loop.Stop();
            return;
        }

        if (_loop.isPlaying && _loop.clip == clip) return;

        _loop.clip = clip;
        _loop.volume = sfxVolume;
        _loop.Play();
    }

    // Static API used by the gameplay scripts (all of them are safe to call without a GameAudio in the scene)

    public static void PlayScare()
    {
        if (Instance != null) Instance.Shot(Instance.scareStinger, Instance.sfxVolume);
    }

    public static void PlayUiClick()
    {
        if (Instance != null) Instance.ShotUi(Instance.uiClick, Instance.uiVolume);
    }

    /// <summary>Plays the purchase sound; returns how long to wait before leaving the scene so it isn't cut off.</summary>
    public static float PlayPurchase()
    {
        if (Instance == null || Instance.purchase == null) return 0f;
        Instance.ShotUi(Instance.purchase, Instance.uiVolume);
        return Mathf.Min(Instance.purchase.length, 0.8f);
    }

    public static void PlayDirtCleaned(Vector3 position)
    {
        if (Instance != null) At(Instance.dirtCleaned, position, Instance.sfxVolume);
    }

    public static void PlayGhostBanished(Vector3 position)
    {
        if (Instance != null) At(Instance.ghostBanished, position, Instance.ghostVolume);
    }

    public static void PlayFurnitureThrow(Vector3 position)
    {
        if (Instance != null) At(Instance.furnitureThrow, position, Instance.sfxVolume);
    }

    public static void HoldLoop(bool onGhost)
    {
        if (Instance == null) return;
        Instance.SetLoop(onGhost ? Instance.exorciseLoop : Instance.cleanLoop);
    }

    public static void StopHoldLoop()
    {
        if (Instance != null) Instance._loop.Stop();
    }

    public static AudioClip GhostVoiceClip(GhostType type)
    {
        if (Instance == null) return null;
        switch (type)
        {
            case GhostType.Stalker: return Instance.ghostStalker;
            case GhostType.Poltergeist: return Instance.ghostPoltergeist;
            default: return Instance.ghostWanderer;
        }
    }

    public static float GhostVolume => Instance != null ? Instance.ghostVolume : 0f;

    public static float GhostVoiceInterval()
    {
        if (Instance == null) return 10f;
        return Random.Range(Instance.ghostVoiceMinInterval, Mathf.Max(Instance.ghostVoiceMinInterval + 0.1f, Instance.ghostVoiceMaxInterval));
    }

    /// <summary>Makes an AudioSource a positional (3D) one for ghost voices.</summary>
    public static void ConfigureGhostSource(AudioSource source)
    {
        source.playOnAwake = false;
        source.loop = false;
        source.spatialBlend = 1f;
        source.rolloffMode = AudioRolloffMode.Linear;
        source.minDistance = 2f;
        source.maxDistance = Instance != null ? Instance.ghostHearingRange : 18f;
        source.dopplerLevel = 0f;
    }
}
