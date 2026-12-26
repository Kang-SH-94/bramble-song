// 역할: 별빛 숲(특수 맵) 규칙. 밤 서식지에 떨어지는 별똥별, 별자리 가락으로 길을 여는 조건, 숲 안 두 구역의 땅·라비 고르기, 이웃 미루의 서브 이야기 단계.
// 붙이는 곳: 없음 (엔진 없는 규칙 코드). HabitatEventRules(별똥별 사건), HabitatCatalog.Zone(숲 구역), HabitatController(숲 안 이동·지도 끔),
//       NeighborRules(미루의 귀띔·전설)가 부른다.
// 왜(사용자 결정 12-18):
//   - 별빛 숲은 지도 순간이동으로 못 가고, 밤에 서식지를 돌다 별똥별이 떨어진 자리에서 별자리 가락을 불어야 열린다(완전 무작위, 확률은 적당히).
//   - 숲 안은 지도를 못 쓰고, 두 구역을 자유롭게 오간다(시간 안 흐름). 1구역 아래 반딧길로 나가면 집(지도 화면)으로 돌아간다.
//   - 숲에 나오는 라비는 들어온 서식지의 난이도(등급 상한)에 맞춰 무작위로 나눈다.
//   - 이야기는 별 조각을 주우면서 시작한다(첫 별똥별). 미루가 "작은 빛을 단 라비가 길을 열었다"는 전설만 알려 준다(어떤 라비인지 말하지 않음).
//   - 그 라비(반딧불사슴)를 테이밍하면 빛점이 별자리로 이어지며 가락을 들려줘 별자리 가락을 배운다(루미 같은 변종인지는 상관없음).
//     전설을 듣기 전에 이미 길들였으면 전설을 듣는 순간 목장의 그 라비가 별 조각에 반응해 바로 배운다(사용자 답 1).
//   - 가락을 배운 뒤 별똥별 곁에서 직접 불면 별빛 숲으로 들어간다. 따로 보상은 없다(들어가는 것이 보상).
//   - 마무리: 천문대 마당에서 할머니의 관측 노트를 주워 미루에게 전하면 이야기가 끝난다(사용자 답 3, 보상 없음).
// 참고: 스타듀 밸리의 별똥별 밤(드문 밤 사건), 젤다 시간의 오카리나(정해진 가락으로 길 열기), 포켓몬 전설 이야기(이웃이 흘리는 옛 기록).
using System;
using System.Collections.Generic;
using Unity.Scripting.LifecycleManagement;

namespace BrambleSong.Logic
{
    public static class StarGroveRules
    {
        /// <summary>기능 스위치(작업 규칙 9번): 끄면 별똥별이 떨어지지 않고 미루도 별 이야기를 하지 않는다.</summary>
        public static readonly bool Enabled = true;

        /// <summary>숲 구역 번호의 시작. 서식지 구역 0~2 뒤에 붙인다(숲은 들어온 서식지에 딸린 특수 구역).</summary>
        public const int FirstZone = 3;
        /// <summary>숲 구역 수(반딧길 숲, 천문대 마당).</summary>
        public const int ZoneCount = 2;

        /// <summary>밤에 보통 구역(1·3구역)에 들어갈 때 별똥별이 떨어질 확률. 밤에 구역 두셋을 돌면 셋에 하나쯤 본다.</summary>
        public const double MeteorChance = 0.15;
        /// <summary>
        /// 별똥별이 떨어지기 시작하는 목동 레벨 = 별 지역(8번째 지역)이 열리는 레벨(사용자 12-18 "별빛 숲은 Lv15부터", 기획서).
        /// 미루의 귀띔도 이때부터라 그 전에 반딧불사슴을 길들여 두면 전설을 듣는 순간 바로 가락을 배운다.
        /// </summary>
        public static int MinLevel { get { return ShepherdLevelRules.RegionLevels[ShepherdLevelRules.RegionLevels.Length - 1]; } }
        /// <summary>별똥별 곁에서 별 조각을 줍는 거리(타일).</summary>
        public const double PickRange = 2.5;

