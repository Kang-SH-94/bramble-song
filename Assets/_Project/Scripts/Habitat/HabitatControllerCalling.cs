// 역할: HabitatController 가운데 "숨은 라비 부르기"(부름 키를 누르고 있기) 부분만 모은 파일.
// 붙이는 곳: 따로 붙이지 않는다(HabitatController의 나머지 반쪽, partial = 한 클래스를 여러 파일로 나눠 적기).
// 규칙은 Logic/CallRules·CallSession, 오는 길은 CallRoutePlanner, 소리·그림은 HabitatCall이 맡고 여기서는 언제 시작하고 끝낼지만 정한다.
using BrambleSong.Audio;
using BrambleSong.Guide;
using BrambleSong.Logic;
using BrambleSong.Logic.Sound;
using BrambleSong.Settings;
using UnityEngine;

namespace BrambleSong
{
    public sealed partial class HabitatController
    {
        /// <summary>부르기 진행(스위치가 꺼졌으면 null).</summary>
        public HabitatCall Call { get; private set; }
        /// <summary>덤불이 아닌 곳에서 나온 라비의 자리. 없으면 덤불 앞에 선다.</summary>
        private Vector2? revealAt;
        // 헛부는 동안 같은 안내를 되풀이하지 않게, 부름 키를 한 번 누를 때 한 번만 띄운다.
        private bool callToldThisHold;
        private bool blowing;

        /// <summary>부름이 들리는 거리(타일). 지금 든 악기를 다듬을수록, 바람참새(Reach)가 있으면 더 넓다.</summary>
        public float CallRange { get { return (float)AbilityRules.HearRange(CallRules.RangeFor(save.InstrumentGradeOf(Sound.Instrument)), HasAbility(CompanionAbility.Reach)); } }

        /// <summary>지금 드는 악기의 소리 버전(나무·전자·신시사이저).</summary>
        public int SoundVersion { get { return InstrumentVersionRules.Current(save, Sound.Instrument); } }

        /// <summary>지금 고른 부름 가락.</summary>
        public CallSong CallTune { get { return CallRules.SongFor(Sound.Instrument, SoundVersion, save.CallSong); } }
        /// <summary>고를 가락이 둘 이상인지(하나뿐이면 바꾸기 칸을 숨긴다).</summary>
        public bool CanPickTune { get { return Call != null && CallRules.SongsFor(Sound.Instrument, SoundVersion).Length > 1; } }

        /// <summary>
        /// 네 가락 키로 할 일이 곁에 있는지(노래하는 돌·합주 바위·흔적·무리·노래 자리·샛길). 이때만 가락 키를 크게 보여 준다:
        /// 부르기는 한 키만 쓰는데 네 키를 같이 띄우면 무엇을 눌러야 할지 헷갈린다(12-25 사용자·친구 소감).
        /// </summary>
        public bool PhrasesUseful
        {
            get
            {
                if (!CallRules.Enabled || DuetGate != null) return true;
                Vector2 p = Player.transform.position;
                if (Events != null && (Events.StoneBusy || Events.LostNear(p) || Events.FireflyNear(p) || Events.LurableHerdDistance(p) <= HabitatEventRules.LureRange)) return true;
                if (Trail != null && Trail.NearestReadable(p, (float)PlayRingRange) >= 0) return true;
                return save.KnownSongs.Count > 0 && (Extras.NearPole(p) || (!Exits.SideOpened && Exits.SideNear(p, SideSongRange) != null));
            }
        }

        /// <summary>동료가 연주에 반응해도 되는지: 들어 줄 다른 것(라비·흔적·사건·막힌 자리·악보 곡 등)이 가까이 없을 때만.</summary>
        public bool CompanionsReact
        {
            get
            {
                Vector2 p = Player.transform.position;
                bool busy = DuetGate != null || SongWatch.HasValue || (Call != null && Call.Active)
                    || (Events != null && Events.StoneBusy) || (Fierce != null && Fierce.Aware && !Fierce.Tamed)
                    || (Gates != null && Gates.Nearest(p) != null)
                    || (save.KnownSongs.Count > 0 && (Extras.NearPole(p) || (!Exits.SideOpened && Exits.SideNear(p, SideSongRange) != null)));
                return CompanionMusicRules.Reacts(PlayTargetAt(p, out _), busy);
            }
        }

        /// <summary>부름 키가 부르기로 쓰이는 때인지. 사나운 라비가 덤비는 동안은 같은 키가 응원이다.</summary>
        private bool CanCall
        {
            get { return Call != null && DuetGate == null && (Events == null || !Events.StoneBusy) && (Fierce == null || !Fierce.Aware || Fierce.Tired || Fierce.Tamed); }
        }

