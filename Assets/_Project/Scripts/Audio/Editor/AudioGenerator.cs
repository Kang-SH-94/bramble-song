// 역할: 에디터 메뉴 "Bramble Song → 소리 다시 만들기". 코드(SoundBank)로 모든 소리를 WAV로 그려 Audio/Generated에 넣는다.
// 붙이는 곳: 없음 (에디터 전용). Unity가 열릴 때 소리 파일이 없거나 SoundBank.Version이 바뀌었으면 묻지 않고 스스로 만든다.
// 결과물 규칙: Generated 폴더는 git에 올리지 않는다(.gitignore). 원본은 Scripts/Audio/Logic의 코드다.
// 내용이 같은 파일은 다시 쓰지 않아서, 다시 만들어도 Unity가 바뀐 소리만 새로 가져온다.
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using BrambleSong.Logic.Sound;
using UnityEditor;
using UnityEngine;
using Unity.Scripting.LifecycleManagement;

namespace BrambleSong.Audio.Editor
{
    [InitializeOnLoad]
    public static class AudioGenerator
    {
        public const string GeneratedRoot = "Assets/_Project/Audio/Generated";
        public const string OutputFolder = GeneratedRoot + "/Resources/" + SoundBank.ResourceFolder;
        /// <summary>녹음 묶음 파일(게임 안에서 꾸민 공연 곡을 그릴 때 읽는다).</summary>
        public const string PackPath = GeneratedRoot + "/Resources/" + SampleLibrary.PackResourceName + ".bytes";
        private const string VersionFile = GeneratedRoot + "/version.txt";

        [NoAutoStaticsCleanup] // 에디터 도구의 표라 Play와 상관없이 에디터 내내 남아도 된다
        private static Dictionary<string, SoundCategory> categoryByFile;

        static AudioGenerator()
        {
            // 에디터가 다 뜬 뒤 한 번 확인한다. 컴파일 직후 바로 쓰면 AssetDatabase가 아직 바쁠 수 있다.
            EditorApplication.delayCall += AutoGenerateIfNeeded;
        }

        /// <summary>파일 이름(확장자 없이)으로 소리 종류를 찾는다. 가져오기 설정(AudioImportRules)이 쓴다.</summary>
        public static bool TryGetCategory(string fileName, out SoundCategory category)
        {
            if (categoryByFile == null)
            {
                categoryByFile = new Dictionary<string, SoundCategory>();
                foreach (var e in SoundBank.All()) categoryByFile[SoundBank.FileName(e.Key)] = e.Category;
                foreach (var r in SoundBank.Recordings()) categoryByFile[SoundBank.FileName(r.Key)] = r.Category;
            }
            return categoryByFile.TryGetValue(fileName, out category);
        }

        private static void AutoGenerateIfNeeded()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            string expected = VersionText();
            // 녹음 묶음(BandSamples.bytes)이 없을 때도 만든다: 이 파일이 생기기 전에 소리를 만든 PC도 한 번 새로 만들게.
            if (File.Exists(VersionFile) && File.ReadAllText(VersionFile) == expected && Directory.Exists(OutputFolder) && File.Exists(PackPath))
            {
                ReimportOldBandSettings();
                return;
            }
            Debug.Log("[Audio] 소리 파일이 없거나 소리 코드가 바뀌어서 새로 만들어요.");
            Generate();
        }

        /// <summary>
        /// 공연 곡의 가져오기 설정이 옛것(풀 때 화면이 멈춤)이면 그 곡만 다시 가져온다.
        /// 왜 SoundBank.Version을 올리지 않나: 소리 내용은 그대로라 모든 소리를 다시 그릴 까닭이 없다.
        /// </summary>
        private static void ReimportOldBandSettings()
        {
            var old = new List<AudioImporter>();
            foreach (var file in Directory.GetFiles(OutputFolder))
            {
                SoundCategory category;
                if (file.EndsWith(".meta") || !TryGetCategory(Path.GetFileNameWithoutExtension(file), out category)) continue;
                if (category != SoundCategory.BandStem && category != SoundCategory.BandRecording && category != SoundCategory.BandRecordingFine) continue;
                var importer = AssetImporter.GetAtPath(file.Replace('\\', '/')) as AudioImporter;
                if (importer != null && !importer.loadInBackground) old.Add(importer);
            }
            if (old.Count == 0) return;
            Debug.Log("[Audio] 공연 곡 " + old.Count + "개의 설정이 바뀌어 다시 가져와요. 한 번만 걸려요.");
            AssetDatabase.StartAssetEditing();
            try
            {
                foreach (var importer in old)
                {
                    importer.loadInBackground = true; // 나머지 설정은 AudioImportRules가 가져올 때 맞춘다
                    importer.SaveAndReimport();
                }
            }
            finally
            {
                AssetDatabase.StopAssetEditing();
            }
        }

