// 역할: 숨은 라비 부르기 한 판을 이끈다. 부름 키를 누르면 가까운 숨은 라비를 골라 오는 길을 짜고, 진행(CallSession)의 알림을 소리·그림으로 낸다.
// 붙이는 곳: HabitatController가 서식지를 만들 때 자식 오브젝트로 만들어 붙인다. 매 프레임 Tick은 HabitatController가 연주 자세에서 부른다.
using BrambleSong.Audio;
using BrambleSong.Logic;
using BrambleSong.Logic.Sound;
using UnityEngine;

namespace BrambleSong
{
    public sealed class HabitatCall : MonoBehaviour
    {
        // "똑똑" 두 번째 소리까지(초).
        private const float KnockGap = 0.13f;
        /// <summary>가락을 고를 때 첫머리를 들려주는 시간(초).</summary>
        private const float PreviewSeconds = 5f;

        private CallField field;
        private HabitatCallView view;
        private CallSongPlayer song;
        private CallRoute route;
        private CallSession session;
        private MonsterSpec spec;
        private string speciesKey;
        private float knockIn = -1f;
        private float previewLeft;
        private CallSong playing; // 지금 트는 가락(박을 셀 때)

        /// <summary>부르고 있는 라비가 처음 숨은 자리(없으면 null).</summary>
        public BushSpot Bush { get; private set; }
        public MonsterSpec Spec { get { return spec; } }
        public CallSession Session { get { return session; } }
        public bool Active { get { return session != null; } }
        /// <summary>이번 프레임에 부름 키를 누르고 있는지.</summary>
        public bool Blowing { get; private set; }
        public bool SongPlaying { get { return song.Playing; } }

        public static HabitatCall Create(Transform parent, HabitatSpec habitat, HabitatLayout layout)
        {
            var go = new GameObject("HabitatCall");
            go.transform.SetParent(parent, false);
            var c = go.AddComponent<HabitatCall>();
            c.field = new CallField(habitat, layout);
            c.view = go.AddComponent<HabitatCallView>();
            c.view.Init(c.field);
            c.song = go.AddComponent<CallSongPlayer>();
            return c;
        }

        /// <summary>섬까지 다리가 놓였다: 섬에서 불러도 라비가 올라올 수 있게 한다.</summary>
        public void OpenIslet(Islet islet) { field.SetIslet(islet, true); }

        /// <summary>이 라비를 부르기 시작한다. 올 길이 없으면 false.</summary>
        public bool Begin(BushSpot bush, MonsterSpec species, Vector2 her, int version, CallSong tune, bool echoBell, bool learning, IRandom random)
        {
            route = CallRoutePlanner.Plan(field, bush.Cell, bush.Pos.x, bush.Pos.y, bush.Index, her.x, her.y);
            if (route == null) return false;
            var seen = new bool[CallRules.Moves];
            for (int i = 0; i < seen.Length; i++) seen[i] = route.Seen(i);
            session = new CallSession(CallRules.TemperOf(species.Grade), tune, CallRules.SoundSpeed(species, version), echoBell, seen, random, CallTraitRules.Trouble(species, tune), learning);
            Bush = bush;
            spec = species;
            speciesKey = "monster." + species.Id; // 매 프레임 글을 합치지 않게 한 번만
            return true;
        }

        /// <summary>곡을 튼다(이미 나오면 그대로).</summary>
        public void PlaySong(CallSong tune)
        {
            previewLeft = 0f;
            playing = tune;
            song.Begin(tune.SoundKey);
        }

        /// <summary>부름 곡을 불고 있으면(첫머리 들려주기 포함) true와 그 곡의 박. 손을 떼고 작게 남은 동안은 false.</summary>
        public bool SongBeat(out float beat)
        {
            float at = song.LoopPosition;
            beat = at >= 0f && playing != null ? at * playing.LoopBeats : 0f;
            return at >= 0f && playing != null && (Blowing || previewLeft > 0f);
        }

        /// <summary>고른 가락의 첫머리를 짧게 들려준다(부르기 전에만).</summary>
        public void Preview(CallSong tune)
        {
            playing = tune;
            song.Begin(tune.SoundKey);
            previewLeft = PreviewSeconds;
        }

        /// <summary>한 프레임. hears = 든 악기를 이 라비가 듣는지.</summary>
        public CallCue Tick(float dt, float time, bool blowing, bool hears)
        {
            Blowing = blowing;
            if (previewLeft > 0f && (previewLeft -= dt) <= 0f && !blowing) StopSong();
            song.SetBlowing(blowing || previewLeft > 0f);
            if (knockIn >= 0f && (knockIn -= dt) < 0f) AudioService.PlaySfx(SoundKeys.CalmGuide);
            if (session == null) return CallCue.None;
            var cue = session.Step(dt, blowing && hears);
            switch (cue)
            {
                case CallCue.Moved: AudioService.PlaySfx(SoundKeys.BushRustle, 0.6f, 0.06f); break;
                case CallCue.Stopped:
                    AudioService.PlaySfx(SoundKeys.CalmGuide);
                    knockIn = KnockGap;
                    break;
                case CallCue.Relaxed: AudioService.PlaySfx(SoundKeys.CalmGood, 0.45f); break;
                case CallCue.Bored:
                case CallCue.Startled: AudioService.PlaySfx(SoundKeys.BushRustleWarn); break;
            }
            view.Draw(route, session, speciesKey, time, dt);
            return cue;
        }

        /// <summary>지금 라비가 있는 자리(느낌표를 띄울 곳).</summary>
        public Vector2 SpotNow { get { var s = route.Stops[session.Stop]; return new Vector2(s.X, s.Y); } }
        public CallStop StopNow { get { return route.Stops[session.Stop]; } }

        /// <summary>서식지 덤불 그림: 부르는 동안 그 덤불이 흔들려야 하는지. 상관없는 덤불이면 null.</summary>
        public bool? Rustles(BushSpot b)
        {
            if (session == null) return null;
            var s = route.Stops[session.Stop];
            bool here = !session.Moving && (session.Stop == 0 ? b == Bush : s.Cover == CallCover.Bush && s.Spot == b.Index);
            if (here) return !session.Looking;
            return b == Bush ? false : (bool?)null;
        }

        /// <summary>부르기를 끝낸다(다 왔거나 악기를 넣음). 곡은 작아지며 끝난다.</summary>
        public void End()
        {
            session = null;
            route = null;
            Bush = null;
            spec = null;
            Blowing = false;
            knockIn = -1f;
            previewLeft = 0f;
            view.Clear();
            StopSong();
        }

        public void StopSong() { song.End(0.7f); }
    }
}
