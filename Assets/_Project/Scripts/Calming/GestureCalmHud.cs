// 역할: 새 달래기 방식 "몸짓 읽고 대답하기"의 가운데 칸을 그린다(OnGUI): 괴물 부름 4박 칸, 큰 몸짓 표시, 내 대답 4박 칸, 키 칸,
//       그리고 효과(박마다 칸이 숨 쉬듯 밝아짐, 맞히면 번지는 고리와 불꽃, 마디를 다 맞히면 금빛 물결, 좋아하는 가락이면 별 터짐, 빈 박 취향 글).
// 붙이는 곳: 없음 (CalmHud.DrawCalm이 Session.Style이 GestureAnswer일 때 노트 길 대신 부른다).
// 성능: 불꽃은 정해 둔 배열 칸(MaxSparks)을 돌려 쓰고, 위치는 생긴 시각에서 계산해 매 프레임 메모리를 새로 쓰지 않는다(작업 규칙 1번).
using BrambleSong.Core.Logic;
using BrambleSong.Logic;
using UnityEngine;
using Unity.Scripting.LifecycleManagement;

namespace BrambleSong
{
    public static class GestureCalmHud
    {
        // 세기 숫자 글(매 프레임 숫자를 글로 바꾸지 않게 미리 둔다).
        private static readonly string[] CountDigits = { "", "1", "2", "3", "4" };
        // 반 박 자리 점(음·이어짐·쉼). 줄마다 매 프레임 다시 채워 쓰는 고정 배열이라 메모리를 새로 쓰지 않는다.
        private static readonly HalfBeatMark[] restMarks = new HalfBeatMark[RestDotRules.Slots];
        /// <summary>기능 스위치(작업 규칙 9번): 대답하는 동안 부름 줄에 선이 지나가며 방울이 번쩍인다(시안 3번).</summary>
        private const bool CallFollowsAnswer = true;
        /// <summary>부름 방울 번쩍임이 사라지는 데 걸리는 박 수(반 박보다 짧게: 붙은 엇박끼리 번쩍임이 안 겹친다).</summary>
        private const float FollowFlashBeats = 0.45f;

        /// <summary>몸짓(가락) 종류별 색: 꼬리(내려오는 가락), 앞발(화음), 귀(튀는 가락), 고개(떨림). 노트 길 색과 같은 순서.</summary>
        public static readonly Color[] KindColors = CalmCabinet.LaneColors; // 6·8키 넷(발·몸·등·입)은 앞 넷과 헷갈리지 않게 색상환의 빈자리 색. 색은 CalmCabinet 한곳에서 정한다

        private static readonly string[] PartNames = { "꼬리", "앞발", "귀", "고개", "발", "몸", "등", "입" };
        /// <summary>지금 달래는 라비의 몸짓 부위 키(GestureBodyParts). 꼬리 없는 라비에 "꼬리"가 뜨지 않게 종마다 다르다.</summary>
        [NoAutoStaticsCleanup] // 빠른 Play(도메인 다시 읽기 끔): 이 클래스의 ResetStatics가 Play마다 직접 되돌린다
        private static string[] partKeys = GestureBodyParts.KeysFor(null);
        private static readonly string[] PhraseKeys =
        {
            "calm.g.phrase.fall", "calm.g.phrase.swell", "calm.g.phrase.bounce", "calm.g.phrase.trill",
            "calm.g.phrase.leap", "calm.g.phrase.turn", "calm.g.phrase.climb", "calm.g.phrase.hush",
        };
        private static readonly string[] PhraseNames =
        {
            "내려오는 가락", "포근한 화음", "통통 튀는 가락", "반짝이는 떨림",
            "껑충 뛰는 가락", "빙글 도는 가락", "차곡차곡 오르는 가락", "숨 고르는 긴 음",
        };

        // 키 칸을 손가락 자리 순서로 놓는 표(칸 번호 → 키·몸짓 번호). 4키 D F J K, 6키 S D F J K L, 8키 A S D F J K L ;.
        private static readonly int[] Columns4 = { 0, 1, 2, 3 };
        private static readonly int[] Columns6 = { 4, 0, 1, 2, 3, 5 };
        private static readonly int[] Columns8 = { 6, 4, 0, 1, 2, 3, 5, 7 };

        /// <summary>키 수(4·6·8)의 칸 순서 표.</summary>
        public static int[] ColumnsFor(int keyCount)
        {
            return keyCount >= 8 ? Columns8 : keyCount >= 6 ? Columns6 : Columns4;
        }
        private static readonly string[] TasteKeys =
        {
            "", "calm.taste.1", "calm.taste.2", "calm.taste.3", "calm.taste.4", "calm.taste.5",
            "calm.taste.6", "calm.taste.7", "calm.taste.8", "calm.taste.9", "calm.taste.10",
            "calm.taste.11", "calm.taste.12", "calm.taste.13", "calm.taste.14",
        };
        private static readonly string[] TasteNames =
        {
            "", "좋아함: 내려오는 가락", "좋아함: 포근한 화음", "좋아함: 통통 튀는 가락", "좋아함: 반짝이는 떨림", "좋아함: 바뀌는 가락",
            "좋아함: 같은 가락 묵직하게", "싫어함: 반짝이는 떨림", "싫어함: 쉴 틈 없이 불기", "싫어함: 같은 가락 반복", "싫어함: 통통 튀는 가락",
            "좋아함: 껑충 뛰는 가락", "좋아함: 빙글 도는 가락", "좋아함: 차곡차곡 오르는 가락", "좋아함: 숨 고르는 긴 음",
        };

        // 칸 = 방울(32) + 그 밑 몸짓 이름(12) + 박 점. 방울에는 키 글자를 쓰고 몸짓 이름은 밑에 작게(키를 외우지 않게, 시험 소감).
        private const float SlotHeight = 56;
        private const float LabelHeight = 16;
        /// <summary>박 줄을 장 안쪽으로 들이는 폭(배율 1). 방울은 이제 칸 안에만 놓이므로(MarkLayoutRules.BeatX) 유리 테와 띄울 만큼만.</summary>
        // 예전 12: 마지막 엇박 방울이 줄 밖으로 걸쳐 그려질 자리였다. 그 대신 칸을 넓혔다(테이밍 시험 소감).
        private const float RowInset = 4;
        private const float MotifBottom = 8; // 좋아하는 가락 글 아래 여백(종이 칸의 찢긴 가장자리에 닿지 않게)
        private const int MaxSparks = 48;

