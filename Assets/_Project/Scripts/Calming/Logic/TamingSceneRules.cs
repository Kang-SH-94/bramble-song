// 역할: 테이밍창 새 화면의 규칙. 라비마다 뒤에 깔 풍경, 편안함에 따라 꽃과 빛이 번지는 정도, 라비 자세, 몸짓 부위가 그림의 어디쯤인지, 판·줄·키 칸의 자리.
// 붙이는 곳: 없음 (엔진 없는 규칙 코드). TamingSceneHud·TamingPanelHud가 부른다. 테스트 TamingScreenTests.
// 겉모습만 바꾼다: 부름·대답·판정·박자 규칙은 CalmSession·GestureRules 그대로다.
using System;

namespace BrambleSong.Logic
{
    /// <summary>테이밍 풍경. 파일 이름은 TamingSceneRules.FileOf.</summary>
    public enum TamingScene { Glade = 0, Cliff = 1, Spring = 2, Swamp = 3, Cave = 4, Grove = 5 }

    public static class TamingSceneRules
    {
        /// <summary>기능 스위치(작업 규칙 9번). 끄면 예전 "나무 라디오 장" 달래기 화면으로 돌아간다.</summary>
        public static readonly bool Enabled = true;

        // ---- 자리(설계 픽셀: 화면 높이 1080, x는 화면 가운데에서의 거리) ----
        public const float DesignHeight = 1080;
        public const float PanelHalf = 530, PanelTop = 694, PanelHeight = 360;
        public const float RowHalf = 440, RowHeight = 84, CallY = 770, AnswerY = 862;
        public const float SlotWidth = RowHalf * 2 / 4;
        /// <summary>몸짓 방울 지름. 커진 방울(MarkLayoutRules.MaxPop)까지 줄 높이와 반 박 간격 안에 든다.</summary>
        public const float OrbSize = 70;
        public const float KeyTop = 914, KeyHeight = 50, KeyNameTop = 966;
        public const float GaugeX = 740, GaugeHalf = 62, GaugeTop = 650, GaugeBottom = 1060;
        /// <summary>라비 발이 닿는 높이와 그림 칸 크기.</summary>
        public const float FootY = 664, LabiHeight = 480, LabiHalf = 300;
        /// <summary>양옆 칸(라비 정보, 알아낸 취향)의 위 끝·화면 끝과의 사이.</summary>
        public const float SideTop = 150, SideMargin = 16;

        /// <summary>
        /// 지금 있는 곳의 풍경. 같은 라비라도 만난 서식지에 따라 달라진다.
        /// 폭풍매만 어디서 만나든 폭풍이 치는 구름 벼랑이다(폭풍을 쫓는 이야기의 새).
        /// </summary>
        public static TamingScene SceneAt(string speciesId, HabitatId habitat, bool inStarGrove)
        {
            if (speciesId == "hawk") return TamingScene.Cliff;
            return inStarGrove ? TamingScene.Grove : HabitatScene(habitat);
        }

        /// <summary>만난 곳을 모를 때(카드·테이밍 테스트) 그 라비가 사는 곳의 풍경.</summary>
        public static TamingScene SceneOf(string speciesId)
        {
            MonsterSpec spec;
            if (speciesId == "hawk") return TamingScene.Cliff;
            if (speciesId == null || !MonsterCatalog.All.TryGetValue(speciesId, out spec)) return TamingScene.Glade;
            if (spec.GroveOnly) return TamingScene.Grove;
            if (spec.Habitats != null && spec.Habitats.Length > 0) return HabitatScene(spec.Habitats[0]);
            // 사나운 라비는 사는 곳이 종 표에 없고 서식지 표(HabitatCatalog의 FierceIds)에 여럿 적혀 있다. 가장 어울리는 한 곳을 쓴다.
            switch (speciesId)
            {
                case "snake":
                case "croc": return TamingScene.Swamp;
                case "panther": return TamingScene.Cave;
            }
            return TamingScene.Glade;
        }

        private static TamingScene HabitatScene(HabitatId habitat)
        {
            switch (habitat)
            {
                case HabitatId.Spring: return TamingScene.Spring;
                case HabitatId.Swamp: return TamingScene.Swamp;
                case HabitatId.Cave: return TamingScene.Cave;
                default: return TamingScene.Glade;
            }
        }

