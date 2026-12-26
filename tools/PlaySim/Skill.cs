// 역할: 가상 플레이어의 손으로 진짜 테이밍(CalmSession)과 진짜 공연(BandPlaySession)을 쳐 보고 성공·등급을 돌려준다.
// 붙이는 곳: 없음(콘솔 도구 tools/PlaySim). Sim이 부른다.
// 왜: 성공 확률을 손으로 적어 두면 판정 폭·벌점·빠르기를 바꿔도 가상 플레이 결과가 그대로였다.
using System;
using System.Collections.Generic;
using BrambleSong.Logic;

struct TameTry
{
    public bool Ok;
    public CalmRank Rank;
    public double Seconds;
}

static class Skill
{
    /// <summary>테이밍 한 판이 이보다 길면 그만둔 것으로 본다(초).</summary>
    const double TameGiveUp = 240;
    const double Step = 1.0 / 60;
    /// <summary>한 곡·난이도를 이만큼 쳐 보고 그 가운데서 뽑는다. 날마다 새로 치면 느리기만 하고 결과는 같다.</summary>
    const int ConcertTries = 12;

    public static double Gauss(Random rng)
    {
        return Math.Sqrt(-2 * Math.Log(1 - rng.NextDouble())) * Math.Cos(2 * Math.PI * rng.NextDouble());
    }

    struct Key { public double Time; public int Note; public bool Down; }

    public static TameTry Tame(Persona p, MonsterSpec spec, SaveData save, IRandom random, Random rng)
    {
        var mods = new AlertModifiers { LevelGap = TameLevelRules.Gap(spec.Grade, ShepherdLevelRules.Level(save)) };
        var boosts = new CalmBoosts { KeyCount = TamingStarRules.KeysFor(spec.Grade, 4) };
        var s = new CalmSession(spec, 0, save.Day, 0, mods, random, CalmStyle.GestureAnswer, boosts) { ForgivesLeft = GearShopRules.Forgives(save) };
        var keys = new List<Key>();
        var planned = new HashSet<int>();
        double t = 0;
        for (; t < TameGiveUp; t += Step)
        {
            foreach (var n in s.Notes)
            {
                if (n.Judged || !planned.Add(n.Index)) continue;
                if (rng.NextDouble() < p.NoteMiss) continue;
                double at = n.Time + Gauss(rng) * p.HitSigma;
                int note = rng.NextDouble() < p.WrongKey ? (n.Note + 1 + rng.Next(3)) % 4 : n.Note;
                keys.Add(new Key { Time = at, Note = note, Down = true });
                keys.Add(new Key { Time = at + Math.Max(0.06, n.HoldBeats * s.SecondsPerBeat), Note = note });
            }
            for (int i = keys.Count - 1; i >= 0; i--)
            {
                if (keys[i].Time > t) continue;
                var k = keys[i];
                keys.RemoveAt(i);
                if (k.Down) s.Play(k.Note, k.Time); else s.Release(k.Note, k.Time);
            }
            s.Tick(t);
            if (s.IsFailed || s.IsCompleted) break;
        }
        return new TameTry { Ok = s.IsCompleted && !s.IsFailed, Rank = CalmGrade.Rank(s.PerfectCount, s.GoodCount, s.MissCount), Seconds = t };
    }

    /// <summary>
    /// 손 솜씨별 표: 별마다 테이밍 성공률과, 초반에 칠 수 있는 곡의 난이도별 점수·등급. --skill로 부른다.
    /// 같은 판을 "헛누름 벌점이 없었다면"으로도 셈해, 점수가 낮은 까닭이 박자인지 벌점인지 나눠 본다.
    /// </summary>
    public static void Table(System.Text.StringBuilder sb)
    {
        var hands = new[]
        {
            new Persona { Name = "h1", Ko = "리듬 게임을 해 본 사람(±25ms, 실수 1%)", HitSigma = 0.025, NoteMiss = 0.005, WrongKey = 0.005 },
            new Persona { Name = "h2", Ko = "조금 해 본 사람(±40ms, 실수 5%)", HitSigma = 0.04, NoteMiss = 0.025, WrongKey = 0.025 },
            new Persona { Name = "h3", Ko = "처음 하는 사람(±55ms, 실수 10%)", HitSigma = 0.055, NoteMiss = 0.05, WrongKey = 0.05 },
            new Persona { Name = "h4", Ko = "많이 서툰 사람(±80ms, 실수 20%)", HitSigma = 0.08, NoteMiss = 0.1, WrongKey = 0.1 },
            new Persona { Name = "h5", Ko = "거의 못 따라오는 사람(±120ms, 실수 40%)", HitSigma = 0.12, NoteMiss = 0.2, WrongKey = 0.2 },
        };
        var songs = new[] { BandSongId.Festival, BandSongId.FirstStage, BandSongId.UnsentLetter, BandSongId.FluteMedley };
        foreach (var h in hands)
        {
            sb.AppendLine("### " + h.Ko);
            for (int star = 1; star <= 5; star++)
            {
                int ok = 0, all = 0; double sec = 0;
                var save = new SaveData { Day = 4, ShepherdExp = ShepherdLevelRules.TotalFor(Math.Max(3, ShepherdLevelRules.RecommendedLevel(star))) };
                foreach (var spec in MonsterCatalog.All.Values)
                {
                    if (spec.Grade != star || spec.IsTrailBoss) continue;
                    for (int i = 0; i < 20; i++) { var t = Tame(h, spec, save, new SeededRandom(i * 31 + 5), new Random(i)); all++; if (t.Ok) ok++; sec += t.Seconds; }
                }
                sb.Append((star > 1 ? ", " : "- 테이밍: ") + "★" + star + " " + (100.0 * ok / all).ToString("0") + "%(" + (sec / all).ToString("0") + "초)");
            }
            sb.AppendLine();
            foreach (var id in songs)
                foreach (BandDifficulty d in Enum.GetValues(typeof(BandDifficulty)))
                {
                    double score = 0, free = 0;
                    var ranks = new int[6]; var ranksFree = new int[6];
                    for (int i = 0; i < ConcertTries; i++)
                    {
                        var s = PlayBand(h, id, d, new Random(77 + i));
                        int noPenalty = (int)Math.Min(BandPlaySession.MaxScore, s.Score + BandPlaySession.AccuracyShare * BandPlaySession.EmptyPressCost * s.EmptyPress / Math.Max(1, s.Units));
                        score += s.Score; free += noPenalty;
                        ranks[(int)s.Rank]++; ranksFree[(int)BandPlaySession.RankFor(noPenalty)]++;
                    }
                    sb.AppendLine("- " + id + " " + d + ": " + (score / ConcertTries / 10000).ToString("0") + "만 " + Most(ranks) + " / 헛누름 벌점 없으면 " + (free / ConcertTries / 10000).ToString("0") + "만 " + Most(ranksFree));
                }
        }
    }

