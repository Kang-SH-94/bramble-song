// 역할: 곡 고르기 창. 그림 카드로 곡을 보여 주고 글자·첫소리·분위기·빠르기로 찾는다. 안 열린 곡은 맨 아래 한 줄로 접어 둔다.
// 붙이는 곳: 없음. 무대 창(StagePanel)과 공연 테스트(BandTestScreen)가 UiRoot.Push로 띄운다.
// 왜 창을 따로 여나: 곡이 많아 무대 창에 다 늘어놓으면 자리만 차지하고 어지럽다(사용자 지적). 규칙은 SongFinderRules.
using System;
using System.Collections.Generic;
using BrambleSong.Localization;
using BrambleSong.Logic;
using BrambleSong.Village;
using UnityEngine;

namespace BrambleSong.UI
{
    /// <summary>곡 고르기 창을 여는 쪽이 넘기는 것.</summary>
    public sealed class SongPickerSetup
    {
        public SaveData Save;
        /// <summary>하트·최근 곡 목록. 무대 창은 저장의 것, 공연 테스트는 따로 둔 것.</summary>
        public List<int> Favorites, Recents;
        /// <summary>지금 고른 곡(언어 버전이면 그 버전).</summary>
        public BandSongId Current;
        public BandDifficulty Difficulty;
        /// <summary>오른쪽 칸에서 난이도를 바꿨을 때. 없으면 난이도 칸은 최고 등급만 보여 준다(무대 창은 난이도를 따로 고른다).</summary>
        public Action<BandDifficulty> DifficultyPicked;
        public SongPreview Preview;
        /// <summary>정했을 때. 언어 버전이 있는 곡은 버전 번호를 넘긴다.</summary>
        public Action<BandSongId> Picked;
        /// <summary>하트를 바꿨을 때(저장).</summary>
        public Action FavoritesChanged;
        /// <summary>공연 테스트처럼 이미 일시정지 소리를 켜 둔 화면이면 false.</summary>
        public bool OwnsPausedAudio = true;
    }

    public sealed class SongPickerScreen : FinderScreen
    {
        private const int ZoneHeart = ZoneCustom, ZoneVersion = ZoneCustom + 1, ZonePreview = ZoneCustom + 2, ZonePick = ZoneCustom + 3, ZoneDifficulty = ZoneCustom + 4;

        private readonly SongPickerSetup setup;
        private readonly List<BandSongId> shown = new List<BandSongId>();
        private readonly List<BandSongId> lockedSongs = new List<BandSongId>();
        private readonly string[][] words = new string[BandSongBook.Order.Length][];
        private readonly string[] names = new string[BandSongBook.Order.Length];
        private readonly string[] tags = new string[BandSongBook.Order.Length];
        private readonly string[] ranks = new string[BandSongBook.Order.Length];
        private readonly int[] rankIndex = new int[BandSongBook.Order.Length];
        private readonly string[] pictures = new string[BandSongBook.Order.Length];
        private readonly List<BandSongId> versions = new List<BandSongId>();
        private readonly List<string> versionLabels = new List<string>();
        private readonly string[] diffNames = new string[BandChart.DifficultyCount];
        private readonly string[] bestTexts = new string[BandChart.DifficultyCount];
        private readonly int[] bestRank = new int[BandChart.DifficultyCount];
        private bool showLocked;
        private bool placed; // 처음 열 때 지금 곡에 칸을 맞췄는지
        private BandSongId version; // 오른쪽 칸의 곡(언어 버전까지)
        private string listening, sideName, sideTags, howTitle, howText, bestTitle, favoriteLabel, previewOn, previewOff;

        public SongPickerScreen(SongPickerSetup setup)
        {
            this.setup = setup;
            version = setup.Current;
        }

        protected override int Count { get { return shown.Count; } }
        protected override int Columns { get { return 4; } }
        protected override int CardHeight { get { return 110; } }
        protected override bool HasFoot { get { return true; } }
        protected override int OrderCount { get { return SongFinderRules.OrderCount; } }

        public override void OnOpen()
        {
            if (setup.OwnsPausedAudio) SongPreview.AllowWhilePaused(true);
            base.OnOpen();
        }

        public override void OnClose()
        {
            setup.Preview.Stop();
            if (setup.OwnsPausedAudio) SongPreview.AllowWhilePaused(false);
            base.OnClose();
        }

