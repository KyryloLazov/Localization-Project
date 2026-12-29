using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Networking;

public static class LocalizationImporter
{
    private const string RemoteUrl = "https://localization-system-4a5c3.web.app/localization/localization.config.json";

    private const string StringsFolder = "Assets/Resources/" + LocalizationSettings.StringsResourceFolder;
    private const string FontsFolder = "Assets/Resources/" + LocalizationSettings.FontsResourceFolder;
    private const string SettingsPath = "Assets/Resources/" + LocalizationSettings.ResourcePath + ".asset";

    [MenuItem("Tools/Localization/Update From Remote")]
    public static async void UpdateFromRemote()
    {
        using var request = UnityWebRequest.Get(RemoteUrl);
        request.SetRequestHeader("Cache-Control", "no-cache");
        await request.SendWebRequest();

        if (request.result != UnityWebRequest.Result.Success)
        {
            Debug.LogError($"[LocalizationImporter] Download error: {request.error}");
            return;
        }

        try
        {
            Import(request.downloadHandler.text);
        }
        catch (Exception e)
        {
            Debug.LogError($"[LocalizationImporter] Import failed: {e}");
        }
    }

    public static void Import(string json)
    {
        var database = Parse(json);

        var settings = LoadOrCreate<LocalizationSettings>(SettingsPath);
        var languages = new List<LanguageInfo>();

        foreach (var (code, strings) in database)
        {
            WriteStrings(code, strings);
            LoadOrCreate<LanguageFonts>($"{FontsFolder}/{code}.asset");

            languages.Add(settings.TryGetLanguage(code, out var existing)
                ? existing
                : new LanguageInfo { Code = code, DisplayName = GetNativeName(code) });
        }

        foreach (var removed in settings.Languages.Where(l => !database.ContainsKey(l.Code)))
            Debug.LogWarning($"[LocalizationImporter] '{removed.Code}' is gone from the source and was removed from the settings. Its files were kept.");

        settings.SetLanguages(languages);
        AssetDatabase.SaveAssets();

        Debug.Log($"[LocalizationImporter] Updated languages: {string.Join(", ", database.Keys)}");
    }

    private static Dictionary<string, Dictionary<string, string>> Parse(string json)
    {
        var result = new Dictionary<string, Dictionary<string, string>>();
        var knownCodes = new HashSet<string>(CultureInfo.GetCultures(CultureTypes.AllCultures).Select(c => c.Name));

        foreach (var property in JObject.Parse(json).Properties())
        {
            if (!knownCodes.Contains(property.Name) || property.Name.Length == 0)
                throw new FormatException($"'{property.Name}' is not an ISO 639-1 language code (Ukrainian is 'uk', English is 'en').");

            var strings = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            Flatten(property.Value, "", strings);
            result.Add(property.Name, strings);
        }

        if (result.Count == 0) throw new FormatException("The source contains no languages.");
        return result;
    }

    private static void Flatten(JToken token, string prefix, Dictionary<string, string> output)
    {
        switch (token)
        {
            case JObject obj:
                foreach (var property in obj.Properties())
                    Flatten(property.Value, prefix.Length == 0 ? property.Name : $"{prefix}/{property.Name}", output);
                break;
            case JArray array:
                for (int i = 0; i < array.Count; i++)
                    Flatten(array[i], $"{prefix}[{i}]", output);
                break;
            case JValue value:
                output[prefix] = value.ToString(CultureInfo.InvariantCulture);
                break;
        }
    }

    private static void WriteStrings(string code, Dictionary<string, string> strings)
    {
        Directory.CreateDirectory(StringsFolder);
        string path = $"{StringsFolder}/{code}.json";
        string json = JsonConvert.SerializeObject(strings, Formatting.Indented).Replace("\r\n", "\n");
        File.WriteAllText(path, json + "\n");

        AssetDatabase.ImportAsset(path);
    }

    private static T LoadOrCreate<T>(string path) where T : ScriptableObject
    {
        var asset = AssetDatabase.LoadAssetAtPath<T>(path);
        if (asset != null) return asset;

        Directory.CreateDirectory(Path.GetDirectoryName(path));
        AssetDatabase.Refresh();
        asset = ScriptableObject.CreateInstance<T>();
        AssetDatabase.CreateAsset(asset, path);
        return asset;
    }

    private static string GetNativeName(string code)
    {
        var culture = CultureInfo.GetCultureInfo(code);
        return culture.TextInfo.ToTitleCase(culture.NativeName);
    }
}
