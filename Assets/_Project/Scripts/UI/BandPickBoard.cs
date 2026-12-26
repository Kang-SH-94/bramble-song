// 역할: 공연을 준비하는 화면의 그림판. 왼쪽 액자에 곡, 가운데 풀밭에 라비, 오른쪽 액자에 난이도·키 수·노트 속도·도전·시작을 그린다.
// 붙이는 곳: 없음 (일반 C# 클래스). 공연 테스트(BandTestScreen)와 마을 무대 창(StageBandSection)이 하나씩 들고, 값만 채워 같은 모습을 쓴다.
// 왜 나눴나: 두 창을 따로 그렸더니 모습이 갈라져 무대 창만 못나 보였다(사용자 지적). 모습은 여기 한곳만 고친다.
// 이 파일은 그리기와 "어느 칸을 눌렀는지"만 안다. 눌렀을 때 무엇을 바꿀지는 쓰는 쪽이 정한다(시험용 저장 / 진짜 저장).
using BrambleSong.Logic;
using BrambleSong.Village;
using UnityEngine;

namespace BrambleSong.UI
{
    public sealed class BandPickBoard
    {
        public const int RecentShown = BandTestLayout.Recents;
        public const int RowSong = 0, RowLength = 1, RowChange = 2, RowRecentFirst = 3, RowRecentPick = RowRecentFirst + RecentShown, RowLineup = RowRecentPick + 1, RowSeatFirst = RowLineup + 1,
            RowDifficulty = RowSeatFirst + BandRules.MaxSeats, RowKeys = RowDifficulty + 1, RowSpeed = RowKeys + 1,
            RowOffset = RowSpeed + 1, RowOffsetZero = RowOffset + 1, RowOffsetTune = RowOffsetZero + 1, RowSwitchFirst = RowOffsetTune + 1; // 소리 지연 보정 세 칸은 공연 테스트만
        public readonly int RowStart, RowPreview, RowCount;

        // 쓰는 쪽이 값이 바뀔 때만 채우는 글과 값(그리기에서는 읽기만 해서 매 프레임 할당이 없다)
        public string HeadSong, HeadDifficulty, HeadKeys, HeadSpeed, HeadSwitches;
        public string NumberSong, NumberDifficulty; // 할 차례 번호(무대 창만)
        public string SongName, SongTags, SongPicture, ChangeLabel, NewTag;
        public bool HasShort, Full;                 // 짧은 버전이 있는 곡인지, 전체를 골랐는지
        public readonly string[] LengthNames = new string[2];
        public string RecentTitle, RecentPick;
        public int RecentCount, PendingRecent = -1; // 눌러 둔 최근 곡. "곡 선택하기"까지 눌러야 바뀐다(실수로 누르면 앞 곡을 다시 찾아야 한다는 지적)
        public readonly string[] RecentNames = new string[RecentShown], RecentPictures = new string[RecentShown];
        public BandSongId Song;                      // 난이도 단계를 잴 곡(언어 버전까지)
        public int Difficulty, KeyPick;
        public readonly string[] DifficultyNames = new string[BandChart.DifficultyCount], DifficultySubs = new string[BandChart.DifficultyCount], KeyNames = new string[BandChart.KeyPicks.Length];
        public string SpeedName;
        public string HeadOffset, OffsetName, OffsetZeroLabel, OffsetTuneLabel;
        public bool OffsetIsZero;
        public readonly string[] SwitchNames;
        public readonly bool[] SwitchOn;
        public string LineupName, ComboLine;        // 편성 고르기와 그 아래 쪽지(공연 테스트만)
        public readonly string[] SeatSpecies = new string[BandRules.MaxSeats], SeatNames = new string[BandRules.MaxSeats], SeatParts = new string[BandRules.MaxSeats];
        public readonly bool[] SeatVariant = new bool[BandRules.MaxSeats], SeatLit = new bool[BandRules.MaxSeats];
        public int SeatCount = BandRules.MaxSeats;
        public string RewardHead;                   // 마치면 받는 것(무대 창만)
        public readonly string[] Rewards = new string[BandTestLayout.RewardLines];
        public readonly Color[] RewardColors = new Color[BandTestLayout.RewardLines];
        public string PreviewLabel, StartLabel;
        public float PreviewProgress = -1f;         // 미리 듣는 중이면 0~1
        public bool PreviewEnabled = true, StartEnabled = true, StartNow;
        /// <summary>키보드로 고른 칸. 마우스만 쓰는 창이면 -1.</summary>
        public int Selected = -1;