    static BandRank Most(int[] ranks) { int best = 0; for (int i = 1; i < ranks.Length; i++) if (ranks[i] > ranks[best]) best = i; return (BandRank)best; }

    static readonly Dictionary<(string, BandSongId, BandDifficulty), List<BandResult>> Concerts = new Dictionary<(string, BandSongId, BandDifficulty), List<BandResult>>();
    static readonly Dictionary<BandSongId, double> SongSeconds = new Dictionary<BandSongId, double>();

    public static double SecondsOf(BandSongId id)
    {
        if (SongSeconds.TryGetValue(id, out var v)) return v;
        var song = BandSongBook.Get(id);
        return SongSeconds[id] = song.StepCount * song.StepSeconds;
    }

    public static BandResult Concert(Persona p, BandSongId id, BandDifficulty d, Random rng)
    {
        if (!Concerts.TryGetValue((p.Name, id, d), out var list))
        {
            Concerts[(p.Name, id, d)] = list = new List<BandResult>();
            for (int i = 0; i < ConcertTries; i++) list.Add(PlayConcert(p, id, d, new Random(77 + i)));
        }
        return list[rng.Next(list.Count)];
    }

    static BandResult PlayConcert(Persona p, BandSongId id, BandDifficulty d, Random rng)
    {
        var s = PlayBand(p, id, d, rng);
        return new BandResult { Song = id, Difficulty = d, Score = s.Score, Rank = s.Rank, FullCombo = s.FullCombo, MaxCombo = s.MaxCombo };
    }

    static BandPlaySession PlayBand(Persona p, BandSongId id, BandDifficulty d, Random rng)
    {
        var band = new List<MonsterInstance>();
        foreach (var x in new[] { "mole", "deer", "fox" }) band.Add(new MonsterInstance { Id = band.Count + 1, SpeciesId = x, Level = 1 });
        var song = BandSongBook.Get(id);
        var chart = new List<BandChartNote>();
        BandConcertChart.Build(song, band, d, 4, 0, song.StepSeconds, 0, -1, -1, new List<BandNote>(), chart);
        var s = new BandPlaySession(chart, song.StepSeconds, d);
        var keys = new List<Key>();
        foreach (var n in s.Notes)
        {
            if (rng.NextDouble() < p.NoteMiss) continue;
            double at = s.TimeOf(n) + Gauss(rng) * p.HitSigma;
            int lane = rng.NextDouble() < p.WrongKey ? (n.Lane + 1 + rng.Next(3)) % 4 : n.Lane;
            keys.Add(new Key { Time = at, Note = lane, Down = true });
            keys.Add(new Key { Time = n.HoldSteps > 0 ? Math.Max(at + 0.06, s.EndTimeOf(n) - 0.02) : at + 0.06, Note = lane });
        }
        keys.Sort((a, b) => a.Time.CompareTo(b.Time));
        int next = 0;
        double end = s.Notes.Count > 0 ? s.EndTimeOf(s.Notes[s.Notes.Count - 1]) + 1 : 0;
        for (double now = -2; now < end; now += Step)
        {
            for (; next < keys.Count && keys[next].Time <= now; next++)
                if (keys[next].Down) s.Press(keys[next].Note, keys[next].Time); else s.Release(keys[next].Note, keys[next].Time);
            s.Tick(now);
        }
        return s;
    }
}
