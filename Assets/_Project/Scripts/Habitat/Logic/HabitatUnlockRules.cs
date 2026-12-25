// 역할: 서식지(지도의 네 곳)를 언제 열지 정하는 규칙. 메인 조건은 목동 레벨(ShepherdLevelRules)이고,
//       그곳 라비가 좋아하는 악기를 가졌는지도 본다. 튜토리얼로 시작한 판은 숲속 빈터만 열고 배우는 조건(돌의 노래·첫 동료·악보 곡)을 더한다.
// 붙이는 곳: 없음 (엔진 없는 규칙 코드). 지도(MapScreen)가 카드·열림 알림을, 서식지(HabitatController)가 샛길을 막을 때 부른다.
// 왜 이렇게: 첫 서식지에서 돌의 노래·동료·악보 곡을 배운 뒤 다음 곳으로 가야 기본을 놓치지 않는다
//           (참고: docs/design-references.md "서식지 해금").
// 튜토리얼 건너뛰기(2회차 이상)는 빈터·샘가가 처음부터 열리고 늪·동굴은 레벨·악기로 열린다.
// 레벨 판이 생기기 전 옛 저장(HabitatUnlockMode.None)은 이미 가 본 곳을 막지 않게 네 곳 모두 연다.
using System.Collections.Generic;

namespace BrambleSong.Logic
{
    /// <summary>판마다 서식지를 여는 방식. SaveData.HabitatUnlock에 숫자로 저장된다(끝에만 더한다).</summary>
    public enum HabitatUnlockMode { None = 0, Tutorial = 1, Skipped = 2 }

    /// <summary>여는 조건의 종류. 화면 글 키와 진행 수를 고를 때 쓴다 (저장에 들어가지 않는다).</summary>
    public enum UnlockCondKind
    {
        HeardSong = 0,     // 서식지에서 새 가락(돌의 노래 등)을 들었다
        Companion = 1,     // 첫 동료를 골랐다
        FriendSpecies = 2, // 친구가 된 라비 종 수
        SongsMade = 3,     // 공방에서 악보로 만든 곡 수
        HasInstrument = 4,    // 그곳 라비가 가장 많이 좋아하는 악기를 가졌다 (Need = Instrument 숫자)
        Level = 5,            // 목동 레벨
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

        // 배우는 조건(튜토리얼 판만): 샘가 = 돌의 노래 + 첫 동료, 늪 = 악보 곡 1, 동굴 = 악보 곡 2.
        public const int SwampSongs = 1;
        public const int CaveSongs = 2;

        private static readonly UnlockCond[] None = new UnlockCond[0];
        // 악기 조건: 그곳에 갔는데 좋아하는 악기가 없어 아무도 테이밍하지 못하는 일을 막는다(사용자 지적).
        // 하프는 빈터 재료(나무·갈대), 북은 샘가 돌로 만들 수 있어 앞 서식지만으로 채울 수 있다.
        private static readonly UnlockCond[] SpringTutorial = { Lv(LevelUnlock.Spring), new UnlockCond(UnlockCondKind.HeardSong, 1), new UnlockCond(UnlockCondKind.Companion, 1), Inst(HabitatId.Spring) };
        private static readonly UnlockCond[] SwampTutorial = { Lv(LevelUnlock.Swamp), new UnlockCond(UnlockCondKind.SongsMade, SwampSongs), Inst(HabitatId.Swamp) };
        private static readonly UnlockCond[] CaveTutorial = { Lv(LevelUnlock.Cave), new UnlockCond(UnlockCondKind.SongsMade, CaveSongs), Inst(HabitatId.Cave) };
        private static readonly UnlockCond[] SwampSkipped = { Lv(LevelUnlock.Swamp), Inst(HabitatId.Swamp) };
        private static readonly UnlockCond[] CaveSkipped = { Lv(LevelUnlock.Cave), Inst(HabitatId.Cave) };

        private static UnlockCond Lv(LevelUnlock u) { return new UnlockCond(UnlockCondKind.Level, ShepherdLevelRules.LevelFor(u)); }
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

        public static HabitatUnlockMode Mode(SaveData save) { return (HabitatUnlockMode)save.HabitatUnlock; }