        /// <summary>전설 속 "작은 빛을 단 라비". 테이밍하면(전설을 들은 뒤) 별자리 가락을 가르쳐 준다.</summary>
        public const string KeyLabi = "deer";

        /// <summary>별자리 가락: 반짝 떨림으로 시작해 떨림으로 끝나는 네 토막(별 속성이 좋아하는 토막 = 떨림).</summary>
        [NoAutoStaticsCleanup] // 바뀌지 않는 표라 빠른 Play에서 남아도 된다
        private static readonly PhraseKind[] constellation = { PhraseKind.Trill, PhraseKind.Swell, PhraseKind.Fall, PhraseKind.Trill };

        public static PhraseKind[] ConstellationPhrase()
        {
            return (PhraseKind[])constellation.Clone();
        }

        public static bool IsGroveZone(int zone)
        {
            return zone >= FirstZone && zone < FirstZone + ZoneCount;
        }

        /// <summary>숲 구역의 이름 번역 키(region.observatory.zone0·1).</summary>
        public static string ZoneNameKey(int zone)
        {
            return RegionZoneRules.ZoneNameKey(NewRegion.Observatory, zone - FirstZone);
        }

        // ---------- 별똥별 ----------

        /// <summary>
        /// 이 구역에 들어올 때 별똥별이 떨어지는지. 밤, 보통 구역(숲 아님), 목동 레벨이 되면 MeteorChance.
        /// 같은 날·서식지·구역이면 같은 결과(다시 들어가 다시 굴리기 막기, 버그 재현용 씨앗).
        /// </summary>
        public static bool MeteorFalls(HabitatSpec habitat, VisitContext ctx)
        {
            if (!Enabled || habitat == null || ctx == null) return false;
            if (habitat.Map == null) return false; // 구역이 아닌 옛 한 판(구역을 끈 경우)에는 숲 구역이 이어지지 않는다
            if (IsGroveZone(habitat.Zone)) return false;
            // 2구역은 늘 라비가 돌아다니는 구역(밤엔 반딧불 합창)이라 별똥별이 그 자리를 빼앗지 않는다.
            if (habitat.Zone == HabitatEventRules.RoamingZone) return false;
            if (ctx.ForceMeteor) return true; // 시험용(F11): 시간·레벨·확률 무시
            if (ctx.Time != TimeSlot.Night) return false;
            if (ctx.ShepherdLevel < MinLevel) return false;
            var rng = new SeededRandom(EncounterRules.Mix(EncounterRules.Seed(ctx.Day, ctx.Time, habitat.Id) * 53 + habitat.Zone * 7121 + 4049));
            return rng.NextDouble() < MeteorChance;
        }

        /// <summary>별똥별 곁에서 길을 열 수 있는지: 별자리 가락을 배웠다.</summary>
        public static bool CanOpen(SaveData save)
        {
            return save != null && save.StarMelodyKnown;
        }

        /// <summary>
        /// 별똥별 곁에 왔을 때 보여 줄 말: 0 별 조각을 주웠다(첫 발견), 1 미루에게 보여 줄 때, 2 전설의 라비가 없음, 3 열 수 있음.
        /// </summary>
        public static MeteorHint HintAt(SaveData save)
        {
            if (save == null) return MeteorHint.CanOpen;
            if (!save.StarFragment) return MeteorHint.Fragment;
            if (CanOpen(save)) return MeteorHint.CanOpen;
            return save.StarLegendHeard ? MeteorHint.NeedKeyLabi : MeteorHint.ShowMiru;
        }

        /// <summary>첫 별똥별에서 줍는 별 조각 수.</summary>
        public const int FragmentCount = 1;

        /// <summary>첫 별똥별: 별 조각을 줍는다. 처음 주웠으면 true(알림·저장).</summary>
        public static bool PickFragment(SaveData save)
        {
            if (save == null || save.StarFragment) return false;
            save.StarFragment = true;
            return true;
        }

