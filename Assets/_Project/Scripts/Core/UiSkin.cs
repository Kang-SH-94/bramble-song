// 역할: 모든 화면(메뉴·HUD·창)이 같이 쓰는 UI 겉모습 한곳: 나무 테 판, 제목 붙은 칸, 고른 줄 막대, 작은 픽셀 아이콘, 칸 막대.
// 붙이는 곳: 없음 (정적 도구). MenuDraw(메뉴)와 Hud(놀이 화면)가 부른다. OnGUI 안에서만 부른다.
// 겉모습(12-22 사용자 승인 시안): 수채 나무 액자 + 크림 종이 + 짙은 갈색 글씨. 판·단추 그림은 UiParts가 그리고(자르는 자리는 UiPartTable),
// 그림이 없거나 UiParts.Enabled가 꺼지면 같은 색을 코드로 그린다.
// 바탕이 밝은 종이라 글은 어두운 색(Text)이 기본이다. 어두운 바탕(무대·밤 화면) 위 글은 TextOnDark를, 색이 바뀌는 칸 위 글은 InkOn을 쓴다.
// 색과 두께는 이 파일 맨 위 표에만 적는다. 화면 코드는 숫자를 따로 적지 않는다.
using BrambleSong.Logic;
using UnityEngine;
using Unity.Scripting.LifecycleManagement;

namespace BrambleSong
{
    /// <summary>작은 픽셀 아이콘(8×8). 저장값이 아니라 그리기에만 쓴다.</summary>
    public enum UiIcon
    {
        None = 0, Play = 1, New = 2, Gear = 3, Book = 4, Door = 5, Screen = 6, Sound = 7, Pad = 8, Flag = 9,
        Leaf = 10, Sun = 11, Cloud = 12, Paw = 13, Eye = 14, Info = 15, Arrow = 16, Disk = 17, Note = 18, Moon = 19,
        Rain = 20, Coin = 21, Heart = 22, Home = 23, Map = 24,
        Lock = 25, Check = 26, Ring = 27, // 서식지 잠금 카드: 자물쇠, 채운 조건, 남은 조건
        Star = 28, // 목동 레벨
        Gem = 29, Pin = 30, Question = 31, // 지도 미니맵: 재료 자리, 내 위치, 모르는 지역
        Gift = 32, // 이웃 친밀도: 선물을 받는 칸
    }

