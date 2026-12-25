// 역할: 서식지에서 목동이 악기를 불 때 함께 다니는 동료 라비가 답하는 모습과 소리.
//       1) 춤: 곁에서 연주하면 박마다 통통 뛴다(좋아하는 악기면 크게, 아니면 고개만 까딱). 좋아하는 악기면 머리 위에 하트.
//       2) 따라 부르기: 가장 가까운 동료가 한 박 뒤 자기 울음으로 따라 부르고(초록 음표), 그 토막은 더 멀리 닿는다.
//       3) 신남: 좋아하는 악기로 3토막 이어 불면 "신났어요!" — 이번 나들이 테이밍이 편안함을 조금 채운 채 시작한다.
//          동료마다 하루 한 번(SaveData.CompanionExcitedDay/Ids, 저장해서 껐다 켜도 다시 안 됨).
// 붙이는 곳: 없음. HabitatController가 Begin에서 만들고(평범한 클래스) 매 프레임 Tick을, 토막을 불 때 OnPhrase를 부른다.
// 규칙(거리·높이·횟수)은 Logic/CompanionMusicRules가 정한다.
using System.Collections.Generic;
using BrambleSong.Audio;
using BrambleSong.Logic;
using BrambleSong.Logic.Sound;
using UnityEngine;

namespace BrambleSong
{
    public sealed class CompanionMusic
    {
        // 머리 위 표시가 보이는 시간(초)과 떠오르는 높이(타일).
        private const float EmoteSeconds = 0.6f;
        private const float EmoteRise = 0.35f;
        // 따라 부르는 울음 크기: 목동 토막보다 작게(귀 피로 막기, 작업 규칙 10번 소리).
        private const float EchoCryVolume = 0.35f;
        private static readonly Color EchoNoteColor = new Color(0.6f, 0.88f, 0.64f);

        // 동료마다 하나(HabitatController.Companions와 같은 순서). 토막마다 새로 만들지 않게 미리 만든다.
        private sealed class Slot
        {
            public readonly ExciteStreak Streak = new ExciteStreak();
            public SpriteRenderer Emote;
            public float EmoteFrom = -10, EmoteUntil = -10;
            public bool Excited;
            public bool Hopping;
        }

        private readonly HabitatController ctrl;
        private readonly SaveData save;
        private readonly System.Action storeSave;
        private readonly List<Slot> slots = new List<Slot>();
        private Sprite heartSprite, noteSprite;

        /// <summary>이번 나들이에 신난 동료가 있는지. 테이밍을 시작할 때 편안함을 조금 채운다.</summary>
        public bool ExcitedThisTrip { get; private set; }

        /// <summary>마지막 토막을 동료가 따라 불렀는지. 그 토막은 덤불에 더 멀리 닿는다(HearRange).</summary>
        private bool echoedLast;

        public CompanionMusic(HabitatController ctrl, SaveData save, System.Action storeSave)
        {
            this.ctrl = ctrl;
            this.save = save;
            this.storeSave = storeSave;
        }

        /// <summary>방금 분 토막이 덤불에 닿는 거리(타일). 동료가 따라 불렀으면 넓다.</summary>
        public double HearRange
        {
            get { return echoedLast ? CompanionMusicRules.EchoHearRange : HabitatPhraseBook.HearRange; }
        }

        private Slot SlotFor(int i)
        {
            while (slots.Count <= i) slots.Add(new Slot());
            return slots[i];
        }

        /// <summary>매 프레임: 곁의 동료를 박에 맞춰 뛰게 하고 머리 위 표시를 움직인다.</summary>
        public void Tick()
        {
            var comps = ctrl.Companions;
            if (comps.Count == 0) return;
            bool raised = ctrl.Sound != null && ctrl.Sound.Raised && ctrl.Phase == HabitatPhase.Explore && ctrl.CompanionsReact;
            double pos = raised ? ctrl.Sound.BeatPosition : -1;
            Vector2 pp = ctrl.Player.transform.position;
            for (int i = 0; i < comps.Count; i++)
            {
                var c = comps[i];
                var s = SlotFor(i);
                if (c.Actor == null) continue;
                Vector2 cp = c.Actor.transform.position;
                // 걷는 중(따라오는 중·싸우는 중)에는 뛰지 않는다: 걷기 그림과 겹치면 미끄러져 보인다.
                bool dance = raised && !c.Actor.Moving && CompanionMusicRules.Hears(Vector2.Distance(cp, pp), c.Down);
                if (dance)
                {
                    float peak = s.Excited ? CompanionMusicRules.HopExcited
                        : ctrl.Sound.Instrument == c.Spec.LikedInstrument ? CompanionMusicRules.HopLiked : CompanionMusicRules.HopPlain;
                    c.Actor.Hop(CompanionMusicRules.HopHeight(pos, peak));
                    // 연주하는 목동 쪽을 본다(듣고 있다는 것이 보이게).
                    if (Mathf.Abs(pp.x - cp.x) > 0.1f) c.Actor.FacingX = Mathf.Sign(pp.x - cp.x);
                    s.Hopping = true;
                }
                else if (s.Hopping)
                {
                    c.Actor.Hop(0);
                    s.Hopping = false;
                }
                UpdateEmote(c, s);
            }
        }

        private void UpdateEmote(CompanionState c, Slot s)
        {
            if (s.Emote == null) return;
            float now = ctrl.Elapsed;
            bool on = now >= s.EmoteFrom && now < s.EmoteUntil && !c.Down;
            if (s.Emote.enabled != on) s.Emote.enabled = on;
            if (!on) return;
            float t = (now - s.EmoteFrom) / EmoteSeconds;
            float head = c.Actor.Body != null && c.Actor.Body.sprite != null ? c.Actor.Body.sprite.bounds.size.y : 1f;
            // 위치는 렌더 격자에 맞춘다(따로 반올림하면 떨려 보인다, 작업 규칙 2번 카메라 격자).
            float y = Units.SnapToRender(head + 0.1f + EmoteRise * t);
            s.Emote.transform.localPosition = new Vector3(0, y, 0);
            var col = s.Emote.color;
            col.a = t < 0.7f ? 1f : Mathf.Clamp01((1 - t) / 0.3f);
            s.Emote.color = col;
        }

