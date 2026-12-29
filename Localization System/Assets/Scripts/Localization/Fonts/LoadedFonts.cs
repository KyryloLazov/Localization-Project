using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;

public sealed class LoadedFonts
{
    private readonly List<AsyncOperationHandle<TMP_FontAsset>> _handles = new();

    private TMP_FontAsset _text;
    private TMP_FontAsset _header;

    private LoadedFonts() { }

    public TMP_FontAsset Get(FontType type)
    {
        return type == FontType.Header && _header != null ? _header : _text;
    }

    public void Release()
    {
        foreach (var handle in _handles) Addressables.Release(handle);
        _handles.Clear();
        _text = _header = null;
    }

    public static bool AreOnDevice(LanguageFonts fonts)
    {
        return fonts == null || !Application.isPlaying ||
               IsOnDevice(fonts.TextFont) && IsOnDevice(fonts.HeaderFont);
    }

    public static LoadedFonts LoadImmediate(LanguageFonts fonts)
    {
        var result = new LoadedFonts();
        if (fonts == null) return result;

#if UNITY_EDITOR
        if (!Application.isPlaying)
        {
            result._text = fonts.TextFont?.editorAsset;
            result._header = fonts.HeaderFont?.editorAsset;
            return result;
        }
#endif
        if (IsAssigned(fonts.TextFont)) result._text = result.StartLoading(fonts.TextFont).WaitForCompletion();
        if (IsAssigned(fonts.HeaderFont)) result._header = result.StartLoading(fonts.HeaderFont).WaitForCompletion();
        return result;
    }

    public static async Awaitable<LoadedFonts> LoadAsync(LanguageFonts fonts)
    {
        var result = new LoadedFonts();
        if (fonts == null) return result;

        if (IsAssigned(fonts.TextFont)) result.StartLoading(fonts.TextFont);
        if (IsAssigned(fonts.HeaderFont)) result.StartLoading(fonts.HeaderFont);

        foreach (var handle in result._handles) await handle.Task;

        if (result._handles.Exists(h => h.Status != AsyncOperationStatus.Succeeded))
        {
            result.Release();
            return null;
        }

        int index = 0;
        if (IsAssigned(fonts.TextFont)) result._text = result._handles[index++].Result;
        if (IsAssigned(fonts.HeaderFont)) result._header = result._handles[index].Result;
        return result;
    }

    private AsyncOperationHandle<TMP_FontAsset> StartLoading(AssetReference reference)
    {
        var handle = Addressables.LoadAssetAsync<TMP_FontAsset>(reference.RuntimeKey);
        _handles.Add(handle);
        return handle;
    }

    private static bool IsOnDevice(AssetReference reference)
    {
        if (!IsAssigned(reference)) return true;

        var sizeRequest = Addressables.GetDownloadSizeAsync(reference.RuntimeKey);
        sizeRequest.WaitForCompletion();
        bool isOnDevice = sizeRequest.Status == AsyncOperationStatus.Succeeded && sizeRequest.Result == 0;
        Addressables.Release(sizeRequest);
        return isOnDevice;
    }

    private static bool IsAssigned(AssetReference reference) => reference != null && reference.RuntimeKeyIsValid();
}
