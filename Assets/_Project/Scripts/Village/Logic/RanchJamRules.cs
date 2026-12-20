// 역할: 목장 합주(무작위 이벤트) 규칙. 목장에 다가가면 하루 한 번 확률로 울타리 안 라비 몇 마리가 모여 스스로 합주한다.
//       플레이어는 듣기만 한다. 합주는 공연 궁합의 힌트다: 아직 못 찾은 궁합을 이루는 라비들을 먼저 모으고,
//       들은 궁합은 그 라비 종과 함께 저장해 무대 창 궁합 탭에 "목장에서 들은 조합"으로 보여 준다.
// 붙이는 곳: 엔진 없는 규칙이라 붙이지 않는다. Village/RanchJam(화면·소리)이 부른다. EditMode 테스트 RanchJamTests.
using System;
using System.Collections.Generic;

namespace BrambleSong.Logic
{
    /// <summary>목장 합주에서 들은 궁합 하나와 그때 연주한 라비 종. 저장 칸(SaveData.JamHints).</summary>
    [Serializable]
    public sealed class JamHint
    {
        /// <summary>BandCombo 숫자.</summary>
        public int Combo;
        /// <summary>그 궁합을 낸 합주의 라비 종 Id.</summary>
        public List<string> Species = new List<string>();
        /// <summary>그 합주의 곡(BandSongId 숫자). 곡에 따라 이뤄지는 궁합(곡 맞춤)이 있어서 같이 남긴다.</summary>
        public int Song;
    }

    /// <summary>오늘 합주 하나의 계획.</summary>
    public sealed class RanchJamPlan
    {
        public BandSongId Song;
        public readonly List<MonsterInstance> Members = new List<MonsterInstance>();
        public readonly List<BandCombo> Combos = new List<BandCombo>();
        /// <summary>이 합주가 이룬 특별 궁합(정해진 라비 두 종이 함께 있음).</summary>
        public readonly List<BandSpecialCombo> Specials = new List<BandSpecialCombo>();
    }

    public static class RanchJamRules
    {
        /// <summary>기능 스위치. 문제가 생기면 false로 끈다(작업 규칙 9번).</summary>
        public static readonly bool Enabled = true;

        /// <summary>목장에 처음 다가간 날 합주가 열릴 확률. 매일 보면 이벤트 느낌이 사라지고, 너무 드물면 힌트 구실을 못 한다.</summary>
        public const double Chance = 0.35;

        /// <summary>합주 자리(울타리 가운데)가 화면 가장자리에서 이만큼(화면 비율) 안에 들어와야 시작한다.</summary>
        public const float StartViewMargin = 0.1f;
        /// <summary>합주 자리가 화면 밖으로 이만큼(화면 비율) 넘게 나가면 멈춘다. 시작보다 넉넉해 가장자리에서 켜졌다 꺼졌다 하지 않는다.</summary>
        public const float StopViewMargin = -0.15f;

        /// <summary>
        /// 화면 위치(0~1 비율, 카메라 viewport)가 margin 안쪽인지. 합주는 플레이어가 목장을 보고 있을 때만 울린다
        /// (버그: 목장 울타리 옆이라도 합주 자리가 화면 밖이면 그림 없이 노래만 들렸다. 목장을 오른쪽으로 넓히며 더 잦아짐).
        /// </summary>
        public static bool InView(float viewX, float viewY, float margin)
        {
            return viewX >= margin && viewX <= 1f - margin && viewY >= margin && viewY <= 1f - margin;
        }
        public const int MinMembers = 2;
        /// <summary>무대(최대 5자리)보다 하나 적게: 목장 합주는 즉흥 모임이라 무대보다 작게 들린다.</summary>
        public const int MaxMembers = 4;
        /// <summary>편성 후보를 몇 번 뽑아 비교할지. 목장 라비가 많아도 한 번 계산이라 가볍다.</summary>
        public const int Tries = 40;
        /// <summary>
        /// 특별 궁합 힌트는 JamHint.Combo에 이 값 + 특별 궁합 Id로 적는다. 기본 궁합(0~8)과 겹치지 않고,
        /// 저장 형식을 바꾸지 않아도 된다(옛 저장은 이 값 이상이 없을 뿐).
        /// </summary>
        public const int SpecialHintOffset = 100;

        /// <summary>오늘 이미 합주 여부를 정했는지(하루 한 번).</summary>
        public static bool RolledToday(SaveData save)
        {
            return save.RanchJamDay == save.Day;
        }

        /// <summary>목장에 다가갔을 때 한 번 부른다. 오늘 합주가 열리면 true. 열리든 아니든 오늘은 다시 정하지 않는다.</summary>
        public static bool Roll(SaveData save, int penCount, IRandom random)
        {
            if (!Enabled || !BandRules.Enabled || penCount < MinMembers || RolledToday(save)) return false;
            save.RanchJamDay = save.Day;
            return random.NextDouble() < Chance;
        }

