// 역할: 의뢰 게시판 화면(코르크판에 핀으로 꽂은 의뢰 쪽지 셋 + 고른 의뢰 액자)과 수집 기록 화면(메달 진열장)의 칸 배치.
// 붙이는 곳: 없음 (엔진 없는 규칙 코드). RequestBoardView·MilestoneShelfView가 쓰고, RequestBoardLayoutTests가 겹침·넘침을 검사한다.
using System;

namespace BrambleSong.Logic
{
    public sealed class RequestBoardLayout
    {
        public const int Notes = RequestRules.MaxOpen, NoteW = 176, NoteH = 262, MaxRewards = 4;
        private static readonly int[] NoteX = { 46, 230, 414 }, NoteY = { 126, 140, 124 };
        /// <summary>쪽지가 살짝 기운 각도(도). 사람이 손으로 꽂은 것처럼 서로 다르게.</summary>
        public static readonly float[] Tilt = { -2.2f, 1.4f, -1f };

        public UiRect Board, Coins, Friends, Records, Empty;
        public readonly UiRect[] Note = new UiRect[Notes];
        public int SignX, SignY;
        // 오른쪽 액자
        public UiRect Frame, Name, Person, Item, Count, Goal, RewardHead, Go, Swap, SwapNote;
        // 건넨 뒤: 같은 액자에 고맙다는 인사
        public UiRect ThanksPerson, ThanksText, Hearts, HeartText, ThanksHead;
        private int rewardX, rewardW, rewardY, thanksY;

        public static RequestBoardLayout For(int w, int h)
        {
            var o = new RequestBoardLayout();
            // 넓은 화면에서는 가운데 960칸 안에 모은다(공방·목장 화면과 같다)
            int x = Math.Max(0, (w - 960) / 2), y = (h - 540) / 2;
            o.SignX = x + 317;
            o.SignY = y + 4;
            o.Board = new UiRect(x + 34, y + 86, 568, 372);
            for (int i = 0; i < Notes; i++) o.Note[i] = new UiRect(x + NoteX[i], y + NoteY[i], NoteW, NoteH);
            o.Empty = new UiRect(x + 158, y + 200, 320, 120);
            o.Friends = new UiRect(x + 22, y + 486, 182, 40);
            o.Records = new UiRect(o.Friends.Right + 12, o.Friends.Y, 206, 40);

            o.Frame = new UiRect(x + 644, y + 62, 298, 430);
            o.Coins = new UiRect(o.Frame.Right - 108, y + 14, 108, 28);
            int fx = o.Frame.X + 29, fw = o.Frame.W - 58, fy = o.Frame.Y;
            o.Name = new UiRect(fx + 2, fy + 26, fw - 4, 27);
            o.Person = new UiRect(fx, fy + 56, 134, 144);
            o.Item = new UiRect(fx + 146, fy + 78, 84, 76);
            o.Count = new UiRect(fx + 140, fy + 160, 96, 26);
            o.Goal = new UiRect(fx, fy + 208, fw, 22);
            o.RewardHead = new UiRect(fx, fy + 238, fw, 17);
            o.rewardX = fx;
            o.rewardW = fw;
            o.rewardY = fy + 260;
            o.Go = new UiRect(fx, fy + 326, fw, 42);
            o.Swap = new UiRect(fx + 16, fy + 373, fw - 32, 32);
            o.SwapNote = new UiRect(fx, fy + 278, fw, 42);

            o.ThanksPerson = new UiRect(fx + 30, fy + 56, fw - 60, 150);
            o.ThanksText = new UiRect(fx, fy + 212, fw, 26);
            o.Hearts = new UiRect(fx + (fw - 195) / 2, fy + 242, 195, 18);
            o.HeartText = new UiRect(fx, fy + 264, fw, 20);
            o.ThanksHead = new UiRect(fx, fy + 294, fw, 17);
            o.thanksY = fy + 320;
            return o;
        }

