// 역할: 번역표(Strings.txt) 글에 직접 적은 숫자가 실제 규칙 코드 값과 같은지 검사한다. 어디에 쓰나: EditMode 테스트(Unity 없이 dotnet에서도 돈다).
// 왜: "설명 글과 실제 규칙이 다르다"는 버그가 반복됐다(공방 설명 "하프는 2레벨"·보리 하프 귀띔, 바위 "힘" 안내, PR 370·376).
//     규칙 값을 바꿔도 글 속 숫자는 아무도 모르게 남는다. 이제 글에 숫자를 쓰려면 아래 표에 "어느 규칙 값인지"를 같이 적어야 하고,
//     규칙 값이 바뀌면 이 테스트가 빨간불을 켠다.
// 새 글에 숫자를 쓸 때: 1) 되도록 {0}으로 코드 값을 끼운다(Loc.Format). 2) 못 끼우면 Facts에 (키, 숫자, 규칙 값)을 더한다.
//                      3) 규칙이 아닌 이름표 숫자(차례 번호·판 번호·글꼴 이름)는 Labels에 더한다.
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using BrambleSong.Logic;
using NUnit.Framework;

namespace BrambleSong.Tests
{
    public class RuleTextNumbersTests
    {
        /// <summary>글 속 숫자 하나 = 규칙 값 하나. Number는 글에 적힌 그대로, Rule은 코드에서 읽은 값.</summary>
        private struct Fact
        {
            public string Key, Number, What;
            public double Rule;
            public Fact(string key, string number, double rule, string what) { Key = key; Number = number; Rule = rule; What = what; }
        }

        private static IEnumerable<Fact> Facts()
        {
            yield return new Fact("tutorial.once.call.p2", "5", CallTraitRules.StrictLevel, "한 번만 놀라도 달아나는 목동 레벨");
            yield return new Fact("options.audio_offset.help", "16", CalibrationRules.TapsNeeded, "박자 맞춰 보기 누르는 횟수");
            yield return new Fact("options.audio_offset.zero", "0", new SettingsData().AudioOffsetMs, "소리 지연 보정을 되돌리는 값(처음 값)");
            for (int i = 1; i <= 4; i++) yield return new Fact("action.rhythm" + i, "4", BandChart.KeyCount(BandDifficulty.Easy), "4키 공연(쉬움)");
            yield return new Fact("options.keys.count.note", "6", BandChart.KeyCount(BandDifficulty.Hard), "6키 공연(어려움)");
            yield return new Fact("options.keys.count.note", "8", BandChart.KeyCount(BandDifficulty.Master), "8키 공연(마스터)");
            yield return new Fact("action.rhythm5", "6", BandChart.KeyCount(BandDifficulty.Hard), "6키 공연(어려움)");
            yield return new Fact("action.rhythm6", "6", BandChart.KeyCount(BandDifficulty.Hard), "6키 공연(어려움)");
            yield return new Fact("action.rhythm7", "8", BandChart.KeyCount(BandDifficulty.Master), "8키 공연(마스터)");
            yield return new Fact("action.rhythm8", "8", BandChart.KeyCount(BandDifficulty.Master), "8키 공연(마스터)");
            yield return new Fact("monster.snail.ability", "1", AbilityRules.GiftAmount, "이끼 가져오는 수");
            yield return new Fact("monster.mole.ability", "1", AbilityRules.GiftAmount, "돌 가져오는 수");
            yield return new Fact("monster.raccoon.ability", "1", AbilityRules.CoinsExtra, "테이밍 덤 멜");
            yield return new Fact("calm.harmony", "1.5", CalmSession.HarmonyBonus, "어울림 배율");
            yield return new Fact("calm.help", "8", CalmSession.HarmonyCombo, "어울림 시작 콤보");
            yield return new Fact("calm.g.countin", "4", GestureRules.AnswerCountInBeats, "대답 전 세는 박");
            yield return new Fact("band.board.title", "5", LocalBandLeaderboard.Keep, "내 순위표 칸 수");
            yield return new Fact("tutorial.once.b_workshop", "1", BuildingRules.WorkshopLevelFor(Instrument.Harp), "하프 만드는 공방 레벨");
            yield return new Fact("tutorial.once.b_workshop", "2", BuildingRules.WorkshopLevelFor(Instrument.Drum), "북 만드는 공방 레벨");
            yield return new Fact("tutorial.once.b_workshop", "2", InstrumentVersionRules.WorkshopLevelFor(InstrumentVersionRules.Electric), "전자 악기 소리 공방 레벨");
            yield return new Fact("tutorial.once.b_workshop", "3", InstrumentVersionRules.WorkshopLevelFor(InstrumentVersionRules.Synth), "신시사이저 소리 공방 레벨");
            yield return new Fact("tutorial.once.b_board", "3", RequestRules.MaxOpen, "게시판 의뢰 최대 수");
            yield return new Fact("tutorial.once.b_peddler", "3", PeddlerRules.OfferCount, "상인 물건 수");
            yield return new Fact("tutorial.once.band_timing", "20", BandTimingLog.TightMs, "아주 고른 흔들림(ms)");
            yield return new Fact("tutorial.once.ranch_zones", "3", FirstRanchLevelWith(RanchArea.Rocks), "바위·등불 구역 여는 목장 레벨");
            yield return new Fact("tutorial.once.ranch_zones", "3", FirstRanchLevelWith(RanchArea.Light), "바위·등불 구역 여는 목장 레벨");
            yield return new Fact("song.plenty.effect", "1", SongRules.PlentyBonus, "풍요의 노래 덤");
            // 한국어는 "둘·셋 이상"처럼 낱말로, 일본어·중국어는 숫자로 쓴 글. 숫자가 있는 언어에서 규칙 값과 견준다.
            yield return new Fact("band.combo.bigbeat.desc", "2", BandRules.BigBeatMin, "리듬 궁합 마리 수");
            yield return new Fact("band.combo.duet.desc", "2", BandRules.DuetMin, "주선율 궁합 마리 수");
            yield return new Fact("band.combo.fullband.desc", "5", BandRules.PartCount, "파트 수");
            yield return new Fact("band.combo.hometown.desc", "3", BandRules.HometownMin, "같은 서식지 궁합 마리 수");
            yield return new Fact("band.combo.onevoice.desc", "3", BandRules.OneVoiceMin, "같은 악기 궁합 마리 수");
            yield return new Fact("band.combo.nightchorus.desc", "3", BandRules.NightChorusMin, "밤 합창 궁합 마리 수");
            yield return new Fact("event.firefly.appear", "4", BuildingRules.KeyCountFor(1), "반딧불에 들려줄 기본 가락 가짓수");
            yield return new Fact("milestone.short.friends_all", "4", NeighborRules.Count, "이웃 수");
            yield return new Fact("milestone.short.instruments", "3", MilestoneRules.TargetOf(MilestoneRules.All[System.Array.FindIndex(MilestoneRules.All, d => d.Id == MilestoneId.AllInstruments)]), "악기 수");
            yield return new Fact("milestone.friends_all", "4", NeighborRules.Count, "이웃 수");
            yield return new Fact("village.jam.too_few", "2", RanchJamRules.MinMembers, "목장 합주 최소 마리");
            yield return new Fact("item.bag.desc_tier", "1", GearShopRules.BagExtraAmount, "채집 가방 덤 재료 수");
            yield return new Fact("item.tuning_fork.desc", "1", GearShopRules.TuningForkPhrases, "소리굽쇠로 아는 가락 토막");
            yield return new Fact("item.music_stand.desc", "1", GearShopRules.MusicStandForgives, "악보 받침이 봐주는 실수");
            yield return new Fact("habitat.stand_forgave", "1", GearShopRules.MusicStandForgives, "악보 받침이 봐주는 실수");
            yield return new Fact("item.lunchbox.desc", "1", GearShopRules.LunchboxUses, "도시락 하루 쓰는 수");
        }

