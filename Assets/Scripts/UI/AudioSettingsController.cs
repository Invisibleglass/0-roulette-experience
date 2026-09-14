using UnityEngine;
using UnityEngine.UI;

// Backs the three volume sliders (Master/Music/SFX) shown in both the main menu's and the
// pause menu's Settings panel. There's no music or SFX playing yet, so Music and SFX just
// persist to PlayerPrefs for whenever audio gets added - Master already does something real,
// since it drives the scene's AudioListener directly.
public class AudioSettingsController : MonoBehaviour
{
    public const string MasterKey = "MasterVolume";
    public const string MusicKey = "MusicVolume";
    public const string SfxKey = "SfxVolume";

    public Slider masterSlider;
    public Slider musicSlider;
    public Slider sfxSlider;

    void OnEnable()
    {
        masterSlider.value = PlayerPrefs.GetFloat(MasterKey, 1f);
        musicSlider.value = PlayerPrefs.GetFloat(MusicKey, 1f);
        sfxSlider.value = PlayerPrefs.GetFloat(SfxKey, 1f);
        AudioListener.volume = masterSlider.value;

        masterSlider.onValueChanged.AddListener(OnMasterChanged);
        musicSlider.onValueChanged.AddListener(OnMusicChanged);
        sfxSlider.onValueChanged.AddListener(OnSfxChanged);
    }

    void OnDisable()
    {
        masterSlider.onValueChanged.RemoveListener(OnMasterChanged);
        musicSlider.onValueChanged.RemoveListener(OnMusicChanged);
        sfxSlider.onValueChanged.RemoveListener(OnSfxChanged);
    }

    void OnMasterChanged(float value)
    {
        PlayerPrefs.SetFloat(MasterKey, value);
        AudioListener.volume = value;
    }

    void OnMusicChanged(float value) => PlayerPrefs.SetFloat(MusicKey, value);
    void OnSfxChanged(float value) => PlayerPrefs.SetFloat(SfxKey, value);
}
