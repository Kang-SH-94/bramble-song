// 역할: Audio/Generated의 소리를 Unity가 가져올 때 종류별 압축 설정을 자동으로 맞춘다(용량 규칙: 배경음 Vorbis, 짧은 효과음 ADPCM).
// 붙이는 곳: 없음 (에디터 전용, AssetPostprocessor라 Unity가 스스로 부른다).
using System.IO;
using BrambleSong.Logic.Sound;
using UnityEditor;
using UnityEngine;

namespace BrambleSong.Audio.Editor
{
    public sealed class AudioImportRules : AssetPostprocessor
    {
        private void OnPreprocessAudio()
        {
            if (!assetPath.StartsWith(AudioGenerator.OutputFolder)) return;
            var importer = (AudioImporter)assetImporter;
            SoundCategory category;
            if (!AudioGenerator.TryGetCategory(Path.GetFileNameWithoutExtension(assetPath), out category)) return;

            var s = importer.defaultSampleSettings;
            s.sampleRateSetting = AudioSampleRateSetting.PreserveSampleRate;
            switch (category)
            {
                case SoundCategory.Music:
                case SoundCategory.Ambience:
                    // 긴 곡은 압축한 채로 메모리에 두고 재생하면서 푼다(메모리 절약). 곡을 처음 틀 때만 불러온다.
                    s.loadType = AudioClipLoadType.CompressedInMemory;
                    s.compressionFormat = AudioCompressionFormat.Vorbis;
                    s.quality = category == SoundCategory.Music ? 0.5f : 0.35f;
                    s.preloadAudioData = false;
                    importer.loadInBackground = true;
                    break;
                case SoundCategory.CalmBacking:
                case SoundCategory.CalmHarmony:
                    // 달래기 반주는 PlayScheduled로 샘플 단위까지 맞춰야 해서 불러올 때 풀어 둔다(짧은 곡이라 메모리 부담이 작다).
                    s.loadType = AudioClipLoadType.DecompressOnLoad;
                    s.compressionFormat = AudioCompressionFormat.Vorbis;
                    s.quality = 0.5f;
                    s.preloadAudioData = true;
                    importer.loadInBackground = false;
                    break;
                case SoundCategory.BandStem:
                case SoundCategory.BandRecording:
                case SoundCategory.BandRecordingFine:
                    // 공연 갈래: 풀어 둔 채로 불러온다. 압축한 채 재생하면 PlayScheduled 시작이 조금씩 늦어
                    // 노트·판정과 음악이 어긋났다(12-16 공연 소감). 메모리는 공연 동안만 쓰고 끝나면 내린다(StopBandStems).
                    s.loadType = AudioClipLoadType.DecompressOnLoad;
                    s.compressionFormat = AudioCompressionFormat.Vorbis;
                    // Fine: Unity가 가져올 때 한 번 더 압축한다. 0.6이면 조용한 노래의 높은 소리가 두 번 뭉개져 먹먹하게 들릴 수 있다.
                    s.quality = category == SoundCategory.BandRecordingFine ? 0.9f : category == SoundCategory.BandRecording ? 0.6f : 0.45f; // 녹음 곡은 노래 목소리가 있어 더 곱게(갈래 다섯보다 여전히 작다)
                    s.preloadAudioData = false; // 게임 시작 때 다섯 개를 다 풀지 않게, 공연 직전에 PreloadBandStems로
                    // 뒤에서 푼다: 한 곡을 푸는 1초쯤 동안 화면이 멈추지 않게. 트는 쪽은 다 풀릴 때까지 시작을 미룬다(BandStemsReady·SongReady).
                    importer.loadInBackground = true;
                    break;
                case SoundCategory.Jingle:
                    s.loadType = AudioClipLoadType.DecompressOnLoad;
                    s.compressionFormat = AudioCompressionFormat.Vorbis;
                    s.quality = 0.5f;
                    s.preloadAudioData = true;
                    break;
                default:
                    // 효과음·악기 음: 짧고 자주 나서 ADPCM(풀기 가볍고 지연이 없다).
                    s.loadType = AudioClipLoadType.DecompressOnLoad;
                    s.compressionFormat = AudioCompressionFormat.ADPCM;
                    s.preloadAudioData = true;
                    importer.forceToMono = true;
                    break;
            }
            importer.defaultSampleSettings = s;
        }
    }
}