        // 불꽃: 생긴 시각·자리·속도·색. 위치는 시각에서 계산한다(따로 움직이는 코드가 없다).
        [NoAutoStaticsCleanup] // 빠른 Play(도메인 다시 읽기 끔): 이 클래스의 ResetStatics가 Play마다 직접 되돌린다
        private static readonly float[] sparkAt = new float[MaxSparks];
        [NoAutoStaticsCleanup] // 빠른 Play(도메인 다시 읽기 끔): 이 클래스의 ResetStatics가 Play마다 직접 되돌린다
        private static readonly Vector2[] sparkPos = new Vector2[MaxSparks];
        [NoAutoStaticsCleanup] // 빠른 Play(도메인 다시 읽기 끔): 이 클래스의 ResetStatics가 Play마다 직접 되돌린다
        private static readonly Vector2[] sparkVel = new Vector2[MaxSparks];
        [NoAutoStaticsCleanup] // 빠른 Play(도메인 다시 읽기 끔): 이 클래스의 ResetStatics가 Play마다 직접 되돌린다
        private static readonly Color[] sparkCol = new Color[MaxSparks];
        [NoAutoStaticsCleanup] // 빠른 Play(도메인 다시 읽기 끔): 이 클래스의 ResetStatics가 Play마다 직접 되돌린다
        private static int sparkNext;
        [NoAutoStaticsCleanup] // 빠른 Play(도메인 다시 읽기 끔): 이 클래스의 ResetStatics가 Play마다 직접 되돌린다
        private static float seenJudgeAt = -10;
        [NoAutoStaticsCleanup] // 빠른 Play(도메인 다시 읽기 끔): 이 클래스의 ResetStatics가 Play마다 직접 되돌린다
        private static double seenMotifAt = -99;
        [NoAutoStaticsCleanup] // 빠른 Play(도메인 다시 읽기 끔): 이 클래스의 ResetStatics가 Play마다 직접 되돌린다
        private static double seenCleanAt = -99;
        [NoAutoStaticsCleanup] // 빠른 Play(도메인 다시 읽기 끔): 이 클래스의 ResetStatics가 Play마다 직접 되돌린다
        private static float burstAt = -10;
        [NoAutoStaticsCleanup] // 빠른 Play(도메인 다시 읽기 끔): 이 클래스의 ResetStatics가 Play마다 직접 되돌린다
        private static Vector2 burstPos;
        [NoAutoStaticsCleanup] // 빠른 Play(도메인 다시 읽기 끔): 이 클래스의 ResetStatics가 Play마다 직접 되돌린다
        private static Color burstCol;
        [NoAutoStaticsCleanup] // 빠른 Play(도메인 다시 읽기 끔): 이 클래스의 ResetStatics가 Play마다 직접 되돌린다
        private static float cleanFxAt = -10;
        [NoAutoStaticsCleanup] // 빠른 Play(도메인 다시 읽기 끔): 이 클래스의 ResetStatics가 Play마다 직접 되돌린다
        private static float motifFxAt = -10;
        // "좋아하는 가락: 꼬리 → 앞발 → 꼬리" 글. 달래기(세션)나 언어가 바뀔 때만 만든다(매 프레임 글 합치기 없음).
        [NoAutoStaticsCleanup] // 빠른 Play(도메인 다시 읽기 끔): 이 클래스의 ResetStatics가 Play마다 직접 되돌린다
        private static CalmSession motifSession;
        [NoAutoStaticsCleanup] // 빠른 Play(도메인 다시 읽기 끔): 이 클래스의 ResetStatics가 Play마다 직접 되돌린다
        private static string motifText, motifFormat;
        [NoAutoStaticsCleanup] // 빠른 Play(도메인 다시 읽기 끔): 이 클래스의 ResetStatics가 Play마다 직접 되돌린다
        private static float motifWidth;
        [NoAutoStaticsCleanup] // 빠른 Play(도메인 다시 읽기 끔): 이 클래스의 ResetStatics가 Play마다 직접 되돌린다
        private static int motifLines = 1;

        // 효과 시각을 적어 둔 달래기. 새 달래기가 시작되면 지난 효과를 지운다(서식지 시계는 들어갈 때마다 0부터라 지난 시각이 미래가 된다).
        [NoAutoStaticsCleanup] // 빠른 Play(도메인 다시 읽기 끔): 이 클래스의 ResetStatics가 Play마다 직접 되돌린다
        private static CalmSession fxSession;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            fxSession = null;
            ClearFx();
            reactionTitle = null;
            reactionTitleFor = -1;
            motifSession = null;
            motifText = motifFormat = null;
            motifWidth = 0;
            motifLines = 1;
            partKeys = GestureBodyParts.KeysFor(null);
            wrapSource = wrapResult = null;
            wrapWidth = 0;
        }

        /// <summary>효과 시각(불꽃·고리·물결·별)을 모두 지난 것으로 되돌린다.</summary>
        private static void ClearFx()
        {
            for (int i = 0; i < MaxSparks; i++) sparkAt[i] = -10;
            sparkNext = 0;
            seenJudgeAt = -10;
            seenMotifAt = seenCleanAt = -99;
            burstAt = cleanFxAt = motifFxAt = -10;
        }

        /// <summary>좋아하는 가락 세 토막을 몸짓 이름으로 적은 글(도감에서도 쓴다).</summary>
        public static string MotifLine(System.Collections.Generic.IReadOnlyList<PhraseKind> motif)
        {
            return Hud.Format("calm.g.motif_known", "좋아하는 가락: {0}",
                PartName((int)motif[0]) + " → " + PartName((int)motif[1]) + " → " + PartName((int)motif[2]));
        }

        /// <summary>그 종의 몸 부위 이름으로 적은 좋아하는 가락(도감).</summary>
        public static string MotifLine(string speciesId, System.Collections.Generic.IReadOnlyList<PhraseKind> motif)
        {
            return Hud.Format("calm.g.motif_known", "좋아하는 가락: {0}",
                PartName(speciesId, (int)motif[0]) + " → " + PartName(speciesId, (int)motif[1]) + " → " + PartName(speciesId, (int)motif[2]));
        }

        /// <summary>지금 달래는 라비의 몸짓 부위 키(TamingSceneRules.AnchorOf가 빛날 자리를 찾는다).</summary>
        internal static string PartKey(int kind) { return partKeys[kind]; }

        public static string PartName(int kind)
        {
            return Hud.Text(partKeys[kind], PartNames[kind]);
        }

        /// <summary>그 종의 몸짓 부위 이름(도감처럼 달래기 밖에서 쓸 때).</summary>
        public static string PartName(string speciesId, int kind)
        {
            return Hud.Text(GestureBodyParts.KeysFor(speciesId)[kind], PartNames[kind]);
        }

        /// <summary>이 라비의 몸짓 이름 표를 쓴다. 달래기 창을 그리기 전에 부른다(종이 바뀔 때만 표를 찾는다).</summary>
        public static void UseSpecies(string speciesId)
        {
            partKeys = GestureBodyParts.KeysFor(speciesId);
        }

        public static string PhraseName(int kind)
        {
            return Hud.Text(PhraseKeys[kind], PhraseNames[kind]);
        }

        public static string TasteName(TasteCue cue)
        {
            int i = (int)cue;
            if (i <= 0 || i >= TasteKeys.Length) return "";
            return Hud.Text(TasteKeys[i], TasteNames[i]);
        }

        /// <summary>괴물 초상이 몸짓할 때 위로 튀는 높이(배율 1 기준 픽셀). CalmHud가 초상을 그릴 때 쓴다.</summary>
        public static float PortraitHop(CalmSession ses, double now, out int kind)
        {
            kind = -1;
            if (ses == null || ses.Style != CalmStyle.GestureAnswer) return 0;
            var cues = ses.Cues;
            for (int i = 0; i < cues.Count; i++)
            {
                double age = now - cues[i].Time;
                if (age < 0 || age > 0.3) continue;
                kind = (int)cues[i].Kind;
                return Mathf.Sin((float)(age / 0.3) * Mathf.PI) * 6f;
            }
            return 0;
        }

        /// <summary>
        /// 라비가 마지막으로 시작한 몸짓(지금 이전 것 중 가장 최근)과 그 뒤 지난 초. 없으면 kind -1.
        /// 큰 그림(RabiPortrait)이 그 몸짓 부위를 움직이는 데 쓴다. 몸짓 방식이 아니면 늘 -1.
        /// </summary>
        public static int LatestCue(CalmSession ses, double now, out double age)
        {
            age = 99;
            int kind = -1;
            if (ses == null || ses.Style != CalmStyle.GestureAnswer) return kind;
            var cues = ses.Cues;
            for (int i = 0; i < cues.Count; i++)
            {
                double a = now - cues[i].Time;
                if (a < 0 || a >= age) continue;
                age = a;
                kind = (int)cues[i].Kind;
            }
            return kind;
        }

        /// <summary>박마다 숨 쉬듯 밝아지는 정도(0~0.1). 마디 첫 박은 더. CalmHud가 유리 바탕에 더한다.</summary>
        public static float BeatPulse(CalmSession ses, double now)
        {
            if (ses == null || ses.Style != CalmStyle.GestureAnswer) return 0f;
            double spb = ses.SecondsPerBeat;
            int cycle;
            double cb = ses.CycleBeat(now, out cycle);
            bool counting = ses.IsCountingDown(now);
            float beatPhase = (float)(cb - System.Math.Floor(cb));
            if (counting) beatPhase = (float)(((now - ses.CountInStart) / spb) % 1.0);
            bool barStart = !counting && ((int)System.Math.Floor(cb)) % 4 == 0;
            return Mathf.Clamp01(1f - beatPhase * 5f) * (barStart ? 0.08f : 0.04f);
        }

