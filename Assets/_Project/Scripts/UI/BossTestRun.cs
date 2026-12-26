// 역할: 노래 테스트 화면에서 해 보는 우두머리전 한 판(시험용). 우두머리 상태와 2단계 공연을 들고, 서식지(HabitatController)와 같은 규칙으로 돌린다.
//       실제 저장은 설정(키 수·노트 속도·입은 테두리)을 읽기만 한다. 기회 수·도감·기록은 건드리지 않는다.
// 붙이는 곳: 없음 (SongTestScreen이 만든다). 테스터 버전(TesterMode)에만 들어간다 — 출시 빌드에는 파일 내용 전체가 빠진다.
#if UNITY_EDITOR || LABI_TESTER
using System;
using System.Collections.Generic;
using BrambleSong.Audio;
using BrambleSong.Logic;
using BrambleSong.Logic.Sound;
using BrambleSong.Village;
using UnityEngine;

namespace BrambleSong.UI
{
    public sealed class BossTestRun
    {
        public readonly BossDuelState Duel;
        public BandConcert Concert { get; private set; }
        /// <summary>2단계가 끝났다. 이겼으면 true.</summary>
        public Action<bool> Ended;

        private readonly IBossView view;
        private readonly string speciesId;
        private readonly int grade;
        private readonly List<MonsterInstance> members = new List<MonsterInstance>();
        private GameObject host;
        private int perfectSeen, goodSeen, emptySeen;
        private int stopFrame = -1; // 공연을 멈춘 Esc가 같은 프레임에 "그만두기"로 또 읽히지 않게

        public BossTestRun(IBossView view, MonsterSpec spec, BossDuelState duel)
        {
            this.view = view;
            speciesId = spec.Id;
            grade = spec.Grade;
            Duel = duel;
        }

        /// <summary>1단계 합주: 게이지가 찼으면 방어를 깬다.</summary>
        public void CastInDuel(CalmSession session, double now)
        {
            if (!Duel.Cast(now)) { UiAudio.Play(UiSfx.Denied); return; }
            session.ExtraGainScale = Duel.DuelGainScale;
            AudioService.PlaySfx(SoundKeys.MonsterCall(Duel.CompanionSpeciesId), 0.6f);
            AudioService.PlaySfx(SoundKeys.CalmHarmony, 0.7f);
        }

        /// <summary>2단계 한 프레임. 시작 전에 그만두기를 누르면 false.</summary>
        public bool TickConcert(bool quit, bool start)
        {
            if (Duel.Stage == BossStage.ConcertReady)
            {
                if (Time.frameCount == stopFrame) return true;
                if (quit) return false;
                if (start) StartConcert();
                return true;
            }
            if (Duel.Stage != BossStage.Concert || Concert == null || Concert.State != BandConcert.Phase.Playing) return true;
            double t = Concert.SongTime;
            // 서식지와 같이 공연의 판정 수가 늘어난 만큼 기세 점수를 더한다
            while (perfectSeen < Concert.Session.Perfect) { perfectSeen++; Duel.OnConcertHit(true, t); }
            while (goodSeen < Concert.Session.Good) { goodSeen++; Duel.OnConcertHit(false, t); }
            while (emptySeen < Concert.Session.EmptyPress) { emptySeen++; Duel.OnConcertEmptyPress(1); } // 헛누름은 본 게임과 똑같이 기세를 되돌린다
            while (emptySeen > Concert.Session.EmptyPress) { emptySeen--; Duel.OnConcertEmptyPress(-1); }
            if (PlayInput.Cheer && Duel.Cast(t)) AudioService.PlaySfx(SoundKeys.MonsterCall(Duel.CompanionSpeciesId), 0.5f);
            return true;
        }

        private void StartConcert()
        {
            if (Concert == null) MakeConcert();
            members.Clear();
            members.Add(new MonsterInstance { Id = -2, SpeciesId = Duel.CompanionSpeciesId, Level = 1 });
            members.Add(new MonsterInstance { Id = -1, SpeciesId = speciesId, Level = 1 });
            if (!Concert.BeginBoss(TrailBossRules.ConcertSong, TrailBossRules.ConcertDifficulty(grade), members)) { UiAudio.Play(UiSfx.Denied); return; }
            Duel.BeginConcert(Concert.Session.Units, Concert.SongTime);
            perfectSeen = goodSeen = emptySeen = 0;
        }

        private void MakeConcert()
        {
            var root = GameRoot.Instance;
            var save = new SaveData { Day = 5 };
            var real = root.Save;
            if (real != null)
            {
                // 실제로 만날 때와 같은 노트 모양으로 쳐 보게 고른 설정만 옮긴다
                save.BandKeyPick = real.BandKeyPick;
                save.BandNoteSpeed = real.BandNoteSpeed;
                RhythmFrameRules.OpenAllForTest(save);
                RhythmBurstRules.OpenAllForTest(save);
                RhythmFrameRules.Wear(save, RhythmFrameRules.Worn(real));
                RhythmBurstRules.Wear(save, RhythmBurstRules.Worn(real));
            }
            host = new GameObject("BossTest");
            Concert = host.AddComponent<BandConcert>();
            Concert.Setup(new VillageContext { Root = root, Toast = s => { }, TestSave = save });
            Concert.AllowedPause = PauseReason.Title | PauseReason.Menu; // 이 화면 자체가 타이틀 위 메뉴라 늘 일시정지 상태다
            Concert.BossFinished = OnFinished;
            Concert.BossStopped = OnStopped;
            Concert.BossRestart = () => { Duel.PauseConcert(); StartConcert(); };
            var hud = host.AddComponent<BandConcertHud>();
            hud.Setup(Concert);
            hud.Overlay = (area, s) => BossDuetHud.DrawConcertOverlay(view, area, s);
            if (BossSceneRules.Enabled) hud.Back = area => BossSceneCast.DrawConcertBack(view, area);
        }

        private void OnStopped()
        {
            Duel.PauseConcert();
            stopFrame = Time.frameCount;
        }

        private void OnFinished(bool failed)
        {
            bool won = Duel.FinishConcert(failed) == BossStage.Won;
            if (Ended != null) Ended(won);
        }

        /// <summary>판을 치운다. BandConcert.OnDestroy가 남은 음을 멈춘다.</summary>
        public void Close()
        {
            Ended = null;
            if (Concert != null) { Concert.BossFinished = null; Concert.BossStopped = null; Concert.BossRestart = null; }
            if (host != null) UnityEngine.Object.Destroy(host);
            host = null;
            Concert = null;
            BossSceneCast.Close(view);
        }
    }
}
#endif
