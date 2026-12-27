// 역할: 지도 창의 테마·지역 고르기 판. 왼쪽 테마(서식지) 4칸 → 가운데 그 테마의 지역(구역) 길 그림 → 오른쪽 고른 지역의
//       미니맵(걸어 본 곳·찾은 것만)과 알아낸 정보 표(만난 라비·재료·노래 자리·위험), 가운데 아래 "바로 가기" 칸.
//       한 번 걸어서 가 본 지역(1구역은 늘)만 바로 간다(ZoneMemoryRules). 가 보기 전 깊은 지역은 이름도 "???"로 숨긴다.
// 붙이는 곳: 없음(MonoBehaviour 아님). 마을에서 여는 지도(MapScreen)와 서식지에서 M으로 여는 지도(HabitatScreen)가 함께 쓴다.
// 왜: 하루 시간대가 넷뿐이라 깊은 구역에 가려면 매번 1구역부터 걸어야 해서 갈 수 있는 곳에 한계가 있었다(사용자 지적).
//     포켓몬 레전드 아르세우스(가 본 곳만 지도에서 날아가기), 몬스터헌터 월드(지역 지도에 찾은 채집 자리) 참고.
using System;
using System.Collections.Generic;
using BrambleSong.Audio;
using BrambleSong.Logic;
using BrambleSong.Logic.Sound;
using UnityEngine;

namespace BrambleSong
{
    public enum RegionMapCommand
    {
        None = 0,
        Travel = 1,
        Home = 2, // 서식지 안 지도에서 "마을로 돌아가기"를 골랐다
        Stay = 3, // 서식지 안 지도에서 지금 있는 지역을 골라 시간만 보낸다
    }

    public sealed class RegionMapPanel : IDisposable
    {
        public const int ThemeCount = 4;

        /// <summary>고른 테마(서식지)와 지역(구역).</summary>
        public HabitatId Theme { get; private set; }
        public int Zone { get; private set; }
        /// <summary>안개올빼미(Scout)가 드문 라비를 찾은 서식지(테마 칸에 ★). 지도 화면이 채운다.</summary>
        public readonly bool[] RareHere = new bool[ThemeCount];

        // 서식지 안에서 연 지도면 지금 있는 지역과 칸("내 위치").
        private bool inHabitat;
        private HabitatId hereHabitat;
        private int hereZone;
        private Vector2 hereCell;
        private TimeSlot hereTime;

        // 마우스: OnGUI가 누른 칸을 적어 두고 Update가 한 번만 쓴다(화면 바꾸기는 Update에서).
        private readonly Rect[] tabRects = new Rect[ThemeCount];
        private readonly Rect[] rowRects = new Rect[ZoneRules.ZonesPerHabitat];
        private int clickedTab = -1, clickedRow = -1;
        private bool held;

        // 미니맵 그림: 64×36 한 장을 고른 지역이 바뀔 때만 다시 칠한다(매 프레임 새로 만들지 않는다).
        private Texture2D miniTex;
        private Color32[] miniPixels;
        private int miniKey = -1;

        // 정보 표 글: 고른 지역·언어가 바뀔 때만 다시 만든다(OnGUI는 한 프레임에 여러 번 불린다).
        private int infoKey = -1;
        private Language infoLanguage;
        private readonly List<MonsterSpec> species = new List<MonsterSpec>();
        private readonly List<bool> speciesMet = new List<bool>();
        private readonly List<string> speciesNames = new List<string>();
        private readonly List<string> speciesInstruments = new List<string>();
        private readonly List<string> speciesStars = new List<string>();
        // 흔적을 읽은(아직 못 만난) 라비: 이름과 "흔적 · 밤"을 초록으로 보인다(사용자: 흔적으로 확률이 오르면 지도에 표시).
        private readonly List<bool> speciesTraced = new List<bool>();
        private readonly List<string> speciesTraceText = new List<string>();
        private string materialsText, dangerText, titleText;
        private Color dangerColor;
        private readonly string[] rowSub = new string[ZoneRules.ZonesPerHabitat];
        private readonly string[] rowName = new string[ZoneRules.ZonesPerHabitat];
        private readonly int[] rowState = new int[ZoneRules.ZonesPerHabitat];
        // 지역 줄의 만난 라비 칸(못 만난 종은 null)과 재료 아이콘·이름. 고른 지역·언어가 바뀔 때만 다시 만든다.
        private readonly List<Sprite>[] rowLabis = MakeRowLists<Sprite>();
        private readonly List<bool>[] rowTraced = MakeRowLists<bool>();
        private readonly List<Sprite>[] rowMatIcons = MakeRowLists<Sprite>();
        private readonly List<string>[] rowMatNames = MakeRowLists<string>();

        private static List<T>[] MakeRowLists<T>()
        {
            var a = new List<T>[ZoneRules.ZonesPerHabitat];
            for (int i = 0; i < a.Length; i++) a[i] = new List<T>();
            return a;
        }

        // 지역 줄 상태(rowState)
        private const int RowVisited = 0, RowNew = 1, RowLockedKnown = 2, RowUnknown = 3;

        /// <summary>지도를 연다. 서식지 안이면 지금 지역을 고른 채로, 마을이면 숲속 빈터 1구역부터.</summary>
        public void Open(HabitatId theme, int zone, bool fromHabitat, HabitatId here, int hereZoneIndex, Vector2 playerCell, TimeSlot timeHere = TimeSlot.Morning)
        {
            Theme = theme;
            Zone = Mathf.Clamp(zone, 0, ZoneRules.ZonesPerHabitat - 1);
            inHabitat = fromHabitat;
            hereHabitat = here;
            hereZone = hereZoneIndex;
            hereCell = playerCell;
            hereTime = timeHere;
            stayConfirm.Cancel();
            Array.Clear(welcomeMark, 0, welcomeMark.Length); // 내 위치가 바뀌면 짧은 글·긴 글이 바뀐다
            infoKey = -1;
            miniKey = -1; // 걸어 본 칸이 늘었을 수 있으니 열 때마다 다시 칠한다
            held = true;  // 여는 키를 누른 채 방향키가 같이 들어오지 않게
            clickedTab = clickedRow = -1;
            homeSelected = false;
        }

        // 서식지 안에서 연 지도는 지역 목록 맨 아래(1구역 밑)에 "마을" 줄을 둔다. 고르면 오늘 나들이를 마치고 마을로 간다.
        private bool homeSelected;
        private Rect homeRect;
        private bool clickedHome;
        private const int HomeRow = -2; // row 입력에서 "마을 줄"을 뜻하는 값
        // 마을 줄은 따로 누르는 버튼(마우스·마을 키 H)이고 두 번 눌러야 간다. 방향키로는 마을 줄로 내려가지 않는다.
        // 왜: 1구역에서 S로 내려가 E를 누르면 바로 마을로 가서, 지도를 보다 실수로 나들이가 끝났다(친구 테스트 12-20).
        private readonly ConfirmTwice homeConfirm = new ConfirmTwice();
        private bool HomeArmed { get { return homeSelected && homeConfirm.IsArmed(0, Time.realtimeSinceStartupAsDouble); } }

        // 지금 있는 지역에서 시간만 보내기도 되돌릴 수 없으니 두 번 눌러야 한다. 지도를 열면 지금 지역이 골라져 있어 실수로 누르기 쉽다.
        private readonly ConfirmTwice stayConfirm = new ConfirmTwice();
        private bool StayArmed { get { return stayConfirm.IsArmed(0, Time.realtimeSinceStartupAsDouble); } }

        /// <summary>지금 고른 곳이 내가 있는 지역이고 시간을 보낼 수 있으면 될 시간대, 아니면 -1.</summary>
        public int StaySlot(int nextSlot)
        {
            if (homeSelected || !IsHere(Theme, Zone)) return -1;
            return ZoneTravelRules.StaySlot((int)hereTime, nextSlot, (int)TimeSlot.Night);
        }

        private bool IsHere(HabitatId h, int z) { return inHabitat && h == hereHabitat && z == hereZone; }

        /// <summary>지금 고른 지역으로 바로 갈 수 있는지(서식지가 열려 있고, 가 봤고, 시간이 남고, 지금 있는 곳이 아님).</summary>
        public bool CanTravel(SaveData save, int nextSlot)
        {
            if (IsHere(Theme, Zone)) return false;
            return ZoneMemoryRules.CanFastTravel(save, Theme, Zone) && ZoneTravelRules.CanFastTravel(nextSlot, (int)TimeSlot.Night);
        }