    public static class UiSkin
    {
        // ── 색 표 (작업 규칙 10번: 형광·과한 채도 없이, 숲·나무 느낌의 따뜻한 색) ──
        public static readonly Color Outline = new Color32(26, 20, 16, 255);
        public static readonly Color Wood = new Color32(128, 90, 54, 255);
        public static readonly Color WoodLight = new Color32(186, 140, 86, 255);
        public static readonly Color WoodDark = new Color32(86, 58, 36, 255);
        public static readonly Color Rivet = new Color32(214, 176, 104, 255);
        public static readonly Color PanelFill = new Color32(247, 239, 218, 250);
        public static readonly Color SectionFill = new Color32(238, 224, 194, 255);
        public static readonly Color Line = new Color32(204, 178, 138, 255);
        public static readonly Color Text = new Color32(62, 40, 26, 255);
        /// <summary>어두운 바탕(무대·밤 화면·어두운 단추) 위의 밝은 글.</summary>
        public static readonly Color TextOnDark = new Color32(250, 242, 222, 255);
        /// <summary>어두운 바탕 위의 금빛 강조 글.</summary>
        public static readonly Color AccentOnDark = new Color32(246, 208, 120, 255);
        /// <summary>어두운 바탕 위의 좋음(연초록)·경고(살구) 글.</summary>
        public static readonly Color GoodOnDark = new Color32(166, 220, 140, 255);
        public static readonly Color WarnOnDark = new Color32(246, 156, 122, 255);
        public static readonly Color DimOnDark = new Color32(190, 180, 158, 255);
        /// <summary>밝은 종이 위 진행 막대·점의 금빛(글이 아니라 칸을 채우는 색).</summary>
        public static readonly Color AccentFill = new Color32(226, 158, 52, 255);
        // 연한 글(설명·제목). 얇은 글꼴이 종이색 위에서 흐려 보인다는 지적으로 같은 갈색 계열에서 밝기만 낮췄다(대비 약 4.7 → 6.6).
        public static readonly Color Dim = new Color32(98, 72, 50, 255);
        public static readonly Color Accent = new Color32(136, 70, 16, 255);
        public static readonly Color Selected = new Color32(250, 214, 134, 255);
        public static readonly Color Good = new Color32(56, 100, 38, 255);
        public static readonly Color Warn = new Color32(180, 62, 34, 255);
        public static readonly Color NoteFill = new Color32(243, 230, 202, 255);
        public static readonly Color BarEmpty = new Color32(212, 192, 158, 255);
        public static readonly Color KeyFace = new Color32(236, 226, 200, 255);
        public static readonly Color KeyFaceHover = new Color32(255, 248, 224, 255);
        public static readonly Color KeyShade = new Color32(176, 156, 120, 255);
        public static readonly Color KeyText = new Color32(46, 32, 20, 255);
        // 머리 위 알림 말풍선(사용자 12-19 승인 시안 "별똥별이 떨어졌어요!"): 크림 판 + 금빛 테 + 진한 글씨. 어두운 밤 화면에서도 잘 읽힌다.
        public static readonly Color NoticeFill = new Color32(250, 238, 200, 240);
        public static readonly Color NoticeEdge = new Color32(206, 160, 60, 255);
        public static readonly Color NoticeText = new Color32(60, 40, 20, 255);
        // 알림 갈래별 테 색(크림 판 위에서 보이게 조금 진하게): 경고 주황, 특수 보상 금빛, 흔적 초록.
        public static readonly Color NoticeWarnEdge = new Color32(214, 106, 62, 255);
        public static readonly Color NoticeRewardEdge = new Color32(222, 170, 40, 255);
        public static readonly Color NoticeTrailEdge = new Color32(98, 160, 84, 255);
        /// <summary>루미(색 다른 변종) 표 바탕(밝은 민트, 글씨는 어두운 KeyText). 주홍 "NEW" 표와 구분된다.</summary>
        public static readonly Color LumiBadge = new Color32(150, 225, 205, 255);
        /// <summary>루미 오로라 색 세 가지(민트·하늘·연보라). 결과 창 그림 뒤 띠에 쓴다. 세계의 빛 알갱이(LumiMotes)와 같은 색.</summary>
        public static readonly Color LumiAurora0 = new Color32(150, 245, 215, 255), LumiAurora1 = new Color32(170, 210, 255, 255), LumiAurora2 = new Color32(215, 185, 255, 255);
        // 오두막 달밤 화면: 달 위 글씨와 밤하늘, 상점 진열대의 어두운 뒤판
        public static readonly Color MoonSky = new Color32(38, 44, 104, 255), MoonInk = new Color32(40, 46, 104, 255);
        public static readonly Color ShelfBack = new Color32(78, 50, 34, 255), ShelfSeam = new Color32(50, 31, 21, 255);
        public static readonly Color ShelfShine = new Color32(96, 64, 44, 255), ShelfShade = new Color32(30, 18, 12, 110);
        // 악기 공방 벽: 진열대 뒤판보다 밝은 나무(어두운 악기 그림이 묻히지 않게)
        public static readonly Color GenderMale = new Color32(79, 127, 168, 255), GenderFemale = new Color32(194, 96, 124, 255); // 암수 표: 색에 더해 늘 기호(♂♀)를 같이 적는다
        public static readonly Color WallBoard = new Color32(116, 74, 49, 255), WallShine = new Color32(134, 90, 61, 255);
        public static readonly Color MeadowDusk = new Color32(120, 142, 92, 255); // 목장 그림을 읽는 첫 프레임에 까는 풀색
        // 의뢰 게시판: 코르크판, 쪽지 종이, 사진 뒤 풀색, 빨간 핀
        public static readonly Color Cork = new Color32(172, 132, 84, 255), CorkLight = new Color32(192, 154, 104, 255), CorkDark = new Color32(146, 108, 66, 255);
        public static readonly Color PaperNote = new Color32(250, 241, 218, 255), PhotoMeadow = new Color32(188, 210, 160, 255);
        public static readonly Color PinEdge = new Color32(92, 26, 16, 255), PinShine = new Color32(255, 176, 150, 255);
        public static readonly Color GladeDusk = new Color32(92, 78, 58, 255);    // 숲 그림을 읽는 첫 프레임에 까는 색
        public static readonly Color StripFill = new Color32(240, 226, 196, 244);
        // 보스전 무대(BossDuetHud): 붉은 막, 나무 바닥, 어두운 뒤판. 채도를 낮춰 눈이 편하게.
        public static readonly Color StageBack = new Color32(30, 24, 34, 255);
        public static readonly Color StageCurtain = new Color32(120, 46, 52, 255);
        public static readonly Color StageCurtainHi = new Color32(156, 70, 70, 255);
        public static readonly Color StageFloor = new Color32(110, 76, 46, 255);
        public static readonly Color StageLight = new Color32(255, 240, 200, 14);
        /// <summary>
        /// 공연 무대 창의 파트 색(BandPart 순서: 리듬, 베이스, 화음, 주선율, 반짝이). 소리 낸 라비 발밑 빛·음표·파트 글에 쓴다.
        /// 길 색(CalmCabinet.LaneColors)과 같은 계열의 부드러운 색이라 눈이 편하다.
        /// </summary>
        public static readonly Color[] BandPartColors =
        {
            new Color32(246, 170, 120, 255), // 리듬: 살구
            new Color32(186, 160, 232, 255), // 베이스: 연보라
            new Color32(152, 226, 140, 255), // 화음: 연초록
            new Color32(250, 210, 102, 255), // 주선율: 금빛
            new Color32(140, 204, 242, 255), // 반짝이: 하늘
        };
        /// <summary>합주 게이지 색(청록). 편안함(초록)·경계(주황)와 헷갈리지 않게.</summary>
        /// <summary>안개 장막에 가린 부름 방울(흐린 회색).</summary>
        public static readonly Color FogMark = new Color32(150, 156, 150, 150);
        public static readonly Color DuetGauge = new Color32(120, 214, 196, 255);

        // ---------- 음악 플레이어(사용자 결정 12-22: 나무 창 대신 "밤하늘" 모습, mockups/music-player/2차) ----------
        // 플레이어만 다른 창과 다른 어두운 바탕을 쓴다. 바탕에는 듣는 노래의 그림이 흐리게 비친다(PlayerBackdrop).
        public static readonly Color PlayerTop = new Color32(27, 34, 56, 255), PlayerBottom = new Color32(20, 22, 40, 255);
        public static readonly Color PlayerFoot = new Color32(0, 0, 0, 62);
        public static readonly Color PlayerCard = new Color32(255, 255, 255, 18), PlayerCardOn = new Color32(255, 255, 255, 36);
        public static readonly Color PlayerText = new Color32(246, 239, 224, 255), PlayerDim = new Color32(174, 180, 198, 255);
        public static readonly Color PlayerAccent = new Color32(255, 197, 107, 255), PlayerAccentHover = new Color32(255, 214, 146, 255), PlayerInk = new Color32(42, 32, 48, 255);
        public static readonly Color PlayerTrack = new Color32(255, 255, 255, 52), PlayerChip = new Color32(20, 20, 34, 165), PlayerLifted = new Color32(34, 40, 66, 255);

