using System;
using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEngine;

public static class LocalizationManager
{
    private const string PlayerPrefsKey = "SelectedLanguage";

    private static LocalizationService _service;

    public static event Action OnLocalizationChanged;

    public static bool IsInitialized => _service != null;
    public static string CurrentLanguage => _service?.CurrentLanguage;
    public static IReadOnlyList<LanguageInfo> Languages => _service?.Languages ?? Array.Empty<LanguageInfo>();

    public static string Get(string key, params object[] args)
    {
        if (_service != null) return _service.Get(key, args);
        return string.IsNullOrWhiteSpace(key) ? "" : $"[{key}]";
    }

    public static TMP_FontAsset GetFont(FontType type) => _service?.GetFont(type);

    public static async Awaitable<bool> SetLanguageAsync(string code)
    {
        if (_service == null || !await _service.SetLanguageAsync(code)) return false;

        PlayerPrefs.SetString(PlayerPrefsKey, _service.CurrentLanguage);
        PlayerPrefs.Save();
        return true;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        _service = null;
        OnLocalizationChanged = null;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Bootstrap() => CreateService(PlayerPrefs.GetString(PlayerPrefsKey));

    private static void CreateService(string language)
    {
        _service = null;

        var settings = Resources.Load<LocalizationSettings>(LocalizationSettings.ResourcePath);
        if (settings == null)
        {
            Debug.LogError($"[Localization] Settings not found: Resources/{LocalizationSettings.ResourcePath}");
            return;
        }

        var service = new LocalizationService(settings, CreateRemote(settings));
        if (!service.Initialize(language)) return;

        service.LocalizationChanged += () => OnLocalizationChanged?.Invoke();
        _service = service;
    }

    private static IRemoteStrings CreateRemote(LocalizationSettings settings)
    {
        if (!settings.UseRemote || !Application.isPlaying) return null;

        string cacheRoot = Path.Combine(Application.persistentDataPath, "Localization");
        string buildId = Application.isEditor ? "editor" : Application.buildGUID;
        return new RemoteStrings(settings.RemoteUrl, cacheRoot, buildId);
    }

#if UNITY_EDITOR
    public static void InitializeForEditor(string language) => CreateService(language);
#endif
}
