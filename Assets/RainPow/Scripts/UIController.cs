using UnityEngine;
using UnityEngine.UI;

public class UIController : MonoBehaviour
{
    public Slider _musicSlider, _sfxSlider;

    private void Start()
    {
        _musicSlider.SetValueWithoutNotify(AudioManager.Instance.GetMusicVolume());
        _sfxSlider.SetValueWithoutNotify(AudioManager.Instance.GetSFXVolume());
    }

    public void ToggleMusic()
    {
        // AudioManager.Instance.ToggleMusic(); // Silence or activate button
    }

    public void ToggleSFX()
    {
        // AudioManager.Instance.ToggleSFX();
    }

    public void MusicVolume()
    {
        AudioManager.Instance.MusicVolume(_musicSlider.value);
    }

    public void SFXVolume()
    {
        AudioManager.Instance.SFXVolume(_sfxSlider.value);
    }
}