// 역할: 무대 창 합주 보너스 탭. 무엇이 좋은지 → 라비가 내는 소리 → 지금 할 수 있는 보너스(한 번에 세우기) → 아직 못 하는 보너스 → 특별 보너스.
// 붙이는 곳: 없음 (일반 C# 클래스). StagePanel이 하나 들고 Refresh(값이 바뀔 때)와 Draw(OnGUI)를 부른다.
// 왜: "궁합이 뭐야"라는 사용자 지적. 이름 목록 대신 쉬운 말과 가진 라비 그림으로 보여 주고, 눌러서 바로 세우게 한다.
//     열릴 곡 이름은 미리 말하지 않는다(사용자 결정: 안 열린 곡은 보여 주지 않는다).
using System.Collections.Generic;
using BrambleSong.Audio;
using BrambleSong.Logic;
using BrambleSong.Logic.Sound;
using UnityEngine;

namespace BrambleSong.Village
{
    public sealed class StageBonusSection
    {
        private const float SoundsH = 92, RowH = 40, LaterRowH = 18, Gap = 15, SpecialRowH = 32;
        private const int FacesPerSound = 3;

        /// <summary>보너스 한 줄. group이 있으면 지금 할 수 있는 것.</summary>
        private sealed class Row
        {
            public BandCombo Combo;
            public List<MonsterInstance> Group;
            public string Title, Gain, Hint;
            public bool On;
        }

        private readonly StagePanel panel;
        private readonly VillageContext ctx;
        private readonly BandConcertPlayer player;
        private readonly List<Row> can = new List<Row>(), later = new List<Row>();
        private readonly List<MonsterInstance>[] faces = new List<MonsterInstance>[BandRules.PartCount];
        private readonly string[] partNames = new string[BandRules.PartCount], partWords = new string[BandRules.PartCount];
        private string why1, why2, soundsTitle, noneYet, canTitle, laterTitle, onStage, seatThem;

        public StageBonusSection(StagePanel panel, VillageContext ctx, BandConcertPlayer player)
        {
            this.panel = panel;
            this.ctx = ctx;
            this.player = player;
            for (int i = 0; i < faces.Length; i++) faces[i] = new List<MonsterInstance>();
        }

        /// <summary>굴려 보기 높이(논리 픽셀).</summary>
        public float Height
        {
            get
            {
                float h = 2 + StageGuideGui.WhyStep + SoundsH + Gap;
                if (can.Count > 0) h += CanH + Gap;
                if (later.Count > 0) h += LaterH + Gap;
                return h + panel.SpecialHeight + 6;
            }
        }

        private float CanH { get { return 12 + can.Count * RowH; } }

        private float LaterH
        {
            get
            {
                float h = 16;
                foreach (var r in later) h += r.Hint != null ? LaterRowH * 2 - 2 : LaterRowH;
                return h;
            }
        }

