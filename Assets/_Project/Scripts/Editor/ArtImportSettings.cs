#if UNITY_EDITOR
using UnityEditor;

namespace LastTranslator.EditorTools
{
    /// <summary>
    /// Art/Glyphs, Art/Backgrounds의 PNG를 UI 스프라이트로 가져온다.
    /// Tools/ArtGen으로 다시 생성해도 설정이 유지된다.
    /// Audio/의 WAV(Tools/AudioGen)도 여기서 설정한다: 효과음은 메모리에 풀어 두고, 음악·환경음은 스트리밍.
    /// </summary>
    public sealed class ArtImportSettings : AssetPostprocessor
    {
        const string Glyphs = "Assets/_Project/Art/Glyphs/";
        const string Backgrounds = "Assets/_Project/Art/Backgrounds/";
        const string Fx = "Assets/_Project/Art/Fx/";
        const string Characters = "Assets/_Project/Art/Characters/";

        void OnPreprocessTexture()
        {
            bool glyph = assetPath.StartsWith(Glyphs);
            bool bg = assetPath.StartsWith(Backgrounds);
            bool fx = assetPath.StartsWith(Fx) || assetPath.StartsWith(Characters); // 초상도 투명 오버레이
            if (!glyph && !bg && !fx) return;
            glyph |= fx; // 투명 오버레이: 알파는 문양처럼, 크기와 압축은 배경처럼

            var ti = (TextureImporter)assetImporter;
            ti.textureType = TextureImporterType.Sprite;
            ti.spriteImportMode = SpriteImportMode.Single;
            ti.mipmapEnabled = false;
            ti.alphaIsTransparency = glyph;
            ti.maxTextureSize = glyph && !fx ? 512 : 2048;
            ti.textureCompression = glyph && !fx ? TextureImporterCompression.Uncompressed : TextureImporterCompression.CompressedHQ;
        }

        const string Audio = "Assets/_Project/Audio/";

        void OnPreprocessAudio()
        {
            if (!assetPath.StartsWith(Audio)) return;
            var ai = (AudioImporter)assetImporter;
            bool sfx = assetPath.StartsWith(Audio + "SFX/");
            ai.forceToMono = true;
            ai.loadInBackground = !sfx;
            var s = ai.defaultSampleSettings;
            s.loadType = sfx ? UnityEngine.AudioClipLoadType.DecompressOnLoad : UnityEngine.AudioClipLoadType.Streaming;
            s.compressionFormat = UnityEngine.AudioCompressionFormat.Vorbis;
            s.quality = sfx ? 0.7f : 0.6f;
            s.preloadAudioData = sfx;
            ai.defaultSampleSettings = s;
        }
    }
}
#endif
