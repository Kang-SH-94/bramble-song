// 역할: 서식지의 "우연한 사건"을 정한다. 들를 때 가끔 노래하는 돌이 놓이거나, 괴물 무리가 서식지를 가로질러 지나간다.
// 붙이는 곳: 없음 (엔진 없는 규칙 코드). 화면 쪽은 HabitatEvents가 그림·소리·입력을 붙인다.
// 왜: 같은 서식지라도 들를 때마다 다른 일이 생겨 다시 가 볼 맛을 준다(슬레이 더 스파이어의 ? 방 참고).
//     둘 다 이 게임의 핵심(가락, 살금살금 다가가기)을 짧게 써 보는 일이다. 같은 날·시간대·서식지면 같은 사건(맵 씨앗).
using System;
using System.Collections.Generic;

namespace BrambleSong.Logic
{
    /// <summary>사건 종류. 저장·번역 키에 쓰므로 숫자를 직접 적고 끝에만 더한다.</summary>
    public enum HabitatEventKind { None = 0, SingingStone = 1, PassingHerd = 2, LostOne = 3, FireflyChoir = 4, StarMeteor = 5, NaraeHill = 6 }

    public sealed class HabitatEventPlan
    {
        public HabitatEventKind Kind;
        /// <summary>노래하는 돌 자리 / 무리가 나타나는 칸.</summary>
        public GridPoint At;
        /// <summary>무리가 걸어 나가는 칸.</summary>
        public GridPoint To;
        /// <summary>노래하는 돌이 부르는 가락 토막 순서(목동이 같은 순서로 따라 분다).</summary>
        public PhraseKind[] Phrase = new PhraseKind[0];
        /// <summary>무리가 좋아하는 토막. 이 토막으로 꾀면 두 배로 끌린다.</summary>
        public PhraseKind HerdFavorite;
        /// <summary>길 잃은 괴물이 우는 가락(같은 토막으로 대답하면 따라온다)과 돌아갈 덤불 번호.</summary>
        public PhraseKind LostCall;
        public int LostHomeSpot = -1;
        public string HerdSpecies;
        public int HerdCount;
        /// <summary>들어온 뒤 몇 초에 무리가 나타나는지.</summary>
        public double HerdAt;
        /// <summary>무리가 걷는 길(칸). 땅 규칙(막힌 칸)을 지킨다.</summary>
        public List<GridPoint> HerdPath;
    }

    public sealed class EventReward
    {
        public int Coins;
        public readonly List<MaterialCost> Materials = new List<MaterialCost>();
        /// <summary>무리를 지켜보다 알아낸 좋아하는 악기(도감에 적힘). 이미 알던 괴물이면 false.</summary>
        public bool LearnedInstrument;
    }

    /// <summary>무리를 꾀었을 때 가끔 따라오는 덤(사용자: 2·3번도 넣되 랜덤하게).</summary>
    public struct HerdBonus
    {
        /// <summary>한 마리가 뒤처져 가까운 덤불에 숨는다 → 좋아하는 악기로 불러내 달래 길들일 수 있다.</summary>
        public bool Straggler;
        /// <summary>무리가 오늘 숨은 라비가 있는 덤불 쪽을 바라본다 → 그 덤불이 한동안 흔들린다.</summary>
        public bool Hint;
    }

    public static class HabitatEventRules
    {
        /// <summary>들를 때 사건이 생길 확률. 흔적 길(열에 여섯)과 겹치면 할 일이 넘치지 않게 둘 다 반쯤.</summary>
        public const double Chance = 0.45;
        /// <summary>무리가 목동의 가락을 듣는 거리(타일).</summary>
        public const double LureRange = 6;
        /// <summary>무리를 꾀어 다가오게 하는 데 필요한 끌림. 좋아하는 토막은 2, 다른 토막은 1.</summary>
        public const int LureNeeded = 4;
        /// <summary>길 잃은 괴물: 이 거리(타일) 안에서 대답해야 듣고, 이 거리 안에 둥지 덤불이 오면 돌아간 것으로 친다.</summary>
        public const double LostHearRange = 4;
        public const double LostHomeRange = 2.5;
        /// <summary>길 잃은 괴물과 둥지 덤불 사이 최소 거리(타일). 데려다주는 길이 짧으면 재미가 없다.</summary>
        public const double LostMinTrip = 12;
        /// <summary>노래하는 돌을 따라 부르다 이만큼 틀리면 돌이 조용해진다(그 방문 동안).</summary>
        public const int StoneTries = 3;
        /// <summary>
        /// 기능 스위치: 켜면 노래하는 돌은 조용해지지 않고 맞힐 때까지 다시 불러 준다.
        /// 첫 연주를 배우는 튜토리얼 같은 자리라 성공할 때까지 해 보게 한다(사용자 요청).
        /// </summary>
        public static readonly bool StoneRetryUntilSuccess = true;
        /// <summary>틀린 칸을 빨갛게 보여 주고 돌이 다시 부르기 전까지 쉬는 시간(초). 바로 다시 부르면 무엇이 틀렸는지 못 본다.</summary>
        public const double StoneWrongPause = 1.4;

