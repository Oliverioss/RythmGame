using System;
using System.Collections.Generic;
using Melanchall.DryWetMidi.Interaction;
using Melanchall.DryWetMidi.MusicTheory;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class Lane : MonoBehaviour
{
    public NoteName noteRestriction;
    [HideInInspector] public bool useMidiNumber;
    [HideInInspector] public int midiNoteNumber = -1;
    public InputActionProperty inputAction;
    public GameObject notePrefab;
    public Sprite defaultSprite;
    public Sprite pressedSprite;
    public Sprite swipeSprite;
    public Sprite healSprite;
    public AudioClip noteSound;
    public AudioClip hitSound;
    public AudioClip holdSound;
    public AudioSource laneAudioSource;
    public Image laneImage;
    public SpriteRenderer laneSpriteRenderer;
    public float longNoteMinSeconds = 0.6f;
    public float holdReleaseWindow = 0.2f;
    public bool requireRelease = true;
    public bool requireSwipeUp = true;
    public int swipeOctave = 99;
    public List<int> swipeIndices = new List<int>();
    public float swipeMinDistance = 40f;
    public float swipeWindow = 0.25f;
    public float swipeMarginMultiplier = 1.5f;
    public bool swipeAnywhere = true;
    public float laneColumnPadding = 0.5f;
    public List<int> healIndices = new List<int>();
    public List<double> timeStamps = new List<double>();
    public List<double> endStamps = new List<double>();
    public List<bool> isHold = new List<bool>();
    public List<bool> isSwipe = new List<bool>();
    public List<bool> isHeal = new List<bool>();
    public List<Note> notes = new List<Note>();

    struct TouchTrack
    {
        public Vector2 startPosition;
        public float startTime;
    }

    static readonly Dictionary<int, TouchTrack> activeTouchTracks = new Dictionary<int, TouchTrack>();
    static readonly List<Vector2> frameSwipeStarts = new List<Vector2>();
    static readonly HashSet<Lane> pressedThisFrameLanes = new HashSet<Lane>();
    static readonly HashSet<Lane> heldLanes = new HashSet<Lane>();
    static int lastDetectionFrame = -1;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        activeTouchTracks.Clear();
        frameSwipeStarts.Clear();
        pressedThisFrameLanes.Clear();
        heldLanes.Clear();
        lastDetectionFrame = -1;
    }

    RectTransform laneRectTransform;
    Camera uiCamera;
    readonly Vector3[] laneWorldCorners = new Vector3[4];
    int spawnIndex;
    int inputIndex;
    int activeHoldIndex = -1;

    void Awake()
    {
        laneRectTransform = GetComponent<RectTransform>();
        if (laneRectTransform == null && laneImage != null)
        {
            laneRectTransform = laneImage.rectTransform;
        }

        Canvas parentCanvas = null;
        if (laneRectTransform != null)
        {
            parentCanvas = laneRectTransform.GetComponentInParent<Canvas>();
        }

        if (parentCanvas != null && parentCanvas.rootCanvas.renderMode != RenderMode.ScreenSpaceOverlay)
        {
            if (parentCanvas.rootCanvas.worldCamera != null)
            {
                uiCamera = parentCanvas.rootCanvas.worldCamera;
            }
            else
            {
                uiCamera = Camera.main;
            }
        }

        if (laneAudioSource == null)
        {
            laneAudioSource = GetComponent<AudioSource>();
        }

        if (laneAudioSource == null)
        {
            laneAudioSource = gameObject.AddComponent<AudioSource>();
        }

        laneAudioSource.playOnAwake = false;
        laneAudioSource.loop = false;
    }

    void OnEnable()
    {
        if (inputAction.action != null)
        {
            inputAction.action.Enable();
        }
    }

    void OnDisable()
    {
        StopHoldSound();
        if (inputAction.action != null)
        {
            inputAction.action.Disable();
        }
    }

    public void SetTimeStamps(Melanchall.DryWetMidi.Interaction.Note[] midiNotes)
    {
        timeStamps.Clear();
        endStamps.Clear();
        isHold.Clear();
        isSwipe.Clear();
        isHeal.Clear();
        notes.Clear();
        spawnIndex = 0;
        inputIndex = 0;
        activeHoldIndex = -1;

        var tempoMap = SongManager.midiFile.GetTempoMap();

        foreach (Melanchall.DryWetMidi.Interaction.Note midiNote in midiNotes)
        {
            bool wrongNote;
            if (useMidiNumber)
            {
                wrongNote = midiNote.NoteNumber != midiNoteNumber;
            }
            else
            {
                wrongNote = midiNote.NoteName != noteRestriction;
            }

            if (wrongNote)
            {
                continue;
            }

            double startSeconds = TimeConverter.ConvertTo<MetricTimeSpan>(midiNote.Time, tempoMap).TotalMicroseconds / 1000000.0;
            double lengthSeconds = LengthConverter.ConvertTo<MetricTimeSpan>(midiNote.Length, midiNote.Time, tempoMap).TotalMicroseconds / 1000000.0;

            int noteIndex = timeStamps.Count;
            bool isSwipeNote = midiNote.Octave >= swipeOctave || swipeIndices.Contains(noteIndex);
            bool isHoldNote = !isSwipeNote && lengthSeconds >= longNoteMinSeconds;

            double endSeconds;
            if (isHoldNote)
            {
                endSeconds = startSeconds + lengthSeconds;
            }
            else
            {
                endSeconds = startSeconds;
            }

            timeStamps.Add(startSeconds);
            endStamps.Add(endSeconds);
            isSwipe.Add(isSwipeNote);
            isHold.Add(isHoldNote);
            isHeal.Add(healIndices.Contains(noteIndex));
        }
    }

    public void SetNoteHeal(int noteIndex, bool heal)
    {
        if (noteIndex < 0)
        {
            return;
        }

        if (heal)
        {
            if (!healIndices.Contains(noteIndex))
            {
                healIndices.Add(noteIndex);
            }
        }
        else
        {
            healIndices.Remove(noteIndex);
        }

        if (noteIndex < isHeal.Count)
        {
            isHeal[noteIndex] = heal;
        }
    }

    void Update()
    {
        ReadTouchesOncePerFrame();

        SongManager songManager = SongManager.instance;
        if (songManager == null || songManager.isPaused)
        {
            return;
        }

        bool actionPressed = inputAction.action != null && inputAction.action.WasPressedThisFrame();
        bool pressed = actionPressed || pressedThisFrameLanes.Contains(this);

        bool actionHeld = inputAction.action != null && inputAction.action.IsPressed();
        bool held = actionHeld || heldLanes.Contains(this);

        if (pressed)
        {
            PlaySoundClip(noteSound);
        }

        if (held)
        {
            SetLaneSprite(pressedSprite);
        }
        else
        {
            SetLaneSprite(defaultSprite);
        }

        UpdateHold(held);
        SpawnNote(songManager);
        HandleInput(songManager, pressed);
    }

    void SpawnNote(SongManager songManager)
    {
        if (spawnIndex >= timeStamps.Count)
        {
            return;
        }

        if (SongManager.GetAudioSourceTime() < timeStamps[spawnIndex] - songManager.getNoteTime())
        {
            return;
        }

        int currentIndex = spawnIndex;
        spawnIndex++;

        if (notePrefab == null)
        {
            notes.Add(null);
            return;
        }

        GameObject noteObject = Instantiate(notePrefab, transform, false);

        Sprite specialSprite = null;
        if (isSwipe[currentIndex])
        {
            specialSprite = swipeSprite;
        }
        else if (isHeal[currentIndex])
        {
            specialSprite = healSprite;
        }

        if (specialSprite != null)
        {
            Image noteImage = noteObject.GetComponentInChildren<Image>(true);
            if (noteImage != null)
            {
                noteImage.sprite = specialSprite;
            }
            else
            {
                SpriteRenderer noteSpriteRenderer = noteObject.GetComponentInChildren<SpriteRenderer>(true);
                if (noteSpriteRenderer != null)
                {
                    noteSpriteRenderer.sprite = specialSprite;
                }
            }
        }

        RectTransform noteRectTransform = noteObject.GetComponent<RectTransform>();
        if (noteRectTransform != null)
        {
            RectTransform ownRectTransform = GetComponent<RectTransform>();
            noteRectTransform.localScale = Vector3.one;

            if (ownRectTransform != null && ownRectTransform.sizeDelta != Vector2.zero)
            {
                noteRectTransform.sizeDelta = ownRectTransform.sizeDelta;
            }
            else
            {
                noteRectTransform.sizeDelta = new Vector2(160f, 160f);
            }

            noteRectTransform.SetAsLastSibling();
            noteRectTransform.anchoredPosition = new Vector2(0f, songManager.noteSpawnY);
        }

        Note noteComponent = noteObject.GetComponent<Note>();
        notes.Add(noteComponent);
        if (noteComponent != null)
        {
            noteComponent.assignedTime = (float)timeStamps[currentIndex];
            noteComponent.endTime = (float)endStamps[currentIndex];
        }
    }

    double GetAdjustedAudioTime()
    {
        return SongManager.GetAudioSourceTime() - SongManager.instance.inputDelayInMilliseconds / 1000.0;
    }

    void PlaySoundClip(AudioClip clipToPlay)
    {
        if (clipToPlay != null && laneAudioSource != null)
        {
            laneAudioSource.PlayOneShot(clipToPlay);
        }
    }

    void StartHoldSound()
    {
        if (holdSound != null && laneAudioSource != null)
        {
            laneAudioSource.clip = holdSound;
            laneAudioSource.loop = true;
            laneAudioSource.Play();
        }
    }

    void StopHoldSound()
    {
        if (laneAudioSource != null)
        {
            if (laneAudioSource.clip == holdSound)
            {
                laneAudioSource.Stop();
                laneAudioSource.loop = false;
                laneAudioSource.clip = null;
            }
        }
    }

    void HandleInput(SongManager songManager, bool pressed)
    {
        if (inputIndex >= timeStamps.Count)
        {
            return;
        }

        bool isSwipeNote = isSwipe[inputIndex];
        double margin = songManager.marginOfError;
        if (isSwipeNote)
        {
            margin = margin * swipeMarginMultiplier;
        }

        double timeDifference = GetAdjustedAudioTime() - timeStamps[inputIndex];
        Note currentNote = null;
        if (inputIndex < notes.Count)
        {
            currentNote = notes[inputIndex];
        }

        bool hitInput;
        if (isSwipeNote)
        {
            hitInput = ClaimSwipe();
        }
        else
        {
            hitInput = pressed;
        }

        if (hitInput && Math.Abs(timeDifference) < margin)
        {
            PlaySoundClip(hitSound);
            ScoreManager.RegisterHit(timeDifference, songManager.marginOfError, isHeal[inputIndex]);

            if (isHold[inputIndex])
            {
                activeHoldIndex = inputIndex;
                if (currentNote != null)
                {
                    currentNote.isHeld = true;
                }
                StartHoldSound();
            }
            else if (currentNote != null)
            {
                Destroy(currentNote.gameObject);
            }

            inputIndex++;
        }
        else if (timeDifference >= margin)
        {
            ScoreManager.Miss();
            if (currentNote != null)
            {
                currentNote.MarkMissed();
            }
            inputIndex++;
        }
    }

    void UpdateHold(bool held)
    {
        if (activeHoldIndex < 0)
        {
            return;
        }

        double releaseDifference = GetAdjustedAudioTime() - endStamps[activeHoldIndex];
        bool early = releaseDifference < -holdReleaseWindow;
        bool late = releaseDifference > holdReleaseWindow;

        if (!held)
        {
            FinishHold(early || (requireRelease && late), releaseDifference);
        }
        else if (requireRelease && late)
        {
            FinishHold(true, releaseDifference);
        }
        else if (!requireRelease && releaseDifference >= 0)
        {
            FinishHold(false, 0);
        }
    }

    void FinishHold(bool isBroken, double releaseDifference)
    {
        StopHoldSound();

        if (isBroken)
        {
            ScoreManager.Miss();
        }
        else
        {
            PlaySoundClip(hitSound);
            ScoreManager.RegisterHit(releaseDifference, holdReleaseWindow, false);
        }

        if (activeHoldIndex < notes.Count && notes[activeHoldIndex] != null)
        {
            Destroy(notes[activeHoldIndex].gameObject);
        }
        activeHoldIndex = -1;
    }

    bool IsSwipeReady()
    {
        if (inputIndex >= timeStamps.Count || !isSwipe[inputIndex])
        {
            return false;
        }
        double margin = SongManager.instance.marginOfError * swipeMarginMultiplier;
        return Math.Abs(GetAdjustedAudioTime() - timeStamps[inputIndex]) < margin;
    }

    bool ClaimSwipe()
    {
        if (!IsSwipeReady())
        {
            return false;
        }

        for (int swipeIndex = 0; swipeIndex < frameSwipeStarts.Count; swipeIndex++)
        {
            Vector2 startPosition = frameSwipeStarts[swipeIndex];
            if (!swipeAnywhere && !IsPointInColumn(startPosition))
            {
                continue;
            }

            Lane bestLane = null;
            float bestDistance = float.MaxValue;

            foreach (Lane lane in GetAllLanes())
            {
                if (lane == null || !lane.IsSwipeReady())
                {
                    continue;
                }
                if (!swipeAnywhere && !lane.IsPointInColumn(startPosition))
                {
                    continue;
                }

                float distance = Mathf.Abs(lane.GetCenterScreenX() - startPosition.x);
                if (distance < bestDistance)
                {
                    bestDistance = distance;
                    bestLane = lane;
                }
            }

            if (bestLane == this)
            {
                frameSwipeStarts.RemoveAt(swipeIndex);
                return true;
            }
        }
        return false;
    }

    bool IsValidSwipeDelta(Vector2 delta)
    {
        if (requireSwipeUp)
        {
            return delta.y >= swipeMinDistance && delta.y > Mathf.Abs(delta.x);
        }
        return delta.magnitude >= swipeMinDistance;
    }

    void ReadTouchesOncePerFrame()
    {
        if (lastDetectionFrame == Time.frameCount)
        {
            return;
        }
        lastDetectionFrame = Time.frameCount;

        frameSwipeStarts.Clear();
        pressedThisFrameLanes.Clear();
        heldLanes.Clear();

        Touchscreen touchscreen = Touchscreen.current;
        if (touchscreen == null)
        {
            return;
        }

        float currentTime = Time.unscaledTime;

        foreach (var touch in touchscreen.touches)
        {
            int touchId = touch.touchId.ReadValue();
            if (!touch.press.isPressed)
            {
                activeTouchTracks.Remove(touchId);
                continue;
            }

            Vector2 touchPosition = touch.position.ReadValue();
            bool pressedThisFrame = touch.press.wasPressedThisFrame;

            Lane targetLane = GetLaneAtScreenPoint(touchPosition);
            if (targetLane != null)
            {
                heldLanes.Add(targetLane);
                if (pressedThisFrame)
                {
                    pressedThisFrameLanes.Add(targetLane);
                }
            }

            TouchTrack track;
            bool foundTrack = activeTouchTracks.TryGetValue(touchId, out track);
            if (pressedThisFrame || !foundTrack)
            {
                activeTouchTracks[touchId] = new TouchTrack
                {
                    startPosition = touchPosition,
                    startTime = currentTime
                };
                continue;
            }

            if (IsValidSwipeDelta(touchPosition - track.startPosition))
            {
                frameSwipeStarts.Add(track.startPosition);
                activeTouchTracks[touchId] = new TouchTrack
                {
                    startPosition = touchPosition,
                    startTime = currentTime
                };
            }
            else if (currentTime - track.startTime > swipeWindow)
            {
                activeTouchTracks[touchId] = new TouchTrack
                {
                    startPosition = touchPosition,
                    startTime = currentTime
                };
            }
        }
    }

    Lane GetLaneAtScreenPoint(Vector2 screenPoint)
    {
        Lane bestLane = null;
        float bestDistance = float.MaxValue;

        foreach (Lane lane in GetAllLanes())
        {
            if (lane == null || !lane.isActiveAndEnabled || !lane.IsPointInColumn(screenPoint))
            {
                continue;
            }

            float distance = Mathf.Abs(lane.GetCenterScreenX() - screenPoint.x);
            if (distance < bestDistance)
            {
                bestDistance = distance;
                bestLane = lane;
            }
        }
        return bestLane;
    }

    Lane[] GetAllLanes()
    {
        SongManager songManager = SongManager.instance;
        if (songManager != null && songManager.lanes != null && songManager.lanes.Length > 0)
        {
            return songManager.lanes;
        }
        return new Lane[] { this };
    }

    Vector2 GetScreenRangeX()
    {
        if (laneRectTransform == null)
        {
            return new Vector2(-1e6f, 1e6f);
        }

        laneRectTransform.GetWorldCorners(laneWorldCorners);
        float leftX = RectTransformUtility.WorldToScreenPoint(uiCamera, laneWorldCorners[0]).x;
        float rightX = RectTransformUtility.WorldToScreenPoint(uiCamera, laneWorldCorners[2]).x;
        return new Vector2(Mathf.Min(leftX, rightX), Mathf.Max(leftX, rightX));
    }

    float GetCenterScreenX()
    {
        Vector2 range = GetScreenRangeX();
        return (range.x + range.y) * 0.5f;
    }

    bool IsPointInColumn(Vector2 screenPoint)
    {
        Vector2 range = GetScreenRangeX();
        float padding = (range.y - range.x) * laneColumnPadding;
        return screenPoint.x >= range.x - padding && screenPoint.x <= range.y + padding;
    }

    void SetLaneSprite(Sprite sprite)
    {
        if (laneImage != null)
        {
            laneImage.sprite = sprite;
        }
        if (laneSpriteRenderer != null)
        {
            laneSpriteRenderer.sprite = sprite;
        }
    }
}