// 역할: 오두막의 옷장 화면(화면 전체). 왼쪽 의상 목록에서 고르면 가운데에 큰 일러스트가 서고, 오른쪽에 게임 속 모습(앞·옆·뒤로 걷기), 평상복 색, 사기·입기 단추가 나온다.
// 붙이는 곳: 없음 (일반 C# 클래스). CabinPanel이 "옷장 열기"를 누르면 그린다. 배치는 WardrobeLayout, 고르기·사기 규칙은 WardrobeTryOn.
// 왜: 의상 단추가 작은 줄에 있어 찾기 어려웠고, 의상은 일러스트로 보고 고르는 편이 낫다(사용자 지적). 의상이 늘면 왼쪽 목록만 굴러간다.
// 색은 게임 속 모습에만 입혀 본다: 일러스트는 한 장 그림이라 색을 바꿔 칠하지 않는다.
using BrambleSong.Art;
using BrambleSong.Audio;
using BrambleSong.Logic;
using BrambleSong.Logic.Sound;
using BrambleSong.UI;
using UnityEngine;

namespace BrambleSong.Village
{
    public sealed class WardrobeSection
    {
        private const float BackBright = 0.86f;    // 글이 읽히게 숲을 조금 어둡게
        private const float WalkFps = 7f;
        private const int WalkFrames = 4, Views = 3;
        private const float LookFigureH = 104f;    // 게임 속 모습 한 장의 키(두 배 촘촘한 그림 칸)
        private const float BustWidth = 0.94f, BustTop = 0.005f; // 카드에 보이는 일러스트 부분: 거의 온 너비, 머리 꼭대기부터
        private static readonly Color CardBack = new Color32(226, 232, 206, 255); // 일러스트 뒤 옅은 풀빛(흰 옷이 종이에 묻히지 않게)
        private static readonly Color LookBack = new Color32(146, 166, 98, 255);  // 게임 속 잔디 색
        private static readonly Color PriceTag = new Color(1f, 0.97f, 0.88f, 0.9f);
        private static readonly string[] ViewKeys = { ".walk_down.", ".walk.", ".walk_up." }; // 앞, 옆, 뒤

        private readonly WardrobeTryOn tryOn = new WardrobeTryOn();
        private int topRow;

        // 배치는 화면 크기나 굴린 줄이 바뀔 때만 다시 잰다
        private WardrobeLayout layout;
        private int layoutW, layoutH, layoutTop;

        // 걷기 그림 키. 매 프레임 문자열을 합치지 않게 남녀가 바뀔 때만 만든다 (작업 규칙 1번).
        private string walkBase;
        private readonly string[,] walkKeys = new string[Views, WalkFrames];

        // 글은 저장 값·고른 것이 바뀔 때만 다시 만든다(OnGUI는 한 프레임에 여러 번 불린다).
        private int stamp = int.MinValue;
        private string title, listText, threadsText, hintText, lookText, colorsText, contentsText, fixedText, aboutText, buyText, wearText, wornText, resetText, itemsText, messageText, closeText, wearingText, ownedText, colorPrice, setPrice;
        private readonly string[] partNames = new string[WardrobeRules.PartCount];
        private readonly string[,] colorNames = new string[WardrobeRules.PartCount, WardrobeRules.ColorsPerPart];
        private readonly bool[,] owned = new bool[WardrobeRules.PartCount, WardrobeRules.ColorsPerPart];
        private readonly Color[,] swatches = new Color[WardrobeRules.PartCount, WardrobeRules.ColorsPerPart];
        private readonly int[] shownColors = new int[WardrobeRules.PartCount];
        private readonly string[] setNames = new string[OutfitSetRules.Count];
        private readonly bool[] setOwned = new bool[OutfitSetRules.Count];
        private readonly string[] contents = new string[OutfitSetRules.ItemLines];
        private int shown, worn, combo;
        private bool canBuy, buying, canWear, triedColors, shortOfThreads, colorAffordable, setAffordable;

