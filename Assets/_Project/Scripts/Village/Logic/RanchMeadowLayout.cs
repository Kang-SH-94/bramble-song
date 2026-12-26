// 역할: 목장 화면(풀밭에 모인 라비 + 고른 라비 액자 + 아래 단추)의 칸 배치와, 라비 발치에 어떤 이름표를 달지 정하는 규칙.
// 붙이는 곳: 없음 (엔진 없는 규칙 코드). RanchMeadowView가 쓰고, RanchMeadowLayoutTests가 마리 수와 화면 비율마다 겹침·넘침을 검사한다.
using System;

namespace BrambleSong.Logic
{
    public sealed class RanchMeadowLayout
    {
        public const int Foods = 3, Songs = 3, Stats = 3;
        public const int TagH = 20;
        private const int FieldW = 612;

        public UiRect Count, Tonight, Coins, Frame, Name, Picture, Exp, StatRow, Produce, Mood, FoodHead, Fed, Go, Sell, Hint, Jobs, Song, Grow, Empty;
        public UiRect SongNote, SongHead, SongHelp, SongDone;
        public int SignX, SignY;
        /// <summary>라비가 서는 풀밭. 그림·이름표·누르는 자리가 모두 이 안에 있다.</summary>
        public UiRect Field;
        public readonly UiRect[] Medals = new UiRect[Foods], Prices = new UiRect[Foods];
        public readonly UiRect[] SongMedals = new UiRect[Songs], SongTexts = new UiRect[Songs];
        /// <summary>라비마다 그림 칸(발이 아래 끝에 닿는다)·이름표·누르는 자리. 뒷줄부터 앞줄 차례라 그대로 그리면 앞줄이 앞에 온다.</summary>
        public UiRect[] Labi, Tags, Hits;

        public static RanchMeadowLayout For(int w, int h, int count)
        {
            var o = new RanchMeadowLayout();
            // 넓은 화면에서는 풀밭과 액자가 멀어지지 않게 가운데 960칸 안에 모은다(공방·오두막 상점과 같다)
            int x = Math.Max(0, (w - 960) / 2), y = (h - 540) / 2;
            o.Count = new UiRect(x + 18, y + 14, 178, 28);
            o.SignX = x + 344;
            o.SignY = y + 4;
            o.Tonight = new UiRect(x + 492, y + 14, 140, 28);
            o.Field = new UiRect(x + 12, y + 150, FieldW, 326);
            o.Seat(count);
            o.Empty = new UiRect(o.Field.X + 96, y + 300, 420, 60);

            o.Jobs = new UiRect(x + 22, y + 486, 182, 40);
            o.Song = new UiRect(o.Jobs.Right + 12, o.Jobs.Y, 182, 40);
            o.Grow = new UiRect(o.Song.Right + 12, o.Jobs.Y, 182, 40);

            // 저녁 연주 쪽지는 하늘 자리에 띄운다: 악기에 마우스를 올렸을 때 누가 좋아하는지 풀밭 라비가 모두 보여야 한다
            o.SongNote = new UiRect(x + 22, y + 76, 590, 116);
            int nx = o.SongNote.X + 18, ny = o.SongNote.Y;
            o.SongHead = new UiRect(nx, ny + 14, 206, 17);
            o.SongHelp = new UiRect(nx, ny + 38, 206, 66);
            o.SongDone = new UiRect(nx + 222, ny + 40, 332, 40);
            for (int i = 0; i < Songs; i++)
            {
                int cx = nx + 278 + i * 112;
                o.SongMedals[i] = new UiRect(cx - 29, ny + 14, 58, 58);
                o.SongTexts[i] = new UiRect(cx - 54, ny + 80, 108, 18);
            }

            o.Frame = new UiRect(x + 644, y + 62, 298, 430);
            o.Coins = new UiRect(o.Frame.Right - 108, y + 14, 108, 28);
            int fx = o.Frame.X + 29, fw = o.Frame.W - 58, fy = o.Frame.Y;
            o.Name = new UiRect(fx + 4, fy + 28, fw - 8, 26);
            o.Picture = new UiRect(o.Frame.X + (o.Frame.W - 150) / 2, fy + 58, 150, 116);
            o.Exp = new UiRect(fx + 14, fy + 182, fw - 28, 18);
            o.StatRow = new UiRect(fx, fy + 205, fw, 18);
            o.Produce = new UiRect(fx, fy + 225, fw, 20);
            o.Mood = new UiRect(fx, fy + 246, fw, 17);
            o.FoodHead = new UiRect(fx, fy + 266, fw, 17);
            o.Fed = new UiRect(fx, fy + 298, fw, 36);
            for (int i = 0; i < Foods; i++)
            {
                int cx = fx + fw / 2 + (i - 1) * 76;
                o.Medals[i] = new UiRect(cx - 23, fy + 287, 46, 46);
                o.Prices[i] = new UiRect(cx - 30, fy + 334, 60, 16);
            }
            o.Go = new UiRect(fx, fy + 353, 134, 42);
            o.Sell = new UiRect(o.Go.Right + 6, fy + 356, fw - 140, 36);
            o.Hint = new UiRect(fx, fy + 396, fw, 16);
            return o;
        }

