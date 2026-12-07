using System;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class AudioManager : MonoBehaviour
{
    public static AudioManager Instance;

    private const string MusicVolumeKey = "MusicVolume";
    private const string SFXVolumeKey = "SFXVolume";

    [Header("Clips y Fuentes")]
    public Sound[] musicSounds, sfxSounds;
    public AudioSource musicSource, sfxSource;

    [Header("Nombres de SFX por defecto")]
    public string clickSoundName = "Click";
    public string keySoundName = "KeyTap";

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
            LoadAudioSettings();
        }
        else
        {
            Destroy(gameObject);
            return;
        }
    }
    private void OnEnable()
    {
        SceneManager.sceneLoaded += OnSceneLoaded;
    }
    private void OnDisable()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }
    private void Start()
    {
        RegisterAllButtonsInScene();
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        RegisterAllButtonsInScene();

        if (SongManager.instance != null && SongManager.instance.audioSource != null && musicSource != null)
        {
            SongManager.instance.audioSource.volume = musicSource.volume;
        }
    }

    public void RegisterAllButtonsInScene()
    {
        Button[] buttons = FindObjectsByType<Button>(FindObjectsInactive.Include);
        foreach (Button btn in buttons)
        {
            btn.onClick.RemoveListener(PlayButtonClick);
            btn.onClick.AddListener(PlayButtonClick);
        }
    }

    private void LoadAudioSettings()
    {
        float savedMusicVol = PlayerPrefs.GetFloat(MusicVolumeKey, 1f);
        float savedSFXVol = PlayerPrefs.GetFloat(SFXVolumeKey, 1f);

        if (musicSource != null)
        {
            musicSource.volume = Mathf.Clamp01(savedMusicVol);
        }

        if (sfxSource != null)
        {
            sfxSource.volume = Mathf.Clamp01(savedSFXVol);
        }
    }

    public float GetMusicVolume()
    {
        return musicSource != null ? musicSource.volume : PlayerPrefs.GetFloat(MusicVolumeKey, 1f);
    }

    public void PlayMusic(string name)
    {
        Sound sound = Array.Find(musicSounds, x => x.name == name);

        if (sound == null)
        {
            Debug.LogWarning($"Sound Not Found: {name}");
        }
        else
        {
            if (musicSource.clip == sound.clip && musicSource.isPlaying) return;
            musicSource.clip = sound.clip;
            musicSource.Play();
        }
    }

    public void PauseMusic()
    {
        if (musicSource != null && musicSource.isPlaying)
        {
            musicSource.Pause();
        }
    }

    public void ResumeMusic()
    {
        if (musicSource != null && musicSource.clip != null && !musicSource.isPlaying)
        {
            musicSource.UnPause();
        }
    }

    public void PlaySFX(string name)
    {
        if (string.IsNullOrEmpty(name) || sfxSource == null) return;

        Sound sound = Array.Find(sfxSounds, x => x.name == name);

        if (sound == null)
        {
            Debug.LogWarning($"Sound Not Found: {name}");
        }
        else if (sound.clip != null)
        {
            sfxSource.PlayOneShot(sound.clip);
        }
    }

    public void PlayButtonClick()
    {
        PlaySFX(clickSoundName);
    }

    public void PlayKeyHit()
    {
        PlaySFX(keySoundName);
    }
    public float GetSFXVolume()
    {
        if (sfxSource != null)
        {
            return sfxSource.volume;
        }
        else
        {
            return PlayerPrefs.GetFloat(SFXVolumeKey, 1f);
        }
    }

    public void MusicVolume(float volume)
    {
        float clamped = Mathf.Clamp01(volume);
        musicSource.volume = clamped;

        if (SongManager.instance != null && SongManager.instance.audioSource != null)
        {
            SongManager.instance.audioSource.volume = clamped;
        }
        PlayerPrefs.SetFloat(MusicVolumeKey, clamped);
        PlayerPrefs.Save();
    }

    public void SFXVolume(float volume)
    {
        float clamped = Mathf.Clamp01(volume);
        sfxSource.volume = clamped;
        
        PlayerPrefs.SetFloat(SFXVolumeKey, clamped);
        PlayerPrefs.Save();
    }
}