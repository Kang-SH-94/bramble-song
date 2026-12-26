// 역할: 지나가는 무리가 가락에 반응하는 모습(박에 맞춰 뛰기, 머리 위 음표·하트·물음표, 하트 칸)과 대답 소리.
// 붙이는 곳: 없음. HabitatEvents가 하나 만들고 토막을 불 때 Hear, 매 프레임 Tick, 그릴 때 Draw를 부른다.
// 표시를 HUD 층(OnGUI)에 그리는 까닭: 세계 그림은 밤에 같이 어두워져 안 보인다(작업 규칙 2번).
using System.Collections.Generic;
using BrambleSong.Audio;
using BrambleSong.Logic;
using BrambleSong.Logic.Sound;
using UnityEngine;

namespace BrambleSong
{
    public sealed class HerdReaction
    {
        // 대답하는 울음 크기: 목동 가락보다 작게(귀 피로 막기). 한 마리만 운다(여럿이 한꺼번에 울면 시끄럽다).
        private const float CryVolume = 0.35f;
        private static readonly Color HeartFull = new Color32(236, 104, 120, 255);
        private static readonly Color HeartEmpty = new Color32(92, 80, 84, 255);
        private static readonly Color NoteColor = new Color(0.6f, 0.88f, 0.64f);

        private HerdMood mood;
        private float startAt, beatSeconds = 0.5f;

        /// <summary>방금 분 토막에 반응을 시작한다. 토막 소리가 실제로 나는 순간부터 박을 센다.</summary>
        public void Hear(HabitatController ctrl, string speciesId, HerdMood next)
        {
            mood = next;
            double startDsp = ctrl.Sound.LastStartDsp;
            beatSeconds = Mathf.Max(0.1f, (float)ctrl.Sound.SecondsPerBeat);
            startAt = ctrl.Elapsed + Mathf.Max(0, (float)(startDsp - AudioSettings.dspTime));
            if (next != HerdMood.Puzzled) AudioService.ScheduleSfx(SoundKeys.MonsterCall(speciesId), startDsp + CompanionMusicRules.EchoDelayBeats * beatSeconds, CryVolume);
        }

        private double Beat(HabitatController ctrl) { return (ctrl.Elapsed - startAt) / beatSeconds; }

        public void Tick(HabitatController ctrl, List<Actor> herd)
        {
            if (mood == HerdMood.None) return;
            double beat = Beat(ctrl);
            for (int i = 0; i < herd.Count; i++)
            {
                // 걷는 중에는 뛰지 않는다: 걷기 그림과 겹치면 미끄러져 보인다.
                herd[i].Hop(herd[i].Moving ? 0 : HerdReactionRules.Hop(mood, beat, i, herd.Count));
            }
            if (beat >= HerdReactionRules.BeatsOf(mood)) mood = HerdMood.None; // 위에서 이미 모두 제자리로 내려놓았다
        }

        /// <summary>charm: 찬 하트 수(0보다 작으면 하트 칸을 그리지 않는다).</summary>
        public void Draw(HabitatController ctrl, GameRoot root, List<Actor> herd, int charm, float s, BubbleAvoidRules avoid)
        {
            if (Event.current.type != EventType.Repaint) return;
            var area = root.View.ScreenRect;
            double beat = Beat(ctrl);
            float sumX = 0, top = float.MaxValue;
            int seen = 0;
            for (int i = 0; i < herd.Count; i++)
            {
                if (!herd[i].gameObject.activeSelf) continue;
                var head = root.View.WorldToGui(HabitatController.TopOf(herd[i]));
                sumX += head.x;
                top = Mathf.Min(top, head.y);
                seen++;
                if (mood != HerdMood.None && HerdReactionRules.ShowsMark(mood, beat, i)) DrawMark(new Vector2(head.x, head.y), s);
            }
            if (charm < 0 || seen == 0) return;

            const int need = HabitatEventRules.LureNeeded;
            float cell = 12 * s, gap = 3 * s, pad = 5 * s;
            float w = need * cell + (need - 1) * gap + pad * 2, h = cell + pad * 2;
            // 머리 위 표시(12칸) 위에 놓고, 화면 끝에서는 안으로 당긴다.
            float x = Mathf.Clamp(sumX / seen - w / 2, area.x + 4 * s, area.xMax - w - 4 * s);
            float y = Mathf.Max(top - 18 * s - h, area.y + 4 * s);
            y = avoid.PlaceY(x, y, w, h, area.y + 4 * s, 2 * s); // 목동 머리 위 결과 줄을 덮지 않게
            var box = new Rect(Mathf.Round(x), Mathf.Round(y), w, h);
            Hud.PlainBox(box, 0.85f);
            for (int i = 0; i < need; i++)
                UiSkin.Icon(new Rect(box.x + pad + i * (cell + gap), box.y + pad, cell, cell), UiIcon.Heart, i < charm ? HeartFull : HeartEmpty);
            avoid.Reserve(box.x, box.y, box.width, box.height);
        }

        private void DrawMark(Vector2 head, float s)
        {
            float size = 12 * s, o = Mathf.Max(1, Mathf.Round(s * 0.5f));
            var r = new Rect(Mathf.Round(head.x - size / 2), Mathf.Round(head.y - size - 3 * s), size, size);
            var icon = mood == HerdMood.Puzzled ? UiIcon.Question : mood == HerdMood.Listens ? UiIcon.Note : UiIcon.Heart;
            var col = mood == HerdMood.Puzzled ? UiSkin.TextOnDark : mood == HerdMood.Listens ? NoteColor : HeartFull;
            // 어두운 테를 둘러 밝은 풀밭에서도 밤에도 보이게 한다.
            UiSkin.Icon(new Rect(r.x - o, r.y, size, size), icon, UiSkin.Outline);
            UiSkin.Icon(new Rect(r.x + o, r.y, size, size), icon, UiSkin.Outline);
            UiSkin.Icon(new Rect(r.x, r.y - o, size, size), icon, UiSkin.Outline);
            UiSkin.Icon(new Rect(r.x, r.y + o, size, size), icon, UiSkin.Outline);
            UiSkin.Icon(r, icon, col);
        }
    }
}