        // 적으면 크게 한 줄, 많으면 세 줄까지. 뒷줄일수록 작고 위에 서서 풀밭이 깊어 보인다.
        private void Seat(int count)
        {
            Labi = new UiRect[count];
            Tags = new UiRect[count];
            Hits = new UiRect[count];
            if (count == 0) return;
            int rows = count <= 4 ? 1 : count <= 10 ? 2 : 3;
            int most = (count + rows - 1) / rows;
            int before = -1; // 바로 뒷줄이 시작한 자리
            for (int r = 0, i = 0; r < rows; r++)
            {
                // 남는 라비는 뒷줄부터 채운다: 앞줄은 크게 서서 자리가 더 든다
                int n = count / rows + (r < count % rows ? 1 : 0);
                int step = rows == 1 ? 150 : Math.Min(124, FieldW * 2 / (2 * most + 1)), half = step / 2;
                int foot = rows == 1 ? 268 : rows == 2 ? 162 + r * 132 : 130 + r * 86;
                int high = rows == 1 ? 136 : rows == 2 ? 104 + r * 16 : 78 + r * 10;
                // 줄마다 반 칸씩 어긋나게 서야 뒷줄 이름표가 앞줄 얼굴을 덮지 않는다
                int start = Stagger(FieldW - n * step, step, before);
                before = start;
                int left = Field.X + start;
                int max = Math.Min(high, (step + 24) * 4 / 5); // 그림 비율이 5:4라 옆 라비와 조금만 겹치는 크기까지
                for (int k = 0; k < n; k++, i++)
                {
                    // 자로 잰 듯한 줄로 보이지 않게 발 자리를 조금씩 흐트러뜨린다
                    int cx = left + k * step + half, fy = Field.Y + foot + Wobble[(k + r * 2) % Wobble.Length];
                    int w = max * 5 / 4, lx = Math.Max(Field.X, Math.Min(Field.Right - w, cx - w / 2));
                    Labi[i] = new UiRect(lx, fy - max, w, max);
                    Tags[i] = new UiRect(cx - half, fy - 5, step, TagH);
                    Hits[i] = new UiRect(cx - half, fy - max, step, max + TagH - 5);
                }
            }
        }

        // 0~slack 가운데 뒷줄(before)과 가장 많이(반 칸까지) 어긋나는 시작 자리. 똑같이 어긋나면 가운데에 가까운 쪽.
        private static int Stagger(int slack, int step, int before)
        {
            if (before < 0) return slack >= step ? slack / 2 : Math.Max(0, slack / 2 - step / 4); // 첫 줄은 다음 줄이 비킬 자리를 남긴다
            int best = 0, bestScore = int.MinValue;
            for (int at = 0; at <= slack; at++)
            {
                int d = Math.Abs(at - before) % step, off = Math.Min(d, step - d);
                int score = off * 1000 - Math.Abs(at * 2 - slack);
                if (score > bestScore) { bestScore = score; best = at; }
            }
            return best;
        }

        private static readonly int[] Wobble = { 0, 7, -3, 4, -6, 5, -1 };
    }

    /// <summary>라비 발치 이름표. 모두 달면 글이 많아지니 알아야 할 것 하나만 단다.</summary>
    public enum RanchTag { None = 0, Companion = 1, Hungry = 2, Working = 3, Growing = 4 }

    public static class RanchMeadowRules
    {
        public static RanchTag TagOf(SaveData save, int id)
        {
            if (save.CompanionIds.Contains(id)) return RanchTag.Companion;
            var labi = save.FindMonster(id);
            if (labi != null && LabiGrowthRules.IsKid(labi)) return RanchTag.Growing; // 왜 못 데려가고 일도 못 맡기는지 풀밭에서 바로 보이게
            if (RanchWorkRules.StationOfWorker(save, id) == null) return RanchTag.None;
            // 먹이가 없어 일을 쉬는 것은 손을 써야 하는 일이라 "일해요"보다 먼저 알린다
            return RanchWorkRules.IsHungry(save, id) ? RanchTag.Hungry : RanchTag.Working;
        }

        /// <summary>처음 열었을 때 골라 둘 라비: 앞서 고른 라비 → 첫 동료 → 목록 첫 라비. 없으면 0.</summary>
        public static int FirstPick(SaveData save, int before)
        {
            if (before != 0 && save.FindMonster(before) != null) return before;
            foreach (int id in save.CompanionIds) if (save.FindMonster(id) != null) return id;
            return save.Ranch.Count > 0 ? save.Ranch[0].Id : 0;
        }
    }
}