        /// <summary>
        /// 몸짓 방식의 시작 대기 화면: 실제 달래기와 같은 배치(라비 부름 줄, 가운데 안내, 내 대답 줄, 키 칸)를 비운 채 그리고
        /// 가운데에 시작 키를 띄운다. 왜: 대기 화면만 옛 "내려오는 노트 길"이라 시작하면 화면이 통째로 바뀌어 어색했다(서식지 시험 소감).
        /// </summary>
        public static void DrawWaiting(ICalmView c, Rect lanes, float s, float keyRow)
        {
            float rowX = lanes.x + RowInset * s, rowW = lanes.width - 2 * RowInset * s;
            float slotW = rowW / 4f;
            float y = lanes.y + 6 * s;
            var dim = new Color(0.7f, 0.72f, 0.66f);
            var head = c as ICalmHeadline;
            string headline = head != null ? head.CalmHeadline : null;
            if (!string.IsNullOrEmpty(headline))
            {
                // 라비가 모습을 드러낸 소식은 비어 있는 부름 줄 자리(화면 가운데 위)에 크게 띄운다.
                // 왜: 왼쪽 아래 알림 줄에 쌓으면 눈이 안 가는 낮은 자리라 놓쳤다(사용자 지적 "알림이 너무 아래").
                DrawHeadline(new Rect(lanes.x + 4 * s, y, lanes.width - 8 * s, (LabelHeight + 2 + SlotHeight) * s), headline, s);
                y += (LabelHeight + 2 + SlotHeight + 8) * s;
            }
            else
            {
                Label(new Rect(lanes.x, y, lanes.width, LabelHeight * s), Hud.Text("calm.g.call", "라비 부름"), 11, dim);
                y += (LabelHeight + 2) * s;
                DrawSlots(new Rect(rowX, y, rowW, SlotHeight * s), slotW, s, -9);
                y += (SlotHeight + 8) * s;
            }

            // 가운데: 시작 키(지금 설정된 키 이름). 줄 전체를 눌러도 시작한다(마우스로도 할 수 있게).
            var big = new Rect(lanes.x + 6 * s, y, lanes.width - 12 * s, 64 * s);
            if (Hud.ClickArea(big, ClickAction.Interact)) UiSkin.Fill(big, new Color(1, 1, 1, 0.05f));
            Hud.KeyCap(big.center.x - 18 * s, big.y + 4 * s, PlayInput.KeyName("Interact"), "", ClickAction.Interact);
            UiSkin.OutlinedLabel(new Rect(big.x, big.y + 32 * s, big.width, 24 * s), Hud.Text("calm.press_start", "눌러서 시작"), Hud.Style(12, TextAnchor.UpperCenter, true), UiSkin.TextOnDark, s);
            y += 72 * s;

            // 대답 줄 자리(시작 전에는 비어 있다)에 "내 악기 소리에 라비가 어떻게 반응하는지"를 적는다.
            // 왜: 달래는 동안은 빨라서 반응 이유를 볼 틈이 없다(무엇을 해서 반응했는지 모르겠다는 소감). 화면은 그대로 두고 시작 전에 알려 준다.
            DrawReactions(c, new Rect(lanes.x, y, lanes.width, (LabelHeight + 2 + SlotHeight + 8) * s), s);
            y += (LabelHeight + 2 + SlotHeight + 8) * s;

            // 키 칸: 시작 전에 어느 키가 어느 몸짓인지 미리 본다(누르기는 시작 뒤부터).
            var columns = ColumnsFor(c.CalmKeyCount);
            float keyW = lanes.width / columns.Length;
            var keyStyle = Hud.Style(11, TextAnchor.MiddleCenter, true);
            var nameStyle = Hud.Style(11, TextAnchor.UpperCenter);
            CalmCabinet.KeyRow(new Rect(lanes.x, y, lanes.width, keyRow * s), s);
            for (int col = 0; col < columns.Length; col++)
            {
                int i = columns[col];
                var cell = new Rect(lanes.x + col * keyW, y, keyW, keyRow * s);
                CalmCabinet.KeyCell(cell, CalmHud.RhythmKeyLabel(i), PartName(i), KindColors[i], false, s, keyStyle, nameStyle);
            }
        }

        /// <summary>대기 화면 소식 칸: 금빛 테 + 가운데 글. 글이 길면 줄 수만큼 칸 안에서 위아래 가운데로 둔다.</summary>
        internal static void DrawHeadline(Rect r, string text, float s)
        {
            Hud.Box(r, 0.9f);
            UiSkin.Fill(new Rect(r.x, r.y, r.width, 2 * s), UiSkin.Accent);
            var st = Hud.Style(12, TextAnchor.UpperCenter, true);
            float w = r.width - 12 * s;
            // 높이는 공용 줄 나눔과 같은 Hud.TextHeight로 잰다(결과는 기억돼 매 프레임 새로 만들지 않는다).
            float h = Mathf.Min(Hud.TextHeight(text, st, w), r.height - 4 * s);
            UiSkin.Label(new Rect(r.x + 6 * s, r.center.y - h / 2, w, h), text, st, UiSkin.Accent);
        }

        // 반응 안내 줄: 점 색 + 번역 키. 좋음(초록)·놀람(주황)·취향(금빛).
        private static readonly string[] ReactionKeys = { "calm.react.match", "calm.react.wrong", "calm.react.taste" };
        private static readonly string[] ReactionFallback = { "같은 몸짓 키로 대답하면 기뻐해요", "다른 키를 누르면 놀라요", "빈 박 가락으로 취향을 알려 줘요" };
        private static readonly Color[] ReactionColors = { new Color(0.6f, 0.85f, 0.55f), new Color(0.92f, 0.6f, 0.45f), new Color(0.95f, 0.82f, 0.45f) };
        [NoAutoStaticsCleanup] // 빠른 Play(도메인 다시 읽기 끔): 이 클래스의 ResetStatics가 Play마다 직접 되돌린다
        private static string reactionTitle;
        [NoAutoStaticsCleanup] // 빠른 Play(도메인 다시 읽기 끔): 이 클래스의 ResetStatics가 Play마다 직접 되돌린다
        private static int reactionTitleFor = -1;

        /// <summary>시작 전 화면: 내 악기 소리에 라비가 반응하는 때를 세 줄로 보여 준다.</summary>
        internal static void DrawReactions(ICalmView c, Rect r, float s)
        {
            // 악기와 언어를 한 수로 묶어 둘 중 하나가 바뀌면 글을 다시 만든다.
            int inst = (int)c.CalmInstrument * 16 + (int)BrambleSong.Localization.Loc.Current;
            if (reactionTitle == null || reactionTitleFor != inst)
            {
                // 글은 악기가 바뀔 때만 만든다(매 프레임 문자열 합치기 없이).
                reactionTitleFor = inst;
                reactionTitle = Hud.Format("calm.react.title", "{0} 소리에 라비는", HintText.InstrumentName(c.CalmInstrument));
            }
            Label(new Rect(r.x, r.y, r.width, LabelHeight * s), reactionTitle, 11, UiSkin.AccentOnDark);
            float y = r.y + (LabelHeight + 4) * s;
            float x = r.x + 12 * s, w = r.width - 24 * s;
            var style = Hud.Style(11, TextAnchor.MiddleLeft);
            for (int i = 0; i < ReactionKeys.Length; i++)
            {
                UiSkin.Fill(new Rect(x, y + 5 * s, 6 * s, 6 * s), ReactionColors[i]);
                UiSkin.Label(new Rect(x + 10 * s, y, w - 10 * s, 16 * s), Hud.Text(ReactionKeys[i], ReactionFallback[i]), style, UiSkin.TextOnDark);
                y += 19 * s;
            }
        }