        // 의상 세트는 새 목동 그림에만 있다. 끄면 평상복 한 벌만 보인다.
        private static int SetCount { get { return OutfitSetRules.Enabled && NewArtRules.ShepherdEnabled ? OutfitSetRules.Count : 1; } }
        private static bool Female { get { return ShepherdArt.Base == ShepherdLookRules.FemaleBase; } }

        /// <summary>옷장에 들어올 때. 입은 의상이 목록에 보이는 자리에서 시작한다.</summary>
        public void Open(SaveData save)
        {
            tryOn.Clear();
            stamp = int.MinValue;
            topRow = WardrobeLayout.TopFor((int)OutfitSetRules.Worn(save), 0, SetCount);
        }

        public void Close()
        {
            tryOn.Clear();
            stamp = int.MinValue;
            OutfitSprites.DropPreview();
            OutfitTintSprites.DropTry();
            OutfitIllust.Drop();
        }

        /// <summary>화면을 그리고 누름을 받는다. "오두막으로"를 눌렀으면 true.</summary>
        public bool Draw(VillageContext ctx)
        {
            var save = ctx.Save;
            Rebuild(save);
            int w = MenuDraw.LogicalWidth, h = MenuDraw.LogicalHeight;
            if (layout == null || layoutW != w || layoutH != h || layoutTop != topRow)
                layout = WardrobeLayout.For(layoutW = w, layoutH = h, SetCount, layoutTop = topRow);
            var l = layout;

            TitleGlade.SceneReady(); // 처음 한 번만 읽는다
            GladeGui.Back(BackBright);
            DrawStand(l);
            DrawList(l);
            DrawThreads(l);
            DrawInfo(l);
            GladeGui.Sign(w / 2, 6 + (h - 540) / 2, title);

            int kw = GladeGui.KeyWidth("Esc", closeText), kx = w - 20 - kw, ky = h - 27;
            GladeGui.Key(kx, ky, "Esc", closeText);
            bool leave = Pressed(new UiRect(kx, ky - 3, kw - 7, MenuLayout.FooterHeight + 6));
            TakeInput(l, ctx);
            return leave;
        }

        // ---------- 그리기 ----------

        private void DrawStand(WardrobeLayout l)
        {
            var tex = OutfitIllust.Get(Female, shown);
            if (tex == null || Event.current.type != EventType.Repaint) return;
            float s = MenuDraw.Scale;
            var foot = MenuDraw.ToScreen(new UiRect(l.StandX, l.StandFoot, 1, 1));
            float hh = l.StandH * s, ww = hh * tex.width / tex.height;
            UiSkin.FootShadow(new Vector2(foot.x, foot.y - 3 * s), l.StandH * 0.3f * s);
            GUI.DrawTexture(new Rect(Mathf.Round(foot.x - ww / 2), Mathf.Round(foot.y - hh), Mathf.Round(ww), Mathf.Round(hh)), tex);
        }

        private void DrawList(WardrobeLayout l)
        {
            GladeGui.Frame(l.Left);
            GladeGui.Head(l.ListHead.X, l.ListHead.Y, l.ListHead.W, listText);
            for (int n = 0; n < l.Shown; n++)
            {
                int i = l.First + n;
                var r = l.Cards[n];
                GladeGui.Paper(r, i == shown);
                DrawBust(new UiRect(r.X + 7, r.Y + 7, r.W - 14, r.H - 45), i);
                GladeGui.Fit(new UiRect(r.X + 7, r.Bottom - 37, r.W - 14, 16), setNames[i], UiSkin.Text);
                DrawState(new UiRect(r.X + 7, r.Bottom - 21, r.W - 14, 15), i);
            }
            if (l.Track.H > 0)
            {
                MenuDraw.Fill(l.Track, UiSkin.BarEmpty);
                MenuDraw.Fill(l.Thumb, UiSkin.Wood);
            }
        }

