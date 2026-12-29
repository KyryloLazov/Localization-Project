using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class LocalizedTextUI : MonoBehaviour
{
    [SerializeField]
    private string _localizationKey;
    [SerializeField]
    private bool _applyFont = true;
    [SerializeField]
    private FontType _fontType = FontType.Text;

    private Text _uiText;
    private TMP_Text _tmpText;

    private void Awake() => FindTextComponents();

    private void OnEnable()
    {
        LocalizationManager.OnLocalizationChanged += Refresh;
        Refresh();
    }

    private void OnDisable()
    {
        LocalizationManager.OnLocalizationChanged -= Refresh;
    }

    public void SetKey(string newKey)
    {
        _localizationKey = newKey;
        Refresh();
    }

    private void Refresh()
    {
        if (_applyFont && _tmpText != null)
        {
            var font = LocalizationManager.GetFont(_fontType);
            if (font != null && _tmpText.font != font) _tmpText.font = font;
        }

        string value = LocalizationManager.Get(_localizationKey);
        if (_uiText != null) _uiText.text = value;
        if (_tmpText != null) _tmpText.text = value;
    }

    private void FindTextComponents()
    {
        TryGetComponent(out _uiText);
        TryGetComponent(out _tmpText);
    }

#if UNITY_EDITOR
    public void RefreshPreview()
    {
        FindTextComponents();
        Refresh();
    }

    private void OnValidate()
    {
        if (UnityEditor.EditorApplication.isPlayingOrWillChangePlaymode) return;
        if (LocalizationManager.IsInitialized) RefreshPreview();
    }
#endif
}