        /// <summary>노트 길 자리(lanes)에 몸짓 방식 화면을 그린다. keyRow는 아래 키 칸 높이(배율 1).</summary>
        public static void Draw(ICalmView c, Rect lanes, float s, float keyRow)
        {
            var ses = c.Session;
            if (!ReferenceEquals(ses, fxSession))
            {
                // 새 달래기: 지난 달래기의 효과 시각을 버린다(다른 시계로 적은 값이라 미래로 남을 수 있다).
                fxSession = ses;
                ClearFx();
                seenCleanAt = ses.LastPhraseCleanAt;
                seenMotifAt = ses.LastMotifAt;
                seenJudgeAt = c.LastJudgeAt;
            }
            double now = c.CalmNow;
            float t = c.Elapsed;
            var tier = ses.Tier;
            double spb = ses.SecondsPerBeat;
            int cycle;
            double cb = ses.CycleBeat(now, out cycle);
            bool counting = ses.IsCountingDown(now);

            // 바탕(유리·장 틀·박마다 숨 쉬는 빛)은 CalmHud가 CalmCabinet.DrawFrame으로 먼저 그린다(BeatPulse).

            // 박 줄은 장 안쪽으로 조금 들인다(유리 테와 띄우기). 방울은 칸 안에만 놓인다(MarkLayoutRules.BeatX·FitDiameter).
            float rowX = lanes.x + RowInset * s, rowW = lanes.width - 2 * RowInset * s;
            float slotW = rowW / 4f;
            float y = lanes.y + 6 * s;
            bool inCall = !counting && cb < GestureRules.CallBeats;
            // 부름과 대답 사이 세기 마디(4·3·2·1). 0이면 세기 마디가 아니다.
            int countLeft = counting ? 0 : ses.AnswerCountLeft(now);
            bool answering = !counting && !inCall && countLeft == 0;
            // 흔적 우두머리의 안개 장막: 부름 방울(몸짓·키 글자)과 대답 힌트를 가린다. 소리(라비 울음 높이)로 듣고 대답한다.
            // 동료 합주 스킬로 걷어 낸다(BossDuelState.FogActive).
            var bossView = c as HabitatController;
            bool fog = bossView != null && bossView.Boss != null && bossView.Boss.FogActive;

            // ---- 괴물 부름 줄 ----
            Label(new Rect(lanes.x, y, lanes.width, LabelHeight * s), Hud.Text("calm.g.call", "라비 부름"), 11, inCall ? new Color(1f, 0.85f, 0.45f) : new Color(0.7f, 0.72f, 0.66f));
            y += (LabelHeight + 2) * s;
            var callRow = new Rect(rowX, y, rowW, SlotHeight * s);
            // 지나가는 선은 마디 반 박 앞에서 들어온다(앞 주고받기 끝 = 음수 박).
            double callCurrent = counting ? -9 : (cb >= GestureRules.CycleBeats - 0.5 ? cb - GestureRules.CycleBeats : cb < GestureRules.CallBeats ? cb : -9);
            DrawSlots(callRow, slotW, s, callCurrent, RestDotRules.Enabled);
            // 대답하는 동안 부름 줄에도 대답 박의 지나가는 선(초록)이 지나가고, 닿는 순간 그 부름 방울이 번쩍인다(시안 3번).
            // 왜: 쉼 뒤에 반 박 먼저 들어가는 실수가 많았다. 방울에는 키 글자가 있어 누를 키와 때를 한 자리에서 본다.
            // 대답 줄 힌트는 그대로 없어서 ★5에서도 부름을 보고 외워 치는 건 같다(부름 줄은 원래 대답 동안에도 보였다).
            double followCurrent = CallFollowsAnswer && answering ? cb - GestureRules.AnswerStart : -9;
            if (followCurrent >= 0) PassLine(callRow, slotW, s, followCurrent, new Color(0.6f, 0.92f, 0.6f, 0.6f));
            var cues = ses.Cues;
            for (int i = 0; i < cues.Count; i++)
            {
                var q = cues[i];
                if (q.Cycle != cycle || now < q.Time - 0.02) continue;
                float age = (float)(now - q.Time);
                bool crowded = Crowded(cues, cycle, q.Beat);
                var r = MarkCell(callRow, slotW, q.Beat, s, crowded);
                if (fog)
                {
                    // 안개: 몸짓 색·키 글자 대신 흐린 "?" 방울만(박 자리는 보여서 언제 부르는지는 안다).
                    CalmCabinet.Circle(r.center, Mathf.Min(r.width, r.height) / s, UiSkin.FogMark, s);
                    Label(r, "?", 12, UiSkin.TextOnDark, true);
                    continue;
                }
                // 길게 하는 몸짓: 몸짓 칸에서 끝 박까지 이어지는 띠. 라비가 몸짓하는 동안 띠가 차오른다.
                if (q.HoldBeats > 0)
                {
                    float fill = Mathf.Clamp01((float)(age / (q.HoldBeats * spb)));
                    DrawHoldTail(r, slotW, q.HoldBeats, (int)q.Kind, s, 0.45f, fill, 1f, callRow.xMax - 2 * s);
                }
                // 나타날 때 살짝 커졌다 돌아온다(최대 MaxPop: 커져도 줄 밖으로 안 나가게 MarkCell이 자리를 잡아 둔다).
                float pop = age < 0.15f ? 1f + (0.15f - age) / 0.15f * (MarkLayoutRules.MaxPop - 1f) : 1f;
                float follow = followCurrent >= 0 ? (float)(followCurrent - q.Beat) : -1f;
                if (follow >= 0 && follow < FollowFlashBeats)
                {
                    // 번쩍임: 방울 뒤 같은 색 빛 + 잠깐 커짐(MaxPop 안: 줄 밖으로 안 나간다). 박 순간에 가장 밝다(작업 규칙 2번).
                    float k = 1f - follow / FollowFlashBeats;
                    var fc = KindColors[(int)q.Kind];
                    CalmCabinet.Circle(r.center, r.width / s + 8, new Color(fc.r, fc.g, fc.b, 0.4f * k), s);
                    pop = Mathf.Max(pop, 1f + k * (MarkLayoutRules.MaxPop - 1f));
                }
                DrawMark(r, (int)q.Kind, s, pop, followCurrent >= 0 && follow < 0 ? 0.75f : 1f, !crowded);
            }
            if (RestDotRules.Enabled)
            {
                // 부름 줄 반 박 점: 이 주고받기의 부름 전체 박을 세어 쉬는 자리를 남긴다(라비가 부르기 전에도 박 모양이 보인다, 시안 1번).
                RestDotRules.Clear(restMarks);
                for (int i = 0; i < cues.Count; i++)
                    if (cues[i].Cycle == cycle) RestDotRules.Mark(restMarks, cues[i].Beat, cues[i].HoldBeats);
                DrawHalfDots(callRow, slotW, s, followCurrent >= 0 ? followCurrent : callCurrent);
            }
            y += (SlotHeight + 8) * s;

            // ---- 가운데: 지금 몸짓을 크게(부름 마디) / 대답 안내(대답 마디) ----
            var big = new Rect(lanes.x + 6 * s, y, lanes.width - 12 * s, 64 * s);
            int bigKind = -1;
            float bigAge = 99;
            for (int i = 0; i < cues.Count; i++)
            {
                float age = (float)(now - cues[i].Time);
                if (age >= -0.02f && age < bigAge && age < 0.6f)
                {
                    bigAge = age;
                    bigKind = (int)cues[i].Kind;
                }
            }
            if (bigKind >= 0 && inCall && fog)
            {
                Label(new Rect(big.x, big.y + 6 * s, big.width, 24 * s), "?", 18, UiSkin.DimOnDark, true);
                Label(new Rect(big.x, big.y + 36 * s, big.width, 18 * s), Hud.Text("boss.defense.fog.name", "안개 장막"), 11, UiSkin.DimOnDark);
            }
            else if (bigKind >= 0 && inCall)
            {
                var col = KindColors[bigKind];
                float a = Mathf.Clamp01(1.2f - bigAge * 2f);
                float grow = (1f - Mathf.Clamp01(bigAge * 4f)) * 6f * s;
                Hud.Fill(new Rect(big.x - grow, big.y - grow, big.width + grow * 2, big.height + grow * 2), new Color(col.r, col.g, col.b, 0.18f * a));
                Label(new Rect(big.x, big.y + 6 * s, big.width, 24 * s), PartName(bigKind), 18, new Color(col.r, col.g, col.b, a), true);
                Label(new Rect(big.x, big.y + 36 * s, big.width, 18 * s), PhraseName(bigKind), 11, new Color(0.95f, 0.92f, 0.84f, a));
            }
            else if (countLeft > 0)
            {
                // 박마다 숫자가 밝게 떴다 조금 흐려진다(글자 크기는 바꾸지 않는다: 크기마다 글꼴 그림이 새로 생긴다). 마지막 1은 대답 색으로.
                float phase = (float)(cb - System.Math.Floor(cb));
                float glow = 0.7f + Mathf.Clamp01(1f - phase * 3f) * 0.3f;
                var numCol = countLeft == 1 ? new Color(0.6f, 0.92f, 0.6f, glow) : new Color(0.95f, 0.92f, 0.84f, glow);
                DrawCount(big, CountDigits[countLeft < CountDigits.Length ? countLeft : 0], Hud.Text("calm.g.get_ready", "대답 준비"), numCol, s);
            }
            else if (counting)
            {
                // 처음 준비 박(4·3·2·1)도 같은 자리에. 예전엔 길 높이의 1/4 자리에 따로 그려 창 크기에 따라 부름 줄 글과 겹쳤다.
                int left4 = ses.CountInLeft(now);
                if (left4 > 0) DrawCount(big, CountDigits[left4 < CountDigits.Length ? left4 : 0], null, new Color(0.95f, 0.92f, 0.84f), s);
            }
            else if (answering)
            {
                float bob = Mathf.Sin(t * 5f) * 2f * s;
                Label(new Rect(big.x, big.y + 14 * s + bob, big.width, 24 * s), Hud.Text("calm.g.your_turn", "대답해요!"), 16, new Color(0.6f, 0.92f, 0.6f), true);
            }
            y += 72 * s;

            // ---- 내 대답 줄 ----
            Label(new Rect(lanes.x, y, lanes.width, LabelHeight * s), Hud.Text("calm.g.answer", "내 대답 (빈 박은 자유)"), 11, answering ? new Color(0.6f, 0.92f, 0.6f) : new Color(0.7f, 0.72f, 0.66f));
            y += (LabelHeight + 2) * s;
            var ansRow = new Rect(rowX, y, rowW, SlotHeight * s);
            double ansCurrent = !counting && cb >= GestureRules.AnswerStart - 0.5 ? cb - GestureRules.AnswerStart : -9;
            DrawSlots(ansRow, slotW, s, ansCurrent, RestDotRules.Enabled);
            bool hint = tier.ShowHint(cycle);
            var notes = ses.Notes;
            for (int i = 0; i < notes.Count; i++) // foreach는 IReadOnlyList에서 열거자를 새로 만든다(메모리 할당)
            {
                var n = notes[i];
                if (n.Cycle != cycle) continue;
                bool crowded = Crowded(cues, cycle, n.Beat);
                var r = MarkCell(ansRow, slotW, n.Beat, s, crowded);
                if (n.IsHold && (n.Judged || (hint && !inCall)))
                {
                    // 대답의 홀드 띠: 누르고 있는 동안 차오르고, 다 이으면 금빛, 일찍 떼면 빨갛게 끊긴다.
                    float fill = 0f;
                    if (n.HoldDone) fill = 1f;
                    else if (ses.Holding == n) fill = Mathf.Clamp01(1f - (float)((n.HoldEndAt - now) / (n.HoldBeats * spb)));
                    float a = n.Judged ? 1f : 0.35f;
                    if (n.HoldBroken) DrawHoldTail(r, slotW, n.HoldBeats, -1, s, 0.4f, 0f, 1f, ansRow.xMax - 2 * s);
                    else DrawHoldTail(r, slotW, n.HoldBeats, n.Note, s, 0.35f * a, fill, a, ansRow.xMax - 2 * s);
                }
                if (n.Judged)
                {
                    bool ok = n.Result == Judgement.Perfect || n.Result == Judgement.Good;
                    if (ok) DrawMark(r, n.Note, s, 1f, 1f, !crowded);
                    else Hud.Fill(new Rect(r.center.x - 6 * s, r.center.y - 1 * s, 12 * s, 2 * s), new Color(0.95f, 0.4f, 0.35f, 0.9f));
                }
                else if (hint && !inCall && !fog)
                {
                    DrawMark(r, n.Note, s, 1f, 0.35f, !crowded); // 몸짓 표시(쉬움은 늘, 보통은 처음 두 번)
                }
            }
            if (RestDotRules.Enabled)
            {
                // 대답 줄 반 박 점: 어느 키인지는 알려 주지 않고 박 모양(음·쉼)만 보여 준다. ★5에도 힌트가 되지 않게 키 글자는 없다.
                RestDotRules.Clear(restMarks);
                for (int i = 0; i < notes.Count; i++)
                    if (notes[i].Cycle == cycle) RestDotRules.Mark(restMarks, notes[i].Beat, notes[i].HoldBeats);
                DrawHalfDots(ansRow, slotW, s, ansCurrent);
            }
            y += (SlotHeight + 4) * s;
            // 키 칸은 대답 줄 바로 밑에 둔다(눈이 대답 줄과 키 사이를 멀리 오가지 않게, 시험 소감).
            float keyY = y;
            y += (keyRow + 8) * s;

            // ---- 판정·취향 글 ----
            float jAge = t - c.LastJudgeAt;
            if (jAge < 0.7f)
            {
                string jt;
                Color jc;
                JudgeText(ses, c.LastJudgement, out jt, out jc);
                jc.a = Mathf.Clamp01(1.4f - jAge * 2f);
                Label(new Rect(lanes.x - 30 * s, y - jAge * 12 * s, lanes.width + 60 * s, 18 * s), jt, 12, jc, true);
            }

            // ---- 대답 줄 밑: 키 칸(키 이름 + 몸짓 이름). 누르면 그 색으로 빛난다. 마우스로 눌러도 된다 ----
            // 키 수(악기 등급 4·6·8)만큼 칸을 손가락 자리 순서로 놓는다.
            var columns = ColumnsFor(ses.KeyCount);
            float keyW = lanes.width / columns.Length;
            var ev = Event.current;
            int lastColumn = -1;
            var keyStyle = Hud.Style(11, TextAnchor.MiddleCenter, true);
            var nameStyle = Hud.Style(11, TextAnchor.UpperCenter);
            CalmCabinet.KeyRow(new Rect(lanes.x, keyY, lanes.width, keyRow * s), s);
            for (int col = 0; col < columns.Length; col++)
            {
                int i = columns[col];
                if (i == c.LastLane) lastColumn = col;
                var cell = new Rect(lanes.x + col * keyW, keyY, keyW, keyRow * s);
                bool pressed = c.LastLane == i && t - c.LastLaneAt < 0.14f;
                CalmCabinet.KeyCell(cell, CalmHud.RhythmKeyLabel(i), PartName(i), KindColors[i], pressed, s, keyStyle, nameStyle);
                // 마우스로 키 칸을 누르면 그 키를 누른 것으로 친다(작업 규칙: 마우스로도 할 수 있게).
                if (ev.type == EventType.MouseDown && ev.button == 0 && cell.Contains(ev.mousePosition))
                {
                    PlayInput.Click(ClickAction.Rhythm0 + i);
                    ev.Use();
                }
            }

            // ---- 효과 생성: 새 판정·마디 맞힘·좋아하는 가락 ----
            if (c.LastJudgeAt != seenJudgeAt)
            {
                seenJudgeAt = c.LastJudgeAt;
                if ((c.LastJudgement == Judgement.Perfect || c.LastJudgement == Judgement.Good) && c.LastLane >= 0 && lastColumn >= 0)
                {
                    var cell = new Rect(lanes.x + lastColumn * keyW, keyY, keyW, keyRow * s);
                    burstAt = t;
                    burstPos = new Vector2(cell.center.x, ansRow.center.y);
                    burstCol = KindColors[c.LastLane];
                    Sparks(burstPos, burstCol, c.LastJudgement == Judgement.Perfect ? 10 : 6, 70 * s, t);
                }
            }
            if (ses.LastPhraseCleanAt != seenCleanAt)
            {
                seenCleanAt = ses.LastPhraseCleanAt;
                if (seenCleanAt > 0)
                {
                    cleanFxAt = t;
                    Sparks(new Vector2(lanes.center.x, ansRow.center.y), new Color(1f, 0.86f, 0.45f), 14, 110 * s, t);
                }
            }
            if (ses.LastMotifAt != seenMotifAt)
            {
                seenMotifAt = ses.LastMotifAt;
                if (seenMotifAt > 0)
                {
                    motifFxAt = t;
                    Sparks(new Vector2(lanes.center.x, big.center.y), new Color(1f, 0.95f, 0.7f), 20, 140 * s, t);
                }
            }

            // 맞힘 고리: 맞힌 칸에서 번지는 네모 고리.
            float bAge = t - burstAt;
            if (FxTiming.Alive(bAge, 0.35f)) // 음수 나이(서식지 시계가 다시 0부터)는 끝난 효과(FxTiming)
            {
                float rr = (8 + bAge * 90) * s;
                var bc = new Color(burstCol.r, burstCol.g, burstCol.b, 1f - bAge / 0.35f);
                Ring(burstPos, rr, Mathf.Max(1, 2 * s), bc);
            }
            // 마디 맞힘: 판 전체에 금빛 물결 + 글.
            float cAge = t - cleanFxAt;
            if (FxTiming.Alive(cAge, 1.0f))
            {
                float a = FxTiming.Fade(cAge, 1.0f); // 0~1: 예전엔 음수 나이에서 1을 넘어 길 전체를 불투명하게 덮었다
                Hud.Fill(lanes, new Color(1f, 0.85f, 0.4f, 0.12f * a));
                Label(new Rect(lanes.x - 40 * s, big.y + 20 * s - cAge * 14 * s, lanes.width + 80 * s, 22 * s), Hud.Text("calm.g.clean", "마음이 통했어요!"), 14, new Color(1f, 0.88f, 0.5f, a), true);
            }
            // 좋아하는 가락: 큰 별 터짐 + 글.
            float mAge = t - motifFxAt;
            if (FxTiming.Alive(mAge, 1.4f))
            {
                float a = Mathf.Clamp01(1.4f - mAge);
                Ring(new Vector2(lanes.center.x, big.center.y), (10 + mAge * 160) * s, Mathf.Max(1, 2 * s), new Color(1f, 0.95f, 0.7f, a * 0.8f));
                Label(new Rect(lanes.x - 50 * s, big.y - 4 * s, lanes.width + 100 * s, 24 * s), Hud.Text("calm.g.motif", "좋아하는 가락!"), 18, new Color(1f, 0.92f, 0.6f, a), true);
            }

            // 불꽃
            for (int i = 0; i < MaxSparks; i++)
            {
                float age = t - sparkAt[i];
                if (age < 0 || age > 0.7f) continue;
                var p = sparkPos[i] + sparkVel[i] * age + new Vector2(0, 120 * s) * (age * age);
                var col = sparkCol[i];
                col.a = 1f - age / 0.7f;
                float sz = Mathf.Max(1, Mathf.Round((3 - age * 3) * s));
                Hud.Fill(new Rect(Mathf.Round(p.x), Mathf.Round(p.y), sz, sz), col);
            }
        }

