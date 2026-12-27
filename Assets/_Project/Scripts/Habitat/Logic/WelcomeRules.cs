// 역할: 마중 자리 규칙. 만났거나 흔적을 읽은 라비를 부품으로 초대하면, 그 라비가 제시간에 정해진 덤불에 꼭 와 있다.
// 붙이는 곳: 없음 (엔진 없는 규칙 코드). 초대 창(WelcomePicker), 지도(RegionMapPanel), 서식지(HabitatController), 가상 플레이(tools/PlaySim)가 함께 쓴다.
// 왜: 목장 작업대가 만드는 부품을 쓸 곳이 건물 올리기뿐이라 남아돌았고, 라비는 무작위로 나와 원하는 라비를 노려 만날 길이 없었다(사용자 12-27).
//     부품이 없다고 테이밍이 막히지는 않는다: 우연히 만나는 라비는 예전과 똑같이 나오고, 초대한 라비는 거기에 더해서 온다.
using System;
using System.Collections.Generic;

namespace BrambleSong.Logic
{
    /// <summary>차려 둔 마중 자리 하나(저장 칸, SaveData.WelcomeSpots).</summary>
    [Serializable]
    public sealed class WelcomeSpot
    {
        public string SpeciesId;
        /// <summary>HabitatId 숫자.</summary>
        public int Habitat;
        public int Zone;
        /// <summary>솜실·조율 결정을 더 놓아 루미가 올 확률을 올렸는지.</summary>
        public bool Lumi;
    }

    /// <summary>초대할 수 없는 까닭(위에서부터 먼저 알린다).</summary>
    public enum WelcomeBlock
    {
        None = 0,
        /// <summary>이미 이 라비의 자리가 있다.</summary>
        Placed = 1,
        /// <summary>좋아하는 악기가 없어 와도 부를 수 없다.</summary>
        NeedsInstrument = 2,
        /// <summary>자리를 더 차릴 수 없다(목장 레벨).</summary>
        NoSlot = 3,
        /// <summary>그 라비가 사는 지역에 이미 다른 라비의 자리가 있다.</summary>
        ZoneTaken = 4,
        NeedsParts = 5,
    }

    /// <summary>초대할 수 있는 라비 한 줄.</summary>
    public sealed class WelcomeOption
    {
        public MonsterSpec Spec;
        public HabitatId Habitat;
        public int Zone;
        public bool Caught;
        public WelcomeBlock Block;
    }

    /// <summary>초대한 라비가 지금 그 지역에 와 있는지.</summary>
    public enum WelcomeState
    {
        Here = 0,
        /// <summary>오는 시간대가 아니다.</summary>
        WrongTime = 1,
        /// <summary>오늘 놀라 달아나 내일 다시 온다.</summary>
        Startled = 2,
        /// <summary>함께 가야 할 동료가 없다.</summary>
        NeedsCompanion = 3,
        /// <summary>목장에 그 라비가 좋아하는 구역이 없다.</summary>
        NeedsRanchArea = 4,
        /// <summary>만났지만 목장이 가득 차 못 데려왔다. 화면에서만 쓰고 StateOf는 돌려주지 않는다.</summary>
        NoRoom = 5,
    }

    public static class WelcomeRules
    {
        /// <summary>기능 스위치. 끄면 지도 칸·창·자리가 모두 사라지고, 차려 둔 자리는 저장에만 남는다.</summary>
        public static readonly bool Enabled = true;

        /// <summary>한꺼번에 차릴 수 있는 가장 많은 자리(지금 목장 최고 레벨 3).</summary>
        public const int MaxSlots = 3;

        /// <summary>솜실·조율 결정을 놓은 자리에서 루미(색 다른 라비)일 확률. 그냥 만날 때는 RanchRules.WildVariantChance(0.03).</summary>
        public const double LumiChance = 0.2;

