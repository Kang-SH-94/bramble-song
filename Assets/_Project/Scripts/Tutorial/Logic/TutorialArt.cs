// 역할: 튜토리얼 설명 카드(도움말) 위에 그리는 작은 장면 그림 표. 카드 글 키마다 땅 무늬 + 게임 안 그림(목동·라비·덤불·건물)을 어디에 놓을지 적는다.
// 붙이는 곳: 없음 (엔진 없는 표). TutorialCardScreen이 읽어 그린다. 검사: TutorialArtTests(모든 카드에 그림이 있다, 키가 그림 원본에 있다, 칸 안에 들어간다).
// 왜 게임 안 그림을 그대로 쓰나: 카드에서 본 모양(흔들리는 덤불, 확성기 기둥, 노래하는 돌)을 서식지에서 바로 알아보게 하려고. 새 그림 파일·용량이 늘지 않는다.
// 좌표: 설계 픽셀(480×270 기준). 장면 높이 DesignHeight, 가로는 카드 너비에 따라 달라서 X는 0~1 비율, Y는 칸 아래에서 발밑까지 높이.
// 앞뒤: 탑뷰라 Y가 큰(먼) 것을 먼저 그린다 → 표에서 Y 큰 순서로 적는다(테스트가 지킨다). Overlay(음표·하트·반짝임)는 맨 뒤에 덮는다.
using System.Collections.Generic;
using Unity.Scripting.LifecycleManagement;

namespace BrambleSong.Logic
{
    /// <summary>장면 한 겹: 그림 키(Frames가 0이면 그 키 하나, 아니면 키.0~키.(Frames-1)을 Fps로 돌림).</summary>
    public struct TutorialArtLayer
    {
        public string Key;
        public int Frames;
        public float X;      // 칸 가로 비율(0~1), 그림 기준점(발밑)이 놓일 자리
        public int Y;        // 칸 아래에서 기준점까지 높이(설계 픽셀)
        public float Fps;
        public bool Flip;    // 그림은 오른쪽을 본다. true면 왼쪽을 보게 뒤집는다
        public string Shadow; // 발밑 그림자 크기(s·m·l), 없으면 null (땅에 붙어 보이게, 작업 규칙 10번)
        public bool Overlay;

        public string FrameKey(int index)
        {
            return Frames <= 0 ? Key : Key + "." + index;
        }

        public int FrameCount { get { return Frames <= 0 ? 1 : Frames; } }

        /// <summary>테두리 밖으로 잘려도 되는 겹(가장자리 나무: 장면 틀 역할).</summary>
        public bool MayCrop { get { return Key.EndsWith(".tree"); } }
    }

    /// <summary>
    /// 장면 위에 덧그리는 게임 화면 표시(글 대신 그림으로 보여 주려고, 사용자 요청 "글자수는 줄이고 그림으로").
    /// 저장·Inspector에 들어가지 않지만 규칙대로 끝에만 더하고 숫자를 적는다.
    /// </summary>
    public enum TutorialArtWidget
    {
        None = 0,
        AlertBar = 1,    // 서식지 오른쪽 위 "라비의 경계" 막대(장면 오른쪽 위에, 차오르는 모습)
        StreakSlots = 2, // 숨은 덤불 위 이어 분 토막 칸(하나씩 차는 모습)
        BossMorale = 3,  // 보스전 "기세" 칸(실제 화면처럼 장면 왼쪽 위에, 하나씩 꺾이는 모습)
        DuetGauge = 4,   // 보스전 "동료 합주" 게이지(장면 왼쪽 위에, 차오른 뒤 금빛으로 "지금"을 알리는 모습)
        CallHold = 5,    // 부르기: 덤불 위 "[키] 누르고 있으면 다가와요" 칸
        CallStop = 6,    // 부르기: 느낌표와 "손을 떼요" 칸
        CallLikes = 7,   // 부르기: "좋아하는 소리" 칸
        CallTrait = 8,   // 부르기: 성격과 맞는 가락 칸
        LevelChip = 9,   // 목동 레벨 칸(장면 왼쪽 위에, 경험치 막대가 차오르는 모습)
        SongEnergy = 10, // 목장 "노래 기운" 막대(장면 오른쪽 위에, 연주에 차오르는 모습)
        TodaySong = 11,  // 지도 위쪽 "오늘의 노래" 칸(장면 왼쪽 위에, 지도에서 바로 알아보게)
        Welcome = 13,    // 지도 안내 줄의 "마중 자리" 칸(장면 왼쪽 위에, 지도에서 바로 알아보게)
        Outing = 14,     // 지도 안내 줄의 "나들이 채비" 칸(장면 왼쪽 위에)
        FogMarks = 12,   // 보스전 안개 장막: 부름 방울의 키가 보였다가 칠 때 "?"로 가려지는 모습
    }

