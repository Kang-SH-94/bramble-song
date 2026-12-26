// 역할: 무대 창을 처음 보는 사람을 이끄는 규칙. 지금 할 차례, 빈 자리 알아서 채우기, 가진 라비로 이룰 수 있는 합주 보너스, 어떤 탭을 보일지.
// 붙이는 곳: 없음 (엔진 없는 규칙 코드). StagePanel·StageBandSection·StageBonusSection이 부른다. EditMode 테스트 StageGuideRulesTests.
// 왜: 처음 본 사람이 라비를 왜 고르는지, 무엇부터 누르는지 모르겠다는 사용자 지적. 화면은 이 규칙의 답만 그린다.
using System.Collections.Generic;

namespace BrambleSong.Logic
{
    /// <summary>무대 창에서 지금 할 차례. 공연을 해 본 뒤에는 재촉하지 않는다(None).</summary>
    public enum StageStep { None = 0, Seat = 1, Play = 3 }

    public static class StageGuideRules
    {
        /// <summary>기능 스위치(작업 규칙 9번). 끄면 예전 악단 탭·보너스 탭으로 돌아간다.</summary>
        public static readonly bool Enabled = true;

        /// <summary>테두리 탭이 보이기 시작하는 공연 수. 처음부터 보이면 무엇이 먼저인지 흐려진다.</summary>
        public const int FrameTabConcerts = 3;

        /// <summary>한 번도 공연하지 않은 사람인지. 보상 없는 공연도 기록이 남으므로 둘 다 본다.</summary>
        public static bool IsFirstTime(SaveData save)
        {
            return save.ConcertsDone == 0 && save.BandRecords.Count == 0;
        }

        /// <summary>금빛 테를 두를 차례.</summary>
        public static StageStep CurrentStep(SaveData save, int memberCount)
        {
            if (memberCount == 0) return StageStep.Seat;
            return IsFirstTime(save) ? StageStep.Play : StageStep.None;
        }

        /// <summary>기록 탭: 보여 줄 기록이 생긴 뒤부터.</summary>
        public static bool ShowsRecordsTab(SaveData save) { return !Enabled || !IsFirstTime(save); }

        /// <summary>테두리·이펙트 탭: 몇 번 공연했거나, 이미 얻은 테두리나 이펙트가 있으면 보인다(퀘스트로 얻고 못 찾는 일이 없게).</summary>
        public static bool ShowsFrameTab(SaveData save)
        {
            if (!Enabled || save.ConcertsDone >= FrameTabConcerts) return true;
            for (int i = 0; i < RhythmFrameRules.Count; i++)
                if (i != (int)RhythmFrameRules.Default && RhythmFrameRules.IsOwned(save, (RhythmFrame)i)) return true;
            for (int i = 0; i < RhythmBurstRules.Count; i++)
                if (i != (int)RhythmBurstRules.Default && RhythmBurstRules.IsOwned(save, (RhythmBurst)i)) return true;
            return false;
        }

        // ---------- 빈 자리 채우기 ----------

        /// <summary>빈 자리가 있고, 아직 안 선 라비가 목장에 있는지.</summary>
        public static bool CanFill(SaveData save)
        {
            int seats = BandRules.SeatCount(save.LevelOf(BuildingId.Stage)), seated = 0;
            for (int i = 0; i < seats && i < save.BandSeats.Count; i++) if (save.BandSeats[i] != 0) seated++;
            return seated < seats && save.Ranch.Count > seated;
        }

        /// <summary>
        /// 빈 자리를 채운다. 이미 선 라비는 그대로 두고, 자리마다 공연 멜이 가장 많이 느는 라비를 고른다.
        /// 멜 셈에 "파트가 다양할수록 더"와 합주 보너스가 들어 있어 저절로 소리가 고르게 섞인다. 세운 수를 돌려준다.
        /// </summary>
        public static int FillEmpty(SaveData save, BandSongId song)
        {
            BandRules.Normalize(save);
            int seats = BandRules.SeatCount(save.LevelOf(BuildingId.Stage)), added = 0;
            var members = new List<MonsterInstance>();
            var combos = new List<BandCombo>();
            for (int seat = 0; seat < seats; seat++)
            {
                if (save.BandSeats[seat] != 0) continue;
                MonsterInstance best = null;
                int bestCoins = -1;
                foreach (var m in save.Ranch)
                {
                    if (save.BandSeats.Contains(m.Id) || LabiGrowthRules.IsKid(m)) continue;
                    LineupRules.MembersWith(save, seat, m.Id, members);
                    BandRules.Combos(members, song, combos);
                    int coins = BandRules.PreviewCoins(members, combos);
                    if (coins > bestCoins) { bestCoins = coins; best = m; }
                }
                if (best == null) break;
                save.BandSeats[seat] = best.Id;
                added++;
            }
            return added;
        }

        // ---------- 가진 라비로 이룰 수 있는 합주 보너스 ----------