        /// <summary>연주 자세의 매 프레임: 부름 키를 읽고 한 걸음 진행한다. 라비가 다 와서 테이밍이 열렸으면 true.</summary>
        private bool UpdateCall(float dt)
        {
            if (Call == null) return false;
            if (Call.Active && (Call.Bush.Done || Call.Bush.TargetId == null)) Call.End();
            bool toggle = GameSettings.CallToggle, was = blowing;
            bool held = blowing = CallHoldRules.Blowing(toggle, was, PlayInput.CallPressed, PlayInput.CallHeld, CanCall);
            if (!held)
            {
                callToldThisHold = false;
                // 켜고 끄기에서 부르는 라비가 없으면, 끄는 것은 "그만 듣기"다. 작게 남기지 않고 끝낸다.
                if (toggle && was && !Call.Active) Call.StopSong();
            }
            else
            {
                if (!Sound.Quiet) Sound.Hush(); // 부름 곡과 반주가 겹치지 않게
                Call.PlaySong(CallTune);
                if (!Call.Active) TryBeginCall();
            }
            bool hears = Call.Active && CallRules.Hears(Call.Spec, Sound.Instrument, SoundVersion);
            var cue = Call.Tick(dt, Elapsed, held, hears);
            if (toggle && !CallHoldRules.StaysOn(cue)) blowing = false;
            if (cue == CallCue.Stopped || cue == CallCue.Startled || cue == CallCue.Bored || cue == CallCue.Moved) PlayJournal.Write("부르기", CueName(cue));
            if (cue == CallCue.Startled || cue == CallCue.Bored) CallMissed(cue == CallCue.Bored);
            if (cue != CallCue.Arrived) return false;
            FinishCall();
            return true;
        }

        private static string CueName(CallCue cue) { return cue == CallCue.Stopped ? "멈춤 신호" : cue == CallCue.Startled ? "놀라 돌아감" : cue == CallCue.Bored ? "지루해 돌아감" : "옮겨 옴"; }

        /// <summary>놀라게 했거나 너무 오래 끌었다: 처음 한 번은 돌아가기만 하고, 그다음이나 높은 레벨에서는 달아난다(CallTraitRules.Flees).</summary>
        private void CallMissed(bool bored)
        {
            var b = Call.Bush;
            b.CallStartles++;
            bool everTamed = CaughtSpecies(save).Count > 0;
            int level = ShepherdLevelRules.Level(save);
            if (!CallTraitRules.Flees(level, b.CallStartles, everTamed))
            {
                // 다음에 놀라면 달아나는 때에만 그렇게 알린다(첫 라비를 길들이기 전에는 달아나지 않는다).
                bool last = CallTraitRules.Flees(level, b.CallStartles + 1, everTamed);
                PlayResult(PlayVerdict.Fail, bored
                    ? (last ? Hud.Text("call.bored_last", "지루해서 돌아갔어요. 한 번 더 놓치면 달아나요") : Hud.Text("call.bored", "지루해서 처음 자리로 돌아갔어요"))
                    : (last ? Hud.Text("call.startled_last", "놀라서 돌아갔어요. 한 번 더 놀라면 달아나요") : Hud.Text("call.startled", "놀라서 처음 자리로 돌아갔어요")), "call");
                return;
            }
            string name = HintText.J(HintText.MonsterName(b.TargetId), "이", "가");
            string text = bored ? Hud.Format("call.fled_bored", "지루해서 {0} 가 버렸어요.", name) : Hud.Format("call.fled", "놀라서 {0} 달아났어요.", name);
            Call.End();
            blowing = false;
            callToldThisHold = true; // 누르고 있던 키로 "숨은 라비가 없어요"가 바로 뜨지 않게
            PlayResult(PlayVerdict.Fail, text, "call");
            TargetFlees(b, text);
        }

        private void TryBeginCall()
        {
            if (callToldThisHold) return;
            var b = HiddenTarget();
            if (b == null || Vector2.Distance(Player.transform.position, b.Pos) > CallRange)
            {
                callToldThisHold = true;
                PlayResult(PlayVerdict.Info, Hud.Text("call.nobody", "가까이에 숨은 라비가 없어요"), "call");
                return;
            }
            var spec = MonsterCatalog.Get(b.TargetId);
            Vector2 top = TopOf(b.Renderer, b.Pos, 1.4f);
            if (!CallRules.Hears(spec, Sound.Instrument, SoundVersion))
            {
                // 벌은 없다: 무엇으로 바꾸면 되는지만 알려 준다.
                callToldThisHold = true;
                AudioService.PlaySfx(SoundKeys.ProbeWrong);
                var dex = save.DexFor(spec.Id);
                if (!save.OwnedInstruments.Contains(spec.LikedInstrument) && !dex.HintKeys.Contains("hint.needs_instrument")) dex.HintKeys.Add("hint.needs_instrument");
                PlayResult(PlayVerdict.Fail, Hud.Format("play.target_no", "숨은 라비: {0}에는 반응이 없어요", HintText.InstrumentName(Sound.Instrument)), "call");
                return;
            }
            if (TameBlocked(spec, top)) { callToldThisHold = true; return; }
            if (!ranchFullWarned && !VillageRules.HasRanchRoom(save))
            {
                ranchFullWarned = true;
                Warn(Hud.Text("habitat.ranch_full_play", "목장이 가득 찼어요. 테이밍해도 데려갈 수 없지만 도감에는 적혀요."));
            }
            if (!Call.Begin(b, spec, Player.transform.position, SoundVersion, CallTune, GearShopRules.HasTool(save, ShopItem.EchoBell), CaughtSpecies(save).Count == 0, random))
            {
                callToldThisHold = true;
                PlayResult(PlayVerdict.Info, Hud.Text("call.no_way", "라비가 여기까지 올 길이 없어요. 자리를 옮겨 봐요."), "call");
                return;
            }
            Tutorial.Report(TutorialSignal.BushInspected);
            PlayJournal.Write("부르기", spec.Id + " 시작 " + HintText.InstrumentName(Sound.Instrument) + " 소리 " + SoundVersion);
        }

