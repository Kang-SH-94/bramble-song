// 역할: SoundBank의 모든 소리를 WAV로 뽑는다. 사용법: dotnet run --project tools/AudioPreview -- <출력 폴더> [키 앞부분]
// Unity 메뉴와 같은 코드(SoundBank)를 쓰므로 여기서 들리는 소리가 게임 소리와 같다.
using System;
using System.Diagnostics;
using System.IO;
using BrambleSong.Logic.Sound;

public static class Program
{
    public static int Main(string[] args)
    {
        string outDir = args.Length > 0 ? args[0] : "audio-preview";
        string filter = args.Length > 1 ? args[1] : "";
        Directory.CreateDirectory(outDir);
        var total = Stopwatch.StartNew();
        foreach (var entry in SoundBank.All())
        {
            if (!entry.Key.StartsWith(filter, StringComparison.Ordinal)) continue;
            var sw = Stopwatch.StartNew();
            var sound = entry.Render();
            File.WriteAllBytes(Path.Combine(outDir, SoundBank.FileName(entry.Key) + ".wav"), WavFile.Encode(sound.Samples, sound.Channels, SoundMath.SampleRate));
            Console.WriteLine($"{entry.Key}\t{entry.Category}\t{sound.Seconds:0.00}s\tpeak {Mixer.Peak(sound.Samples):0.00}\trms {Mixer.RmsDb(sound.Samples):0.0}dB\t{sw.ElapsedMilliseconds}ms");
        }
        Console.WriteLine($"total {total.ElapsedMilliseconds}ms");
        return 0;
    }
}