        /// <summary>별똥별 곁에서 별자리 가락을 끝까지 불렀다: 별빛 숲에 들어간다(들어간 횟수만 센다).</summary>
        public static void Opened(SaveData save)
        {
            if (save != null) save.StarGroveVisits++;
        }

        /// <summary>
        /// 라비를 테이밍했다: 전설을 들은 뒤 열쇠 라비(반딧불사슴)면 별자리 가락을 배운다. 처음 배웠으면 true(알림·저장).
        /// 변종(루미)이든 아니든 같은 종이면 된다.
        /// </summary>
        public static bool OnTamed(SaveData save, string speciesId)
        {
            if (!Enabled || save == null || speciesId != KeyLabi) return false;
            if (!save.StarLegendHeard || save.StarMelodyKnown) return false;
            save.StarMelodyKnown = true;
            return true;
        }

        /// <summary>열쇠 라비를 이미 길들였는지(도감에 길들임으로 적힘).</summary>
        public static bool HasTamedKeyLabi(SaveData save)
        {
            if (save == null || save.Dex == null) return false;
            foreach (var d in save.Dex)
                if (d != null && d.Caught && d.SpeciesId == KeyLabi) return true;
            return false;
        }

        /// <summary>천문대 마당(숲 2구역)에 처음 들어왔다: 할머니의 관측 노트를 줍는다. 처음 주웠으면 true.</summary>
        public static bool FindNote(SaveData save, int zone)
        {
            if (!Enabled || save == null || zone != FirstZone + 1 || save.StarNoteFound) return false;
            save.StarNoteFound = true;
            return true;
        }

        // ---------- 이웃 미루의 서브 이야기 ----------

        /// <summary>미루가 지금 할 별 이야기 줄의 번역 키. 없으면 null. first면 귀띔 줄 맨 앞에 둔다.</summary>
        public static string MiruLine(SaveData save, out bool first)
        {
            first = false;
            if (!Enabled || save == null) return null;
            // 별 조각을 가져왔으면 전설을 한 번 들려준다(가장 새 소식이라 맨 앞).
            // 열쇠 라비를 이미 길들였으면 목장의 그 라비가 조각에 반응하는 줄(이때 가락을 배운다, MarkMiruLine).
            if (save.StarFragment && !save.StarLegendHeard)
            {
                first = true;
                return HasTamedKeyLabi(save) ? "neighbor.miru.star.legend_ranch" : "neighbor.miru.star.legend";
            }
            // 마무리: 천문대 마당에서 주운 할머니의 관측 노트를 전한다.
            if (save.StarNoteFound && !save.StarNoteGiven) { first = true; return "neighbor.miru.star.note"; }
            if (save.StarNoteGiven) return "neighbor.miru.star.end";
            if (save.StarMelodyKnown) return "neighbor.miru.star.after";
            if (save.StarLegendHeard) return "neighbor.miru.star.remind";
            // 아직 별똥별을 못 봤으면, 별똥별이 떨어지기 시작하는 레벨부터 할머니 기록 이야기를 흘린다(암시).
            if (ShepherdLevelRules.Level(save) >= MinLevel) { first = !save.StarHintHeard; return "neighbor.miru.star.hint"; }
            return null;
        }

        /// <summary>미루가 별 이야기를 했다: 들은 것을 적는다. 적었으면 true(저장).</summary>
        public static bool MarkMiruLine(SaveData save, string key)
        {
            if (save == null || key == null) return false;
            if (key == "neighbor.miru.star.legend" && !save.StarLegendHeard) { save.StarLegendHeard = true; return true; }
            if (key == "neighbor.miru.star.legend_ranch" && !save.StarLegendHeard)
            {
                save.StarLegendHeard = true;
                save.StarMelodyKnown = true;
                return true;
            }
            if (key == "neighbor.miru.star.note" && !save.StarNoteGiven) { save.StarNoteGiven = true; return true; }
            if (key == "neighbor.miru.star.hint" && !save.StarHintHeard) { save.StarHintHeard = true; return true; }
            return false;
        }

