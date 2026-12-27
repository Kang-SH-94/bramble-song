// 역할: 공연창 새 화면의 규칙. 곡마다 뒤에 깔 무대 그림과 날리는 조각, "하모니 타임"(잘 이어 치면 무대가 절정 그림으로 바뀜)이 차고 꺼지는 규칙.
// 붙이는 곳: 없음 (엔진 없는 규칙 코드). BandSceneHud가 부른다. 테스트 BandSceneRulesTests.
// 하모니 타임은 화면 연출일 뿐이라 점수·보상·판정을 바꾸지 않는다(기록이 달라지면 옛 기록과 견줄 수 없다).
using System;

namespace BrambleSong.Logic
{
    /// <summary>무대 그림. 파일 이름은 BandSceneRules.FileOf.</summary>
    public enum BandScene { MorningVillage = 0, StarHill = 1, StormSky = 2, VelvetClub = 3, FestivalSquare = 4, MoonLake = 5 }

    /// <summary>맞혔을 때 날리는 조각의 모양 묶음.</summary>
    public enum SceneBits { Star = 0, Leaf = 1, Petal = 2 }

    public static class BandSceneRules
    {
        /// <summary>기능 스위치(작업 규칙 9번). 끄면 예전 "나무 라디오 장" 공연 화면으로 돌아간다.</summary>
        public static readonly bool Enabled = true;

        /// <summary>곡에 어울리는 무대. 전용 그림이 없는 곡은 분위기(SongFinderRules.MoodOf)로 고른다.</summary>
        public static BandScene SceneOf(BandSongId song)
        {
            switch (BandSongVersions.BaseOf(song))
            {
                case BandSongId.StormChase: return BandScene.StormSky;
                case BandSongId.MarketGroove:
                case BandSongId.RainyTeahouse: return BandScene.VelvetClub;
                case BandSongId.MorningStar:
                case BandSongId.DawnRush:
                case BandSongId.HomeFields:
                case BandSongId.HillMarch:
                case BandSongId.ForestRun: return BandScene.MorningVillage;
            }
            // 즐거운 곡은 깃발이 걸린 축제 광장, 잔잔한 곡은 달밤 호숫가, 나머지 신나는 곡은 등불과 별이 있는 밤 언덕.
            switch (SongFinderRules.MoodOf(song))
            {
                case SongMood.Merry: return BandScene.FestivalSquare;
                case SongMood.Calm: return BandScene.MoonLake;
                default: return BandScene.StarHill;
            }
        }

        /// <summary>그림 파일 이름(Resources/RhythmStage/). climax면 하모니 타임 그림.</summary>
        public static string FileOf(BandScene scene, bool climax)
        {
            switch (scene)
            {
                case BandScene.StarHill: return climax ? "RhythmStage/star_f" : "RhythmStage/star";
                case BandScene.StormSky: return climax ? "RhythmStage/storm_f" : "RhythmStage/storm";
                case BandScene.FestivalSquare: return climax ? "RhythmStage/festival_f" : "RhythmStage/festival";
                case BandScene.MoonLake: return climax ? "RhythmStage/lake_f" : "RhythmStage/lake";
                case BandScene.VelvetClub: return climax ? "RhythmStage/velvet_f" : "RhythmStage/velvet";
                default: return climax ? "RhythmStage/morning_f" : "RhythmStage/morning";
            }
        }

        /// <summary>무대 조명 색 세 가지(0xRRGGBB). 새 무대를 더하면 여기에도 꼭 넣는다(RhythmScreenTests가 지킴).</summary>
        public static int[] BeamHexOf(BandScene scene)
        {
            switch (scene)
            {
                case BandScene.MorningVillage: return new[] { 0xBEAAFF, 0xFFBEAA, 0xFFE2AA };
                case BandScene.StarHill: return new[] { 0x96BEFF, 0xFFCE96, 0xC896FF };
                case BandScene.StormSky: return new[] { 0x78DCE6, 0xBE96FF, 0xFFD28C };
                case BandScene.VelvetClub: return new[] { 0xFFAABE, 0xFFD696, 0xD6A0FF };
                case BandScene.FestivalSquare: return new[] { 0xFFC896, 0xFFAAAA, 0xFFE6AA };
                case BandScene.MoonLake: return new[] { 0x96E0DC, 0xDCE6FF, 0xFFE2A0 };
                default: return new int[0];
            }
        }

        public static SceneBits BitsOf(BandScene scene)
        {
            return scene == BandScene.StormSky ? SceneBits.Leaf : scene == BandScene.VelvetClub || scene == BandScene.FestivalSquare ? SceneBits.Petal : SceneBits.Star;
        }
    }

    /// <summary>하모니 타임 게이지. 맞히면 차고, 놓치면 조금 줄고, 켜진 뒤 놓치면 꺼진다.</summary>
    public sealed class HarmonyTime
    {
        /// <summary>이만큼 맞히면 켜진다(노트 수에 대한 비율). 곡마다 한 번은 볼 수 있게, 너무 일찍 켜져 늘 켜져 있지는 않게.</summary>
        public const float NotesShare = 0.22f;
        private const int MinNotes = 24, MaxNotes = 90;
        private const float MissCost = 0.15f;
        /// <summary>꺼진 뒤 남는 게이지. 0부터 다시 채우면 한 번 놓친 벌이 커서 다시 못 본다.</summary>
        private const float AfterBreak = 0.4f;

        private int seenHits, seenMisses;
        private float step = 1f / MinNotes;

        public float Gauge { get; private set; }
        public bool On { get; private set; }
        /// <summary>켜진 시각(곡 시각). 켜진 적이 없으면 아주 먼 과거.</summary>
        public double StartedAt { get; private set; }

        public void Reset(int noteCount)
        {
            seenHits = seenMisses = 0;
            step = 1f / Math.Max(MinNotes, Math.Min(MaxNotes, (int)(noteCount * NotesShare)));
            Gauge = 0;
            On = false;
            StartedAt = double.MinValue;
        }

        /// <summary>지금까지 맞힌 수·놓친 수를 준다(늘어난 만큼만 반영). 이번에 켜졌으면 true.</summary>
        public bool Update(int hits, int misses, double songTime)
        {
            int newHits = Math.Max(0, hits - seenHits), newMisses = Math.Max(0, misses - seenMisses);
            seenHits = hits;
            seenMisses = misses;
            if (newMisses > 0)
            {
                if (On) { On = false; Gauge = AfterBreak; }
                else Gauge = Math.Max(0, Gauge - MissCost * newMisses);
            }
            if (On) return false;
            Gauge = Math.Min(1, Gauge + step * newHits);
            if (Gauge < 1) return false;
            On = true;
            StartedAt = songTime;
            return true;
        }
    }
}
