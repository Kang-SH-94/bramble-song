// 역할: 게임에 들어가는 모든 소리의 목록(키, 종류, 만드는 함수). 소리 만들기 메뉴와 미리듣기 도구가 이 목록을 그대로 돈다.
// 붙이는 곳: 없음 (엔진 없는 코드).
// 소리를 고치면 Version을 올린다. Unity가 열릴 때 버전이 다르면 소리를 다시 만든다.
using System;
using System.Collections.Generic;

namespace BrambleSong.Logic.Sound
{
    /// <summary>소리 종류. 종류마다 Unity 가져오기 설정(압축 방식)이 다르다.</summary>
    public enum SoundCategory
    {
        Music = 0,        // 배경음악: Vorbis, 메모리에 압축해 둔 채로 재생
        CalmBacking = 1,  // 달래기 반주: Vorbis, 박자를 맞추려고 불러올 때 풀어 둔다
        CalmHarmony = 2,  // 어울림 겹: 반주와 같다
        Note = 3,         // 플레이어 악기 음: ADPCM, 짧고 자주 나서 풀어 둔다
        Sfx = 4,          // 효과음: ADPCM
        Ambience = 5,     // 환경음(바람, 물): Vorbis
        Jingle = 6,       // 짧은 곡(친해짐, 하루 끝): Vorbis
        BandStem = 7,     // 공연 완성곡의 파트 갈래: Vorbis, 공연 직전에 풀어 두고 끝나면 내린다(박을 정확히)
        BandRecording = 8, // 녹음으로 받은 공연 곡(노래 포함): 갈래와 같고 음질만 더 높다. 코드로 그리지 않고 SongRecordings에서 복사한다
        BandRecordingFine = 9, // 조용한 부분이 긴 녹음 곡: BandRecording과 같고 음질을 더 높인다(BandScore.FineSound)
    }

    public sealed class SoundEntry
    {
        public string Key;
        public SoundCategory Category;
        public Func<RenderedSound> Render;

        public bool Loops
        {
            get { return Category == SoundCategory.Music || Category == SoundCategory.CalmBacking || Category == SoundCategory.CalmHarmony || Category == SoundCategory.Ambience; }
        }
    }

    /// <summary>녹음으로 받은 소리 하나: 소리 키, SongRecordings 폴더의 파일 이름, 종류(압축 방식).</summary>
    public struct SoundRecording
    {
        public string Key;
        public string File;
        public SoundCategory Category;
    }

    public static class SoundBank
    {
        /// <summary>소리 코드를 고치면 1 올린다. 에디터가 이 값으로 다시 만들지 정한다.</summary>
        public const int Version = 53;

        /// <summary>
        /// 소리 키 목록의 지문(FNV-1a). 에디터는 Version과 이 값이 같을 때만 소리를 다시 만들지 않는다.
        /// 왜: 새 소리(몸짓 울음)를 넣고 Version을 안 올려 Unity가 파일을 안 만들었고, 라비 부름이 무음이 됐다(시험 소감).
        /// 키를 더하거나 빼면 Version을 잊어도 다시 만든다. 소리 내용만 바꿀 때는 여전히 Version을 올린다.
        /// </summary>
        public static uint KeysFingerprint()
        {
            uint h = 2166136261;
            foreach (var e in All())
            {
                foreach (char c in e.Key) { h ^= c; h *= 16777619; }
                h ^= '|'; h *= 16777619;
            }
            foreach (var r in Recordings())
            {
                foreach (char c in r.Key) { h ^= c; h *= 16777619; }
                h ^= '|'; h *= 16777619;
            }
            return h;
        }

        /// <summary>
        /// 녹음으로 받은 공연 곡과 마을 배경음악. 코드로 그리는 소리(All)와 따로 둔다.
        /// 녹음 파일을 같은 이름으로 바꾸면 Version을 올린다.
        /// </summary>
        public static IEnumerable<SoundRecording> Recordings()
        {
            foreach (var score in BrambleSong.Logic.BandScoreBook.All())
                if (score.IsRecording) yield return new SoundRecording { Key = score.StemKeys[0], File = score.RecordingFile, Category = score.FineSound ? SoundCategory.BandRecordingFine : SoundCategory.BandRecording };
            if (BrambleSong.Logic.BandScoreBook.UseRecordedSongs)
                yield return new SoundRecording { Key = SoundKeys.MusicVillage, File = BrambleSong.Logic.BandScoreBook.VillageLoopFile, Category = SoundCategory.Music };
            var calls = BrambleSong.Logic.CallRules.Recordings;
            for (int i = 0; i < calls.GetLength(0); i++) yield return new SoundRecording { Key = calls[i, 0], File = calls[i, 1], Category = SoundCategory.Music };
        }

        /// <summary>Resources 안의 폴더 이름. Resources.Load(ResourceFolder + "/" + FileName(key)).</summary>
        public const string ResourceFolder = "Sound";

