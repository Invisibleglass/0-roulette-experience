using System.Collections;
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
    public AudioSource spinSource;

    float sfxVolume = 1f;
    Coroutine spinFade;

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
        sfxVolume = value;
        if (sfxSource != null) sfxSource.volume = value;
        if (spinSource != null) spinSource.volume = value;
    }

    // The spin clip is a fixed length but the Ball Speed upgrade changes how long a spin takes
    // (3.0s down to 0.75s), so it played far past the landing at high speed. Pitch it so the clip
    // spans the spin, then cut it with StopSpin() when the ball lands. Falls back to a plain
    // one-shot if a scene predates the dedicated spin source (until it's rebuilt).
    public void PlaySpin(float spinDuration)
    {
        if (spinClip == null) return;
        if (spinSource == null)
        {
            Play(spinClip);
            return;
        }

        if (spinFade != null) StopCoroutine(spinFade);
        spinFade = null;
        spinSource.clip = spinClip;
        spinSource.loop = false;
        spinSource.volume = sfxVolume;
        spinSource.pitch = Mathf.Clamp(spinClip.length / Mathf.Max(0.1f, spinDuration), 0.6f, 2.2f);
        spinSource.Play();
    }

    public void StopSpin()
    {
        if (spinSource == null || !spinSource.isPlaying) return;
        if (spinFade != null) StopCoroutine(spinFade);
        spinFade = StartCoroutine(FadeOutSpin());
    }

    IEnumerator FadeOutSpin()
    {
        const float fadeTime = 0.12f;
        float start = spinSource.volume;
        for (float t = 0f; t < fadeTime; t += Time.unscaledDeltaTime)
        {
            spinSource.volume = Mathf.Lerp(start, 0f, t / fadeTime);
            yield return null;
        }
        spinSource.Stop();
        spinSource.volume = sfxVolume;
        spinFade = null;
    }

    public void PlayChipPickup() => Play(chipPickupClip);
    public void PlayChipPlace() => Play(chipPlaceClip);
    public void PlayUiClick() => Play(uiClickClip);
    public void PlayWin() => Play(winClip);
    public void PlayVictory() => Play(victoryClip);

    void Play(AudioClip clip)
    {
        if (clip == null || sfxSource == null) return;
        sfxSource.PlayOneShot(clip);
    }
}