        // ── 드는 부품: 등급이 오를수록 새 작업대(엮기대, 돌 작업대, 조율대)가 필요하다. ★1·★2는 처음 받는 먹이밭만으로 되어 방법을 익힌다.
        // 다듬은 판은 받지 않는다: 가상 플레이에서 목장 2단계에 쓸 판이 모자라 이틀 늦어졌다. 늘 남아도는 먹이와 갈대 줄을 쓴다 ──
        private static readonly PartCost[][] Costs =
        {
            new[] { new PartCost(RanchPart.LabiFood, 4) },
            new[] { new PartCost(RanchPart.LabiFood, 6) },
            new[] { new PartCost(RanchPart.LabiFood, 8), new PartCost(RanchPart.ReedCord, 3) },
            new[] { new PartCost(RanchPart.LabiFood, 12), new PartCost(RanchPart.ReedCord, 4), new PartCost(RanchPart.ResoStone, 3) },
            new[] { new PartCost(RanchPart.LabiFood, 16), new PartCost(RanchPart.ResoStone, 5), new PartCost(RanchPart.TunedCrystal, 2) },
        };
        private static readonly PartCost[] LumiExtra = { new PartCost(RanchPart.Yarn, 2), new PartCost(RanchPart.TunedCrystal, 1) };

        public static PartCost[] CostOf(MonsterSpec s) { return Costs[Math.Max(0, Math.Min(Costs.Length - 1, s.Grade - 1))]; }

        /// <summary>루미가 올 확률을 올리는 데 더 드는 부품.</summary>
        public static PartCost[] LumiCost { get { return LumiExtra; } }

        /// <summary>목장 레벨만큼 차릴 수 있다: 목장을 키울 까닭이 하나 더 생긴다.</summary>
        public static int SlotsFor(int ranchLevel) { return Math.Max(0, Math.Min(MaxSlots, ranchLevel)); }

        public static int Slots(SaveData save) { return SlotsFor(save.LevelOf(BuildingId.Ranch)); }

        /// <summary>마중 자리를 쓸 수 있는지: 목장이 있고(부품을 만드는 곳), 초대할 라비를 하나라도 안다.</summary>
        public static bool Available(SaveData save)
        {
            if (!Enabled || save == null || Slots(save) == 0) return false;
            if (List(save).Count > 0) return true;
            foreach (var s in MonsterCatalog.All.Values)
            {
                HabitatId h; int z;
                if (Invitable(save, s) && FindZone(save, s, out h, out z) != ZoneFind.None) return true;
            }
            return false;
        }

        public static List<WelcomeSpot> List(SaveData save)
        {
            if (save.WelcomeSpots == null) save.WelcomeSpots = new List<WelcomeSpot>();
            return save.WelcomeSpots;
        }

        public static WelcomeSpot At(SaveData save, HabitatId habitat, int zone)
        {
            if (!Enabled || save == null) return null;
            foreach (var w in List(save)) if (w.Habitat == (int)habitat && w.Zone == zone) return w;
            return null;
        }

        public static bool InHabitat(SaveData save, HabitatId habitat)
        {
            if (!Enabled || save == null) return false;
            foreach (var w in List(save)) if (w.Habitat == (int)habitat) return true;
            return false;
        }

        public static WelcomeSpot Of(SaveData save, string speciesId)
        {
            if (!Enabled || save == null) return null;
            foreach (var w in List(save)) if (w.SpeciesId == speciesId) return w;
            return null;
        }

        /// <summary>초대할 수 있는 종류인지: 사나운 라비·우두머리·별빛 숲 라비는 초대로 오지 않는다. 레벨이 모자란 등급도 아직.</summary>
        private static bool Invitable(SaveData save, MonsterSpec s)
        {
            if (s.IsFierce || s.IsTrailBoss || s.GroveOnly) return false;
            if (s.IsLegend && !EncounterRules.AllFriendsCaught(CaughtIds(save))) return false;
            return true;
        }

        private enum ZoneFind { None, Free, Taken }