        /// <summary>파일 이름에는 점 대신 밑줄을 쓴다(확장자와 헷갈리지 않게).</summary>
        public static string FileName(string key)
        {
            return key.Replace('.', '_');
        }

        public static IEnumerable<SoundEntry> All()
        {
            foreach (var chart in BrambleSong.Logic.CalmSongBook.All.Values)
            {
                var c = chart;
                yield return new SoundEntry { Key = c.BackingKey, Category = SoundCategory.CalmBacking, Render = () => Mixer.Render(BrambleSong.Logic.CalmSongBook.BuildBacking(c)) };
                yield return new SoundEntry { Key = c.HarmonyKey, Category = SoundCategory.CalmHarmony, Render = () => Mixer.Render(BrambleSong.Logic.CalmSongBook.BuildHarmony(c)) };
            }
            foreach (var pair in BrambleSong.Logic.CalmSongBook.AllPlayerNotes())
            {
                var p = pair;
                yield return new SoundEntry
                {
                    Key = BrambleSong.Logic.CalmSongBook.NoteKey(p.Key, p.Value),
                    Category = SoundCategory.Note,
                    Render = () => Mixer.Render(BrambleSong.Logic.CalmSongBook.BuildPlayerNote(p.Key, p.Value), true),
                };
                if (BrambleSong.Logic.CalmSongBook.HasElectricTone(p.Key))
                {
                    for (int t = 2; t <= 3; t++)
                    {
                        int tier = t;
                        yield return new SoundEntry
                        {
                            Key = BrambleSong.Logic.CalmSongBook.NoteKey(p.Key, p.Value, tier),
                            Category = SoundCategory.Note,
                            Render = () => Mixer.Render(BrambleSong.Logic.CalmSongBook.BuildPlayerNote(p.Key, p.Value, tier), true),
                        };
                    }
                }
            }
            // 긴 음 파일: 이어지는 음색(오카리나·전자 오르간·신스)만, 악기·단계마다.
            foreach (var inst in new[] { BrambleSong.Logic.Instrument.Flute, BrambleSong.Logic.Instrument.Harp })
            {
                for (int t = 1; t <= 3; t++)
                {
                    if (!BrambleSong.Logic.CalmSongBook.HasLongNotes(inst, t)) continue;
                    foreach (int anchor in BrambleSong.Logic.CalmSongBook.LongNoteAnchors())
                    {
                        int m = anchor, tier = t;
                        var instrument = inst;
                        yield return new SoundEntry
                        {
                            Key = BrambleSong.Logic.CalmSongBook.LongNoteKey(instrument, m, tier),
                            Category = SoundCategory.Note,
                            Render = () => Mixer.Render(BrambleSong.Logic.CalmSongBook.BuildLongNote(instrument, m, tier), true),
                        };
                    }
                }
            }
            foreach (var backing in BrambleSong.Logic.HabitatBackingBook.All)
            {
                var b = backing;
                // 박에 맞춰 토막을 얹으므로 달래기 반주처럼 불러올 때 풀어 두고 이음매 없이 되풀이한다.
                yield return new SoundEntry { Key = b.Key, Category = SoundCategory.CalmBacking, Render = () => Mixer.Render(BrambleSong.Logic.HabitatBackingBook.BuildSong(b)) };
            }
            foreach (var e in BrambleSong.Logic.CalmCueBook.Entries()) yield return e;
            foreach (var e in MusicBook.Entries()) yield return e;
            foreach (var e in SfxBook.Entries()) yield return e;
            foreach (var e in MonsterCallBook.Entries()) yield return e;
            foreach (var e in MonsterCallBook.GestureEntries()) yield return e;
            foreach (var e in AmbienceBook.Entries()) yield return e;
            foreach (var e in SingVoiceBook.Entries()) yield return e;
            foreach (var score in BrambleSong.Logic.BandScoreBook.All())
            {
                if (score.IsRecording) continue; // 녹음 곡은 Recordings()
                // 폭풍 추격 연주곡은 언어 버전이 들어오면 어디서도 틀지 않는다(BandSongVersions.Ensure가 늘 버전으로 바꾼다). 용량을 아끼려고 만들지 않는다.
                if (score == BrambleSong.Logic.BandScoreBook.Get(BrambleSong.Logic.BandSongId.StormChase) && BrambleSong.Logic.BandSongVersions.Ready.Count > 0) continue;
                foreach (var part in BrambleSong.Logic.BandScoreBook.StemParts)
                {
                    var sc = score;
                    var pt = part;
                    yield return new SoundEntry { Key = sc.StemKeys[(int)pt], Category = SoundCategory.BandStem, Render = () => BrambleSong.Logic.BandScoreBook.RenderStem(sc, pt) };
                }
            }
        }
    }
}