        // ---------- 역할 색(무대 창 시안, 12-17 사용자 승인, mockups/stage-panel) ----------
        // 한 창의 버튼이 모두 같은 초록이라 무엇이 고른 것·잠긴 것·켠 것인지 안 읽힌다는 지적. 역할마다 색과 모양을 다르게 둔다.
        // 형광·과한 채도는 피한다(작업 규칙 10번). 밝은 칸(금빛)에는 어두운 글씨(RoleGoldInk).
        public static readonly Color RoleWood = new Color32(206, 160, 116, 255);       // 고를 수 있는 보통 버튼 = 나무색
        public static readonly Color RoleWoodHover = new Color32(226, 182, 134, 255);
        public static readonly Color RoleWoodHi = new Color32(232, 196, 150, 255);
        public static readonly Color RoleWoodLo = new Color32(136, 94, 60, 255);
        public static readonly Color RoleGold = new Color32(246, 196, 92, 255);     // 고른 것 = 금빛
        public static readonly Color RoleGoldHi = new Color32(255, 224, 146, 255);
        public static readonly Color RoleGoldLo = new Color32(176, 124, 44, 255);
        public static readonly Color RoleGoldInk = new Color32(44, 32, 20, 255);
        public static readonly Color RoleLock = new Color32(196, 190, 178, 255);      // 잠김 = 짙은 회색 + 자물쇠
        public static readonly Color RoleLockEdge = new Color32(160, 152, 138, 255);
        public static readonly Color RoleLockText = new Color32(86, 78, 68, 255);
        public static readonly Color RolePlum = new Color32(118, 70, 102, 255);    // 켠 도전 = 자줏빛 + 체크
        public static readonly Color RolePlumHi = new Color32(156, 100, 138, 255);
        public static readonly Color RolePlumLo = new Color32(74, 40, 64, 255);
        public static readonly Color RolePlumOff = new Color32(232, 214, 214, 255);
        public static readonly Color RolePlumText = new Color32(214, 170, 200, 255);
        public static readonly Color RoleGo = new Color32(190, 84, 56, 255);       // 공연 시작 = 주홍 둥근 큰 버튼(창에 하나)
        public static readonly Color RoleGoHover = new Color32(208, 98, 66, 255);
        public static readonly Color RoleGoHi = new Color32(228, 128, 88, 255);
        public static readonly Color RoleGoLo = new Color32(120, 46, 30, 255);
        public static readonly Color RoleGoRim = new Color32(232, 190, 104, 255);
        public static readonly Color GoBadge = new Color(0.38f, 0.12f, 0.06f, 0.6f);     // 주홍 버튼 안 둥근 키 표: 버튼과 한 덩어리로 보이게 같은 계열의 짙은 색
        public static readonly Color GoHoverGlow = new Color(1f, 0.92f, 0.8f, 0.14f);    // 마우스를 올린 주홍 버튼을 살짝 밝힌다
        public static readonly Color RoleGoShadow = new Color32(16, 12, 10, 255);
        public static readonly Color RoleTeal = new Color32(32, 92, 86, 255);   // 보조 버튼(테두리만) = 청록
        public static readonly Color RoleRange = new Color32(70, 104, 142, 255);   // 고른 구간(연습 칸)
        public static readonly Color RoleSwitchOn = new Color32(84, 128, 78, 255);
        public static readonly Color RoleSwitchOff = new Color32(196, 180, 156, 255);
        /// <summary>난이도 색: 쉬움 초록, 보통 파랑, 어려움 주황, 마스터 보라(BandDifficulty 순서).</summary>
        public static readonly Color[] DifficultyColors =
        {
            new Color32(84, 128, 78, 255), new Color32(70, 104, 142, 255), new Color32(160, 100, 52, 255), new Color32(112, 78, 144, 255),
        };
        /// <summary>종이 위 난이도 단추 색(쉬움 초록, 보통 하늘, 어려움 주황, 마스터 분홍). 어두운 글씨가 읽히는 밝은 색이다.</summary>
        public static readonly Color[] DifficultyPaper =
        {
            new Color32(143, 208, 138, 255), new Color32(125, 184, 236, 255), new Color32(240, 160, 78, 255), new Color32(238, 111, 134, 255),
        };
        public static readonly Color SwitchOn = new Color32(134, 176, 80, 255), SwitchOnEdge = new Color32(77, 111, 37, 255);
        public static readonly Color SwitchOff = new Color32(217, 193, 154, 255), SwitchOffEdge = new Color32(138, 90, 46, 255);
        /// <summary>파트 색: 리듬 주황, 베이스 파랑, 화음 보라, 주선율 금빛, 반짝이 청록(BandPart 순서).</summary>
        public static readonly Color[] PartColors =
        {
            new Color32(198, 120, 70, 255), new Color32(96, 132, 184, 255), new Color32(150, 110, 190, 255), new Color32(214, 172, 88, 255), new Color32(96, 178, 170, 255),
        };
        /// <summary>순위표 1~3위 번호 칸 색: 금·은·동.</summary>
        public static readonly Color[] MedalColors =
        {
            new Color32(242, 202, 112, 255), new Color32(200, 204, 210, 255), new Color32(200, 140, 90, 255),
        };
        /// <summary>랭크 색(C~SSS). 높을수록 금빛.</summary>
        public static Color LevelColor(int level)
        {
            return level <= 3 ? DifficultyColors[0] : level <= 6 ? LevelAmber : level <= 8 ? RoleGo : LevelPlum;
        }
        private static readonly Color LevelAmber = new Color32(158, 104, 34, 255), LevelPlum = new Color32(122, 48, 92, 255);

        public static Color RankColor(int rank)
        {
            switch (rank)
            {
                case 0: return new Color32(112, 106, 98, 255);
                case 1: return new Color32(52, 104, 140, 255);
                case 2: return Good;
                case 3: return new Color32(172, 108, 34, 255);
                case 4: return new Color32(184, 112, 16, 255);
                default: return Accent;
            }
        }

        /// <summary>바탕 밝기에 맞는 글 색: 밝은 칸이면 짙은 갈색, 어두운 칸이면 크림색(작업 규칙 10번: 색 칸 위 글씨).</summary>
        public static Color InkOn(Color fill)
        {
            return fill.r * 0.3f + fill.g * 0.59f + fill.b * 0.11f > 0.5f ? RoleGoldInk : TextOnDark;
        }