        /// <summary>이만큼 틀렸을 때 돌이 조용해지는지(그 방문 동안).</summary>
        public static bool StoneGivesUp(int misses)
        {
            if (StoneRetryUntilSuccess) return false;
            return misses >= StoneTries;
        }
        /// <summary>이 거리 안에서 뛰면 무리가 놀라 달아난다.</summary>
        public const double StartleRange = 5;

        /// <summary>날이 갈수록 가락이 조금 길어진다(토막 3 → 4 → 5개).</summary>
        public static int PhraseLength(int day)
        {
            return day <= 3 ? 3 : day <= 7 ? 4 : 5;
        }

        /// <summary>무리를 꾈 때 토막 하나가 주는 끌림.</summary>
        public static int LureGain(HabitatEventPlan plan, PhraseKind kind)
        {
            return kind == plan.HerdFavorite ? 2 : 1;
        }

        /// <summary>
        /// 무리에게 토막 하나를 들려줬을 때 실제로 차는 하트 수. 이미 들려준 토막은 0, 좋아하는 토막은 되풀이해도 2.
        /// 왜: 같은 키만 눌러도 되면 키가 넷일 까닭이 없다(사용자 지적). 네 토막을 하나씩 들려주면 좋아하는 토막을 몰라도 꼭 찬다.
        /// </summary>
        public static int HerdGain(HabitatEventPlan plan, PhraseKind kind, bool heardBefore)
        {
            return heardBefore && kind != plan.HerdFavorite ? 0 : LureGain(plan, kind);
        }

        /// <summary>그 자리 한 칸을 막는 사건인지(땅에 박힌 돌, 서 있는 사람). 화면(HabitatEvents)과 통행 검사가 같은 표를 쓴다.</summary>
        public static bool BlocksCell(HabitatEventKind kind)
        {
            return kind == HabitatEventKind.SingingStone || kind == HabitatEventKind.StarMeteor || kind == HabitatEventKind.NaraeHill;
        }

        public static HabitatEventPlan Plan(HabitatSpec habitat, HabitatLayout layout, VisitContext ctx, IList<GridPoint> avoid)
        {
            // 나래의 언덕: 퀘스트가 걸린 밤에는 다른 사건보다 먼저(우연에 막혀 이야기가 멈추지 않게).
            if (ctx.NaraeSings)
            {
                var hill = NaraeHill(habitat, layout, ctx, avoid);
                if (hill != null) return hill;
            }
            // 별똥별(별빛 숲 입구)은 밤에 드물게, 다른 사건보다 먼저. 따로 굴려서 안 떨어진 밤의 사건은 예전과 같다.
            if (StarGroveRules.MeteorFalls(habitat, ctx))
            {
                var meteor = Meteor(habitat, layout, ctx, avoid);
                if (meteor != null) return meteor;
            }
            var rng = new SeededRandom(unchecked(EncounterRules.Seed(ctx.Day, ctx.Time, habitat.Id) * 29 + 11 + habitat.Zone * 389));
            // 튜토리얼에서 돌의 노래를 아직 못 배웠으면 이 구역에 돌을 꼭 놓는다(확률·시간대와 상관없이). 놓을 자리가 없으면 평소대로.
            if (ctx.NeedStoneSong)
            {
                var must = Stone(habitat, layout, ctx, avoid, rng);
                if (must != null) return must;
            }
            bool roaming = habitat.Map != null && habitat.Zone == RoamingZone;
            if (!roaming && rng.NextDouble() >= Chance) return null;
            // 무리는 밝을 때(아침·낮), 노래하는 돌은 아무 때나. 밤에 무리가 지나가면 잘 안 보인다.
            // 길 잃은 괴물은 밤이 아닐 때(밤에는 둥지에 들어가 있다).
            bool herdOk = ctx.Time == TimeSlot.Morning || ctx.Time == TimeSlot.Day;
            bool lostOk = ctx.Time != TimeSlot.Night;
            // 반딧불 합창은 저녁·밤만(어두워야 반딧불이 보인다).
            bool fireflyOk = ctx.Time == TimeSlot.Evening || ctx.Time == TimeSlot.Night;
            if (roaming)
            {
                // 2구역에는 늘 라비가 돌아다닌다: 밝을 때 지나가는 무리, 어두울 때 반딧불 합창.
                var roam = herdOk ? Herd(habitat, layout, ctx, rng) : Firefly(habitat, layout, avoid, rng);
                if (roam != null) return roam;
            }
            double r = rng.NextDouble();
            if (herdOk && r < 0.34) return Herd(habitat, layout, ctx, rng);
            if (lostOk && r >= 0.67) return Lost(habitat, layout, avoid, rng);
            if (fireflyOk && r < 0.4) return Firefly(habitat, layout, avoid, rng);
            return Stone(habitat, layout, ctx, avoid, rng);
        }

