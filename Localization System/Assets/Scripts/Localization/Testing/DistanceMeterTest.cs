using TMPro;
using UnityEngine;

public class DistanceMeterTest : MonoBehaviour
{
    [SerializeField] private string _localizationKey = "UIGame/Distance";
    [SerializeField] private int _amount;

    private TextMeshProUGUI _text;

    private void Awake()
    {
        _text = GetComponent<TextMeshProUGUI>();
    }

    private void OnEnable()
    {
        LocalizationManager.OnLocalizationChanged += SetText;
        SetText();
    }

    private void OnDisable()
    {
        LocalizationManager.OnLocalizationChanged -= SetText;
    }

    private void SetText()
    {
        _text.text = LocalizationManager.Get(_localizationKey, _amount);
    }
}
