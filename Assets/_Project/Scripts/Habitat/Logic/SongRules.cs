// 역할: 서식지에서 "들은 가락"을 마을 악기 공방에서 악보로 만들고, 악보 곡(토막 셋을 순서대로)을 서식지에서 불면 생기는 일을 정한다.
// 붙이는 곳: 없음 (엔진 없는 규칙 코드). 서식지는 HabitatController가, 공방 창은 마을 쪽이 이 함수를 부른다.
// 왜: 서식지에서 배운 가락을 마을에서 악보로 정리해야 쓸 수 있어서, 하루 중간에 마을로 돌아올 이유가 생긴다.
//     곡을 불어 서식지에 변화를 주는 것이 이 게임의 "음악으로 세상과 이어지는" 재미다.
using System.Collections.Generic;

namespace BrambleSong.Logic
{
    /// <summary>악보 곡. 저장에 들어가므로 숫자를 직접 적고 끝에만 더한다(작업 규칙 9번).</summary>
    public enum SongId
    {
        Wind = 0,   // 바람의 노래: 숨은 괴물 덤불이 멀리서도 흔들려 보인다
        Plenty = 1, // 풍요의 노래: 이번 방문 동안 덤불 재료 +1
        Moon = 2,   // 달빛 자장가: 사나운 괴물이 덜 알아챈다(인식 범위가 좁아진다)
        Echo = 3,   // 메아리 노래: 흔적을 읽은 라비 한 마리를 확률로 덤불에 불러온다(TraceRestRules.EchoChance)
    }

    public enum CraftSongResult { Done = 0, NotHeard = 1, AlreadyKnown = 2, NotEnoughCoins = 3, NotEnoughMaterials = 4, NeedsWorkshop = 5 }

    public static class SongRules
    {
        /// <summary>풍요의 노래: 이번 방문 동안 덤불 재료 덤(곡 효과 글 "하나씩 더"와 같아야 한다, RuleTextNumbersTests).</summary>
        public const int PlentyBonus = 1;

        public static readonly SongId[] All = { SongId.Wind, SongId.Plenty, SongId.Moon, SongId.Echo };

        /// <summary>곡을 불 때 토막 순서. 서로 앞 두 토막이 겹치지 않게 골라서 헷갈리지 않는다.</summary>
        public static PhraseKind[] Sequence(SongId id)
        {
            switch (id)
            {
                case SongId.Wind: return new[] { PhraseKind.Trill, PhraseKind.Bounce, PhraseKind.Trill };
                case SongId.Plenty: return new[] { PhraseKind.Swell, PhraseKind.Bounce, PhraseKind.Swell };
                case SongId.Moon: return new[] { PhraseKind.Fall, PhraseKind.Swell, PhraseKind.Fall };
                default: return new[] { PhraseKind.Bounce, PhraseKind.Fall, PhraseKind.Trill };
            }
        }

        public static string NameKey(SongId id)
        {
            return "song." + id.ToString().ToLowerInvariant() + ".name";
        }

        public static string EffectKey(SongId id)
        {
            return "song." + id.ToString().ToLowerInvariant() + ".effect";
        }

        /// <summary>달빛 자장가인데 아직 사나운 라비를 만날 수 없는지. 공방이 "몇 레벨부터"를 같이 적는다(옛 저장은 일찍 들었을 수 있다).</summary>
        public static bool TooEarly(SaveData save, SongId id)
        {
            return id == SongId.Moon && !FierceGateRules.CanMeetFierce(save);
        }