        /// <summary>그 서식지를 여는 조건들. 조건이 없으면 처음부터 열린 곳이다(빈터, 건너뛰기 판의 샘가).</summary>
        public static UnlockCond[] Conditions(HabitatId h, HabitatUnlockMode mode)
        {
            if (mode == HabitatUnlockMode.None) return None;
            bool tutorial = mode == HabitatUnlockMode.Tutorial;
            switch (h)
            {
                case HabitatId.Spring: return tutorial ? SpringTutorial : None;
                case HabitatId.Swamp: return tutorial ? SwampTutorial : SwampSkipped;
                case HabitatId.Cave: return tutorial ? CaveTutorial : CaveSkipped;
                default: return None;
            }
        }

        public static UnlockCond[] Conditions(SaveData save, HabitatId h) { return Conditions(h, Mode(save)); }

        /// <summary>
        /// 튜토리얼 판에서 샘가를 여는 "돌의 노래(새 가락 1)"를 아직 못 들었는지. 켜져 있는 동안 숲속 빈터에는 노래하는 돌이 꼭 놓이고
        /// (VisitContext.NeedStoneSong), 튜토리얼은 마을로 돌아가기 전에 돌을 찾으라고 안내한다(TutorialFlow.StonePending).
        /// </summary>
        public static bool StoneSongPending(SaveData save)
        {
            return Enabled && save != null && Mode(save) == HabitatUnlockMode.Tutorial && save.HeardSongs.Count == 0;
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
                case UnlockCondKind.Level: return ShepherdLevelRules.Level(save);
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
            var conds = Conditions(save, h);
            int n = 0;
            for (int i = 0; i < conds.Length; i++) if (Met(save, conds[i])) n++;
            return n;
        }

        /// <summary>
        /// 그 서식지에 갈 수 있는지. 한 번 열린 곳은 OpenHabitats에 적혀 있어 조건이 다시 모자라도(동료를 쉬게 함 등) 닫히지 않는다.
        /// </summary>
        public static bool IsOpen(SaveData save, HabitatId h)
        {
            if (!Enabled || save == null || Conditions(save, h).Length == 0) return true;
            return save.OpenHabitats.Contains((int)h);
        }

        /// <summary>
        /// 서식지 화면이 실제로 열 곳. 잠긴 곳이면 늘 열린 빈터로 바꾼다.
        /// 왜: 잠금은 지도·샛길 같은 들어가는 길마다 따로 검사해 왔다. 새 길(바로 가기·시험 키·흔적 우두머리 등)이 검사를 빠뜨리면
        ///     잠긴 곳에 그대로 들어갔다("해금 조건 우회" 갈래). 이제 모든 길이 지나는 서식지 화면 입구 한 곳에서도 막는다.
        /// </summary>
        public static HabitatId SafeEntry(SaveData save, HabitatId h)
        {
            return IsOpen(save, h) ? h : HabitatId.Glade;
        }

        /// <summary>
        /// 조건을 다 채운 잠긴 서식지를 연다. 새로 열린 곳을 opened에 넣고(지도 알림용) 열린 곳이 있으면 true.
        /// 열기 순서는 샘가 → 늪 → 동굴로 이어지게, 앞 곳이 열려 있어야 다음 곳이 열린다.
        /// </summary>
        public static bool Refresh(SaveData save, List<HabitatId> opened)
        {
            if (!Enabled || save == null || Mode(save) == HabitatUnlockMode.None) return false;
            bool any = false;
            var order = new[] { HabitatId.Spring, HabitatId.Swamp, HabitatId.Cave };
            var prev = HabitatId.Glade;
            for (int i = 0; i < order.Length; i++)
            {
                var h = order[i];
                if (!IsOpen(save, h))
                {
                    if (!IsOpen(save, prev) || MetCount(save, h) < Conditions(save, h).Length) break;
                    save.OpenHabitats.Add((int)h);
                    if (opened != null) opened.Add(h);
                    any = true;
                }
                prev = h;
            }
            return any;
        }

#if UNITY_EDITOR || LABI_TESTER
        /// <summary>개발용: 네 곳을 모두 연다 (지도 F9).</summary>
        public static void OpenAllForTest(SaveData save)
        {
            foreach (var h in new[] { HabitatId.Spring, HabitatId.Swamp, HabitatId.Cave })
                if (!save.OpenHabitats.Contains((int)h)) save.OpenHabitats.Add((int)h);
        }
#endif
    }
}
