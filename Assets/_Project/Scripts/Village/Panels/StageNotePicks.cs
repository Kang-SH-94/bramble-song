// 역할: 무대 창의 "노트 양(난이도)"과 "키 수" 고르기 칸. 두 값은 서로 따로다: 하나를 바꿔도 다른 하나는 그대로다.
// 붙이는 곳: 없음 (일반 C# 클래스). 무대 창의 악단 탭과 연습 탭이 하나씩 들고, 글을 다시 만들 때 Refresh, OnGUI에서 Draw를 부른다.
// 저장: 노트 양 = SaveData.BandDifficultyPick, 키 수 = SaveData.BandKeyPick(읽을 때는 BandChart.PickedKeys, 처음은 4키).
// 왜 따로 두나: 두 탭에 같은 칸을 두 번 적으면 한쪽만 고쳐져 다시 어긋난다. 난이도 칸에 키 수를 적지 않는 것도 여기 한곳에서 지킨다
//     ("6키"가 붙어 있으면 난이도를 바꿀 때 키도 바뀌는 것처럼 보인다는 사용자 지적).
using BrambleSong.Audio;
using BrambleSong.Logic;
using BrambleSong.Logic.Sound;
using UnityEngine;

namespace BrambleSong.Village
{
    public sealed class StageNotePicks
    {
        /// <summary>칸 높이(논리 픽셀, 제목 붙은 칸 전체).</summary>
        public const float AmountHeight = 50, KeysHeight = 38;

        private readonly string[] names = new string[BandChart.DifficultyCount], subs = new string[BandChart.DifficultyCount];
        private readonly string[] keyLabels = new string[BandChart.KeyPicks.Length];
        private string amountTitle, keyTitle;

        /// <summary>글을 다시 만든다. 저장 값·곡·언어가 바뀔 때만 부른다(그리기에서는 문자열을 만들지 않게).</summary>
        public void Refresh(SaveData save, BandSongId song)
        {
            amountTitle = VillageText.Get("band.diff.title", "난이도 · 노트 양을 골라요");
            keyTitle = VillageText.Get("band.keymode.title", "키 수 · 난이도를 바꿔도 그대로예요");
            string keys = VillageText.Get("band.keys", "키");
            for (int i = 0; i < keyLabels.Length; i++) keyLabels[i] = BandChart.KeyPicks[i] + keys;
            for (int i = 0; i < names.Length; i++)
            {
                names[i] = StagePanel.DifficultyName((BandDifficulty)i);
                subs[i] = SubText(save, song, (BandDifficulty)i);
            }
        }

        /// <summary>난이도 단추 아랫줄: 쳐 본 난이도는 최고 랭크, 처음이면 "처음엔 여기!", 아니면 노트 양.</summary>
        public static string SubText(SaveData save, BandSongId song, BandDifficulty difficulty)
        {
            var rec = BandRecords.Find(save, song, difficulty, BandShortSongs.Picked(save, song));
            if (rec != null && rec.Plays > 0 && rec.BestScore > 0)
                return VillageText.Format("band.diff.best", "최고 {0}", BandPlaySession.RankText((BandRank)rec.BestRank) + (rec.FullCombo ? "★" : ""));
            return difficulty == BandDifficulty.Easy && StageGuideRules.IsFirstTime(save) ? VillageText.Get("band.amount.first", "처음엔 여기!") : AmountText(difficulty);
        }

        /// <summary>난이도 단계 숫자 옆에 적는 짧은 글: 쳐 본 난이도는 최고 랭크, 아니면 없음(null). 단계를 끄면 예전 글 그대로.</summary>
        public static string ShortSubText(SaveData save, BandSongId song, BandDifficulty difficulty)
        {
            if (!BandLevels.Enabled) return SubText(save, song, difficulty);
            var rec = BandRecords.Find(save, song, difficulty, BandShortSongs.Picked(save, song));
            return rec != null && rec.Plays > 0 && rec.BestScore > 0 ? BandPlaySession.RankText((BandRank)rec.BestRank) + (rec.FullCombo ? "★" : "") : null;
        }

        /// <summary>노트 양 칸: 쉬움 초록 · 보통 파랑 · 어려움 주황 · 마스터 보라. 아랫줄은 노트 양, 쳐 본 난이도는 최고 랭크. 바꿨으면 true(부른 쪽이 저장).</summary>
        public bool DrawAmount(Rect c, SaveData save, bool enabled)
        {
            float s = VillageGui.S;
            StageGui.Section(c, amountTitle, UiSkin.Lighten(UiSkin.DifficultyColors[1], 0.4f), "icon.hud.combo");
            return DrawAmountButtons(new Rect(c.x + 8 * s, c.y + 10 * s, c.width - 16 * s, 32 * s), save, enabled);
        }

        /// <summary>노트 양 버튼 넷만(제목 칸 없이). 무대 창 공연 탭처럼 이미 칸 안에 있을 때 쓴다.</summary>
        public bool DrawAmountButtons(Rect row, SaveData save, bool enabled)
        {
            float s = VillageGui.S;
            float w = (row.width - 4 * s * (names.Length - 1)) / names.Length;
            for (int i = 0; i < names.Length; i++)
            {
                var r = new Rect(row.x + i * (w + 4 * s), row.y, w, row.height);
                if (!StageGui.Colored(r, names[i], subs[i], UiSkin.DifficultyColors[i], save.BandDifficultyPick == i, enabled) || save.BandDifficultyPick == i) continue;
                save.BandDifficultyPick = i;
                AudioService.PlaySfx(SoundKeys.UiToggle);
                return true;
            }
            return false;
        }

        /// <summary>키 수 칸: 4 · 6 · 8키, 고른 것 = 금빛. 바꿨으면 true(부른 쪽이 저장).</summary>
        public bool DrawKeys(Rect c, SaveData save, bool enabled)
        {
            float s = VillageGui.S;
            StageGui.Section(c, keyTitle, UiSkin.Lighten(UiSkin.DifficultyColors[1], 0.4f), "icon.keyboard");
            float w = (c.width - 16 * s - 4 * s * (keyLabels.Length - 1)) / keyLabels.Length;
            int now = BandChart.PickedKeys(save.BandKeyPick);
            for (int i = 0; i < keyLabels.Length; i++)
            {
                var r = new Rect(c.x + 8 * s + i * (w + 4 * s), c.y + 10 * s, w, 21 * s);
                bool on = now == BandChart.KeyPicks[i];
                if (!StageGui.Button(r, keyLabels[i], on ? StageGui.Look.Selected : StageGui.Look.Normal, enabled) || on) continue;
                save.BandKeyPick = BandChart.KeyPicks[i];
                AudioService.PlaySfx(SoundKeys.UiToggle);
                return true;
            }
            return false;
        }

        /// <summary>난이도가 정하는 노트 양을 쉬운 말로.</summary>
        private static string AmountText(BandDifficulty d)
        {
            switch (d)
            {
                case BandDifficulty.Easy: return VillageText.Get("band.amount.easy", "노트 적게");
                case BandDifficulty.Normal: return VillageText.Get("band.amount.normal", "노트 적당히");
                case BandDifficulty.Hard: return VillageText.Get("band.amount.hard", "노트 많이");
                default: return VillageText.Get("band.amount.master", "노트 가득");
            }
        }
    }
}