        private readonly SongLevelGui levels = new SongLevelGui();
        private readonly bool stage;
        private readonly UiRect[] rects;
        private int forW, forH, forSeats;
        private BandTestLayout layout;

        /// <summary>switches = 켜고 끄는 줄 수. stage = 마을 무대 창.</summary>
        public BandPickBoard(int switches, bool stage)
        {
            this.stage = stage;
            SwitchNames = new string[switches];
            SwitchOn = new bool[switches];
            RowStart = RowSwitchFirst + switches;
            RowPreview = RowStart + 1;
            RowCount = stage ? RowPreview + 1 : RowStart + 1;
            rects = new UiRect[RowPreview + 1];
        }

        /// <summary>언어가 바뀌면 다시 만드는 글(난이도 단계).</summary>
        public void RefreshLevels() { levels.Refresh(); bestPrefix = BrambleSong.Localization.Loc.Get("band.best_short") + " "; }
        private string bestPrefix;

        public static bool IsRecent(int row) { return row >= RowRecentFirst && row < RowRecentFirst + RecentShown; }
        public static bool IsSeat(int row) { return row >= RowSeatFirst && row < RowSeatFirst + BandRules.MaxSeats; }
        public bool IsSwitch(int row) { return row >= RowSwitchFirst && row < RowStart; }

        public BandTestLayout Layout
        {
            get
            {
                int w = MenuDraw.LogicalWidth, h = MenuDraw.LogicalHeight;
                if (layout != null && w == forW && h == forH && SeatCount == forSeats) return layout;
                forW = w;
                forH = h;
                forSeats = SeatCount;
                var o = layout = BandTestLayout.For(w, h, SwitchNames.Length, stage, SeatCount);
                rects[RowSong] = new UiRect(o.Art.X, o.Art.Y, o.Art.W, o.Tags.Bottom - o.Art.Y); // 그림·이름을 눌러도 곡 고르기
                rects[RowLength] = Around(o.Length);
                rects[RowChange] = o.Change;
                for (int i = 0; i < RecentShown; i++) rects[RowRecentFirst + i] = o.Recent[i];
                rects[RowRecentPick] = o.RecentPick;
                rects[RowLineup] = o.Lineup;
                for (int i = 0; i < BandRules.MaxSeats; i++) rects[RowSeatFirst + i] = o.Seat[i];
                rects[RowDifficulty] = Around(o.Difficulty);
                rects[RowKeys] = Around(o.Keys);
                rects[RowSpeed] = o.Speed;
                rects[RowOffset] = o.Offset;
                rects[RowOffsetZero] = o.OffsetZero;
                rects[RowOffsetTune] = o.OffsetTune;
                for (int i = 0; i < SwitchNames.Length; i++) rects[RowSwitchFirst + i] = o.Switches[i];
                rects[RowStart] = o.Start;
                rects[RowPreview] = o.Preview;
                return o;
            }
        }

        public UiRect Rect(int row)
        {
            if (Layout == null) return default(UiRect);
            return rects[row];
        }