        /// <summary>항목 고유색의 연한 종이빛 바탕. 그 위 글은 Deep을 쓴다.</summary>
        public static Color Soft(Color c) { return Color.Lerp(c, NoteFill, 0.76f); }
        /// <summary>항목 고유색을 종이 위에서 읽히게 짙게.</summary>
        public static Color Deep(Color c) { return Color.Lerp(c, Text, 0.68f); }

        /// <summary>색을 흰빛 쪽으로 a만큼(0~1) 섞는다.</summary>
        public static Color Lighten(Color c, float a) { return Color.Lerp(c, new Color(1, 1, 1, c.a), a); }
        /// <summary>색을 검은빛 쪽으로 a만큼(0~1) 섞는다.</summary>
        public static Color Darken(Color c, float a) { return Color.Lerp(c, new Color(0, 0, 0, c.a), a); }

        /// <summary>테 두께(논리 픽셀): 바깥 선 1 + 나무 3 + 안쪽 선 1.</summary>
        public const int FrameThickness = 5;
        /// <summary>이 크기(논리 픽셀) 이상인 창에 나무 액자를 두른다.</summary>
        private const float FrameMinWidth = 260, FrameMinHeight = 120;
        /// <summary>액자가 창 밖으로 나가는 폭, 액자 그림 1배일 때 나무 테 폭(논리 픽셀).</summary>
        private const float FrameOutset = 17, FrameWood = 55;
        /// <summary>판 안쪽 글이 테에서 떨어지는 거리(논리 픽셀).</summary>
        public const int FramePadding = 10;

        // 아이콘 그림 (# = 칠함). 8×8 한 칸, 아이콘 순서는 UiIcon 숫자와 같다.
        private static readonly string[][] IconRows =
        {
            null,
            new[] { "..#.....", "..##....", "..###...", "..####..", "..###...", "..##....", "..#.....", "........" },
            new[] { "...##...", "...##...", "########", "########", "...##...", "...##...", "........", "........" },
            new[] { "#..##..#", ".######.", ".##..##.", "##....##", "##....##", ".##..##.", ".######.", "#..##..#" },
            new[] { "######..", "#....##.", "#.##.##.", "#....##.", "#.##.##.", "#....##.", "######..", "........" },
            new[] { ".#####..", ".#...#..", ".#...#..", ".#..##..", ".#...#..", ".#...#..", "########", "........" },
            new[] { "########", "#......#", "#......#", "#......#", "########", "...##...", ".######.", "........" },
            new[] { "....#...", "...##.#.", "####..#.", "####.#.#", "####..#.", "...##.#.", "....#...", "........" },
            new[] { "........", ".######.", "#.#..#.#", "###.##.#", "#.#..#.#", ".######.", "........", "........" },
            new[] { "#.......", "#####...", "######..", "#####...", "#.......", "#.......", "#.......", "........" },
            new[] { "....###.", "..#####.", ".######.", ".#####..", ".####...", "#.##....", "#.......", "........" },
            new[] { "...#....", "#..#..#.", ".#####..", "##...##.", ".#####..", "#..#..#.", "...#....", "........" },
            new[] { "........", "..###...", ".#####..", "#######.", "########", "........", "........", "........" },
            new[] { ".#..#...", "........", "#.##.#..", ".####...", ".####...", "..##....", "........", "........" },
            new[] { "........", "..####..", ".#....#.", "#..##..#", ".#....#.", "..####..", "........", "........" },
            new[] { "..####..", ".#.##.#.", "#......#", "#..##..#", "#..##..#", ".#.##.#.", "..####..", "........" },
            new[] { "#.......", "##......", "###.....", "####....", "###.....", "##......", "#.......", "........" },
            new[] { "#######.", "#.##..##", "#.##..##", "#......#", "#.####.#", "#.####.#", "########", "........" },
            new[] { "....###.", "....#.#.", "....#...", "....#...", ".###....", "####....", ".##.....", "........" },
            new[] { "..###...", ".##.....", "##......", "##......", "##......", ".##...#.", "..####..", "........" },
            new[] { ".####...", "######..", "......#.", "#.#.#...", ".#.#.#..", "#.#.#...", "........", "........" },
            new[] { "..####..", ".#.##.#.", "#..#...#", "#...#..#", "#..##..#", ".#....#.", "..####..", "........" },
            new[] { ".##.##..", "#######.", "#######.", ".#####..", "..###...", "...#....", "........", "........" },
            new[] { "...#....", "..###...", ".#####..", "#######.", ".#...#..", ".#.#.#..", ".#####..", "........" },
            new[] { "#..##..#", "##.##.##", "#.#..#.#", "#.#..#.#", "#.#..#.#", "##.##.##", "#..##..#", "........" },
            new[] { "..####..", ".#....#.", ".#....#.", "########", "###..###", "###..###", "########", "........" },
            new[] { "........", ".......#", "......##", "#....##.", "##..##..", ".####...", "..##....", "........" },
            new[] { "..####..", ".#....#.", "#......#", "#......#", "#......#", ".#....#.", "..####..", "........" },
            new[] { "...#....", "...#....", "#######.", ".#####..", "..###...", ".##.##..", "#.....#.", "........" },
            new[] { "..####..", ".#....#.", "########", ".#....#.", "..#..#..", "...##...", "........", "........" },
            new[] { "..###...", ".#####..", "##...##.", "##...##.", ".#####..", "..###...", "...#....", "........" },
            new[] { "..###...", ".#...#..", ".....#..", "....#...", "...#....", "........", "...#....", "........" },
            new[] { ".##.##..", "..###...", "###.###.", "###.###.", "........", "###.###.", "###.###.", "........" },
        };

        [NoAutoStaticsCleanup] // 빠른 Play(도메인 다시 읽기 끔): ResetStatics가 Play마다 비운다
        private static Texture2D[] iconTextures;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            iconTextures = null; // 다음에 그릴 때 새로 만든다 (지난 Play의 텍스처를 붙잡지 않게)
        }

