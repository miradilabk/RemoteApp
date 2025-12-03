using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class RemoteControlItem : MonoBehaviour
{
    public Action<string, string> onValueChange;
    public Button button;
    public Slider slider;
    public TextMeshProUGUI buttonText;
    public TextMeshProUGUI sliderText;
    public  TextMeshProUGUI sliderValueText;
    
    public void Init(bool isSlider, Vector3 sliderValue, string text, bool wholeNumbers = false)
    {
        buttonText.text = text;
        sliderText.text = text;
        button.gameObject.SetActive(!isSlider);
        slider.transform.parent.gameObject.SetActive(isSlider);
        if (isSlider)
        {
            slider.wholeNumbers = wholeNumbers;
            slider.minValue = sliderValue.x;
            slider.maxValue = sliderValue.y;
            slider.value = sliderValue.z;
            sliderValueText.text = ((int)slider.value).ToString();
        }
    }

    private void Start()
    {
        slider.onValueChanged.AddListener(OnSliderValueChanged);
        button.onClick.AddListener(OnButtonClicked);
    }

    private void OnButtonClicked()
    {
        onValueChange?.Invoke(buttonText.text, string.Empty);
    }

    private void OnSliderValueChanged(float val)
    {
        sliderValueText.text = (slider.value).ToString(slider.wholeNumbers?"0":"0.00");
        onValueChange?.Invoke(buttonText.text,sliderValueText.text);
    }
}