        /// <summary>돌아다니는 라비가 늘 있는 구역 번호(2구역). 다른 구역은 반쯤 우연한 사건이 생긴다.</summary>
        public const int RoamingZone = 1;

        /// <summary>별똥별이 떨어진 자리: 입구에서 먼 트인 땅. 곁에서 별자리 가락을 따라 부르면 별빛 숲 길이 열린다.</summary>
        private static HabitatEventPlan Meteor(HabitatSpec habitat, HabitatLayout layout, VisitContext ctx, IList<GridPoint> avoid)
        {
            var rng = new SeededRandom(EncounterRules.Mix(EncounterRules.Seed(ctx.Day, ctx.Time, habitat.Id) * 59 + habitat.Zone * 977 + 3));
            var cell = OpenBlockerCell(habitat, layout, avoid, rng, 3);
            if (!cell.HasValue) return null;
            return new HabitatEventPlan { Kind = HabitatEventKind.StarMeteor, At = cell.Value, Phrase = StarGroveRules.ConstellationPhrase() };
        }

        /// <summary>나래가 숨어 노래하는 자리. 입구에서 걸어 닿고 옆 칸(고슴도치 자리)도 트인 곳. 간격을 줄여 가며 꼭 찾는다.</summary>
        private static HabitatEventPlan NaraeHill(HabitatSpec habitat, HabitatLayout layout, VisitContext ctx, IList<GridPoint> avoid)
        {
            for (double gap = 3; gap >= 1; gap--)
            {
                var rng = new SeededRandom(EncounterRules.Mix(EncounterRules.Seed(ctx.Day, ctx.Time, habitat.Id) * 83 + 17));
                for (int i = 0; i < 24; i++)
                {
                    var cell = OpenBlockerCell(habitat, layout, avoid, rng, gap);
                    if (!cell.HasValue) break;
                    if (layout.IsBlocked(cell.Value.X + 1, cell.Value.Y) || layout.IsBlocked(cell.Value.X + 2, cell.Value.Y) || layout.IsBlocked(cell.Value.X, cell.Value.Y - 1)) continue;
                    return new HabitatEventPlan { Kind = HabitatEventKind.NaraeHill, At = cell.Value, Phrase = NaraeSongRules.HillMelody() };
                }
            }
            return null;
        }

        /// <summary>반딧불 합창: 토막 네 가지를 모두 들려주면 반딧불이 다 켜진다.</summary>
        public const double FireflyRange = 4;

        /// <summary>가락을 heard가지 들려주었을 때 환하게 켜진 반딧불 수. 가락마다 적어도 한 마리는 더 켜지고 다 들려주면 모두 켜진다.</summary>
        public static int FirefliesLit(int heard, int phrases, int count)
        {
            return count * Math.Min(heard, phrases) / phrases;
        }

        private static HabitatEventPlan Firefly(HabitatSpec habitat, HabitatLayout layout, IList<GridPoint> avoid, SeededRandom rng)
        {
            var cell = OpenCell(habitat, layout, avoid, rng, 3);
            if (!cell.HasValue) return null;
            return new HabitatEventPlan { Kind = HabitatEventKind.FireflyChoir, At = cell.Value };
        }