        /// <summary>
        /// 칸을 정수 픽셀에 맞춘다. 화면 배율이 소수(1440p 2.67배 등)라 칸·선이 반 픽셀에 걸리면 번져 흐리게 보이고,
        /// 글이 반 픽셀에 놓이면 픽셀 글꼴 획이 뭉개진다(사용자 "해상도마다 글이 깨지지 않게"). 끝점을 반올림해 이웃 칸과 틈이 안 생긴다.
        /// </summary>
        public static Rect Snapped(Rect r)
        {
            float x = r.x, y = r.y, w = r.width, h = r.height;
            BrambleSong.Logic.ViewFit.Snap(ref x, ref y, ref w, ref h);
            return new Rect(x, y, w, h);
        }

        public static void Fill(Rect r, Color c)
        {
            r = Snapped(r);
            if (r.width <= 0 || r.height <= 0) return;
            var old = GUI.color;
            GUI.color = c;
            GUI.DrawTexture(r, Texture2D.whiteTexture);
            GUI.color = old;
        }

        /// <summary>새것을 알리는 "NEW" 표(주홍 칸 + 흰 글씨). 곡 고르기 창(GladeGui.NewTag)과 도감·결과 창이 같은 모습이 되게 색을 여기 한 곳에서 정한다.</summary>
        public static void NewTag(Rect r, string text, GUIStyle style)
        {
            Fill(r, RoleGo);
            Label(r, text, style, Color.white);
        }

        /// <summary>모서리가 둥근 칸. radius는 화면 픽셀.</summary>
        public static void Round(Rect r, float radius, Color c)
        {
            RoundPicture(r, radius, Texture2D.whiteTexture, c);
        }

        /// <summary>모서리가 둥근 테두리 선. thick은 화면 픽셀.</summary>
        public static void RoundLine(Rect r, float radius, float thick, Color c)
        {
            if (Event.current.type != EventType.Repaint) return;
            GUI.DrawTexture(Snapped(r), Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0f, c, thick, radius);
        }

        /// <summary>모서리가 둥근 그림. 비율을 지키고 넘치는 쪽을 자른다. 그림이 없으면(읽는 중) 아무것도 그리지 않는다.</summary>
        public static void RoundPicture(Rect r, float radius, Texture tex, Color tint)
        {
            if (tex == null || Event.current.type != EventType.Repaint) return;
            GUI.DrawTexture(Snapped(r), tex, ScaleMode.ScaleAndCrop, true, 0f, tint, 0f, radius);
        }

        /// <summary>
        /// 나무 테 판. r은 화면 픽셀, px는 논리 1픽셀이 화면 몇 픽셀인지(UI 배율).
        /// 바깥 어두운 선 → 나무 3px(왼쪽 위 밝게, 오른쪽 아래 어둡게: 빛은 왼쪽 위에서, 작업 규칙 10번) → 안쪽 선 → 판. 모서리는 깎고 못을 박는다.
        /// </summary>
        public static void Frame(Rect r, float px, Color fill)
        {
            // 큰 창은 나무 액자, 작은 칸은 종이 쪽지. 액자는 무늬가 커서 작은 칸에 두르면 글 자리가 안 남는다.
            bool big = r.width >= FrameMinWidth * px && r.height >= FrameMinHeight * px;
            if (big && UiParts.Texture(UiPart.Frame) != null)
            {
                float outset = UiPartTable.FrameOutset(r.x, r.y, r.xMax, r.yMax, Screen.width, Screen.height, FrameOutset * px);
                // 액자 나무 테의 안쪽 끝이 창 안으로 FrameThickness만큼만 들어오게 굵기를 맞춘다(창 글 자리를 가리지 않게).
                float thickness = (outset / px + FrameThickness) / FrameWood;
                var o = new Rect(r.x - outset, r.y - outset, r.width + 2 * outset, r.height + 2 * outset);
                Fill(new Rect(r.x + px, r.y + px, r.width - 2 * px, r.height - 2 * px), fill);
                UiParts.Draw(UiPart.Frame, o, px, thickness);
                return;
            }
            if (UiParts.Draw(UiPart.Note, r, px, 1f, Mathf.Max(fill.a, 0.94f))) return;
            CodeFrame(r, px, fill);
        }

        /// <summary>그림 부품이 없을 때 쓰는 코드로 그린 나무 테 판.</summary>
        private static void CodeFrame(Rect r, float px, Color fill)
        {
            float x = r.x, y = r.y, w = r.width, h = r.height;
            Fill(new Rect(x + px, y, w - 2 * px, h), Outline);
            Fill(new Rect(x, y + px, w, h - 2 * px), Outline);
            Fill(new Rect(x + px, y + px, w - 2 * px, h - 2 * px), Wood);
            Fill(new Rect(x + 2 * px, y + px, w - 4 * px, px), WoodLight);
            Fill(new Rect(x + px, y + 2 * px, px, h - 4 * px), WoodLight);
            Fill(new Rect(x + 2 * px, y + h - 2 * px, w - 4 * px, px), WoodDark);
            Fill(new Rect(x + w - 2 * px, y + 2 * px, px, h - 4 * px), WoodDark);
            Fill(new Rect(x + 4 * px, y + 4 * px, w - 8 * px, h - 8 * px), Outline);
            Fill(new Rect(x + 5 * px, y + 5 * px, w - 10 * px, h - 10 * px), fill);
            Fill(new Rect(x + 6 * px, y + 5 * px, w - 12 * px, px), new Color(1f, 1f, 1f, 0.07f)); // 판 윗가장자리 살짝 밝게
            Fill(new Rect(x + px, y + px, 2 * px, 2 * px), Rivet);
            Fill(new Rect(x + w - 3 * px, y + px, 2 * px, 2 * px), Rivet);
            Fill(new Rect(x + px, y + h - 3 * px, 2 * px, 2 * px), Rivet);
            Fill(new Rect(x + w - 3 * px, y + h - 3 * px, 2 * px, 2 * px), Rivet);
        }

        public static void Frame(Rect r, float px) { Frame(r, px, PanelFill); }

