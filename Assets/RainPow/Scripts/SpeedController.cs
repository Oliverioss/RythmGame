using UnityEngine;
using TMPro;
public class SpeedController : MonoBehaviour
{
    public TextMeshProUGUI speedText;
    public float speedStep = 0.1f;
    public float minSpeed = 1.0f;
    public float maxSpeed = 10.0f;

    private float currentSpeed;
    private const string SpeedKey = "NoteSpeed"; 

    private void Start()
    {
        // PlayerPrefbs es una clase intenrna que hace que puedas guardar datos con una clave
        currentSpeed = PlayerPrefs.GetFloat(SpeedKey, 2.0f); // Clave "SpeedKey" - Valor "2.0f"
        UpdateUI();
    }
    public void IncreaseSpeed()
    {
        currentSpeed = Mathf.Min(currentSpeed + speedStep, maxSpeed); // Con la función min porque imagina que sumo a 11, pues me devuelve 10
        SaveAndApplySpeed();
    }
    public void DecreaseSpeed()
    {
        currentSpeed = Mathf.Max(currentSpeed - speedStep, minSpeed);
        SaveAndApplySpeed();
    }
    private void SaveAndApplySpeed()
    {
        PlayerPrefs.SetFloat(SpeedKey, currentSpeed); // Guarda el valor en un float
        PlayerPrefs.Save(); // Asegura que se guarde bien, no es necesario pero es recomendado

        UpdateUI();
    }
    private void UpdateUI()
    {
        speedText.text = currentSpeed.ToString("F1") + "x"; // F1, para que sea 3.0, 3.1 etc
    }
}