        private void ShowEmote(CompanionState c, Slot s, bool heart, float from)
        {
            if (s.Emote == null)
            {
                // 동료마다 한 번만 만들고 다시 쓴다(토막마다 새로 만들지 않게, 작업 규칙 1번).
                var go = new GameObject("CompanionEmote");
                go.transform.SetParent(c.Actor.transform, false);
                s.Emote = go.AddComponent<SpriteRenderer>();
                s.Emote.sortingOrder = 50;
                s.Emote.enabled = false;
            }
            if (heartSprite == null) heartSprite = SpriteRegistry.Frame("fx.heart", "loop", 0);
            if (noteSprite == null) noteSprite = SpriteRegistry.Get("fx.note");
            s.Emote.sprite = heart ? heartSprite : noteSprite;
            s.Emote.color = heart ? Color.white : EchoNoteColor;
            s.EmoteFrom = from;
            s.EmoteUntil = from + EmoteSeconds;
        }

        /// <summary>
        /// 목동이 토막 하나를 불었다(startDsp = 그 토막이 울리기 시작하는 소리 시각). 가장 가까운 동료가 따라 부르고,
        /// 좋아하는 악기면 하트와 이어 불기를 센다. 동료가 오늘 아직 신날 수 있어 진행 줄을 띄웠으면 true(악기를 저절로 넣지 않게).
        /// </summary>
        public bool OnPhrase(double startDsp)
        {
            echoedLast = false;
            if (!ctrl.CompanionsReact)
            {
                // 다른 것에 들려준 토막은 세지 않는다. 이어 불기도 처음부터.
                for (int i = 0; i < slots.Count; i++) slots[i].Streak.Reset();
                return false;
            }
            var comps = ctrl.Companions;
            Vector2 pp = ctrl.Player.transform.position;
            int nearest = -1;
            float best = float.MaxValue;
            bool kept = false;
            double spb = ctrl.Sound.SecondsPerBeat;
            float echoDelay = (float)(startDsp - AudioSettings.dspTime + CompanionMusicRules.EchoDelayBeats * spb);
            for (int i = 0; i < comps.Count; i++)
            {
                var c = comps[i];
                var s = SlotFor(i);
                float d = Vector2.Distance(c.Actor.transform.position, pp);
                if (!CompanionMusicRules.Hears(d, c.Down)) continue;
                if (d < best) { best = d; nearest = i; }
                bool liked = ctrl.Sound.Instrument == c.Spec.LikedInstrument;
                int streak = s.Streak.Hear(liked, ctrl.Elapsed, ctrl.Sound.PhraseSeconds);
                if (liked) ShowEmote(c, s, true, ctrl.Elapsed);
                if (!liked || s.Excited || !CompanionMusicRules.CanExcite(save.CompanionExcitedDay, save.CompanionExcitedIds, save.Day, c.Monster.Id)) continue;
                kept = true;
                string name = HintText.MonsterName(c.Spec.Id);
                string group = "companion.music." + c.Monster.Id;
                if (streak >= CompanionMusicRules.ExciteStreakNeeded) Excite(c, s, name, group);
                else ctrl.PlayResult(PlayVerdict.Info, Hud.Format("companion.music.likes", "{0}: 좋아하는 악기예요! {1}/{2}", name, streak, CompanionMusicRules.ExciteStreakNeeded), group);
            }
            if (nearest >= 0)
            {
                // 한 박 뒤 가장 가까운 동료 하나만 울음으로 따라 부른다(여럿이 한꺼번에 울면 시끄럽다).
                var c = comps[nearest];
                AudioService.ScheduleSfx(SoundKeys.MonsterCall(c.Spec.Id), startDsp + CompanionMusicRules.EchoDelayBeats * spb, EchoCryVolume);
                var s = slots[nearest];
                // 하트가 떠 있으면 하트를 끝까지 보여 주고, 아니면 따라 부르는 순간 초록 음표.
                if (ctrl.Elapsed >= s.EmoteUntil || s.Emote == null || s.Emote.sprite != heartSprite)
                    ShowEmote(c, s, false, ctrl.Elapsed + Mathf.Max(0, echoDelay));
                echoedLast = true;
            }
            return kept;
        }

        private void Excite(CompanionState c, Slot s, string name, string group)
        {
            s.Excited = true;
            ExcitedThisTrip = true;
            save.CompanionExcitedDay = CompanionMusicRules.MarkExcited(save.CompanionExcitedDay, save.CompanionExcitedIds, save.Day, c.Monster.Id);
            storeSave(); // 바로 저장해 껐다 켜서 다시 신나게 하기를 막는다
            Vector2 cp = c.Actor.transform.position;
            HabitatFx.Hearts(ctrl.transform, cp);
            c.Actor.Cheer();
            AudioService.PlaySfx(SoundKeys.MonsterCall(c.Spec.Id), 0.5f);
            ctrl.PlayResult(PlayVerdict.Success, Hud.Format("companion.music.excited_short", "{0}: 신났어요!", name), group);
            ctrl.SayAt(Hud.Format("companion.music.excited", "{0} 신났어요! 이번 나들이 동안 테이밍이 조금 쉬워져요.", HintText.J(name, "이", "가")),
                HabitatController.TopOf(c.Actor));
        }
    }
}
