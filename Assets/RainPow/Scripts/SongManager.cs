using UnityEngine;
using UnityEngine.SceneManagement;
using System.Collections;
using System.IO;
using System.Collections.Generic;
using UnityEngine.Networking;
using Melanchall.DryWetMidi.Core;
using Melanchall.DryWetMidi.Interaction;
using System;

public abstract class SongManager : MonoBehaviour
{
    public static SongManager instance;
    public AudioSource audioSource;
    public float songDelayInSeconds = 1.0f;
    public int inputDelayInMilliseconds = 0;
    public double marginOfError;

    public string fileLocation;
    public float noteSpawnY;
    public float noteTapY;

    [Header("Audio de la canción")]
    public AudioClip songClip;

    [Header("Perspectiva")]
    [Tooltip("Objeto UI colocado donde convergen las líneas de los carriles.")]
    public RectTransform vanishingPoint;
    [Tooltip("Dónde nacen las notas: 1 = justo en el punto de fuga, menos = más abajo.")]
    [Range(0.5f, 1f)] public float spawnDistance = 0.97f;

    public Lane[] lanes;

    [Header("Ajustes de Velocidad")]
    public float noteSpeed = 2.0f;
    public float baseNoteTime = 3.0f;

    public float getNoteTime()
    {
        return baseNoteTime / Mathf.Max(0.1f, noteSpeed);
    }

    public string resultsSceneName = "Results";
    public float delayBeforeResults = 1.5f;
    public bool isPaused = false;
    private bool songStarted = false;
    private bool songEnded = false;
    public static MidiFile midiFile;
    private const string SpeedKey = "NoteSpeed";

    [SerializeField] private GameObject deadMenu;

    private AudioSource ActiveAudioSource
    {
        get
        {
            if (audioSource != null) return audioSource;
            if (AudioManager.Instance != null && AudioManager.Instance.musicSource != null)
                return AudioManager.Instance.musicSource;
            return null;
        }
    }

    private void Awake()
    {
        instance = this;
        isPaused = false;
        songStarted = false;
        songEnded = false;
        noteSpeed = PlayerPrefs.GetFloat(SpeedKey, 2.0f);

        if (audioSource == null)
        {
            audioSource = GetComponentInChildren<AudioSource>();
        }
    }

    void Start()
    {
        songStarted = false;
        songEnded = false;

        AudioSource audioSource = ActiveAudioSource;
        if (audioSource != null)
        {
            // Corta lo que sonara de la partida anterior (el AudioManager persiste entre escenas)
            audioSource.Stop();
            if (audioSource.clip != null) audioSource.timeSamples = 0;

            audioSource.loop = false;
            if (AudioManager.Instance != null)
            {
                audioSource.volume = AudioManager.Instance.GetMusicVolume();
            }
        }

        if (Application.platform == RuntimePlatform.Android || Application.streamingAssetsPath.Contains("://"))
        {
            StartCoroutine(ReadFromWebsite());
        }
        else
        {
            ReadFromFile();
        }
    }

    void Update()
    {
        AudioSource src = ActiveAudioSource;
        if (songStarted && !songEnded && !isPaused && src != null && src.clip != null && !src.isPlaying)
        {
            EndSong();
        }
    }

    // ---------- PAUSA / STOP ----------
    public void PauseSong()
    {
        isPaused = true;
        AudioSource src = ActiveAudioSource;
        if (src != null) src.Pause();
    }

    public void ResumeSong()
    {
        AudioSource src = ActiveAudioSource;
        if (src != null) src.UnPause();
        isPaused = false;   // después del UnPause, para que Update no crea que la canción terminó
    }

    // Para reiniciar o salir: corta la música y cancela lo pendiente
    public void StopSong()
    {
        CancelInvoke();
        isPaused = false;
        songStarted = false;

        AudioSource src = ActiveAudioSource;
        if (src != null) src.Stop();
    }
    // ----------------------------------

    private IEnumerator ReadFromWebsite()
    {
        string path = System.IO.Path.Combine(Application.streamingAssetsPath, fileLocation);

        using (UnityWebRequest www = UnityWebRequest.Get(path))
        {
            yield return www.SendWebRequest();

            if (www.result == UnityWebRequest.Result.ConnectionError || www.result == UnityWebRequest.Result.ProtocolError)
            {
                Debug.LogError("Error cargando el archivo MIDI en móvil: " + www.error);
            }
            else
            {
                byte[] results = www.downloadHandler.data;
                using (var stream = new MemoryStream(results))
                {
                    midiFile = MidiFile.Read(stream);
                    GetDataFromMidi();
                }
            }
        }
    }

    private void ReadFromFile()
    {
        string path = System.IO.Path.Combine(Application.streamingAssetsPath, fileLocation);
        midiFile = MidiFile.Read(path);
        GetDataFromMidi();
    }

    protected abstract void AssignLanes(ICollection<Melanchall.DryWetMidi.Interaction.Note> notes);

    public void GetDataFromMidi()
    {
        var notes = midiFile.GetNotes();
        var array = new Melanchall.DryWetMidi.Interaction.Note[notes.Count];
        notes.CopyTo(array, 0);

        AssignLanes(notes);

        foreach (var lane in lanes)
        {
            lane.SetTimeStamps(array);
        }

        int total = 0;
        foreach (var lane in lanes)
        {
            total += lane.timeStamps.Count;
            total += lane.isHold.FindAll(h => h).Count;
        }
        ScoreManager.ResetAll(total, fileLocation);

        Invoke(nameof(StartSong), songDelayInSeconds);
    }

    public void StartSong()
    {
        AudioSource src = ActiveAudioSource;

        if (src != null)
        {
            if (songClip != null)
            {
                src.clip = songClip;
            }

            if (src.clip != null)
            {
                src.loop = false;
                if (AudioManager.Instance != null)
                {
                    src.volume = AudioManager.Instance.GetMusicVolume();
                }

                src.Stop();
                src.timeSamples = 0;
                src.Play();

                songStarted = true;
                return;
            }
        }

        Debug.LogWarning("SongManager: no hay AudioSource con clip disponible (asigna songClip en SongManager o asegúrate de tener AudioManager con musicSource y clip).");
    }

    public void EndSong()
    {
        if (songEnded) return;
        songEnded = true;

        AudioSource src = ActiveAudioSource;
        if (ScoreManager.Failed && src != null)
        {
            src.Stop();
        }

        ScoreManager.SaveResult();
        Invoke(nameof(LoadResults), delayBeforeResults);
    }

    public void EndSongDead()
    {
        if (songEnded) return;
        songEnded = true;

        AudioSource src = ActiveAudioSource;
        if (ScoreManager.Failed && src != null)
        {
            src.Stop();
        }

        if (deadMenu != null)
        {
            deadMenu.SetActive(true);
        }
    }

    private void LoadResults()
    {
        SceneManager.LoadScene(resultsSceneName);
    }

    public static double GetAudioSourceTime()
    {
        // Hasta que la canción arranca de verdad, el tiempo es 0 (así no se lee la posición de una partida anterior)
        if (instance == null || !instance.songStarted) return 0;

        AudioSource src = instance.ActiveAudioSource;
        if (src != null && src.clip != null)
        {
            return (double)src.timeSamples / src.clip.frequency;
        }
        return 0;
    }
}