        /// <summary>
        /// 좋아하는 가락 글을 칸 너비에 맞춰 만든다. 한 줄에 안 들어가면 "좋아하는 가락:" 아래 줄에 몸짓을 적는다.
        /// 그냥 두면 저절로 두 줄이 되어 취향 줄과 겹치고 칸 밖으로 나갔다(칸넘침 일지 12-26).
        /// </summary>
        private static void PrepareMotif(CalmSession ses, float boxWidth, float s)
        {
            string fmt = Hud.Text("calm.g.motif_known", "좋아하는 가락: {0}");
            if (ReferenceEquals(ses, motifSession) && ReferenceEquals(fmt, motifFormat) && Mathf.Approximately(boxWidth, motifWidth)) return;
            motifSession = ses;
            motifFormat = fmt;
            motifWidth = boxWidth;
            motifText = MotifLine(ses.Motif);
            motifLines = 1;
            if (Hud.TextWidth(motifText, Hud.Style(11, TextAnchor.MiddleCenter, true)) <= boxWidth - 16 * s) return;
            string head = fmt.Replace("{0}", "").Trim();
            motifText = head + "\n" + motifText.Substring(head.Length).Trim();
            motifLines = 2;
        }

        /// <summary>좋아하는 가락이 두 줄일 때 "알아낸 취향" 칸을 더 늘릴 높이. 한 줄이거나 아직 안 보이면 0.</summary>
        public static float MotifExtraHeight(CalmSession ses, float boxWidth, float s)
        {
            if (ses.LearnedTastes.Count == 0 || !(ses.MotifKnown || ses.MotifFound)) return 0f;
            PrepareMotif(ses, boxWidth, s);
            return (motifLines - 1) * 16 * s;
        }