        /// <summary>키·마우스 입력. 바로 가기를 누르면 Travel을 돌려준다(가는 일은 부른 쪽이 한다).</summary>
        public RegionMapCommand Update(SaveData save, int nextSlot)
        {
            int tab = clickedTab, row = clickedRow;
            bool homeAllowed = inHabitat && HabitatUnlockRules.IsOpen(save, Theme);
            bool homePress = homeAllowed && (clickedHome || PlayInput.GoHome);
            clickedTab = clickedRow = -1;
            clickedHome = false;
            if (homePress)
            {
                stayConfirm.Cancel(); // 두 확인이 같이 걸려 있지 않게 마지막에 누른 것만 남긴다
                double now = Time.realtimeSinceStartupAsDouble;
                if (homeSelected && homeConfirm.Press(0, now)) return RegionMapCommand.Home;
                if (!homeSelected) { homeSelected = true; homeConfirm.Cancel(); homeConfirm.Press(0, now); }
                AudioService.PlaySfx(SoundKeys.MapSelect);
                return RegionMapCommand.None;
            }
            int k = PlayInput.NotePressed;
            if (k >= 0 && k < ThemeCount) tab = k;
            var move = PlayInput.Move;
            if (Mathf.Abs(move.x) > 0.5f || Mathf.Abs(move.y) > 0.5f)
            {
                if (!held)
                {
                    held = true;
                    if (Mathf.Abs(move.x) > Mathf.Abs(move.y)) tab = ((int)Theme + (move.x > 0 ? 1 : -1) + ThemeCount) % ThemeCount;
                    else if (homeSelected) row = Zone; // 마을 버튼을 고른 채 방향키 = 지역 목록으로 돌아감
                    else row = Mathf.Clamp(Zone + (move.y > 0 ? 1 : -1), 0, ZoneRules.ZonesPerHabitat - 1); // 위 = 더 깊은 지역
                }
            }
            else held = false;
            if (tab >= 0 && tab != (int)Theme)
            {
                homeSelected = false;
                Theme = (HabitatId)tab;
                Zone = IsHereHabitat(Theme) ? hereZone : 0;
                AudioService.PlaySfx(SoundKeys.MapSelect);
            }
            else if (row == HomeRow)
            {
                if (homeAllowed && !homeSelected) { homeSelected = true; AudioService.PlaySfx(SoundKeys.MapSelect); }
            }
            else if (row >= 0 && (row != Zone || homeSelected))
            {
                homeSelected = false;
                Zone = row;
                AudioService.PlaySfx(SoundKeys.MapSelect);
            }
            if (!homeAllowed) homeSelected = false;
            int staySlot = StaySlot(nextSlot);
            if (staySlot < 0) stayConfirm.Cancel(); // 다른 곳을 골랐다 돌아오면 처음부터 다시 묻는다
            if (PlayInput.Interact || PlayInput.Confirm)
            {
                if (homeSelected)
                {
                    // E로도 마을 버튼을 확정할 수 있지만 두 번째 누름일 때만(첫 누름은 확인 안내).
                    if (homeConfirm.Press(0, Time.realtimeSinceStartupAsDouble)) return RegionMapCommand.Home;
                    AudioService.PlaySfx(SoundKeys.MapSelect);
                    return RegionMapCommand.None;
                }
                if (staySlot >= 0)
                {
                    if (stayConfirm.Press(0, Time.realtimeSinceStartupAsDouble)) return RegionMapCommand.Stay;
                    AudioService.PlaySfx(SoundKeys.MapSelect);
                    return RegionMapCommand.None;
                }
                if (CanTravel(save, nextSlot)) return RegionMapCommand.Travel;
                AudioService.PlaySfx(SoundKeys.UiError);
            }
            return RegionMapCommand.None;
        }

        private bool IsHereHabitat(HabitatId h) { return inHabitat && h == hereHabitat; }

        // ---------------- 그리기 ----------------

        /// <summary>
        /// r 안에 테마 칸·지역 길·바로 가기 칸·정보 판을 그린다. r은 위 정보 줄과 아래 키 띠를 뺀 자리.
        /// currentSlot은 서식지 안이면 지금 시간대(바로 가면 다음 칸으로 흐른다), 마을이면 쓰지 않는다.
        /// </summary>
        public void Draw(Rect r, float s, SaveData save, int nextSlot, TimeSlot currentSlot, int shepherdLevel, ICollection<string> party)
        {
            if (save == null) return;
            if (infoKey != ZoneMemoryRules.Key(Theme, Zone) || infoLanguage != BrambleSong.Localization.Loc.Current)
                BuildInfo(save, shepherdLevel);

            float gap = 10 * s;
            float tabW = 186 * s;
            float infoW = 420 * s;
            float midW = r.width - tabW - infoW - 2 * gap;
            var tabsR = new Rect(r.x, r.y, tabW, r.height);
            var midR = new Rect(tabsR.xMax + gap, r.y, midW, r.height);
            var infoR = new Rect(midR.xMax + gap, r.y, infoW, r.height);

            DrawTabs(tabsR, s, save, nextSlot, shepherdLevel);
            float goH = 88 * s;
            var listR = new Rect(midR.x, midR.y, midR.width, midR.height - goH - 6 * s);
            var goR = new Rect(midR.x, listR.yMax + 6 * s, midR.width, goH);
            bool open = HabitatUnlockRules.IsOpen(save, Theme);
            if (open) DrawRegions(listR, s, save, nextSlot);
            else DrawConditions(listR, s, save);
            DrawGo(goR, s, save, nextSlot, currentSlot, open);
            DrawInfo(infoR, s, save, open);
            HandleMouse(Event.current);
        }

        private void DrawTabs(Rect r, float s, SaveData save, int nextSlot, int shepherdLevel)
        {
            // 네 테마 칸이 판 높이를 나눠 채운다(가운데·오른쪽 판과 위아래 끝을 맞춤, 사용자 승인 시안).
            float tg = 6 * s;
            float th = (r.height - tg * (ThemeCount - 1)) / ThemeCount;
            var slot = (TimeSlot)Mathf.Clamp(nextSlot, 0, (int)TimeSlot.Night);
            var title = Hud.Style(12, TextAnchor.UpperLeft, true);
            var small = Hud.Style(11);
            for (int i = 0; i < ThemeCount; i++)
            {
                var h = (HabitatId)i;
                var t = new Rect(r.x, r.y + i * (th + tg), r.width, th);
                tabRects[i] = t;
                bool sel = h == Theme;
                bool open = HabitatUnlockRules.IsOpen(save, h);
                Hud.Box(t, sel ? 0.95f : (open ? 0.6f : 0.45f));
                if (sel) Hud.Fill(new Rect(t.x + 5 * s, t.y + 5 * s, 3 * s, t.height - 10 * s), UiSkin.Accent);
                DrawThemeStripe(new Rect(t.x + 12 * s, t.y + 10 * s, t.width - 24 * s, 6 * s), h, open);
                float lx = t.x + 14 * s, lw = t.width - 26 * s;
                if (!open)
                {
                    UiSkin.Icon(new Rect(lx, t.y + 23 * s, 8 * s, 8 * s), UiIcon.Lock, UiSkin.Dim);
                    UiSkin.Label(new Rect(lx + 12 * s, t.y + 19 * s, lw - 12 * s, 16 * s), ThemeTitle(i), title, UiSkin.Dim);
                    var conds = HabitatUnlockRules.Conditions(save, h);
                    int met = HabitatUnlockRules.MetCount(save, h);
                    UiSkin.Label(new Rect(lx, t.y + 37 * s, lw, 16 * s),
                        Hud.Format("map.unlock.count", "열 조건 {0}/{1}", met, conds.Length), small, sel ? UiSkin.Accent : UiSkin.Dim);
                    // 조건 막대: 조건마다 한 칸, 채운 조건은 금빛
                    if (conds.Length > 0 && t.height >= 66 * s)
                    {
                        float bw = (lw - (conds.Length - 1) * 3 * s) / conds.Length;
                        for (int k = 0; k < conds.Length; k++)
                        {
                            var b = new Rect(lx + k * (bw + 3 * s), t.y + 57 * s, bw, 6 * s);
                            Hud.Fill(b, UiSkin.Outline);
                            Hud.Fill(new Rect(b.x + s, b.y + s, b.width - 2 * s, b.height - 2 * s), k < met ? UiSkin.AccentFill : UiSkin.BarEmpty);
                        }
                    }
                    continue;
                }
                UiSkin.Label(new Rect(lx, t.y + 19 * s, lw, 16 * s), ThemeTitle(i), title, sel ? UiSkin.Accent : UiSkin.Text);
                // 가 본 지역 점(오른쪽 끝): 지역마다 한 칸, 가 봤으면 초록
                int zn = ZoneRules.ZonesPerHabitat;
                for (int z = 0; z < zn; z++)
                {
                    var d = new Rect(t.xMax - 14 * s - (zn - z) * 12 * s + 2 * s, t.y + 22 * s, 10 * s, 10 * s);
                    Hud.Fill(d, UiSkin.Outline);
                    Hud.Fill(new Rect(d.x + s, d.y + s, d.width - 2 * s, d.height - 2 * s),
                        ZoneMemoryRules.IsVisited(save, h, z) ? UiSkin.Good : UiSkin.BarEmpty);
                }
                float markX = lx + Hud.TextWidth(ThemeTitle(i), title) + 6 * s;
                if (RareHere[i])
                {
                    // 제목 바로 오른쪽에 금빛 ★(안개올빼미).
                    UiSkin.Icon(new Rect(markX, t.y + 23 * s, 8 * s, 8 * s), UiIcon.Star, UiSkin.Accent);
                    markX += 12 * s;
                }
                // 나래의 밤 언덕이 있는 서식지: 음표. 어느 구역인지는 지역 줄에 글로 적는다.
                if (NaraeNightRules.MarksZone(save, h, NaraeSongRules.HillZone))
                {
                    UiSkin.Icon(new Rect(markX, t.y + 23 * s, 8 * s, 8 * s), UiIcon.Note, UiSkin.Accent);
                    markX += 12 * s;
                }
                // 마중 자리가 있는 서식지: 하트. 언제 오는지는 지역 줄에 적는다.
                if (WelcomeRules.InHabitat(save, h) && markX + 8 * s < t.xMax - 14 * s - zn * 12 * s)
                    UiSkin.Icon(new Rect(markX, t.y + 23 * s, 8 * s, 8 * s), UiIcon.Heart, UiSkin.Accent);
                // 지금 시간대 위험(첫 서식지는 목동 Lv5 전에 사나운 라비가 안 나오므로 안전).
                var spec = HabitatCatalog.Get(h);
                var level = FierceGateRules.Allows(h, shepherdLevel) ? HabitatCatalog.LevelOf(spec.Danger(slot)) : DangerLevel.Safe;
                UiSkin.Label(new Rect(lx, t.y + 37 * s, lw, 16 * s), DangerName(level), small, DangerColor(level));
                if (t.height >= 74 * s) DrawThemeMaterials(lx, t.y + 55 * s, t.xMax - 10 * s, s, i, small);
                if (t.height >= 92 * s)
                    UiSkin.Label(new Rect(lx, t.y + 73 * s, lw, 16 * s), themeMetText[i], small, UiSkin.Dim);
            }
        }