        /// <summary>다 왔다: 목동 곁에서 모습을 드러내고 테이밍이 열린다.</summary>
        private void FinishCall()
        {
            var b = Call.Bush;
            var spec = Call.Spec;
            var inst = Sound.Instrument;
            Vector2 at = Call.SpotNow;
            AudioService.PlaySfx(SoundKeys.ProbeRight);
            PlayResult(PlayVerdict.Success, Hud.Text("play.target_ok", "숨은 라비: 성공, 모습을 드러냈어요!"), "call");
            save.DexFor(spec.Id).KnowsInstrument = true;
            summary.SongEnergy += RanchWorkRules.GainEnergy(save, RanchWorkRules.EnergyFromCall);
            Tutorial.Report(TutorialSignal.InstrumentFound);
            LowerInstrument();
            revealAt = at;
            ActiveBush = b;
            CalmSpec = spec;
            Probe = null;
            targetProbeFor = null;
            StartCalm(inst);
            ShowLikedHeadline(inst);
        }

        /// <summary>Q: 악기와 소리를 함께 바꾼다. 라비가 오는 중에는 바꾸지 않는다(곡이 가운데서 바뀌면 어색하다, 12-25 사용자).</summary>
        private void SwitchCallSound()
        {
            if (CallUnderWay()) return;
            Instrument next;
            if (!InstrumentCycleRules.Next(save, Sound.Instrument, out next)) return;
            Sound.Take(next);
            Call.End();
            SongWatch = null; // 악보 곡은 한 악기로 이어 불어야 한다
            SongWatchProgress = 0;
            Player.HoldAction(HeldAction(next));
            Say(Hud.Format("habitat.instrument_switched", "{0} 꺼냈어요.", HintText.J(SoundName(next, SoundVersion), "을", "를")));
        }

        /// <summary>부름 가락을 바꾸고 첫머리를 짧게 들려준다.</summary>
        private void NextCallSong()
        {
            if (!CanPickTune || CallUnderWay()) return;
            save.CallSong = CallRules.NextSong(Sound.Instrument, SoundVersion, save.CallSong).Id;
            Call.End();
            Sound.Hush();
            var tune = CallTune;
            Call.Preview(tune);
            string name = Hud.Text(tune.NameKey, tune.Id);
            bool tell = CallRules.SongEffectsEnabled && tune.EffectKey != null;
            PlayResult(PlayVerdict.Info, tell ? Hud.Format("call.tune_effect", "{0}: {1}", name, Hud.Text(tune.EffectKey, "")) : name, "call");
        }

        /// <summary>라비가 이미 오고 있으면 알리고 true: 가운데서 곡이 바뀌면 어색해서 막는다.</summary>
        private bool CallUnderWay()
        {
            if (!Call.Active || !Call.Session.Started) return false;
            PlayResult(PlayVerdict.Info, Hud.Text("call.no_switch", "라비가 오는 중에는 바꿀 수 없어요"), "call");
            return true;
        }

        // "나무 피리"의 번역표 키. 매 프레임 부르는 화면이 있어 글을 합치지 않고 표로 둔다(악기 순서: 피리·북·하프).
        private static readonly string[] SoundNameKeys =
        {
            "call.sound.flute.1", "call.sound.flute.2", "call.sound.flute.3",
            "call.sound.drum.1", "call.sound.drum.2", "call.sound.drum.3",
            "call.sound.harp.1", "call.sound.harp.2", "call.sound.harp.3",
        };

        /// <summary>"나무 피리", "전자 피리" 같은 이름.</summary>
        public static string SoundName(Instrument i, int version)
        {
            return Hud.Text(SoundNameKeys[(int)i * InstrumentVersionRules.Count + version - 1], HintText.InstrumentName(i));
        }
    }
}
