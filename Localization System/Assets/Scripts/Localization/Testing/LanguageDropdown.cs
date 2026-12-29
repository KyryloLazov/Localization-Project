using System.Collections.Generic;
using TMPro;
using UnityEngine;

[RequireComponent(typeof(TMP_Dropdown))]
public class LanguageDropdown : MonoBehaviour
{
    [Tooltip("Show '--Language--' until the player picks a language.")]
    [SerializeField] private bool _showPlaceholder = false;

    private TMP_Dropdown _dropdown;

    private void Awake()
    {
        _dropdown = GetComponent<TMP_Dropdown>();
        _dropdown.onValueChanged.AddListener(OnValueChanged);
        BuildOptions();
    }

    private void OnEnable()
    {
        LocalizationManager.OnLocalizationChanged += RefreshSelection;
        RefreshSelection();
    }

    private void OnDisable()
    {
        LocalizationManager.OnLocalizationChanged -= RefreshSelection;
    }

    private void BuildOptions()
    {
        var options = new List<string>();
        if (_showPlaceholder) options.Add("--Language--");
        foreach (var language in LocalizationManager.Languages) options.Add(language.DisplayName);

        _dropdown.ClearOptions();
        _dropdown.AddOptions(options);
    }

    private void RefreshSelection()
    {
        if (_showPlaceholder) return;

        var languages = LocalizationManager.Languages;
        for (int i = 0; i < languages.Count; i++)
        {
            if (languages[i].Code != LocalizationManager.CurrentLanguage) continue;
            _dropdown.SetValueWithoutNotify(i);
            return;
        }
    }

    private async void OnValueChanged(int index)
    {
        if (_showPlaceholder)
        {
            if (index == 0) return;
            index--;
            _showPlaceholder = false;
            BuildOptions();
            _dropdown.SetValueWithoutNotify(index);
        }

        bool switched = await LocalizationManager.SetLanguageAsync(LocalizationManager.Languages[index].Code);
        if (!switched && this != null) RefreshSelection();
    }
}