        /// <summary>테마 칸의 재료 줄: 재료 아이콘 + 이름. 칸 끝을 넘으면 거기서 멈춘다.</summary>
        private void DrawThemeMaterials(float x, float y, float right, float s, int theme, GUIStyle st)
        {
            EnsureThemeTexts();
            var icons = themeMatIcons[theme];
            var names = themeMatNames[theme];
            for (int m = 0; m < names.Length; m++)
            {
                float nw = Hud.TextWidth(names[m], st);
                if (x + 14 * s + nw > right) break;
                if (icons[m] != null) DrawSprite(new Rect(x, y + 2 * s, 12 * s, 12 * s), icons[m]);
                UiSkin.Label(new Rect(x + 14 * s, y, nw + 4 * s, 16 * s), names[m], st, UiSkin.Dim);
                x += 14 * s + nw + 8 * s;
            }
        }

        // 테마 칸 위 작은 지형 띠(그 서식지 땅 색). 테마를 색으로도 알아보게 한다.
        private static void DrawThemeStripe(Rect r, HabitatId h, bool open)
        {
            Color wall, ground, path, water;
            ThemeColors(h, out wall, out ground, out path, out water);
            float a = open ? 1f : 0.35f;
            int n = Mathf.Max(1, Mathf.FloorToInt(r.width / (8 * Hud.UiScale)));
            float w = r.width / n;
            for (int k = 0; k < n; k++)
            {
                var c = k % 3 == 0 ? wall : (h == HabitatId.Swamp && k % 4 == 1 ? water : ground);
                c.a = a;
                Hud.Fill(new Rect(r.x + k * w, r.y, Mathf.Ceil(w), r.height * 0.7f), c);
            }
            path.a = a;
            Hud.Fill(new Rect(r.x, r.y + r.height * 0.7f, r.width, r.height * 0.3f), path);
        }

        // 지역 줄 크기(설계 픽셀). 줄 = 이름 + 가 봄 줄 + 만난 라비 칸 + 재료.
        private const float HomeRowH = 34f;
        private const float RegionRowH = 86f, RegionRowGap = 14f, RegionRowMinH = 48f, LabiChip = 16f;

        private void DrawRegions(Rect r, float s, SaveData save, int nextSlot)
        {
            // 판 테만 그리고(Hud.Box는 판 전체를 칸 표에 적는다), 칸 표에는 제목 띠와 지역 줄이 있는 자리만 적는다.
            // 지역이 적으면 아래가 비는데, 그 빈자리에 튜토리얼 안내가 들어가야 안내가 정보 표를 가리지 않는다(지도 겹창 지적).
            var fill = UiSkin.PanelFill;
            fill.a = Mathf.Clamp01(0.78f + 0.16f);
            UiSkin.Frame(r, s, fill);
            var head = Hud.Style(12, TextAnchor.UpperLeft, true);
            UiSkin.Label(new Rect(r.x + 14 * s, r.y + 12 * s, r.width - 28 * s, 16 * s), Hud.Format("map.region.title", "{0}의 지역", HintText.HabitatName(Theme)), head, UiSkin.Accent);
            // 오른쪽 끝: 그곳 라비가 가장 좋아하는 악기가 없으면 경고, 아니면 길 그림 읽는 법.
            bool noKey = !HabitatUnlockRules.HasKeyInstrument(save, Theme);
            string hint = noKey ? Hud.Format("map.unlock.no_instrument", "{0} 없음", HintText.InstrumentName(HabitatUnlockRules.KeyInstrument(Theme)))
                                : Hud.Text("map.region.deeper", "아래에서 위로 깊어져요");
            var hs = Hud.Style(11, TextAnchor.UpperRight);
            float titleW = Hud.TextWidth(Hud.Format("map.region.title", "{0}의 지역", HintText.HabitatName(Theme)), head);
            if (titleW + Hud.TextWidth(hint, hs) + 40 * s <= r.width)
                UiSkin.Label(new Rect(r.x + 14 * s, r.y + 13 * s, r.width - 28 * s, 16 * s), hint, hs, noKey ? UiSkin.Warn : UiSkin.Dim);

            // 줄은 판 위에서부터 놓고, 순서는 위가 깊은 곳·맨 아래가 쉬운 1구역(사용자 결정).
            // 지역이 늘어 판에 다 안 들어가면 줄 높이를 줄인다(라비 칸·재료 줄은 그때 뺀다).
            int n = ZoneRules.ZonesPerHabitat;
            float top = r.y + 40 * s;
            float gapY = RegionRowGap * s;
            float homeH = inHabitat ? HomeRowH * s + gapY : 0; // 서식지 안이면 맨 아래 마을 줄 자리
            float avail = r.yMax - 12 * s - top - homeH;
            float rowH = Mathf.Min(RegionRowH * s, (avail - (n - 1) * gapY) / n);
            rowH = Mathf.Max(RegionRowMinH * s, rowH);
            bool roomy = rowH >= RegionRowH * s - 0.5f;
            HudZones.Mark(new Rect(r.x, r.y, r.width, 34 * s));
            HudZones.Mark(new Rect(r.x, top - 4 * s, r.width, n * rowH + (n - 1) * gapY + homeH + 8 * s));

            float lineX = r.x + 34 * s;
            var name = Hud.Style(12, TextAnchor.UpperLeft, true);
            var sub = Hud.Style(11);
            for (int z = 0; z < n; z++)
            {
                float y = top + (n - 1 - z) * (rowH + gapY);
                // 바로 아래(더 쉬운) 지역과 잇는 점선(땅 길 색)
                if (z > 0)
                {
                    float y0 = y + rowH, y1 = y + rowH + gapY;
                    for (float t = y0 + 2 * s; t < y1 - 2 * s; t += 6 * s) Hud.Fill(new Rect(lineX, t, 2 * s, 3 * s), new Color32(150, 128, 90, 255));
                }
                var row = new Rect(r.x + 18 * s, y, r.width - 36 * s, rowH);
                rowRects[z] = row;
                int state = rowState[z];
                bool sel = z == Zone && !homeSelected;
                bool dim = state == RowLockedKnown || state == RowUnknown;
                Hud.Fill(row, sel ? UiSkin.Selected : dim ? UiSkin.BarEmpty : UiSkin.SectionFill);
                DrawOutline(row, s, sel ? UiSkin.Accent : UiSkin.Line);
                if (sel) Hud.Fill(new Rect(row.x, row.y, 3 * s, row.height), UiSkin.Accent);
                // 동그란 지역 점: 가 봄 ✓ 초록, 안 가 봄 빈 칸, 막힘 자물쇠, 모름 ?
                var dot = new Rect(lineX - 5 * s, y + 14 * s, 12 * s, 12 * s);
                Hud.Fill(dot, UiSkin.Outline);
                var inner = new Rect(dot.x + s, dot.y + s, dot.width - 2 * s, dot.height - 2 * s);
                Color dc = state == RowVisited ? UiSkin.Good : state == RowNew ? UiSkin.Dim : UiSkin.RoleLock;
                Hud.Fill(inner, dc);
                var ic = new Rect(inner.x + s, inner.y + s, 8 * s, 8 * s);
                if (state == RowVisited) UiSkin.Icon(ic, UiIcon.Check, UiSkin.TextOnDark);
                else if (state == RowLockedKnown) UiSkin.Icon(ic, UiIcon.Lock, new Color32(40, 38, 34, 255));
                else if (state == RowUnknown) UiSkin.Icon(ic, UiIcon.Question, new Color32(30, 30, 28, 255));
                float tx = lineX + 16 * s;
                float tw = row.xMax - tx - 10 * s;
                if (IsHere(Theme, z))
                {
                    // 내 위치: 줄 오른쪽 끝. 핀은 테두리만 어둡게(검은 칸을 깔지 않는다, 사용자 지적).
                    string here = Hud.Text("map.region.here", "내 위치");
                    var hs2 = Hud.Style(11, TextAnchor.UpperRight, true);
                    float hw = Hud.TextWidth(here, hs2);
                    UiSkin.Label(new Rect(tx, y + 7 * s, tw, 16 * s), here, hs2, UiSkin.Accent);
                    OutlinedIcon(new Rect(row.xMax - 10 * s - hw - 12 * s, y + 9 * s, 8 * s, 8 * s), UiIcon.Pin, UiSkin.Accent, s);
                    tw -= hw + 16 * s;
                }
                UiSkin.Label(new Rect(tx, y + 6 * s, tw, 16 * s), rowName[z], name, dim ? UiSkin.Dim : UiSkin.Text);
                UiSkin.Label(new Rect(tx, y + 26 * s, row.xMax - tx - 10 * s, 16 * s), rowSub[z], sub,
                    state == RowVisited ? UiSkin.Good : UiSkin.Dim);
                float markLeft = tx + Hud.TextWidth(rowSub[z], sub), markRight = row.xMax - 10 * s;
                if (NaraeNightRules.MarksZone(save, Theme, z)) markRight = DrawMark(markRight, y + 26 * s, markLeft, s, UiIcon.Note, Hud.Text("map.region.night_song", "밤에 노랫소리")) - 8 * s;
                var spot = WelcomeRules.At(save, Theme, z);
                if (spot != null)
                {
                    // 이름 줄 오른쪽이 넓다. 거기 "내 위치"가 있으면 둘째 줄로 내린다.
                    bool here = IsHere(Theme, z);
                    DrawMark(here ? markRight : row.xMax - 10 * s, here ? y + 26 * s : y + 7 * s, here ? markLeft : tx + Hud.TextWidth(rowName[z], name), s, UiIcon.Heart, WelcomeMark(spot, z, inHabitat ? (int)hereTime : nextSlot, here));
                }
                if (roomy && state == RowVisited) DrawRowDetails(row, tx, y, s, z, sub);
            }
            homeRect = new Rect();
            if (inHabitat) DrawHomeRow(r, s, top + n * (rowH + gapY), lineX, rowH, gapY);
        }

