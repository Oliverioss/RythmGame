using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class ScoreManager : MonoBehaviour
{
    public static ScoreManager instance;

    [Header("UI")]
    public TextMeshProUGUI scoreText;
    public TextMeshProUGUI feedbackText;
    public TextMeshProUGUI comboText;

    [Header("Vida")]
    public Slider healthBar;
    public TextMeshProUGUI healthText;   // opcional
    public int maxHealth = 1000;
    public int missDamage = 100;
    public int healAmount = 50;

    [Header("Scores")]
    public int scorePerPerfect = 300;
    public int scorePerGreat = 200;
    public int scorePerGood = 100;

    public static int Score;
    public static int Combo;
    public static int MaxCombo;
    public static int Perfect_Count, Great_Count, Good_Count, MissCount;
    public static int TotalNotes;
    public static int Health = 1000;
    public static string SongId = "default";
    public static int BestScore;
    public static bool NewRecord;
    public static bool Failed;

    private void Awake()
    {
        instance = this;
    }
    private void Start()
    {
        UpdateUI();
    }
    public static void ResetAll(int totalNotes, string songId)
    {
        Score = Combo = MaxCombo = 0;
        Perfect_Count = Great_Count = Good_Count = MissCount = 0;
        TotalNotes = totalNotes;
        SongId = songId;
        NewRecord = false;
        Failed = false;
        Health = 1000;

        if (instance != null) instance.UpdateUI();
    }

    public static void RegisterHit(double errorInSeconds, double marginOfError)
    {
        RegisterHit(errorInSeconds, marginOfError, false);
    }

    public static void RegisterHit(double errorInSeconds, double marginOfError, bool heals)
    {
        if (instance == null || Failed) return;

        double tapError = System.Math.Abs(errorInSeconds); // Siempre valor positivo

        if (tapError <= marginOfError * 0.3)
        {
            instance.Perfect();
        }
        else if (tapError <= marginOfError * 0.6)
        {
            instance.Great();
        }
        else
        {
            instance.Good();
        }

        if (heals) instance.Heal(instance.healAmount);
    }

    public void Perfect()
    {
        Score += scorePerPerfect;
        Perfect_Count++;
        AddCombo();
        ShowFeedback("PERFECT!", Color.cyan);
        UpdateUI();
    }

    public void Great()
    {
        Score += scorePerGreat;
        Great_Count++;
        AddCombo();
        ShowFeedback("GREAT!", Color.green);
        UpdateUI();
    }

    public void Good()
    {
        Score += scorePerGood;
        Good_Count++;
        AddCombo();
        ShowFeedback("GOOD", Color.yellow);
        UpdateUI();
    }

    public static void Miss()
    {
        if (Failed) return;

        MissCount++;
        Combo = 0;

        if (instance == null) return;

        instance.ShowFeedback("MISS", Color.red);
        instance.TakeDamage(instance.missDamage);
        instance.UpdateUI();
    }

    private void AddCombo()
    {
        Combo++;
        if (Combo > MaxCombo) MaxCombo = Combo;
    }

    public void Heal(int noteAmount)
    {
        Health = Mathf.Min(maxHealth, Health + noteAmount);
        UpdateUI();
    }

    public void TakeDamage(int noteAmount)
    {
        Health = Mathf.Max(0, Health - noteAmount);
        UpdateUI();

        if (Health <= 0 && !Failed)
        {
            Failed = true;
            ShowFeedback("FAILED", Color.red);

            SongManager.instance.EndSongDead();
        }
    }

    public static float GetAccuracy()
    {
        if (TotalNotes <= 0) return 0f;
        float pts = Perfect_Count + Great_Count * 0.7f + Good_Count * 0.4f;
        return pts / TotalNotes * 100f;
    }

    public static string GetRank()
    {
        if (MenuManager.deadActive)
        {
            float a = GetAccuracy();
            if (a >= 95f) return "S";
            if (a >= 85f) return "A";
            if (a >= 70f) return "B";
            if (a >= 50f) return "C";
            return "D";
        }
        else
        {
            return " - ";
        }
    }
    public static void SaveResult()
    {
        if (MenuManager.deadActive)
        {
            string key = "BestScore_" + SongId;
            BestScore = PlayerPrefs.GetInt(key, 0);

            if (Failed) return; // Si pierdes, se ugarda el record

            if (Score > BestScore)
            {
                BestScore = Score;
                NewRecord = true;
                PlayerPrefs.SetInt(key, Score);
                PlayerPrefs.SetString("BestRank_" + SongId, GetRank());
                PlayerPrefs.Save();
            }
        }
    }

    private void ShowFeedback(string text, Color color)
    {
        feedbackText.text = text;
        feedbackText.color = color;
    }

    private void UpdateUI()
    {
        healthBar.maxValue = maxHealth;
        if (MenuManager.deadActive)
        {
            scoreText.text = "Score: " + Score;

            if (Combo > 1) comboText.text = "Combo x" + Combo;
            else comboText.text = " ";

            healthBar.value = Health;
            healthText.text = Health + " / " + maxHealth;
        }
    }
}