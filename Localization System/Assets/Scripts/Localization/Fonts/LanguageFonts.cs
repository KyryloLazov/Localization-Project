using TMPro;
using UnityEngine;

[CreateAssetMenu(fileName = "en", menuName = "Localization/Language Fonts")]
public sealed class LanguageFonts : ScriptableObject
{
    [SerializeField] private TMP_FontAsset _textFont;
    [Tooltip("Optional. The text font is used when empty.")]
    [SerializeField] private TMP_FontAsset _headerFont;

    public TMP_FontAsset GetFont(FontType type)
    {
        return type == FontType.Header && _headerFont != null ? _headerFont : _textFont;
    }
}
