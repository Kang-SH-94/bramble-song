// 역할: 폭풍매 퀘스트 규칙. 소소의 소문 → 깃털 셋 → 폭풍 방울 → 폭풍이 오는 날과 서식지 → 폭풍 공연 → 폭풍매 테이밍 + 폭풍 추격 네 언어 버전 열기.
// 붙이는 곳: 없음 (엔진 없는 규칙 코드). NeighborRules(소소의 말), WorkshopPanel(폭풍 방울 만들기), HabitatController·StormEncounter(깃털·폭풍·공연),
//       CabinPanel·MapScreen(오늘 폭풍 알림), VillageScreen(노래 파일이 나중에 들어온 경우의 버전 열기)이 부른다.
// 왜(사용자 결정 12-22):
//   - 폭풍 추격 노랫말이 "폭풍을 쫓아가는 새" 이야기라, 폭풍매는 보통 만남이 아니라 퀘스트 끝의 공연으로 만난다.
//   - 공연은 4키 보통 난이도로 정해져 있다(무대에서 고른 키 수와 상관없다). 곡은 게임 언어 버전, 노래 파일이 없으면 지금 있는 연주곡.
//   - 성공하면 폭풍매를 테이밍하고 네 언어 버전이 한꺼번에 열린다. 실패해도 잃는 것은 없고 다음 폭풍 때 다시 한다.
//   - 테이밍한 뒤에도 폭풍은 가끔 온다: 목장이 가득 차 돌려보냈거나 한 마리 더 만나고 싶은 사람이 다시 만날 수 있게.
// 참고: 포켓몬의 떠돌이 전설(하늘에서 먼저 스쳐 가는 모습), 몬스터 헌터의 고룡 흔적 모으기, 스타듀 밸리의 비 오는 날 이벤트.
using System.Collections.Generic;
using Unity.Scripting.LifecycleManagement;

namespace BrambleSong.Logic
{
    /// <summary>퀘스트가 지금 어디까지 왔는지. 저장하지 않고 저장 칸에서 계산한다.</summary>
    public enum StormStage { Locked = 0, Rumor = 1, Feathers = 2, Bell = 3, Storm = 4, Done = 5 }

    public static class StormQuestRules
    {
        /// <summary>기능 스위치(작업 규칙 9번): 끄면 소문도 폭풍도 없다. 이미 열린 곡과 라비는 그대로다.</summary>
        public static readonly bool Enabled = true;

        /// <summary>소소가 소문을 들려주기 시작하는 목동 레벨. 동굴(7)과 별빛 숲(15) 사이가 비어 있어서.</summary>
        public const int MinLevel = 9;
        public const string Species = "hawk";
        public const BandSongId Song = BandSongId.StormChase;
        /// <summary>폭풍 추격이 열렸다고 저장(FoundSpecialCombos)에 적는 번호. 예전 특별 궁합 4번(폭풍매 + 그림자표범)의 번호를 이어 써서, 그때 연 저장도 그대로 열려 있다.</summary>
        public const int SongComboId = 4;

        public const BandDifficulty ConcertDifficulty = BandDifficulty.Normal;
        /// <summary>폭풍 공연의 키 수. 무대에서 고른 키 수(BandKeyPick)를 쓰지 않는다(사용자 결정).</summary>
        public const int ConcertKeys = 4;
        /// <summary>폭풍매의 마음이 열리는 데 맞혀야 하는 몫. 보통 난이도 등급 C 언저리라 처음 하는 사람도 몇 번이면 넘는다.</summary>
        public const double HitShare = 0.6;

        /// <summary>테이밍하기 전 폭풍이 오는 간격(일). 실패해도 이틀 뒤 다시 만난다.</summary>
        public const int StormEveryDays = 2;
        /// <summary>테이밍한 뒤의 간격(일).</summary>
        public const int StormEveryDaysAfter = 4;

        public const int BellWood = 5, BellStone = 3;

        [NoAutoStaticsCleanup] // 바뀌지 않는 표
        private static readonly HabitatId[] habitats = { HabitatId.Glade, HabitatId.Spring, HabitatId.Swamp };

        public static IList<HabitatId> Habitats { get { return habitats; } }
        public static int FeathersNeeded { get { return habitats.Length; } }

        // ---------- 진행 ----------