    public sealed class TutorialArtScene
    {
        public string Ground;            // 깔아 까는 땅 무늬 키
        public TutorialArtLayer[] Layers;
        public TutorialArtWidget Widget;
        public float WidgetX;            // 표시 가운데의 가로 비율(StreakSlots·Call…만 씀, AlertBar는 오른쪽 위 고정)
        public int WidgetY;              // 칸 아래에서 표시 아래 끝까지 높이(설계 픽셀, StreakSlots·Call…만 씀)
    }

    public static class TutorialArt
    {
        /// <summary>장면 높이(설계 픽셀). 화면(논리)에서는 두 배(128)로 보인다. 가장 큰 건물(약 45)이 들어가는 높이.</summary>
        public const int DesignHeight = 64;
        /// <summary>표를 맞춘 기준 가로(설계 픽셀) = 카드 최대 너비 560 - 양옆 여백 48의 절반.</summary>
        public const int ReferenceWidth = 256;

        [NoAutoStaticsCleanup] // 한 번 만들면 바뀌지 않는 표라 빠른 Play(도메인 다시 읽기 끔)에서 남아도 된다
        private static readonly Dictionary<string, TutorialArtScene> table = Build();

        /// <summary>카드 글 키의 장면. 없으면 null (그림 없이 글만 보인다).</summary>
        public static TutorialArtScene For(string textKey)
        {
            TutorialArtScene s;
            if (textKey == null) return null;
            if (table.TryGetValue(textKey, out s)) return s;
            // 나눈 장("카드.p2")에 따로 장면이 없으면 카드 첫 장 장면을 그대로 쓴다(장마다 그림을 새로 그리지 않아도 되게).
            int dot = textKey.LastIndexOf(".p", System.StringComparison.Ordinal);
            if (dot > 0 && table.TryGetValue(textKey.Substring(0, dot), out s)) return s;
            return null;
        }

        public static IEnumerable<string> Keys { get { return table.Keys; } }

        private static TutorialArtLayer L(string key, int frames, float x, int y, float fps, bool flip, string shadow, bool overlay)
        {
            return new TutorialArtLayer { Key = key, Frames = frames, X = x, Y = y, Fps = fps, Flip = flip, Shadow = shadow, Overlay = overlay };
        }

        private static void Add(Dictionary<string, TutorialArtScene> map, string textKey, string ground, params TutorialArtLayer[] layers)
        {
            map[textKey] = new TutorialArtScene { Ground = ground, Layers = layers };
        }

        private static void AddWithWidget(Dictionary<string, TutorialArtScene> map, string textKey, string ground,
            TutorialArtWidget widget, float widgetX, int widgetY, params TutorialArtLayer[] layers)
        {
            map[textKey] = new TutorialArtScene { Ground = ground, Layers = layers, Widget = widget, WidgetX = widgetX, WidgetY = widgetY };
        }