        // 카드 속 그림: 머리부터 허리까지. 얼굴과 옷 윗부분이 보여야 작은 칸에서도 어떤 의상인지 안다.
        private void DrawBust(UiRect r, int i)
        {
            var sr = MenuDraw.ToScreen(r);
            UiSkin.Fill(sr, CardBack);
            var tex = OutfitIllust.Get(Female, i);
            if (tex != null && Event.current.type == EventType.Repaint)
            {
                float v = tex.width * BustWidth * sr.height / sr.width / tex.height;
                GUI.DrawTextureWithTexCoords(sr, tex, new Rect((1f - BustWidth) / 2f, 1f - v - BustTop, BustWidth, v));
            }
            VillageGui.Outline(sr, UiSkin.Line);
        }

        // 입는 중 = 초록 표, 가진 옷 = 흐린 글, 살 수 있는 옷 = 실타래와 값
        private void DrawState(UiRect r, int i)
        {
            if (i == worn)
            {
                UiSkin.Round(MenuDraw.ToScreen(r), 6 * MenuDraw.Scale, UiSkin.SwitchOnEdge);
                GladeGui.Fit(new UiRect(r.X + 4, r.Y, r.W - 8, r.H), wearingText, UiSkin.TextOnDark);
            }
            else if (setOwned[i]) GladeGui.Fit(r, ownedText, UiSkin.Dim);
            else Price(MenuDraw.ToScreen(r), setPrice, setAffordable);
        }

        private static void Price(Rect at, string text, bool enough)
        {
            float tw = 14 * VillageGui.S + VillageGui.TextWidth(text);
            VillageGui.Chip(Mathf.Round(at.center.x - tw / 2), at, VillageGui.ThreadIcon, text, enough);
        }

        private void DrawThreads(WardrobeLayout l)
        {
            var r = l.Threads;
            GladeGui.Paper(r, false);
            HudZones.Mark(MenuDraw.ToScreen(r));
            var row = MenuDraw.ToScreen(new UiRect(r.X + 10, r.Y, r.W - 20, r.H));
            float right = VillageGui.Chip(row.x, row, VillageGui.ThreadIcon, threadsText);
            int used = Mathf.CeilToInt((right - row.x) / MenuDraw.Scale) + 6;
            GladeGui.Fit(new UiRect(r.X + 10 + used, r.Y, r.W - 20 - used, r.H), hintText, UiSkin.Dim, TextAnchor.MiddleRight);
        }

        private void DrawInfo(WardrobeLayout l)
        {
            GladeGui.Frame(l.Right);
            GladeGui.Big(l.Name, setNames[shown], 24, UiSkin.Accent);
            GladeGui.Fit(l.About, aboutText, UiSkin.Dim, TextAnchor.MiddleLeft);
            GladeGui.Head(l.LookHead.X, l.LookHead.Y, l.LookHead.W, lookText);
            DrawLook(l.Look);
            if (shown == 0) DrawColors(l);
            else
            {
                GladeGui.Head(l.InfoHead.X, l.InfoHead.Y, l.InfoHead.W, contentsText);
                for (int i = 0; i < contents.Length; i++) GladeGui.Fit(l.Items[i], contents[i], UiSkin.Text, TextAnchor.MiddleLeft);
                GladeGui.Fit(l.Items[contents.Length], fixedText, UiSkin.Dim, TextAnchor.MiddleLeft);
            }
            GladeGui.Fit(l.Message, messageText, shortOfThreads ? UiSkin.Warn : triedColors ? UiSkin.Text : UiSkin.Dim, TextAnchor.MiddleLeft);
            if (triedColors) GladeGui.Chip(l.Reset, resetText, false);
            if (buying) GladeGui.Go(triedColors ? l.Buy : l.Action, buyText, false, canBuy);
            else if (canWear) GladeGui.Go(l.Action, wearText, false);
            else GladeGui.ChipOff(l.Action, wornText);
        }