        public static StormStage Stage(SaveData save)
        {
            if (!Enabled || save == null) return StormStage.Locked;
            if (save.StormHawkTamed) return StormStage.Done;
            if (save.StormBellMade) return StormStage.Storm;
            if (save.StormRumorHeard) return FeatherCount(save) >= FeathersNeeded ? StormStage.Bell : StormStage.Feathers;
            // 방울을 만들 공방이 없으면 소문을 들어도 이어 갈 수 없다.
            return ShepherdLevelRules.Level(save) >= MinLevel && save.LevelOf(BuildingId.Workshop) > 0 ? StormStage.Rumor : StormStage.Locked;
        }

        public static int FeatherCount(SaveData save)
        {
            return save.StormFeathers != null ? save.StormFeathers.Count : 0;
        }

        /// <summary>이 서식지에서 아직 깃털을 안 주웠고 찾을 때인지.</summary>
        public static bool FeatherHere(SaveData save, HabitatId habitat)
        {
            return Stage(save) == StormStage.Feathers && System.Array.IndexOf(habitats, habitat) >= 0
                && (save.StormFeathers == null || !save.StormFeathers.Contains((int)habitat));
        }

        /// <summary>깃털을 줍는다. 주웠으면 true(알림·저장).</summary>
        public static bool PickFeather(SaveData save, HabitatId habitat)
        {
            if (!FeatherHere(save, habitat)) return false;
            if (save.StormFeathers == null) save.StormFeathers = new List<int>();
            save.StormFeathers.Add((int)habitat);
            return true;
        }

        /// <summary>아직 깃털을 안 주운 첫 서식지(소소의 귀띔). 다 주웠으면 null.</summary>
        public static HabitatId? NextFeather(SaveData save)
        {
            foreach (var h in habitats) if (FeatherHere(save, h)) return h;
            return null;
        }

        /// <summary>퀘스트 진행을 한곳에서 읽는 창구(QuestLogRules). 소문을 듣기 전이면 false.</summary>
        public static bool Status(SaveData save, out QuestStatus q)
        {
            q = new QuestStatus { Id = "storm", TitleKey = "quest.storm.title", StepCount = 3 };
            switch (Stage(save))
            {
                case StormStage.Feathers:
                    q.Step = 1; q.TodoKey = "quest.storm.todo.feather"; q.Habitat = NextFeather(save); q.Count = FeatherCount(save); q.Need = FeathersNeeded;
                    return true;
                case StormStage.Bell:
                    q.Step = 2; q.TodoKey = "quest.storm.todo.bell";
                    return true;
                case StormStage.Storm:
                    q.Step = 3; q.Habitat = StormToday(save); q.Count = DaysToStorm(save);
                    q.TodoKey = q.Habitat.HasValue ? "quest.storm.todo.concert" : "quest.storm.todo.wait";
                    return true;
                case StormStage.Done:
                    q.Step = 3; q.Done = true; q.TodoKey = "quest.storm.done";
                    return true;
                default: return false;
            }
        }

        // ---------- 소소의 말 ----------

        /// <summary>소소가 할 말의 번역 키. 없으면 null. first면 다른 귀띔보다 먼저 말한다(새 소식). 글의 {1}은 LineHabitat.</summary>
        public static string SosoLine(SaveData save, out bool first)
        {
            first = false;
            switch (Stage(save))
            {
                case StormStage.Rumor: first = true; return "neighbor.soso.storm.rumor";
                case StormStage.Feathers: return "neighbor.soso.storm.feather";
                case StormStage.Bell: first = true; return "neighbor.soso.storm.bell";
                case StormStage.Storm:
                    if (StormToday(save).HasValue) { first = true; return "neighbor.soso.storm.today"; }
                    return "neighbor.soso.storm.wait";
                case StormStage.Done: return StormToday(save).HasValue ? "neighbor.soso.storm.today" : null;
                default: return null;
            }
        }

        /// <summary>소소의 말에 넣을 서식지(다음 깃털 자리 또는 오늘 폭풍 자리). 없으면 null.</summary>
        public static HabitatId? LineHabitat(SaveData save)
        {
            return Stage(save) == StormStage.Feathers ? NextFeather(save) : StormToday(save);
        }

        /// <summary>소문을 들었다고 적는다. 적었으면 true(저장).</summary>
        public static bool MarkSosoLine(SaveData save, string key)
        {
            if (save == null || key != "neighbor.soso.storm.rumor" || save.StormRumorHeard) return false;
            save.StormRumorHeard = true;
            return true;
        }

