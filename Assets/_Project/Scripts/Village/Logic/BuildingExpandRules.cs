// 역할: 건물 짓기·넓히기 화면의 칸 배치(BuildingExpandLayout)와, 그 단계가 되면 새로 좋아지는 것 목록(BuildingExpandRules).
// 붙이는 곳: 없음 (엔진 없는 규칙 코드). BuildingExpandView가 쓰고, BuildingExpandTests가 겹침과 "규칙 표와 같은 값인지"를 검사한다.
// 왜: 효과를 한 줄 글로 적으면 무엇이 얼마나 느는지 안 읽혔다. 그림 하나 + 짧은 말 하나씩 나눠 보여 준다.
using System;
using System.Collections.Generic;

namespace BrambleSong.Logic
{
    public enum BuildingGainKind
    {
        /// <summary>목장에 둘 수 있는 라비 수(From → To).</summary>
        RanchSeats = 0,
        /// <summary>목장 작업대를 놓을 수 있는 수(From → To).</summary>
        WorkSlots = 1,
        /// <summary>목장 쉼터 하나(Id = RanchArea).</summary>
        Area = 2,
        /// <summary>만들 수 있게 되는 악기(Id = Instrument). 이미 가졌으면 나오지 않는다.</summary>
        Craft = 3,
        /// <summary>열리는 소리(Id = 소리 버전).</summary>
        Sound = 4,
        /// <summary>짝을 지어 알을 얻는다.</summary>
        Eggs = 5,
        /// <summary>루미가 나올 확률이 오르는 양(To = 퍼센트).</summary>
        LumiChance = 6,
        /// <summary>무대 라비 악단 자리(From → To).</summary>
        BandSeats = 7
    }

    public struct BuildingGain
    {
        public BuildingGainKind Kind;
        public int Id, From, To;
    }

    public static class BuildingExpandRules
    {
        /// <summary>level단계가 되면 바로 앞 단계보다 새로 좋아지는 것. 숫자는 모두 실제 규칙 함수에서 가져온다(글과 규칙이 어긋나지 않게).</summary>
        public static List<BuildingGain> Gains(BuildingId b, int level, SaveData save)
        {
            var list = new List<BuildingGain>();
            if (level < 1 || level > BuildingRules.MaxLevel) return list;
            int before = level - 1;
            switch (b)
            {
                case BuildingId.Ranch:
                    Add(list, BuildingGainKind.RanchSeats, before == 0 ? 0 : BuildingRules.RanchCapacity(before), BuildingRules.RanchCapacity(level));
                    if (RanchWorkRules.Enabled) Add(list, BuildingGainKind.WorkSlots, before == 0 ? 0 : RanchWorkRules.SlotsFor(before), RanchWorkRules.SlotsFor(level));
                    var old = BuildingRules.OpenAreas(before);
                    foreach (var a in BuildingRules.OpenAreas(level))
                        if (!old.Contains(a)) list.Add(new BuildingGain { Kind = BuildingGainKind.Area, Id = (int)a });
                    break;
                case BuildingId.Workshop:
                    foreach (var i in WorkshopSlotRules.Order)
                        if (BuildingRules.WorkshopLevelFor(i) == level && !save.OwnedInstruments.Contains(i)) list.Add(new BuildingGain { Kind = BuildingGainKind.Craft, Id = (int)i });
                    if (InstrumentVersionRules.Enabled)
                        for (int v = 1; v <= InstrumentVersionRules.Count; v++)
                            if (InstrumentVersionRules.WorkshopLevelFor(v) == level) list.Add(new BuildingGain { Kind = BuildingGainKind.Sound, Id = v });
                    break;
                case BuildingId.Nursery:
                    if (level == 1) list.Add(new BuildingGain { Kind = BuildingGainKind.Eggs });
                    Add(list, BuildingGainKind.LumiChance, Percent(before), Percent(level));
                    break;
                case BuildingId.Stage:
                    Add(list, BuildingGainKind.BandSeats, BandRules.SeatCount(before), BandRules.SeatCount(level));
                    break;
            }
            return list;
        }

