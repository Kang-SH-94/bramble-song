// 역할: 소리 코드 규칙 테스트. 달래기 악보 형식(박자 약속), 난이도, 소리 키 목록, 소리 크기·이음매를 지킨다.
// 붙이는 곳: 없음 (EditMode 테스트, 자동 검사에서도 돈다).
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using BrambleSong.Logic;
using BrambleSong.Logic.Sound;
using NUnit.Framework;

namespace BrambleSong.Tests
{
    public class AudioTests
    {
        [Test]
        public void EveryMonsterHasChartsForItsMoods()
        {
            foreach (var spec in MonsterCatalog.All.Values)
            {
                Assert.IsTrue(CalmSongBook.Has(spec.Id, spec.StartMood), spec.Id + " 시작 기분 악보");
                // 전설 괴물은 특별한 곡 하나(시작 기분)만 둔다. (31종 PR에서 규칙 추가)
                // 흔적 우두머리도 보스전으로만 만나 기분이 바뀌지 않으니 한 곡만 둔다(12-18 우두머리 4종).
                // ★6 전설 별라비(별빛 숲, 12-20)도 깊은 곳에서 한 번 만나는 곡이라 한 곡만 둔다.
                if (!spec.IsFierce && !spec.IsLegend && !spec.IsTrailBoss && !(spec.GroveOnly && spec.Grade >= 6))
                {
                    // 달래기 중 불안 ↔ 궁금으로 바뀔 수 있다.
                    Assert.IsTrue(CalmSongBook.Has(spec.Id, Mood.Anxious), spec.Id + " 불안 악보");
                    Assert.IsTrue(CalmSongBook.Has(spec.Id, Mood.Curious), spec.Id + " 궁금 악보");
                }
            }
        }

        [Test]
        public void GetNeverReturnsNull()
        {
            Assert.IsNotNull(CalmSongBook.Get("boar", Mood.Anxious));
            Assert.IsNotNull(CalmSongBook.Get("없는괴물", Mood.Curious));
        }

        [Test]
        public void ChartsAreWellFormed()
        {
            foreach (var c in CalmSongBook.All.Values)
            {
                string name = c.BackingKey;
                Assert.AreEqual(2, c.StepsPerBeat, name);
                Assert.AreEqual(0, c.Steps.Length % 8, name + ": 마디(8칸) 단위여야 반주와 맞는다");
                Assert.IsTrue(c.Steps.All(s => s >= -1 && s <= 3), name + ": 줄은 0~3");
                Assert.GreaterOrEqual(c.NoteCount, 4, name);
                Assert.GreaterOrEqual(c.Steps[0], 0, name + ": 첫 칸은 음으로 시작한다(준비 박 다음 바로 칠 음이 보이게)");
                if (c.Instrument == Instrument.Drum)
                {
                    // 북 곡: 플레이어는 북 네 종류로 박을 치고, 가락은 반주가 부른다(사용자 의견: 북으로 가락을 치면 밋밋하다).
                    CollectionAssert.AreEqual(new[] { PhraseBook.DrumLow, PhraseBook.DrumMid, PhraseBook.DrumHigh, PhraseBook.DrumSlap }, c.LanePitches, name + ": 북 네 종류");
                    Assert.IsNotNull(c.LeadSteps, name + ": 북 곡은 반주가 가락을 부른다");
                    Assert.AreEqual(c.Steps.Length, c.LeadSteps.Length, name + ": 가락과 북 악보 길이");
                    int l = c.LeadPitches[0];
                    CollectionAssert.AreEqual(new[] { l, l + 2, l + 4, l + 7 }, c.LeadPitches, name + ": 가락 도 레 미 솔");
                }
                else
                {
                    int d = c.LanePitches[0];
                    CollectionAssert.AreEqual(new[] { d, d + 2, d + 4, d + 7 }, c.LanePitches, name + ": 도 레 미 솔");
                    Assert.IsNull(c.LeadSteps, name + ": 피리·하프 곡은 플레이어가 가락");
                }
                Assert.That(c.Difficulty, Is.InRange(1, 6), name); // ★6 주인 등급 곡(12-18)
                double chordBeats = Notation.Progression(c.Chords).Sum(x => x.Length);
                Assert.AreEqual(c.LoopBeats, chordBeats, 1e-9, name + ": 화음 진행 길이 = 악보 한 바퀴");
                Assert.AreEqual(c.LoopSeconds, c.Steps.Length * c.StepSeconds, 1e-9, name);
            }
        }

