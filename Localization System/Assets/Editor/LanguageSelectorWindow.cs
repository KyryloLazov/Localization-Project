using UnityEditor;
using UnityEngine;

namespace Core.Localization.Editor
{
    public class LanguageSelectorWindow : EditorWindow
    {
        [MenuItem("Tools/Localization/Preview Language", false, 11)]
        private static void ShowWindow()
        {
            GetWindow<LanguageSelectorWindow>(true, "Select Preview Language", true);
        }

        private void OnGUI()
        {
            if (Application.isPlaying)
            {
                EditorGUILayout.HelpBox("Preview works outside Play Mode only.", MessageType.Info);
                return;
            }

            var settings = Resources.Load<LocalizationSettings>(LocalizationSettings.ResourcePath);
            if (settings == null || settings.Languages.Count == 0)
            {
                EditorGUILayout.HelpBox("No languages found. Run Tools/Localization/Update From Remote.", MessageType.Warning);
                return;
            }

            EditorGUILayout.LabelField("Please select a language for preview:");

            foreach (var language in settings.Languages)
            {
                bool isCurrent = LocalizationManager.CurrentLanguage == language.Code;
                if (GUILayout.Toggle(isCurrent, language.DisplayName, "Button") && !isCurrent)
                    Preview(language.Code);
            }
        }

        private static void Preview(string language)
        {
            LocalizationManager.InitializeForEditor(language);

            foreach (var text in FindObjectsByType<LocalizedTextUI>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                text.RefreshPreview();

            SceneView.RepaintAll();
        }
    }
}