        private static int Percent(int nurseryLevel) { return (int)Math.Round(BuildingRules.VariantBonus(nurseryLevel) * 100); }

        private static void Add(List<BuildingGain> list, BuildingGainKind kind, int from, int to)
        {
            if (to != from) list.Add(new BuildingGain { Kind = kind, From = from, To = to });
        }
    }

    public sealed class BuildingExpandLayout
    {
        /// <summary>한 단계에 좋아지는 것은 많아야 넷(목장: 자리, 작업대, 쉼터 둘).</summary>
        public const int MaxGains = 4, MaxCosts = 6;
        private const int CellW = 70, CellGap = 8;

        public UiRect Coins, Now, NowTag, Arrow, Next, NextTag, Alone, AloneTag, Gains, GainHead, GainNote, Costs, Go, Hint, Jobs;
        public readonly UiRect[] GainIcons = new UiRect[MaxGains], GainTexts = new UiRect[MaxGains];
        public int SignX, SignY;

        public static BuildingExpandLayout For(int w, int h)
        {
            var o = new BuildingExpandLayout();
            // 넓은 화면에서는 가운데 960칸 안에 모은다(공방·목장 화면과 같다)
            int x = Math.Max(0, (w - 960) / 2), y = (h - 540) / 2;
            o.SignX = x + 480;
            o.SignY = y + 4;
            o.Coins = new UiRect(x + 834, y + 14, 108, 28);
            o.Now = new UiRect(x + 66, y + 188, 230, 140);
            o.NowTag = new UiRect(x + 66, y + 338, 230, 22);
            o.Arrow = new UiRect(x + 306, y + 236, 62, 42);
            o.Next = new UiRect(x + 376, y + 102, 300, 228);
            o.NextTag = new UiRect(x + 376, y + 338, 300, 22);
            o.Alone = new UiRect(x + 190, y + 96, 360, 260);
            o.AloneTag = new UiRect(x + 190, y + 366, 360, 22);

            o.Gains = new UiRect(x + 698, y + 72, 244, 274);
            int gx = o.Gains.X + 16, gw = o.Gains.W - 32;
            o.GainHead = new UiRect(gx, o.Gains.Y + 14, gw, 17);
            for (int i = 0; i < MaxGains; i++)
            {
                int gy = o.Gains.Y + 38 + i * 47;
                o.GainIcons[i] = new UiRect(gx, gy, 42, 42);
                o.GainTexts[i] = new UiRect(gx + 52, gy + 9, gw - 52, 24);
            }
            o.GainNote = new UiRect(gx, o.Gains.Y + 228, gw, 36);

            o.Costs = new UiRect(x + 66, y + 378, 510, 84);
            o.Go = new UiRect(x + 610, y + 380, 332, 58);
            o.Hint = new UiRect(x + 610, y + 442, 332, 26);
            o.Jobs = new UiRect(x + 66, y + 484, 230, 40);
            return o;
        }

        /// <summary>좋아지는 것 종이. 한두 가지뿐이면 빈 종이가 크게 남지 않게 줄 수만큼만 편다.</summary>
        public UiRect GainPaper(int rows, bool note)
        {
            if (note) return Gains; // 설명 줄은 늘 종이 맨 아래에 있다
            int last = Math.Max(1, Math.Min(rows, MaxGains)) - 1;
            return new UiRect(Gains.X, Gains.Y, Gains.W, GainIcons[last].Bottom + 14 - Gains.Y);
        }

        /// <summary>드는 것 한 칸. 몇 가지든 종이 가운데로 모은다.</summary>
        public UiRect Cost(int i, int count)
        {
            int total = count * CellW + (count - 1) * CellGap;
            return new UiRect(Costs.X + (Costs.W - total) / 2 + i * (CellW + CellGap), Costs.Y + 12, CellW, 60);
        }
    }
}