        public override void Refresh()
        {
            Title = Loc.Get("find.song.title");
            Hint = Loc.Get("find.song.hint");
            PickLabel = Loc.Get("find.song.pick");
            bestTitle = Loc.Get(setup.DifficultyPicked != null ? "dev.bandtest.difficulty" : "find.best");
            favoriteLabel = Loc.Get("find.tab.favorite");
            howTitle = Loc.Get("find.how");
            previewOff = Loc.Get("band.preview");
            previewOn = Loc.Get("band.preview.stop");
            TabLabels = new[] { Loc.Get("find.tab.all"), Loc.Get("find.tab.favorite"), Loc.Get("find.tab.recent"), Loc.Get("find.tab.uncleared") };
            for (int i = 0; i < diffNames.Length; i++) diffNames[i] = StagePanel.DifficultyName((BandDifficulty)i);
            for (int i = 0; i < names.Length; i++)
            {
                var id = BandSongBook.Order[i];
                names[i] = StagePanel.SongName(id);
                string mood = MoodName(SongFinderRules.MoodOf(id)), speed = SpeedName(SongFinderRules.SpeedOf(BandSongBook.Get(id).FeltBpm));
                tags[i] = TagsOf(id);
                words[i] = new[] { names[i], mood, speed };
                pictures[i] = PictureOf(id);
                var root = setup.Save;
                var played = BandSongBook.IsUnlocked(root, id) ? BandSongVersions.Ensure(root, id, Loc.Current) : id;
                var rec = BandRecords.Find(root, played, setup.Difficulty);
                rankIndex[i] = rec != null && rec.BestScore > 0 ? rec.BestRank : -1;
                ranks[i] = rankIndex[i] >= 0 ? BandPlaySession.RankText((BandRank)rec.BestRank) + (rec.FullCombo ? "★" : "") : null;
            }
            base.Refresh();
        }

        /// <summary>곡 그림 자리(PictureCache.Get). 언어 버전도 바탕 곡 그림을 쓴다.</summary>
        public static string PictureOf(BandSongId id)
        {
            return "SongArt/" + BandSongVersions.BaseOf(id).ToString().ToLowerInvariant();
        }

        /// <summary>"신나는 · 빠름" 한 줄(무대 창도 같은 글을 쓴다).</summary>
        public static string TagsOf(BandSongId id)
        {
            return MoodName(SongFinderRules.MoodOf(BandSongVersions.BaseOf(id))) + " · " + SpeedName(SongFinderRules.SpeedOf(BandSongBook.Get(id).FeltBpm));
        }

        private static string MoodName(SongMood? m)
        {
            if (!m.HasValue) return "";
            return Loc.Get(m.Value == SongMood.Lively ? "find.mood.lively" : m.Value == SongMood.Merry ? "find.mood.merry" : "find.mood.calm");
        }

        private static string SpeedName(SongSpeed s)
        {
            switch (s)
            {
                case SongSpeed.Slow: return Loc.Get("find.speed.slow");
                case SongSpeed.Medium: return Loc.Get("find.speed.medium");
                case SongSpeed.Fast: return Loc.Get("find.speed.fast");
                default: return Loc.Get("find.speed.very_fast");
            }
        }

        // ---------- 목록 ----------

        protected override void Refilter()
        {
            var order = (SongOrder)OrderIndex;
            SongFinderRules.Filter(setup.Save, setup.Favorites, setup.Recents, SongGroup.Locked, order, Query, words, names, lockedSongs);
            if (lockedSongs.Count == 0 && Query.Length == 0) showLocked = false;
            var group = showLocked ? SongGroup.Locked : (SongGroup)TabIndex;
            SongFinderRules.Filter(setup.Save, setup.Favorites, setup.Recents, group, order, Query, words, names, shown);
            OrderLabel = Loc.Get(order == SongOrder.Basic ? "find.order.basic" : order == SongOrder.Name ? "find.order.name" : "find.order.slow");
            EmptyText = Loc.Get(Query.Length > 0 ? "find.none" : "find.none_group");
            FootLabel = showLocked ? Loc.Get("find.locked_close") : lockedSongs.Count > 0 ? Loc.Format("find.locked_open", lockedSongs.Count) : null;
            if (placed) return;
            placed = true;
            Picked = shown.IndexOf(BandSongVersions.BaseOf(setup.Current));
        }

        protected override void OnTabKey(int direction)
        {
            showLocked = false;
            base.OnTabKey(direction);
        }

        protected override void OnFoot()
        {
            showLocked = !showLocked;
            Picked = 0;
            UiAudio.Play(UiSfx.Move);
            Reload();
        }

        private bool HasSong { get { return Picked >= 0 && Picked < shown.Count; } }

