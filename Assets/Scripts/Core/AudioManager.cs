using UnityEngine;

// Persists across scene loads (DontDestroyOnLoad) so background music keeps playing when
// moving between the Main Menu and gameplay scenes - the opposite choice from GameManager,
// which deliberately does NOT persist. Both scene builders create one of these; whichever
// loads first survives, and any later one self-destroys in Awake (same dedupe check as
// GameManager, just with the surviving instance kept alive across scenes instead of per-scene).
//
// Gameplay/UI scripts never touch AudioSource or AudioClip directly - they call one of the
// intention-named Play___ methods below, so the actual clip assignment stays centralized here
// (wired up by the scene builders) instead of scattered across every script that wants a sound.
public class AudioManager : MonoBehaviour
{
    public static AudioManager Instance { get; private set; }

    public AudioSource musicSource;
    public AudioSource sfxSource;

    public AudioClip backgroundMusic;
    public AudioClip chipPickupClip;
    public AudioClip chipPlaceClip;
    public AudioClip uiClickClip;
    public AudioClip spinClip;
    public AudioClip winClip;
    public AudioClip victoryClip;

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        DontDestroyOnLoad(gameObject);

        ApplyMusicVolume(PlayerPrefs.GetFloat(AudioSettingsController.MusicKey, 1f));
        ApplySfxVolume(PlayerPrefs.GetFloat(AudioSettingsController.SfxKey, 1f));

        if (musicSource != null && backgroundMusic != null)
        {
            musicSource.clip = backgroundMusic;
            musicSource.loop = true;
            if (!musicSource.isPlaying) musicSource.Play();
        }
    }

    public void ApplyMusicVolume(float value)
    {
        if (musicSource != null) musicSource.volume = value;
    }

    public void ApplySfxVolume(float value)
    {
        if (sfxSource != null) sfxSource.volume = value;
    }

    public void PlayChipPickup() => Play(chipPickupClip);
    public void PlayChipPlace() => Play(chipPlaceClip);
    public void PlayUiClick() => Play(uiClickClip);
    public void PlaySpin() => Play(spinClip);
    public void PlayWin() => Play(winClip);
    public void PlayVictory() => Play(victoryClip);

    void Play(AudioClip clip)
    {
        if (clip == null || sfxSource == null) return;
        sfxSource.PlayOneShot(clip);
    }
}