        /// <summary>지역 줄 둘째 줄 오른쪽 끝의 표시(그림 + 짧은 글). 글이 왼쪽 글과 닿을 만큼 길면 그림만 둔다. 그린 것의 왼쪽 끝 x를 돌려준다.</summary>
        private static float DrawMark(float right, float y, float leftEnd, float s, UiIcon icon, string text)
        {
            var st = Hud.Style(11, TextAnchor.UpperRight, true);
            float w = Hud.TextWidth(text, st);
            if (right - w - 14 * s < leftEnd + 8 * s) w = 0;
            else UiSkin.Label(new Rect(right - w - 2 * s, y, w + 2 * s, 16 * s), text, st, UiSkin.Accent);
            UiSkin.Icon(new Rect(right - w - 13 * s, y + 4 * s, 8 * s, 8 * s), icon, UiSkin.Accent);
            return right - w - 13 * s;
        }

        // 마중 자리 표시 글: 자리·시간대·언어가 바뀔 때만 만든다.
        private readonly string[] welcomeMark = new string[ZoneRules.ZonesPerHabitat];
        private readonly string[] welcomeMarkOf = new string[ZoneRules.ZonesPerHabitat];
        private readonly int[] welcomeMarkSlot = new int[ZoneRules.ZonesPerHabitat];
        private Language welcomeMarkLang;

        // slot = "지금"으로 볼 시간대. 서식지에서 연 지도는 지금 시간대다: 다음 시간대로 보면 아직 안 온 라비를 "지금"이라고 적는다.
        private string WelcomeMark(WelcomeSpot spot, int z, int slot, bool narrow)
        {
            var lang = BrambleSong.Localization.Loc.Current;
            if (welcomeMark[z] != null && welcomeMarkOf[z] == spot.SpeciesId && welcomeMarkSlot[z] == slot && welcomeMarkLang == lang) return welcomeMark[z];
            if (welcomeMarkLang != lang) Array.Clear(welcomeMark, 0, welcomeMark.Length);
            welcomeMarkLang = lang;
            welcomeMarkOf[z] = spot.SpeciesId;
            welcomeMarkSlot[z] = slot;
            var spec = MonsterCatalog.Get(spot.SpeciesId);
            // "내 위치" 아래 줄은 좁아 긴 글이 통째로 빠졌다. 언제 오는지만 적는다(내 위치가 바뀌면 Open에서 지우고 다시 만든다).
            if (narrow) return welcomeMark[z] = HintText.Times(spec.Times);
            bool now = slot <= (int)TimeSlot.Night && WelcomeRules.ComesAt(spec, (TimeSlot)slot);
            return welcomeMark[z] = now ? Hud.Text("welcome.region_now", "초대한 라비: 지금") : Hud.Format("welcome.region_when", "초대한 라비: {0}", HintText.Times(spec.Times));
        }

        /// <summary>1구역 밑의 마을 줄. 1구역과 점선으로 이어 "가장 아래 = 마을"로 읽히게 한다.</summary>
        private void DrawHomeRow(Rect r, float s, float y, float lineX, float rowH, float gapY)
        {
            for (float t = y - gapY + 2 * s; t < y - 2 * s; t += 6 * s) Hud.Fill(new Rect(lineX, t, 2 * s, 3 * s), new Color32(150, 128, 90, 255));
            var row = new Rect(r.x + 18 * s, y, r.width - 36 * s, HomeRowH * s);
            homeRect = row;
            // 걷는 화면 오른쪽 아래와 같은 버튼. 지역 줄과 달리 방향키로 오지 않아, 골랐을 때만 금빛 테를 두른다.
            HomeButton.Draw(row, s, true, row.Contains(Event.current.mousePosition));
            if (homeSelected) UiSkin.RoundLine(new Rect(row.x - 2 * s, row.y - 2 * s, row.width + 4 * s, row.height + 4 * s), row.height / 2 + 2 * s, 2 * s, UiSkin.AccentFill);
        }

        /// <summary>가 본 지역 줄 아래쪽: 만난 라비 칸(못 만난 종은 ?)과 재료 아이콘·이름.</summary>
        private void DrawRowDetails(Rect row, float tx, float y, float s, int z, GUIStyle sub)
        {
            float cx = tx, cy = y + 46 * s, chip = LabiChip * s;
            var labis = rowLabis[z];
            for (int i = 0; i < labis.Count; i++)
            {
                if (cx + chip > row.xMax - 8 * s) break; // 칸이 넘치면 줄 끝에서 멈춘다
                var box = new Rect(cx, cy, chip, chip);
                Hud.Fill(box, UiSkin.Outline);
                var inner = new Rect(box.x + s, box.y + s, box.width - 2 * s, box.height - 2 * s);
                if (labis[i] != null)
                {
                    Hud.Fill(inner, UiSkin.PanelFill);
                    DrawSprite(inner, labis[i]);
                }
                else
                {
                    // 흔적을 읽은 라비는 초록 물음표(그 시간대에 더 잘 나온다).
                    bool traced = i < rowTraced[z].Count && rowTraced[z][i];
                    Hud.Fill(box, traced ? UiSkin.Good : UiSkin.Outline);
                    Hud.Fill(inner, traced ? UiSkin.Soft(UiSkin.Good) : UiSkin.BarEmpty);
                    UiSkin.Icon(new Rect(inner.x + 3 * s, inner.y + 3 * s, 8 * s, 8 * s), UiIcon.Question, traced ? UiSkin.Good : UiSkin.Dim);
                }
                cx += chip + 2 * s;
            }
            float mx = tx, my = y + 66 * s;
            var icons = rowMatIcons[z];
            var names = rowMatNames[z];
            for (int i = 0; i < names.Count; i++)
            {
                float nw = Hud.TextWidth(names[i], sub);
                if (mx + 14 * s + nw > row.xMax - 8 * s) break;
                if (icons[i] != null) DrawSprite(new Rect(mx, my + 2 * s, 12 * s, 12 * s), icons[i]);
                UiSkin.Label(new Rect(mx + 14 * s, my, nw + 4 * s, 16 * s), names[i], sub, UiSkin.Dim);
                mx += 14 * s + nw + 10 * s;
            }
        }

        /// <summary>그림을 칸 안에 비율대로 맞춰 바닥에 세워 그린다(작은 새와 큰 곰이 같은 줄에 서게).</summary>
        private static void DrawSprite(Rect box, Sprite sp)
        {
            if (sp == null || sp.texture == null || Event.current.type != EventType.Repaint) return;
            var tr = sp.textureRect;
            float k = Units.FitScale(sp, box.width, box.height);
            float w = tr.width * k, h = tr.height * k;
            var dst = new Rect(Mathf.Round(box.center.x - w / 2), Mathf.Round(box.yMax - h), w, h);
            var tex = sp.texture;
            GUI.DrawTextureWithTexCoords(dst, tex, new Rect(tr.x / tex.width, tr.y / tex.height, tr.width / tex.width, tr.height / tex.height));
        }