        // ---------- 폭풍 방울 ----------

        public static bool BellCardVisible(SaveData save)
        {
            var st = Stage(save);
            return st == StormStage.Feathers || st == StormStage.Bell;
        }

        /// <summary>방울 재료(깃털은 따로 센다). 카드의 재료 칸도 이 값을 읽는다.</summary>
        public static BuildCost BellCost()
        {
            return new BuildCost { Materials = new[] { new MaterialCost(CraftMaterial.Wood, BellWood), new MaterialCost(CraftMaterial.Stone, BellStone) } };
        }

        public static bool CanCraftBell(SaveData save)
        {
            return Stage(save) == StormStage.Bell && save.MaterialCount(CraftMaterial.Wood) >= BellWood && save.MaterialCount(CraftMaterial.Stone) >= BellStone;
        }

        /// <summary>폭풍 방울을 만든다. 만든 날에는 꼭 폭풍이 온다(바로 이어 할 수 있게).</summary>
        public static bool CraftBell(SaveData save)
        {
            if (!CanCraftBell(save)) return false;
            save.AddMaterial(CraftMaterial.Wood, -BellWood);
            save.AddMaterial(CraftMaterial.Stone, -BellStone);
            save.StormBellMade = true;
            save.StormFirstDay = save.Day;
            return true;
        }

        // ---------- 폭풍 ----------

        /// <summary>오늘 폭풍이 오는 서식지. 안 오거나 오늘 이미 공연을 마쳤으면 null. 같은 날이면 늘 같다.</summary>
        public static HabitatId? StormToday(SaveData save)
        {
            var st = Stage(save);
            if (st != StormStage.Storm && st != StormStage.Done) return null;
            if (save.StormTriedDay == save.Day) return null;
            int since = save.Day - save.StormFirstDay;
            if (since < 0 || since % (st == StormStage.Done ? StormEveryDaysAfter : StormEveryDays) != 0) return null;
            int open = 0;
            foreach (var h in habitats) if (HabitatUnlockRules.IsOpen(save, h)) open++;
            if (open == 0) return null;
            var rng = new SeededRandom(unchecked(save.Day * 48271 + 911));
            int pick = (int)(rng.NextDouble() * open);
            foreach (var h in habitats)
                if (HabitatUnlockRules.IsOpen(save, h) && pick-- == 0) return h;
            return null;
        }

        /// <summary>다음 폭풍까지 남은 날(오늘이면 0). 방울이 없으면 -1.</summary>
        public static int DaysToStorm(SaveData save)
        {
            var st = Stage(save);
            if (st != StormStage.Storm && st != StormStage.Done) return -1;
            if (StormToday(save).HasValue) return 0;
            int every = st == StormStage.Done ? StormEveryDaysAfter : StormEveryDays;
            int since = System.Math.Max(0, save.Day - save.StormFirstDay);
            return every - since % every;
        }

        /// <summary>
        /// 폭풍매가 내려앉거나 깃털이 떨어질 칸: 걸어서 닿고, 목동에게서 min~max칸 떨어지고, 덤불·막힌 자리·출구·피할 곳과 겹치지 않는 칸.
        /// 없으면 null(부르는 쪽이 목동이 움직인 뒤 다시 찾는다).
        /// </summary>
        public static GridPoint? LandingCell(HabitatSpec habitat, HabitatLayout layout, IList<GridPoint> avoid, double px, double py, double min, double max, SeededRandom rng)
        {
            var reach = TrailRules.ReachableFrom(layout, new GridPoint((int)px, (int)py));
            var cands = new List<GridPoint>();
            for (int y = 3; y < HabitatCatalog.Height - 3; y++)
                for (int x = 3; x < HabitatCatalog.Width - 3; x++)
                {
                    if (!reach[x, y] || layout.IsBlocked(x, y) || layout.IsBlocked(x - 1, y) || layout.IsBlocked(x + 1, y)) continue;
                    double d = TrailRules.Dist(x + 0.5, y + 0.5, px, py);
                    if (d < min || d > max) continue;
                    if (Near(habitat.Spots, x, y) || Near(avoid, x, y)) continue;
                    bool exit = false;
                    if (habitat.Exits != null) foreach (var e in habitat.Exits) if (TrailRules.Dist(e.At.X, e.At.Y, x, y) < 3) exit = true;
                    if (!exit) cands.Add(new GridPoint(x, y));
                }
            if (cands.Count == 0) return null;
            return cands[(int)(rng.NextDouble() * cands.Count)];
        }