        /// <summary>
        /// 자리를 차릴 지역. 만났거나 흔적을 읽은 지역 가운데 빈 곳, 없으면(옛 저장처럼 친구인데 만난 곳이 안 적힘) 살 수 있는 가 본 지역.
        /// 플레이어에게 지역까지 고르게 하지 않는다: 고를 것이 라비 하나면 끝난다.
        /// </summary>
        private static ZoneFind FindZone(SaveData save, MonsterSpec s, out HabitatId habitat, out int zone)
        {
            var found = ZoneFind.None;
            habitat = s.Habitats.Length > 0 ? s.Habitats[0] : HabitatId.Glade;
            zone = 0;
            int level = ShepherdLevelRules.Level(save);
            bool caught = IsCaught(save, s.Id);
            for (int pass = 0; pass < (caught ? 2 : 1); pass++)
            {
                foreach (var h in s.Habitats)
                {
                    if (!EncounterRules.LevelAllows(s, h, level)) continue;
                    for (int z = EncounterRules.MinZoneOf(s); z < ZoneRules.ZonesPerHabitat; z++)
                    {
                        if (!ZoneMemoryRules.CanFastTravel(save, h, z)) continue;
                        if (pass == 0 && !ZoneMemoryRules.HasMet(save, h, z, s.Id) && !TraceRestRules.IsTraced(save, h, z, s.Id)) continue;
                        bool taken = At(save, h, z) != null;
                        if (found != ZoneFind.None && taken) continue;
                        habitat = h;
                        zone = z;
                        if (!taken) return ZoneFind.Free;
                        found = ZoneFind.Taken;
                    }
                }
            }
            return found;
        }

        /// <summary>
        /// 모습과 이름을 보여 줘도 되는 라비인지: 친구가 됐거나 어디서든 만났다. 흔적만 읽은 라비는 그림자와 "???"로 가린다
        /// (만나기 전에 누구인지 다 보이면 만나는 재미가 없다, 사용자 12-27).
        /// </summary>
        public static bool IsKnown(SaveData save, string speciesId)
        {
            if (IsCaught(save, speciesId)) return true;
            if (save.ZoneMemories == null) return false;
            foreach (var m in save.ZoneMemories) if (m != null && m.Met != null && m.Met.Contains(speciesId)) return true;
            return false;
        }

        /// <summary>초대할 수 있는 라비 모두. 아직 친구가 아닌 라비, 쉬운 등급 차례.</summary>
        public static List<WelcomeOption> Options(SaveData save)
        {
            var list = new List<WelcomeOption>();
            if (!Enabled) return list;
            foreach (var s in MonsterCatalog.All.Values)
            {
                if (!Invitable(save, s)) continue;
                var o = new WelcomeOption { Spec = s, Caught = IsCaught(save, s.Id) };
                var placed = Of(save, s.Id);
                if (placed != null)
                {
                    o.Habitat = (HabitatId)placed.Habitat;
                    o.Zone = placed.Zone;
                    o.Block = WelcomeBlock.Placed;
                }
                else
                {
                    var find = FindZone(save, s, out o.Habitat, out o.Zone);
                    if (find == ZoneFind.None) continue;
                    o.Block = !save.OwnedInstruments.Contains(s.LikedInstrument) ? WelcomeBlock.NeedsInstrument
                        : List(save).Count >= Slots(save) ? WelcomeBlock.NoSlot
                        : find == ZoneFind.Taken ? WelcomeBlock.ZoneTaken
                        : !CanAfford(save, s, false) ? WelcomeBlock.NeedsParts : WelcomeBlock.None;
                }
                list.Add(o);
            }
            list.Sort(Compare);
            return list;
        }

        private static int Compare(WelcomeOption a, WelcomeOption b)
        {
            bool pa = a.Block == WelcomeBlock.Placed, pb = b.Block == WelcomeBlock.Placed;
            if (pa != pb) return pa ? -1 : 1;
            if (a.Caught != b.Caught) return a.Caught ? 1 : -1;
            if (a.Spec.Grade != b.Spec.Grade) return a.Spec.Grade.CompareTo(b.Spec.Grade);
            return string.CompareOrdinal(a.Spec.Id, b.Spec.Id);
        }

