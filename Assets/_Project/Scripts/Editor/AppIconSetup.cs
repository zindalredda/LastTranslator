using UnityEditor;
using UnityEditor.Build;
using UnityEngine;

namespace LastTranslator.EditorTools
{
    /// <summary>
    /// 실행 파일 아이콘. Art/Icon/app_icon.png ([어울림] 문양: 닫힌 원 '여기' + 열린 원 '곁', 가운데 [소리])를
    /// Player Settings의 기본 아이콘으로 넣는다. Build Game Scene도 이걸 부른다.
    /// </summary>
    public static class AppIconSetup
    {
        const string IconPath = "Assets/_Project/Art/Icon/app_icon.png";

        [MenuItem("Last Translator/Set App Icon")]
        public static void Apply()
        {
            var importer = AssetImporter.GetAtPath(IconPath) as TextureImporter;
            if (importer == null)
            {
                Debug.LogWarning("앱 아이콘이 없습니다: " + IconPath);
                return;
            }
            if (importer.mipmapEnabled || importer.textureCompression != TextureImporterCompression.Uncompressed)
            {
                importer.mipmapEnabled = false;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.SaveAndReimport();
            }
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(IconPath);
            PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { tex }, IconKind.Any);
            AssetDatabase.SaveAssets();
            Debug.Log("앱 아이콘을 넣었습니다: " + IconPath);
        }
    }
}
