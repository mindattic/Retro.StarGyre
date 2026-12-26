using UnityEditor;
using UnityEngine;

namespace StarGyre.EditorTools
{
    /// <summary>The radio's recorded lines and the music are kept small in memory (RSG-T324): speech stays packed until it is said, music streams.</summary>
    sealed class VoiceImport : AssetPostprocessor
    {
        void OnPreprocessAudio()
        {
            bool voice = assetPath.StartsWith("Assets/Resources/Voices/"), music = assetPath.Contains("/Music/");
            if (!voice && !music) return;
            var a = (AudioImporter)assetImporter;
            a.forceToMono = voice;
            a.loadInBackground = true;
            AudioImporterSampleSettings s = a.defaultSampleSettings;
            s.loadType = voice ? AudioClipLoadType.CompressedInMemory : AudioClipLoadType.Streaming;
            s.compressionFormat = AudioCompressionFormat.Vorbis;
            s.quality = voice ? 0.5f : 0.75f;
            a.defaultSampleSettings = s;
        }
    }
}
