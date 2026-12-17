// 역할: 서식지(지도의 네 곳)를 언제 열지 정하는 규칙. 튜토리얼로 시작한 판은 숲속 빈터만 열고,
//       새 놀이를 하나씩 배울 때마다 샘가 → 늪 → 동굴이 열린다.
// 붙이는 곳: 없음 (엔진 없는 규칙 코드). 지도(MapScreen)가 카드·열림 알림을, 서식지(HabitatController)가 샛길을 막을 때 부른다.
// 왜 이렇게: 첫 서식지에서 돌의 노래·동료·악보 곡을 배운 뒤 다음 곳으로 가야 기본을 놓치지 않는다
//           (참고: docs/design-references.md "서식지 해금").
// 옛 저장·튜토리얼 건너뛰기(2회차 이상)는 SaveData.HabitatLocks가 false라 네 곳 모두 열린다.
using System.Collections.Generic;

namespace BrambleSong.Logic
{
    /// <summary>여는 조건의 종류. 화면 글 키와 진행 수를 고를 때 쓴다 (저장에 들어가지 않는다).</summary>
    public enum UnlockCondKind
    {
        HeardSong = 0,     // 서식지에서 새 가락(돌의 노래 등)을 들었다
        Companion = 1,     // 첫 동료를 골랐다
        FriendSpecies = 2, // 친구가 된 라비 종 수
        SongsMade = 3,     // 공방에서 악보로 만든 곡 수
        HasInstrument = 4,    // 그곳 라비가 가장 많이 좋아하는 악기를 가졌다 (Need = Instrument 숫자)
    }

    public struct UnlockCond
    {
        public UnlockCondKind Kind;
        public int Need;
        public UnlockCond(UnlockCondKind kind, int need) { Kind = kind; Need = need; }
    }

    public static class HabitatUnlockRules
    {
        /// <summary>기능 스위치: 끄면 잠금 없이 네 곳 모두 열린다 (작업 규칙 9번).</summary>
        public const bool Enabled = true;

        public const int SwampFriends = 4;
        public const int SwampSongs = 1;
        public const int CaveFriends = 7;
        public const int CaveSongs = 2;

        private static readonly UnlockCond[] None = new UnlockCond[0];
        // 악기 조건: 그곳에 갔는데 좋아하는 악기가 없어 아무도 테이밍하지 못하는 일을 막는다(사용자 지적).
        // 하프는 빈터 재료(나무·갈대), 북은 샘가 돌로 만들 수 있어 앞 서식지만으로 채울 수 있다.
        private static readonly UnlockCond[] SpringConds = { new UnlockCond(UnlockCondKind.HeardSong, 1), new UnlockCond(UnlockCondKind.Companion, 1), Inst(HabitatId.Spring) };
        private static readonly UnlockCond[] SwampConds = { new UnlockCond(UnlockCondKind.FriendSpecies, SwampFriends), new UnlockCond(UnlockCondKind.SongsMade, SwampSongs), Inst(HabitatId.Swamp) };
        private static readonly UnlockCond[] CaveConds = { new UnlockCond(UnlockCondKind.FriendSpecies, CaveFriends), new UnlockCond(UnlockCondKind.SongsMade, CaveSongs), Inst(HabitatId.Cave) };

        private static UnlockCond Inst(HabitatId h) { return new UnlockCond(UnlockCondKind.HasInstrument, (int)KeyInstrument(h)); }

        /// <summary>
        /// 그 서식지 라비가 가장 많이 좋아하는 악기. 종을 늘리면 테스트(HabitatUnlockRulesTests)가 아직 맞는지 본다.
        /// 늪은 북·하프가 같은 수라 샘가(하프)와 겹치지 않는 북으로 둔다.
        /// </summary>
        public static Instrument KeyInstrument(HabitatId h)
        {
            switch (h)
            {
                case HabitatId.Spring: return Instrument.Harp;
                case HabitatId.Swamp: return Instrument.Drum;
                case HabitatId.Cave: return Instrument.Drum;
                default: return Instrument.Flute;
            }
        }