        [Test]
        public void HarderMonstersSoundMoreLikeMusic()
        {
            foreach (var c in CalmSongBook.All.Values)
            {
                var spec = MonsterCatalog.Get(c.SpeciesId);
                bool offbeat = Enumerable.Range(0, c.Steps.Length).Any(i => i % 2 == 1 && c.Steps[i] >= 0);
                int bars = c.Steps.Length / 8;
                int lanes = c.Steps.Where(s => s >= 0).Distinct().Count();
                if (c.Difficulty == 1)
                {
                    // 약한 괴물: 4분음표만(박 위에만 음).
                    Assert.IsFalse(offbeat, c.BackingKey + ": 난이도 1은 박 위에만");
                }
                // 괴물 표에 아직 없는 종(다른 작업이 추가 중)은 곡 규칙만 본다.
                // 전설 괴물(덤불노래새)은 드문 괴물이기도 하지만 마지막 목표라 사나운 괴물과 같은 5. (31종 PR에서 규칙 추가)
                // 흔적 우두머리는 서식지마다 한 등급 위라 등급(★3~6)이 곧 곡 난이도다(12-18).
                // 별빛 숲 라비(12-20)도 등급(★2~6)이 곧 곡 난이도다.
                if (spec != null && (spec.IsTrailBoss || spec.GroveOnly)) Assert.AreEqual(spec.Grade, c.Difficulty, c.BackingKey);
                else if (spec != null && (spec.IsFierce || spec.IsLegend)) Assert.AreEqual(5, c.Difficulty, c.BackingKey);
                else if (spec != null && spec.IsRare) Assert.AreEqual(4, c.Difficulty, c.BackingKey);
                if (c.Difficulty >= 4)
                {
                    Assert.IsTrue(offbeat, c.BackingKey + ": 어려운 곡은 엇박이 있다");
                    Assert.GreaterOrEqual(bars, 8, c.BackingKey + ": 어려운 곡은 8마디");
                    Assert.AreEqual(4, lanes, c.BackingKey + ": 네 음을 모두 쓴다");
                    Assert.GreaterOrEqual(Notation.Progression(c.Chords).Select(x => x.Name).Distinct().Count(), 4, c.BackingKey + ": 화음 진행");
                }
            }
            Assert.AreEqual(1, CalmSongBook.Get("mouse", Mood.Anxious).Difficulty);
        }

        [Test]
        public void EveryMonsterHasAShortQuietCall()
        {
            var keys = new HashSet<string>(SoundBank.All().Select(e => e.Key));
            foreach (var spec in MonsterCatalog.All.Values)
                Assert.IsTrue(keys.Contains(SoundKeys.MonsterCall(spec.Id)), spec.Id + " 울음");
            foreach (var id in MonsterCallBook.Species)
            {
                Assert.AreEqual("monster.call." + id, SoundKeys.MonsterCall(id));
                // 모든 곡이 있는 종은 울음도 있다(새 종을 넣을 때 빠뜨리지 않게).
                Assert.IsTrue(CalmSongBook.Has(id, Mood.Anxious) || CalmSongBook.Has(id, Mood.Curious) || CalmSongBook.Has(id, Mood.Angry), id);
            }
            foreach (var chart in CalmSongBook.All.Values)
                Assert.That(MonsterCallBook.Species, Does.Contain(chart.SpeciesId), chart.SpeciesId + " 울음이 없다");
            Assert.AreEqual(SoundKeys.MonsterCallDefault, SoundKeys.MonsterCall("없는괴물"));
            foreach (var e in MonsterCallBook.Entries())
            {
                var sound = e.Render();
                Assert.AreEqual(1, sound.Channels, e.Key);
                Assert.Less(sound.Seconds, 2.3, e.Key + " 짧게");
                Assert.LessOrEqual(Mixer.Peak(sound.Samples), 0.36f, e.Key + " 작게");
                Assert.Greater(Mixer.Peak(sound.Samples), 0.1f, e.Key + " 들린다");
            }
        }

