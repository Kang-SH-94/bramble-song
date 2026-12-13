// 역할: 소리 배열을 16비트 WAV 파일 바이트로 바꾼다.
// 붙이는 곳: 없음 (엔진 없는 코드). 소리 만들기 메뉴가 Audio/Generated에 쓸 때, 미리듣기 도구가 쓸 때 쓴다.
// Unity가 WAV를 읽어 Vorbis·ADPCM으로 압축해 빌드에 넣으므로, WAV 자체 크기는 설치 용량과 상관없다.
using System;
using System.IO;

namespace BrambleSong.Logic.Sound
{
    public static class WavFile
    {
        /// <param name="interleaved">채널이 번갈아 든 샘플(-1~1). 스테레오면 L,R,L,R…</param>
        public static byte[] Encode(float[] interleaved, int channels, int sampleRate)
        {
            int dataBytes = interleaved.Length * 2;
            using (var ms = new MemoryStream(44 + dataBytes))
            using (var w = new BinaryWriter(ms))
            {
                w.Write(new[] { (byte)'R', (byte)'I', (byte)'F', (byte)'F' });
                w.Write(36 + dataBytes);
                w.Write(new[] { (byte)'W', (byte)'A', (byte)'V', (byte)'E' });
                w.Write(new[] { (byte)'f', (byte)'m', (byte)'t', (byte)' ' });
                w.Write(16);
                w.Write((short)1);
                w.Write((short)channels);
                w.Write(sampleRate);
                w.Write(sampleRate * channels * 2);
                w.Write((short)(channels * 2));
                w.Write((short)16);
                w.Write(new[] { (byte)'d', (byte)'a', (byte)'t', (byte)'a' });
                w.Write(dataBytes);
                for (int i = 0; i < interleaved.Length; i++)
                {
                    float s = Math.Max(-1f, Math.Min(1f, interleaved[i]));
                    w.Write((short)Math.Round(s * 32767f));
                }
                w.Flush();
                return ms.ToArray();
            }
        }
    }
}