        /// <summary>그림 파일(Resources/). bloom이면 마음이 열렸을 때의 밝은 그림. 매 프레임 부르므로 글을 이어 붙이지 않는다.</summary>
        public static string FileOf(TamingScene scene, bool bloom)
        {
            switch (scene)
            {
                case TamingScene.Cliff: return bloom ? "TamingScene/cliff" : "TamingScene/cliff_w";
                case TamingScene.Spring: return bloom ? "TamingScene/spring" : "TamingScene/spring_w";
                case TamingScene.Swamp: return bloom ? "TamingScene/swamp" : "TamingScene/swamp_w";
                case TamingScene.Cave: return bloom ? "TamingScene/cave" : "TamingScene/cave_w";
                case TamingScene.Grove: return bloom ? "TamingScene/grove" : "TamingScene/grove_w";
                default: return bloom ? "TamingScene/glade" : "TamingScene/glade_w";
            }
        }

        /// <summary>경계할 때 비가 오는 풍경인지(아니면 안개).</summary>
        public static bool IsRainy(TamingScene scene) { return scene == TamingScene.Cliff; }

        /// <summary>
        /// 편안함(0~1)에 따라 밝은 풍경이 드러나는 정도. near = 라비 둘레부터, far = 화면 전체.
        /// 둘레가 먼저 밝아지고 나중에 멀리까지 번져야 "라비 마음에서 퍼진다"로 보인다.
        /// </summary>
        public static void Bloom(float calm, out float near, out float far)
        {
            near = Smooth((calm - 0.02f) / 0.45f);
            far = Smooth((calm - 0.4f) / 0.5f);
        }

        private static float Smooth(float k)
        {
            k = Math.Max(0, Math.Min(1, k));
            return k * k * (3 - 2 * k);
        }

        /// <summary>이만큼 편안해지면 경계 자세를 풀고 정면으로 마주 본다.</summary>
        public const double EasedCalm = 0.42;
        /// <summary>실수한 뒤 다시 움찔 경계하는 시간(초).</summary>
        public const double StartledSeconds = 0.7;

        /// <summary>
        /// 라비 자세. 부름 마디는 옆모습(부위가 움직여 몸짓이 읽힌다), 좋아하는 가락·다 맞힌 마디는 노래·기쁨, 그 밖엔 편안함에 따라 경계나 정면.
        /// mistakeAge: 마지막 판정이 실수면 그 뒤 지난 초, 아니면 큰 수.
        /// </summary>
        public static PortraitPoseKind PoseOf(bool waiting, bool inCall, double calm, double motifAge, double cleanAge, double mistakeAge)
        {
            var special = PortraitPoseRules.ForCalm(waiting, motifAge, cleanAge);
            if (special != PortraitPoseKind.Side || !PortraitPoseRules.Enabled) return special;
            if (inCall) return PortraitPoseKind.Side;
            if (mistakeAge >= 0 && mistakeAge < StartledSeconds) return PortraitPoseKind.Alert;
            return calm >= EasedCalm ? PortraitPoseKind.Front : PortraitPoseKind.Alert;
        }

        /// <summary>
        /// 몸짓 부위(GestureBodyParts 키)가 옆모습 그림의 어디쯤인지. x는 0(꼬리 쪽)~1(얼굴 쪽), y는 0(발)~1(머리 위).
        /// 종마다 재지 않고 부위 갈래로 정한다: 넓게 번지는 빛이라 대강의 자리면 충분하다.
        /// </summary>
        public static void AnchorOf(string partKey, out float x, out float y)
        {
            string part = partKey != null && partKey.StartsWith(GestureBodyParts.Prefix, StringComparison.Ordinal) ? partKey.Substring(GestureBodyParts.Prefix.Length) : partKey;
            switch (part)
            {
                case "tail": case "rump": case "trail": x = 0.2f; y = 0.45f; return;
                case "paw": case "claw": case "fin": x = 0.64f; y = 0.16f; return;
                case "feet": case "legs": x = 0.46f; y = 0.1f; return;
                case "ear": case "feeler": case "flame": x = 0.68f; y = 0.86f; return;
                case "back": case "shell": case "spines": case "wing": case "dust": x = 0.36f; y = 0.62f; return;
                case "body": case "belly": case "coil": case "glow": case "slime": x = 0.46f; y = 0.38f; return;
                case "throat": case "gills": x = 0.66f; y = 0.46f; return;
                default: x = 0.74f; y = 0.64f; return; // 고개·눈·코·부리·입처럼 얼굴에 있는 것
            }
        }
    }
}