        /// <summary>
        /// 규칙이 바뀜(12-22 사용자: 마을 축제 연주곡을 배경음악에도 적용). 녹음은 한 파일이라 마을 크기와 상관없이 같은 곡을 튼다.
        /// 어느 크기든 실제로 있는 소리여야 한다(없으면 마을이 무음).
        /// </summary>
        [Test]
        public void VillageMusicIsTheRecordedLoopAtEverySize()
        {
            var keys = new HashSet<string>(SoundBank.All().Select(e => e.Key).Concat(SoundBank.Recordings().Select(r => r.Key)));
            foreach (int n in new[] { SaveData.NewBuildingLevels().Sum(), 0, 5, 7, 10, 18 })
            {
                Assert.AreEqual(SoundKeys.MusicVillage, SoundKeys.VillageMusic(n), n.ToString());
                Assert.IsTrue(keys.Contains(SoundKeys.VillageMusic(n)), n.ToString());
            }
            var loop = SoundBank.Recordings().Single(r => r.Key == SoundKeys.MusicVillage);
            Assert.AreEqual(SoundCategory.Music, loop.Category, "배경음악은 압축한 채 메모리에 둔다");
        }

        [Test]
        public void DrumLanesSoundLikeDifferentDrums()
        {
            var voices = new[] { PhraseBook.DrumLow, PhraseBook.DrumMid, PhraseBook.DrumHigh, PhraseBook.DrumSlap }
                .Select(m => CalmSongBook.PlayerVoice(Instrument.Drum, m)).ToList();
            Assert.AreEqual(Voice.FrameDrum, voices[0]);
            Assert.AreEqual(Voice.Rim, voices[3]);
            Assert.AreEqual(CalmSongBook.RecordedVoice(Instrument.Harp), CalmSongBook.PlayerVoice(Instrument.Harp, 60)); // 하프는 높이로 나뉘지 않는다(녹음 하프로 바뀌어 기대값을 음색 함수로)
        }

        [Test]
        public void BackingLoopIsExactlyOneChartLoop()
        {
            // 반주 클립의 샘플 수가 악보 한 바퀴와 같아야, 클립을 이어 틀어도 판정 시간이 밀리지 않는다.
            foreach (var key in new[] { "mouse", "bear" })
            {
                var chart = CalmSongBook.Get(key, Mood.Anxious);
                var backing = Mixer.Render(CalmSongBook.BuildBacking(chart));
                var harmony = Mixer.Render(CalmSongBook.BuildHarmony(chart));
                int expected = (int)Math.Round(chart.LoopSeconds * SoundMath.SampleRate);
                Assert.AreEqual(expected, backing.Frames, key);
                Assert.AreEqual(expected, harmony.Frames, key);
                Assert.Less(Math.Abs(backing.Frames - chart.LoopSeconds * SoundMath.SampleRate), 1.0);
            }
        }

        [Test]
        public void AllSoundKeysExistAndAreUnique()
        {
            var keys = SoundBank.All().Select(e => e.Key).ToList();
            Assert.AreEqual(keys.Count, keys.Distinct().Count(), "키가 겹친다");
            Assert.AreEqual(keys.Count, keys.Select(SoundBank.FileName).Distinct().Count(), "파일 이름이 겹친다");
            var set = new HashSet<string>(keys);
            foreach (var r in SoundBank.Recordings()) Assert.IsTrue(set.Add(r.Key), "녹음 곡 키가 코드 소리와 겹친다: " + r.Key);
            if (BandScoreBook.UseRecordedSongs) { set.Add(SoundKeys.MusicVillageSmall); set.Add(SoundKeys.MusicVillageFull); } // 녹음 곡을 쓰는 동안은 틀지 않는 키
            foreach (var f in typeof(SoundKeys).GetFields(BindingFlags.Public | BindingFlags.Static).Where(f => f.IsLiteral))
            {
                Assert.IsTrue(set.Contains((string)f.GetValue(null)), "SoundBank에 없음: " + f.Name);
            }
            foreach (var c in CalmSongBook.All.Values)
            {
                Assert.IsTrue(set.Contains(c.BackingKey));
                Assert.IsTrue(set.Contains(c.HarmonyKey));
                foreach (Instrument inst in Enum.GetValues(typeof(Instrument)))
                {
                    foreach (int p in c.LanePitches) Assert.IsTrue(set.Contains(CalmSongBook.NoteKey(inst, p)), CalmSongBook.NoteKey(inst, p));
                }
            }
            foreach (HabitatId h in Enum.GetValues(typeof(HabitatId)))
            {
                Assert.IsTrue(set.Contains(SoundKeys.HabitatMusic(h)));
                foreach (TimeSlot t in Enum.GetValues(typeof(TimeSlot))) Assert.IsTrue(set.Contains(SoundKeys.HabitatAmbience(h, t)));
                foreach (TimeSlot t in Enum.GetValues(typeof(TimeSlot))) Assert.IsTrue(set.Contains(SoundKeys.HabitatMusic(h, t)), h + " " + t);
                // 밤에는 동굴 말고 자장가 변주가 나온다.
                if (h != HabitatId.Cave) Assert.AreNotEqual(SoundKeys.HabitatMusic(h), SoundKeys.HabitatMusic(h, TimeSlot.Night), h.ToString());
            }
        }

