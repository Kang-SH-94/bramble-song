// 역할: 곡 고르기 창. 그림 카드로 곡을 보여 주고 글자·첫소리·분위기·빠르기로 찾는다. 안 열린 곡은 이름도 개수도 보여 주지 않는다(사용자 결정).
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
        /// <summary>난이도 단계를 잴 키 수와 길이(전체로 치는지).</summary>
        public int Keys = BandChart.KeyPicks[0];
        public bool FullSongs;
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
        private readonly SongLyricLine lyric = new SongLyricLine(TextAnchor.MiddleCenter);
        private readonly List<BandSongId> shown = new List<BandSongId>();
        private readonly string[][] words = new string[BandSongBook.Order.Length][];
        private readonly string[] names = new string[BandSongBook.Order.Length];
        private readonly string[] tags = new string[BandSongBook.Order.Length];
        private readonly string[] ranks = new string[BandSongBook.Order.Length];
        private readonly SongLevelGui levels = new SongLevelGui();
        private readonly BandSongId[] playedIds = new BandSongId[BandSongBook.Order.Length]; // 카드의 곡(언어 버전까지)
        private readonly int[] rankIndex = new int[BandSongBook.Order.Length];
        private readonly bool[] isNew = new bool[BandSongBook.Order.Length];
        private readonly string[] languageBadges = new string[BandSongBook.Order.Length]; // 언어 버전이 여럿인 곡만 "언어 4가지"
        private readonly List<SongGroup> groups = new List<SongGroup>(); // 탭 차례대로의 묶음(NEW는 있을 때만)
        private readonly List<bool> versionNew = new List<bool>();
        private string newLabel, versionTitle;
        private readonly string[] pictures = new string[BandSongBook.Order.Length];
        private readonly List<BandSongId> versions = new List<BandSongId>();
        private readonly List<string> versionLabels = new List<string>();
        private readonly string[] diffNames = new string[BandChart.DifficultyCount];
        private readonly string[] bestTexts = new string[BandChart.DifficultyCount];
        private readonly int[] bestRank = new int[BandChart.DifficultyCount];
        private bool placed; // 처음 열 때 지금 곡에 칸을 맞췄는지
        private BandSongId version; // 오른쪽 칸의 곡(언어 버전까지)
        private string sideName, sideTags, bestTitle, favoriteLabel, previewOn, previewOff;

        public SongPickerScreen(SongPickerSetup setup)
        {
            this.setup = setup;
            version = setup.Current;
        }

        protected override int Count { get { return shown.Count; } }
        protected override int Columns { get { return 4; } }
        protected override int CardHeight { get { return 110; } }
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
            bestTitle = Loc.Get(setup.DifficultyPicked != null ? "find.difficulty" : "find.best");
            favoriteLabel = Loc.Get("find.tab.favorite");
            previewOff = Loc.Get("band.preview");
            previewOn = Loc.Get("band.preview.stop");
            newLabel = Loc.Get("find.new");
            levels.Refresh();
            BuildTabs();
            for (int i = 0; i < diffNames.Length; i++) diffNames[i] = StagePanel.DifficultyName((BandDifficulty)i);
            for (int i = 0; i < names.Length; i++)
            {
                var id = BandSongBook.Order[i];
                names[i] = StagePanel.SongName(id);
                string mood = MoodName(SongFinderRules.MoodOf(id)), speed = SpeedName(SongFinderRules.SpeedOf(BandSongBook.Get(id).FeltBpm));
                tags[i] = TagsOf(id);
                words[i] = new[] { names[i], mood, speed };
                pictures[i] = PictureOf(id);
                isNew[i] = NewSongRules.IsNew(setup.Save, id);
                BandSongVersions.Choices(setup.Save, id, BandSongVersions.Ready, versions);
                languageBadges[i] = versions.Count > 0 ? Loc.Format("find.languages", versions.Count) : null;
                var root = setup.Save;
                var played = BandSongBook.IsUnlocked(root, id) ? BandSongVersions.Ensure(root, id, Loc.Current) : id;
                playedIds[i] = played;
                var rec = BandRecords.FindBest(root, played, setup.Difficulty);
                rankIndex[i] = rec != null && rec.BestScore > 0 ? rec.BestRank : -1;
                ranks[i] = rankIndex[i] >= 0 ? BandPlaySession.RankText((BandRank)rec.BestRank) + (rec.FullCombo ? "★" : "") : null;
            }
            base.Refresh();
        }

        /// <summary>묶음 탭. NEW는 새 곡이 있을 때만 둘째 자리에 개수와 함께 낀다. 창을 연 동안에는 들어도 탭을 없애지 않는다(누르던 자리가 밀리지 않게).</summary>
        private void BuildTabs()
        {
            int news = NewSongRules.Count(setup.Save);
            bool keep = groups.Contains(SongGroup.New);
            groups.Clear();
            var labels = new List<string>();
            groups.Add(SongGroup.All); labels.Add(Loc.Get("find.tab.all"));
            if (news > 0 || keep) { groups.Add(SongGroup.New); labels.Add(newLabel + " " + news); }
            groups.Add(SongGroup.Favorite); labels.Add(Loc.Get("find.tab.favorite"));
            groups.Add(SongGroup.Recent); labels.Add(Loc.Get("find.tab.recent"));
            groups.Add(SongGroup.NotCleared); labels.Add(Loc.Get("find.tab.uncleared"));
            TabLabels = labels.ToArray();
        }

        /// <summary>지금 보는 곡을 들은 것으로 적는다. 목록 차례는 창을 다시 열 때 바뀐다(보던 카드가 갑자기 옮겨 가지 않게).</summary>
        private void MarkHeard()
        {
            if (!NewSongRules.Hear(setup.Save, version)) return;
            isNew[Array.IndexOf(BandSongBook.Order, BandSongVersions.BaseOf(version))] = false;
            BuildTabs();
            for (int i = 0; i < versions.Count; i++) versionNew[i] = NewSongRules.IsNew(setup.Save, versions[i]);
            if (setup.FavoritesChanged != null) setup.FavoritesChanged(); // 저장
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
            SongFinderRules.Filter(setup.Save, setup.Favorites, setup.Recents, groups[TabIndex], order, Query, words, names, shown);
            OrderLabel = Loc.Get(order == SongOrder.Basic ? "find.order.basic" : order == SongOrder.Name ? "find.order.name" : "find.order.slow");
            EmptyText = Loc.Get(Query.Length > 0 ? "find.none" : "find.none_group");
            if (placed) return;
            placed = true;
            Picked = shown.IndexOf(BandSongVersions.BaseOf(setup.Current));
        }

        private bool HasSong { get { return Picked >= 0 && Picked < shown.Count; } }

        protected override void OnPickedChanged()
        {
            versions.Clear();
            versionLabels.Clear();
            versionNew.Clear();
            if (!HasSong) { setup.Preview.Stop(); return; }
            var id = shown[Picked];
            // 지금 고른 버전을 그대로 두고, 다른 곡이면 그 곡에서 마지막에 고른 버전을 쓴다.
            if (BandSongVersions.BaseOf(version) != id || (version == id && id != BandSongVersions.Ensure(setup.Save, id, Loc.Current)))
                version = BandSongVersions.Ensure(setup.Save, id, Loc.Current);
            BandSongVersions.Choices(setup.Save, id, BandSongVersions.Ready, versions);
            foreach (var v in versions)
            {
                versionLabels.Add(StagePanel.LanguageName(BandSongVersions.LanguageOf(v).Value));
                versionNew.Add(NewSongRules.IsNew(setup.Save, v));
            }
            versionTitle = versions.Count > 0 ? Loc.Format("find.languages.title", versions.Count) : null;
            if (!setup.Preview.IsPlaying(version)) setup.Preview.Stop();
            BuildSide(id);
        }

        private void BuildSide(BandSongId id)
        {
            int at = Array.IndexOf(BandSongBook.Order, id);
            sideName = names[at];
            var data = BandSongBook.Get(version);
            int seconds = Mathf.RoundToInt((float)(data.Bars * BandSongBook.StepsPerBar * data.StepSeconds));
            sideTags = tags[at] + " · " + Loc.Format("find.length", seconds / 60, (seconds % 60).ToString("00"));
            for (int d = 0; d < bestTexts.Length; d++)
            {
                var rec = BandRecords.FindBest(setup.Save, version, (BandDifficulty)d);
                bool has = rec != null && rec.BestScore > 0;
                bestRank[d] = has ? rec.BestRank : -1;
                bestTexts[d] = has ? BandPlaySession.RankText((BandRank)rec.BestRank) + (rec.FullCombo ? "★" : "") : BandLevels.Enabled ? null : "-"; // 등급이 없으면 난이도 단계만
            }
        }

        protected override void Confirm()
        {
            if (!HasSong) { UiAudio.Play(UiSfx.Denied); return; }
            UiAudio.Play(UiSfx.Confirm);
            var chosen = version;
            MarkHeard();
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
                    if (groups[TabIndex] == SongGroup.Favorite) Reload(); // 하트 묶음을 보는 중이면 목록에서 바로 빠진다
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
                case ZonePreview: setup.Preview.Toggle(version); MarkHeard(); break;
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
            DrawPicture(pic, pictures[at]);
            Line(new UiRect(r.X + 6, r.Bottom - 38, r.W - 12, 16), names[at], UiSkin.Text);
            Line(new UiRect(r.X + 6, r.Bottom - 23, r.W - 12, 16), tags[at], UiSkin.Dim);
            if (ranks[at] != null)
            {
                int bw = TextWidth(ranks[at]) + 8;
                var badge = new UiRect(pic.X + 3, pic.Y + 3, bw, 16);
                MenuDraw.Fill(badge, UiSkin.NoteFill);
                Line(badge, ranks[at], UiSkin.RankColor(rankIndex[at]));
            }
            else if (isNew[at]) GladeGui.NewTag(pic.X + 3, pic.Y + 3, newLabel, TextWidth(newLabel));
            if (languageBadges[at] != null)
            {
                var lang = new UiRect(pic.X + 3, pic.Bottom - 40, TextWidth(languageBadges[at]) + 12, 16);
                MenuDraw.Fill(lang, UiSkin.RoleTeal);
                Line(lang, languageBadges[at], Color.white);
            }
            levels.Grade(pic.Right - 3, pic.Bottom - 21, BandLevels.AskGrade(playedIds[at], Time.frameCount), false);
            HeartButton(new UiRect(pic.Right - 21, pic.Y + 3, 18, 18), setup.Favorites.Contains((int)id), ZoneHeart, (int)id);
        }

        private int LevelOf(BandSongId id, BandDifficulty d)
        {
            return BandLevels.Ask(id, d, setup.Keys, !setup.FullSongs && BandShortSongs.Has(id), Time.frameCount);
        }

        /// <summary>곡 그림. 다 읽히기 전에는 바탕 칸만 보인다.</summary>
        public static void DrawPicture(UiRect r, string path)
        {
            var sr = MenuDraw.ToScreen(r);
            UiSkin.Fill(sr, UiSkin.RoleLock);
            PictureCache.DrawCover(sr, PictureCache.Get(path), Color.white);
        }

        /// <summary>미리 듣는 동안 큰 그림 아래쪽에 지금 부르는 가사(노래 말이 다르면 번역까지). 종이는 아래 끝을 지키고 줄 수만큼 위로 자란다.</summary>
        private void DrawLyric(UiRect pic)
        {
            if (!setup.Preview.IsPlaying(version)) return;
            var lyrics = setup.Preview.Lyrics;
            double now = lyrics != null ? setup.Preview.Seconds : 0;
            float s = MenuDraw.Scale;
            int textW = pic.W - 8;
            float h = lyric.WrappedHeight(lyrics, now, textW * s);
            if (h <= 0) return;
            int boxH = Mathf.CeilToInt(h / s) + 8;
            var box = new UiRect(pic.X - 3, pic.Bottom - boxH + 3, pic.W + 6, boxH);
            GladeGui.Paper(box, false);
            var sr = MenuDraw.ToScreen(new UiRect(pic.X + 4, box.Y + 4, textW, boxH - 8));
            lyric.DrawWrapped(sr, lyrics, now);
        }

        protected override void DrawSide(UiRect r)
        {
            if (!HasSong) return;
            var id = shown[Picked];
            int x = r.X, w = r.W, y = r.Y, versionH = versions.Count == 0 ? 0 : GladeGui.HeadH + 4 + (versions.Count + 1) / 2 * 25;
            // 그림 높이는 창 높이에 맞춰 줄인다: 언어 단추 두 줄이 붙어도 아래 단추까지 다 들어가게.
            int picH = Mathf.Min(170, r.H - 234 - versionH);
            var big = GladeGui.Mount(new UiRect(x, y, w, picH));
            DrawPicture(big, PictureOf(id));
            levels.Grade(big.Right - 3, big.Y + 3, BandLevels.AskGrade(version, Time.frameCount), true);
            DrawLyric(new UiRect(x, y, w, picH));
            y += picH + 5;
            GladeGui.Big(new UiRect(x, y, w, 26), sideName, 20, UiSkin.Text);
            y += 26;
            Line(new UiRect(x, y, w, 16), sideTags, UiSkin.Dim, TextAnchor.MiddleLeft);
            y += 21;
            if (versions.Count > 0) GladeGui.Head(x, y, w, versionTitle);
            for (int i = 0; i < versions.Count; i++)
            {
                var vr = new UiRect(x + i % 2 * (w / 2 + 2), y + GladeGui.HeadH + 4 + i / 2 * 25, w / 2 - 2, 22);
                // 아직 안 들어 본 언어는 오른쪽에 NEW. 언어 이름은 그만큼 왼쪽 칸에 써서 겹치지 않게 한다.
                int newW = versionNew[i] ? TextWidth(newLabel) + 4 : 0;
                ZoneButton(vr, newW > 0 ? "" : versionLabels[i],
                    !BandSongVersions.IsOpen(setup.Save, versions[i]) ? StageGui.Look.Locked : versions[i] == version ? StageGui.Look.Selected : StageGui.Look.Normal, ZoneVersion, i);
                if (newW == 0) continue;
                Line(new UiRect(vr.X + 5, vr.Y, vr.W - newW - 14, vr.H), versionLabels[i], UiSkin.Text);
                GladeGui.NewTag(vr.Right - newW - 5, vr.Y + 3, newLabel, newW - 12);
            }
            y += versionH;
            GladeGui.Head(x, y, w, bestTitle);
            y += GladeGui.HeadH + 4;
            int bw = (w - 9) / 4;
            for (int d = 0; d < bestTexts.Length; d++)
            {
                var box = new UiRect(x + d * (bw + 3), y, bw, GladeGui.RankedH);
                GladeGui.Difficulty(box, diffNames[d], bestTexts[d], d, setup.DifficultyPicked != null && d == (int)setup.Difficulty, levels, LevelOf(version, (BandDifficulty)d));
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
