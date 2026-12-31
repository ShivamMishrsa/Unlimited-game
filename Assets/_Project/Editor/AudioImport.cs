using UnityEditor;
using UnityEngine;

namespace Slidventure.EditorTools
{
    /// <summary>Music is streamed and compressed; short sounds stay ready in memory so they play at once.</summary>
    public sealed class AudioImport : AssetPostprocessor
    {
        public override uint GetVersion() => 2;

        void OnPreprocessAudio()
        {
            if (!assetPath.Contains("/_Project/Resources/Audio/")) return;
            bool music = assetPath.EndsWith("/music.wav"), world = assetPath.Contains("/amb-");
            var importer = (AudioImporter)assetImporter;
            var s = importer.defaultSampleSettings;
            s.loadType = music ? AudioClipLoadType.Streaming : world ? AudioClipLoadType.CompressedInMemory : AudioClipLoadType.DecompressOnLoad;
            s.compressionFormat = music || world ? AudioCompressionFormat.Vorbis : AudioCompressionFormat.ADPCM;
            s.quality = 0.55f;
            // Read while the game starts. Otherwise the first use of a sound stops the ride until it is loaded.
            s.preloadAudioData = true;
            importer.loadInBackground = true;
            importer.defaultSampleSettings = s;
        }
    }
}
