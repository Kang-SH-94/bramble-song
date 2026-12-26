// 역할: "오늘의 노래" 규칙. 지도에서 하루에 한 곡만 부르고, 그 효과가 그날 내내 모든 서식지에서 이어진다.
//       부른 보상(멜), 노래마다 효과 크기, 메아리 노래의 하루 한 번, 처음 안내를 봤는지까지 여기서 정한다.
// 붙이는 곳: 없음(엔진 없는 규칙 코드). 지도(TodaySongScreen)가 부르고, 서식지(HabitatTodaySong)가 효과를 읽는다.
// 왜 하루 한 곡인가: 구역마다 노래 자리를 찾아 세 토막을 다시 부는 일은 귀찮기만 했다. 떠나기 전에 한 번 고르면 고르는 재미가 남고, 놀이는 끊기지 않는다.
namespace BrambleSong.Logic
{
    /// <summary>한 번만 보여 주는 안내(SaveData.TodaySongGuides의 비트). 저장되므로 숫자를 바꾸지 않는다.</summary>
    public enum TodaySongGuide
    {
        Picker = 1,      // 지도에서 노래 고르는 자리를 짚어 주기
        PitchDemo = 2,   // 음높이 따라가기 시범
        BreathDemo = 4,  // 숨 이어 부르기 시범
    }

    public static class TodaySongRules
    {
        /// <summary>기능 스위치: 끄면 지도에서 노래를 부를 수 없고 효과도 없다(작업 규칙 9번).</summary>
        public static readonly bool Enabled = true;

        /// <summary>노래를 부르면 받는 멜. 없앤 노래 자리(구역마다 3~5멜)를 하루 두세 곳 들르던 몫이다.</summary>
        public const int SingCoins = 8;
        /// <summary>잘 불렀을 때 더 받는 멜. 효과는 못 불러도 같다.</summary>
        public const int GreatCoins = 4;
        /// <summary>이 점수(0~1)부터 "고운 노래".</summary>
        public const double GreatScore = 0.6;

        /// <summary>
        /// 풍요의 노래: 덤불 재료가 하나 더 나올 확률. 온종일 늘 하나씩 더 주면 덤불 재료가 2.6배쯤 되어(가상 플레이) 재료가 남아돈다.
        /// </summary>
        public const double PlentyChance = 0.3;
        /// <summary>달빛 자장가: 사나운 라비가 알아채는 거리가 이만큼으로 줄어든다.</summary>
        public const double MoonNoticeScale = 0.6;

        /// <summary>오늘 부른 노래. 아직 안 불렀으면 null.</summary>
        public static SongId? Current(SaveData save)
        {
            if (!Enabled || save == null || save.TodaySongDay != save.Day) return null;
            foreach (var id in SongRules.All) if ((int)id == save.TodaySongId) return id;
            return null; // 모르는 번호(더 새 버전의 저장)면 효과 없음
        }

        public static bool Is(SaveData save, SongId id)
        {
            var now = Current(save);
            return now.HasValue && now.Value == id;
        }

        /// <summary>지도에 노래 고르는 칸을 보일지. 악보가 하나도 없으면 아직 모르는 기능이라 숨긴다.</summary>
        public static bool Available(SaveData save)
        {
            return Enabled && save != null && save.KnownSongs.Count > 0;
        }

        public static bool CanSing(SaveData save, SongId id)
        {
            return Enabled && !Current(save).HasValue && SongRules.Known(save, id);
        }

        /// <summary>오늘의 노래로 정하고 멜을 준다. 받은 멜을 돌려준다. 부를 수 없으면(이미 불렀거나 악보가 없으면) 0이고 아무것도 바뀌지 않는다.</summary>
        public static int Sing(SaveData save, SongId id, bool great)
        {
            if (!CanSing(save, id)) return 0;
            save.TodaySongDay = save.Day;
            save.TodaySongId = (int)id;
            int coins = Reward(great);
            save.Coins += coins;
            return coins;
        }

        public static int Reward(bool great) { return SingCoins + (great ? GreatCoins : 0); }

        /// <summary>노래 오르골이 있으면 놀이 없이 부를 수 있다(잘 부른 덤은 없다).</summary>
        public static bool HasOrgel(SaveData save) { return GearShopRules.HasTool(save, ShopItem.SongOrgel); }

        /// <summary>풍요의 노래 덤. 노래가 없으면 난수를 뽑지 않는다(같은 씨앗의 서식지 진행이 바뀌지 않게).</summary>
        public static int PlentyExtra(SaveData save, IRandom random)
        {
            return Is(save, SongId.Plenty) && random.NextDouble() < PlentyChance ? SongRules.PlentyBonus : 0;
        }