        /// <summary>지금 누를 수 있는 칸인지(없는 최근 곡, 짧은 버전이 없는 곡의 길이 단추 등은 뺀다).</summary>
        public bool Selectable(int row)
        {
            if (row == RowRecentPick) return PendingRecent >= 0;
            if (row == RowLength) return HasShort;
            if (row == RowOffsetZero) return !stage && !OffsetIsZero;
            if (row == RowLineup || row == RowOffset || row == RowOffsetTune) return !stage;
            if (IsSeat(row)) return row - RowSeatFirst < SeatCount;
            return !IsRecent(row) || row - RowRecentFirst < RecentCount;
        }

        /// <summary>그 자리에 있는 칸. 없으면 -1.</summary>
        public int RowAt(Vector2 logical)
        {
            for (int i = 0; i < RowCount; i++) if (Selectable(i) && Rect(i).Contains(logical.x, logical.y)) return i;
            return -1;
        }

        /// <summary>난이도·키 수·길이 줄에서 누른 단추 번호. 단추 사이면 -1.</summary>
        public int ChipAt(int row, Vector2 logical)
        {
            var o = Layout;
            return BandTestLayout.Hit(row == RowDifficulty ? o.Difficulty : row == RowKeys ? o.Keys : o.Length, logical.x, logical.y);
        }

        /// <summary>◀ 값 ▶ 줄에서 누른 쪽(-1 = 앞, 1 = 뒤).</summary>
        public int ArrowAt(int row, Vector2 logical)
        {
            var r = Rect(row);
            return logical.x < r.X + r.W / 2 ? -1 : 1;
        }

        public static int Wrap(int v, int n) { return (v % n + n) % n; }

        private static UiRect Around(UiRect[] chips)
        {
            var a = chips[0];
            return new UiRect(a.X, a.Y, chips[chips.Length - 1].Right - a.X, a.H);
        }

        // ---------- 그리기 ----------

        public void Draw()
        {
            var o = Layout;
            DrawBand(o);
            GladeGui.Frame(o.Left);
            GladeGui.Frame(o.Right);
            DrawSong(o);
            DrawOptions(o);
        }

        /// <summary>왼쪽 액자: 고른 곡의 큰 그림과 이름, 길이, 곡 바꾸기, 최근에 친 곡.</summary>
        private void DrawSong(BandTestLayout o)
        {
            GladeGui.Head(o.SongHead.X, o.SongHead.Y, o.SongHead.W, HeadSong, NumberSong);
            if (Selected == RowSong) GladeGui.Focus(o.Art);
            var art = GladeGui.Mount(o.Art);
            SongPickerScreen.DrawPicture(art, SongPicture);
            if (NewTag != null) GladeGui.NewTag(art.X + 3, art.Y + 3, NewTag, Mathf.CeilToInt(VillageGui.TextWidth(NewTag) / MenuDraw.Scale));
            levels.Grade(art.Right - 3, art.Y + 3, BandLevels.AskGrade(Song, Time.frameCount), true);
            if (PreviewProgress >= 0f)
            {
                // 미리 듣는 중: 그림 아래 끝에 어디까지 왔는지
                MenuDraw.Fill(new UiRect(art.X, art.Bottom - 5, art.W, 5), UiSkin.BarEmpty);
                MenuDraw.Fill(new UiRect(art.X, art.Bottom - 5, Mathf.RoundToInt(art.W * Mathf.Clamp01(PreviewProgress)), 5), UiSkin.RoleTeal);
            }
            GladeGui.Big(o.Name, SongName, 20, UiSkin.Text);
            GladeGui.Fit(o.Tags, SongTags, UiSkin.Dim, TextAnchor.MiddleLeft);
            if (HasShort)
            {
                if (Selected == RowLength) GladeGui.Focus(rects[RowLength]);
                for (int i = 0; i < o.Length.Length; i++) GladeGui.Chip(o.Length[i], LengthNames[i], (i == 1) == Full);
            }
            if (Selected == RowChange) GladeGui.Focus(o.Change);
            StageGui.Button(MenuDraw.ToScreen(o.Change), stage ? "" : ChangeLabel, StageGui.Look.Normal);
            if (stage)
            {
                // 단추 둘을 나란히 두면 좁아서, 긴 말(다른 언어)은 글씨를 줄여 넣는다
                GladeGui.Fit(Inset(o.Change), ChangeLabel, UiSkin.RoleGoldInk);
                StageGui.Button(MenuDraw.ToScreen(o.Preview), "", PreviewEnabled ? StageGui.Look.Normal : StageGui.Look.Locked);
                GladeGui.Fit(Inset(o.Preview), PreviewLabel, PreviewEnabled ? UiSkin.RoleGoldInk : UiSkin.RoleLockText);
            }
            if (RecentCount == 0) return;
            GladeGui.Head(o.RecentHead.X, o.RecentHead.Y, o.RecentHead.W, RecentTitle);
            for (int i = 0; i < RecentCount; i++)
            {
                var r = o.Recent[i];
                var pic = new UiRect(r.X, r.Y, r.W, 46);
                if (Selected == RowRecentFirst + i || PendingRecent == i) GladeGui.Focus(pic);
                SongPickerScreen.DrawPicture(GladeGui.Mount(pic), RecentPictures[i]);
                GladeGui.TwoLines(new UiRect(r.X - 2, pic.Bottom + 2, r.W + 4, 34), RecentNames[i], UiSkin.Text);
            }
            if (PendingRecent < 0) return;
            if (Selected == RowRecentPick) GladeGui.Focus(o.RecentPick);
            StageGui.Button(MenuDraw.ToScreen(o.RecentPick), RecentPick, StageGui.Look.Selected);
        }