        /// <summary>규칙 값이 아닌 이름표 숫자(차례 번호·판 번호·글꼴 이름·0ms 같은 기준점). 키 끝이 *이면 그 앞으로 시작하는 키 전부.</summary>
        private static readonly Dictionary<string, string[]> Labels = new Dictionary<string, string[]>
        {
            { "credits.*", null }, // 글꼴·라이선스 이름(1.1 등)
            { "action.rhythm1", new[] { "1" } }, { "action.rhythm2", new[] { "2" } }, { "action.rhythm3", new[] { "3" } }, // 왼쪽부터의 줄 번호
            { "action.play1", new[] { "1" } }, { "action.play2", new[] { "2" } }, { "action.play3", new[] { "3" } }, { "action.play4", new[] { "4" } },
            { "level.unlock.slot2", new[] { "2" } }, { "level.unlock.slot3", new[] { "3" } },
            { "level.unlock.grade2", new[] { "2" } }, { "level.unlock.grade3", new[] { "3" } },
            { "calm.g.countin", new[] { "1", "2", "3" } }, // 4·3·2·1 세기의 뒤 숫자
            { "tutorial.once.band_timing", new[] { "0" } }, // "0ms에 가까울수록"
            // "하루 1번"·"1일" 같은 하루 단위, 짝(두 마리), 두 배, 한 칸·한 마리 늘기는 규칙 값이 아니라 말의 단위다.
            { "village.ranch.row", new[] { "1" } }, { "level.src.concert", new[] { "1" } }, { "tame.result.produce", new[] { "1" } },
            { "village.board.swap_help", new[] { "1" } }, { "village.board.change_note", new[] { "1" } }, { "tutorial.once.b_board", new[] { "1" } }, { "tutorial.once.b_ranch", new[] { "1" } },
            { "tutorial.once.b_cabin", new[] { "1" } }, { "tutorial.once.b_stage", new[] { "1" } }, { "band.practice.bar_help", new[] { "0.1" } }, { "band.practice.key_nudge", new[] { "0.1" } },
            { "item.companion_slot.desc", new[] { "1" } },
            { "building.nursery.effect.1", new[] { "2" } }, { "village.nursery.help", new[] { "2" } }, { "village.reason.not_pair", new[] { "2" } },
            { "neighbor.bori.build_nursery", new[] { "2" } }, { "tutorial.once.b_nursery", new[] { "2" } },
            { "habitat.bush_favorite", new[] { "2" } }, { "habitat.bush_favorite_hint", new[] { "2" } },
            { "milestone.instruments", new[] { "3" } }, // 피리·북·하프 세 가지
            { "boss.stage1", new[] { "1" } }, { "boss.stage2", new[] { "2" } },
            { "dev.songtest.boss.first", new[] { "1" } }, { "dev.songtest.boss.concert", new[] { "2" } }, // 우두머리전 단계 이름
            { "boss.stage1_clear", new[] { "2" } }, { "boss.stage2_ready", new[] { "2" } }, { "boss.paused", new[] { "2" } },
        };