        /// <summary>
        /// 퀘스트 진행을 한곳에서 읽는 창구(QuestLogRules). 미루의 귀띔을 듣거나 별 조각을 줍기 전이면 false.
        /// 단계: 1 별똥별 찾기, 2 미루에게 보여 주기, 3 전설의 라비, 4 별똥별 곁에서 별자리 가락(들어간 뒤에는 숲 둘러보기), 5 노트 전하기.
        /// </summary>
        public static bool Status(SaveData save, out QuestStatus q)
        {
            q = new QuestStatus { Id = "star", TitleKey = "quest.star.title", StepCount = 5 };
            if (!Enabled || save == null || !(save.StarHintHeard || save.StarFragment)) return false;
            if (save.StarNoteGiven) { q.Step = 5; q.Done = true; q.TodoKey = "quest.star.done"; }
            else if (save.StarNoteFound) { q.Step = 5; q.TodoKey = "quest.star.todo.note"; }
            else if (save.StarMelodyKnown) { q.Step = 4; q.TodoKey = save.StarGroveVisits > 0 ? "quest.star.todo.explore" : "quest.star.todo.open"; }
            else if (save.StarLegendHeard) { q.Step = 3; q.TodoKey = "quest.star.todo.labi"; }
            else if (save.StarFragment) { q.Step = 2; q.TodoKey = "quest.star.todo.miru"; }
            else { q.Step = 1; q.TodoKey = "quest.star.todo.find"; }
            return true;
        }

        // ---------- 숲 안 ----------

        [NoAutoStaticsCleanup] // 한 번 만들면 바뀌지 않는 표라 빠른 Play에서 남아도 된다
        private static Dictionary<int, HabitatSpec> specs;

        /// <summary>숲 구역 하나(들어온 서식지 id를 그대로 쓴다: 저장·나들이 결과가 그 서식지 몫). 같은 구역은 늘 같은 모양.</summary>
        public static HabitatSpec Spec(HabitatSpec source, int zone)
        {
            if (specs == null) specs = new Dictionary<int, HabitatSpec>();
            if (!IsGroveZone(zone)) zone = FirstZone;
            int key = (int)source.Id * 10 + zone;
            HabitatSpec spec;
            if (specs.TryGetValue(key, out spec)) return spec;
            int k = zone - FirstZone;
            var rz = RegionZoneRules.Build(NewRegion.Observatory, k, ZoneCount);
            foreach (var e in rz.Exits)
            {
                e.ToHabitat = source.Id;
                if (e.Kind != ZoneExitKind.Village) e.ToZone = FirstZone + e.ToZone;
            }
            // 상징 자리(천문대·별자리 돌) 칸에는 덤불을 두지 않는다.
            var taken = new List<GridPoint>();
            foreach (var l in rz.Landmarks) taken.AddRange(RegionZoneRules.LandmarkCells(l));
            var spots = ZoneRules.PickSpotsLoosening(rz.Map, rz.Exits, taken, ZoneRules.SpotsPerZone, 5);
            ZoneOpenings.Apply(rz.Map, source.Id, zone); // 덤불 자리를 고른 뒤에 연다(자리가 바뀌지 않게)
            var danger = new double[source.DangerByTime.Length];
            // 숲은 늘 밤: 들어온 서식지의 밤 위험도를 절반으로(별빛이 밝아 덜 위험하다).
            for (int i = 0; i < danger.Length; i++) danger[i] = source.DangerByTime[(int)TimeSlot.Night] * 0.5;
            spec = new HabitatSpec
            {
                Id = source.Id,
                Zone = zone,
                Spots = spots.ToArray(),
                Gates = new GateSpot[0],
                DangerByTime = danger,
                FierceIds = FierceOf(source.Id),
                Map = rz.Map,
                Landmarks = rz.Landmarks.ToArray(),
                Exits = rz.Exits.ToArray(),
                Entrance = new GridPoint(rz.Exits[0].At.X, 1),
                SpotKinds = null,
                SpotShow = null,
                // 오늘 주운 자리 번호(서식지 안 0~99)와 겹치지 않게 멀리 떨어진 번호를 쓴다. 숲은 다시 들어와도 다시 생기지 않는다(그날 한 번).
                SpotOffset = SpotOffsetBase + k * ZoneRules.SpotStride,
                GateOffset = 0,
            };
            specs[key] = spec;
            return spec;
        }