        // 게임 속 모습: 앞·옆·뒤로 제자리걸음. 입어 보는 색도 여기에 보인다.
        private void DrawLook(UiRect r)
        {
            var sr = MenuDraw.ToScreen(r);
            UiSkin.Fill(sr, LookBack);
            VillageGui.Outline(sr, UiSkin.Line);
            if (Event.current.type != EventType.Repaint) return;
            if (walkBase != ShepherdArt.Base) NameWalkKeys(ShepherdArt.Base);
            int frame = (int)(Time.unscaledTime * WalkFps) % WalkFrames;
            float s = MenuDraw.Scale;
            for (int v = 0; v < Views; v++)
            {
                string key = walkKeys[v, frame];
                var sp = NewArtSprites.ShepherdIn(key, (OutfitSet)shown, combo);
                if (sp == null) sp = OutfitSprites.Preview(key, shownColors[0], shownColors[1], shownColors[2]) ?? SpriteRegistry.Get(key);
                if (sp == null) continue;
                // 점 그림이라 화면 픽셀의 정수배로만 키운다(걸을 때 칸이 일그러져 떨리지 않게)
                float figure = sp.rect.height > LookFigureH * 0.7f ? LookFigureH : LookFigureH / 2f; // 1배 묶음은 절반 크기다
                float zoom = Mathf.Max(1f, Mathf.Floor((sr.height - 14 * s) / figure + 0.01f));
                float cx = sr.x + sr.width * (v * 2 + 1) / (Views * 2f), foot = sr.yMax - 10 * s;
                UiSkin.FootShadow(new Vector2(cx, foot - s), 30 * zoom);
                var tr = sp.textureRect;
                var tex = sp.texture;
                GUI.DrawTextureWithTexCoords(new Rect(Mathf.Round(cx - tr.width * zoom / 2), Mathf.Round(foot - tr.height * zoom), tr.width * zoom, tr.height * zoom), tex,
                    new Rect(tr.x / tex.width, tr.y / tex.height, tr.width / tex.width, tr.height / tex.height));
            }
        }

        private void NameWalkKeys(string look)
        {
            walkBase = look;
            for (int v = 0; v < Views; v++)
                for (int f = 0; f < WalkFrames; f++) walkKeys[v, f] = look + ViewKeys[v] + f;
        }

        private void DrawColors(WardrobeLayout l)
        {
            GladeGui.Head(l.InfoHead.X, l.InfoHead.Y, l.InfoHead.W, colorsText);
            for (int p = 0; p < WardrobeRules.PartCount; p++)
            {
                GladeGui.Fit(l.PartLabel[p], partNames[p], UiSkin.Text, TextAnchor.MiddleLeft);
                for (int c = 0; c < WardrobeRules.ColorsPerPart; c++)
                {
                    var r = l.Swatch[p, c];
                    if (shownColors[p] == c) GladeGui.Focus(r);
                    var sr = MenuDraw.ToScreen(r);
                    UiSkin.Fill(sr, swatches[p, c]);
                    VillageGui.Outline(sr, UiSkin.Outline);
                    if (owned[p, c]) continue;
                    var tag = MenuDraw.ToScreen(new UiRect(r.X + r.W / 2 - 14, r.Y + 5, 28, 14));
                    UiSkin.Round(tag, 5 * MenuDraw.Scale, PriceTag);
                    Price(tag, colorPrice, colorAffordable);
                }
            }
        }

        // ---------- 누르기 ----------

        private static bool Pressed(UiRect r) { return GUI.Button(MenuDraw.ToScreen(r), GUIContent.none, GUIStyle.none); }

