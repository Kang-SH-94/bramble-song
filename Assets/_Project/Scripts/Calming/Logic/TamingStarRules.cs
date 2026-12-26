// 역할: 별(라비 등급)마다 테이밍의 빠르기, 엇박을 넣는지, 쓰는 키 수를 정하는 표 한 곳과, 그 표로 부름 가락 자리를 만드는 규칙.
// 붙이는 곳: 없음 (엔진 없는 규칙 코드). CalmSession(몸짓 방식)·CalmHud(빠르기 글)·HabitatController·SongTestScreen(키 수)이 읽는다.
// 왜: 별 6개(은하거북 88)가 별 5개(폭풍매 128)보다 느리고, 반 박 8칸을 7~8개로 채워 고른 연타라 더 쉬웠다(사용자 12-26).
//     난이도 차이는 빠르기로 낸다. 엇박은 비율이 아니라 넣느냐 안 넣느냐로만 나눈다. 판정 폭은 모든 별이 같다.
using System;

namespace BrambleSong.Logic
{
    public static class TamingStarRules
    {
        /// <summary>기능 스위치(작업 규칙 9번): 끄면 빠르기는 테마 곡 그대로, 부름은 예전 GestureRules.BuildCall로 돌아간다.</summary>
        public static readonly bool Enabled = true;

        /// <summary>
        /// 기능 스위치: 켜면 예전처럼 악기 등급(4·6·8키)이 테이밍 키 수를 정한다. 끄면 아래 KeysByStar 표만 본다.
        /// 끈 까닭: 악기를 올리면 같은 라비가 오히려 어려워졌다(사용자 12-26 "4키 고정"). 꺼져 있는 동안 키를 늘리는
        /// "다듬기"(공방)와 목동 레벨 표의 악기 단계도 함께 숨는다. 얻는 것이 없는데 재료를 받지 않으려는 것이다.
        /// </summary>
        public static readonly bool KeysFollowInstrument = false;

        public const int MaxStar = 6;

        /// <summary>가장 빠른 테이밍. 더 어려운 라비가 생기면 이보다 빠르게 하지 않고 KeysByStar의 키 수를 늘린다(사용자 12-26).</summary>
        public const double FastestBpm = 140;

        /// <summary>별마다 쓰는 키 수(별 1개부터). 4·6·8만 넣는다. 6키·8키 몸짓은 그대로 남아 있어 숫자만 바꾸면 켜진다.</summary>
        private static readonly int[] KeysByStar = { 4, 4, 4, 4, 4, 4 };

        // 별마다 테이밍 빠르기의 처음~끝. 별끼리 겹치지 않아야 별이 많을수록 늘 더 빠르다.
        private static readonly double[] MinBpm = { 86, 94, 102, 110, 122, 134 };
        private static readonly double[] MaxBpm = { 92, 100, 108, 116, 128, FastestBpm };
        // 그 별 라비들의 테마 곡 빠르기 처음~끝. 이 폭을 위 폭으로 옮겨, 같은 별 안에서는 느린 라비와 빠른 라비의 차례가 그대로다.
        private static readonly double[] SongMin = { 86, 84, 82, 84, 98, 88 };
        private static readonly double[] SongMax = { 104, 108, 110, 110, 128, 104 };

        private static int Index(int star) { return Math.Max(1, Math.Min(MaxStar, star)) - 1; }

        public static double SlowestBpm(int star) { return MinBpm[Index(star)]; }
        public static double QuickestBpm(int star) { return MaxBpm[Index(star)]; }

        /// <summary>엇박(정박을 비우고 박 사이를 치는 자리)을 넣는 별인지. 별 4개부터.</summary>
        public static bool Syncopated(int star) { return star >= 4; }

        /// <summary>이 라비를 테이밍하는 빠르기. 테마 곡 자체의 빠르기(도감·미리 듣기)는 바꾸지 않는다.</summary>
        public static double BpmFor(int star, double songBpm)
        {
            // 반주를 깔 때는 곡과 박이 맞아야 하므로 곡 빠르기를 그대로 쓴다.
            if (!Enabled || GestureRules.BackingEnabled || !GestureRules.Enabled) return songBpm;
            int i = Index(star);
            double t = Math.Max(0, Math.Min(1, (songBpm - SongMin[i]) / (SongMax[i] - SongMin[i])));
            return Math.Round(MinBpm[i] + t * (MaxBpm[i] - MinBpm[i]));
        }

        /// <summary>테이밍에서 쓰는 키 수.</summary>
        /// <param name="instrumentKeys">든 악기의 키 수(BuildingRules.KeyCountFor). KeysFollowInstrument가 켜졌을 때만 쓴다.</param>
        public static int KeysFor(int star, int instrumentKeys)
        {
            return KeysFollowInstrument ? instrumentKeys : KeysByStar[Index(star)];
        }

        /// <summary>
        /// 화면에 알려도 되는 취향인지. 어느 별에서도 안 쓰는 키의 가락(옛 6키·8키 저장에 남은 것)은 불 수 없으니 숨긴다.
        /// </summary>
        public static bool TasteShown(TasteCue cue)
        {
            if (cue < TasteCue.LikesLeap || cue > TasteCue.LikesHush || KeysFollowInstrument) return true;
            int kind = (int)PhraseKind.Leap + (cue - TasteCue.LikesLeap);
            foreach (int keys in KeysByStar) if (kind < keys) return true;
            return false;
        }