        /// <summary>오른쪽 칸 아래 "알아낸 취향" 목록(최대 4줄). CalmHud가 도움말 칸 대신 부른다.</summary>
        public static void DrawTastes(CalmSession ses, Rect box, float s, double now)
        {
            Hud.Box(box, 0.88f);
            float pad = 8 * s;
            Label(new Rect(box.x + pad, box.y + 7 * s, box.width - pad * 2, 16 * s), Hud.Text("calm.g.learned", "알아낸 취향"), 11, UiSkin.Accent, true);
            var learned = ses.LearnedTastes;
            if (learned.Count == 0)
            {
                // 낱말 자리에서만 줄을 바꾼다(Unity는 한글을 글자 단위로 끊어 "보/세요"처럼 잘랐다, 시험 소감).
                float w = box.width - pad * 2;
                Label(new Rect(box.x + pad, box.y + 22 * s, w, 34 * s), WrappedOnce(Hud.Text("calm.g.learned_empty", "대답 마디의 빈 박에 더 불어 보세요"), w, Hud.Style(11, TextAnchor.MiddleCenter)), 11, UiSkin.Dim);
                return;
            }
            bool showMotif = ses.MotifKnown || ses.MotifFound;
            float rowsBottom = box.yMax;
            if (showMotif)
            {
                PrepareMotif(ses, box.width, s);
                float mh = 16 * motifLines * s;
                Label(new Rect(box.x + pad, box.yMax - MotifBottom * s - mh, box.width - pad * 2, mh), motifText, 11, UiSkin.Accent, true);
                rowsBottom -= mh + MotifBottom * s;
            }
            float y = box.y + 22 * s;
            int start = Mathf.Max(0, learned.Count - Mathf.FloorToInt((rowsBottom - y) / (16 * s) + 0.01f)); // 칸 높이에 맞춰 최근 줄만
            for (int i = start; i < learned.Count; i++)
            {
                var cue = learned[i];
                bool like = GestureRules.IsLike(cue);
                bool fresh = now - ses.LastFreeAt < 0.6 && i == learned.Count - 1;
                var col = like ? UiSkin.Good : UiSkin.Warn; // 종이 칸 위 글이라 짙은 색
                if (fresh) Hud.Fill(new Rect(box.x + 2 * s, y, box.width - 4 * s, 16 * s), new Color(col.r, col.g, col.b, 0.18f));
                Label(new Rect(box.x + pad, y, box.width - pad * 2, 16 * s), TasteName(cue), 11, col);
                y += 16 * s;
            }
        }

