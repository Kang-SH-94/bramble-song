// 역할: SoundBank의 모든 소리를 WAV로 뽑는다. 사용법: dotnet run --project tools/AudioPreview -- <출력 폴더> [키 앞부분]
// Unity 메뉴와 같은 코드(SoundBank)를 쓰므로 여기서 들리는 소리가 게임 소리와 같다.
using System;
using System.Diagnostics;
using System.Collections.Generic;
using System.IO;
using BrambleSong.Logic.Sound;

public static class Program
{
    private static int WriteWaves(string samples)
    {
        string repo = Path.GetFullPath(Path.Combine(samples, ".."));
        var scores = new List<BrambleSong.Logic.BandScore>(BrambleSong.Logic.BandScoreBook.All());
        var lines = new string[scores.Count];
        System.Threading.Tasks.Parallel.For(0, scores.Count, new System.Threading.Tasks.ParallelOptions { MaxDegreeOfParallelism = 3 }, i =>
        {
            var sc = scores[i];
            // 길이는 게임이 쓰는 곡 길이(언어 버전도 저마다 곡 표가 있다)
            BrambleSong.Logic.BandSong song = null;
            foreach (BrambleSong.Logic.BandSongId id in Enum.GetValues(typeof(BrambleSong.Logic.BandSongId)))
                if (ReferenceEquals(BrambleSong.Logic.BandScoreBook.Get(id), sc)) song = BrambleSong.Logic.BandSongBook.Get(id);
            double seconds = BrambleSong.Logic.BandPracticeRange.SecondsOf(song);
            float[] data;
            int channels, rate;
            if (sc.IsRecording) { data = Decode(Path.Combine(repo, "SongRecordings", sc.RecordingFile)); channels = 1; rate = 22050; }
            else { var full = Mixer.Render(sc.Song); data = full.Samples; channels = full.Channels; rate = SoundMath.SampleRate; }
            lines[i] = sc.Id + "\t" + BrambleSong.Logic.SongWave.Encode(BrambleSong.Logic.SongWave.Measure(data, channels, rate, seconds));
            Console.WriteLine($"{sc.Id}\t곡 {seconds:0.0}초\t소리 {data.Length / channels / (double)rate:0.0}초");
        });
        string path = Path.Combine(repo, "Assets/_Project/Art/Songs/Resources/SongWaves.txt");
        File.WriteAllText(path, string.Join("\n", lines) + "\n");
        Console.WriteLine(path);
        return 0;
    }

    /// <summary>녹음 파일을 ffmpeg로 풀어 한 줄기 소리로 읽는다.</summary>
    private static float[] Decode(string file)
    {
        var info = new ProcessStartInfo("ffmpeg") { RedirectStandardOutput = true, RedirectStandardError = false };
        foreach (var a in new[] { "-v", "error", "-i", file, "-ac", "1", "-ar", "22050", "-f", "f32le", "-" }) info.ArgumentList.Add(a);
        using (var p = Process.Start(info))
        using (var ms = new MemoryStream())
        {
            p.StandardOutput.BaseStream.CopyTo(ms);
            p.WaitForExit();
            if (p.ExitCode != 0 || ms.Length == 0) throw new Exception("소리를 못 읽었어요: " + file);
            var data = new float[ms.Length / 4];
            Buffer.BlockCopy(ms.GetBuffer(), 0, data, 0, data.Length * 4);
            return data;
        }
    }