        public static bool CanAfford(SaveData save, MonsterSpec s, bool lumi)
        {
            foreach (RanchPart p in Enum.GetValues(typeof(RanchPart)))
                if (RanchWorkRules.PartCount(save, p) < Need(s, p, lumi)) return false;
            return true;
        }

        /// <summary>그 부품이 모두 몇 개 드는지(전설은 조율 결정이 두 쪽에 다 들어 더해서 센다).</summary>
        public static int Need(MonsterSpec s, RanchPart part, bool lumi)
        {
            int n = 0;
            foreach (var c in CostOf(s)) if (c.Kind == part) n += c.Amount;
            if (lumi) foreach (var c in LumiExtra) if (c.Kind == part) n += c.Amount;
            return n;
        }

        /// <summary>모자란 부품 하나(없으면 null). 만드는 작업대가 아직 없는 부품을 먼저 알린다: 기다려도 안 생기니 지어야 한다.</summary>
        public static RanchPart? MissingPart(SaveData save, MonsterSpec s, bool lumi)
        {
            RanchPart? found = null;
            foreach (RanchPart p in Enum.GetValues(typeof(RanchPart)))
            {
                if (RanchWorkRules.PartCount(save, p) >= Need(s, p, lumi)) continue;
                if (RanchWorkRules.StationOf(save, RanchWorkRules.RecipeOfPart(p).Kind) == null) return p;
                if (found == null) found = p;
            }
            return found;
        }

        /// <summary>자리를 차린다. 화면이 검사를 빠뜨려도 여기서 다시 막는다. 안 되면 null이고 부품은 그대로다.</summary>
        public static WelcomeSpot Place(SaveData save, string speciesId, bool lumi)
        {
            foreach (var o in Options(save))
            {
                if (o.Spec.Id != speciesId) continue;
                if (o.Block != WelcomeBlock.None || !CanAfford(save, o.Spec, lumi)) return null;
                Pay(save, o.Spec, lumi, -1);
                var w = new WelcomeSpot { SpeciesId = speciesId, Habitat = (int)o.Habitat, Zone = o.Zone, Lumi = lumi };
                List(save).Add(w);
                return w;
            }
            return null;
        }

        /// <summary>자리를 치운다. 든 부품을 모두 돌려준다: 잘못 고른 것을 겁내지 않고 바꾸게.</summary>
        public static bool Clear(SaveData save, WelcomeSpot w)
        {
            if (w == null || !List(save).Remove(w)) return false;
            var s = MonsterCatalog.Get(w.SpeciesId);
            if (s != null) Pay(save, s, w.Lumi, 1);
            return true;
        }

        /// <summary>초대한 라비와 친구가 됐다: 자리를 비운다(부품은 쓴 것).</summary>
        public static void Befriended(SaveData save, WelcomeSpot w)
        {
            if (w != null) List(save).Remove(w);
        }

        private static void Pay(SaveData save, MonsterSpec s, bool lumi, int sign)
        {
            foreach (var c in CostOf(s)) RanchWorkRules.AddPart(save, c.Kind, sign * c.Amount);
            if (lumi) foreach (var c in LumiExtra) RanchWorkRules.AddPart(save, c.Kind, sign * c.Amount);
        }

        /// <summary>그 시간대에 와 있는지. 날씨는 따지지 않는다(초대의 좋은 점). 여러 까닭이면 가장 오래 걸리는 것부터 알린다.</summary>
        public static WelcomeState StateOf(WelcomeSpot w, VisitContext ctx, TimeSlot time)
        {
            var s = MonsterCatalog.Get(w.SpeciesId);
            if (s == null) return WelcomeState.WrongTime;
            if (s.RequiredArea != RanchArea.None && !ctx.RanchAreas.Contains(s.RequiredArea)) return WelcomeState.NeedsRanchArea;
            if (ctx.FledToday.Contains(EncounterRules.FledKey((HabitatId)w.Habitat, s.Id))) return WelcomeState.Startled;
            if (s.RequiredCompanionId != null && !ctx.CompanionSpecies.Contains(s.RequiredCompanionId)) return WelcomeState.NeedsCompanion;
            return ComesAt(s, time) ? WelcomeState.Here : WelcomeState.WrongTime;
        }