        /// <summary>목록을 다시 만든다. 저장 값이 바뀔 때만 StagePanel.Rebuild가 부른다. active = 지금 무대에서 이뤄진 보너스.</summary>
        public void Refresh(BandSongId song, List<BandCombo> active)
        {
            var save = ctx.Save;
            why1 = VillageText.Get("band.bonus.why1", "잘 어울리는 라비를 함께 세우면 공연에서 받는 멜이 늘어요.");
            why2 = VillageText.Get("band.bonus.why2", "처음 이루면 새 곡이 열리는 보너스도 있어요.");
            soundsTitle = VillageText.Format("band.bonus.sounds", "라비가 내는 소리 {0}가지", BandRules.PartCount);
            noneYet = VillageText.Get("band.bonus.none_yet", "아직 없어요");
            canTitle = VillageText.Get("band.bonus.can", "지금 가진 라비로 할 수 있어요");
            laterTitle = VillageText.Get("band.bonus.later", "라비를 더 만나거나 무대를 키우면 할 수 있어요");
            onStage = VillageText.Get("band.bonus.on", "지금 세웠어요");
            seatThem = VillageText.Get("band.bonus.seat", "이대로 세우기");

            for (int p = 0; p < BandRules.PartCount; p++)
            {
                faces[p].Clear();
                partNames[p] = StagePanel.PartName((BandPart)p);
                partWords[p] = StageGuideGui.Does((BandPart)p);
            }
            foreach (var m in save.Ranch)
            {
                if (LabiGrowthRules.IsKid(m)) continue;
                var list = faces[(int)StageGuideGui.PartOf(m)];
                if (list.Count < FacesPerSound && !list.Exists(o => o.SpeciesId == m.SpeciesId)) list.Add(m); // 같은 종을 거듭 보여 주지 않는다
            }

            can.Clear();
            later.Clear();
            string newSong = VillageText.Get("band.bonus.new_song", "처음이면 새 곡이 열려요");
            var group = new List<MonsterInstance>();
            for (int i = 0; i < BandRules.ComboCount; i++)
            {
                var c = (BandCombo)i;
                bool found = save.FoundCombos.Contains(i);
                var row = new Row { Combo = c, Title = StagePanel.ComboDesc(c), On = active.Contains(c) };
                row.Gain = VillageText.Format("band.bonus.mel", "공연 멜 +{0}%", Mathf.RoundToInt((float)(BandRules.ComboBonus(c) * 100)));
                if (found) row.Gain += " · " + StagePanel.ComboName(c); // 이룬 보너스는 이름도 안다
                if (StageGuideRules.Makeable(save, song, c, group))
                {
                    if (StageGuideRules.OpensNewSong(save, c)) row.Gain += " · " + newSong;
                    row.Group = new List<MonsterInstance>(group);
                    can.Add(row);
                }
                else
                {
                    row.Hint = panel.JamHint(c);
                    later.Add(row);
                }
            }
            // 아직 안 해 본 것을 먼저, 그 안에서는 많이 주는 것부터(List.Sort는 같은 값의 순서를 지키지 않아 번호로 마무리한다).
            can.Sort((a, b) =>
            {
                int fa = save.FoundCombos.Contains((int)a.Combo) ? 1 : 0, fb = save.FoundCombos.Contains((int)b.Combo) ? 1 : 0;
                if (fa != fb) return fa - fb;
                int more = BandRules.ComboBonus(b.Combo).CompareTo(BandRules.ComboBonus(a.Combo));
                return more != 0 ? more : a.Combo.CompareTo(b.Combo);
            });
        }

        public void Draw(Rect r)
        {
            float s = VillageGui.S;
            float x = r.x + 2 * s, w = r.width - 4 * s, y = r.y + 2 * s;
            StageGuideGui.Why(x, y, w, why1, why2);
            y += StageGuideGui.WhyStep * s;
            DrawSounds(new Rect(x, y, w, SoundsH * s));
            y += (SoundsH + Gap) * s;
            if (can.Count > 0)
            {
                StageGui.Section(new Rect(x, y, w, CanH * s), canTitle, UiSkin.Good);
                for (int i = 0; i < can.Count; i++)
                    if (DrawCan(new Rect(x + 8 * s, y + (10 + i * RowH) * s, w - 16 * s, (RowH - 4) * s), can[i])) return; // 세우면 목록을 다시 만든다
                y += (CanH + Gap) * s;
            }
            if (later.Count > 0)
            {
                StageGui.Section(new Rect(x, y, w, LaterH * s), laterTitle, UiSkin.Line);
                float ly = y + 11 * s;
                foreach (var row in later)
                {
                    StageGuideGui.Text(x + 12 * s, ly, w - 250 * s, row.Title, UiSkin.Text);
                    StageGuideGui.Text(x + w - 236 * s, ly, 224 * s, row.Gain, UiSkin.Dim, false, TextAnchor.MiddleRight);
                    if (row.Hint != null) StageGuideGui.Text(x + 20 * s, ly + 15 * s, w - 32 * s, row.Hint, UiSkin.RoleTeal); // 목장 합주에서 들은 단서
                    ly += (row.Hint != null ? LaterRowH * 2 - 2 : LaterRowH) * s;
                }
                y += (LaterH + Gap) * s;
            }
            panel.DrawSpecial(new Rect(r.x, y, r.width, panel.SpecialHeight * s));
        }

