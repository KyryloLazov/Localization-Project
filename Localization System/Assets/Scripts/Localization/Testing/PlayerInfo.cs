using TMPro;
using UnityEngine;

public class PlayerInfo : MonoBehaviour
{
    [SerializeField] private string _key = "Player/Info";

    [SerializeField] private string _playerName;
    [SerializeField] private int _age;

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
        _text.text = LocalizationManager.Get(_key, _playerName, _age);
    }
}