        /// <summary>숲 덤불의 "오늘 주운 자리" 번호 시작. 서식지 번호 × 100과 겹치지 않는 큰 수.</summary>
        public const int SpotOffsetBase = 10000;

        /// <summary>숲에서 돌아다니는 사나운 라비: 그림자표범 + 숲에서만 나오는 운석코뿔소·전갈자리전갈(12-20).</summary>
        [NoAutoStaticsCleanup] // 바뀌지 않는 표라 빠른 Play에서 남아도 된다
        public static readonly string[] FierceIds = { "panther", "rhino", "scorpion" };

        private static string[] FierceOf(HabitatId source)
        {
            return FierceIds;
        }

        /// <summary>들어온 서식지의 난이도에 맞춘 등급 상한(빈터 ★2, 샘가 ★3, 늪 ★4, 동굴 ★5).</summary>
        public static int MaxGradeFor(HabitatId source)
        {
            return Math.Min(6, 2 + (int)source);
        }

        /// <summary>
        /// 숲에 나올 수 있는 라비: 별 속성 라비, 그리고 들어온 서식지까지의 서식지에 사는 밤 라비.
        /// 밤 라비는 들어온 서식지 등급 상한까지. 별 라비는 숲의 주인이라 상한을 따지지 않는다(별 라비가 ★4라 이른 서식지에서 하나도 안 나왔다).
        /// 숲에서만 사는 라비(GroveOnly, 12-20)는 2구역 상한을 들어온 서식지 상한 + 1로 둔다(빈터 ★3 … 동굴 ★6):
        /// 들어온 서식지가 어려울수록 높은 별라비(★6 전설은 동굴에서 들어온 숲 2구역)가 나온다(사용자 "난이도에 따라 랜덤 분배").
        /// 모두 목동 레벨이 그 등급 추천 레벨에 닿아야 한다. 사나운·우두머리·전설은 뺀다. Id 순.
        /// </summary>
        public static List<MonsterSpec> Pool(HabitatId source, int shepherdLevel)
        {
            int maxGrade = MaxGradeFor(source);
            int groveMax = maxGrade + 1;
            var ids = new List<string>(MonsterCatalog.All.Keys);
            ids.Sort(StringComparer.Ordinal);
            var pool = new List<MonsterSpec>();
            foreach (var id in ids)
            {
                var s = MonsterCatalog.All[id];
                if (s.IsFierce || s.IsTrailBoss || s.IsLegend) continue;
                if (shepherdLevel < ShepherdLevelRules.RecommendedLevel(s.Grade)) continue;
                if (s.GroveOnly)
                {
                    if (s.Grade <= groveMax) pool.Add(s);
                    continue;
                }
                if (s.Habitats.Length == 0) continue;
                bool star = ElementRules.ElementOf(s.Id) == LabiElement.Star;
                if (!star && s.Grade > maxGrade) continue;
                bool night = s.Times.Length == 0 || Array.IndexOf(s.Times, TimeSlot.Night) >= 0;
                bool near = false;
                foreach (var h in s.Habitats) if ((int)h <= (int)source) { near = true; break; }
                if (star || (night && near)) pool.Add(s);
            }
            return pool;
        }

        /// <summary>별 속성 라비가 뽑힐 무게 배수(별빛 숲이라 별 라비가 잘 나온다).</summary>
        public const int StarWeight = 4;