        private static UiRect Inset(UiRect r) { return new UiRect(r.X + 9, r.Y, r.W - 18, r.H); }

        /// <summary>오른쪽 액자: 난이도, 키 수, 노트 속도, 도전, (무대 창) 마치면 받는 것, 시작. 키보드로 고른 줄은 뒤에 노란 띠를 깐다.</summary>
        private void DrawOptions(BandTestLayout o)
        {
            if (Selected == RowDifficulty || Selected == RowKeys || Selected == RowSpeed || Selected == RowOffset)
            {
                var r = rects[Selected];
                MenuDraw.Fill(new UiRect(r.X - 6, r.Y - 5, r.W + 12, r.H + 10), UiSkin.Selected);
            }
            GladeGui.Head(o.DifficultyHead.X, o.DifficultyHead.Y, o.DifficultyHead.W, HeadDifficulty, NumberDifficulty);
            for (int i = 0; i < o.Difficulty.Length; i++) 
            {
                int level = BandLevels.Ask(Song, (BandDifficulty)i, BandChart.KeyPicks[KeyPick], HasShort && !Full, Time.frameCount);
                GladeGui.Difficulty(o.Difficulty[i], DifficultyNames[i], DifficultySubs[i], i, i == Difficulty, levels, level);
                if (i != Difficulty) continue;
                levels.Bar(o.LevelBar, level);
                if (stage && DifficultySubs[i] != null && BandTestLayout.MarkStyle > 0) GladeGui.Fit(new UiRect(o.LevelBar.Right - 62, o.LevelBar.Y, 62, 16), bestPrefix + DifficultySubs[i], UiSkin.Dim, TextAnchor.MiddleRight);
            }
            GladeGui.Head(o.KeysHead.X, o.KeysHead.Y, o.KeysHead.W, HeadKeys);
            for (int i = 0; i < o.Keys.Length; i++) GladeGui.Chip(o.Keys[i], KeyNames[i], i == KeyPick);
            GladeGui.Head(o.SpeedHead.X, o.SpeedHead.Y, o.SpeedHead.W, HeadSpeed);
            GladeGui.Arrow(BandTestLayout.LeftArrow(o.Speed), false);
            GladeGui.Fit(BandTestLayout.Value(o.Speed), SpeedName, UiSkin.Text);
            GladeGui.Arrow(BandTestLayout.RightArrow(o.Speed), true);
            if (!stage) DrawOffset(o);
            GladeGui.Head(o.HelpHead.X, o.HelpHead.Y, o.HelpHead.W, HeadSwitches);
            for (int i = 0; i < o.Switches.Length; i++) GladeGui.Switch(o.Switches[i], SwitchNames[i], SwitchOn[i], Selected == RowSwitchFirst + i);
            if (stage)
            {
                GladeGui.Head(o.RewardHead.X, o.RewardHead.Y, o.RewardHead.W, RewardHead);
                for (int i = 0; i < o.Reward.Length; i++) GladeGui.Fit(o.Reward[i], Rewards[i], RewardColors[i], TextAnchor.MiddleLeft);
            }
            if (Selected == RowStart || StartNow) GladeGui.Focus(o.Start);
            GladeGui.Go(o.Start, StartLabel, true, StartEnabled);
        }