        /// <summary>
        /// 어디서 들을 수 있는지: 노래하는 돌을 따라 부르면 바람·메아리, 무리를 이끌면 풍요, 흔적 길 끝 괴물·반딧불 합창은 달빛.
        /// 달빛 자장가는 사나운 라비를 만날 수 있을 때부터 들린다. 그전에는 흔적 길 끝·반딧불이 메아리 노래(흔적 라비를 부르는 곡)를 들려준다.
        /// 이미 들은 곡은 빼고 고른다. 모두 들었으면 null.
        /// </summary>
        public static SongId? HearFrom(HabitatEventKind source, SaveData save, IRandom random)
        {
            var pool = new List<SongId>();
            switch (source)
            {
                case HabitatEventKind.SingingStone: pool.Add(SongId.Wind); pool.Add(SongId.Echo); break;
                case HabitatEventKind.PassingHerd: pool.Add(SongId.Plenty); break;
                default: pool.Add(FierceGateRules.CanMeetFierce(save) ? SongId.Moon : SongId.Echo); break;
            }
            for (int i = pool.Count - 1; i >= 0; i--)
                if (Heard(save, pool[i])) pool.RemoveAt(i);
            if (pool.Count == 0) return null;
            return pool[(int)(random.NextDouble() * pool.Count)];
        }

        public static bool Heard(SaveData save, SongId id)
        {
            return save.HeardSongs.Contains((int)id);
        }

        /// <summary>
        /// 들었지만 아직 악보로 안 만든 곡 수. 0보다 크면 마을(위 정보 줄·공방 이름표·도착 알림)과 다녀왔어요 창에 알린다.
        /// 왜: 돌의 노래를 배워도 공방에 가야 쓸 수 있다는 것을 몰라 "바뀌는 게 없다"는 소감이 나왔다(사용자 선택 2번: 공방 단계는 두고 알림을 또렷하게).
        /// </summary>
        public static int PendingCraftCount(SaveData save)
        {
            int n = 0;
            foreach (var id in save.HeardSongs)
                if (!save.KnownSongs.Contains(id)) n++;
            return n;
        }

        public static bool Known(SaveData save, SongId id)
        {
            return save.KnownSongs.Contains((int)id);
        }

        /// <summary>들은 가락으로 적는다. 새로 들었으면 true.</summary>
        public static bool MarkHeard(SaveData save, SongId id)
        {
            if (Heard(save, id)) return false;
            save.HeardSongs.Add((int)id);
            return true;
        }

        /// <summary>공방에서 악보로 만드는 값. 공방 1레벨부터.</summary>
        public static BuildCost Cost(SongId id)
        {
            var c = new BuildCost { Coins = 8 };
            c.Materials = new[] { new MaterialCost(CraftMaterial.Reed, 2), new MaterialCost(CraftMaterial.Wood, 1) };
            return c;
        }

        public static CraftSongResult Check(SaveData save, SongId id)
        {
            if (Known(save, id)) return CraftSongResult.AlreadyKnown;
            if (!Heard(save, id)) return CraftSongResult.NotHeard;
            if (save.LevelOf(BuildingId.Workshop) < 1) return CraftSongResult.NeedsWorkshop;
            var cost = Cost(id);
            if (save.Coins < cost.Coins) return CraftSongResult.NotEnoughCoins;
            foreach (var m in cost.Materials) if (save.MaterialCount(m.Kind) < m.Amount) return CraftSongResult.NotEnoughMaterials;
            return CraftSongResult.Done;
        }

        public static CraftSongResult Craft(SaveData save, SongId id)
        {
            var r = Check(save, id);
            if (r != CraftSongResult.Done) return r;
            var cost = Cost(id);
            save.Coins -= cost.Coins;
            foreach (var m in cost.Materials) save.AddMaterial(m.Kind, -m.Amount);
            save.KnownSongs.Add((int)id);
            return CraftSongResult.Done;
        }

        /// <summary>
        /// 방금까지 분 토막들(오래된 것부터)의 끝이 아는 곡과 맞는지. 맞으면 그 곡, 아니면 null.
        /// recent는 부르는 쪽이 고정 크기 고리로 들고 있다가 넘긴다(매 번 새 목록을 만들지 않게).
        /// </summary>
        public static SongId? Match(IList<PhraseKind> recent, ICollection<int> known)
        {
            foreach (var id in All)
            {
                if (!known.Contains((int)id)) continue;
                var seq = Sequence(id);
                if (recent.Count < seq.Length) continue;
                bool ok = true;
                for (int i = 0; i < seq.Length && ok; i++)
                    ok = recent[recent.Count - seq.Length + i] == seq[i];
                if (ok) return id;
            }
            return null;
        }
    }
}
