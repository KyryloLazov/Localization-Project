using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public sealed class LanguageInfo
{
    [Tooltip("ISO 639-1 code, e.g. uk, en, de.")]
    public string Code;
    public string DisplayName;
}

[CreateAssetMenu(fileName = "LocalizationSettings", menuName = "Localization/Settings")]
public sealed class LocalizationSettings : ScriptableObject
{
    public const string ResourcePath = "Localization/LocalizationSettings";
    public const string StringsResourceFolder = "Localization/Strings";
    public const string FontsResourceFolder = "Localization/Fonts";

    [SerializeField] private string _defaultLanguage = "en";
    [SerializeField] private List<LanguageInfo> _languages = new();

    [Header("Remote updates")]
    [SerializeField] private bool _useRemote = true;
    [Tooltip("Folder that contains manifest.json.")]
    [SerializeField] private string _remoteUrl;

    public string DefaultLanguage => _defaultLanguage;
    public IReadOnlyList<LanguageInfo> Languages => _languages;
    public bool UseRemote => _useRemote && !string.IsNullOrWhiteSpace(_remoteUrl);
    public string RemoteUrl => _remoteUrl;

    public bool TryGetLanguage(string code, out LanguageInfo language)
    {
        language = _languages.Find(l => string.Equals(l.Code, code, StringComparison.OrdinalIgnoreCase));
        return language != null;
    }

#if UNITY_EDITOR
    public void SetLanguages(List<LanguageInfo> languages)
    {
        _languages = languages;
        UnityEditor.EditorUtility.SetDirty(this);
    }
#endif
}