        // 엇박 부름 틀. 한 글자 = 반 박, x = 짧게, o = 길게(뒤가 비어 길게 누를 틈이 있음), . = 쉼.
        // 난수로 자리를 고르면 빈칸이 고르게 흩어지거나 다 차서 엇박으로 안 들린다. 그래서 정박을 비운 자리를 손으로 정했다(사용자가 쳐 본 가락).
        private static readonly string[] FourStar = { "x.xx.xx.", "xx.xx.x.", "xx.x.xx.", "x.xx.x.x", "o..xx.xx", "xx.x.x.x", "o..x.xx." };
        private static readonly string[] FiveStar = { "xx.xxxx.", "xxxx.xx.", "x.xx.xxx", "xx.xx.xx", "xx.x.xxx", "xx.xx.x.", "xx.o..x." };
        private static readonly string[] SixStar = { "xx.xxx.x", "xxxx.xxx", "xx.xxxxx", ".xxx.xxx", "xx.x.xxx", "xxxxxx.x", "xx.xx.xx", "xx.o..xx" };

        private static string[] PatternsFor(int star) { return star >= 6 ? SixStar : star == 5 ? FiveStar : FourStar; }

        /// <summary>등급 표(GestureRules.ForGrade)에 이 표의 값을 얹는다. 벌점·판정 폭은 그대로 둔다.</summary>
        public static void Apply(GestureTierRules tier)
        {
            if (!Enabled || !Syncopated(tier.Grade)) return;
            // 몸짓 수는 틀에 든 수를 따른다(편안함이 다 차는 양을 정하는 데 쓰인다).
            int min = int.MaxValue, max = 0;
            foreach (var p in PatternsFor(tier.Grade))
            {
                int n = 0;
                foreach (char c in p) if (c != '.') n++;
                min = Math.Min(min, n);
                max = Math.Max(max, n);
            }
            tier.MinGestures = min;
            tier.MaxGestures = max;
            tier.HoldChance = 1; // 길게 누를 자리는 틀이 정한다(1.5박 이상 빈 곳은 모두 'o')
        }

        /// <summary>
        /// 부름 마디 하나를 만든다. 쓰는 법은 GestureRules.BuildCall과 같다. previous에는 앞 부름의 틀 번호를 넣어 두고(처음 -1),
        /// 같은 틀이 잇달아 나오지 않게 한다. 메모리 새로 안 씀.
        /// </summary>
        public static int BuildCall(GestureTierRules rules, Mood mood, double progress, IRandom random, double[] positions, PhraseKind[] kinds, ref int previous)
        {
            int n;
            if (Enabled && Syncopated(rules.Grade)) n = FromPattern(PatternsFor(rules.Grade), random, positions, ref previous);
            else if (Enabled && rules.HalfBeats) n = BetweenBeats(rules, progress, random, positions);
            else return GestureRules.BuildCall(rules, mood, progress, random, positions, kinds);
            for (int i = 0; i < n; i++)
            {
                kinds[i] = GestureRules.PickKind(mood, random, rules.KindCount);
                // 반 박 이웃은 다른 키로 한다. 빠른 곡에서 한 손가락으로 반 박을 이어 치면 "안 눌린다"고 느껴진다.
                if (i > 0 && positions[i] - positions[i - 1] < 0.75 && kinds[i] == kinds[i - 1])
                    kinds[i] = (PhraseKind)(((int)kinds[i] + 1 + (int)(random.NextDouble() * (rules.KindCount - 1))) % rules.KindCount);
            }
            return n;
        }

        private static int FromPattern(string[] patterns, IRandom random, double[] positions, ref int previous)
        {
            int pick = (int)(random.NextDouble() * patterns.Length);
            // 첫 부름은 마디 첫 박에서 시작하는 틀만(어디서 시작하는지 읽기 쉽게). 뒤에서는 첫 박을 비운 틀도 나온다.
            while (pick == previous || (previous < 0 && patterns[pick][0] == '.')) pick = (pick + 1) % patterns.Length;
            previous = pick;
            int n = 0;
            string p = patterns[pick];
            for (int i = 0; i < p.Length; i++) if (p[i] != '.') positions[n++] = i * 0.5;
            return n;
        }

        /// <summary>엇박 없는 반 박(별 3개): 반 박 몸짓은 앞뒤 정박이 모두 찬 사이에만 놓아, 정박을 비우지 않는다.</summary>
        private static int BetweenBeats(GestureTierRules rules, double progress, IRandom random, double[] positions)
        {
            int span = rules.MaxGestures - rules.MinGestures + 1;
            int count = rules.MinGestures + (int)(Math.Max(0, Math.Min(0.999, progress)) * span);
            int halves = Math.Max(count - GestureRules.CallBeats, random.NextDouble() < 0.5 ? 1 : 0);
            // 정박이 셋이면 비는 정박은 둘째나 셋째 박 하나다. 넷째 박을 비우면 마디 끝이 허전하고, 첫 박은 늘 시작이다.
            int skip = count - halves < GestureRules.CallBeats ? 1 + (int)(random.NextDouble() * 2) : -1;
            // 반 박이 들어갈 자리: 비는 박과 맞닿지 않은 곳. 자리는 늘 하나 이상이고, 정박이 다 차면 셋이다.
            int gaps = 0;
            for (int b = 0; b < 3; b++) if (b != skip && b + 1 != skip) gaps++;
            int gap = halves > 0 ? (int)(random.NextDouble() * gaps) : -1;
            int n = 0;
            for (int b = 0; b < GestureRules.CallBeats; b++)
            {
                if (b == skip) continue;
                positions[n++] = b;
                if (b < 3 && b + 1 != skip && gap-- == 0) positions[n++] = b + 0.5;
            }
            return n;
        }
    }
}