        protected override void OnPickedChanged()
        {
            versions.Clear();
            versionLabels.Clear();
            if (!HasSong) { setup.Preview.Stop(); return; }
            var id = shown[Picked];
            if (!showLocked)
            {
                // 지금 고른 버전을 그대로 두고, 다른 곡이면 그 곡에서 마지막에 고른 버전을 쓴다.
                if (BandSongVersions.BaseOf(version) != id || (version == id && id != BandSongVersions.Ensure(setup.Save, id, Loc.Current)))
                    version = BandSongVersions.Ensure(setup.Save, id, Loc.Current);
                BandSongVersions.Choices(setup.Save, id, BandSongVersions.Ready, versions);
                foreach (var v in versions) versionLabels.Add(StagePanel.LanguageName(BandSongVersions.LanguageOf(v).Value));
            }
            if (!setup.Preview.IsPlaying(version) || showLocked) setup.Preview.Stop();
            BuildSide(id);
        }

        private void BuildSide(BandSongId id)
        {
            int at = Array.IndexOf(BandSongBook.Order, id);
            sideName = names[at];
            listening = Loc.Format("find.listening", StagePanel.SongName(version));
            var data = BandSongBook.Get(showLocked ? id : version);
            int seconds = Mathf.RoundToInt((float)(data.Bars * BandSongBook.StepsPerBar * data.StepSeconds));
            sideTags = tags[at] + " · " + Loc.Format("find.length", seconds / 60, (seconds % 60).ToString("00"));
            howText = showLocked ? HowToOpen(id) : null;
            for (int d = 0; d < bestTexts.Length; d++)
            {
                var rec = BandRecords.Find(setup.Save, version, (BandDifficulty)d);
                bool has = rec != null && rec.BestScore > 0;
                bestRank[d] = has ? rec.BestRank : -1;
                bestTexts[d] = has ? BandPlaySession.RankText((BandRank)rec.BestRank) + (rec.FullCombo ? "★" : "") : "-";
            }
        }

        /// <summary>안 열린 곡을 여는 방법. 아직 못 찾은 궁합은 이름을 숨기는 규칙(궁합 탭)대로 이름 없이 하는 일만 적는다.</summary>
        private static string HowToOpen(BandSongId id)
        {
            if (BandSongUnlocks.NeedsQuest(id)) return Loc.Get("find.how.quest");
            var special = BandSongUnlocks.SpecialFor(id, BandSongUnlocks.Special);
            if (special != null) return Loc.Get(special.NameKey + ".riddle");
            var combo = BandSongUnlocks.ComboFor(id);
            if (combo.HasValue) return Loc.Format("find.how.combo", Loc.Get(BandRules.ComboDescKey(combo.Value)));
            return Loc.Get("find.how.score");
        }

        protected override void Confirm()
        {
            if (!HasSong || showLocked) { UiAudio.Play(UiSfx.Denied); return; }
            UiAudio.Play(UiSfx.Confirm);
            var chosen = version;
            Root.Pop(this);
            setup.Picked(chosen);
        }

        protected override void OnZone(int kind, int index)
        {
            switch (kind)
            {
                case ZoneHeart:
                    SongFinderRules.ToggleFavorite(setup.Favorites, (BandSongId)index);
                    UiAudio.Play(UiSfx.Change);
                    if (setup.FavoritesChanged != null) setup.FavoritesChanged();
                    if (TabIndex == (int)SongGroup.Favorite && !showLocked) Reload(); // 하트 묶음을 보는 중이면 목록에서 바로 빠진다
                    break;
                case ZoneVersion:
                    version = versions[index];
                    UiAudio.Play(UiSfx.Change);
                    OnPickedChanged();
                    break;
                case ZoneDifficulty:
                    setup.Difficulty = (BandDifficulty)index;
                    setup.DifficultyPicked(setup.Difficulty);
                    UiAudio.Play(UiSfx.Change);
                    Refresh(); // 카드의 등급도 그 난이도 것으로 바뀐다
                    break;
                case ZonePreview: setup.Preview.Toggle(version); break;
                case ZonePick: Confirm(); break;
            }
        }

        // ---------- 그리기 ----------

        protected override void DrawCard(UiRect r, int index, bool picked)
        {
            var id = shown[index];
            int at = Array.IndexOf(BandSongBook.Order, id);
            GladeGui.Paper(r, picked);
            var pic = GladeGui.Mount(CardPicture(r));
            DrawPicture(pic, pictures[at], showLocked);
            Line(new UiRect(r.X + 6, r.Bottom - 38, r.W - 12, 16), names[at], UiSkin.Text);
            Line(new UiRect(r.X + 6, r.Bottom - 23, r.W - 12, 16), tags[at], UiSkin.Dim);
            if (showLocked) return;
            if (ranks[at] != null)
            {
                int bw = TextWidth(ranks[at]) + 8;
                var badge = new UiRect(pic.X + 3, pic.Y + 3, bw, 16);
                MenuDraw.Fill(badge, UiSkin.NoteFill);
                Line(badge, ranks[at], UiSkin.RankColor(rankIndex[at]));
            }
            HeartButton(new UiRect(pic.Right - 21, pic.Y + 3, 18, 18), setup.Favorites.Contains((int)id), ZoneHeart, (int)id);
        }