        private void DrawSounds(Rect c)
        {
            float s = VillageGui.S;
            StageGui.Section(c, soundsTitle, UiSkin.Accent);
            float gap = 5 * s, pw = (c.width - 16 * s - gap * (BandRules.PartCount - 1)) / BandRules.PartCount;
            for (int p = 0; p < BandRules.PartCount; p++)
            {
                var card = new Rect(c.x + 8 * s + p * (pw + gap), c.y + 11 * s, pw, 74 * s);
                var col = UiSkin.PartColors[p];
                StageGui.Card(card, UiSkin.Soft(col), UiSkin.Darken(col, 0.1f));
                Hud.Fill(new Rect(card.x + s, card.y + s, card.width - 2 * s, 2 * s), col);
                StageGuideGui.Text(card.x, card.y + 4 * s, pw, partNames[p], UiSkin.Deep(col), true, TextAnchor.MiddleCenter);
                StageGuideGui.Text(card.x, card.y + 18 * s, pw, partWords[p], UiSkin.Text, false, TextAnchor.MiddleCenter);
                if (faces[p].Count == 0) { StageGuideGui.Text(card.x, card.y + 46 * s, pw, noneYet, UiSkin.Dim, false, TextAnchor.MiddleCenter); continue; }
                float iw = 36 * s, ox = card.x + (pw - faces[p].Count * iw) / 2;
                for (int k = 0; k < faces[p].Count; k++) StageGuideGui.Labi(new Rect(ox + k * iw, card.y + 35 * s, iw, 36 * s), faces[p][k], false);
            }
        }

        private bool DrawCan(Rect r, Row row)
        {
            float s = VillageGui.S;
            StageGui.Card(r, row.On ? UiSkin.Selected : UiSkin.NoteFill, row.On ? UiSkin.Good : UiSkin.Line);
            float iw = 30 * s;
            for (int k = 0; k < row.Group.Count; k++) StageGuideGui.Labi(new Rect(r.x + 4 * s + k * iw, r.y + 3 * s, iw, 30 * s), row.Group[k], false);
            // 그림이 셋이 넘는 줄(다섯 소리 모두)만 글을 더 오른쪽으로 민다. 나머지는 글 첫머리를 맞춘다.
            float tx = r.x + 10 * s + Mathf.Max(3, row.Group.Count) * iw, bw = 112 * s;
            float tw = r.xMax - bw - 10 * s - tx;
            StageGuideGui.Text(tx, r.y + 4 * s, tw, row.Title, UiSkin.Text, true);
            StageGuideGui.Text(tx, r.y + 19 * s, tw, row.Gain, UiSkin.Good);
            var b = new Rect(r.xMax - bw - 6 * s, r.y + 7 * s, bw, 22 * s);
            if (row.On) { StageGuideGui.Text(b.x, b.y, bw, onStage, UiSkin.Good, true, TextAnchor.MiddleCenter, 22); return false; }
            if (!StageGui.Button(b, seatThem, StageGui.Look.Normal)) return false;
            if (player != null && player.Playing) player.Stop(); // 편성이 바뀌면 듣던 소리와 달라진다
            StageGuideRules.SeatGroup(ctx.Save, panel.SelectedSong, row.Combo, row.Group);
            AudioService.PlaySfx(SoundKeys.UiConfirm);
            ctx.Commit();
            return true;
        }
    }
}
