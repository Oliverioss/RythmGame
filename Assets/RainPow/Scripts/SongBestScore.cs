using UnityEngine;
using TMPro;

public class SongBestScore : MonoBehaviour
{
    public string songId;

    public TMP_Text bestScoreText;
    public TMP_Text bestRankText;

    void OnEnable() // Se activa cada vez que se activa el script
    {
        Refresh();
    }

    public void Refresh()
    {
        int bestScore = PlayerPrefs.GetInt("BestScore_ " + songId, 0); // El 0 es para que ponga 0 si no hay score
        string rankScore = PlayerPrefs.GetString("BestRank_" + songId, "-"); // EL - es para que ponga - si no hay rank
        bestScoreText.text = bestScore.ToString("N0");
        bestRankText.text = rankScore;
    }
}