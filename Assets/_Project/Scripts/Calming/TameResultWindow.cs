// 역할: 서식지에서 라비를 길들인 뒤 뜨는 "길들였어요!" 결과 창. 큰 수채 라비(기쁨 자세), 능력치 칩, 연주 등급 도장,
//       연주 카드(완벽·좋아요·놓침·최고 콤보), 받은 것 카드(멜·송곳니·목장 수입·목동 경험치), 설명 한 줄을 차례로 보여 준다.
// 붙이는 곳: 없음 (CalmHud.Draw가 결과 단계에서 Draw를 부르고, HabitatController가 Done·Skip으로 키를 처리한다).
// 왜: 예전 창은 작은 픽셀 그림과 글 줄뿐이라 밋밋했다(사용자 소감). 승인된 "다녀왔어요" 창과 같은 모양(ResultFx)으로 맞춘다.
//     순서·시간은 TameResultRules(엔진 없음, 테스트)에 있고 여기는 그리기만 한다. 글은 결과가 바뀔 때만 만든다(작업 규칙 1번).
using System.Collections.Generic;
using BrambleSong.Controls;
using BrambleSong.Logic;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace BrambleSong
{
    public static class TameResultWindow
    {
        // ---- 크기(설계 픽셀) ----
        private const float WindowW = 640f, LeftW = 236f, TitleBandH = 48f, BodyH = 258f, RhythmH = 112f, BottomH = 44f;

        private struct Card
        {
            public Sprite Icon;
            public string Label, Sub, Prefix, Suffix;
            public int Target, Shown;
            public string ShownText;
            public Color Color;
            public bool Exp, Snack;
        }

        private struct Row
        {
            public Sprite Icon;
            public string Label;
            public int Target, Shown;
            public string ShownText;
            public Color Color;
        }

        [NoAutoStaticsCleanup] // 빠른 Play(도메인 다시 읽기 끔): 이 클래스의 ResetStatics가 Play마다 직접 되돌린다
        private static TamingResult res;
        [NoAutoStaticsCleanup] // 빠른 Play(도메인 다시 읽기 끔): 이 클래스의 ResetStatics가 Play마다 직접 되돌린다
        private static Language lang;
        [NoAutoStaticsCleanup] // 빠른 Play(도메인 다시 읽기 끔): 이 클래스의 ResetStatics가 Play마다 직접 되돌린다
        private static float openedAt;
        [NoAutoStaticsCleanup] // 빠른 Play(도메인 다시 읽기 끔): 이 클래스의 ResetStatics가 Play마다 직접 되돌린다
        private static bool skipped;
        [NoAutoStaticsCleanup] // 빠른 Play(도메인 다시 읽기 끔): 이 클래스의 ResetStatics가 Play마다 직접 되돌린다
        private static readonly List<Card> cards = new List<Card>();
        [NoAutoStaticsCleanup] // 빠른 Play(도메인 다시 읽기 끔): 이 클래스의 ResetStatics가 Play마다 직접 되돌린다
        private static readonly Row[] rows = new Row[4];
        [NoAutoStaticsCleanup] // 빠른 Play(도메인 다시 읽기 끔): 이 클래스의 ResetStatics가 Play마다 직접 되돌린다
        private static readonly Sprite[] statIcons = new Sprite[3];
        [NoAutoStaticsCleanup] // 빠른 Play(도메인 다시 읽기 끔): 이 클래스의 ResetStatics가 Play마다 직접 되돌린다
        private static readonly string[] statTexts = new string[3];
        [NoAutoStaticsCleanup] // 빠른 Play(도메인 다시 읽기 끔): 이 클래스의 ResetStatics가 Play마다 직접 되돌린다
        private static string title, name, level, rankText, rhythmTitle, gotTitle, newBadge, variantBadge, desc, cont, levelLine, genderMark;
        [NoAutoStaticsCleanup] // 빠른 Play(도메인 다시 읽기 끔): 이 클래스의 ResetStatics가 Play마다 직접 되돌린다
        private static string joinTake, joinHome, joinKey0, joinKey1;
        [NoAutoStaticsCleanup] // 빠른 Play(도메인 다시 읽기 끔): 이 클래스의 ResetStatics가 Play마다 직접 되돌린다
        private static bool titleRoundOk, nameRoundOk;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            res = null;
            skipped = false;
            openedAt = 0f;
            cards.Clear();
            for (int i = 0; i < rows.Length; i++) rows[i] = default(Row);
            for (int i = 0; i < 3; i++) { statIcons[i] = null; statTexts[i] = null; }
            title = name = level = rankText = rhythmTitle = gotTitle = newBadge = variantBadge = desc = cont = levelLine = null;
            genderMark = null;
            joinTake = joinHome = joinKey0 = joinKey1 = null;
            titleRoundOk = nameRoundOk = false;
        }

        private static float Now { get { return skipped || !TameResultRules.Animate ? 999f : Time.unscaledTime - openedAt; } }

        /// <summary>모든 카드·숫자가 다 나왔는지. 다 나오기 전 키는 연출을 건너뛰고, 다 나온 뒤 키는 창을 닫는다.</summary>
        public static bool Done { get { return res == null || Now >= TameResultRules.DoneAt(cards.Count); } }

        public static void Skip() { skipped = true; }

        /// <summary>간식 나눠 주기 키(가락 키 가운데 몇 번째). 1·2번은 동료로·마을로가 쓴다.</summary>
        public const int SnackNote = 2;

        /// <summary>창이 떠 있는 동안 받은 것이 바뀌었다(간식 선물): 카드만 다시 만든다. 처음부터 다시 나타나지 않는다.</summary>
        public static void Refresh() { if (res != null) Build(res); }

        private static void Open(TamingResult r)
        {
            res = r;
            lang = BrambleSong.Localization.Loc.Current;
            openedAt = Time.unscaledTime;
            skipped = false;
            Build(r);
        }

        /// <summary>글·카드를 만든다. 열 때와 언어가 바뀔 때 한 번(매 프레임 새로 만들지 않게).</summary>
        private static void Build(TamingResult r)
        {
            var m = r.Monster;
            title = r.Fierce ? Hud.Text("result.title_fierce", "사나운 라비를 길들였어요!") : Hud.Text("result.title", "길들였어요!");
            titleRoundOk = ResultFx.CanRound(title);
            name = HintText.MonsterName(r.Spec.Id);
            nameRoundOk = ResultFx.CanRound(name);
            genderMark = BrambleSong.Village.VillageText.GenderMark(m.Gender);
            level = "Lv." + m.Level;
            rankText = r.Rank.ToString();
            rhythmTitle = Hud.Text("tame.result.rhythm", "연주 결과");
            gotTitle = Hud.Text("tame.result.got", "받은 것");
            newBadge = Hud.Text("find.new", "NEW");
            variantBadge = m.IsVariant ? Hud.Text("result.variant", "루미") : null;
            desc = r.RanchFull
                ? (r.RanchSwapId >= 0
                    // 겹치는 라비가 있으면 바꿀지 묻는다(RanchSwapRules): 누구를 보내고 얼마를 받는지 적는다.
                    ? (r.RanchSwapDuplicate
                        ? Hud.Format("tame.swap.ask", "목장이 가득 찼어요. 겹치는 {0} 한 마리를 보내고(+{1}멜) 이 라비를 데려올까요? 도감에는 적혔어요.", r.RanchSwapName, r.RanchSwapPrice)
                        : Hud.Format("tame.swap.ask_lower", "목장이 가득 찼어요. 등급이 낮은 {0}를 보내고(+{1}멜) 이 라비를 데려올까요? 도감에는 적혔어요.", r.RanchSwapName, r.RanchSwapPrice))
                    : Hud.Text("result.ranch_full", "목장이 가득 차서 숲으로 돌려보냈어요. 도감에는 적혔어요."))
                : HintText.MonsterDescription(r.Spec.Id).Replace("\n", " "); // 창 너비 한 칸에 이어 쓴다(줄바꿈은 TextWrap이 다시 한다)
            cont = Hud.Text("result.continue", "계속");
            // 동료 처리(CompanionJoinRules): 바로 동료가 됐으면 설명 앞에 알리고, 물을 때는 고르기 글을 만든다.
            if (r.Join == CompanionJoin.AutoJoin) desc = Hud.Text("tame.join.auto", "첫 동료가 되어 함께 다녀요! 동료는 마을 오두막에서 바꿀 수 있어요.") + " " + desc;
            joinTake = r.Join == CompanionJoin.AskSwap
                ? Hud.Format("tame.join.swap", "동료로 데려가기 ({0}는 마을로)", r.SwapOutName)
                : Hud.Text("tame.join.take", "동료로 데려가기");
            joinHome = Hud.Text("tame.join.home", "마을로 보내기");
            if (r.RanchFull && r.RanchSwapId >= 0)
            {
                // 목장 바꾸기 물음도 같은 두 고르기 자리를 쓴다(1 바꾸기, 2 돌려보내기).
                joinTake = Hud.Text("tame.swap.take", "바꿔서 데려오기");
                joinHome = Hud.Text("tame.swap.leave", "숲으로 돌려보내기");
            }
            joinKey0 = GameInput.KeyLabel(GameInput.Play[0]);
            joinKey1 = GameInput.KeyLabel(GameInput.Play[1]);

            statIcons[0] = SpriteRegistry.Get(TameResultRules.IconHp);
            statIcons[1] = SpriteRegistry.Get(TameResultRules.IconPower);
            statIcons[2] = SpriteRegistry.Get(TameResultRules.IconSpeed);
            statTexts[0] = m.Hp.ToString();
            statTexts[1] = m.Attack.ToString();
            statTexts[2] = m.Speed.ToString();

            rows[0] = new Row { Icon = SpriteRegistry.Get(TameResultRules.IconPerfect), Label = Hud.Text("band.judge.perfect", "완벽"), Target = r.Perfect, Shown = -1, Color = UiSkin.Accent };
            rows[1] = new Row { Icon = SpriteRegistry.Get(TameResultRules.IconGood), Label = Hud.Text("band.judge.good", "좋아요"), Target = r.Good, Shown = -1, Color = UiSkin.Good };
            rows[2] = new Row { Icon = SpriteRegistry.Get(TameResultRules.IconMiss), Label = Hud.Text("band.judge.miss", "놓침"), Target = r.Miss, Shown = -1, Color = UiSkin.Dim };
            rows[3] = new Row { Icon = SpriteRegistry.Get(TameResultRules.IconCombo), Label = Hud.Text("tame.result.combo", "최고 콤보"), Target = r.BestCombo, Shown = -1, Color = ComboColor };

            cards.Clear();
            cards.Add(new Card
            {
                Icon = SpriteRegistry.Get("icon.coin"), Label = Hud.Text("visit.result.coins", "멜"), Prefix = "+", Target = r.Reward, Shown = -1, Color = UiSkin.Accent,
                Sub = r.RankBonus > 0 ? Hud.Format("result.rank_bonus", "(연주 {0} +{1})", rankText, r.RankBonus) : null,
            });
            if (r.Fierce)
                cards.Add(new Card { Icon = SpriteRegistry.Get(VillageRules.MaterialHudIconKey(CraftMaterial.Fang)), Label = HintText.MaterialName(CraftMaterial.Fang), Prefix = "+", Target = BuildingRules.FangsFromFierce, Shown = -1, Color = UiSkin.Text });
            if (r.CanSnack)
                cards.Add(new Card
                {
                    Snack = true, Label = Hud.Text("outing.snack.use", "간식 나눠주기"), Sub = OutingText.Left(OutingItem.Snack),
                    ShownText = GameInput.KeyLabel(GameInput.Play[SnackNote]), Color = UiSkin.KeyText,
                });
            if (r.HasGift)
                cards.Add(new Card
                {
                    Icon = SpriteRegistry.Get(VillageRules.MaterialHudIconKey(r.Gift.Main)), Label = Hud.Text("outing.snack.gift", "간식 선물") + "\n" + (r.Gift.ExtraAmount > 0
                        ? Hud.Format("outing.snack.both", "{0}, {1} +{2}", HintText.MaterialName(r.Gift.Main), HintText.MaterialName(r.Gift.Extra), r.Gift.ExtraAmount)
                        : HintText.MaterialName(r.Gift.Main)), // 카드에 덧붙임 줄 자리가 없어 덤 재료까지 이름 줄에 적는다
                    Prefix = "+", Target = r.Gift.MainAmount, Shown = -1, Color = UiSkin.Good,
                });
            if (!r.RanchFull)
            {
                // 목장은 멜 대신 종류별 재료를 낸다(RanchProduceRules): 첫 재료 아이콘과 하루 개수, 덤 재료는 아랫줄에.
                var produce = RanchProduceRules.Of(m, r.Spec, false, -1);
                cards.Add(new Card
                {
                    Icon = SpriteRegistry.Get(VillageRules.MaterialHudIconKey(produce.Main)),
                    Label = Hud.Format("tame.result.produce", "목장 하루 {0}", HintText.MaterialName(produce.Main)),
                    Sub = produce.ExtraAmount > 0
                        ? Hud.Format("tame.result.produce_extra", "{0} +{1}도 함께 · 좋아하는 구역이면 더", HintText.MaterialName(produce.Extra), produce.ExtraAmount)
                        : Hud.Text("tame.result.produce_more", "좋아하는 구역이면 더"),
                    Prefix = "+", Target = produce.MainAmount, Shown = -1, Color = UiSkin.Good,
                });
            }
            if (r.Exp > 0)
            {
                cards.Add(new Card { Label = Hud.Text("tame.result.exp", "목동 경험치"), Prefix = "+", Target = r.Exp, Shown = -1, Color = ExpColor, Exp = true });
                levelLine = r.ExpLevel > 0 ? "Lv." + r.ExpLevel : null;
            }
            else levelLine = null;
        }

        private static readonly Color ComboColor = new Color32(184, 92, 24, 255);
        private static readonly Color ExpColor = new Color32(64, 104, 164, 255);
        private static readonly Color ExpDark = new Color32(90, 120, 170, 255);
        private static readonly Color SubColor = UiSkin.Dim;
        private static readonly Color StampFill = new Color32(60, 48, 34, 255);

        public static void Draw(TamingResult r, Rect area, float s)
        {
            if (r == null) return;
            if (!ReferenceEquals(r, res)) Open(r);
            else if (BrambleSong.Localization.Loc.Current != lang) { lang = BrambleSong.Localization.Loc.Current; Build(r); }
            float t = Now;

            var descStyle = Hud.Style(11);
            float innerW = WindowW - 36f;
            float descH = Mathf.Max(16f * s, Hud.TextHeight(desc, descStyle, (innerW - 24f) * s));
            float h = (TitleBandH + BodyH + 12f + BottomH) * s + descH + 14f * s;
            var win = new Rect(Mathf.Round(area.center.x - WindowW / 2 * s), 0, WindowW * s, Mathf.Min(h, area.height - 16 * s));
            win.y = Mathf.Round(Mathf.Max(area.y + 18 * s, area.center.y - win.height / 2 + 8 * s));
            HudZones.Mark(win);

            double open = VisitResultRules.Progress(t, 0, TameResultRules.OpenSeconds);
            if (open < 1)
            {
                // 창이 살짝 커지며 나타난다
                float k = 0.85f + 0.15f * (float)VisitResultRules.Pop(open);
                UiSkin.Frame(new Rect(win.center.x - win.width * k / 2, win.center.y - win.height * k / 2, win.width * k, win.height * k), s);
                return;
            }
            UiSkin.Frame(win, s);
            ResultFx.TitleRibbon(win, title, titleRoundOk, s, t, (float)TameResultRules.OpenSeconds);

            float bodyY = win.y + TitleBandH * s;
            var left = new Rect(win.x + 18 * s, bodyY, LeftW * s, BodyH * s);
            DrawLabi(left, s, t);
            float gx = left.xMax + 14 * s, gw = win.xMax - 18 * s - gx;
            DrawRhythm(new Rect(gx, bodyY, gw, RhythmH * s), s, t);
            float cy = bodyY + (RhythmH + 18f) * s;
            DrawCards(new Rect(gx, cy, gw, bodyY + BodyH * s - cy), s, t);

            bool done = Done;
            if (done)
            {
                var dr = new Rect(win.x + 18 * s, bodyY + (BodyH + 12f) * s, win.width - 36 * s, descH + 14 * s);
                UiSkin.Fill(dr, UiSkin.Line);
                UiSkin.Fill(new Rect(dr.x + s, dr.y + s, dr.width - 2 * s, dr.height - 2 * s), UiSkin.SectionFill);
                UiSkin.Label(new Rect(dr.x + 12 * s, dr.y + 7 * s, dr.width - 24 * s, descH), desc, descStyle, res.RanchFull ? UiSkin.Warn : UiSkin.Dim);
                bool askSwap = res.RanchFull && res.RanchSwapId >= 0 && !res.RanchSwapDecided;
                if (askSwap || (!res.JoinDecided && (res.Join == CompanionJoin.Ask || res.Join == CompanionJoin.AskSwap)))
                {
                    // 동료로 데려갈지 묻는다: 두 고르기를 가운데에 나란히(누르거나 숫자 키). 1번이 앞(추천)이다.
                    var ls = Hud.Style(11, TextAnchor.MiddleLeft);
                    float w0 = Mathf.Max(22 * s, Hud.TextWidth(joinKey0, ls) + 10 * s) + 5 * s + Hud.TextWidth(joinTake, ls) + 14 * s;
                    float w1 = Mathf.Max(22 * s, Hud.TextWidth(joinKey1, ls) + 10 * s) + 5 * s + Hud.TextWidth(joinHome, ls);
                    float x = Mathf.Round(win.center.x - (w0 + w1) / 2);
                    x = Hud.KeyCap(x, win.yMax - 34 * s, joinKey0, joinTake, ClickAction.Note0);
                    Hud.KeyCap(x, win.yMax - 34 * s, joinKey1, joinHome, ClickAction.Note1);
                }
                else
                    Hud.KeyCap(win.center.x - 34 * s, win.yMax - 34 * s, PlayInput.KeyName("Interact"), cont, ClickAction.Interact); // 키는 옵션에서 바꿀 수 있어 매번 읽는다
            }
            else
            {
                // 연출 중 화면 아무 곳이나 누르면 다 나온 결과 창을 바로 보여 준다(다녀왔어요 창과 같은 방식). 닫기는 다 나온 뒤 "계속".
                var e = Event.current;
                if (e.type == EventType.MouseDown && e.button == 0)
                {
                    Skip();
                    e.Use();
                }
            }
        }

        private static void DrawLabi(Rect sec, float s, float t)
        {
            UiSkin.Section(sec, s, null, null);
            double pop = VisitResultRules.Progress(t, TameResultRules.LabiAt, VisitResultRules.PopSeconds);
            if (pop <= 0) return;
            float baseY = sec.y + 144 * s;
            // 뒤의 은은한 빛(사나운 라비는 보랏빛) + 받침 풀밭
            ResultFx.Glow(new Rect(sec.x + 16 * s, sec.y + 4 * s, sec.width - 32 * s, baseY - sec.y + 8 * s), res.Fierce ? new Color32(170, 150, 230, 255) : UiSkin.Accent, (float)pop);
            // 루미: 털빛이 다 바뀐 뒤 그림 뒤에 오로라 띠가 천천히 흐른다(승인 시안 lumi-result).
            bool lumi = res.Monster.IsVariant;
            float wipe = lumi && LumiPortraitRules.Enabled ? (float)LumiPortraitRules.Wipe(t) : (lumi ? 1f : -1f);
            if (lumi) DrawAurora(sec, baseY, s, t, (float)LumiPortraitRules.Band(t));
            UiSkin.Fill(new Rect(sec.x + 56 * s, baseY - 3 * s, sec.width - 112 * s, 8 * s), ResultFx.Ground);
            UiSkin.Fill(new Rect(sec.x + 64 * s, baseY - 5 * s, sec.width - 128 * s, 2 * s), ResultFx.Ground);
            // 그림은 칸 안에만(튀어나와도 1배를 넘지 않는다: 다녀왔어요 창에서 창 밖으로 나간 지적)
            float maxH = baseY - (sec.y + 10 * s);
            float size = Mathf.Min(196 * s, maxH / 0.8f, sec.width - 24 * s);
            float k = Mathf.Min(1f, (float)VisitResultRules.Pop(pop));
            float w = size * k, hh = size * 0.8f * k;
            RabiPortrait.SetLumiWipe(lumi ? wipe : -1f);
            RabiPortrait.Draw(new Rect(sec.center.x - w / 2, baseY - hh, w, hh), res.Spec.Id, t, PortraitReaction.None, 0f, false, PortraitMotion.SeedOf(res.Spec.Id), PortraitPoseKind.Happy);
            RabiPortrait.SetLumiWipe(-1f); // 다른 화면의 그림에 남지 않게 바로 끈다
            // 털빛이 바뀌는 동안 바뀌는 자리에 은은한 빛줄이 아래에서 위로 지나간다.
            if (wipe > 0f && wipe < 1f && RabiPortrait.LastWholeRect.width > 0f)
            {
                var pr = RabiPortrait.LastWholeRect;
                float ly = pr.yMax - pr.height * wipe;
                ResultFx.Glow(new Rect(pr.x + pr.width * 0.1f, ly - 5 * s, pr.width * 0.8f, 10 * s), UiSkin.LumiAurora0, 1f);
                ResultFx.Glow(new Rect(pr.x + pr.width * 0.2f, ly - 2 * s, pr.width * 0.6f, 4 * s), Color.white, 1f);
            }
            if (pop < 1) return;

            // 이름(둥근 글꼴) + Lv 표
            var ns = ResultFx.RoundStyle(20, TextAnchor.MiddleLeft, nameRoundOk);
            var ls = Hud.Style(11, TextAnchor.MiddleCenter);
            float nw = Hud.TextWidth(name, ns), lw = Hud.TextWidth(level, ls) + 8 * s;
            var gs = Hud.Style(16, TextAnchor.MiddleCenter); // 암수 기호는 둥근 글꼴에 없어 본문 글꼴로 이름 옆에 따로 적는다
            float gw = !string.IsNullOrEmpty(genderMark) ? 18 * s : 0f;
            float nx = Mathf.Round(sec.center.x - (nw + gw + 6 * s + lw) / 2), ny = baseY + 10 * s;
            UiSkin.OutlinedLabel(new Rect(nx, ny, nw + 4 * s, 24 * s), name, ns, res.Monster.IsVariant ? UiSkin.Accent : UiSkin.Text, s * 0.5f);
            if (gw > 0) UiSkin.Label(new Rect(nx + nw + 2 * s, ny + 1 * s, gw, 22 * s), genderMark, gs, UiSkin.Text);
            var lr = new Rect(nx + nw + gw + 6 * s, ny + 4 * s, lw, 16 * s);
            UiSkin.Fill(lr, UiSkin.Accent);
            UiSkin.Fill(new Rect(lr.x + s, lr.y + s, lr.width - 2 * s, lr.height - 2 * s), UiSkin.SectionFill);
            UiSkin.Label(lr, level, ls, UiSkin.Accent);

            // 왼쪽 위 표: 처음 만난 종이면 "NEW", 루미(색 다른 변종)면 그 아래 "루미"
            float by = sec.y + 8 * s;
            if (res.IsNew) by = Badge(sec.xMax - 8 * s, by, newBadge, s, true) + 2 * s;
            if (variantBadge != null && wipe >= 1f) Badge(sec.xMax - 8 * s, by, variantBadge, s, false);

            // 능력치 칩 3개(하트=체력, 발=힘, 깃털=빠르기)
            float cw = 64 * s, gap = 6 * s;
            float sx = Mathf.Round(sec.center.x - (3 * cw + 2 * gap) / 2), sy = sec.y + 186 * s;
            var vs = ResultFx.RoundStyle(16, TextAnchor.MiddleLeft, true);
            for (int i = 0; i < 3; i++)
            {
                double p = VisitResultRules.Progress(t, TameResultRules.StatAtOf(i), TameResultRules.PopSeconds);
                if (p <= 0) continue;
                float kk = (float)VisitResultRules.Pop(p);
                var full = new Rect(sx + i * (cw + gap), sy, cw, 22 * s);
                var rr = new Rect(full.center.x - full.width * kk / 2, full.center.y - full.height * kk / 2, full.width * kk, full.height * kk);
                UiSkin.ThinFrame(rr, s, UiSkin.NoteFill);
                if (p < 1) continue;
                ResultFx.SpriteBottom(new Rect(full.x + 5 * s, full.y + 5 * s, 12 * s, 12 * s), statIcons[i]);
                UiSkin.OutlinedLabel(new Rect(full.x + 22 * s, full.y, full.width - 24 * s, full.height), statTexts[i], vs, UiSkin.Text, s * 0.5f);
            }
            ResultFx.Sparkle(sec.x + 40 * s, sec.y + 26 * s, s, t, 0.4f);
            ResultFx.Sparkle(sec.xMax - 40 * s, sec.y + 80 * s, s, t, 1.7f);
            ResultFx.Sparkle(sec.x + 112 * s, sec.y + 18 * s, s, t, 2.6f);
        }

        /// <summary>오른쪽 끝을 맞춘 표. isNew면 공용 "NEW" 표, 아니면 루미(민트 칸이라 글씨는 어두운 KeyText). 아래 끝 y를 돌려준다.</summary>
        private static float Badge(float right, float y, string text, float s, bool isNew)
        {
            var bs = Hud.Style(11, TextAnchor.MiddleCenter);
            float bw = Hud.TextWidth(text, bs) + 12 * s;
            var br = new Rect(Mathf.Round(right - bw), y, bw, 16 * s);
            if (isNew) { UiSkin.NewTag(br, text, bs); return br.yMax; }
            UiSkin.Fill(br, UiSkin.LumiBadge);
            UiSkin.Label(br, text, bs, UiSkin.KeyText); // 밝은 칸에는 어두운 글씨(작업 규칙 10번 UI)
            return br.yMax;
        }

        /// <summary>
        /// 루미 그림 뒤 오로라 띠: 부드러운 빛 덩이 몇 개가 물결 자리로 놓이고 색이 천천히 돈다.
        /// 번쩍이지 않게 짙기는 Band(0~1)로 천천히 올리고 빛 덩이 자체도 옅다(ResultFx.Glow 0.32배).
        /// </summary>
        private static void DrawAurora(Rect sec, float baseY, float s, float t, float band)
        {
            if (band <= 0f) return;
            float x0 = sec.x + 24 * s, x1 = sec.xMax - 24 * s, midY = baseY - 74 * s;
            for (int i = 0; i < AuroraBlobs; i++)
            {
                float f = i / (float)(AuroraBlobs - 1);
                float cx = Mathf.Lerp(x0, x1, f);
                float cy = midY + Mathf.Sin(f * 5f + t * 1.2f) * 14 * s;
                float hue = Mathf.Repeat(f * 1.5f + t * 0.25f, 3f); // 0~3: 민트 → 하늘 → 연보라 → 민트
                var col = hue < 1f ? Color.Lerp(UiSkin.LumiAurora0, UiSkin.LumiAurora1, hue)
                        : hue < 2f ? Color.Lerp(UiSkin.LumiAurora1, UiSkin.LumiAurora2, hue - 1f)
                        : Color.Lerp(UiSkin.LumiAurora2, UiSkin.LumiAurora0, hue - 2f);
                ResultFx.Glow(new Rect(cx - 26 * s, cy - 40 * s, 52 * s, 80 * s), col, band * 0.9f);
            }
        }

        /// <summary>오로라 띠의 빛 덩이 수.</summary>
        private const int AuroraBlobs = 7;

        private static void DrawRhythm(Rect sec, float s, float t)
        {
            UiSkin.Section(sec, s, rhythmTitle, Hud.Style(11, TextAnchor.MiddleLeft));
            // 등급 도장: 크게 나타났다 제자리로 줄며 쾅 찍힌다
            double k = TameResultRules.StampScale(t);
            var mc = new Vector2(sec.x + 56 * s, sec.y + 58 * s);
            if (k > 0)
            {
                var col = RankColor(res.Rank);
                float r = 34 * s * (float)k;
                ResultFx.Disk(new Rect(mc.x - r, mc.y - r, 2 * r, 2 * r), UiSkin.Outline);
                ResultFx.Disk(new Rect(mc.x - r + 2 * s, mc.y - r + 2 * s, 2 * r - 4 * s, 2 * r - 4 * s), StampFill);
                ResultFx.Disk(new Rect(mc.x - r + 5 * s, mc.y - r + 5 * s, 2 * r - 10 * s, 2 * r - 10 * s), col);
                ResultFx.Disk(new Rect(mc.x - r + 7 * s, mc.y - r + 7 * s, 2 * r - 14 * s, 2 * r - 14 * s), StampFill);
                ResultFx.StampLetter(mc, r, rankText, col, s);
                double since = t - TameResultRules.RankAt;
                if (since < 0.6)
                    for (int a = 0; a < 8; a++)
                    {
                        float ang = a * Mathf.PI / 4, d = (38 + (float)since * 20) * s;
                        ResultFx.Sparkle(mc.x + Mathf.Cos(ang) * d, mc.y + Mathf.Sin(ang) * d, s, t, 0f, (float)(1 - since / 0.6));
                    }
            }
            float x0 = sec.x + 112 * s, cw = (sec.xMax - 12 * s - x0 - 6 * s) / 2;
            var labelStyle = Hud.Style(11, TextAnchor.MiddleLeft);
            var numStyle = ResultFx.RoundStyle(16, TextAnchor.MiddleLeft, true);
            for (int i = 0; i < rows.Length; i++)
            {
                double at = TameResultRules.RowAtOf(i);
                double p = VisitResultRules.Progress(t, at, TameResultRules.PopSeconds);
                if (p <= 0) continue;
                float slide = (1f - (float)p) * 12 * s;
                var c = new Rect(x0 + (i % 2) * (cw + 6 * s) + slide, sec.y + 16 * s + (i / 2) * 44 * s, cw, 38 * s);
                UiSkin.ThinFrame(c, s, UiSkin.NoteFill);
                var row = rows[i];
                ResultFx.SpriteBottom(new Rect(c.x + 6 * s, c.y + 11 * s, 16 * s, 16 * s), row.Icon);
                UiSkin.Label(new Rect(c.x + 28 * s, c.y + 3 * s, c.width - 30 * s, 16 * s), row.Label, labelStyle, UiSkin.Dim);
                int shown = VisitResultRules.CountValue(row.Target, t, at - VisitResultRules.PopSeconds + TameResultRules.PopSeconds);
                if (shown != row.Shown) { row.Shown = shown; row.ShownText = shown.ToString(); rows[i] = row; } // 숫자가 바뀔 때만 글을 만든다
                UiSkin.OutlinedLabel(new Rect(c.x + 28 * s, c.y + 17 * s, c.width - 30 * s, 20 * s), row.ShownText, numStyle, row.Color, s * 0.5f);
            }
        }

        private static void DrawCards(Rect sec, float s, float t)
        {
            UiSkin.Section(sec, s, gotTitle, Hud.Style(11, TextAnchor.MiddleLeft));
            int n = cards.Count;
            if (n == 0) return;
            float gap = 8 * s, cw = (sec.width - 24 * s - (n - 1) * gap) / n, ch = sec.height - 26 * s;
            var labelStyle = Hud.Style(11, TextAnchor.UpperCenter);
            var subStyle = Hud.Style(11, TextAnchor.MiddleCenter);
            var numStyle = ResultFx.RoundStyle(18, TextAnchor.MiddleCenter, true);
            for (int i = 0; i < n; i++)
            {
                double at = TameResultRules.CardAt(i);
                double p = VisitResultRules.Progress(t, at, TameResultRules.PopSeconds);
                if (p <= 0) continue;
                var full = new Rect(sec.x + 12 * s + i * (cw + gap), sec.y + 14 * s, cw, ch);
                float k = (float)VisitResultRules.Pop(p);
                if (p < 1)
                {
                    if (k > 0.4f) UiSkin.Frame(new Rect(full.center.x - full.width * k / 2, full.center.y - full.height * k / 2, full.width * k, full.height * k), s, UiSkin.NoteFill);
                    continue;
                }
                UiSkin.Frame(full, s, UiSkin.NoteFill);
                var c = cards[i];
                if (c.Snack)
                {
                    DrawSnackOffer(full, c, s);
                    continue;
                }
                int shown = VisitResultRules.CountValue(c.Target, t, at - VisitResultRules.PopSeconds + TameResultRules.PopSeconds);
                if (shown != c.Shown) { c.Shown = shown; c.ShownText = c.Prefix + shown + c.Suffix; cards[i] = c; }
                // 글 칸은 나무 테(5칸) 안쪽으로: 예전엔 4칸만 비켜 "목장에 두면 하루"가 테에 걸려 잘려 보였다(12-17 지적).
                var inner = new Rect(full.x + TameResultRules.CardTextInset * s, full.y, full.width - 2 * TameResultRules.CardTextInset * s, full.height);
                if (c.Exp)
                {
                    // 목동 경험치: 이름 → +N → 막대 → Lv
                    UiSkin.Label(new Rect(inner.x, full.y + 8 * s, inner.width, 28 * s), c.Label, labelStyle, UiSkin.Dim);
                    UiSkin.OutlinedLabel(new Rect(inner.x, full.y + 34 * s, inner.width, 20 * s), c.ShownText, numStyle, c.Color, s * 0.5f);
                    if (levelLine != null)
                    {
                        var bar = new Rect(full.x + 10 * s, full.y + 58 * s, full.width - 20 * s, 8 * s);
                        float fill = Mathf.Clamp01(res.ExpProgress) * (float)VisitResultRules.Progress(t, at + TameResultRules.PopSeconds, 0.6);
                        UiSkin.Fill(bar, UiSkin.Outline);
                        UiSkin.Fill(new Rect(bar.x + s, bar.y + s, (bar.width - 2 * s), bar.height - 2 * s), UiSkin.BarEmpty);
                        UiSkin.Fill(new Rect(bar.x + s, bar.y + s, (bar.width - 2 * s) * fill, bar.height - 2 * s), ExpColor);
                        UiSkin.Label(new Rect(bar.x, bar.yMax + 2 * s, bar.width, 16 * s), levelLine, Hud.Style(11, TextAnchor.MiddleLeft), UiSkin.Text);
                    }
                }
                else
                {
                    // 아이콘·숫자·이름을 위로 당겨 덧붙임 줄이 아래 테에 붙지 않게 자리를 남긴다.
                    ResultFx.SpriteBottom(new Rect(full.center.x - 12 * s, full.y + 7 * s, 24 * s, 24 * s), c.Icon);
                    UiSkin.OutlinedLabel(new Rect(inner.x, full.y + 31 * s, inner.width, 20 * s), c.ShownText, numStyle, c.Color, s * 0.5f);
                    float lh = Hud.TextHeight(c.Label, labelStyle, inner.width);
                    UiSkin.Label(new Rect(inner.x, full.y + 51 * s, inner.width, lh), c.Label, labelStyle, UiSkin.Dim);
                    // 덧붙임(연주 보너스·좋아하는 구역)은 한 줄에 들어가고 카드 안(테 안쪽 + 여백)에 남는 자리가 있을 때만
                    float sy = full.y + 51 * s + lh;
                    if (c.Sub != null && sy + 15 * s <= full.yMax - 7 * s && Hud.TextWidth(c.Sub, subStyle) <= inner.width)
                        UiSkin.Label(new Rect(inner.x, sy, inner.width, 15 * s), c.Sub, subStyle, SubColor);
                }
                double since = t - (at + TameResultRules.PopSeconds);
                if (since < 0.6) ResultFx.Sparkle(full.xMax - 10 * s, full.y + 10 * s, s, t, 0f, (float)(1 - since / 0.6));
            }
        }

        /// <summary>간식 나눠 주기 칸: 받은 것이 아니라 누를 수 있는 단추라 금빛 바탕에 키를 보인다. 칸 어디를 눌러도 된다.</summary>
        private static void DrawSnackOffer(Rect full, Card c, float s)
        {
            bool hover = Done && Hud.ClickArea(full, ClickAction.Note0 + SnackNote);
            // 옆의 받은 것 종이와 한눈에 갈리게 고른 칸과 같은 금빛 종이를 쓴다
            if (!UiParts.Draw(UiPart.NoteOn, full, s, 0.6f)) UiSkin.Frame(full, s, UiSkin.AccentFill);
            PictureCache.DrawFit(new Rect(full.center.x - 15 * s, full.y + 6 * s, 30 * s, 30 * s), PictureCache.Get(OutingRules.PicturePath(OutingItem.Snack)), Color.white);
            // 남은 수는 글에 섞지 않고 그림 옆 숫자로 둔다("나눠 주기 간식 2개"가 이상하다는 지적)
            UiSkin.Label(new Rect(full.center.x + 14 * s, full.y + 18 * s, full.xMax - full.center.x - 18 * s, 18 * s), c.Sub, Hud.Style(11, TextAnchor.MiddleLeft), UiSkin.KeyText);
            var ks = Hud.Style(11, TextAnchor.MiddleCenter);
            float kw = Mathf.Max(20 * s, Hud.TextWidth(c.ShownText, ks) + 8 * s);
            var kr = new Rect(Mathf.Round(full.center.x - kw / 2), full.y + 36 * s, kw, 18 * s);
            UiSkin.KeyFaceRect(kr, s, hover);
            UiSkin.Label(new Rect(kr.x, kr.y - s, kr.width, kr.height), c.ShownText, ks, UiSkin.KeyText);
            var ls = Hud.Style(11, TextAnchor.UpperCenter);
            float w = full.width - 2 * TameResultRules.CardTextInset * s;
            UiSkin.Label(new Rect(full.x + TameResultRules.CardTextInset * s, full.y + 56 * s, w, Hud.TextHeight(c.Label, ls, w)), c.Label, ls, UiSkin.KeyText);
        }

        private static Color RankColor(CalmRank r)
        {
            switch (r)
            {
                case CalmRank.S: return new Color(1f, 0.85f, 0.35f);
                case CalmRank.A: return new Color(0.6f, 0.9f, 0.6f);
                case CalmRank.B: return new Color(0.6f, 0.78f, 0.95f);
                default: return new Color(0.8f, 0.76f, 0.7f);
            }
        }
    }
}