        /// <summary>곡 그림. 안 열린 곡은 그림이 단서를 흘리지 않게 그림 대신 자물쇠만 보여 준다.</summary>
        public static void DrawPicture(UiRect r, string path, bool locked)
        {
            var sr = MenuDraw.ToScreen(r);
            UiSkin.Fill(sr, UiSkin.RoleLock);
            if (locked) StageGui.Lock(Mathf.Round(sr.center.x - 9 * MenuDraw.Scale), Mathf.Round(sr.center.y - 10 * MenuDraw.Scale), 3, UiSkin.RoleLockText);
            else PictureCache.DrawCover(sr, PictureCache.Get(path), Color.white);
        }

        /// <summary>미리 듣는 동안 지금 듣는 곡 이름. 가사가 있는 곡은 이 줄(너비 300 이상)이 지금 부르는 가사 자리다(가사 표시는 따로 만드는 중).</summary>
        protected override void DrawFootSide(UiRect r)
        {
            if (setup.Preview.IsPlaying(version)) Line(r, listening, UiSkin.Accent);
        }

        protected override void DrawSide(UiRect r)
        {
            if (!HasSong) return;
            var id = shown[Picked];
            int x = r.X, w = r.W, y = r.Y, versionH = (versions.Count + 1) / 2 * 25;
            // 그림 높이는 창 높이에 맞춰 줄인다: 언어 단추 두 줄이 붙어도 아래 단추까지 다 들어가게.
            int picH = Mathf.Min(170, r.H - 218 - versionH);
            DrawPicture(GladeGui.Mount(new UiRect(x, y, w, picH)), PictureOf(id), showLocked);
            y += picH + 5;
            GladeGui.Big(new UiRect(x, y, w, 26), sideName, 20, UiSkin.Text);
            y += 26;
            Line(new UiRect(x, y, w, 16), sideTags, UiSkin.Dim, TextAnchor.MiddleLeft);
            y += 21;
            if (showLocked)
            {
                GladeGui.Head(x, y, w, howTitle);
                MenuDraw.Wrapped(new UiRect(x, y + 22, w, r.Bottom - y - 22), howText, UiSkin.Text);
                return;
            }
            for (int i = 0; i < versions.Count; i++)
                ZoneButton(new UiRect(x + i % 2 * (w / 2 + 2), y + i / 2 * 25, w / 2 - 2, 22), versionLabels[i],
                    !BandSongVersions.IsOpen(setup.Save, versions[i]) ? StageGui.Look.Locked : versions[i] == version ? StageGui.Look.Selected : StageGui.Look.Normal, ZoneVersion, i);
            y += versionH;
            GladeGui.Head(x, y, w, bestTitle);
            y += GladeGui.HeadH + 4;
            int bw = (w - 9) / 4;
            for (int d = 0; d < bestTexts.Length; d++)
            {
                var box = new UiRect(x + d * (bw + 3), y, bw, 34);
                GladeGui.Difficulty(box, diffNames[d], bestTexts[d], d, setup.DifficultyPicked != null && d == (int)setup.Difficulty);
                if (setup.DifficultyPicked != null) AddZone(box, ZoneDifficulty, d);
            }
            var go = new UiRect(x, r.Bottom - 40, w, 40);
            bool heart = setup.Favorites.Contains((int)id);
            var fav = new UiRect(x, go.Y - 58, w, 24);
            GladeGui.Chip(fav, favoriteLabel, heart);
            UiSkin.Icon(MenuDraw.ToScreen(new UiRect(fav.X + 12, fav.Y + 7, 10, 10)), UiIcon.Heart, heart ? UiSkin.RoleGoHi : UiSkin.RoleLockText);
            AddZone(fav, ZoneHeart, (int)id);
            var listen = new UiRect(x, go.Y - 30, w, 23);
            StageGui.Outline(MenuDraw.ToScreen(listen), setup.Preview.IsPlaying(version) ? previewOn : previewOff, UiSkin.RoleTeal, true);
            AddZone(listen, ZonePreview);
            GoButton(go, PickLabel, false, ZonePick);
        }
    }
}
