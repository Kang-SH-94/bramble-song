// 역할: 악기 공방 화면(벽에 걸린 악기 + 고른 악기 액자 + 아래 단추)의 칸 배치와, 칸 하나가 지금 어떤 상태인지 정하는 규칙.
// 붙이는 곳: 없음 (엔진 없는 규칙 코드). WorkshopWallView가 쓰고, WorkshopLayoutTests가 여러 화면 비율에서 겹침·넘침을 검사한다.
using System;

namespace BrambleSong.Logic
{
    public sealed class WorkshopLayout
    {
        /// <summary>벽 자리: 0 피리, 1 하프, 2 북(WorkshopSlotRules.Order), 3 폭풍 방울(퀘스트 동안만).</summary>
        public const int Instruments = 3, Bell = 3, Slots = 4;
        public const int MaxCosts = 6;
        private const int BoardW = 592;

        public UiRect Board, Shelf, Coins, Frame, Name, Picture, Range, BigPicture, Desc, SoundHead, Hint, Go, Costs, Songs, Grow;
        public int SignX, SignY;
        public readonly UiRect[] Pictures = new UiRect[Slots], Names = new UiRect[Slots], Tags = new UiRect[Slots], Hits = new UiRect[Slots];
        public readonly UiRect[] Medals = new UiRect[InstrumentVersionRules.Count], MedalTexts = new UiRect[InstrumentVersionRules.Count];

        public static WorkshopLayout For(int w, int h, bool bell)
        {
            var o = new WorkshopLayout();
            // 넓은 화면에서는 벽과 액자가 멀어지지 않게 가운데 960칸 안에 모은다(오두막 상점과 같다)
            int x = Math.Max(0, (w - 960) / 2), y = (h - 540) / 2;
            o.Board = new UiRect(x + 26, y + 76, BoardW, 392);
            o.SignX = o.Board.X + BoardW / 2;
            o.SignY = y + 4;
            // 방울이 없을 때는 악기 셋을 벽 가운데로 넓게 편다
            int first = bell ? 88 : 116, step = bell ? 164 : 180;
            for (int i = 0; i < Instruments; i++) o.Slot(i, o.Board.X + first + i * step, y, 156, 84, 334);
            int bx = o.Board.Right - 49;
            o.Slot(Bell, bx, y, 90, 226, 192);
            for (int i = 0; i < Instruments; i++) o.Pictures[i] = new UiRect(o.Hits[i].X - 4, y + 92, 164, 256);
            o.Shelf = new UiRect(bx - 43, y + 330, 86, 12);
            o.Pictures[Bell] = new UiRect(bx - 38, o.Shelf.Y - 76, 76, 76);

            o.Songs = new UiRect(x + 22, y + 484, 196, 40);
            o.Grow = new UiRect(o.Songs.Right + 14, o.Songs.Y, 196, 40);

            o.Frame = new UiRect(x + 652, y + 62, 290, 430);
            o.Coins = new UiRect(o.Frame.Right - 108, y + 14, 108, 28);
            int fx = o.Frame.X + 27, fw = o.Frame.W - 54, fy = o.Frame.Y;
            o.Name = new UiRect(fx + 10, fy + 30, fw - 20, 28);
            o.Picture = new UiRect(o.Frame.X + (o.Frame.W - 104) / 2, fy + 60, 104, 104);
            o.Range = new UiRect(fx, fy + 168, fw, 22);
            o.SoundHead = new UiRect(fx, fy + 196, fw, 17);
            for (int i = 0; i < o.Medals.Length; i++)
            {
                int cx = fx + fw / 2 + (i - 1) * 80;
                o.Medals[i] = new UiRect(cx - 24, fy + 218, 48, 48);
                o.MedalTexts[i] = new UiRect(cx - 40, fy + 268, 80, 16);
            }
            o.BigPicture = new UiRect(o.Frame.X + (o.Frame.W - 160) / 2, fy + 64, 156, 156);
            o.Desc = new UiRect(fx + 8, fy + 230, fw - 16, 50);
            o.Costs = new UiRect(fx, fy + 288, fw, 60);
            o.Go = new UiRect(fx, fy + 352, fw, 44);
            o.Hint = new UiRect(fx, fy + 397, fw, 16);
            return o;
        }