    public static int Main(string[] args)
    {
        string outDir = args.Length > 0 ? args[0] : "audio-preview";
        string filter = args.Length > 1 ? args[1] : "";
        Directory.CreateDirectory(outDir);
        // 게임과 같게 악기 녹음(SoundSamples)을 먼저 읽는다(Unity의 AudioGenerator와 같은 순서).
        string samples = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../../../SoundSamples"));
        if (!Directory.Exists(samples)) samples = Path.GetFullPath("SoundSamples");
        Console.WriteLine("녹음 " + SampleLibrary.LoadFolder(samples) + "개: " + samples);
        // 연습 탭 곡 막대에 그릴 소리 크기 표. 사용법: dotnet run --project tools/AudioPreview -- . waves  (저장소 폴더에서. 새 곡을 넣거나 곡을 바꾸면 다시 돌린다)
        if (filter == "waves") return WriteWaves(samples);
        var total = Stopwatch.StartNew();
        foreach (var entry in SoundBank.All())
        {
            if (!entry.Key.StartsWith(filter, StringComparison.Ordinal)) continue;
            var sw = Stopwatch.StartNew();
            var sound = entry.Render();
            File.WriteAllBytes(Path.Combine(outDir, SoundBank.FileName(entry.Key) + ".wav"), WavFile.Encode(sound.Samples, sound.Channels, SoundMath.SampleRate));
            Console.WriteLine($"{entry.Key}\t{entry.Category}\t{sound.Seconds:0.00}s\tpeak {Mixer.Peak(sound.Samples):0.00}\trms {Mixer.RmsDb(sound.Samples):0.0}dB\t{sw.ElapsedMilliseconds}ms");
        }
        // 미리듣기용: 달래기 곡을 "잘 쳤을 때" 소리로. 첫 바퀴는 반주 + 플레이어 음, 둘째 바퀴는 어울림 겹까지.
        if (filter == "" || filter == "preview")
        {
            foreach (var chart in BrambleSong.Logic.CalmSongBook.All.Values)
            {
                var song = BrambleSong.Logic.CalmSongBook.BuildBacking(chart);
                var harmony = BrambleSong.Logic.CalmSongBook.BuildHarmony(chart);
                song.Loop = false;
                double loop = chart.LoopBeats;
                int times = loop < 12 ? 3 : 2;
                var baseParts = new System.Collections.Generic.List<Part>(song.Parts);
                foreach (var p in baseParts)
                {
                    var copy = new System.Collections.Generic.List<NoteEvent>(p.Notes);
                    for (int k = 1; k < times; k++)
                        foreach (var n in copy) p.Notes.Add(new NoteEvent { Beat = n.Beat + loop * k, Length = n.Length, Midi = n.Midi, Velocity = n.Velocity });
                }
                var playerParts = new System.Collections.Generic.Dictionary<Voice, Part>();
                var hum = song.NewPart(Voice.Hum, 0.55f, 0.25f, 0.5f);
                for (int k = 0; k < times; k++)
                {
                    for (int i = 0; i < chart.Steps.Length; i++)
                    {
                        if (chart.Steps[i] < 0) continue;
                        int midi = chart.LanePitches[chart.Steps[i]];
                        var v = BrambleSong.Logic.CalmSongBook.PlayerVoice(chart.Instrument, midi);
                        Part player;
                        if (!playerParts.TryGetValue(v, out player)) playerParts[v] = player = song.NewPart(v, 0.9f, 0.05f, 0.25f);
                        player.Add(loop * k + i / 2.0, 0.45, midi, 0.85f);
                    }
                    if (k == times - 1)
                        foreach (var n in harmony.Parts[0].Notes) hum.Add(n.Beat + loop * k, n.Length, n.Midi, n.Velocity);
                }
                song.LengthBeats = loop * times;
                song.TargetRmsDb = -20;
                var sound = Mixer.Render(song);
                File.WriteAllBytes(Path.Combine(outDir, "preview_" + SoundBank.FileName(chart.BackingKey) + ".wav"), WavFile.Encode(sound.Samples, sound.Channels, SoundMath.SampleRate));
            }
        }
        // 하모니 밴드 완성곡(BandScoreBook): 전체 합주 + 파트 하나씩 뺀 소리(어느 라비가 무슨 소리를 내는지 들어 보게).
        if (filter == "bandscore" || filter.StartsWith("bandscore:"))
        {
            // bandscore = 마을 축제, bandscore:moon_lullaby 처럼 완성곡 이름을 붙이면 그 곡.
            string want = filter.Length > 10 ? filter.Substring(10) : "village_fair";
            BrambleSong.Logic.BandScore sc = null;
            foreach (var x in BrambleSong.Logic.BandScoreBook.All()) if (x.Id == want) sc = x;
            if (sc == null) { Console.WriteLine("그런 완성곡이 없어요: " + want); return 1; }
            var full = Mixer.Render(sc.Song);
            File.WriteAllBytes(Path.Combine(outDir, "band_" + sc.Id + ".wav"), WavFile.Encode(full.Samples, full.Channels, SoundMath.SampleRate));
            Console.WriteLine($"band_{sc.Id}\t{full.Seconds:0.00}s\tpeak {Mixer.Peak(full.Samples):0.00}\trms {Mixer.RmsDb(full.Samples):0.0}dB");
            // 파트마다 혼자 들어 보기(다른 파트 소리 0).
            foreach (var kv in sc.Parts)
            {
                var keep = new Dictionary<Part, float>();
                foreach (var p in sc.Song.Parts) { keep[p] = p.Gain; if (!kv.Value.Contains(p)) p.Gain = 0f; }
                var solo = Mixer.Render(sc.Song);
                File.WriteAllBytes(Path.Combine(outDir, "band_" + sc.Id + "_" + kv.Key.ToString().ToLowerInvariant() + ".wav"), WavFile.Encode(solo.Samples, solo.Channels, SoundMath.SampleRate));
                foreach (var p in sc.Song.Parts) p.Gain = keep[p];
            }
            return 0;
        }
        // 꾸민 곡(음색) 갈래를 게임과 같은 방법(BandScoreVariant.RenderStems)으로 그려 걸린 시간을 보고, 다 더한 소리를 쓴다.
        // 예: bandvariant:village_fair:0,0,0,4,0  (파트별 음색 번호)
        if (filter.StartsWith("bandvariant:"))
        {
            var parts = filter.Split(':');
            BrambleSong.Logic.BandScore sc = null;
            foreach (var x in BrambleSong.Logic.BandScoreBook.All()) if (x.Id == parts[1]) sc = x;
            if (sc == null) { Console.WriteLine("그런 완성곡이 없어요: " + parts[1]); return 1; }
            var tones = new List<int>();
            if (parts.Length > 2) foreach (var t in parts[2].Split(',')) tones.Add(int.Parse(t));
            var v = BrambleSong.Logic.BandScoreVariant.Make(sc, tones);
            var watch = System.Diagnostics.Stopwatch.StartNew();
            var stems = BrambleSong.Logic.BandScoreVariant.RenderStems(v, 2);
            Console.WriteLine($"갈래 {stems.Length}개 그리기 {watch.ElapsedMilliseconds}ms");
            var sum = new float[stems[0].Samples.Length];
            foreach (var st in stems) for (int k = 0; k < sum.Length; k++) sum[k] += st.Samples[k];
            File.WriteAllBytes(Path.Combine(outDir, "bandvariant_" + sc.Id + ".wav"), WavFile.Encode(sum, stems[0].Channels, SoundMath.SampleRate));
            Console.WriteLine($"peak {Mixer.Peak(sum):0.00} rms {Mixer.RmsDb(sum):0.0}dB");
            return 0;
        }
        if (filter == "bandhit")
        {
            // 공연 손맛 소리 미리듣기: 마을 축제 + 다섯 파트 라비가 다 선 편성의 쉬움·보통 악보 자리에 "탁"을 얹는다(자동 연주처럼 모두 완벽).
            var sc = BrambleSong.Logic.BandScoreBook.Get(BrambleSong.Logic.BandSongId.Festival);
            var song = BrambleSong.Logic.BandSongBook.Get(BrambleSong.Logic.BandSongId.Festival);
            var members = new List<BrambleSong.Logic.MonsterInstance>();
            foreach (var part in BrambleSong.Logic.BandScoreBook.StemParts)
                foreach (var spec in BrambleSong.Logic.MonsterCatalog.All.Values)
                    if (BrambleSong.Logic.BandRules.VoiceOf(spec).Part == part) { members.Add(new BrambleSong.Logic.MonsterInstance { SpeciesId = spec.Id }); break; }
            var notes = new List<BrambleSong.Logic.BandNote>();
            BrambleSong.Logic.BandScoreBook.ToNotes(sc, members, notes);
            RenderedSound tap = null, tapP = null;
            foreach (var e in SoundBank.All())
            {
                if (e.Key == SoundKeys.BandHit) tap = e.Render();
                if (e.Key == SoundKeys.BandHitPerfect) tapP = e.Render();
            }
            var full = Mixer.Render(sc.Song);
            double stepSec = song.StepSeconds;
            foreach (var d in new[] { BrambleSong.Logic.BandDifficulty.Easy, BrambleSong.Logic.BandDifficulty.Normal })
            {
                var chart = new List<BrambleSong.Logic.BandChartNote>();
                BrambleSong.Logic.BandChart.Build(song, notes, members, d, chart);
                var mix = (float[])full.Samples.Clone();
                double last = -1;
                foreach (var c in chart)
                {
                    if (c.Step == last) continue;
                    last = c.Step;
                    var t = tapP; // 자동 연주라 모두 완벽
                    int s0 = (int)(c.Step * stepSec * SoundMath.SampleRate);
                    for (int i = 0; i < t.Samples.Length; i++)
                    {
                        int j = (s0 + i) * 2;
                        if (j + 1 >= mix.Length) break;
                        float v = t.Samples[i] * 0.5f; // 공연 기본 크기 hitTapVolume 0.5
                        mix[j] += v; mix[j + 1] += v;
                    }
                }
                string name = "band_hit_" + d.ToString().ToLowerInvariant() + ".wav";
                File.WriteAllBytes(Path.Combine(outDir, name), WavFile.Encode(mix, 2, SoundMath.SampleRate));
                Console.WriteLine(name + " notes " + chart.Count);
            }
            return 0;
        }
        // 미리듣기 페이지용 악보 목록.
        var json = new System.Text.StringBuilder("[");
        foreach (var c in BrambleSong.Logic.CalmSongBook.All.Values)
        {
            if (json.Length > 1) json.Append(',');
            json.Append("{\"id\":\"").Append(c.SpeciesId).Append("\",\"mood\":\"").Append(c.Mood.ToString().ToLowerInvariant())
                .Append("\",\"bpm\":").Append(c.Bpm).Append(",\"difficulty\":").Append(c.Difficulty)
                .Append(",\"instrument\":\"").Append(c.Instrument.ToString().ToLowerInvariant()).Append("\",\"chords\":\"").Append(c.Chords)
                .Append("\",\"steps\":[").Append(string.Join(",", c.Steps)).Append("]}");
        }
        File.WriteAllText(Path.Combine(outDir, "charts.json"), json.Append(']').ToString());
        Console.WriteLine($"total {total.ElapsedMilliseconds}ms");
        return 0;
    }
}
