using TMPro;
using UnityEngine;
using UnityEngine.AddressableAssets;

[CreateAssetMenu(fileName = "en", menuName = "Localization/Language Fonts")]
public sealed class LanguageFonts : ScriptableObject
{
    [SerializeField] private AssetReferenceT<TMP_FontAsset> _textFont;
    [Tooltip("Optional. The text font is used when empty.")]
    [SerializeField] private AssetReferenceT<TMP_FontAsset> _headerFont;

    public AssetReferenceT<TMP_FontAsset> TextFont => _textFont;
    public AssetReferenceT<TMP_FontAsset> HeaderFont => _headerFont;
}