        [Test]
        public void EffectsAreShortQuietAndClean()
        {
            foreach (var e in SoundBank.All().Where(x => x.Category == SoundCategory.Sfx || x.Category == SoundCategory.Note))
            {
                var s = e.Render();
                Assert.Greater(s.Frames, 100, e.Key);
                Assert.LessOrEqual(s.Seconds, 4.0, e.Key + ": 효과음은 짧게");
                Assert.IsFalse(s.Samples.Any(float.IsNaN), e.Key);
                // 갑자기 큰 소리 금지: 최고 크기 0.8 이하(소리 규칙).
                Assert.LessOrEqual(Mixer.Peak(s.Samples), 0.801f, e.Key);
                Assert.AreEqual(1, s.Channels, e.Key + ": 효과음은 모노(용량)");
            }
        }

        [Test]
        public void LoopsHaveNoClickAtTheSeam()
        {
            foreach (var key in new[] { "calm.mouse.anxious", SoundKeys.AmbGlade })
            {
                var s = SoundBank.All().First(e => e.Key == key).Render();
                int ch = s.Channels;
                int n = s.Frames;
                // 끝 샘플과 첫 샘플의 차이가 평소 이웃 샘플 차이의 몇 배 안이면 이음매에서 딸깍 소리가 안 난다.
                double typical = 0;
                for (int i = 1; i < n; i++) typical = Math.Max(typical, Math.Abs(s.Samples[i * ch] - s.Samples[(i - 1) * ch]));
                double seam = Math.Abs(s.Samples[0] - s.Samples[(n - 1) * ch]);
                Assert.LessOrEqual(seam, typical * 1.01 + 1e-4, key);
                Assert.LessOrEqual(Mixer.Peak(s.Samples), 0.801f, key);
            }
        }

        [Test]
        public void RenderingIsDeterministic()
        {
            var e = SoundBank.All().First(x => x.Key == SoundKeys.BushRustle);
            CollectionAssert.AreEqual(e.Render().Samples, e.Render().Samples);
        }

        [Test]
        public void NoteNamesAndNotation()
        {
            Assert.AreEqual(60, SoundMath.NoteNameToMidi("C4"));
            Assert.AreEqual(69, SoundMath.NoteNameToMidi("A4"));
            Assert.AreEqual(54, SoundMath.NoteNameToMidi("F#3"));
            Assert.AreEqual(82, SoundMath.NoteNameToMidi("Bb5"));
            var part = new Part(Voice.Flute, 1f);
            double end = Notation.Melody(part, 4, "C5:1 r:.5 D5:.5 E5!", 0.8f);
            Assert.AreEqual(6.5, end, 1e-9);
            Assert.AreEqual(3, part.Notes.Count);
            Assert.AreEqual(5.5, part.Notes[1].Beat, 1e-9);
            CollectionAssert.AreEqual(new[] { -1, 0, 3, -1 }, CalmSongBook.ParseSteps("-1|4-"));
        }

        [Test]
        public void PlayerNotesAreInTune()
        {
            // 피리 A4(440Hz)를 그려 영점 교차 수로 높이를 잰다. 줄 뜯기(하프)는 소수 지연으로 맞췄는지 같이 본다.
            foreach (var voice in new[] { Voice.Flute, Voice.Harp })
            {
                var b = Voices.Render(voice, 69, 0.5, 1f, 1);
                int from = 4410, to = 4410 + 11025; // 0.1초 뒤부터 0.25초
                int crossings = 0;
                for (int i = from + 1; i < to; i++) if (b[i - 1] < 0 && b[i] >= 0) crossings++;
                double hz = crossings / 0.25;
                Assert.AreEqual(440, hz, 12, voice.ToString());
            }
        }
    }
}