        private static bool Near(IList<GridPoint> points, int x, int y)
        {
            if (points == null) return false;
            for (int i = 0; i < points.Count; i++) if (TrailRules.Dist(points[i].X, points[i].Y, x, y) < 2) return true;
            return false;
        }

        // ---------- 공연 ----------

        /// <summary>마음을 여는 데 맞혀야 하는 노트 수.</summary>
        public static int HitsNeeded(int units)
        {
            return System.Math.Max(1, (int)System.Math.Ceiling(units * HitShare));
        }

        /// <summary>폭풍 공연에서 틀 곡: 게임 언어 버전, 노래 파일이 하나도 없으면 연주곡. 저장에는 아무것도 적지 않는다.</summary>
        public static BandSongId ConcertSong(SaveData save, Language language)
        {
            return ConcertSong(save, language, BandSongVersions.Ready);
        }

        public static BandSongId ConcertSong(SaveData save, Language language, IList<BandSongVersion> have)
        {
            // 예전에 다른 언어 버전을 골라 두었어도 이 공연은 늘 게임 언어다(사용자 결정). 그래서 고른 기록을 보지 않는 창구를 쓴다.
            return BandSongVersions.ForLanguage(Song, language, have);
        }

        /// <summary>공연이 끝났다(성공·실패 모두): 오늘 폭풍은 걷힌다. 중간에 멈춘 판은 부르지 않는다.</summary>
        public static void MarkTried(SaveData save)
        {
            save.StormTriedDay = save.Day;
        }

        /// <summary>폭풍매의 마음을 얻었다: 퀘스트 끝, 곡과 모든 언어 버전을 연다. 곡이나 버전이 새로 열렸으면 true.</summary>
        public static bool Succeed(SaveData save, Language language)
        {
            // 다음 폭풍 날짜는 성공한 날부터 다시 센다(성공 뒤 간격이 달라져 바로 이튿날 또 오지 않게).
            save.StormFirstDay = save.Day;
            save.StormHawkTamed = true;
            return OpenSongs(save, language);
        }

        /// <summary>
        /// 퀘스트를 끝낸 저장이면 곡과 언어 버전을 모두 연다. 노래 파일이 퀘스트를 끝낸 뒤 업데이트로 들어와도 열리게 마을에 올 때마다 부른다.
        /// 새로 열렸으면 true(알림·저장).
        /// </summary>
        public static bool OpenSongs(SaveData save, Language language)
        {
            if (save == null || !save.StormHawkTamed) return false;
            bool opened = false;
            if (save.FoundSpecialCombos == null) save.FoundSpecialCombos = new List<int>();
            if (!save.FoundSpecialCombos.Contains(SongComboId)) { save.FoundSpecialCombos.Add(SongComboId); opened = true; }
            return BandSongVersions.OpenAll(save, Song, language) || opened;
        }

        // ---------- 시험 키 ----------

#if UNITY_EDITOR || LABI_TESTER
        /// <summary>시험 키(마을 F9): 진행을 지우고 소소가 소문을 말할 레벨까지 올린다. 테이밍한 라비와 열린 곡은 그대로 둔다.</summary>
        public static void RestartForTest(SaveData save)
        {
            save.StormRumorHeard = false;
            save.StormFeathers = new List<int>();
            save.StormBellMade = false;
            save.StormHawkTamed = false;
            save.StormFirstDay = 0;
            save.StormTriedDay = 0;
            int exp = ShepherdLevelRules.TotalFor(MinLevel);
            if (save.ShepherdExp < exp) save.ShepherdExp = exp;
        }
#endif

#if UNITY_EDITOR || LABI_TESTER
        /// <summary>시험 키(서식지 F9): 소문·깃털·방울을 모두 채우고 오늘 이 서식지에 폭풍이 오게 한다. 폭풍 자리는 부르는 쪽이 정한다.</summary>
        public static void ReadyForTest(SaveData save)
        {
            save.StormRumorHeard = true;
            save.StormFeathers = new List<int>();
            foreach (var h in habitats) save.StormFeathers.Add((int)h);
            save.StormBellMade = true;
            save.StormFirstDay = save.Day;
            save.StormTriedDay = 0;
        }
#endif
    }
}
