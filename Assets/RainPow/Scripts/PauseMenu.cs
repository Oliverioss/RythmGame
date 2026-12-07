using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

public class PauseMenu : MonoBehaviour
{
    [SerializeField] private GameObject pauseCanvas;
    [SerializeField] private GameObject pauseButton;
    [SerializeField] private GameObject RestartButton;
    [SerializeField] private GameObject ResumeButton;
    [SerializeField] private GameObject QuitButton;
    [SerializeField] private TMP_Text countdownText;
    [SerializeField] private int countdownSeconds = 3;
    private bool isResuming = false;
    private void Start()
    {
        Time.timeScale = 1f;
        isResuming = false;
        if (pauseCanvas != null) pauseCanvas.SetActive(false);
        if (countdownText != null) countdownText.gameObject.SetActive(false);
    }

    public void Pause()
    {
        if (isResuming) return;

        if (SongManager.instance != null) SongManager.instance.PauseSong();

        Time.timeScale = 0f;
        pauseCanvas.SetActive(true);
        if (pauseButton != null) pauseButton.SetActive(false);
    }

    public void Resume()
    {
        if (isResuming) return;
        StartCoroutine(ResumeAfterCountdown()); // Una corrutina para hacer lo de los 3 segundos como el bandori
    }

    private IEnumerator ResumeAfterCountdown()
    {
        isResuming = true;

        if (countdownText != null) countdownText.gameObject.SetActive(true);
        pauseCanvas.SetActive(false);

        for (int i = Mathf.Max(1, countdownSeconds); i >= 1; i--) // Contador hacia abajo
        {
            if (countdownText != null) countdownText.text = i.ToString(); // Sale el numero en la pantalla, en plan 3 2 1...
            yield return new WaitForSecondsRealtime(1f);
        }

        if (countdownText != null) countdownText.gameObject.SetActive(false); // Cuando se llega ya a 0(no se enseña el 0)
        if (pauseButton != null) pauseButton.SetActive(true);

        Time.timeScale = 1f;
        if (SongManager.instance != null) SongManager.instance.ResumeSong(); // Sigue como antes

        isResuming = false;
    }
    public void Restart()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().name); // Así se reinicia la propia escena, para que noe ste en song1easy y se ponga song2normal
    }
    public void BackToMenu()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene("SelectorMenu");
    }
}