        /// <summary>얇은 테(바깥 선 1 + 나무 1). 한 줄짜리 작은 칸(말풍선, 알림 줄)은 두꺼운 테가 글을 가려서 이걸 쓴다.</summary>
        public static void ThinFrame(Rect r, float px, Color fill)
        {
            // 고른 카드(Selected)는 금빛 종이, 나머지는 보통 종이.
            if (UiParts.Draw(fill == Selected ? UiPart.NoteOn : UiPart.Note, r, px, 0.6f)) return;
            Fill(new Rect(r.x + px, r.y, r.width - 2 * px, r.height), Outline);
            Fill(new Rect(r.x, r.y + px, r.width, r.height - 2 * px), Outline);
            Fill(new Rect(r.x + px, r.y + px, r.width - 2 * px, r.height - 2 * px), Wood);
            Fill(new Rect(r.x + 2 * px, r.y + px, r.width - 4 * px, px), WoodLight);
            Fill(new Rect(r.x + 2 * px, r.y + 2 * px, r.width - 4 * px, r.height - 4 * px), fill);
        }

        /// <summary>
        /// 머리 위 알림 말풍선 판: 모서리를 깎은 크림 판 + 2px 테(edge 색). 판 자리는 HudZones에 적는다.
        /// </summary>
        public static void NoticeBubble(Rect r, float px, Color edge)
        {
            HudZones.Mark(r);
            float e = 2 * px;
            // 테: 모서리 한 칸씩 깎아 둥글게 보이게
            Fill(new Rect(r.x + px, r.y, r.width - 2 * px, r.height), edge);
            Fill(new Rect(r.x, r.y + px, r.width, r.height - 2 * px), edge);
            Fill(new Rect(r.x + e, r.y + e, r.width - 2 * e, r.height - 2 * e), NoticeFill);
            Fill(new Rect(r.x + e + px, r.y + e - px, r.width - 2 * e - 2 * px, px), NoticeFill);
            Fill(new Rect(r.x + e + px, r.yMax - e, r.width - 2 * e - 2 * px, px), NoticeFill);
        }

        /// <summary>말풍선 꼬리(가운데 x = tx). below면 판 위쪽(판이 물건 아래에 있음), 아니면 판 아래쪽으로 내민다.</summary>
        public static void NoticeTail(Rect r, float tx, bool below, float px, Color edge)
        {
            for (int k = 0; k < 3; k++)
            {
                float w = (6 - 2 * k) * px;
                float ty = below ? r.y - (k + 1) * px : r.yMax + k * px;
                Fill(new Rect(tx - w / 2 - px, ty, w + 2 * px, px), edge);
                if (w > 0) Fill(new Rect(tx - w / 2, ty, w, px), NoticeFill);
            }
            // 판 테와 꼬리가 만나는 자리는 판 색으로 이어 붙인다(꼬리가 판에 붙어 보이게)
            Fill(new Rect(tx - 3 * px, below ? r.y : r.yMax - 2 * px, 6 * px, 2 * px), NoticeFill);
        }

        // 퀘스트가 생긴 이웃 표시: 금빛 판 + 나무색 테 + 진한 느낌표(밝은 칸에는 어두운 글씨, 작업 규칙 10번).
        public static readonly Color QuestFill = new Color32(255, 217, 138, 255);
        public static readonly Color QuestEdge = new Color32(122, 82, 56, 255);
        public static readonly Color QuestInk = new Color32(74, 52, 38, 255);

        /// <summary>느낌표가 든 금빛 말풍선(판 r, 아래로 tail 높이의 꼬리). 글꼴 대신 칸으로 그려 언어·글꼴이 바뀌어도 모양이 같다.</summary>
        public static void QuestBubble(Rect r, int tail, float px)
        {
            HudZones.Mark(r);
            float cx = r.center.x;
            QuestPlate(r, px, QuestEdge);
            for (int k = 0; k < tail; k += 2) Fill(new Rect(cx - (tail - k) * px, r.yMax + k * px, 2 * (tail - k) * px, 2 * px), QuestEdge);
            QuestPlate(new Rect(r.x + 2 * px, r.y + 2 * px, r.width - 4 * px, r.height - 4 * px), px, QuestFill);
            // 꼬리 속: 판 아래 테를 지우고 이어 붙인다(꼬리가 판에 붙어 보이게).
            for (int k = -2; k < tail - 4; k += 2) Fill(new Rect(cx - (tail - 4 - k) * px, r.yMax + k * px, 2 * (tail - 4 - k) * px, 2 * px), QuestFill);
            // 느낌표: 위가 넓고 아래가 좁은 막대 + 점
            Fill(new Rect(cx - 3 * px, r.y + 6 * px, 6 * px, 6 * px), QuestInk);
            Fill(new Rect(cx - 2 * px, r.y + 12 * px, 4 * px, 5 * px), QuestInk);
            Fill(new Rect(cx - 2 * px, r.y + 20 * px, 4 * px, 4 * px), QuestInk);
        }

        // 모서리를 세 칸 깎은 판
        private static void QuestPlate(Rect r, float px, Color c)
        {
            Fill(new Rect(r.x + 3 * px, r.y, r.width - 6 * px, r.height), c);
            Fill(new Rect(r.x + px, r.y + px, r.width - 2 * px, r.height - 2 * px), c);
            Fill(new Rect(r.x, r.y + 3 * px, r.width, r.height - 6 * px), c);
        }

        /// <summary>이 높이(논리 픽셀)보다 낮은 칸은 얇은 테를 쓴다.</summary>
        public const int ThinFrameBelow = 34;