        /// <summary>
        /// 숲 구역의 방문 계획: 숨은 라비 하나 + 나머지 덤불은 빈 덤불. 1구역은 등급 상한 아래 라비 위주, 2구역은 상한까지.
        /// 날씨·시간 조건은 따지지 않는다(숲은 늘 맑은 밤하늘).
        /// </summary>
        public static VisitPlan PlanVisit(HabitatSpec grove, VisitContext ctx)
        {
            var rng = new SeededRandom(EncounterRules.Mix(EncounterRules.Seed(ctx.Day, TimeSlot.Night, grove.Id) * 61 + grove.Zone * 104723 + 17));
            var plan = new VisitPlan { Habitat = grove.Id, Time = TimeSlot.Night };
            var spots = new List<GridPoint>(grove.Spots);
            var pool = Pool(grove.Id, ctx.ShepherdLevel);
            int maxGrade = MaxGradeFor(grove.Id);
            if (grove.Zone == FirstZone)
            {
                // 숲에서만 사는 라비는 1구역에서 들어온 서식지 상한까지만(★6 전설은 2구역에서만).
                var easier = pool.FindAll(s => s.GroveOnly ? s.Grade <= maxGrade : (s.Grade < maxGrade || ElementRules.ElementOf(s.Id) == LabiElement.Star));
                if (easier.Count > 0) pool = easier;
            }
            if (pool.Count > 0 && spots.Count > 0)
            {
                int total = 0;
                foreach (var s in pool) total += Weight(s, ctx.CaughtSpecies);
                double roll = rng.NextDouble() * total;
                MonsterSpec pick = pool[pool.Count - 1];
                foreach (var s in pool)
                {
                    roll -= Weight(s, ctx.CaughtSpecies);
                    if (roll < 0) { pick = s; break; }
                }
                plan.TargetId = pick.Id;
                int i = (int)(rng.NextDouble() * spots.Count);
                plan.TargetSpot = spots[i];
                spots.RemoveAt(i);
            }
            foreach (var p in spots) plan.Traces.Add(new FaintTrace { Spot = p, SpeciesId = null });
            double danger = grove.Danger(TimeSlot.Night);
            if (EncounterRules.PartyHas(ctx.CompanionSpecies, CompanionAbility.Ward)) danger *= EncounterRules.WardFierceMultiplier;
            if (!FierceGateRules.Allows(grove.Id, ctx.ShepherdLevel)) danger = 0;
            // 숲의 사나운 라비는 등급이 높아 추천 레벨이 되기 전에는 나오지 않는다. 셋 중 레벨이 닿는 것에서 고른다.
            var fierceOk = new List<string>();
            foreach (var id in grove.FierceIds)
            {
                var f = MonsterCatalog.Get(id);
                if (f != null && ctx.ShepherdLevel >= ShepherdLevelRules.RecommendedLevel(f.Grade)) fierceOk.Add(id);
            }
            if (fierceOk.Count == 0) danger = 0;
            if (rng.NextDouble() < danger)
            {
                plan.FierceAt = 6 + rng.NextDouble() * 8;
                plan.FierceId = fierceOk[Math.Min(fierceOk.Count - 1, (int)(rng.NextDouble() * fierceOk.Count))];
            }
            return plan;
        }

        /// <summary>별 라비는 StarWeight배, 못 길들인 라비는 두 배. ★6 전설 별라비는 귀해서 별 배수를 받지 않는다.</summary>
        public static int Weight(MonsterSpec s, ICollection<string> caught)
        {
            int w = caught != null && caught.Contains(s.Id) ? 1 : 2;
            if (ElementRules.ElementOf(s.Id) == LabiElement.Star && s.Grade < 6) w *= StarWeight;
            return w;
        }
    }

    /// <summary>별똥별 곁에서 보여 줄 말 종류.</summary>
    public enum MeteorHint { Fragment = 0, ShowMiru = 1, NeedKeyLabi = 2, CanOpen = 3 }
}
