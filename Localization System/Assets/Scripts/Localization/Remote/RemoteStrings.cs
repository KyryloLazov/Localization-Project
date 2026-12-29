using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json;
using UnityEngine;
using UnityEngine.Networking;

public sealed class RemoteStrings : IRemoteStrings
{
    private const int TimeoutSeconds = 10;

    private readonly string _baseUrl;
    private readonly string _cacheFolder;

    private Dictionary<string, string> _manifest;

    public RemoteStrings(string baseUrl, string cacheRoot, string buildId)
    {
        _baseUrl = baseUrl.TrimEnd('/');
        _cacheFolder = Path.Combine(cacheRoot, buildId);
        DeleteCacheOfOtherBuilds(cacheRoot);
    }

    public bool TryReadCached(string language, out Dictionary<string, string> strings)
    {
        strings = null;
        try
        {
            string file = FindCachedFiles(language).FirstOrDefault();
            if (file == null) return false;

            strings = StringsParser.Parse(File.ReadAllText(file));
            return true;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or JsonException)
        {
            Debug.LogWarning($"[Localization] Cached strings of '{language}' are unreadable: {e.Message}");
            DeleteCached(language);
            return false;
        }
    }

    public async Awaitable<Dictionary<string, string>> FetchUpdateAsync(string language)
    {
        _manifest ??= await DownloadAsync($"{_baseUrl}/manifest.json", StringsParser.Parse);
        if (_manifest == null || !_manifest.TryGetValue(language, out string hash)) return null;

        if (string.IsNullOrEmpty(hash) || !hash.All(Uri.IsHexDigit))
        {
            Debug.LogWarning($"[Localization] Manifest has an invalid hash for '{language}'.");
            return null;
        }

        string fileName = $"{language}.{hash}.json";
        if (File.Exists(Path.Combine(_cacheFolder, fileName))) return null;

        string json = null;
        var strings = await DownloadAsync($"{_baseUrl}/strings/{fileName}", text =>
        {
            json = text;
            return StringsParser.Parse(text);
        });

        if (strings != null) Save(language, fileName, json);
        return strings;
    }

    private static async Awaitable<Dictionary<string, string>> DownloadAsync(
        string url, Func<string, Dictionary<string, string>> parse)
    {
        using var request = UnityWebRequest.Get(url);
        request.timeout = TimeoutSeconds;
        await request.SendWebRequest();

        if (request.result != UnityWebRequest.Result.Success)
        {
            Debug.LogWarning($"[Localization] {url}: {request.error}. Using local strings.");
            return null;
        }

        try
        {
            return parse(request.downloadHandler.text);
        }
        catch (JsonException e)
        {
            Debug.LogWarning($"[Localization] {url} is malformed: {e.Message}. Using local strings.");
            return null;
        }
    }

    private void Save(string language, string fileName, string json)
    {
        try
        {
            Directory.CreateDirectory(_cacheFolder);
            string temporary = Path.Combine(_cacheFolder, fileName + ".tmp");
            File.WriteAllText(temporary, json);
            DeleteCached(language);
            File.Move(temporary, Path.Combine(_cacheFolder, fileName));
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            Debug.LogWarning($"[Localization] Could not cache '{fileName}': {e.Message}");
        }
    }

    private string[] FindCachedFiles(string language)
    {
        return Directory.Exists(_cacheFolder)
            ? Directory.GetFiles(_cacheFolder, $"{language}.*.json")
            : Array.Empty<string>();
    }

    private void DeleteCached(string language)
    {
        try
        {
            foreach (string file in FindCachedFiles(language)) File.Delete(file);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            Debug.LogWarning($"[Localization] Could not clear the cache of '{language}': {e.Message}");
        }
    }

    private void DeleteCacheOfOtherBuilds(string cacheRoot)
    {
        try
        {
            if (!Directory.Exists(cacheRoot)) return;
            foreach (string folder in Directory.GetDirectories(cacheRoot))
                if (Path.GetFileName(folder) != Path.GetFileName(_cacheFolder)) Directory.Delete(folder, true);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            Debug.LogWarning($"[Localization] Could not clear the old cache: {e.Message}");
        }
    }
}