        /// <summary>막는 물건(돌·사람) 둘레로 비워 둘 칸 수. 2면 어느 쪽으로든 두 칸 폭으로 돌아서 지나간다.</summary>
        public const int BlockerClearance = 2;

        /// <summary>
        /// 길을 막는 물건을 놓을 자리. 둘레 BlockerClearance칸이 모두 트인 곳만 고른다.
        /// 왜: 트인 칸이면 어디든 골랐더니 길목 한가운데 노래하는 돌이 서서 길이 막히거나 몸을 비집고 지나가야 했다(통행로 검사 12-25).
        /// 두 칸 여유가 있는 자리가 없는 좁은 구역은 한 칸 여유까지 본다. 그것도 없으면 놓지 않는다(길이 먼저다).
        /// </summary>
        private static GridPoint? OpenBlockerCell(HabitatSpec habitat, HabitatLayout layout, IList<GridPoint> avoid, SeededRandom rng, double gap)
        {
            for (int clear = BlockerClearance; clear >= 1; clear--)
            {
                var cell = OpenCell(habitat, layout, avoid, rng, gap, clear);
                if (cell.HasValue) return cell;
            }
            return null;
        }

        private static bool ClearAround(HabitatLayout layout, int x, int y, int clear)
        {
            for (int v = -clear; v <= clear; v++)
                for (int u = -clear; u <= clear; u++)
                    if (layout.IsBlocked(x + u, y + v)) return false;
            return true;
        }

        /// <summary>입구에서 걸어갈 수 있고 덤불·막힌 자리·피할 곳에서 gap칸 넘게 떨어진, 입구에서 8칸 넘는 칸 하나.</summary>
        private static GridPoint? OpenCell(HabitatSpec habitat, HabitatLayout layout, IList<GridPoint> avoid, SeededRandom rng, double gap, int clear = 0)
        {
            var reach = TrailRules.ReachableFrom(layout, habitat.Entrance);
            var e = habitat.Entrance;
            var cands = new List<GridPoint>();
            for (int y = 4; y < HabitatCatalog.Height - 3; y++)
                for (int x = 4; x < HabitatCatalog.Width - 4; x++)
                {
                    if (!reach[x, y]) continue;
                    if (TrailRules.Dist(x, y, e.X, e.Y) < 8) continue;
                    if (!Far(habitat.Spots, x, y, gap)) continue;
                    if (!FarFromGates(habitat, x, y, gap)) continue;
                    if (avoid != null && !Far(avoid, x, y, gap)) continue;
                    if (clear > 0 && !ClearAround(layout, x, y, clear)) continue;
                    cands.Add(new GridPoint(x, y));
                }
            if (cands.Count == 0) return null;
            return cands[(int)(rng.NextDouble() * cands.Count)];
        }

        /// <summary>반딧불 합창 보상: 멜 조금(효과는 화면 쪽이 준다: 숨은 덤불이 어디서든 흔들림).</summary>
        public static EventReward FireflyReward(SaveData save)
        {
            var r = new EventReward { Coins = 3 };
            Apply(save, r);
            return r;
        }

        private static HabitatEventPlan Lost(HabitatSpec habitat, HabitatLayout layout, IList<GridPoint> avoid, SeededRandom rng)
        {
            var pool = CommonSpecies(habitat);
            if (pool.Count == 0) return null;
            var at = OpenCell(habitat, layout, avoid, rng, 3);
            if (!at.HasValue) return null;
            var plan = new HabitatEventPlan { Kind = HabitatEventKind.LostOne, At = at.Value };
            plan.HerdSpecies = pool[(int)(rng.NextDouble() * pool.Count)];
            plan.LostCall = (PhraseKind)(int)(rng.NextDouble() * 4);
            // 둥지 덤불: 멀리 있는 덤불 중 하나(데려다주는 길이 생기게).
            var homes = new List<int>();
            for (int i = 0; i < habitat.Spots.Length; i++)
                if (TrailRules.Dist(habitat.Spots[i].X, habitat.Spots[i].Y, plan.At.X, plan.At.Y) >= LostMinTrip) homes.Add(i);
            if (homes.Count == 0) return null;
            plan.LostHomeSpot = homes[(int)(rng.NextDouble() * homes.Count)];
            return plan;
        }