        internal static void JudgeText(CalmSession ses, Judgement j, out string text, out Color color)
        {
            switch (j)
            {
                case Judgement.Perfect: text = Hud.Text("calm.j.perfect", "완벽!"); color = new Color(1f, 0.86f, 0.4f); return;
                case Judgement.Good: text = Hud.Text("calm.j.good", "좋아요"); color = new Color(0.6f, 0.9f, 0.6f); return;
                case Judgement.WrongNote: text = Hud.Text("calm.g.wrong", "다른 몸짓이었어요"); color = new Color(0.98f, 0.6f, 0.3f); return;
                case Judgement.Interrupt: text = Hud.Text("calm.g.interrupt", "아직 부르는 중이에요"); color = new Color(0.85f, 0.75f, 0.6f); return;
                case Judgement.Free:
                    if (ses.LastFreeTasteCount > 0)
                    {
                        var cue = ses.LastTastes[0];
                        text = TasteName(cue);
                        color = GestureRules.IsLike(cue) ? new Color(1f, 0.86f, 0.5f) : new Color(0.98f, 0.6f, 0.5f);
                        return;
                    }
                    text = Hud.Text("calm.g.free", "자유 가락");
                    color = new Color(0.8f, 0.85f, 0.95f);
                    return;
                case Judgement.Stray: text = Hud.Text("calm.j.stray", "헛누름"); color = new Color(0.75f, 0.75f, 0.75f); return;
                case Judgement.HoldDone: text = Hud.Text("calm.g.hold_done", "길게 이었어요!"); color = new Color(1f, 0.86f, 0.4f); return;
                case Judgement.HoldBroken: text = Hud.Text("calm.g.hold_broken", "조금 더 길게 눌러요"); color = new Color(0.98f, 0.6f, 0.4f); return;
                default: text = Hud.Text("calm.j.miss", "놓침"); color = new Color(0.95f, 0.4f, 0.35f); return;
            }
        }

        /// <summary>박 칸 4개(반 박 눈금 포함). current는 지금 박(0~4), 아니면 -1.</summary>
        private static void DrawSlots(Rect row, float slotW, float s, double current, bool halfDots = false)
        {
            for (int i = 0; i < 4; i++)
            {
                var cell = new Rect(row.x + i * slotW + 2 * s, row.y, slotW - 4 * s, row.height);
                // 칸은 박 순간(지나가는 선이 칸 가운데에 닿을 때)에 번쩍이고 그 박 동안 흐려진다(BeatGlowRules).
                // 예전엔 박 반 박 앞에서 밝아져 화면이 가이드 박 소리 사이에 바뀌었다(시험 소감 "노트 움직임과 박이 안 맞음").
                bool on = BeatGlowRules.IsCurrent(current, i);
                Hud.Fill(cell, new Color(1, 1, 1, BeatGlowRules.Glow(current, i)));
                // 박 점: 칸 아래 박 자리(칸의 1/4, MarkLayoutRules.BeatX). 지금 박이면 밝다.
                // 반 박 점을 그릴 때는 그 줄(DrawHalfDots)이 박 점 자리까지 맡는다(같은 x라 겹친다). 대기 화면은 예전 점.
                if (!halfDots)
                    Hud.Fill(new Rect(MarkLayoutRules.BeatX(row.x, slotW, i) - 2 * s, cell.yMax - 5 * s, 4 * s, 3 * s), on ? Color.white : new Color(1, 1, 1, 0.25f));
                // 반 박 눈금(칸의 3/4 자리 = 반 박 방울이 놓이는 곳)
                // 반 박 점(RestDotRules)을 그리면 이 흐린 눈금은 겹치니 뺀다.
                if (!halfDots) Hud.Fill(new Rect(MarkLayoutRules.BeatX(row.x, slotW, i + 0.5), row.y + row.height * 0.4f, Mathf.Max(1, s * 0.5f), row.height * 0.2f), new Color(1, 1, 1, 0.12f));
            }
            // 지나가는 선: 박 자리(칸의 1/4, BeatX)를 정확히 그 박 시각에 지나간다. 다음 박까지 남은 시간이 눈에 보여 미리 손을 준비할 수 있다
            // (칸이 한 번에 넘어가는 표시만으로는 박을 잡기 어려웠다 — 시험 소감).
            PassLine(row, slotW, s, current, new Color(1f, 0.95f, 0.8f, 0.55f));
        }

        /// <summary>지나가는 선: 박 자리(칸의 1/4, BeatX)를 정확히 그 박 시각에 지난다.</summary>
        private static void PassLine(Rect row, float slotW, float s, double current, Color col)
        {
            // 박 자리 x(BeatX)가 줄 안에 있는 동안만 그린다(-1/4 ~ 4 - 1/4 박).
            if (current < -MarkLayoutRules.BeatOffset || current >= 4 - MarkLayoutRules.BeatOffset) return;
            float x = Mathf.Round(MarkLayoutRules.BeatX(row.x, slotW, current));
            Hud.Fill(new Rect(x - s, row.y, 2 * s, row.height), col);
        }

        /// <summary>
        /// 반 박 자리 점 8개(restMarks): 음 = 작은 점, 이어짐(길게) = 짧은 가로 선, 쉼 = 속 빈 작은 고리.
        /// 지나가는 선이 그 반 박을 지나는 순간 밝아진다(쉼 고리는 금빛: "여기선 안 눌러요").
        /// 자리: 예전 박 점 줄(줄 아래에서 4). 8키의 큰 방울 이름 칸(아래 49까지)과도 겹치지 않는다. 자리 x는 방울과 같은 BeatX(박 3.5도 줄 안).
        /// 정박 자리(짝수)는 예전 박 점처럼 그 박 내내 밝다(BeatGlowRules.IsCurrent). 반 박 자리는 그 순간부터 LitBeats 동안.
        /// </summary>
        private static void DrawHalfDots(Rect row, float slotW, float s, double current)
        {
            float cy = Mathf.Round(row.yMax - 4 * s);
            for (int i = 0; i < RestDotRules.Slots; i++)
            {
                float cx = MarkLayoutRules.BeatX(row.x, slotW, RestDotRules.BeatOf(i));
                bool lit = i % 2 == 0 ? BeatGlowRules.IsCurrent(current, i / 2) : RestDotRules.IsLit(current, i);
                var c = new Vector2(Mathf.Round(cx), cy);
                switch (restMarks[i])
                {
                    case HalfBeatMark.Note:
                        CalmCabinet.Circle(c, 4, lit ? Color.white : new Color(0.96f, 0.93f, 0.85f, 0.6f), s);
                        break;
                    case HalfBeatMark.Held:
                        Hud.Fill(new Rect(c.x - 3 * s, c.y - s * 0.5f, 6 * s, s), new Color(0.96f, 0.93f, 0.85f, lit ? 0.8f : 0.4f));
                        break;
                    default:
                        CalmCabinet.RingAt(c, 5, lit ? new Color(1f, 0.86f, 0.55f, 0.95f) : new Color(0.96f, 0.93f, 0.85f, 0.45f), s);
                        break;
                }
            }
        }