        public static bool ComesAt(MonsterSpec s, TimeSlot time) { return s.Times.Length == 0 || Array.IndexOf(s.Times, time) >= 0; }

        /// <summary>
        /// 초대한 라비가 숨는 덤불 번호: 그 라비가 좋아하는 숨는 곳 가운데 입구에서 가까운 자리라 늘 같은 덤불이다.
        /// keep(쉬고 깨어난 덤불 등 비워 두어야 할 칸)과 겹칠 때만 다음 가까운 덤불을 쓴다.
        /// </summary>
        public static int BushIndex(HabitatSpec habitat, string speciesId, GridPoint? keep = null)
        {
            var want = ZoneRules.PreferredSpot(speciesId);
            int best = -1, bestScore = int.MaxValue;
            for (int i = 0; i < habitat.Spots.Length; i++)
            {
                var p = habitat.Spots[i];
                if (keep.HasValue && keep.Value.X == p.X && keep.Value.Y == p.Y) continue;
                int d = Math.Abs(p.X - habitat.Entrance.X) + Math.Abs(p.Y - habitat.Entrance.Y);
                // 들어서자마자 발밑이면 찾아가는 맛이 없고, 놀라 달아나기 쉽다. 좋아하는 숨는 곳은 10칸까지 더 걸어도 고른다.
                int score = d + (d < MinWalk ? 1000 : 0) + (habitat.KindOf(i) == want ? 0 : 10);
                if (score < bestScore) { bestScore = score; best = i; }
            }
            return best;
        }

        private const int MinWalk = 8;

        /// <summary>
        /// 방문 계획에 초대한 라비를 더한다. 우연히 숨은 라비는 그대로 두고, 같은 덤불이면 그 라비를 다른 덤불로 옮긴다.
        /// 우연히도 같은 라비가 숨을 차례였으면 둘이 되지 않게 초대한 자리 하나로 합친다. here면 VisitPlan.GuestId가 채워진다.
        /// </summary>
        public static void AddGuest(VisitPlan plan, HabitatSpec habitat, WelcomeSpot w, bool here, GridPoint? keep = null)
        {
            int bush = BushIndex(habitat, w.SpeciesId, keep);
            if (bush < 0) return;
            plan.GuestSpot = habitat.Spots[bush];
            plan.HasGuestSpot = true;
            if (!here) return;
            plan.GuestId = w.SpeciesId;
            if (plan.TargetId == w.SpeciesId)
            {
                // 같은 라비 둘이면 하나를 놀라게 했을 때 다른 하나가 어떻게 되는지 헷갈린다.
                if (!Same(plan.TargetSpot, plan.GuestSpot)) plan.Traces.Add(new FaintTrace { Spot = plan.TargetSpot, SpeciesId = null });
                plan.TargetId = null;
            }
            else if (plan.TargetId != null && Same(plan.TargetSpot, plan.GuestSpot))
            {
                FaintTrace empty = null;
                foreach (var t in plan.Traces) if (!Same(t.Spot, plan.GuestSpot) && (empty == null || empty.SpeciesId != null && t.SpeciesId == null)) empty = t;
                if (empty != null)
                {
                    plan.TargetSpot = empty.Spot;
                    plan.Traces.Remove(empty);
                }
            }
            plan.Traces.RemoveAll(t => Same(t.Spot, plan.GuestSpot));
            // 와 있는 라비가 다른 덤불에서 "밤에 다시 와요"라고 말하지 않게.
            foreach (var t in plan.Traces) if (t.SpeciesId == w.SpeciesId) t.SpeciesId = null;
        }

        private static bool Same(GridPoint a, GridPoint b) { return a.X == b.X && a.Y == b.Y; }