        /// <summary>받는 것 한 칸(그림 + 아래 글). 몇 가지든 가운데로 모은다.</summary>
        public UiRect Reward(int i, int count, bool thanks)
        {
            int cw = Math.Min(96, rewardW / Math.Max(1, count));
            return new UiRect(rewardX + (rewardW - cw * count) / 2 + i * cw, thanks ? thanksY : rewardY, cw, 60);
        }
    }

    public sealed class MilestoneShelfLayout
    {
        public const int Columns = 6, MedalSize = 80, RingSteps = 24, StepX = 95;
        /// <summary>널빤지 이음매 첫 자리: 메달과 이름 글 사이를 지나가게.</summary>
        public const int FirstSeam = FirstCenter + StepX / 2;
        private const int FirstCenter = 52, StepY = 121;

        public UiRect Board, Coins, Threads, BackToBoard, ClaimAll, Frame, Picture, Name, Bar, RewardHead, Go;
        public UiRect[] Medals, Texts, Hits;
        public int SignX, SignY;
        private int rewardX, rewardW, rewardY;

        public static MilestoneShelfLayout For(int w, int h, int count)
        {
            var o = new MilestoneShelfLayout();
            int x = Math.Max(0, (w - 960) / 2), y = (h - 540) / 2;
            o.SignX = x + 317;
            o.SignY = y + 4;
            o.Board = new UiRect(x + 29, y + 80, 578, 384);
            o.Medals = new UiRect[count];
            o.Texts = new UiRect[count];
            o.Hits = new UiRect[count];
            for (int i = 0; i < count; i++)
            {
                int cx = o.Board.X + FirstCenter + i % Columns * StepX, top = o.Board.Y + 14 + i / Columns * StepY;
                o.Medals[i] = new UiRect(cx - MedalSize / 2, top, MedalSize, MedalSize);
                o.Texts[i] = new UiRect(cx - StepX / 2 + 2, top + MedalSize + 3, StepX - 4, 20);
                o.Hits[i] = new UiRect(cx - StepX / 2 + 2, top, StepX - 4, MedalSize + 24);
            }
            o.BackToBoard = new UiRect(x + 22, y + 486, 182, 40);
            o.ClaimAll = new UiRect(o.BackToBoard.Right + 12, o.BackToBoard.Y, 206, 40);

            o.Frame = new UiRect(x + 644, y + 62, 298, 430);
            o.Coins = new UiRect(o.Frame.Right - 108, y + 14, 108, 28);
            o.Threads = new UiRect(o.Coins.X - 100, y + 14, 92, 28);
            int fx = o.Frame.X + 29, fw = o.Frame.W - 58, fy = o.Frame.Y;
            o.Picture = new UiRect(fx + 40, fy + 40, fw - 80, 132);
            o.Name = new UiRect(fx, fy + 184, fw, 26);
            o.Bar = new UiRect(fx + 16, fy + 216, fw - 32, 20);
            o.RewardHead = new UiRect(fx, fy + 250, fw, 17);
            o.rewardX = fx;
            o.rewardW = fw;
            o.rewardY = fy + 276;
            o.Go = new UiRect(fx, fy + 352, fw, 46);
            return o;
        }

        public UiRect Reward(int i, int count)
        {
            int cw = Math.Min(110, rewardW / Math.Max(1, count));
            return new UiRect(rewardX + (rewardW - cw * count) / 2 + i * cw, rewardY, cw, 60);
        }

        /// <summary>메달 테를 몇 칸(0~RingSteps) 채울지. 조금이라도 했으면 한 칸은 보이고, 다 하기 전에는 꽉 차 보이지 않는다.</summary>
        public static int RingFill(int have, int target)
        {
            if (target <= 0 || have >= target) return RingSteps;
            if (have <= 0) return 0;
            return Math.Min(RingSteps - 1, Math.Max(1, have * RingSteps / target));
        }
    }
}