        /// <summary>판 안의 칸(어두운 바탕 + 선). title이 있으면 왼쪽 위 테두리에 걸쳐 작은 금색 제목을 단다.</summary>
        public static void Section(Rect r, float px, string title, GUIStyle titleStyle)
        {
            HudZones.Mark(r); // 판 자리를 적어 겹침을 잡는다(판 안의 칸은 겹침으로 치지 않는다)
            Fill(r, SectionFill);
            Fill(new Rect(r.x, r.y, r.width, px), Line);
            Fill(new Rect(r.x, r.yMax - px, r.width, px), Line);
            Fill(new Rect(r.x, r.y, px, r.height), Line);
            Fill(new Rect(r.xMax - px, r.y, px, r.height), Line);
            if (string.IsNullOrEmpty(title) || titleStyle == null) return;
            float tw = Hud.TextWidth(title, titleStyle);
            float th = 14 * px;
            var tr = new Rect(r.x + 8 * px, r.y - th / 2, tw + 12 * px, th);
            Fill(tr, PanelFill);
            HudZones.BeginAllowEdge(); // 칸 제목은 일부러 윗테에 걸쳐 그린다
            Label(new Rect(tr.x + 6 * px, tr.y, tw + 2, th), title, titleStyle, Accent);
            HudZones.EndAllowEdge();
        }

        /// <summary>고른 줄: 밝은 바탕 + 왼쪽 금색 막대 3px. 색만이 아니라 막대 모양으로도 구분된다.</summary>
        public static void SelectBar(Rect r, float px)
        {
            if (UiParts.Draw(UiPart.NoteOn, r, px, 0.6f))
            {
                Fill(new Rect(r.x + 3 * px, r.y + 4 * px, 3 * px, r.height - 8 * px), Accent);
                return;
            }
            Fill(r, Selected);
            Fill(new Rect(r.x, r.y, 3 * px, r.height), Accent);
        }

        /// <summary>
        /// 나무 단추. 칸이 낮으면 모서리도 같이 줄어 알약 모양이 된다. 글 색은 부르는 쪽이 정한다(나무·금빛은 어두운 글, 주홍은 밝은 글).
        /// 그림이 없으면 false.
        /// </summary>
        public static bool Plank(Rect r, float px, UiPart look) { return UiParts.Draw(look, r, px); }

        /// <summary>두루마리 창(편지·소식처럼 위에서 아래로 읽는 글). 말린 막대가 창 위아래로 조금 나간다.</summary>
        public static void ScrollFrame(Rect r, float px)
        {
            var o = new Rect(r.x - 20 * px, r.y - 26 * px, r.width + 40 * px, r.height + 50 * px);
            if (UiParts.Draw(UiPart.Scroll, o, px)) return;
            Frame(r, px, PanelFill);
        }

        /// <summary>
        /// 그림이 꽉 차는 나무 액자. 액자 그림은 가운데가 종이로 차 있어서 액자를 먼저 그리고, 돌려받은 안쪽 칸에 그림을 그린다.
        /// </summary>
        public static Rect PictureFrame(Rect r, float px)
        {
            float outset = FrameOutset * px, t = FrameThickness * px;
            // Frame은 좁은 칸에 액자 대신 종이를 두르지만, 그림 액자는 글이 없어 좁아도 나무 액자를 쓴다.
            if (!UiParts.Draw(UiPart.Frame, new Rect(r.x - outset, r.y - outset, r.width + 2 * outset, r.height + 2 * outset), px, (FrameOutset + FrameThickness) / FrameWood))
                CodeFrame(r, px, SectionFill);
            // 액자 그림의 아래 나무가 위보다 얇다: 같은 두께로 비우면 그림 아래로 흰 종이 띠가 보인다.
            return Snapped(new Rect(r.x + t, r.y + t, r.width - 2 * t, r.height - t + px));
        }

        /// <summary>큰 그림 위에 얹는 작은 종이 사진 칸.</summary>
        public static void PictureNote(Rect r, float px)
        {
            if (UiParts.Draw(UiPart.Note, r, px, 0.6f)) return;
            ThinFrame(r, px, PanelFill);
        }

        /// <summary>큰 그림 인물의 발밑 그림자(바깥으로 갈수록 옅은 납작한 타원 세 겹). at은 발 가운데.</summary>
        public static void FootShadow(Vector2 at, float width)
        {
            for (int i = 0; i < 3; i++)
            {
                float w = width * (1f - i * 0.22f), h = w * 0.13f;
                Round(new Rect(at.x - w / 2, at.y - h / 2, w, h), h / 2, FootShade);
            }
        }
        private static readonly Color FootShade = new Color(0.12f, 0.16f, 0.06f, 0.2f);

        /// <summary>안내 칸(i 아이콘 + 흐린 글).</summary>
        public static void NoteBox(Rect r, float px)
        {
            Fill(r, NoteFill);
            Icon(new Rect(r.x + 6 * px, r.y + (r.height - 8 * px) / 2, 8 * px, 8 * px), UiIcon.Info, Accent);
        }

        /// <summary>"라비의 경계" 막대 색: 낮으면 노랑, 찰수록 빨강(서식지 HUD와 도움말 그림이 같은 색을 쓴다).</summary>
        public static Color AlertBarColor(float value01)
        {
            return Color.Lerp(new Color(0.95f, 0.8f, 0.3f), new Color(0.9f, 0.3f, 0.25f), value01);
        }

        /// <summary>칸 막대(0~1). 칸을 나눠 몇 칸 찼는지 한눈에 보인다.</summary>
        public static void SegmentBar(Rect r, float px, float value, int segments, Color fill)
        {
            if (segments < 1) segments = 1;
            float gap = 2 * px;
            float sw = (r.width - gap * (segments - 1)) / segments;
            int lit = Mathf.Clamp(Mathf.RoundToInt(Mathf.Clamp01(value) * segments), 0, segments);
            if (lit == 0 && value > 0f) lit = 1; // 조금이라도 차면 한 칸은 보인다
            for (int i = 0; i < segments; i++)
            {
                var sr = new Rect(Mathf.Round(r.x + i * (sw + gap)), r.y, Mathf.Round(sw), r.height);
                Fill(sr, Outline);
                Fill(new Rect(sr.x + px, sr.y + px, sr.width - 2 * px, sr.height - 2 * px), i < lit ? fill : BarEmpty);
            }
        }