        private void DrawConditions(Rect r, float s, SaveData save)
        {
            Hud.Box(r);
            for (int z = 0; z < rowRects.Length; z++) rowRects[z] = new Rect();
            homeRect = new Rect();
            var head = Hud.Style(12, TextAnchor.UpperLeft, true);
            UiSkin.Icon(new Rect(r.x + 14 * s, r.y + 16 * s, 8 * s, 8 * s), UiIcon.Lock, UiSkin.Dim);
            UiSkin.Label(new Rect(r.x + 28 * s, r.y + 12 * s, r.width - 42 * s, 16 * s), Hud.Text("map.region.conditions", "여는 조건"), head, UiSkin.Accent);
            var conds = HabitatUnlockRules.Conditions(save, Theme);
            var line = Hud.Style(11);
            var prog = Hud.Style(11, TextAnchor.UpperRight);
            float y = r.y + 40 * s;
            for (int c = 0; c < conds.Length; c++)
            {
                bool ok = HabitatUnlockRules.Met(save, conds[c]);
                string p = ProgressText(save, conds[c]);
                float pw = p != null ? Hud.TextWidth(p, prog) + 12 * s : 0;
                string text = CondText(conds[c]);
                float textW = r.width - 28 * s - 30 * s - pw;
                // 조건 글이 길면(번역 등) 칸 높이를 글에 맞춰 늘린다. 고정 높이면 글이 칸 밖으로 넘친다(옛 지도 샘가 칸 지적).
                float textH = Mathf.Max(16 * s, Hud.TextHeight(text, line, textW));
                var row = new Rect(r.x + 14 * s, y, r.width - 28 * s, textH + 10 * s);
                if (row.yMax > r.yMax - 6 * s) break; // 판 밖으로는 그리지 않는다
                Hud.Fill(row, UiSkin.SectionFill);
                DrawOutline(row, s, UiSkin.Line);
                UiSkin.Icon(new Rect(row.x + 8 * s, row.y + 9 * s, 8 * s, 8 * s), ok ? UiIcon.Check : UiIcon.Ring, ok ? UiSkin.Good : UiSkin.Dim);
                UiSkin.Label(new Rect(row.x + 22 * s, row.y + 5 * s, textW, textH), text, line, UiSkin.Text);
                if (p != null) UiSkin.Label(new Rect(row.x + 8 * s, row.y + 5 * s, row.width - 16 * s, 16 * s), p, prog, ok ? UiSkin.Good : UiSkin.Accent);
                y = row.yMax + 6 * s;
            }
        }

        private void DrawGo(Rect r, float s, SaveData save, int nextSlot, TimeSlot currentSlot, bool open)
        {
            Hud.Box(r);
            string title, sub;
            bool ok = false;
            int staySlot = StaySlot(nextSlot);
            if (!open)
            {
                title = Hud.Text("map.region.locked_title", "잠긴 곳이에요");
                sub = Hud.Text("map.region.locked_sub", "조건을 채우면 지도에서 열려요");
            }
            else if (homeSelected)
            {
                ok = true;
                title = Hud.Text("map.region.home_title", "마을로 가기");
                sub = HomeArmed
                    ? Hud.Text("map.region.home_confirm", "한 번 더 누르면 마을로 가요")
                    : Hud.Text("map.region.home_sub", "오늘 나들이를 마치고 마을로 가요");
            }
            else if (staySlot >= 0)
            {
                ok = true;
                string later = HintText.TimeName((TimeSlot)staySlot);
                if (StayArmed)
                {
                    title = Hud.Format("map.region.stay_confirm", "한 번 더 누르면 {0}이 돼요", later);
                    sub = Hud.Text("map.region.stay_confirm_sub", "이 지역의 라비와 재료가 새로 나와요");
                }
                else
                {
                    title = Hud.Text("map.region.stay_title", "이 지역에서 시간 보내기");
                    sub = Hud.Format("map.region.time_passes", "시간이 한 칸 흘러요 ({0} → {1})", HintText.TimeName(currentSlot), later);
                }
            }
            else if (IsHere(Theme, Zone))
            {
                title = Hud.Text("map.region.here_title", "지금 있는 지역이에요");
                sub = Hud.Text("map.region.here_sub", "밤이 깊었어요. 마을로 돌아가 쉬어요");
            }
            else if (!ZoneMemoryRules.CanFastTravel(save, Theme, Zone))
            {
                title = Hud.Text("map.region.cant_title", "아직 바로 갈 수 없어요");
                sub = Hud.Text("map.region.cant_sub", "한 번 걸어서 가 본 지역만 바로 가요");
            }
            else if (!ZoneTravelRules.CanFastTravel(nextSlot, (int)TimeSlot.Night))
            {
                title = Hud.Text("map.region.too_late", "날이 저물어 갈 수 없어요");
                sub = Hud.Text("map.region.too_late_sub", "마을로 돌아가 쉬어요");
            }
            else
            {
                ok = true;
                title = Hud.Format("map.region.go_title", "{0}(으)로 바로 가기", rowName[Zone]);
                var next = (TimeSlot)nextSlot;
                sub = inHabitat
                    ? Hud.Format("map.region.time_passes", "시간이 한 칸 흘러요 ({0} → {1})", HintText.TimeName(currentSlot), HintText.TimeName(next))
                    : Hud.Format("map.region.arrive", "{0}에 도착해요", HintText.TimeName(next));
            }
            var ts = Hud.Style(12, TextAnchor.MiddleCenter, true);
            var ss = Hud.Style(11, TextAnchor.MiddleCenter);
            UiSkin.Label(new Rect(r.x + 10 * s, r.y + 12 * s, r.width - 20 * s, 18 * s), title, ts, ok ? UiSkin.Accent : UiSkin.Dim);
            UiSkin.Label(new Rect(r.x + 10 * s, r.y + 33 * s, r.width - 20 * s, 18 * s), sub, ss, UiSkin.Dim);
            if (ok)
            {
                string key = PlayInput.KeyName(homeSelected ? "GoHome" : "Interact");
                string act = homeSelected ? Hud.Text("map.region.home_go", "돌아가기") : staySlot >= 0 ? Hud.Text("map.region.stay_go", "시간 보내기") : Hud.Text("map.region.go", "바로 가기");
                float w = Mathf.Max(22 * s, Hud.TextWidth(key, Hud.Style(11, TextAnchor.MiddleCenter, true)) + 10 * s) + 5 * s + Hud.TextWidth(act, Hud.Style(11, TextAnchor.MiddleLeft));
                Hud.KeyCap(r.center.x - w / 2, r.y + 58 * s, key, act, homeSelected ? ClickAction.GoHome : ClickAction.Interact);
            }
        }

        /// <summary>표 아래 남는 자리: 이 지역 이야기(두 줄 설명). 글이 칸에 다 안 들어가면 그리지 않는다(넘침 방지).</summary>
        private void DrawStory(Rect box, float s)
        {
            if (string.IsNullOrEmpty(storyText) || box.height < 44 * s) return;
            var body = Hud.Style(11, TextAnchor.UpperLeft);
            float textW = box.width - 20 * s;
            float textH = Hud.TextHeight(storyText, body, textW);
            if (24 * s + textH + 6 * s > box.height) return;
            Hud.Fill(box, UiSkin.NoteFill);
            DrawOutline(box, s, UiSkin.Line);
            UiSkin.Icon(new Rect(box.x + 8 * s, box.y + 8 * s, 8 * s, 8 * s), UiIcon.Leaf, UiSkin.Good);
            UiSkin.Label(new Rect(box.x + 20 * s, box.y + 4 * s, box.width - 28 * s, 16 * s), Hud.Text("map.region.story", "이 지역 이야기"),
                Hud.Style(11, TextAnchor.UpperLeft, true), UiSkin.Accent);
            UiSkin.Label(new Rect(box.x + 10 * s, box.y + 22 * s, textW, textH), storyText, body, UiSkin.Text);
        }