        /// <summary>그 서식지 악기를 가졌는지. 지도 카드가 잠금 없는 판에서도 "하프 없음"을 알리는 데 쓴다.</summary>
        public static bool HasKeyInstrument(SaveData save, HabitatId h)
        {
            return save.OwnedInstruments.Contains(KeyInstrument(h));
        }

        /// <summary>그 서식지를 여는 조건들. 숲속 빈터는 조건이 없다(처음부터 열림).</summary>
        public static UnlockCond[] Conditions(HabitatId h)
        {
            switch (h)
            {
                case HabitatId.Spring: return SpringConds;
                case HabitatId.Swamp: return SwampConds;
                case HabitatId.Cave: return CaveConds;
                default: return None;
            }
        }

        /// <summary>조건의 지금 진행 수 (Need와 견준다).</summary>
        public static int Progress(SaveData save, UnlockCondKind kind)
        {
            switch (kind)
            {
                case UnlockCondKind.HeardSong: return save.HeardSongs.Count;
                case UnlockCondKind.Companion: return save.CompanionIds.Count > 0 ? 1 : 0;
                case UnlockCondKind.FriendSpecies: return FriendSpecies(save);
                case UnlockCondKind.SongsMade: return save.KnownSongs.Count;
                default: return 0;
            }
        }

        public static bool Met(SaveData save, UnlockCond c)
        {
            if (c.Kind == UnlockCondKind.HasInstrument) return save.OwnedInstruments.Contains((Instrument)c.Need);
            return Progress(save, c.Kind) >= c.Need;
        }

        /// <summary>친구가 된 라비 종 수 (도감에 친구로 적힌 종). 목장에서 돌려보냈어도 센다.</summary>
        public static int FriendSpecies(SaveData save)
        {
            int n = 0;
            for (int i = 0; i < save.Dex.Count; i++) if (save.Dex[i].Caught) n++;
            return n;
        }

        public static int MetCount(SaveData save, HabitatId h)
        {
            var conds = Conditions(h);
            int n = 0;
            for (int i = 0; i < conds.Length; i++) if (Met(save, conds[i])) n++;
            return n;
        }

        /// <summary>
        /// 그 서식지에 갈 수 있는지. 한 번 열린 곳은 OpenHabitats에 적혀 있어 조건이 다시 모자라도(동료를 쉬게 함 등) 닫히지 않는다.
        /// </summary>
        public static bool IsOpen(SaveData save, HabitatId h)
        {
            if (!Enabled || save == null || !save.HabitatLocks || h == HabitatId.Glade) return true;
            return save.OpenHabitats.Contains((int)h);
        }

        /// <summary>
        /// 조건을 다 채운 잠긴 서식지를 연다. 새로 열린 곳을 opened에 넣고(지도 알림용) 열린 곳이 있으면 true.
        /// 열기 순서는 샘가 → 늪 → 동굴로 이어지게, 앞 곳이 열려 있어야 다음 곳이 열린다.
        /// </summary>
        public static bool Refresh(SaveData save, List<HabitatId> opened)
        {
            if (!Enabled || save == null || !save.HabitatLocks) return false;
            bool any = false;
            var order = new[] { HabitatId.Spring, HabitatId.Swamp, HabitatId.Cave };
            var prev = HabitatId.Glade;
            for (int i = 0; i < order.Length; i++)
            {
                var h = order[i];
                if (!IsOpen(save, h))
                {
                    if (!IsOpen(save, prev) || MetCount(save, h) < Conditions(h).Length) break;
                    save.OpenHabitats.Add((int)h);
                    if (opened != null) opened.Add(h);
                    any = true;
                }
                prev = h;
            }
            return any;
        }

        /// <summary>개발용: 네 곳을 모두 연다 (지도 F9).</summary>
        public static void OpenAllForTest(SaveData save)
        {
            foreach (var h in new[] { HabitatId.Spring, HabitatId.Swamp, HabitatId.Cave })
                if (!save.OpenHabitats.Contains((int)h)) save.OpenHabitats.Add((int)h);
        }
    }
}