        /// <summary>서식지의 흔한(사납지도 드물지도 않은) 괴물. 이름 순으로 정렬해 씨앗이 같으면 같은 괴물.</summary>
        private static List<string> CommonSpecies(HabitatSpec habitat)
        {
            var ids = new List<string>(MonsterCatalog.All.Keys);
            ids.Sort(StringComparer.Ordinal);
            var pool = new List<string>();
            foreach (var id in ids)
            {
                var s = MonsterCatalog.All[id];
                if (!s.IsFierce && !s.IsRare && Array.IndexOf(s.Habitats, habitat.Id) >= 0) pool.Add(id);
            }
            return pool;
        }

        /// <summary>길 잃은 괴물을 둥지에 데려다줬을 때: 좋아하는 악기를 알게 되고 멜 조금, 그 서식지 재료 하나.</summary>
        public static EventReward LostReward(SaveData save, HabitatId habitat, string speciesId, IRandom random)
        {
            var r = new EventReward { Coins = 5 };
            var dex = save.DexFor(speciesId);
            if (!dex.KnowsInstrument)
            {
                dex.KnowsInstrument = true;
                r.LearnedInstrument = true;
            }
            var mats = BuildingRules.MaterialsOf(habitat);
            r.Materials.Add(new MaterialCost(mats[(int)(random.NextDouble() * mats.Length)], 1));
            Apply(save, r);
            return r;
        }

        private static HabitatEventPlan Stone(HabitatSpec habitat, HabitatLayout layout, VisitContext ctx, IList<GridPoint> avoid, SeededRandom rng)
        {
            var reach = TrailRules.ReachableFrom(layout, habitat.Entrance);
            var e = habitat.Entrance;
            var cands = new List<GridPoint>();
            // 둘레가 트인 자리만(OpenBlockerCell과 같은 까닭: 길목 한가운데 서면 길이 좁아진다). 두 칸 여유가 없는 구역은 한 칸까지.
            for (int clear = BlockerClearance; clear >= 1 && cands.Count == 0; clear--)
            for (int y = 4; y < HabitatCatalog.Height - 3; y++)
                for (int x = 4; x < HabitatCatalog.Width - 4; x++)
                {
                    // 돌 아래 칸(서서 듣는 자리)도 트여 있어야 한다.
                    if (!reach[x, y] || !reach[x, y - 1]) continue;
                    if (TrailRules.Dist(x, y, e.X, e.Y) < 8) continue;
                    if (!Far(habitat.Spots, x, y, 4)) continue;
                    if (!FarFromGates(habitat, x, y, 4)) continue;
                    if (avoid != null && !Far(avoid, x, y, 4)) continue;
                    if (!ClearAround(layout, x, y, clear)) continue;
                    cands.Add(new GridPoint(x, y));
                }
            if (cands.Count == 0) return null;
            var plan = new HabitatEventPlan { Kind = HabitatEventKind.SingingStone, At = cands[(int)(rng.NextDouble() * cands.Count)] };
            int n = PhraseLength(ctx.Day);
            plan.Phrase = new PhraseKind[n];
            for (int i = 0; i < n; i++)
            {
                // 같은 토막이 두 번 이어지지 않게(따라 부르기 지루하지 않고, 몇 번 불었는지 헷갈리지 않게).
                PhraseKind k;
                do k = (PhraseKind)(int)(rng.NextDouble() * 4);
                while (i >= 1 && k == plan.Phrase[i - 1]);
                plan.Phrase[i] = k;
            }
            return plan;
        }

        private static HabitatEventPlan Herd(HabitatSpec habitat, HabitatLayout layout, VisitContext ctx, SeededRandom rng)
        {
            var pool = CommonSpecies(habitat);
            if (pool.Count == 0) return null;
            var plan = new HabitatEventPlan { Kind = HabitatEventKind.PassingHerd };
            plan.HerdSpecies = pool[(int)(rng.NextDouble() * pool.Count)];
            plan.HerdCount = 3 + (int)(rng.NextDouble() * 2);
            plan.HerdAt = 8 + rng.NextDouble() * 14;
            plan.HerdFavorite = (PhraseKind)(int)(rng.NextDouble() * 4);
            // 왼쪽 끝에서 오른쪽 끝으로(또는 반대로), 서식지 가운데 높이쯤을 가로지른다.
            bool leftToRight = rng.NextDouble() < 0.5;
            int y0 = 10 + (int)(rng.NextDouble() * 16), y1 = 10 + (int)(rng.NextDouble() * 16);
            GridPoint a, b;
            if (!EdgeCell(layout, habitat.Entrance, leftToRight ? 3 : HabitatCatalog.Width - 4, y0, leftToRight ? 1 : -1, out a)) return null;
            if (!EdgeCell(layout, habitat.Entrance, leftToRight ? HabitatCatalog.Width - 4 : 3, y1, leftToRight ? -1 : 1, out b)) return null;
            plan.At = a;
            plan.To = b;
            plan.HerdPath = layout.FindPath(a, b);
            return plan.HerdPath == null ? null : plan;
        }

