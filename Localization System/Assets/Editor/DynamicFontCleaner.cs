using TMPro;
using UnityEditor;
using UnityEditor.Build;

public sealed class DynamicFontCleaner : BuildPlayerProcessor
{
    private const int BeforeAddressables = 0;

    public override int callbackOrder => BeforeAddressables;

    public override void PrepareForBuild(BuildPlayerContext context)
    {
        foreach (string guid in AssetDatabase.FindAssets("t:TMP_FontAsset"))
        {
            var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(AssetDatabase.GUIDToAssetPath(guid));
            if (font == null || !IsClearedOnBuild(font)) continue;

            font.ClearFontAssetData(true);
            EditorUtility.SetDirty(font);
            foreach (var texture in font.atlasTextures) EditorUtility.SetDirty(texture);
            AssetDatabase.SaveAssetIfDirty(font);
        }
    }

    private static bool IsClearedOnBuild(TMP_FontAsset font)
    {
        return font.atlasPopulationMode != AtlasPopulationMode.Static &&
               new SerializedObject(font).FindProperty("m_ClearDynamicDataOnBuild").boolValue;
    }
}