        private void TakeInput(WardrobeLayout l, VillageContext ctx)
        {
            var e = Event.current;
            if (l.Track.H > 0)
            {
                if (e.type == EventType.ScrollWheel)
                {
                    topRow = WardrobeLayout.ClampTop(topRow + (e.delta.y > 0 ? 1 : -1), SetCount);
                    e.Use();
                    return;
                }
                if ((e.type == EventType.MouseDown || e.type == EventType.MouseDrag) && e.button == 0)
                {
                    var p = MenuDraw.ToLogical(e.mousePosition);
                    if (new UiRect(l.Track.X - 4, l.Track.Y, l.Track.W + 8, l.Track.H).Contains(p.x, p.y))
                    {
                        topRow = l.TopAt(p.y, SetCount);
                        e.Use();
                        return;
                    }
                }
            }
            for (int n = 0; n < l.Shown; n++)
                if (Pressed(l.Cards[n]) && l.First + n != shown)
                {
                    tryOn.Look(l.First + n);
                    Changed();
                    return;
                }
            if (shown == 0)
                for (int p = 0; p < WardrobeRules.PartCount; p++)
                    for (int c = 0; c < WardrobeRules.ColorsPerPart; c++)
                        if (Pressed(l.Swatch[p, c])) { Pick(ctx, p, c); return; }
            if (triedColors && Pressed(l.Reset))
            {
                tryOn.ClearColors();
                Changed();
                return;
            }
            if (buying)
            {
                if (Pressed(triedColors ? l.Buy : l.Action) && canBuy) Buy(ctx);
            }
            else if (canWear && Pressed(l.Action) && tryOn.WearShown(ctx.Save))
            {
                Changed();
                Store(ctx);
            }
        }

        private void Changed()
        {
            AudioService.PlaySfx(SoundKeys.UiTab);
            stamp = int.MinValue;
        }

        private static void Store(VillageContext ctx)
        {
            ctx.Commit();
            OutfitSprites.NotifyChanged();
        }

        private void Pick(VillageContext ctx, int p, int c)
        {
            bool saved = tryOn.Pick(ctx.Save, (OutfitPart)p, c);
            Changed();
            if (saved) Store(ctx);
        }

        private void Buy(VillageContext ctx)
        {
            string bought = itemsText;
            int cost = tryOn.BuyAll(ctx.Save);
            if (cost == 0) return;
            AudioService.PlaySfx(SoundKeys.Coin);
            ctx.Toast(VillageText.Format("wardrobe.toast.bought", "새 옷을 입었어요: {0} (실타래 -{1})", bought, cost));
            stamp = int.MinValue;
            Store(ctx);
        }

        // ---------- 글 ----------

