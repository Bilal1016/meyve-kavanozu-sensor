using UnityEditor;
using UnityEngine;

namespace MeyveKavanozu.EditorTools
{
    // Ses içe aktarma ayarları klasörden otomatik (mobil). Kural değişince GetVersion artırılır.
    public class AudioImportPostprocessor : AssetPostprocessor
    {
        public const string SfxDir = "Assets/_Project/Audio/SFX/";
        public const string MusicDir = "Assets/_Project/Audio/Music/";

        public override uint GetVersion() => 1;

        void OnPreprocessAudio()
        {
            bool music = assetPath.StartsWith(MusicDir);
            if (!music && !assetPath.StartsWith(SfxDir)) return;

            var imp = (AudioImporter)assetImporter;
            var s = imp.defaultSampleSettings;
            imp.forceToMono = !music;          // efektler 2D ve mono: yarı bellek
            imp.loadInBackground = music;
            s.preloadAudioData = !music;
            s.sampleRateSetting = AudioSampleRateSetting.OptimizeSampleRate;
            // Müzik diskten akar; kısa efektler gecikmesiz ve CPU'suz çalsın diye ADPCM
            s.loadType = music ? AudioClipLoadType.Streaming : AudioClipLoadType.DecompressOnLoad;
            s.compressionFormat = music ? AudioCompressionFormat.Vorbis : AudioCompressionFormat.ADPCM;
            s.quality = 0.6f;
            imp.defaultSampleSettings = s;
        }
    }
}