        private void DrawInfo(Rect r, float s, SaveData save, bool open)
        {
            Hud.Box(r);
            var head = Hud.Style(12, TextAnchor.UpperLeft, true);
            UiSkin.Label(new Rect(r.x + 14 * s, r.y + 12 * s, r.width - 28 * s, 16 * s), titleText, head, UiSkin.Accent);
            int state = rowState[Zone];
            bool showMap = open && (state == RowVisited || (IsHere(Theme, Zone)));
            // 표 높이를 먼저 재서 미니맵 칸 크기(5 또는 4)를 정한다: 라비 칸이 늘어도 판 밖으로 나가지 않게.
            var labelStyle = Hud.Style(11, TextAnchor.MiddleLeft, true);
            float labelW = Mathf.Max(76 * s, MaxLabelWidth(labelStyle) + 16 * s);
            float tableW = r.width - 28 * s;
            float valueW = tableW - labelW;
            int cols = 3;
            float cellW = (valueW - 8 * s - (cols - 1) * 4 * s) / cols;
            var nameStyle = Hud.Style(11);
            if (WidestName(nameStyle) + 14 * s > cellW) { cols = 2; cellW = (valueW - 8 * s - 4 * s) / 2; }
            int rows = Mathf.Max(1, (species.Count + cols - 1) / cols);
            float cellH = 32 * s;
            float metH = 8 * s + rows * cellH + (rows - 1) * 4 * s;
            float rowH = 24 * s;
            float tableH = metH + 2 * (rowH - s);
            float legendH = 20 * s;
            float top = r.y + 34 * s;
            float avail = r.yMax - 10 * s - top - legendH - 6 * s - tableH;
            // 미니맵 한 칸 크기: 5 → 4 → 3 중 표가 들어가는 가장 큰 것(영어처럼 이름이 길어 라비 칸이 두 줄씩이면 작아진다).
            int px = 5;
            while (px > 3 && avail < ZoneMemoryRules.Height * px * s) px--;
            float mapW = ZoneMemoryRules.Width * px * s, mapH = ZoneMemoryRules.Height * px * s;
            var mapR = new Rect(Mathf.Round(r.x + (r.width - mapW) / 2), top, mapW, mapH);
            DrawMinimap(mapR, s, save, showMap, px);
            if (!showMap)
            {
                var c1 = Hud.Style(11, TextAnchor.MiddleCenter, true);
                var c2 = Hud.Style(11, TextAnchor.MiddleCenter);
                string a = !open ? Hud.Text("map.region.locked_title", "잠긴 곳이에요") : Hud.Text("map.region.no_map", "아직 가 보지 않은 곳이에요");
                UiSkin.Label(new Rect(mapR.x, mapR.center.y - 18 * s, mapR.width, 18 * s), a, c1, UiSkin.TextOnDark);
                UiSkin.Label(new Rect(mapR.x, mapR.center.y + 2 * s, mapR.width, 18 * s), Hud.Text("map.region.no_map2", "걸으며 찾은 곳이 지도에 그려져요"), c2, UiSkin.DimOnDark);
            }
            // 범례: 미니맵 아래 한 줄
            float ly = mapR.yMax + 4 * s;
            float lx = r.x + 16 * s;
            var ls = Hud.Style(11);
            lx = Legend(lx, ly, s, UiIcon.Door, UiSkin.Accent, Hud.Text("map.region.legend.path", "길"), ls);
            lx = Legend(lx, ly, s, UiIcon.Gem, UiSkin.WoodLight, Hud.Text("map.region.legend.material", "재료"), ls);
            lx = Legend(lx, ly, s, UiIcon.Leaf, UiSkin.Good, Hud.Text("map.region.legend.hide", "숨는 곳"), ls);
            if (IsHere(Theme, Zone) && lx + 60 * s < r.xMax) Legend(lx, ly, s, UiIcon.Pin, UiSkin.Accent, Hud.Text("map.region.here", "내 위치"), ls);

            if (!open || state == RowUnknown) return; // 잠긴 테마·모르는 지역은 표를 보이지 않는다
            // 정보 표: 왼쪽 이름 칸, 오른쪽 정보 칸(사용자 결정)
            float tx = r.x + 14 * s;
            float y = ly + legendH; // 표는 범례 바로 아래(남는 아래쪽은 지역 이야기 칸)
            TableRow(new Rect(tx, y, tableW, metH), labelW, s, Hud.Text("map.region.row.met", "만난 라비"), labelStyle);
            float vx = tx + labelW;
            for (int i = 0; i < species.Count; i++)
            {
                var c = new Rect(vx + 4 * s + (i % cols) * (cellW + 4 * s), y + 4 * s + (i / cols) * (cellH + 4 * s), cellW, cellH);
                if (speciesTraced[i])
                {
                    // 흔적 칸: 초록 테 + 이름 + 별·"흔적 · 밤". 이 지역에서 그 시간대에 더 잘 나온다.
                    Hud.Fill(c, UiSkin.Soft(UiSkin.Good));
                    DrawOutline(c, s, UiSkin.Good);
                    UiSkin.Label(new Rect(c.x + 6 * s, c.y + 1 * s, c.width - 12 * s, 16 * s), speciesNames[i], nameStyle, UiSkin.Text);
                    UiSkin.Label(new Rect(c.x + 6 * s, c.y + 15 * s, c.width - 12 * s, 16 * s), speciesStars[i], nameStyle, UiSkin.Accent);
                    UiSkin.Label(new Rect(c.x + 6 * s, c.y + 15 * s, c.width - 12 * s, 16 * s), speciesTraceText[i], Hud.Style(11, TextAnchor.UpperRight), UiSkin.Good);
                    continue;
                }
                if (!speciesMet[i])
                {
                    Hud.Fill(c, UiSkin.BarEmpty);
                    DrawOutline(c, s, UiSkin.Line);
                    UiSkin.Label(c, "???", Hud.Style(11, TextAnchor.MiddleCenter), UiSkin.Dim);
                    continue;
                }
                Hud.Fill(c, UiSkin.PanelFill);
                DrawOutline(c, s, UiSkin.Line);
                UiSkin.Label(new Rect(c.x + 6 * s, c.y + 1 * s, c.width - 12 * s, 16 * s), speciesNames[i], nameStyle, UiSkin.Text);
                UiSkin.Label(new Rect(c.x + 6 * s, c.y + 15 * s, c.width - 12 * s, 16 * s), speciesStars[i], nameStyle, UiSkin.Accent);
                UiSkin.Label(new Rect(c.x + 6 * s, c.y + 15 * s, c.width - 12 * s, 16 * s), speciesInstruments[i], Hud.Style(11, TextAnchor.UpperRight), speciesInstruments[i] == "?" ? UiSkin.Dim : UiSkin.Good);
            }
            y += metH - s;
            var vs = Hud.Style(11, TextAnchor.MiddleLeft);
            TableRow(new Rect(tx, y, tableW, rowH), labelW, s, Hud.Text("map.region.row.materials", "재료"), labelStyle);
            UiSkin.Label(new Rect(vx + 10 * s, y, valueW - 20 * s, rowH), materialsText, vs, UiSkin.Text);
            y += rowH - s;
            TableRow(new Rect(tx, y, tableW, rowH), labelW, s, Hud.Text("map.region.row.danger", "위험"), labelStyle);
            UiSkin.Label(new Rect(vx + 10 * s, y, valueW - 20 * s, rowH), dangerText, vs, dangerColor);
            y += rowH;
            DrawStory(new Rect(tx, y + 6 * s, tableW, r.yMax - 10 * s - (y + 6 * s)), s);
        }

        private float MaxLabelWidth(GUIStyle st)
        {
            float w = Hud.TextWidth(Hud.Text("map.region.row.met", "만난 라비"), st);
            w = Mathf.Max(w, Hud.TextWidth(Hud.Text("map.region.row.materials", "재료"), st));
            return Mathf.Max(w, Hud.TextWidth(Hud.Text("map.region.row.danger", "위험"), st));
        }

        private float WidestName(GUIStyle st)
        {
            float w = 0;
            for (int i = 0; i < species.Count; i++)
            {
                if (speciesMet[i]) w = Mathf.Max(w, Hud.TextWidth(speciesNames[i], st));
                // 흔적 칸은 아랫줄에 별 + "흔적 · 밤"이 같이 들어가야 한다.
                if (speciesTraced[i])
                {
                    w = Mathf.Max(w, Hud.TextWidth(speciesNames[i], st));
                    w = Mathf.Max(w, Hud.TextWidth(speciesStars[i] + "  " + speciesTraceText[i], st));
                }
            }
            return w;
        }

        /// <summary>"흔적 · 밤"(나오는 시간대). 시간대가 정해지지 않은 라비는 "흔적"만.</summary>
        private static string TraceText(MonsterSpec sp)
        {
            string head = Hud.Text("map.region.trace", "흔적");
            if (sp.Times == null || sp.Times.Length == 0) return head;
            var sb = new System.Text.StringBuilder(head);
            for (int t = 0; t < sp.Times.Length; t++) sb.Append(t == 0 ? " · " : "·").Append(HintText.TimeName(sp.Times[t]));
            return sb.ToString();
        }

        private static void TableRow(Rect row, float labelW, float s, string label, GUIStyle labelStyle)
        {
            Hud.Fill(new Rect(row.x, row.y, labelW, row.height), UiSkin.NoteFill);
            Hud.Fill(new Rect(row.x + labelW, row.y, row.width - labelW, row.height), UiSkin.SectionFill);
            DrawOutline(row, s, UiSkin.Line);
            Hud.Fill(new Rect(row.x + labelW, row.y, s, row.height), UiSkin.Line);
            UiSkin.Label(new Rect(row.x + 8 * s, row.y, labelW - 12 * s, row.height), label, labelStyle, UiSkin.Accent);
        }

        private static float Legend(float x, float y, float s, UiIcon icon, Color col, string text, GUIStyle st)
        {
            UiSkin.Icon(new Rect(x, y + 4 * s, 8 * s, 8 * s), icon, col);
            float w = Hud.TextWidth(text, st);
            UiSkin.Label(new Rect(x + 11 * s, y, w + 4, 16 * s), text, st, UiSkin.Dim);
            return x + 11 * s + w + 14 * s;
        }

        private static readonly Color MarkerGem = new Color32(230, 210, 150, 255);
        private static readonly Color MarkerLeaf = new Color32(150, 210, 110, 255);

        // ---------------- 미니맵 ----------------

        private void DrawMinimap(Rect r, float s, SaveData save, bool show, int px)
        {
            int key = ZoneMemoryRules.Key(Theme, Zone) * 2 + (show ? 1 : 0);
            if (miniKey != key || miniTex == null) PaintMinimap(save, show, key);
            DrawOutline(new Rect(r.x - s, r.y - s, r.width + 2 * s, r.height + 2 * s), s, UiSkin.Outline);
            if (Event.current.type == EventType.Repaint) GUI.DrawTexture(r, miniTex);
            if (!show) return;
            var spec = HabitatCatalog.Zone(Theme, Zone);
            var mem = ZoneMemoryRules.Find(save, Theme, Zone, false);
            float cell = px * s;
            // 숨는 곳: 작은 잎 점(찾은 곳만)
            if (spec.Spots != null)
                foreach (var p in spec.Spots)
                {
                    if (!ZoneMemoryRules.IsExplored(mem, p.X, p.Y)) continue;
                    var c = CellRect(r, p.X, p.Y, cell);
                    Hud.Fill(new Rect(c.center.x - s, c.center.y - s, 3 * s, 3 * s), new Color32(40, 90, 40, 255));
                    Hud.Fill(new Rect(c.center.x - s, c.center.y - s, 2 * s, 2 * s), MarkerLeaf);
                }
            if (spec.Nodes != null)
                foreach (var p in spec.Nodes)
                    if (ZoneMemoryRules.IsExplored(mem, p.X, p.Y)) Marker(CellRect(r, p.X, p.Y, cell), s, UiIcon.Gem, MarkerGem);
            if (spec.Exits != null)
                foreach (var e in spec.Exits)
                {
                    if (!ZoneMemoryRules.SawExit(mem, e)) continue;
                    Marker(CellRect(r, e.At.X, e.At.Y, cell), s, e.Locked ? UiIcon.Lock : UiIcon.Door, e.Locked ? UiSkin.WarnOnDark : UiSkin.AccentOnDark);
                }
            if (IsHere(Theme, Zone))
            {
                var c = CellRect(r, Mathf.FloorToInt(hereCell.x), Mathf.FloorToInt(hereCell.y), cell);
                // 핀은 어두운 테두리만 둘러 바탕 지도가 그대로 보이게 한다(검은 네모를 깔면 지형이 가려 보였다).
                OutlinedIcon(new Rect(c.center.x - 4 * s, c.center.y - 9 * s, 8 * s, 8 * s), UiIcon.Pin, new Color32(255, 236, 170, 255), s);
            }
        }