        private void Slot(int i, int cx, int y, int w, int hitTop, int hitH)
        {
            Names[i] = new UiRect(cx - w / 2, y + 354, w, 24);
            Tags[i] = new UiRect(cx - w / 2, y + 386, w, 20);
            Hits[i] = new UiRect(cx - w / 2, y + hitTop, w, hitH);
        }

        /// <summary>드는 것 한 칸(그림, 가진 수/필요한 수, 모자란 수). 개수가 몇이든 가운데로 모은다. 첫 칸(멜)은 수가 네 자리라 조금 넓다.</summary>
        public UiRect Cost(int i, int count)
        {
            const int gap = 2, wider = 10;
            int w = Math.Min(46, (Costs.W - wider - gap * (count - 1)) / Math.Max(1, count)), total = count * w + wider + gap * (count - 1);
            int x = Costs.X + (Costs.W - total) / 2;
            return i == 0 ? new UiRect(x, Costs.Y, w + wider, Costs.H) : new UiRect(x + wider + i * (w + gap), Costs.Y, w, Costs.H);
        }
    }

    /// <summary>벽에 걸린 것 하나의 상태. 표·단추·어둡기를 모두 이것으로 정한다.</summary>
    public enum WorkshopSlotState
    {
        /// <summary>안 가졌고 지금 만들 수 있다.</summary>
        CanCraft = 0,
        /// <summary>안 가졌고 멜·재료가 모자라다.</summary>
        ShortCraft = 1,
        /// <summary>안 가졌고 공방 레벨이 모자라다.</summary>
        LockedCraft = 2,
        /// <summary>가졌고 지금 다듬을 수 있다.</summary>
        CanRefine = 3,
        ShortRefine = 4,
        /// <summary>가졌고 목동 레벨이 모자라 아직 못 다듬는다.</summary>
        LockedRefine = 5,
        /// <summary>가졌고 더 다듬을 것이 없다.</summary>
        Done = 6
    }

    public static class WorkshopSlotRules
    {
        /// <summary>벽에 거는 차례: 처음부터 가진 피리, 공방 1레벨 하프, 2레벨 북.</summary>
        public static readonly Instrument[] Order = { Instrument.Flute, Instrument.Harp, Instrument.Drum };

        public static WorkshopSlotState StateOf(SaveData save, Instrument i)
        {
            if (!save.OwnedInstruments.Contains(i))
                switch (VillageRules.CheckCraft(save, i))
                {
                    case UpgradeResult.Done: return WorkshopSlotState.CanCraft;
                    case UpgradeResult.NeedsWorkshop: return WorkshopSlotState.LockedCraft;
                    default: return WorkshopSlotState.ShortCraft;
                }
            if (!BuildingRules.RefineOpen) return WorkshopSlotState.Done;
            switch (BuildingRules.CheckInstrumentGrade(save, i))
            {
                case UpgradeResult.Done: return WorkshopSlotState.CanRefine;
                case UpgradeResult.MaxLevel: return WorkshopSlotState.Done;
                case UpgradeResult.NotEnoughCoins:
                case UpgradeResult.NotEnoughMaterials: return WorkshopSlotState.ShortRefine;
                default: return WorkshopSlotState.LockedRefine;
            }
        }

        public static bool Owned(WorkshopSlotState s) { return s >= WorkshopSlotState.CanRefine; }
        public static bool Ready(WorkshopSlotState s) { return s == WorkshopSlotState.CanCraft || s == WorkshopSlotState.CanRefine; }
        public static bool Short(WorkshopSlotState s) { return s == WorkshopSlotState.ShortCraft || s == WorkshopSlotState.ShortRefine; }

        /// <summary>처음 열었을 때 골라 둘 것: 지금 만들 수 있는 것 → 다듬을 수 있는 것 → 피리.</summary>
        public static int FirstPick(WorkshopSlotState[] states, int count)
        {
            for (int i = 0; i < count; i++) if (states[i] == WorkshopSlotState.CanCraft) return i;
            for (int i = 0; i < count; i++) if (states[i] == WorkshopSlotState.CanRefine) return i;
            return 0;
        }
    }
}
