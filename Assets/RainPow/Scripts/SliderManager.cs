using UnityEngine;
using UnityEngine.UI;

public class SliderManager : MonoBehaviour
{
    public Slider slider;
    public Image image;
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        image.fillAmount = (slider.value- slider.minValue) / (slider.maxValue-slider.minValue);   
    }
}