        /// <summary>소리 지연 보정: 노트 속도와 같은 모양의 줄 + 단추 둘. 이미 0이면 되돌리기는 회색.</summary>
        private void DrawOffset(BandTestLayout o)
        {
            GladeGui.Head(o.OffsetHead.X, o.OffsetHead.Y, o.OffsetHead.W, HeadOffset);
            GladeGui.Arrow(BandTestLayout.LeftArrow(o.Offset), false);
            GladeGui.Fit(BandTestLayout.Value(o.Offset), OffsetName, UiSkin.Text);
            GladeGui.Arrow(BandTestLayout.RightArrow(o.Offset), true);
            if (OffsetIsZero) GladeGui.ChipOff(o.OffsetZero, OffsetZeroLabel);
            else GladeGui.Chip(o.OffsetZero, OffsetZeroLabel, Selected == RowOffsetZero);
            GladeGui.Chip(o.OffsetTune, OffsetTuneLabel, Selected == RowOffsetTune);
        }

        /// <summary>가운데 풀밭: (공연 테스트) 편성 이름과 합주 보너스, 노래하는 라비들과 이름표. 뒷줄을 먼저 그려 앞줄이 앞에 선다.</summary>
        private void DrawBand(BandTestLayout o)
        {
            if (!stage)
            {
                var value = BandTestLayout.Value(o.Lineup);
                GladeGui.Arrow(BandTestLayout.LeftArrow(o.Lineup), false);
                GladeGui.Arrow(BandTestLayout.RightArrow(o.Lineup), true);
                GladeGui.Paper(value, Selected == RowLineup);
                GladeGui.Fit(new UiRect(value.X + 8, value.Y, value.W - 16, value.H), LineupName, UiSkin.Text);
                GladeGui.Note(o.Combo, ComboLine);
            }
            for (int i = 1; i < SeatCount; i += 2) DrawSeat(o, i);
            for (int i = 0; i < SeatCount; i += 2) DrawSeat(o, i);
        }

        private void DrawSeat(BandTestLayout o, int i)
        {
            if (SeatSpecies[i] != null) GladeGui.Labi(MenuDraw.ToScreen(o.Labi[i]), SeatSpecies[i], true, i * 1.7f, SeatVariant[i]);
            else GladeGui.EmptySeat(o.Labi[i]);
            var p = o.Plate[i];
            GladeGui.Paper(p, Selected == RowSeatFirst + i || SeatLit[i]);
            if (SeatParts[i] == null) { GladeGui.Fit(new UiRect(p.X + 4, p.Y, p.W - 8, p.H), SeatNames[i], UiSkin.Dim); return; }
            GladeGui.Fit(new UiRect(p.X + 4, p.Y + 1, p.W - 8, 17), SeatNames[i], UiSkin.Text);
            GladeGui.Fit(new UiRect(p.X + 4, p.Y + 16, p.W - 8, 16), SeatParts[i], UiSkin.Accent);
        }
    }
}
