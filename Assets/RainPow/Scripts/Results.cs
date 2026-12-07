using UnityEngine;
using UnityEngine.SceneManagement;
using TMPro;

public class Results : MonoBehaviour
{
    [SerializeField] private TMP_Text scoreText;
    [SerializeField] private TMP_Text rankText;
    [SerializeField] private TMP_Text accuracyText;
    [SerializeField] private TMP_Text maxComboText;
    [SerializeField] private TMP_Text perfectText, greatText, goodText, missText;
    [SerializeField] private TMP_Text bestScoreText;
    [SerializeField] private GameObject newRecordLabel;

    [SerializeField] private string songSceneName = "Game";
    [SerializeField] private string menuSceneName = "MainMenu";

    void Start()
    {
        scoreText.text = "Score: " + ScoreManager.Score.ToString("N0");
        rankText.text = "Rank: " + ScoreManager.GetRank();
        accuracyText.text = "Accuracy: " + ScoreManager.GetAccuracy().ToString("F2") + "%";
        maxComboText.text = "Max Combo: " + ScoreManager.MaxCombo.ToString();
        perfectText.text = "Perfect: " + ScoreManager.Perfect_Count.ToString();
        greatText.text = "Great: " + ScoreManager.Great_Count.ToString();
        goodText.text = "Good: " + ScoreManager.Good_Count.ToString();
        missText.text = "Miss: " + ScoreManager.MissCount.ToString();
        bestScoreText.text = "Best: " + ScoreManager.BestScore.ToString("N0");
        newRecordLabel.SetActive(ScoreManager.NewRecord);
    }
    public void Retry()
    {
        SceneManager.LoadScene(songSceneName);
    }

    public void BackToMenu()
    {
        SceneManager.LoadScene(menuSceneName);
    }
}