        /// <summary>메아리 노래가 오늘 아직 라비를 부르지 않았는지.</summary>
        public static bool EchoReady(SaveData save)
        {
            return Is(save, SongId.Echo) && save.TodayEchoDay != save.Day;
        }

        public static void MarkEcho(SaveData save) { save.TodayEchoDay = save.Day; }

        public static bool Seen(SaveData save, TodaySongGuide guide) { return (save.TodaySongGuides & (int)guide) != 0; }
        public static void MarkSeen(SaveData save, TodaySongGuide guide) { save.TodaySongGuides |= (int)guide; }

        public static TodaySongGuide DemoOf(SingStyle style)
        {
            return style == SingStyle.Pitch ? TodaySongGuide.PitchDemo : TodaySongGuide.BreathDemo;
        }
    }

    /// <summary>바람의 노래가 구역에 들어섰을 때 알려 주는 것.</summary>
    public enum WindTell { Quiet = 0, NewLabi = 1, KnownLabi = 2 }

    /// <summary>
    /// 바람의 노래 나뭇잎: 목동 곁에서 라비 쪽으로 작은 잎이 날아간다. 어느 쪽이든(대각선 포함) 지금 자리에서 잰 방향 그대로.
    /// 자리는 칸(타일) 단위라 화면 배율이 달라도 같은 크기로 보인다.
    /// </summary>
    public static class WindLeafRules
    {
        public const int Count = 9;
        /// <summary>이 거리(칸)보다 가까우면 잎이 멈춘다: 다 왔는데 계속 날면 더 가라는 뜻으로 보인다.</summary>
        public const float StopRange = 3f;
        public const float Near = 1f, Far = 4.1f; // 목동에게서 잎이 나타나고 사라지는 거리(칸)
        /// <summary>안내 말풍선이 머리 위에 떠 있는 동안, 위쪽으로 나는 잎은 이만큼(칸) 더 멀리서 나타난다. 안 그러면 말풍선 뒤에 숨어 안 보인다.</summary>
        public const float BubbleLift = 2.5f;
        public const float LiftFadeSeconds = 0.8f; // 말풍선이 사라진 뒤 제자리로 돌아오는 시간(초)

        /// <summary>처음 보는 종이면 이름을 숨긴다(만나는 재미를 남긴다).</summary>
        public static WindTell TellOf(SaveData save, string speciesId)
        {
            if (speciesId == null) return WindTell.Quiet;
            return IsFriend(save, speciesId) ? WindTell.KnownLabi : WindTell.NewLabi;
        }

        private static bool IsFriend(SaveData save, string speciesId)
        {
            for (int i = 0; i < save.Dex.Count; i++)
                if (save.Dex[i].SpeciesId == speciesId) return save.Dex[i].Caught;
            return false;
        }

        /// <summary>잎 하나의 자리(목동 기준 칸)와 투명도. time은 흐른 초, dx·dy는 목동에서 라비까지. 가까우면 alpha 0. bubble은 머리 위에 말풍선이 떠 있는 정도(0~1).</summary>
        public static void Leaf(int index, float time, float dx, float dy, float bubble, out float x, out float y, out float angle, out float alpha)
        {
            x = y = angle = alpha = 0;
            float d = (float)System.Math.Sqrt(dx * dx + dy * dy);
            if (d < StopRange) return;
            float ux = dx / d, uy = dy / d;
            float p = index / (float)Count + time * 0.3f;
            p -= (float)System.Math.Floor(p);
            // 잎마다 옆으로 조금씩 비켜 난다(한 줄로 서면 화살표처럼 딱딱하다).
            float lane = ((index * 7) % Count) / (float)(Count - 1) * 2 - 1;
            float side = lane * (0.19f + 0.22f * p) + (float)System.Math.Sin(time * 2 + index * 1.7f) * 0.06f;
            float up = System.Math.Max(0f, System.Math.Min(1f, (uy - 0.3f) / 0.4f)); // 위로 갈수록 말풍선에 가린다
            float far = Near + (Far - Near) * p + BubbleLift * bubble * up;
            x = ux * far - uy * side;
            y = uy * far + ux * side;
            angle = (float)(System.Math.Atan2(uy, ux) + System.Math.Sin(time * 3 + index * 2.3f) * 0.35);
            alpha = System.Math.Min(1f, (float)System.Math.Sin(p * System.Math.PI) * 1.6f);
        }
    }
}