        /// <summary>
        /// 이 보너스를 이루는 가장 작은 무리를 group에 담는다. 이미 무대에 선 라비를 먼저 쓴다. 지금 가진 라비와 자리로 안 되면 false.
        /// 모든 조합을 돌지 않고 보너스마다 필요한 라비만 고른다(목장이 커지면 조합 수가 폭발한다). 답이 맞는지는 테스트가 BandRules.Combos로 다시 잰다.
        /// </summary>
        public static bool Makeable(SaveData save, BandSongId song, BandCombo combo, List<MonsterInstance> group)
        {
            group.Clear();
            var all = new List<MonsterInstance>();
            BandRules.Members(save, all);
            foreach (var m in save.Ranch) if (!all.Contains(m) && !LabiGrowthRules.IsKid(m)) all.Add(m);
            switch (combo)
            {
                case BandCombo.Groove:
                    Take(all, group, 1, m => PartOf(m) == BandPart.Rhythm);
                    Take(all, group, 1, m => PartOf(m) == BandPart.Bass);
                    break;
                case BandCombo.FullBand:
                    for (int p = 0; p < BandRules.PartCount; p++) { var part = (BandPart)p; Take(all, group, 1, m => PartOf(m) == part); }
                    break;
                case BandCombo.Hometown:
                    foreach (HabitatId h in System.Enum.GetValues(typeof(HabitatId)))
                    {
                        group.Clear();
                        var home = h;
                        Take(all, group, BandRules.HometownMin, m => System.Array.IndexOf(Spec(m).Habitats, home) >= 0);
                        if (group.Count == BandRules.HometownMin) break;
                    }
                    break;
                case BandCombo.OneVoice:
                    foreach (Instrument i in new[] { Instrument.Flute, Instrument.Drum, Instrument.Harp })
                    {
                        group.Clear();
                        var liked = i;
                        Take(all, group, BandRules.OneVoiceMin, m => Spec(m).LikedInstrument == liked);
                        if (group.Count == BandRules.OneVoiceMin) break;
                    }
                    break;
                case BandCombo.Duet: Take(all, group, BandRules.DuetMin, m => PartOf(m) == BandPart.Melody); break;
                case BandCombo.StarSolo: Take(all, group, 1, m => PartOf(m) == BandPart.Melody && (m.IsVariant || Spec(m).IsRare)); break;
                case BandCombo.BigBeat: Take(all, group, BandRules.BigBeatMin, m => PartOf(m) == BandPart.Rhythm); break;
                case BandCombo.SongMatch: Take(all, group, 1, m => PartOf(m) == BandSongBook.Get(song).FeaturedPart); break;
                case BandCombo.NightChorus: Take(all, group, BandRules.NightChorusMin, m => System.Array.IndexOf(Spec(m).Times, TimeSlot.Night) >= 0); break;
            }
            if (group.Count > 0 && group.Count <= BandRules.SeatCount(save.LevelOf(BuildingId.Stage)))
            {
                var made = new List<BandCombo>();
                BandRules.Combos(group, song, made);
                if (made.Contains(combo)) return true;
            }
            group.Clear();
            return false;
        }

        /// <summary>
        /// 무리를 무대에 세운다. 전에 서 있던 라비는 보너스가 깨지지 않으면 남은 자리에 그대로 둔다
        /// (버튼 한 번에 골라 둔 라비가 까닭 없이 사라지지 않게).
        /// </summary>
        public static void SeatGroup(SaveData save, BandSongId song, BandCombo combo, List<MonsterInstance> group)
        {
            var before = new List<MonsterInstance>();
            BandRules.Members(save, before);
            int seats = BandRules.SeatCount(save.LevelOf(BuildingId.Stage));
            var lineup = new List<MonsterInstance>(group);
            var made = new List<BandCombo>();
            foreach (var m in before)
            {
                if (lineup.Count >= seats) break;
                if (lineup.Contains(m)) continue;
                lineup.Add(m);
                BandRules.Combos(lineup, song, made);
                if (!made.Contains(combo)) lineup.RemoveAt(lineup.Count - 1);
            }
            BandRules.Normalize(save);
            for (int i = 0; i < BandRules.MaxSeats; i++) save.BandSeats[i] = i < seats && i < lineup.Count ? lineup[i].Id : 0;
        }

        /// <summary>이 보너스를 처음 이루면 열리는 곡이 있고 아직 안 열렸는지. 곡 이름은 화면에 미리 알리지 않는다(사용자 결정).</summary>
        public static bool OpensNewSong(SaveData save, BandCombo combo)
        {
            if (save.FoundCombos.Contains((int)combo)) return false;
            foreach (var id in BandSongBook.Order)
                if (BandSongUnlocks.ComboFor(id) == combo && !BandSongBook.IsUnlocked(save, id)) return true;
            return false;
        }

        private static MonsterSpec Spec(MonsterInstance m) { return MonsterCatalog.Get(m.SpeciesId); }
        private static BandPart PartOf(MonsterInstance m) { return BandRules.VoiceOf(Spec(m)).Part; }

        private static void Take(List<MonsterInstance> all, List<MonsterInstance> group, int count, System.Predicate<MonsterInstance> fits)
        {
            foreach (var m in all)
            {
                if (count == 0) return;
                if (Spec(m) == null || group.Contains(m) || !fits(m)) continue;
                group.Add(m);
                count--;
            }
        }
    }
}