        /// <summary>
        /// 합주할 라비와 곡을 고른다. 여러 편성을 뽑아 보고 "아직 못 찾은 궁합"이 많은 편성을 고른다(힌트 구실).
        /// 못 찾은 궁합이 없으면 궁합이 많은(잘 어울리는) 편성을 고른다. 라비가 모자라면 false.
        /// </summary>
        public static bool Plan(SaveData save, IList<MonsterInstance> pen, IRandom random, RanchJamPlan result)
        {
            result.Members.Clear();
            result.Combos.Clear();
            result.Specials.Clear();
            if (pen.Count < MinMembers) return false;

            var songs = new List<BandSongId>();
            foreach (var id in BandSongBook.Order) if (BandSongBook.IsUnlocked(save, id)) songs.Add(id);
            if (songs.Count == 0) songs.Add(BandSongId.Village);

            var pool = new List<MonsterInstance>(pen);
            var trial = new List<MonsterInstance>();
            var combos = new List<BandCombo>();
            var specials = new List<BandSpecialCombo>();
            double best = double.MinValue;
            int maxSize = Math.Min(MaxMembers, pool.Count);
            for (int t = 0; t < Tries; t++)
            {
                // 앞쪽 size개를 섞어 뽑는다(부분 섞기).
                int size = MinMembers + (int)(random.NextDouble() * (maxSize - MinMembers + 1));
                for (int i = 0; i < size; i++)
                {
                    int j = i + (int)(random.NextDouble() * (pool.Count - i));
                    var tmp = pool[i]; pool[i] = pool[j]; pool[j] = tmp;
                }
                trial.Clear();
                for (int i = 0; i < size; i++) trial.Add(pool[i]);
                var song = songs[(int)(random.NextDouble() * songs.Count)];
                BandSongUnlocks.FindSpecial(trial, BandSongUnlocks.Special, specials);
                // 아직 못 이룬 특별 궁합이 모이면 그 라비들의 테마곡 한 조각을 들려준다(잠긴 곡을 미리 들려주는 것 자체가 단서).
                foreach (var sp in specials)
                    if (!save.FoundSpecialCombos.Contains(sp.Id)) { song = sp.Song; break; }
                BandRules.Combos(trial, song, combos);

                double score = random.NextDouble(); // 같은 점수끼리는 무작위
                foreach (var c in combos) score += save.FoundCombos.Contains((int)c) ? 2 : 10;
                // 특별 궁합은 라비를 모아야 하는 큰 목표라, 못 이룬 것이 모이면 기본 궁합보다 먼저 들려준다.
                foreach (var sp in specials) score += save.FoundSpecialCombos.Contains(sp.Id) ? 1 : 25;
                if (score <= best) continue;
                best = score;
                result.Song = song;
                result.Members.Clear();
                result.Members.AddRange(trial);
                result.Combos.Clear();
                result.Combos.AddRange(combos);
                result.Specials.Clear();
                result.Specials.AddRange(specials);
            }
            // 자리 순서를 파트 순서(리듬 → 반짝이)로: 편곡이 자리 번호로 소리를 나누므로 늘 같은 배치가 되게.
            result.Members.Sort((a, b) => PartOf(a).CompareTo(PartOf(b)));
            return true;
        }

        private static int PartOf(MonsterInstance m)
        {
            return (int)BandRules.VoiceOf(MonsterCatalog.Get(m.SpeciesId)).Part;
        }

        /// <summary>
        /// 들은 궁합을 힌트로 남긴다. 아직 공연으로 찾지 않은 궁합만 남기고, 같은 궁합을 다시 들으면 최근 편성으로 바꾼다.
        /// newlyHeard에는 이번에 처음 들은 궁합이 들어간다(알림용).
        /// </summary>
        public static void RememberHints(SaveData save, RanchJamPlan plan, List<BandCombo> newlyHeard)
        {
            newlyHeard.Clear();
            foreach (var c in plan.Combos)
            {
                if (save.FoundCombos.Contains((int)c)) continue;
                var hint = HintFor(save, c);
                if (hint == null)
                {
                    hint = new JamHint { Combo = (int)c };
                    save.JamHints.Add(hint);
                    newlyHeard.Add(c);
                }
                hint.Song = (int)plan.Song;
                hint.Species.Clear();
                foreach (var m in plan.Members) hint.Species.Add(m.SpeciesId);
            }
        }

        /// <summary>
        /// 들은 특별 궁합을 힌트로 남긴다(아직 공연으로 이루지 않은 것만). 라비 종은 그 특별 궁합의 종만 적는다
        /// (같이 있던 다른 라비까지 적으면 누가 열쇠인지 흐려진다). newlyHeard에는 처음 들은 것만.
        /// </summary>
        public static void RememberSpecialHints(SaveData save, RanchJamPlan plan, List<BandSpecialCombo> newlyHeard)
        {
            newlyHeard.Clear();
            foreach (var sp in plan.Specials)
            {
                if (save.FoundSpecialCombos.Contains(sp.Id)) continue;
                var hint = SpecialHintFor(save, sp);
                if (hint != null) continue;
                hint = new JamHint { Combo = SpecialHintOffset + sp.Id, Song = (int)sp.Song };
                hint.Species.AddRange(sp.Species);
                save.JamHints.Add(hint);
                newlyHeard.Add(sp);
            }
        }

        /// <summary>이 특별 궁합을 목장 합주에서 들었으면 그 힌트, 아니면 null.</summary>
        public static JamHint SpecialHintFor(SaveData save, BandSpecialCombo special)
        {
            foreach (var h in save.JamHints) if (h.Combo == SpecialHintOffset + special.Id) return h;
            return null;
        }

        /// <summary>이 궁합을 목장 합주에서 들었으면 그 힌트, 아니면 null.</summary>
        public static JamHint HintFor(SaveData save, BandCombo combo)
        {
            foreach (var h in save.JamHints) if (h.Combo == (int)combo) return h;
            return null;
        }
    }
}