        private static Rect CellRect(Rect map, int x, int y, float cell)
        {
            // 지도 칸 y는 아래가 0, 화면 y는 위가 0이라 뒤집는다.
            return new Rect(map.x + x * cell, map.y + (ZoneMemoryRules.Height - 1 - y) * cell, cell, cell);
        }

        // 길·재료·노래 자리 표시: 테두리 있는 작은 칸 + 아이콘. 칸 가운데에 놓는다.
        private static void Marker(Rect cell, float s, UiIcon icon, Color fill)
        {
            var box = new Rect(Mathf.Round(cell.center.x - 6 * s), Mathf.Round(cell.center.y - 6 * s), 12 * s, 12 * s);
            Hud.Fill(box, UiSkin.Outline);
            Hud.Fill(new Rect(box.x + s, box.y + s, box.width - 2 * s, box.height - 2 * s), fill);
            UiSkin.Icon(new Rect(box.x + 2 * s, box.y + 2 * s, 8 * s, 8 * s), icon, new Color32(50, 36, 24, 255));
        }

        /// <summary>아이콘을 어두운 테두리(위아래양옆 1픽셀)로 둘러 그린다. 뒤에 네모를 깔지 않는다.</summary>
        private static void OutlinedIcon(Rect r, UiIcon icon, Color col, float s)
        {
            UiSkin.Icon(new Rect(r.x - s, r.y, r.width, r.height), icon, UiSkin.Outline);
            UiSkin.Icon(new Rect(r.x + s, r.y, r.width, r.height), icon, UiSkin.Outline);
            UiSkin.Icon(new Rect(r.x, r.y - s, r.width, r.height), icon, UiSkin.Outline);
            UiSkin.Icon(new Rect(r.x, r.y + s, r.width, r.height), icon, UiSkin.Outline);
            UiSkin.Icon(r, icon, col);
        }

        private void PaintMinimap(SaveData save, bool show, int key)
        {
            int W = ZoneMemoryRules.Width, H = ZoneMemoryRules.Height;
            if (miniTex == null)
            {
                miniTex = new Texture2D(W, H, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontSave };
                miniPixels = new Color32[W * H];
            }
            miniKey = key;
            Color32 dark = new Color32(22, 28, 25, 255);
            var spec = show ? HabitatCatalog.Zone(Theme, Zone) : null;
            var mem = show ? ZoneMemoryRules.Find(save, Theme, Zone, false) : null;
            Color wall, ground, path, water;
            ThemeColors(Theme, out wall, out ground, out path, out water);
            var islet = IsletRules.For(spec);
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    Color32 c = dark;
                    if (spec != null && spec.Map != null && ZoneMemoryRules.IsExplored(mem, x, y))
                    {
                        switch (spec.Map.At(x, y))
                        {
                            case ZoneTerrain.Open: c = ground; break;
                            case ZoneTerrain.Path: c = path; break;
                            case ZoneTerrain.Water: c = islet != null && islet.OnLand(x, y) ? ground : water; break;
                            default: c = wall; break;
                        }
                    }
                    miniPixels[y * W + x] = c; // 텍스처 줄은 아래부터라 지도 y와 같다
                }
            miniTex.SetPixels32(miniPixels);
            miniTex.Apply(false, false);
        }

        /// <summary>테마(서식지)마다 미니맵·띠 색: 벽(숲·바위), 트인 땅, 길, 물. 서식지 그림의 바탕 색에 맞춘다.</summary>
        private static void ThemeColors(HabitatId h, out Color wall, out Color ground, out Color path, out Color water)
        {
            switch (h)
            {
                case HabitatId.Spring:
                    wall = new Color32(46, 74, 60, 255); ground = new Color32(104, 156, 112, 255); path = new Color32(190, 176, 140, 255); water = new Color32(80, 150, 190, 255); break;
                case HabitatId.Swamp:
                    wall = new Color32(36, 52, 40, 255); ground = new Color32(84, 110, 70, 255); path = new Color32(150, 128, 90, 255); water = new Color32(52, 84, 84, 255); break;
                case HabitatId.Cave:
                    wall = new Color32(40, 38, 44, 255); ground = new Color32(96, 92, 100, 255); path = new Color32(150, 138, 120, 255); water = new Color32(60, 90, 120, 255); break;
                default:
                    wall = new Color32(40, 70, 44, 255); ground = new Color32(98, 146, 80, 255); path = new Color32(186, 160, 110, 255); water = new Color32(70, 120, 160, 255); break;
            }
        }

        private static void DrawOutline(Rect r, float s, Color c)
        {
            Hud.Fill(new Rect(r.x, r.y, r.width, s), c);
            Hud.Fill(new Rect(r.x, r.yMax - s, r.width, s), c);
            Hud.Fill(new Rect(r.x, r.y, s, r.height), c);
            Hud.Fill(new Rect(r.xMax - s, r.y, s, r.height), c);
        }

        // ---------------- 글 만들기(고른 지역이 바뀔 때만) ----------------

        private void BuildInfo(SaveData save, int shepherdLevel)
        {
            infoKey = ZoneMemoryRules.Key(Theme, Zone);
            infoLanguage = BrambleSong.Localization.Loc.Current;
            for (int z = 0; z < ZoneRules.ZonesPerHabitat; z++)
            {
                bool visited = ZoneMemoryRules.IsVisited(save, Theme, z);
                bool known = ZoneMemoryRules.IsKnown(save, Theme, z);
                string zname = Hud.Text(ZoneRules.NameKey(Theme, z), "");
                rowLabis[z].Clear(); rowTraced[z].Clear(); rowMatIcons[z].Clear(); rowMatNames[z].Clear();
                if (visited || IsHere(Theme, z))
                {
                    foreach (var sp in ZoneMemoryRules.SpeciesOf(Theme, z))
                    {
                        rowLabis[z].Add(ZoneMemoryRules.HasMet(save, Theme, z, sp.Id) ? SpriteRegistry.Get("monster." + sp.Id + ".idle.0") : null);
                        rowTraced[z].Add(TraceRestRules.IsTraced(save, Theme, z, sp.Id));
                    }
                    foreach (var m in BuildingRules.MaterialsOf(Theme))
                    {
                        rowMatIcons[z].Add(SpriteRegistry.Get(BrambleSong.Village.VillageGui.MaterialIcon(m)));
                        rowMatNames[z].Add(HintText.MaterialName(m));
                    }
                    rowState[z] = RowVisited;
                    rowName[z] = zname;
                    rowSub[z] = Hud.Format("map.region.visited", "가 봄 · 라비 {0}/{1}종 만남", ZoneMemoryRules.MetCount(save, Theme, z), ZoneMemoryRules.SpeciesOf(Theme, z).Count);
                }
                else if (!known)
                {
                    rowState[z] = RowUnknown;
                    rowName[z] = "???";
                    rowSub[z] = Hud.Text("map.region.unknown", "아직 모르는 곳이에요");
                }
                else
                {
                    var lockKind = LockInto(Theme, z);
                    rowName[z] = zname;
                    if (lockKind.HasValue)
                    {
                        rowState[z] = RowLockedKnown;
                        rowSub[z] = NeedText(lockKind.Value);
                    }
                    else
                    {
                        rowState[z] = RowNew;
                        rowSub[z] = Hud.Text("map.region.not_visited", "아직 안 가 봄");
                    }
                }
            }
            for (int t = 0; t < ThemeCount; t++)
            {
                themeSpecies.Clear(); themeMetSpecies.Clear();
                for (int z = 0; z < ZoneRules.ZonesPerHabitat; z++)
                    foreach (var sp in ZoneMemoryRules.SpeciesOf((HabitatId)t, z))
                    {
                        themeSpecies.Add(sp.Id);
                        if (ZoneMemoryRules.HasMet(save, (HabitatId)t, z, sp.Id)) themeMetSpecies.Add(sp.Id);
                    }
                themeMetText[t] = Hud.Format("map.region.theme_met", "라비 {0}/{1}종 만남", themeMetSpecies.Count, themeSpecies.Count);
            }
            storyText = Hud.Text("zone." + Theme.ToString().ToLowerInvariant() + "." + Zone + ".story", "");
            titleText = rowState[Zone] == RowUnknown ? "???" : Hud.Format("map.region.zone_title", "{0}구역 · {1}", Zone + 1, rowName[Zone]);

            species.Clear(); speciesMet.Clear(); speciesNames.Clear(); speciesInstruments.Clear(); speciesStars.Clear(); speciesTraced.Clear(); speciesTraceText.Clear();
            species.AddRange(ZoneMemoryRules.SpeciesOf(Theme, Zone));
            foreach (var sp in species)
            {
                bool met = ZoneMemoryRules.HasMet(save, Theme, Zone, sp.Id);
                speciesMet.Add(met);
                bool traced = !met && TraceRestRules.IsTraced(save, Theme, Zone, sp.Id);
                speciesTraced.Add(traced);
                speciesTraceText.Add(traced ? TraceText(sp) : "");
                speciesNames.Add(met || traced ? HintText.MetName(save, sp.Id) : "???"); // 흔적만 읽었으면 가리고, 다른 지역에서 만난 라비면 이름을 적는다
                speciesStars.Add("★" + sp.Grade);
                speciesInstruments.Add(met && KnowsInstrument(save, sp.Id) ? HintText.InstrumentName(sp.LikedInstrument) : "?");
            }
            materialsText = MaterialsNames(Theme);
            var spec = HabitatCatalog.Zone(Theme, Zone);
            // 위험: 사나운 라비가 나올 수 있으면 그 이름만(시간대는 적지 않는다, 사용자 결정), 아니면 안전.
            bool fierce = FierceGateRules.Allows(Theme, shepherdLevel) && spec.FierceIds != null && spec.FierceIds.Length > 0 && MaxDanger(spec) > 0;
            if (fierce)
            {
                string names = "";
                foreach (var f in spec.FierceIds) names += (names.Length > 0 ? ", " : "") + HintText.MonsterName(f);
                dangerText = names; // 줄 이름이 "위험"이라 "사나운 라비:"를 붙이지 않는다(셋이면 칸을 넘었다)
                dangerColor = UiSkin.Warn;
            }
            else { dangerText = Hud.Text("map.safe", "안전"); dangerColor = UiSkin.Good; }
        }

