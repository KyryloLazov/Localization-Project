using System;
using System.Collections.Generic;
using Newtonsoft.Json;
using TMPro;
using UnityEngine;

public sealed class LocalizationService
{
    private readonly LocalizationSettings _settings;
    private readonly IRemoteStrings _remote;

    private Dictionary<string, string> _strings = new();
    private LanguageFonts _fonts;
    private int _lastRequest;

    public event Action LocalizationChanged;

    public string CurrentLanguage { get; private set; }
    public IReadOnlyList<LanguageInfo> Languages => _settings.Languages;

    public LocalizationService(LocalizationSettings settings, IRemoteStrings remote = null)
    {
        _settings = settings != null ? settings : throw new ArgumentNullException(nameof(settings));
        _remote = remote;
    }

    public bool Initialize(string preferredLanguage)
    {
        if (!_settings.TryGetLanguage(preferredLanguage, out var language) &&
            !_settings.TryGetLanguage(_settings.DefaultLanguage, out language))
        {
            Debug.LogError($"[Localization] Default language '{_settings.DefaultLanguage}' is not in the settings.");
            return false;
        }

        _lastRequest++;
        return Apply(
            language.Code,
            Resources.Load<TextAsset>(GetStringsPath(language.Code)),
            Resources.Load<LanguageFonts>(GetFontsPath(language.Code)));
    }

    public async Awaitable<bool> SetLanguageAsync(string code)
    {
        if (!_settings.TryGetLanguage(code, out var language))
        {
            Debug.LogWarning($"[Localization] Language '{code}' is not supported.");
            return false;
        }

        int request = ++_lastRequest;
        if (language.Code == CurrentLanguage) return true;

        var strings = Resources.LoadAsync<TextAsset>(GetStringsPath(language.Code));
        var fonts = Resources.LoadAsync<LanguageFonts>(GetFontsPath(language.Code));
        await strings;
        await fonts;

        return request == _lastRequest &&
               Apply(language.Code, strings.asset as TextAsset, fonts.asset as LanguageFonts);
    }

    public string Get(string key, params object[] args)
    {
        if (string.IsNullOrWhiteSpace(key)) return "";
        if (!_strings.TryGetValue(key, out var template)) return $"[{key}]";
        if (args == null || args.Length == 0) return template;

        try
        {
            return string.Format(template, args);
        }
        catch (FormatException)
        {
            return $"[FORMAT_ERR:{key}]";
        }
    }

    public TMP_FontAsset GetFont(FontType type)
    {
        return _fonts != null ? _fonts.GetFont(type) : null;
    }

    private bool Apply(string code, TextAsset json, LanguageFonts fonts)
    {
        if (json == null)
        {
            Debug.LogError($"[Localization] Strings not found: Resources/{GetStringsPath(code)}");
            return false;
        }

        try
        {
            _strings = StringsParser.Parse(json.text);
        }
        catch (JsonException e)
        {
            Debug.LogError($"[Localization] Strings of '{code}' are malformed: {e.Message}");
            return false;
        }

        if (Application.isPlaying) Resources.UnloadAsset(json);

        if (_remote != null && _remote.TryReadCached(code, out var cached)) Overlay(cached);

        _fonts = fonts;
        CurrentLanguage = code;
        LocalizationChanged?.Invoke();

        if (_remote != null) UpdateFromRemote(code);
        return true;
    }

    private async void UpdateFromRemote(string code)
    {
        try
        {
            var update = await _remote.FetchUpdateAsync(code);
            if (update == null || code != CurrentLanguage) return;
            if (Overlay(update)) LocalizationChanged?.Invoke();
        }
        catch (Exception e)
        {
            Debug.LogException(e);
        }
    }

    private bool Overlay(Dictionary<string, string> update)
    {
        bool changed = false;
        foreach (var (key, value) in update)
        {
            if (_strings.TryGetValue(key, out string current) && current == value) continue;
            _strings[key] = value;
            changed = true;
        }
        return changed;
    }

    private static string GetStringsPath(string code) => $"{LocalizationSettings.StringsResourceFolder}/{code}";
    private static string GetFontsPath(string code) => $"{LocalizationSettings.FontsResourceFolder}/{code}";
}