        /// <summary>
        /// 가장자리 근처에서 막히지 않은 칸. 위아래로 찾고, 없으면 안쪽(inward 방향)으로 한 칸씩 들어가며 찾는다
        /// (구역은 가장자리가 숲·바위라 끝 열에 트인 칸이 없을 수 있다).
        /// </summary>
        private static bool EdgeCell(HabitatLayout layout, GridPoint entrance, int x, int y, int inward, out GridPoint cell)
        {
            for (int step = 0; step < 24; step++, x += inward)
                for (int d = 0; d < 12; d++)
                    for (int sign = -1; sign <= 1; sign += 2)
                    {
                        int yy = y + d * sign;
                        if (yy < 2 || yy >= HabitatCatalog.Height - 3) continue;
                        if (!layout.IsBlocked(x, yy) && layout.Reachable(entrance, new GridPoint(x, yy)))
                        {
                            cell = new GridPoint(x, yy);
                            return true;
                        }
                    }
            cell = default(GridPoint);
            return false;
        }

        /// <summary>따라 부르기: index번째 토막으로 pressed를 불었을 때 맞는지.</summary>
        public static bool EchoMatches(PhraseKind[] phrase, int index, PhraseKind pressed)
        {
            return index >= 0 && index < phrase.Length && phrase[index] == pressed;
        }

        /// <summary>노래하는 돌을 끝까지 따라 불렀을 때. 가락이 길수록 조금 더.</summary>
        public static EventReward StoneReward(SaveData save, HabitatId habitat, int phraseLength, IRandom random)
        {
            var r = new EventReward { Coins = 2 + phraseLength };
            var mats = BuildingRules.MaterialsOf(habitat);
            r.Materials.Add(new MaterialCost(mats[(int)(random.NextDouble() * mats.Length)], 2));
            Apply(save, r);
            return r;
        }

        /// <summary>무리를 가락으로 꾀었을 때: 그 괴물이 좋아하는 악기를 알게 된다. 이미 알면 떨어진 털 대신 멜.</summary>
        public static EventReward HerdReward(SaveData save, string speciesId)
        {
            var r = new EventReward();
            var dex = save.DexFor(speciesId);
            if (!dex.KnowsInstrument)
            {
                dex.KnowsInstrument = true;
                r.LearnedInstrument = true;
            }
            else r.Coins = 4;
            Apply(save, r);
            return r;
        }

        /// <summary>꾄 무리 가운데 한 마리가 남아 숨을 확률. 늘 나오면 무리가 "길들이기 자판기"가 되어 숨은 라비 찾기가 시시해진다.</summary>
        public const double StragglerChance = 0.25;
        /// <summary>무리가 숨은 라비 자리를 알려 줄 확률.</summary>
        public const double HintChance = 0.4;

        /// <summary>무리 덤을 굴린다(방문 난수라 같은 씨앗이면 같은 결과, 버그 재현용). 두 덤은 따로 굴려 함께 나올 수도 있다.</summary>
        public static HerdBonus RollHerdBonus(IRandom random)
        {
            var b = new HerdBonus();
            b.Straggler = random.NextDouble() < StragglerChance;
            b.Hint = random.NextDouble() < HintChance;
            return b;
        }

        private static void Apply(SaveData save, EventReward r)
        {
            save.Coins += r.Coins;
            foreach (var m in r.Materials) save.AddMaterial(m.Kind, m.Amount);
        }

        private static bool FarFromGates(HabitatSpec habitat, int x, int y, double min)
        {
            foreach (var g in habitat.Gates)
                if (TrailRules.Dist(x, y, g.At.X, g.At.Y) < min) return false;
            return true;
        }

        private static bool Far(IList<GridPoint> pts, int x, int y, double min)
        {
            for (int i = 0; i < pts.Count; i++)
                if (TrailRules.Dist(pts[i].X, pts[i].Y, x, y) < min) return false;
            return true;
        }
    }
}