        [MenuItem("Bramble Song/소리 다시 만들기 (Generate Audio)")]
        private static void Menu()
        {
            if (EditorApplication.isPlaying)
            {
                // 작업 규칙 4번: Play 중에는 만들지 않고 안내만 한다.
                var view = EditorWindow.focusedWindow;
                if (view != null) view.ShowNotification(new GUIContent("Play를 멈춘 뒤 다시 눌러 주세요"));
                Debug.LogWarning("[Audio] Play를 멈춘 뒤 다시 눌러 주세요.");
                return;
            }
            Generate();
        }

        private static string VersionText()
        {
            return "SoundBank " + SoundBank.Version + " keys " + SoundBank.KeysFingerprint().ToString("x8");
        }

        public static void Generate()
        {
            // 악기 녹음(CC0)은 Assets 밖 SoundSamples 폴더에 있다. 그리기 전에 한 번 읽어 둔다(여러 CPU가 읽기만 한다).
            // 폴더가 없으면 녹음 음색은 코드 음색으로 대신 그려진다(SampleLibrary.Has).
            SampleLibrary.Clear();
            SampleLibrary.LoadFolder(Path.GetFullPath(Path.Combine(Application.dataPath, "..", "SoundSamples")));
            var entries = SoundBank.All().ToList();
            var bytes = new byte[entries.Count][];
            Directory.CreateDirectory(OutputFolder);
            try
            {
                EditorUtility.DisplayProgressBar("소리 만들기", "곡과 효과음을 그리는 중…", 0f);
                // 소리 하나하나는 서로 상관없는 계산이라 여러 CPU에서 나눠 그린다(시간 단축).
                int done = 0;
                Parallel.For(0, entries.Count, i =>
                {
                    var sound = entries[i].Render();
                    bytes[i] = WavFile.Encode(sound.Samples, sound.Channels, SoundMath.SampleRate);
                    System.Threading.Interlocked.Increment(ref done);
                });

                EditorUtility.DisplayProgressBar("소리 만들기", "파일에 쓰는 중…", 0.9f);
                var keep = new HashSet<string>();
                int written = 0;
                AssetDatabase.StartAssetEditing();
                try
                {
                    for (int i = 0; i < entries.Count; i++)
                    {
                        string path = OutputFolder + "/" + SoundBank.FileName(entries[i].Key) + ".wav";
                        keep.Add(Path.GetFileName(path));
                        if (File.Exists(path) && SameBytes(path, bytes[i])) continue;
                        File.WriteAllBytes(path, bytes[i]);
                        written++;
                    }
                    // 목록에서 빠진 옛 소리는 지운다(쓰지 않는 에셋은 바로 지운다는 규칙).
                    foreach (var file in Directory.GetFiles(OutputFolder, "*.wav"))
                    {
                        if (!keep.Contains(Path.GetFileName(file))) AssetDatabase.DeleteAsset(file.Replace('\\', '/'));
                    }
                    written += CopyRecordings();
                }
                finally
                {
                    AssetDatabase.StopAssetEditing();
                }
                // 녹음 묶음: 게임 안에서 꾸민 공연 곡을 다시 그릴 때 녹음 음색이 원곡과 같게(BandStemVariants).
                var pack = SampleLibrary.Pack(Path.GetFullPath(Path.Combine(Application.dataPath, "..", "SoundSamples")));
                if (!File.Exists(PackPath) || !SameBytes(PackPath, pack)) File.WriteAllBytes(PackPath, pack);
                File.WriteAllText(VersionFile, VersionText());
                AssetDatabase.Refresh();
                Debug.Log("[Audio] 소리 " + entries.Count + "개 확인, " + written + "개 새로 씀 → " + OutputFolder);
            }
            finally
            {
                EditorUtility.ClearProgressBar();
            }
        }

        /// <summary>
        /// 녹음으로 받은 공연 곡(Assets 밖 SongRecordings)을 결과물 폴더로 복사한다. 새로 쓴 파일 수를 돌려준다.
        /// 왜 복사하나: 결과물 폴더에 두면 가져오기 설정(AudioImportRules)을 코드가 정하고, PC마다 다른 .meta가 git 변경 목록에 뜨지 않는다.
        /// </summary>
        private static int CopyRecordings()
        {
            int written = 0;
            var keep = new HashSet<string>();
            foreach (var r in SoundBank.Recordings())
            {
                string from = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "SongRecordings", r.File));
                string to = OutputFolder + "/" + SoundBank.FileName(r.Key) + Path.GetExtension(r.File);
                keep.Add(Path.GetFileName(to));
                if (!File.Exists(from))
                {
                    Debug.LogWarning("[Audio] 녹음 곡 파일이 없어요: " + from);
                    continue;
                }
                var data = File.ReadAllBytes(from);
                if (File.Exists(to) && SameBytes(to, data)) continue;
                File.WriteAllBytes(to, data);
                written++;
            }
            foreach (var file in Directory.GetFiles(OutputFolder, "*.ogg"))
                if (!keep.Contains(Path.GetFileName(file))) AssetDatabase.DeleteAsset(file.Replace('\\', '/'));
            return written;
        }

        private static bool SameBytes(string path, byte[] data)
        {
            var info = new FileInfo(path);
            if (info.Length != data.Length) return false;
            return File.ReadAllBytes(path).SequenceEqual(data);
        }
    }
}