        /// <summary>키 판(밝은 면 + 아래 그림자 + 바깥 선). 글은 부르는 쪽이 그린다.</summary>
        public static void KeyFaceRect(Rect r, float px, bool hover)
        {
            if (UiParts.Draw(UiPart.Key, new Rect(r.x - px, r.y - px, r.width + 2 * px, r.height + 2 * px), px))
            {
                if (hover) Fill(new Rect(r.x + 2 * px, r.y + 2 * px, r.width - 4 * px, r.height - 5 * px), new Color(1f, 1f, 1f, 0.45f));
                return;
            }
            Fill(new Rect(r.x - px, r.y - px, r.width + 2 * px, r.height + 2 * px), Outline);
            Fill(r, KeyShade);
            Fill(new Rect(r.x, r.y, r.width, r.height - 2 * px), hover ? KeyFaceHover : KeyFace);
        }

        /// <summary>
        /// 키 안내(키 판 + 짧은 글)가 판 밖(세계·어두운 막 위)에 놓일 때 뒤에 까는 작은 종이. 판 안이면 아무것도 안 그린다.
        /// 글이 어두운 색이라 바탕이 없으면 밤 화면·막 위에서 안 보인다.
        /// </summary>
        public static void HintPlate(Rect r, float px)
        {
            if (Event.current == null || Event.current.type != EventType.Repaint || HudZones.OnPanel(r)) return;
            ThinFrame(new Rect(r.x - 5 * px, r.y - 3 * px, r.width + 10 * px, r.height + 5 * px), px, StripFill);
        }

        /// <summary>화면 아래 조작 안내 띠(어두운 바탕 + 위쪽 나무색 선).</summary>
        public static void Strip(Rect r, float px)
        {
            // 키 안내 띠도 판 자리로 적는다(HudZones). 안 적으면 띠에 가린 창·안내가 "화면겹침"으로 안 잡혀
            // 사용자가 사진으로 알려 줄 때까지 몰랐다(타이틀 "새로 시작" 경고가 띠에 가린 PR 394). 떠 있는 안내도 이제 띠를 비킨다.
            HudZones.Mark(r);
            Fill(r, StripFill);
            Fill(new Rect(r.x, r.y, r.width, px), WoodDark);
        }

        /// <summary>8×8 아이콘을 r 크기로(정수배로 맞춰) 그린다. col로 색을 입힌다.</summary>
        public static void Icon(Rect r, UiIcon icon, Color col)
        {
            if (icon == UiIcon.None || Event.current.type != EventType.Repaint) return;
            var tex = IconTexture(icon);
            if (tex == null) return;
            // 소수 배율(1440p 등)에서 8칸 그림을 21.3픽셀로 늘리면 칸마다 굵기가 달라 깨져 보인다.
            // 텍스처 칸의 정수배 중 칸에 들어가는 가장 큰 크기로 가운데에 그린다.
            float k = Mathf.Max(1f, Mathf.Floor(Mathf.Min(r.width / tex.width, r.height / tex.height) + 0.001f));
            float w = tex.width * k, h = tex.height * k;
            var dr = new Rect(Mathf.Round(r.x + (r.width - w) / 2), Mathf.Round(r.y + (r.height - h) / 2), w, h);
            var old = GUI.color;
            GUI.color = col;
            GUI.DrawTexture(dr, tex);
            GUI.color = old;
        }

        private static Texture2D IconTexture(UiIcon icon)
        {
            int i = (int)icon;
            if (i <= 0 || i >= IconRows.Length) return null;
            if (iconTextures == null) iconTextures = new Texture2D[IconRows.Length];
            if (iconTextures[i] != null) return iconTextures[i];
            // 한 번만 만든다. 흰색으로 그려 두고 그릴 때 GUI.color로 색을 입힌다.
            var rows = IconRows[i];
            var tex = new Texture2D(8, 8, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontSave };
            var px = new Color32[64];
            for (int y = 0; y < 8; y++)
                for (int x = 0; x < 8; x++)
                    px[(7 - y) * 8 + x] = rows[y][x] == '#' ? new Color32(255, 255, 255, 255) : new Color32(0, 0, 0, 0); // 텍스처는 아래 줄부터
            tex.SetPixels32(px);
            tex.Apply(false, true);
            iconTextures[i] = tex;
            return tex;
        }

        /// <summary>글만 그린다(마우스를 올려도 색이 바뀌지 않게 Repaint 때 style.Draw).</summary>
        public static void Label(Rect r, string text, GUIStyle style, Color color)
        {
            if (Event.current.type != EventType.Repaint) return;
            var old = style.normal.textColor;
            style.normal.textColor = color;
            r = Snapped(r);
            style.Draw(r, Hud.Content(TextWrap.For(text, style, r.width)), false, false, false, false); // 줄바꿈 글은 미리 나눈다
            style.normal.textColor = old;
            HudZones.CheckText(r, text, style); // 테스터 버전: 창 밖으로 나간 글을 일지에 적는다
        }

        /// <summary>글 둘레에 어두운 선을 둘러 그린다(밝은 배경 위 제목이 묻히지 않게). 8방향 1픽셀.</summary>
        public static void OutlinedLabel(Rect r, string text, GUIStyle style, Color color, float px)
        {
            // 테 그림자 8장은 칸 넘침 검사에서 뺀다: 본 글보다 2px씩 비켜 그려서, 칸 끝에 맞춘 글도 "칸넘침"으로 잘못 적혔다
            // (12-17 일지: 테이밍 게이지 "편안함"·"0%", 결과 리본 "길들였어요!"가 판 밖 5px로 수백 줄). 본 글 한 장만 검사한다.
            // 밝은 글은 어두운 테, 어두운 글은 크림 테: 글과 테가 같은 밝기면 글이 뭉개진다.
            var edge = InkOn(color) == TextOnDark ? TextOnDark : Outline;
            HudZones.BeginAllowEdge();
            for (int dy = -1; dy <= 1; dy++)
                for (int dx = -1; dx <= 1; dx++)
                    if (dx != 0 || dy != 0) Label(new Rect(r.x + dx * 2 * px, r.y + dy * 2 * px, r.width, r.height), text, style, edge);
            HudZones.EndAllowEdge();
            Label(r, text, style, color);
        }
    }
}