        /// <summary>
        /// 홀드 띠: 몸짓 칸 가운데에서 holdBeats 박 뒤까지 가로 띠. fill(0~1)만큼 밝게 차오른다. kind가 -1이면 끊긴(빨간) 띠.
        /// </summary>
        private static void DrawHoldTail(Rect mark, float slotW, double holdBeats, int kind, float s, float baseAlpha, float fill, float alpha, float maxX)
        {
            var col = kind >= 0 ? KindColors[kind] : new Color(0.95f, 0.4f, 0.35f);
            // 점선 리본(CalmCabinet.HoldRibbon): 줄 방식 홀드와 같은 모양. 끝 작은 방울이 떼는 자리.
            float w = (float)holdBeats * slotW;
            float h = Mathf.Max(4f, Mathf.Round(mark.height * 0.35f / s));
            var from = new Vector2(mark.center.x, Mathf.Round(mark.center.y));
            // 끝은 줄 안쪽(maxX)까지만: 마디 끝까지 이어지는 홀드 띠가 칸 밖 테로 삐져나오지 않게.
            float toX = Mathf.Min(from.x + w, maxX);
            CalmCabinet.HoldRibbon(from, new Vector2(toX, from.y), h, col, baseAlpha, fill, alpha, s);
        }

        /// <summary>
        /// 몸짓 방울 네모. 모든 방울이 같은 크기(반 박 간격에도 안 겹침)이고, 줄 끝 엇박도 줄 안에 들어오게 당긴다(MarkLayoutRules).
        /// 왜: 붙은 엇박만 작고 나머지는 커서 크기가 들쭉날쭉했고, 마지막 엇박 큰 방울은 게임 화면 밖으로 나갔다(시험 소감).
        /// crowded는 이제 이름을 숨길지만 정한다(크기는 같다).
        /// </summary>
        private static Rect MarkCell(Rect row, float slotW, double beat, float s, bool crowded)
        {
            float top = row.y + 3 * s, inner = row.height - 24 * s;
            float d = MarkLayoutRules.FitDiameter(slotW, inner, s);
            // 8개 반 박 자리를 줄 안에 고르게 두고(BeatX), 커진 방울까지 칸(양옆 2 들임) 안에 넣는다.
            // 예전엔 줄 밖 유리 여백까지 써서 박 3.5 방울이 칸 밖 테로 삐져나왔다(테이밍 시험 소감).
            float cx = MarkLayoutRules.CenterInside(row.x, row.width, slotW, beat, d, (MarkLayoutRules.CellPad + MarkLayoutRules.Outline) * s);
            return new Rect(cx - d / 2, top + (inner - d) / 2, d, d);
        }

        /// <summary>같은 주고받기에 반 박 거리(1박 미만)로 붙은 다른 몸짓이 있는지. 대답 노트도 부름과 같은 박이라 부름으로 본다.</summary>
        internal static bool Crowded(System.Collections.Generic.IReadOnlyList<GestureCue> cues, int cycle, double beat)
        {
            for (int i = 0; i < cues.Count; i++) // foreach는 열거자를 새로 만든다(메모리 할당)
            {
                var q = cues[i];
                if (q.Cycle != cycle) continue;
                double d = System.Math.Abs(q.Beat - beat);
                if (d > 1e-6 && d < 0.75) return true;
            }
            return false;
        }

        private static void DrawMark(Rect r, int kind, float s, float scale, float alpha, bool showName = true)
        {
            // 둥근 소리 방울(줄 방식 노트와 같은 모양) + 가운데 크림 속에 몸짓 이름(어두운 글).
            var col = KindColors[kind];
            float d = Mathf.Min(r.width, r.height) / s * scale;
            CalmCabinet.Note(r.center, d, col, alpha, s);
            // 방울 속은 누를 키 글자(옵션에서 바꾼 키도 그대로), 밑에는 몸짓 이름을 작게.
            // 왜: 몸짓 이름만 있으면 아래 키 칸에서 그 이름을 찾아야 해서 외워야 했다(시험 소감).
            Label(r, CalmHud.RhythmKeyLabel(kind), 12, new Color(0.1f, 0.12f, 0.1f, alpha), true);
            // 붙은 엇박 방울은 이름이 옆 이름과 겹치므로 키 글자만 둔다(누를 키는 방울 속 글자로 충분).
            // 이름 칸은 한 줄 높이(16). 12로 두면 한글 아래가 잘렸다(시험 소감). 방울 밑~박 칸 밑 사이에 들어간다(MarkCell 참고).
            if (showName) Label(new Rect(r.x - 8 * s, r.yMax + s, r.width + 16 * s, CalmCabinet.LineHeight * s), PartName(kind), 11, new Color(0.86f, 0.84f, 0.76f, alpha));
        }

        private static void Ring(Vector2 c, float r, float w, Color col)
        {
            // 둥근 고리(예전 네모 고리 대신). w는 예전 두께 인자: 고리 텍스처가 1픽셀이라 두 겹 그린다.
            float px = Hud.UiScale;
            CalmCabinet.RingAt(c, 2 * r / px, col, px);
            if (w > px) CalmCabinet.RingAt(c, 2 * r / px - 2, col, px);
        }

        private static void Sparks(Vector2 at, Color col, int count, float speed, float t)
        {
            for (int i = 0; i < count; i++)
            {
                int k = sparkNext;
                sparkNext = (sparkNext + 1) % MaxSparks;
                float ang = (i + 0.37f * (k % 3)) / count * Mathf.PI * 2f;
                float sp = speed * (0.6f + 0.4f * ((k * 7) % 5) / 4f);
                sparkAt[k] = t;
                sparkPos[k] = at;
                sparkVel[k] = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang) - 0.4f) * sp;
                sparkCol[k] = col;
            }
        }

        /// <summary>
        /// 세는 숫자와 "대답 준비"를 한 줄에 나란히(글 왼쪽, 숫자 오른쪽) 그린다.
        /// 왜: 위아래로 쌓으면 큰 숫자 글꼴의 줄 높이가 칸보다 커서 아래 글과 겹쳤다(시험 소감). 나란히 두면 세로로 겹칠 수 없다.
        /// 글 너비는 재서 정한다(번역마다 길이가 달라서). 너무 길면 칸 안에서 줄바꿈한다.
        /// </summary>
        private static void DrawCount(Rect big, string digit, string caption, Color numCol, float s)
        {
            var numSt = Hud.Style(24, TextAnchor.MiddleCenter, true);
            float numW = Hud.TextWidth(digit, numSt) + 8 * s;
            if (string.IsNullOrEmpty(caption))
            {
                Label(new Rect(big.x, big.y, big.width, big.height), digit, 24, numCol, true);
                return;
            }
            var capSt = Hud.Style(11, TextAnchor.MiddleRight);
            float gap = 8 * s;
            float capW = Mathf.Min(Hud.TextWidth(caption, capSt) + 4 * s, big.width - numW - gap);
            float x = Mathf.Round(big.center.x - (capW + gap + numW) / 2);
            var capCol = new Color(0.7f, 0.72f, 0.66f);
            var old = capSt.normal.textColor;
            capSt.normal.textColor = capCol;
            Hud.Label(new Rect(x, big.y, capW, big.height), caption, capSt);
            capSt.normal.textColor = old;
            Label(new Rect(x + capW + gap, big.y, numW, big.height), digit, 24, numCol, true);
        }

        [NoAutoStaticsCleanup] private static string wrapSource;
        [NoAutoStaticsCleanup] private static float wrapWidth;
        [NoAutoStaticsCleanup] private static string wrapResult;

        /// <summary>
        /// 낱말 단위로 줄바꿈한 글. 글·너비가 그대로면 지난 결과를 다시 쓴다(매 프레임 새 문자열을 만들지 않게).
        /// </summary>
        private static string WrappedOnce(string text, float width, GUIStyle style)
        {
            if (text == wrapSource && Mathf.Approximately(width, wrapWidth)) return wrapResult;
            wrapSource = text;
            wrapWidth = width;
            wrapResult = WordWrapRules.Wrap(text, width, x => Hud.TextWidth(x, style));
            return wrapResult;
        }

        private static void Label(Rect r, string text, int size, Color color, bool bold = false)
        {
            var st = Hud.Style(size, TextAnchor.MiddleCenter, bold);
            var old = st.normal.textColor;
            st.normal.textColor = color;
            Hud.Label(r, text, st);
            st.normal.textColor = old;
        }
    }
}
