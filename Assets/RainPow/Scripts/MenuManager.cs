using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;

public class MenuManager : MonoBehaviour
{
    [SerializeField] private GameObject selectorCanvas1, selectorCanvas2;
    [SerializeField] private bool isEasy1;
    [SerializeField] private bool isNormal1;
    [SerializeField] private bool isEasy2;
    [SerializeField] private bool isNormal2;
    [SerializeField] private Toggle toggle;
    [SerializeField] private TextMeshProUGUI toggleText;

    static MenuManager instance;
    public static bool deadActive;

    private void Awake()
    {
        instance = this;
        DontDestroyOnLoad(instance);
        if (toggle != null) // Siempre poner estas cosas, porque en este caso no hya toggle en todos pero es mejor ponerlo que luego hay errores si no se encuentra
        {
            toggle.onValueChanged.AddListener(HandleToggleChanged);
        }
    }

    void Start()
    {
        if (toggleText != null)
        {
            toggleText.enabled = deadActive;
        }
        if (selectorCanvas1 != null) selectorCanvas1.SetActive(false);
        if (selectorCanvas2 != null) selectorCanvas2.SetActive(false);
    }

    // Update is called once per frame
    void Update()
    {

    }
    private void OnEnable()
    {
        SceneManager.sceneLoaded += OnSceneLoaded;
        BindToggle(toggle);
    }

    private void OnDisable()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        UnbindToggle(toggle);
    }
    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        UnbindToggle(toggle);
        toggle = FindAnyObjectByType<Toggle>();
        BindToggle(toggle);
    }

    private void BindToggle(Toggle toggle)
    {
        if (toggle == null)
        {
            if (toggleText != null)
            {
                toggleText.enabled = deadActive;
            }
            return;
        }

        toggle.onValueChanged.RemoveListener(HandleToggleChanged);
        toggle.SetIsOnWithoutNotify(deadActive);
        toggle.onValueChanged.AddListener(HandleToggleChanged);
        if (toggleText != null)
        {
            toggleText.enabled = toggle.isOn;
        }
    }

    private void UnbindToggle(Toggle toggle)
    {
        if (toggle == null) return;
        toggle.onValueChanged.RemoveListener(HandleToggleChanged);
    }

    public void ChangeToSelector()
    {
        SceneManager.LoadScene("SelectorMenu");
    }
    public void OpenCanvas1()
    {
        selectorCanvas1.SetActive(true);
        selectorCanvas2.SetActive(false);
        isEasy1 = false;
        isNormal1 = false;
        isEasy2 = false;
        isNormal2 = false;
    }
    public void OpenCanvas2()
    {
        selectorCanvas1.SetActive(false);
        selectorCanvas2.SetActive(true);
        isEasy1 = false;
        isNormal1 = false;
        isEasy2 = false;
        isNormal2 = false;
    }
    public void ChangeToMainMenu()
    {
        SceneManager.LoadScene("MainMenu");
    }
    public void Easy1Choose()
    {
        isEasy1 = true;
        isNormal1 = false;
        isEasy2 = false;
        isNormal2 = false;
    }
    public void Easy2Choose()
    {
        isEasy1 = false;
        isNormal1 = false;
        isEasy2 = true;
        isNormal2 = false;
    }
    public void Normal1Choose()
    {
        isEasy1 = false;
        isNormal1 = true;
        isEasy2 = false;
        isNormal2 = false;
    }
    public void Normal2Choose()
    {
        isEasy1 = false;
        isNormal1 = false;
        isEasy2 = false;
        isNormal2 = true;
    }
    public void ChangeToCredits()
    {
        SceneManager.LoadScene("Credits");
    }

    public void ChangeToGame()
    {
        if (isEasy1) SceneManager.LoadScene("Song1EasyGame");
        if (isEasy2) SceneManager.LoadScene("Song2EasyGame");
        if (isNormal1) SceneManager.LoadScene("SongNormalGame");
        if (isNormal2) SceneManager.LoadScene("Song2NormalGame");
        else Debug.Log("Nono");
    }
    public void HandleToggleChanged(bool isOn)
    {
        if (toggleText != null)
        {
            toggleText.enabled = isOn;
        }
        deadActive = isOn;
    }

    public void ChangeToSettings()
    {
        SceneManager.LoadScene("SettingsMenu");
    }
}