        private static double MaxDanger(HabitatSpec spec)
        {
            double m = 0;
            if (spec.DangerByTime != null) foreach (var d in spec.DangerByTime) m = Math.Max(m, d);
            return m;
        }

        private static bool KnowsInstrument(SaveData save, string id)
        {
            // DexFor는 없으면 새 칸을 만들므로 그리기에서는 읽기만 한다.
            if (save.Dex == null) return false;
            foreach (var d in save.Dex) if (d.SpeciesId == id) return d.KnowsInstrument;
            return false;
        }

        /// <summary>이 지역으로 들어가는 길이 동료 능력으로 막혀 있으면 그 종류(3구역 입구).</summary>
        private static GateKind? LockInto(HabitatId h, int zone)
        {
            for (int z = 0; z < ZoneRules.ZonesPerHabitat; z++)
            {
                var spec = HabitatCatalog.Zone(h, z);
                if (spec.Exits == null) continue;
                foreach (var e in spec.Exits)
                    if (e.Kind == ZoneExitKind.Next && e.ToHabitat == h && e.ToZone == zone && e.Locked) return e.LockKind;
            }
            return null;
        }

        private static string NeedText(GateKind k)
        {
            switch (k)
            {
                case GateKind.Boulder: return Hud.Text("map.region.need.boulder", "바위를 밀 동료가 있어야 해요");
                case GateKind.DeepMud: return Hud.Text("map.region.need.deepmud", "진흙을 건널 동료가 있어야 해요");
                case GateKind.Burrow: return Hud.Text("map.region.need.burrow", "굴을 팔 동료가 있어야 해요");
                default: return Hud.Text("map.region.need.other", "동료가 있어야 지나갈 수 있어요");
            }
        }

        private static string MaterialsNames(HabitatId h)
        {
            var mats = BuildingRules.MaterialsOf(h);
            string names = "";
            for (int m = 0; m < mats.Length; m++) names += (m > 0 ? " · " : "") + HintText.MaterialName(mats[m]);
            return names;
        }

        // 테마 칸 글: 언어가 바뀔 때만 다시 만든다.
        private readonly string[] themeTitles = new string[ThemeCount];
        private readonly string[] materialLines = new string[ThemeCount];
        private readonly Sprite[][] themeMatIcons = new Sprite[ThemeCount][];
        private readonly string[][] themeMatNames = new string[ThemeCount][];
        // 테마마다 "라비 n/m종 만남"(저장에 따라 바뀌므로 BuildInfo에서 만든다)
        private readonly string[] themeMetText = new string[ThemeCount];
        private readonly HashSet<string> themeSpecies = new HashSet<string>();
        private readonly HashSet<string> themeMetSpecies = new HashSet<string>();
        private string storyText;
        private Language themeLanguage;
        private bool themeBuilt;

        private void EnsureThemeTexts()
        {
            if (themeBuilt && themeLanguage == BrambleSong.Localization.Loc.Current) return;
            themeBuilt = true;
            themeLanguage = BrambleSong.Localization.Loc.Current;
            for (int i = 0; i < ThemeCount; i++)
            {
                themeTitles[i] = (i + 1) + ". " + HintText.HabitatName((HabitatId)i);
                materialLines[i] = Hud.Format("map.materials", "재료: {0}", MaterialsNames((HabitatId)i));
                var mats = BuildingRules.MaterialsOf((HabitatId)i);
                themeMatIcons[i] = new Sprite[mats.Length];
                themeMatNames[i] = new string[mats.Length];
                for (int m = 0; m < mats.Length; m++)
                {
                    themeMatIcons[i][m] = SpriteRegistry.Get(BrambleSong.Village.VillageGui.MaterialIcon(mats[m]));
                    themeMatNames[i][m] = HintText.MaterialName(mats[m]);
                }
            }
        }

        private string ThemeTitle(int i) { EnsureThemeTexts(); return themeTitles[i]; }
        private string MaterialsLine(HabitatId h) { EnsureThemeTexts(); return materialLines[(int)h]; }

        private static readonly string[] counts = BuildCounts();
        private static string[] BuildCounts()
        {
            var a = new string[(ZoneRules.ZonesPerHabitat + 1) * (ZoneRules.ZonesPerHabitat + 1)];
            for (int v = 0; v <= ZoneRules.ZonesPerHabitat; v++)
                for (int t = 0; t <= ZoneRules.ZonesPerHabitat; t++) a[v * (ZoneRules.ZonesPerHabitat + 1) + t] = v + "/" + t;
            return a;
        }
        private static string CountText(int v, int t) { return counts[v * (ZoneRules.ZonesPerHabitat + 1) + t]; }

        private static string DangerName(DangerLevel level)
        {
            switch (level)
            {
                case DangerLevel.Safe: return Hud.Text("map.safe", "안전");
                case DangerLevel.Normal: return Hud.Text("map.normal", "조금 위험");
                default: return Hud.Text("map.danger", "위험");
            }
        }

        private static Color DangerColor(DangerLevel level)
        {
            switch (level)
            {
                case DangerLevel.Safe: return UiSkin.Good;
                case DangerLevel.Normal: return UiSkin.Accent;
                default: return UiSkin.Warn;
            }
        }

        public static string CondText(UnlockCond c)
        {
            switch (c.Kind)
            {
                case UnlockCondKind.Level: return Hud.Format("map.unlock.level", "목동 Lv{0}", c.Need);
                case UnlockCondKind.HeardSong: return Hud.Text("map.unlock.heard_song", "노래하는 돌의 가락 듣기");
                case UnlockCondKind.Companion: return Hud.Text("map.unlock.companion", "마을에서 첫 동료 고르기");
                case UnlockCondKind.FriendSpecies: return Hud.Format("map.unlock.friends", "라비 친구 {0}종", c.Need);
                case UnlockCondKind.SongsMade: return Hud.Format("map.unlock.songs", "공방에서 악보 곡 {0}개 만들기", c.Need);
                case UnlockCondKind.HasInstrument: return Hud.Format("map.unlock.instrument", "공방에서 {0} 갖기", HintText.InstrumentName((Instrument)c.Need));
                default: return "";
            }
        }

        /// <summary>수를 세는 조건만 "2/4"를 붙인다. 했다/안 했다 조건은 ✓·○ 아이콘으로 충분하다.</summary>
        public static string ProgressText(SaveData save, UnlockCond c)
        {
            int p = HabitatUnlockRules.Progress(save, c.Kind);
            if (c.Kind == UnlockCondKind.Level) return Hud.Format("map.unlock.level_now", "지금 Lv{0}", p);
            if (c.Kind != UnlockCondKind.FriendSpecies && c.Kind != UnlockCondKind.SongsMade) return null;
            return Mathf.Min(p, c.Need) + "/" + c.Need;
        }

        // ---------------- 마우스 ----------------

        private void HandleMouse(Event e)
        {
            // 도감이 지도 위에 열려 있으면 그 아래 칸을 누른 것으로 치지 않는다.
            if (e == null || e.type != EventType.MouseDown || e.button != 0 || BrambleSong.UI.PauseService.IsPaused || DexPanel.IsOpen) return;
            for (int i = 0; i < ThemeCount; i++)
                if (tabRects[i].Contains(e.mousePosition)) { clickedTab = i; e.Use(); return; }
            if (homeRect.width > 0 && homeRect.Contains(e.mousePosition)) { clickedHome = true; e.Use(); return; }
            for (int z = 0; z < rowRects.Length; z++)
                if (rowRects[z].width > 0 && rowRects[z].Contains(e.mousePosition)) { clickedRow = z; e.Use(); return; }
        }

        public void Dispose()
        {
            if (miniTex != null) UnityEngine.Object.Destroy(miniTex);
            miniTex = null;
        }
    }
}