        /// <summary>
        /// 자리 그림(돗자리)을 놓을 칸: 덤불 곁의 트인 땅. 길·물·덤불·재료·막힌 자리·출구를 비키고, 나무 잎이나 꽃에 가리지 않는 곳을 먼저 고른다.
        /// 그림은 지나갈 수 있어 길을 막지 않는다. 어느 곳도 안 되면 null(그림 없이 이름표만 띄운다).
        /// </summary>
        public static GridPoint? MatCell(HabitatSpec habitat, HabitatLayout layout, GridPoint bush)
        {
            GridPoint? best = null;
            double bestScore = double.MaxValue;
            for (int dy = -4; dy <= 4; dy++)
                for (int dx = -5; dx <= 5; dx++)
                {
                    int x = bush.X + dx, y = bush.Y + dy;
                    double d = Math.Sqrt(dx * dx + dy * dy);
                    if (d < 2 || !Free(habitat, layout, x, y)) continue;
                    double score = Math.Abs(d - 2.3) + Cover(layout, x, y) * 3;
                    if (score >= bestScore) continue;
                    bestScore = score;
                    best = new GridPoint(x, y);
                }
            return best;
        }

        /// <summary>차림이 놓인 칸을 막아도 되는지: 둘레 여덟 칸이 모두 트여 있으면 옆으로 돌아갈 수 있다.</summary>
        public static bool CanBlock(HabitatLayout layout, GridPoint c)
        {
            for (int dy = -1; dy <= 1; dy++)
                for (int dx = -1; dx <= 1; dx++)
                    if (layout.IsBlocked(c.X + dx, c.Y + dy)) return false;
            return true;
        }

        private static bool Free(HabitatSpec h, HabitatLayout layout, int x, int y)
        {
            // 돗자리는 가로 두 칸쯤이라 양옆 칸도 트여 있어야 한다.
            for (int i = -1; i <= 1; i++)
                if (layout.IsBlocked(x + i, y) || (h.Map != null && h.Map.At(x + i, y) != ZoneTerrain.Open)) return false;
            if (Near(h.Spots, x, y, 1) || Near(h.Nodes, x, y, 1) || (h.SpotShow != null && Near(h.SpotShow, x, y, 1))) return false;
            foreach (var g in h.Gates) if (Math.Abs(g.At.X - x) <= 3 && Math.Abs(g.At.Y - y) <= 2) return false;
            foreach (var e in h.Exits) if (Math.Abs(e.At.X - x) <= 3 && Math.Abs(e.At.Y - y) <= 3) return false;
            foreach (var l in h.Landmarks) if (Math.Abs(l.At.X - x) <= 4 && Math.Abs(l.At.Y - y) <= 4) return false;
            return !(h.HasClearSpot && Math.Abs(h.ClearSpot.X - x) <= 1 && Math.Abs(h.ClearSpot.Y - y) <= 1);
        }

        private static bool Near(GridPoint[] all, int x, int y, int r)
        {
            foreach (var p in all) if (Math.Abs(p.X - x) <= r && Math.Abs(p.Y - y) <= r) return true;
            return false;
        }

        /// <summary>이 칸을 가리거나 겹치는 장식 수: 아래쪽 나무(잎이 위로 세 칸 솟음)와 같은 자리 꽃·갈대.</summary>
        private static int Cover(HabitatLayout layout, int x, int y)
        {
            int n = 0;
            foreach (var p in layout.Props)
            {
                int dx = Math.Abs(p.At.X - x), dy = y - p.At.Y;
                if (p.Kind == PropKind.Tree ? dx <= 2 && dy >= 0 && dy <= 4 : dx <= 1 && dy >= -1 && dy <= 1) n++;
            }
            return n;
        }

        private static bool IsCaught(SaveData save, string id)
        {
            foreach (var d in save.Dex) if (d.Caught && d.SpeciesId == id) return true;
            return false;
        }

        private static List<string> CaughtIds(SaveData save)
        {
            var list = new List<string>();
            foreach (var d in save.Dex) if (d.Caught) list.Add(d.SpeciesId);
            return list;
        }
    }
}