        private static readonly Regex Placeholder = new Regex(@"\{\d+(:[^}]*)?\}");
        private static readonly Regex Number = new Regex(@"[0-9０-９]+(?:\.[0-9]+)?");

        private static int FirstRanchLevelWith(RanchArea area)
        {
            for (int level = 1; level <= 10; level++)
                if (BuildingRules.OpenAreas(level).Contains(area)) return level;
            return -1;
        }

        private static LocalizationTable Load()
        {
            string path = StringsFileTests.FindStringsFile();
            Assert.IsNotNull(path, "번역표 파일을 찾지 못함");
            return LocalizationTable.Parse(File.ReadAllText(path));
        }

        /// <summary>글 속 숫자(자리표시 {0} 빼고). 전각 숫자(３)는 보통 숫자로 바꾼다.</summary>
        private static List<string> NumbersIn(string text)
        {
            var list = new List<string>();
            foreach (Match m in Number.Matches(Placeholder.Replace(text ?? "", "")))
            {
                var chars = m.Value.Select(c => c >= '０' && c <= '９' ? (char)('0' + (c - '０')) : c).ToArray();
                list.Add(new string(chars));
            }
            return list;
        }

        private static bool IsLabel(string key, string number)
        {
            foreach (var kv in Labels)
            {
                bool match = kv.Key.EndsWith("*") ? key.StartsWith(kv.Key.Substring(0, kv.Key.Length - 1)) : key == kv.Key;
                if (match && (kv.Value == null || kv.Value.Contains(number))) return true;
            }
            return false;
        }

        [Test]
        public void EveryNumberInTextIsTiedToARule()
        {
            var t = Load();
            var facts = Facts().ToList();
            var bad = new List<string>();
            foreach (string key in t.Keys)
            {
                foreach (Language lang in new[] { Language.Korean, Language.English, Language.Japanese, Language.ChineseSimplified })
                {
                    if (!t.HasOwnText(key, lang)) continue;
                    foreach (string n in NumbersIn(t.Get(key, lang)))
                    {
                        if (IsLabel(key, n)) continue;
                        if (facts.Any(f => f.Key == key && f.Number == n)) continue;
                        bad.Add(key + " [" + lang + "] \"" + n + "\"");
                    }
                }
            }
            Assert.IsEmpty(bad, "번역표 글에 규칙과 연결되지 않은 숫자가 있어요. {0}으로 코드 값을 끼우거나 RuleTextNumbersTests.Facts에 규칙 값을 적어 주세요:\n" + string.Join("\n", bad));
        }

        [Test]
        public void NumbersInTextMatchRuleValues()
        {
            var t = Load();
            var bad = new List<string>();
            foreach (var f in Facts())
            {
                if (!t.Has(f.Key)) { bad.Add(f.Key + ": 번역표에 없는 키(표에서 지우기)"); continue; }
                if (double.Parse(f.Number, System.Globalization.CultureInfo.InvariantCulture) != f.Rule)
                    bad.Add(f.Key + ": 글은 " + f.Number + "인데 규칙(" + f.What + ")은 " + f.Rule);
                bool shown = false;
                foreach (Language lang in new[] { Language.Korean, Language.English, Language.Japanese, Language.ChineseSimplified })
                    if (NumbersIn(t.Get(f.Key, lang)).Contains(f.Number)) shown = true;
                if (!shown) bad.Add(f.Key + ": 어느 언어 글에도 " + f.Number + "이(가) 없음(" + f.What + ", 글이 바뀌었으면 표도 고치기)");
            }
            Assert.IsEmpty(bad, "설명 글 숫자가 실제 규칙과 달라요:\n" + string.Join("\n", bad));
        }
    }
}
