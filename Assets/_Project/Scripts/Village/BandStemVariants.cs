// 역할: 꾸민 완성곡(빠르기·파트 음색)의 갈래 소리를 게임 안에서 그려 두고 꺼내 준다. 한 번에 한 가지 꾸밈만 들고 있는다.
// 붙이는 곳: 없음 (정적 서비스). 무대 창(StagePanel)이 곡·꾸밈을 고를 때 미리 부르고, 공연(BandConcert)이 시작할 때 다시 부른다.
// 왜: 빠르기를 바꾼 곡을 미리 파일로 다 만들면 용량이 곡 수 × 3배가 된다. 그래서 고른 꾸밈만 그때 그린다.
//     그리기는 1~3초 걸리는 계산이라 일 스레드(Task)에서 하고, 소리(AudioClip)는 Unity가 허락하는 화면 스레드에서 만든다.
//     녹음 음색(오카리나·민속 하프·전자 피아노)은 소리 만들기 메뉴가 Resources에 묶어 둔 BandSamples를 읽어 원곡과 같은 소리를 낸다.
// 메모리: 갈래 다섯 × 곡 길이만큼 소리를 들고 있으므로, 다른 꾸밈을 고르면 앞의 것은 바로 지운다.
using System.Collections.Generic;
using System.Threading.Tasks;
using BrambleSong.Audio;
using BrambleSong.Logic;
using BrambleSong.Logic.Sound;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace BrambleSong.Village
{
    public static class BandStemVariants
    {
        /// <summary>동시에 그릴 갈래 수. 갈래마다 곡 길이만큼 임시 소리 칸을 써서 메모리를 아끼려고 2로 둔다(곡 하나 1~3초).</summary>
        private const int RenderThreads = 2;

        [NoAutoStaticsCleanup] // 빠른 Play(도메인 다시 읽기 끔): ResetStatics가 Play마다 지운다
        private static string currentTag;
        [NoAutoStaticsCleanup] // ResetStatics가 지운다
        private static BandScore variant;
        [NoAutoStaticsCleanup] // ResetStatics가 지운다
        private static Task<RenderedSound[]> task;
        [NoAutoStaticsCleanup] // ResetStatics가 지운다
        private static AudioClip[] clips;
        [NoAutoStaticsCleanup] // ResetStatics가 지운다
        private static bool ready, failed, samplesTried;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Release(); // 지난 Play에서 만든 소리를 붙잡지 않게
            samplesTried = false;
        }

        /// <summary>지금 그리는 중인지(무대 창이 "소리 준비 중" 표시와 시작 버튼 막기에 쓴다).</summary>
        public static bool Rendering { get { return task != null; } }

        /// <summary>
        /// 이 곡·꾸밈의 갈래 키를 꺼낸다. 꾸밈이 없으면 원래 갈래(바로 true). 꾸밈이 있으면 그려 둔 것이 있을 때 true,
        /// 아직이면 그리기를 시작(또는 이어서 확인)하고 false. 매 프레임 불러도 된다(같은 꾸밈이면 새로 그리지 않는다).
        /// </summary>
        public static bool TryGet(BandScore score, int tempo, IList<int> tones, out string[] keys)
        {
            BandScore play;
            bool ok = TryGetScore(score, tempo, tones, out play);
            keys = ok ? play.StemKeys : null;
            return ok;
        }

        /// <summary>TryGet과 같은데 틀 곡(꾸민 곡 또는 원래 곡) 자체를 돌려준다. 미리 듣기처럼 곡을 통째로 넘길 때 쓴다.</summary>
        public static bool TryGetScore(BandScore score, int tempo, IList<int> tones, out BandScore play)
        {
            play = null;
            if (score == null) return false;
            if (BandScoreVariant.IsPlain(tempo, tones)) { play = score; return true; }
            string tag = score.Id + BandScoreVariant.Tag(tempo, tones);
            if (tag != currentTag) Start(score, tempo, tones, tag);
            Poll();
            if (ready) { play = variant; return true; }
            if (failed) { play = score; return true; } // 그리기에 실패하면 원래 곡으로라도 한다(공연이 막히지 않게)
            return false;
        }

        /// <summary>그리기가 끝났는지 확인만 한다(글자를 만들지 않아 매 프레임 불러도 된다).</summary>
        public static void PollPending()
        {
            Poll();
        }

        private static void Start(BandScore score, int tempo, IList<int> tones, string tag)
        {
            Release();
            LoadSamplesOnce();
            currentTag = tag;
            variant = BandScoreVariant.Make(score, tempo, tones);
            var v = variant;
            task = Task.Run(() => BandScoreVariant.RenderStems(v, RenderThreads));
        }

        /// <summary>일 스레드 그리기가 끝났으면 소리를 만들어 등록한다(화면 스레드에서만).</summary>
        private static void Poll()
        {
            if (task == null || !task.IsCompleted) return;
            var t = task;
            task = null;
            if (t.IsFaulted || t.Result == null)
            {
                failed = true;
                Debug.LogWarning("[Band] 꾸민 곡을 그리지 못했어요. 원래 곡으로 해요: " + (t.Exception != null ? t.Exception.GetBaseException().Message : currentTag));
                return;
            }
            var sounds = t.Result;
            clips = new AudioClip[sounds.Length];
            for (int i = 0; i < sounds.Length; i++)
            {
                var snd = sounds[i];
                var clip = AudioClip.Create(variant.StemKeys[i], snd.Frames, snd.Channels, SoundMath.SampleRate, false);
                clip.SetData(snd.Samples, 0);
                clips[i] = clip;
                AudioService.RegisterRuntimeClip(variant.StemKeys[i], clip);
            }
            ready = true;
        }

        /// <summary>들고 있는 꾸민 곡을 지운다. 그리는 중이던 일은 끝나도 버려진다.</summary>
        public static void Release()
        {
            if (clips != null && variant != null)
                for (int i = 0; i < clips.Length; i++)
                {
                    AudioService.ReleaseRuntimeClip(variant.StemKeys[i]);
                    if (clips[i] != null) Object.Destroy(clips[i]);
                }
            clips = null;
            variant = null;
            task = null;
            currentTag = null;
            ready = failed = false;
        }

        private static void LoadSamplesOnce()
        {
            if (samplesTried) return;
            samplesTried = true;
            if (SampleLibrary.Has(Voice.Ocarina)) return; // 에디터에서 소리 만들기를 막 돌렸으면 이미 읽혀 있다
            var asset = Resources.Load<TextAsset>(SampleLibrary.PackResourceName);
            if (asset == null)
            {
                Debug.LogWarning("[Band] 녹음 묶음(BandSamples)이 없어요. 꾸민 곡의 녹음 악기는 코드 음색으로 나요 (메뉴 Bramble Song → 소리 다시 만들기)");
                return;
            }
            SampleLibrary.LoadPacked(asset.bytes);
            Resources.UnloadAsset(asset);
        }
    }
}