        private void Rebuild(SaveData save)
        {
            int now;
            unchecked
            {
                now = (((save.Threads * 31 + save.OwnedOutfits.Count) * 31 + save.OwnedOutfitSets.Count) * 31 + (int)tryOn.ShownSet(save)) * 31 + (int)OutfitSetRules.Worn(save);
                for (int p = 0; p < WardrobeRules.PartCount; p++) now = (now * 31 + tryOn.Shown(save, (OutfitPart)p)) * 31 + WardrobeRules.Worn(save, (OutfitPart)p);
                now = now * 2 + (Female ? 1 : 0);
            }
            if (now == stamp) return;
            stamp = now;
            shown = SetCount > 1 ? (int)tryOn.ShownSet(save) : 0;
            worn = SetCount > 1 ? (int)OutfitSetRules.Worn(save) : 0;
            title = VillageText.Get("wardrobe.title", "옷장");
            closeText = VillageText.Get("wardrobe.back", "오두막으로");
            listText = VillageText.Format("wardrobe.list", "의상 {0}벌", SetCount);
            threadsText = VillageText.Format("wardrobe.threads", "실타래 {0}", save.Threads);
            hintText = VillageText.Get("wardrobe.hint", "실타래는 수집 기록을 채우면 받아요");
            lookText = VillageText.Get("wardrobe.look", "게임 속 모습");
            colorsText = VillageText.Get("wardrobe.colors", "평상복 색");
            contentsText = VillageText.Get("wardrobe.contents", "한 벌에 든 것");
            fixedText = VillageText.Get("wardrobe.lock.title", "색이 정해진 의상이에요");
            wearText = VillageText.Get("wardrobe.wear", "이 옷 입기");
            wornText = VillageText.Get("wardrobe.worn", "지금 입고 있어요");
            resetText = VillageText.Get("wardrobe.reset", "원래 옷으로");
            wearingText = VillageText.Get("wardrobe.wearing", "입는 중");
            ownedText = VillageText.Get("wardrobe.owned", "가진 옷");
            colorPrice = WardrobeRules.Price.ToString();
            setPrice = OutfitSetRules.Price.ToString();
            colorAffordable = save.Threads >= WardrobeRules.Price;
            setAffordable = save.Threads >= OutfitSetRules.Price;
            aboutText = VillageText.Get(OutfitSetRules.AboutKey(shown), "");
            if (shown > 0)
                for (int i = 0; i < contents.Length; i++) contents[i] = VillageText.Get(OutfitSetRules.ItemKey(shown, Female, i), "");
            for (int i = 0; i < SetCount; i++)
            {
                setNames[i] = VillageText.Get(OutfitSetRules.NameKey(i), OutfitSetRules.NameKey(i));
                setOwned[i] = OutfitSetRules.IsOwned(save, i);
            }
            partNames[0] = VillageText.Get("wardrobe.part.hat", "모자");
            partNames[1] = VillageText.Get("wardrobe.part.scarf", "목도리");
            partNames[2] = VillageText.Get("wardrobe.part.shirt", "웃옷");
            for (int p = 0; p < WardrobeRules.PartCount; p++)
            {
                var part = (OutfitPart)p;
                shownColors[p] = tryOn.Shown(save, part);
                for (int c = 0; c < WardrobeRules.ColorsPerPart; c++)
                {
                    colorNames[p, c] = VillageText.Get(WardrobeRules.NameKey(part, c), WardrobeRules.NameKey(part, c));
                    owned[p, c] = WardrobeRules.IsOwned(save, part, c);
                    swatches[p, c] = Swatch(p, c);
                }
            }
            combo = OutfitSprites.Combo(shownColors[0], shownColors[1], shownColors[2]);

            int count = tryOn.Count(save), missing = tryOn.Short(save);
            buying = count > 0;
            canBuy = tryOn.CanBuy(save);
            canWear = !buying && tryOn.CanWear(save);
            triedColors = buying && shown == 0;
            shortOfThreads = buying && missing > 0;
            itemsText = buying ? Items(save) : "";
            buyText = VillageText.Format("wardrobe.buy", "실타래 {0}개로 사기", tryOn.Cost(save));
            // 무엇을 사는지 단추 바로 위에 적는다: 모르고 여러 색을 사지 않게.
            messageText = shortOfThreads ? VillageText.Format("wardrobe.msg.short", "실타래가 {0}개 모자라요", missing)
                : triedColors ? VillageText.Format("wardrobe.cart", "살 것: {0}", itemsText)
                : shown == 0 ? VillageText.Get("wardrobe.msg.color", "색을 누르면 게임 속 모습에 입혀 봐요") : "";
        }

        // "모자 남색 · 목도리 파랑". 고른 색이 바뀔 때만 만든다.
        private string Items(SaveData save)
        {
            if (tryOn.TrySet(save) > 0) return setNames[tryOn.TrySet(save)];
            string text = "";
            for (int p = 0; p < WardrobeRules.PartCount; p++)
            {
                int c = tryOn.Color(save, (OutfitPart)p);
                if (c >= 0) text += (text.Length > 0 ? " · " : "") + partNames[p] + " " + colorNames[p, c];
            }
            return text;
        }

        // 색 견본: 새 목동이면 실제로 입혀지는 색. 옛 픽셀 목동이면 팔레트의 가운데 색.
        private static Color Swatch(int part, int color)
        {
            Color32 c;
            if (OutfitTint.Enabled && NewArtRules.ShepherdEnabled && OutfitTintSprites.TargetColor(part, color, out c)) return c;
            var ramp = WardrobeRules.Ramps[part][color];
            return OutfitSprites.PaletteColor(ramp[ramp.Length / 2], out c) ? (Color)c : Color.gray;
        }
    }
}