        private static Dictionary<string, TutorialArtScene> Build()
        {
            var map = new Dictionary<string, TutorialArtScene>();
            Add(map, "tutorial.welcome", "habitat.glade.ground",
                L("habitat.glade.grass", 0, 0.93f, 44, 0f, false, null, false),
                L("habitat.glade.tree", 0, 0.97f, 40, 0f, false, null, false),
                L("habitat.glade.flowers", 0, 0.40f, 40, 0f, false, null, false),
                L("habitat.glade.grass", 0, 0.16f, 34, 0f, false, null, false),
                L("habitat.glade.tree", 0, 0.07f, 34, 0f, false, null, false),
                L("habitat.glade.flowers", 0, 0.13f, 26, 0f, false, null, false),
                L("habitat.glade.bush.rustle", 2, 0.66f, 16, 4f, false, null, false),
                L("habitat.glade.grass", 0, 0.76f, 12, 0f, false, null, false),
                L("monster.fox.idle", 2, 0.84f, 8, 2f, true, "m", false),
                L("player.act.flute", 2, 0.26f, 6, 3f, false, "s", false),
                L("fx.motion.note.loop", 3, 0.44f, 34, 3f, false, null, true),
                L("fx.motion.note.loop", 3, 0.53f, 44, 3f, false, null, true),
                L("fx.heart.loop", 2, 0.84f, 42, 3f, false, null, true));
            Add(map, "tutorial.once.fierce", "habitat.cave.ground",
                L("habitat.cave.rock", 0, 0.40f, 48, 0f, false, null, false),
                L("habitat.cave.rock", 0, 0.06f, 42, 0f, false, null, false),
                L("habitat.cave.tree", 0, 0.96f, 40, 0f, false, null, false),
                L("habitat.cave.grass", 0, 0.14f, 36, 0f, false, null, false),
                L("monster.panther.attack", 2, 0.78f, 10, 3f, true, "l", false),
                L("monster.fox.idle", 2, 0.52f, 8, 2f, false, "m", false),
                L("player.act.cheer", 2, 0.18f, 6, 3f, false, "s", false),
                L("habitat.cave.grass", 0, 0.90f, 4, 0f, false, null, false),
                L("fx.motion.spark.loop", 3, 0.65f, 24, 3f, false, null, true),
                L("fx.motion.note.loop", 3, 0.27f, 40, 3f, false, null, true));
            Add(map, "tutorial.once.calm_failed", "habitat.glade.ground",
                L("habitat.glade.tree", 0, 0.95f, 40, 0f, false, null, false),
                L("habitat.glade.tree", 0, 0.04f, 38, 0f, false, null, false),
                L("habitat.glade.flowers", 0, 0.58f, 30, 0f, false, null, false),
                L("habitat.glade.grass", 0, 0.88f, 28, 0f, false, null, false),
                L("habitat.glade.grass", 0, 0.40f, 22, 0f, false, null, false),
                L("habitat.glade.bush", 0, 0.48f, 18, 0f, false, null, false),
                L("monster.fox.walk", 4, 0.80f, 10, 6f, false, "m", false),
                L("player.idle", 2, 0.18f, 6, 2f, false, "s", false),
                L("fx.motion.dust.loop", 3, 0.66f, 12, 3f, false, null, true));
            // 흔적: 목동이 덤불 곁에서 살피고, 덤불에 반짝임(흔적)이 붙은 장면
            Add(map, "tutorial.once.trace", "habitat.glade.ground",
                L("habitat.glade.tree", 0, 0.95f, 40, 0f, false, null, false),
                L("habitat.glade.tree", 0, 0.04f, 38, 0f, false, null, false),
                L("habitat.glade.grass", 0, 0.80f, 28, 0f, false, null, false),
                L("habitat.glade.flowers", 0, 0.30f, 26, 0f, false, null, false),
                L("habitat.glade.bush", 0, 0.58f, 14, 0f, false, null, false),
                L("player.idle", 2, 0.40f, 6, 2f, false, "s", false),
                L("fx.motion.spark.loop", 3, 0.58f, 30, 3f, false, null, true));
            // 시간: 목동이 길을 걸어 다음 구역으로 가는 장면(구역을 옮기면 시간대가 흐른다)
            Add(map, "tutorial.once.time", "habitat.glade.ground",
                L("habitat.glade.tree", 0, 0.96f, 42, 0f, false, null, false),
                L("habitat.glade.tree", 0, 0.05f, 40, 0f, false, null, false),
                L("habitat.glade.grass", 0, 0.70f, 30, 0f, false, null, false),
                L("habitat.glade.flowers", 0, 0.22f, 24, 0f, false, null, false),
                L("habitat.glade.grass", 0, 0.86f, 12, 0f, false, null, false),
                L("player.walk", 4, 0.50f, 6, 6f, false, "s", false));
            Add(map, "tutorial.once.village", "village.ground",
                L("village.grass", 0, 0.03f, 30, 0f, false, null, false),
                L("building.ranch.lv1", 0, 0.56f, 18, 0f, false, null, false),
                L("building.workshop.lv1", 0, 0.20f, 16, 0f, false, null, false),
                L("building.nursery.lv1", 0, 0.85f, 16, 0f, false, null, false),
                L("village.flower", 0, 0.40f, 10, 0f, false, null, false),
                L("village.flower", 0, 0.36f, 6, 0f, false, null, false),
                L("village.flower", 0, 0.97f, 6, 0f, false, null, false),
                L("village.grass", 0, 0.70f, 4, 0f, false, null, false),
                L("player.walk", 4, 0.48f, 2, 6f, false, "s", false));
            Add(map, "tutorial.once.herd", "habitat.spring.ground",
                L("habitat.spring.tree", 0, 0.03f, 40, 0f, false, null, false),
                L("habitat.spring.flowers", 0, 0.30f, 40, 0f, false, null, false),
                L("habitat.spring.reed", 0, 0.95f, 36, 0f, false, null, false),
                L("monster.deer.walk", 4, 0.86f, 20, 6f, false, "m", false),
                L("monster.deer.walk", 4, 0.58f, 16, 6f, false, "m", false),
                L("habitat.spring.grass", 0, 0.40f, 10, 0f, false, null, false),
                L("habitat.spring.grass", 0, 0.97f, 8, 0f, false, null, false),
                L("monster.deer.walk", 4, 0.74f, 6, 6f, false, "m", false),
                L("player.walk", 4, 0.16f, 6, 6f, false, "s", false),
                L("fx.motion.note.loop", 3, 0.30f, 36, 3f, false, null, true));
            Add(map, "tutorial.once.song", "habitat.glade.ground",
                L("habitat.glade.tree", 0, 0.96f, 42, 0f, false, null, false),
                L("habitat.glade.grass", 0, 0.08f, 40, 0f, false, null, false),
                L("habitat.glade.flowers", 0, 0.88f, 40, 0f, false, null, false),
                L("habitat.glade.flowers", 0, 0.12f, 30, 0f, false, null, false),
                L("habitat.glade.rock", 0, 0.78f, 22, 0f, false, null, false),
                L("event.stone", 0, 0.66f, 14, 0f, false, "m", false),
                L("habitat.glade.grass", 0, 0.74f, 12, 0f, false, null, false),
                L("player.act.flute", 2, 0.28f, 6, 3f, false, "s", false),
                L("fx.motion.note.loop", 3, 0.56f, 46, 3f, false, null, true),
                L("fx.motion.note.loop", 3, 0.46f, 38, 3f, false, null, true));
            // 마을에서 노래하는 목동과 그 노래를 듣는 라비: 떠나기 전에 부른다는 것이 보이게.
            AddWithWidget(map, "tutorial.once.today_song", "village.ground", TutorialArtWidget.TodaySong, 0f, 0,
                L("village.tree", 0, 0.94f, 26, 0f, false, null, false),
                L("village.flower", 0, 0.08f, 24, 0f, false, null, false),
                L("monster.sheep.idle", 2, 0.72f, 6, 2f, true, "l", false),
                L("player.act.flute", 2, 0.36f, 6, 3f, false, "s", false),
                L("fx.motion.note.loop", 3, 0.48f, 46, 3f, false, null, true),
                L("fx.motion.note.loop", 3, 0.58f, 38, 3f, false, null, true));
            // 마중 자리: 지도 칸과 차린 자리 / 자리 곁에 와서 기다리는 라비와 만나러 온 목동
            AddWithWidget(map, "tutorial.once.invite", "habitat.glade.ground", TutorialArtWidget.Welcome, 0f, 0,
                L("habitat.glade.tree", 0, 0.95f, 30, 0f, false, null, false),
                L("welcome.mat", 0, 0.62f, 4, 0f, false, null, false),
                L("welcome.set.card", 0, 0.62f, 4, 0f, false, null, false),
                L("player.act.flute", 2, 0.34f, 4, 3f, false, "s", false));
            Add(map, "tutorial.once.invite.p2", "habitat.glade.ground",
                L("habitat.glade.tree", 0, 0.06f, 30, 0f, false, null, false),
                L("monster.sheep.idle", 2, 0.72f, 8, 2f, true, "l", false),
                L("player.act.flute", 2, 0.24f, 6, 3f, false, "s", false),
                L("welcome.mat", 0, 0.48f, 4, 0f, false, null, false),
                L("welcome.set.card", 0, 0.48f, 4, 0f, false, null, false),
                L("fx.heart.loop", 2, 0.72f, 42, 3f, false, null, true));
            // 나들이 채비: 지도 칸과 챙겨 나선 목동 / 챙긴 다리로 진흙을 혼자 건너는 목동
            AddWithWidget(map, "tutorial.once.outing", "habitat.glade.ground", TutorialArtWidget.Outing, 0f, 0,
                L("habitat.glade.tree", 0, 0.95f, 30, 0f, false, null, false),
                L("outing.bridge", 0, 0.80f, 4, 0f, false, null, false),
                L("outing.echostone", 0, 0.62f, 4, 0f, false, null, false),
                L("player.act.flute", 2, 0.34f, 4, 3f, false, "s", false));
            Add(map, "tutorial.once.outing.p2", "habitat.glade.ground",
                L("habitat.glade.tree", 0, 0.06f, 30, 0f, false, null, false),
                L("monster.sheep.idle", 2, 0.74f, 8, 2f, true, "l", false),
                L("player.act.flute", 2, 0.24f, 6, 3f, false, "s", false),
                L("outing.bridge", 0, 0.46f, 4, 0f, false, null, false),
                L("fx.heart.loop", 2, 0.74f, 42, 3f, false, null, true));
            Add(map, "tutorial.once.hidden", "habitat.glade.ground",
                L("habitat.glade.tree", 0, 0.95f, 42, 0f, false, null, false),
                L("habitat.glade.grass", 0, 0.08f, 42, 0f, false, null, false),
                L("habitat.glade.flowers", 0, 0.16f, 34, 0f, false, null, false),
                L("habitat.glade.flowers", 0, 0.82f, 20, 0f, false, null, false),
                L("habitat.glade.bush.rustle", 2, 0.64f, 14, 4f, false, null, false),
                L("habitat.glade.grass", 0, 0.52f, 12, 0f, false, null, false),
                L("player.act.flute", 2, 0.26f, 6, 3f, false, "s", false),
                L("fx.sparkle.loop", 3, 0.70f, 34, 3f, false, null, true),
                L("fx.motion.note.loop", 3, 0.44f, 36, 3f, false, null, true));
            // 숨은 덤불 도움말 2~4장(TutorialPages). 1장은 위 "tutorial.once.hidden".
            // 2장: 북을 든 목동 위에 악기 셋, 반응 없는 덤불 위에 불안 표시 → "다른 악기로 바꿔 봐요"
            Add(map, "tutorial.once.hidden.p2", "habitat.glade.ground",
                L("habitat.glade.tree", 0, 0.95f, 42, 0f, false, null, false),
                L("habitat.glade.grass", 0, 0.08f, 42, 0f, false, null, false),
                L("habitat.glade.flowers", 0, 0.82f, 20, 0f, false, null, false),
                L("habitat.glade.bush.rustle", 2, 0.64f, 14, 4f, false, null, false),
                L("player.act.drum", 2, 0.26f, 6, 3f, false, "s", false),
                L("icon.flute", 0, 0.19f, 44, 0f, false, null, true),
                L("icon.drum", 0, 0.27f, 44, 0f, false, null, true),
                L("icon.harp", 0, 0.35f, 44, 0f, false, null, true),
                L("icon.mood.anxious", 0, 0.64f, 46, 0f, false, null, true));
            // 3장: 덤불 쪽으로 뛰는 목동(먼지) + 불안한 덤불 + 오른쪽 위에 차오르는 "라비의 경계" 막대.
            // 막대 자리(오른쪽 위)를 비우려고 나무는 왼쪽 가장자리에 둔다.
            AddWithWidget(map, "tutorial.once.hidden.p3", "habitat.glade.ground", TutorialArtWidget.AlertBar, 0f, 0,
                L("habitat.glade.tree", 0, 0.03f, 40, 0f, false, null, false),
                L("habitat.glade.grass", 0, 0.48f, 40, 0f, false, null, false),
                L("habitat.glade.flowers", 0, 0.32f, 34, 0f, false, null, false),
                L("habitat.glade.bush.rustle", 2, 0.66f, 14, 4f, false, null, false),
                L("player.walk", 4, 0.30f, 6, 6f, false, "s", false),
                L("fx.motion.dust.loop", 3, 0.23f, 4, 6f, false, null, true),
                L("icon.mood.anxious", 0, 0.61f, 46, 0f, false, null, true));
            // 4장: 피리를 부는 목동, 덤불 위 토막 칸이 하나씩 찬다.
            AddWithWidget(map, "tutorial.once.hidden.p4", "habitat.glade.ground", TutorialArtWidget.StreakSlots, 0.64f, 40,
                L("habitat.glade.tree", 0, 0.95f, 42, 0f, false, null, false),
                L("habitat.glade.grass", 0, 0.08f, 42, 0f, false, null, false),
                L("habitat.glade.flowers", 0, 0.16f, 34, 0f, false, null, false),
                L("habitat.glade.bush.rustle", 2, 0.64f, 14, 4f, false, null, false),
                L("player.act.flute", 2, 0.26f, 6, 3f, false, "s", false),
                L("fx.motion.note.loop", 3, 0.44f, 36, 3f, false, null, true),
                L("fx.motion.note.loop", 3, 0.52f, 28, 3f, false, null, true));
            // 한 키로 부르기 도움말 다섯 장(TutorialPages). 덤불 위 칸은 게임에서 뜨는 것과 같은 글·모양이다(CallHold·CallStop·CallLikes·CallTrait).
            // 1장: 부름 키를 누르고 있으면 덤불이 흔들리며 다가온다
            AddWithWidget(map, "tutorial.once.call", "habitat.glade.ground", TutorialArtWidget.CallHold, 0.64f, 40,
                L("habitat.glade.bush.rustle", 2, 0.8f, 24, 4f, false, null, false),
                L("habitat.glade.bush.rustle", 2, 0.5f, 10, 4f, false, null, false),
                L("player.act.flute", 2, 0.26f, 6, 3f, false, "s", false),
                L("fx.motion.note.loop", 3, 0.34f, 32, 3f, false, null, true),
                L("fx.motion.note.loop", 3, 0.42f, 22, 3f, false, null, true));
            // 2장: 피리를 내린 목동과 멈춘 덤불, 그 위의 느낌표 칸
            AddWithWidget(map, "tutorial.once.call.p2", "habitat.glade.ground", TutorialArtWidget.CallStop, 0.64f, 36,
                L("habitat.glade.bush", 0, 0.64f, 14, 0f, false, null, false),
                L("player.idle", 2, 0.26f, 6, 2f, false, "s", false));
            // 3장: 고를 수 있는 악기 셋과, 덤불 위의 좋아하는 소리
            AddWithWidget(map, "tutorial.once.call.p3", "habitat.glade.ground", TutorialArtWidget.CallLikes, 0.68f, 36,
                L("habitat.glade.bush.rustle", 2, 0.68f, 14, 4f, false, null, false),
                L("player.act.drum", 2, 0.26f, 6, 3f, false, "s", false),
                L("icon.flute", 0, 0.19f, 44, 0f, false, null, true),
                L("icon.drum", 0, 0.27f, 44, 0f, false, null, true),
                L("icon.harp", 0, 0.35f, 44, 0f, false, null, true));
            // 4장: 덤불 위에 뜬 성격과 맞는 가락
            AddWithWidget(map, "tutorial.once.call.p4", "habitat.glade.ground", TutorialArtWidget.CallTrait, 0.66f, 36,
                L("habitat.glade.bush.rustle", 2, 0.66f, 14, 4f, false, null, false),
                L("player.act.flute", 2, 0.26f, 6, 3f, false, "s", false),
                L("fx.motion.note.loop", 3, 0.34f, 32, 3f, false, null, true));
            // 5장: 뛰는 목동과 오른쪽 위 경계 막대
            AddWithWidget(map, "tutorial.once.call.p5", "habitat.glade.ground", TutorialArtWidget.AlertBar, 0f, 0,
                L("habitat.glade.bush.rustle", 2, 0.66f, 14, 4f, false, null, false),
                L("player.walk", 4, 0.3f, 6, 6f, false, "s", false),
                L("fx.motion.dust.loop", 3, 0.23f, 4, 6f, false, null, true),
                L("icon.mood.anxious", 0, 0.61f, 46, 0f, false, null, true));
            // 첫 테이밍 뒤: 목장 앞에서 목동 뒤를 따라 걷는 동료 라비
            Add(map, "tutorial.once.companion", "village.ground",
                L("village.grass", 0, 0.04f, 34, 0f, false, null, false),
                L("building.ranch.lv1", 0, 0.30f, 16, 0f, false, null, false),
                L("village.flower", 0, 0.56f, 14, 0f, false, null, false),
                L("village.tree", 0, 0.95f, 12, 0f, false, null, false),
                L("monster.fox.walk", 4, 0.52f, 4, 6f, false, "m", false),
                L("player.walk", 4, 0.72f, 4, 6f, false, "s", false),
                L("fx.heart.loop", 2, 0.52f, 36, 3f, false, null, true));
            // 목동 레벨: 왼쪽 위 레벨 칸이 차오르고, 라비와 친해진 목동이 연주한다(왼쪽 위는 칸 자리라 비운다)
            AddWithWidget(map, "tutorial.once.level", "village.ground", TutorialArtWidget.LevelChip, 0f, 0,
                L("village.tree", 0, 0.95f, 24, 0f, false, null, false),
                L("building.stage.lv1", 0, 0.68f, 14, 0f, false, null, false),
                L("village.flower", 0, 0.10f, 12, 0f, false, null, false),
                L("monster.fox.idle", 2, 0.42f, 6, 2f, true, "m", false),
                L("player.act.flute", 2, 0.26f, 4, 3f, false, "s", false),
                L("fx.motion.note.loop", 3, 0.50f, 34, 3f, false, null, true),
                L("fx.heart.loop", 2, 0.42f, 30, 3f, false, null, true));
            // 건물 창을 처음 열 때(건물마다 하는 일)
            Add(map, "tutorial.once.b_workshop", "village.ground",
                L("village.tree", 0, 0.95f, 26, 0f, false, null, false),
                L("building.workshop.lv1", 0, 0.30f, 16, 0f, false, null, false),
                L("village.flower", 0, 0.64f, 14, 0f, false, null, false),
                L("village.grass", 0, 0.05f, 8, 0f, false, null, false),
                L("player.act.keyboard", 2, 0.72f, 4, 3f, false, "s", false),
                L("fx.motion.note.loop", 3, 0.86f, 36, 3f, false, null, true),
                L("fx.motion.note.loop", 3, 0.78f, 44, 3f, false, null, true));
            Add(map, "tutorial.once.b_ranch", "village.ground",
                L("village.flower", 0, 0.94f, 30, 0f, false, null, false),
                L("village.grass", 0, 0.46f, 24, 0f, false, null, false),
                L("building.ranch.lv1", 0, 0.22f, 16, 0f, false, null, false),
                L("monster.sheep.idle", 2, 0.62f, 8, 2f, false, "l", false),
                L("monster.fox.idle", 2, 0.85f, 4, 2f, true, "m", false),
                L("fx.heart.loop", 2, 0.62f, 42, 3f, false, null, true));
            // 일 맡기기: 목장 앞에서 일하는 라비 둘 / 연주를 듣고 기운이 차오르는 라비
            Add(map, "tutorial.once.work", "village.ground",
                L("village.tree", 0, 0.94f, 26, 0f, false, null, false),
                L("monster.mouse.idle", 2, 0.56f, 8, 2f, false, "s", false),
                L("monster.sheep.idle", 2, 0.76f, 6, 2f, true, "l", false),
                L("building.ranch.lv1", 0, 0.24f, 4, 0f, false, null, false),
                L("fx.motion.dust.loop", 3, 0.64f, 8, 3f, false, null, true));
            AddWithWidget(map, "tutorial.once.work.p2", "village.ground", TutorialArtWidget.SongEnergy, 0f, 0,
                L("monster.mouse.idle", 2, 0.76f, 8, 2f, true, "s", false),
                L("monster.sheep.idle", 2, 0.90f, 6, 2f, true, "l", false),
                L("player.act.flute", 2, 0.54f, 4, 3f, false, "s", false),
                L("building.ranch.lv1", 0, 0.24f, 4, 0f, false, null, false),
                L("fx.motion.note.loop", 3, 0.64f, 24, 3f, false, null, true));
            // 구역 카드: 2레벨 목장 앞 물가(바위)와 그늘(나무)에서 기분 좋은 라비(하트)
            Add(map, "tutorial.once.ranch_zones", "village.ground",
                L("village.tree", 0, 0.92f, 26, 0f, false, null, false),
                L("village.grass", 0, 0.46f, 24, 0f, false, null, false),
                L("building.ranch.lv2", 0, 0.24f, 10, 0f, false, null, false),
                L("monster.sheep.idle", 2, 0.58f, 8, 2f, false, "l", false),
                L("village.rock", 0, 0.72f, 6, 0f, false, null, false),
                L("monster.mouse.idle", 2, 0.84f, 4, 2f, true, "s", false),
                L("fx.heart.loop", 2, 0.84f, 30, 3f, false, null, true));
            Add(map, "tutorial.once.b_nursery", "village.ground",
                L("village.flower", 0, 0.90f, 30, 0f, false, null, false),
                L("village.grass", 0, 0.45f, 24, 0f, false, null, false),
                L("building.nursery.lv1", 0, 0.24f, 16, 0f, false, null, false),
                L("monster.rabbit.idle", 2, 0.58f, 6, 2f, false, "s", false),
                L("monster.rabbit.idle", 2, 0.74f, 6, 2f, true, "s", false),
                L("fx.heart.loop", 2, 0.66f, 34, 3f, false, null, true));
            Add(map, "tutorial.once.b_stage", "village.ground",
                L("village.grass", 0, 0.80f, 28, 0f, false, null, false),
                L("building.stage.lv1", 0, 0.36f, 14, 0f, false, null, false),
                L("monster.sheep.idle", 2, 0.74f, 6, 2f, true, "l", false),
                L("monster.fox.idle", 2, 0.90f, 4, 2f, true, "m", false),
                L("player.act.flute", 2, 0.10f, 4, 3f, false, "s", false),
                L("fx.motion.note.loop", 3, 0.30f, 52, 3f, false, null, true),
                L("fx.motion.note.loop", 3, 0.46f, 56, 3f, false, null, true));
            Add(map, "tutorial.once.b_cabin", "village.ground",
                L("village.tree", 0, 0.93f, 24, 0f, false, null, false),
                L("building.cabin", 0, 0.30f, 14, 0f, false, null, false),
                L("village.flower", 0, 0.62f, 12, 0f, false, null, false),
                L("player.idle", 2, 0.70f, 4, 2f, false, "s", false),
                L("fx.doze.loop", 2, 0.78f, 32, 3f, false, null, true));
            Add(map, "tutorial.once.cabin_rest", "village.ground",
                L("village.tree", 0, 0.93f, 24, 0f, false, null, false),
                L("building.cabin", 0, 0.30f, 14, 0f, false, null, false),
                L("neighbor.soso.idle", 2, 0.82f, 6, 2f, true, "s", false),
                L("player.idle", 2, 0.66f, 4, 2f, false, "s", false));
            Add(map, "tutorial.once.b_board", "village.ground",
                L("village.tree", 0, 0.08f, 26, 0f, false, null, false),
                L("village.board", 0, 0.42f, 14, 0f, false, null, false),
                L("village.grass", 0, 0.30f, 10, 0f, false, null, false),
                L("neighbor.bori.idle", 2, 0.70f, 8, 2f, true, "s", false),
                L("player.idle", 2, 0.56f, 4, 2f, false, "s", false));
            Add(map, "tutorial.once.b_peddler", "village.ground",
                L("village.tree", 0, 0.92f, 26, 0f, false, null, false),
                L("village.stall.open", 0, 0.40f, 14, 0f, false, null, false),
                L("village.flower", 0, 0.20f, 12, 0f, false, null, false),
                L("player.idle", 2, 0.66f, 4, 2f, true, "s", false));
            // 공연 결과의 누른 때·흔들림: 무대 앞에서 연주하는 목동과 박에 맞춰 흔드는 라비
            Add(map, "tutorial.once.band_timing", "village.ground",
                L("village.grass", 0, 0.86f, 28, 0f, false, null, false),
                L("building.stage.lv1", 0, 0.40f, 14, 0f, false, null, false),
                L("monster.fox.idle", 2, 0.78f, 6, 2f, true, "m", false),
                L("player.act.keyboard", 2, 0.14f, 4, 3f, false, "s", false),
                L("fx.motion.note.loop", 3, 0.22f, 40, 3f, false, null, true),
                L("fx.motion.note.loop", 3, 0.62f, 52, 3f, false, null, true));
            // 보스전 도움말(TutorialPages 3장 + 2장). 우두머리(꽃갈기오소리)와 목동·동료가 서로 마주 본다(보스전 시안 규칙).
            // 위 두 모서리는 기세 칸·합주 게이지 자리라 나무를 가운데 뒤쪽에만 둔다.
            // 1장: 우두머리 앞의 목동과 동료, 왼쪽 위 기세 칸이 하나씩 꺾인다.
            AddWithWidget(map, "tutorial.once.boss", "habitat.glade.ground", TutorialArtWidget.BossMorale, 0f, 0,
                L("habitat.glade.tree", 0, 0.50f, 44, 0f, false, null, false),
                L("habitat.glade.flowers", 0, 0.36f, 30, 0f, false, null, false),
                L("habitat.glade.grass", 0, 0.92f, 26, 0f, false, null, false),
                L("monster.flowerbadger.idle", 2, 0.76f, 10, 2f, true, "l", false),
                L("monster.fox.idle", 2, 0.34f, 8, 2f, false, "m", false),
                L("player.act.flute", 2, 0.16f, 6, 3f, false, "s", false),
                L("fx.motion.note.loop", 3, 0.24f, 40, 3f, false, null, true));
            // 3장: 동료가 스킬로 덮치고 우두머리 쪽에 불꽃, 게이지는 금빛으로 "지금".
            AddWithWidget(map, "tutorial.once.boss.p3", "habitat.glade.ground", TutorialArtWidget.DuetGauge, 0f, 0,
                L("habitat.glade.tree", 0, 0.52f, 44, 0f, false, null, false),
                L("habitat.glade.grass", 0, 0.92f, 28, 0f, false, null, false),
                L("monster.flowerbadger.idle", 2, 0.76f, 10, 2f, true, "l", false),
                L("monster.fox.attack", 2, 0.46f, 8, 3f, false, "m", false),
                L("player.act.cheer", 2, 0.16f, 6, 3f, false, "s", false),
                L("fx.motion.spark.loop", 3, 0.66f, 26, 3f, false, null, true),
                L("fx.heart.loop", 2, 0.76f, 46, 3f, false, null, true));
            // 2장: 우두머리가 두르는 방어. 가운데 위 방울의 키가 보였다가 "?"로 가려진다.
            AddWithWidget(map, "tutorial.once.boss.p2", "habitat.glade.ground", TutorialArtWidget.FogMarks, 0.5f, 62,
                L("habitat.glade.flowers", 0, 0.30f, 30, 0f, false, null, false),
                L("habitat.glade.grass", 0, 0.92f, 26, 0f, false, null, false),
                L("monster.flowerbadger.idle", 2, 0.76f, 10, 2f, true, "l", false),
                L("monster.fox.idle", 2, 0.34f, 8, 2f, false, "m", false),
                L("player.act.flute", 2, 0.16f, 6, 3f, false, "s", false));
            // 2단계 1장: 무대 앞 공연, 왼쪽 위 기세 칸이 꺾인다.
            AddWithWidget(map, "tutorial.once.boss_concert", "village.ground", TutorialArtWidget.BossMorale, 0f, 0,
                L("building.stage.lv1", 0, 0.40f, 14, 0f, false, null, false),
                L("monster.flowerbadger.idle", 2, 0.82f, 6, 2f, true, "l", false),
                L("monster.fox.idle", 2, 0.30f, 6, 2f, false, "m", false),
                L("player.act.keyboard", 2, 0.12f, 4, 3f, false, "s", false),
                L("fx.motion.note.loop", 3, 0.22f, 40, 3f, false, null, true),
                L("fx.motion.note.loop", 3, 0.56f, 50, 3f, false, null, true));
            // 2단계 2장: 동료 솔로(동료 위 음표가 몰림), 왼쪽 위 게이지가 금빛.
            AddWithWidget(map, "tutorial.once.boss_concert.p2", "village.ground", TutorialArtWidget.DuetGauge, 0f, 0,
                L("building.stage.lv1", 0, 0.52f, 14, 0f, false, null, false),
                L("monster.flowerbadger.idle", 2, 0.84f, 6, 2f, true, "l", false),
                L("monster.fox.idle", 2, 0.34f, 6, 2f, false, "m", false),
                L("player.act.keyboard", 2, 0.14f, 4, 3f, false, "s", false),
                L("fx.motion.note.loop", 3, 0.30f, 34, 3f, false, null, true),
                L("fx.motion.note.loop", 3, 0.38f, 44, 3f, false, null, true),
                L("fx.motion.spark.loop", 3, 0.72f, 26, 3f, false, null, true));
            return map;
        }
    }
}
