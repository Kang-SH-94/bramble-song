// 역할: 오두막 창의 "옷장" 탭. 왼쪽에 지금 내 모습(고른 색을 입혀 본 모습), 오른쪽에 모자·목도리·웃옷 색 칸과 의상 칸, 아래에 살 것 목록과 사기 단추.
// 붙이는 곳: 없음 (일반 C# 클래스). CabinPanel이 탭 2에서 그린다.
// 왜: 수집 기록 보상(실타래)을 쓰는 곳. 안 가진 색은 부위마다 입어 볼 수 있고(WardrobeTryOn) 모두 한 번에 산다. 가진 색은 바로 입는다.
// 참고: 동물의 숲 옷 가게(입어 보기 → 사기), 스타듀 밸리 옷장(부위별 고르기).
using BrambleSong.Art;
using BrambleSong.Audio;
using BrambleSong.Logic;
using BrambleSong.Logic.Sound;
using UnityEngine;

namespace BrambleSong.Village
{
    public sealed class WardrobeSection
    {
        // 논리 픽셀 배치(내용 칸 너비 592 기준). 글 칸 너비는 tools/fonts/check_text_widths.py 표와 맞춘다.
        private const float TopH = 22;
        // 남녀 목동 대기 그림 키. 매 프레임 문자열을 합치지 않게 목동 그림이 바뀔 때만 만든다 (작업 규칙 1번).
        private string idleBase, idleKey0, idleKey1;
        private const float PortraitW = 176;
        // 의상 줄까지 네 줄이 화면 높이 540 안에 굴림 없이 들어가는 크기다. 늘리면 사기 단추가 창 아래로 숨는다(OutfitSetTests가 본다).
        private const float RowH = WardrobeRules.RowHeight;
        private const float ChipH = RowH - 20;
        private const float SetRowH = OutfitSetRules.RowHeight;
        private const float SetStatusW = 62;
        private const float ButtonW = 160, ResetW = 96;
        private const float Gap = 3;
        private const float CartH = 18;
        // 의상을 고른 동안 색 칸 위에 뜨는 안내 칸과, 색 칸을 흐리게 덮는 종이색
        private const float LockW = 320, LockH = 50;
        private static readonly Color LockVeil = new Color(VillageGui.Paper.r, VillageGui.Paper.g, VillageGui.Paper.b, 0.66f);
        private static readonly float[] SwatchShades = { 0.62f, 0.82f, 1f, 1.14f };
        // 옷장 큰 모습: 눈을 깜빡이는 사이와 감고 있는 시간(초)
        private const float BlinkEvery = 3.6f, BlinkFor = 0.14f;
        /// <summary>탭 내용 높이(논리 픽셀).</summary>
        public static float Height { get { return 4 + TopH + 4 + BodyH + 6 + CartH + 4 + 24 + 4; } }
        // 의상 세트는 새 목동 그림에만 있다. 끄면 줄이 사라지고 창도 그만큼 줄어든다.
        private static bool SetsShown { get { return OutfitSetRules.Enabled && NewArtRules.ShepherdEnabled; } }
        private static float BodyH { get { return WardrobeRules.PartCount * RowH + (WardrobeRules.PartCount - 1) * Gap + (SetsShown ? SetRowH + Gap : 0); } }
        // 의상 견본 색(평상복: 모자·목도리·웃옷 색, 별빛 무대: 흰 옷·금 테·연보라·남색 안감). 그림에서 뽑은 색이라 화면 색 표가 아니라 여기 둔다.
        private static readonly Color32[][] SetSwatches =
        {
            new[] { new Color32(222, 184, 112, 255), new Color32(184, 72, 58, 255), new Color32(122, 134, 74, 255) },
            new[] { new Color32(250, 246, 236, 255), new Color32(214, 170, 74, 255), new Color32(166, 148, 206, 255), new Color32(48, 50, 88, 255) },
        };

        private readonly WardrobeTryOn tryOn = new WardrobeTryOn();

        // 글은 저장 값·고른 색이 바뀔 때만 다시 만든다(OnGUI는 한 프레임에 여러 번 불린다).
        private int stamp = int.MinValue;
        private string threadsText, hintText, buyText, resetText, cartText, itemsText, messageText, captionText;
        private readonly string[] partNames = new string[WardrobeRules.PartCount];
        private readonly string[,] colorNames = new string[WardrobeRules.PartCount, WardrobeRules.ColorsPerPart];
        private readonly string[,] statusTexts = new string[WardrobeRules.PartCount, WardrobeRules.ColorsPerPart];
        private readonly bool[,] owned = new bool[WardrobeRules.PartCount, WardrobeRules.ColorsPerPart];
        private readonly Color32[,][] swatches = new Color32[WardrobeRules.PartCount, WardrobeRules.ColorsPerPart][];
        private readonly string[] setNames = new string[OutfitSetRules.Count];
        private readonly string[] setStatus = new string[OutfitSetRules.Count];
        private readonly bool[] setOwned = new bool[OutfitSetRules.Count];
        private OutfitSet shownSet, wornSet;
        private bool colorsLocked;
        private string lockTitle, lockHint;
        private string setTitle, setPriceText;
        private bool canBuy, hasCart;
        private string wearingText, ownedText, priceText;

        public void Open()
        {
            tryOn.Clear();
            stamp = int.MinValue;
        }

        public void Close()
        {
            tryOn.Clear();
            OutfitSprites.DropPreview();
            OutfitTintSprites.DropPortrait();
        }

        private int Shown(SaveData save, int part)
        {
            return tryOn.Shown(save, (OutfitPart)part);
        }

        private void Rebuild(SaveData save)
        {
            int now;
            unchecked
            {
                now = ((save.Threads * 31 + save.OwnedOutfits.Count) * 31 + save.OwnedOutfitSets.Count) * 31 + (int)tryOn.ShownSet(save) * OutfitSetRules.Count + (int)OutfitSetRules.Worn(save);
                for (int p = 0; p < WardrobeRules.PartCount; p++) now = (now * 31 + Shown(save, p)) * 31 + WardrobeRules.Worn(save, (OutfitPart)p);
            }
            if (now == stamp) return;
            stamp = now;
            shownSet = tryOn.ShownSet(save);
            wornSet = OutfitSetRules.Worn(save);
            colorsLocked = tryOn.ColorsLocked(save);
            lockTitle = VillageText.Get("wardrobe.lock.title", "색이 정해진 의상이에요");
            lockHint = VillageText.Get("wardrobe.lock.hint", "아래에서 평상복을 고르면 색을 바꿀 수 있어요");
            threadsText = VillageText.Format("wardrobe.threads", "실타래 {0}", save.Threads);
            hintText = VillageText.Get("wardrobe.hint", "실타래는 수집 기록을 채우면 받아요");
            buyText = VillageText.Format("wardrobe.buy", "실타래 {0}개로 사기", tryOn.Cost(save));
            resetText = VillageText.Get("wardrobe.reset", "원래 옷으로");
            wearingText = VillageText.Get("wardrobe.wearing", "입는 중");
            ownedText = VillageText.Get("wardrobe.owned", "가짐");
            priceText = WardrobeRules.Price.ToString();
            setTitle = VillageText.Get("wardrobe.part.set", "의상 (머리까지 한 벌)");
            setPriceText = OutfitSetRules.Price.ToString();
            for (int i = 0; i < OutfitSetRules.Count; i++)
            {
                setNames[i] = VillageText.Get(OutfitSetRules.NameKey(i), OutfitSetRules.NameKey(i));
                setOwned[i] = OutfitSetRules.IsOwned(save, i);
                setStatus[i] = (int)wornSet == i ? wearingText : setOwned[i] ? ownedText : setPriceText;
            }
            partNames[0] = VillageText.Get("wardrobe.part.hat", "모자");
            partNames[1] = VillageText.Get("wardrobe.part.scarf", "목도리");
            partNames[2] = VillageText.Get("wardrobe.part.shirt", "웃옷");
            for (int p = 0; p < WardrobeRules.PartCount; p++)
                for (int c = 0; c < WardrobeRules.ColorsPerPart; c++)
                {
                    var part = (OutfitPart)p;
                    colorNames[p, c] = VillageText.Get(WardrobeRules.NameKey(part, c), WardrobeRules.NameKey(part, c));
                    owned[p, c] = WardrobeRules.IsOwned(save, part, c);
                    statusTexts[p, c] = WornColor(save, p, c) ? wearingText : owned[p, c] ? ownedText : priceText;
                    if (swatches[p, c] == null)
                    {
                        swatches[p, c] = Swatch(p, c);
                    }
                }
            hasCart = tryOn.Count(save) > 0;
            canBuy = tryOn.CanBuy(save);
            itemsText = Items(save);
            // 살 것 목록은 사기 단추 바로 위에 둔다: 무엇을 사는지 모르고 여러 벌을 사지 않게.
            cartText = hasCart ? VillageText.Format("wardrobe.cart", "살 것: {0}", itemsText) : colorsLocked ? ""
                : VillageText.Get("wardrobe.msg.pick", "색이나 의상을 누르면 입혀 봐요. 가진 것은 바로 입어요");
            messageText = !hasCart ? "" : canBuy ? VillageText.Get("wardrobe.msg.try", "입어 본 것을 다시 누르면 벗어요")
                : VillageText.Format("wardrobe.msg.short", "실타래가 {0}개 모자라요", tryOn.Short(save));
            captionText = hasCart ? VillageText.Get("wardrobe.caption.try", "입혀 보는 중") : VillageText.Get("wardrobe.caption.now", "지금 내 모습");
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

        // 색 견본(어두운 → 밝은). 새 목동이면 실제로 입혀지는 색을 보여 준다: 옛 픽셀 색 사다리를 그대로 두면 견본과 옷 색이 달라 보인다.
        private static Color32[] Swatch(int part, int color)
        {
            Color32 worn;
            if (OutfitTint.Enabled && NewArtRules.ShepherdEnabled && OutfitTintSprites.TargetColor(part, color, out worn))
            {
                var shades = new Color32[SwatchShades.Length];
                for (int k = 0; k < shades.Length; k++)
                {
                    byte r = worn.r, g = worn.g, b = worn.b;
                    shades[k] = new Color32((byte)Mathf.Min(255, r * SwatchShades[k]), (byte)Mathf.Min(255, g * SwatchShades[k]), (byte)Mathf.Min(255, b * SwatchShades[k]), 255);
                }
                return shades;
            }
            var ramp = WardrobeRules.Ramps[part][color];
            var sw = new Color32[ramp.Length];
            for (int k = 0; k < ramp.Length; k++) if (!OutfitSprites.PaletteColor(ramp[k], out sw[k])) sw[k] = new Color32(128, 128, 128, 255);
            return sw;
        }

        public void Draw(Rect r, VillageContext ctx)
        {
            var save = ctx.Save;
            Rebuild(save);
            float s = VillageGui.S;
            float x0 = r.x + 6 * s, y = r.y + 4 * s, w = r.width - 12 * s;

            // 위 줄: 가진 실타래 + 어디서 받는지
            float cx = VillageGui.ChipBox(x0, y, TopH * s, VillageGui.ThreadIcon, threadsText);
            VillageGui.Label(new Rect(cx + 6 * s, y, x0 + w - cx - 6 * s, TopH * s), hintText, VillageGui.BodySize, TextAnchor.MiddleLeft, false, VillageGui.Dim);
            y += (TopH + 4) * s;

            // 왼쪽: 큰 모습(입혀 보는 색). 새 목동은 가끔 눈을 깜빡이고, 옛 픽셀 목동은 대기 2장을 번갈아 숨 쉬게 한다.
            float bodyH = BodyH;
            var portrait = new Rect(x0, y, PortraitW * s, bodyH * s);
            VillageGui.Card(portrait);
            var art = new Rect(portrait.x + 8 * s, portrait.y + 8 * s, portrait.width - 16 * s, portrait.height - 34 * s);
            VillageGui.Well(art);
            var figure = new Rect(art.x + 4 * s, art.y + 4 * s, art.width - 8 * s, art.height - 8 * s);
            var big = OutfitTintSprites.Portrait(ShepherdArt.Base == ShepherdLookRules.FemaleBase, Shown(save, 0), Shown(save, 1), Shown(save, 2), shownSet);
            if (big != null) DrawPortrait(figure, big);
            else
            {
                string key = IdleKey((int)(Time.unscaledTime * 2f) % 2);
                var sp = OutfitSprites.Preview(key, Shown(save, 0), Shown(save, 1), Shown(save, 2)) ?? SpriteRegistry.Get(key);
                VillageGui.IconSprite(figure, sp, 8);
            }
            VillageGui.Label(new Rect(portrait.x + 8 * s, portrait.yMax - 24 * s, portrait.width - 16 * s, 18 * s), captionText, VillageGui.BodySize, TextAnchor.MiddleCenter, true, VillageGui.Gold);

            // 오른쪽: 부위마다 한 칸(이름 + 색 칸 다섯)
            float rx = portrait.xMax + 8 * s, rw = x0 + w - rx;
            float chipW = Mathf.Floor((rw - 8 * s - (WardrobeRules.ColorsPerPart - 1) * Gap * s) / WardrobeRules.ColorsPerPart);
            for (int p = 0; p < WardrobeRules.PartCount; p++)
            {
                var sec = new Rect(rx, y + p * (RowH + Gap) * s, rw, RowH * s);
                VillageGui.Card(sec);
                VillageGui.Label(new Rect(sec.x + 8 * s, sec.y + 2 * s, sec.width - 16 * s, 16 * s), partNames[p], VillageGui.BodySize, TextAnchor.MiddleLeft, true, VillageGui.Gold);
                for (int c = 0; c < WardrobeRules.ColorsPerPart; c++)
                {
                    var chip = new Rect(sec.x + 4 * s + c * (chipW + Gap * s), sec.y + 18 * s, chipW, ChipH * s);
                    DrawChip(chip, save, p, c);
                    if (!colorsLocked && GUI.Button(chip, GUIContent.none, GUIStyle.none)) Pick(ctx, p, c);
                }
            }
            if (colorsLocked) DrawLock(new Rect(rx, y, rw, (WardrobeRules.PartCount * (RowH + Gap) - Gap) * s));
            if (SetsShown)
            {
                // 의상은 이름이 길고 수가 적어 넓은 칸에 이름과 상태를 한 줄로 적는다
                var sec = new Rect(rx, y + WardrobeRules.PartCount * (RowH + Gap) * s, rw, SetRowH * s);
                float setW = Mathf.Floor((rw - 8 * s - (OutfitSetRules.Count - 1) * Gap * s) / OutfitSetRules.Count);
                VillageGui.Card(sec);
                VillageGui.Label(new Rect(sec.x + 8 * s, sec.y + 2 * s, sec.width - 16 * s, 16 * s), setTitle, VillageGui.BodySize, TextAnchor.MiddleLeft, true, VillageGui.Gold);
                for (int i = 0; i < OutfitSetRules.Count; i++)
                {
                    var chip = new Rect(sec.x + 4 * s + i * (setW + Gap * s), sec.y + 18 * s, setW, (SetRowH - 20) * s);
                    if (DrawSetChip(chip, i, save.Threads >= OutfitSetRules.Price)) PickSet(ctx, i);
                }
            }
            y += (bodyH + 6) * s;

            // 아래: 살 것 목록(없으면 안내), 그 밑에 모자란 실타래·되돌리기·사기
            VillageGui.Label(new Rect(x0 + 2 * s, y, w - 4 * s, CartH * s), cartText, VillageGui.BodySize, TextAnchor.MiddleLeft, hasCart, hasCart ? VillageGui.Ink : VillageGui.Dim);
            y += (CartH + 4) * s;
            if (!hasCart) return;
            var btn = new Rect(x0 + w - ButtonW * s, y, ButtonW * s, 24 * s);
            var reset = new Rect(btn.x - (ResetW + 6) * s, y, ResetW * s, 24 * s);
            VillageGui.Label(new Rect(x0 + 2 * s, y, reset.x - x0 - 10 * s, 24 * s), messageText, VillageGui.BodySize, TextAnchor.MiddleLeft, false, canBuy ? VillageGui.Dim : VillageGui.Short);
            if (VillageGui.Button(reset, resetText))
            {
                AudioService.PlaySfx(SoundKeys.UiTab);
                tryOn.Clear();
                stamp = int.MinValue;
            }
            else if (VillageGui.Button(btn, buyText, canBuy, false, VillageGui.ThreadIcon)) Buy(ctx);
        }

        // 의상 세트를 입으면 색은 보이지 않으니 "입는 중"도 의상 칸에만 붙인다.
        private bool WornColor(SaveData save, int p, int c)
        {
            return wornSet == OutfitSet.None && WardrobeRules.Worn(save, (OutfitPart)p) == c;
        }

        private void DrawChip(Rect chip, SaveData save, int p, int c)
        {
            float s = VillageGui.S;
            bool shown = shownSet == OutfitSet.None && Shown(save, p) == c;
            VillageGui.Card(chip, shown);
            DrawSwatch(chip, swatches[p, c]);
            VillageGui.Label(new Rect(chip.x + 2 * s, chip.y + 14 * s, chip.width - 4 * s, 16 * s), colorNames[p, c], VillageGui.BodySize, TextAnchor.MiddleCenter, shown);
            var status = new Rect(chip.x + 2 * s, chip.y + 29 * s, chip.width - 4 * s, 16 * s);
            DrawStatus(status, statusTexts[p, c], owned[p, c], WornColor(save, p, c), save.Threads >= WardrobeRules.Price);
        }

        // 의상을 고른 동안 색 칸을 흐리게 덮고 까닭을 적는다: 눌러도 아무 일이 없으면 고장처럼 보인다.
        private void DrawLock(Rect area)
        {
            float s = VillageGui.S;
            Hud.Fill(area, LockVeil);
            var note = new Rect(Mathf.Round(area.center.x - LockW * s / 2f), Mathf.Round(area.center.y - LockH * s / 2f), LockW * s, LockH * s);
            VillageGui.Card(note);
            VillageGui.Label(new Rect(note.x + 8 * s, note.y + 6 * s, note.width - 16 * s, 18 * s), lockTitle, VillageGui.BodySize, TextAnchor.MiddleCenter, true);
            VillageGui.Label(new Rect(note.x + 8 * s, note.y + 26 * s, note.width - 16 * s, 18 * s), lockHint, VillageGui.BodySize, TextAnchor.MiddleCenter, false, VillageGui.Dim);
        }

        private bool DrawSetChip(Rect chip, int i, bool enough)
        {
            float s = VillageGui.S;
            bool shown = (int)shownSet == i;
            VillageGui.Card(chip, shown);
            DrawSwatch(chip, SetSwatches[i]);
            float y = chip.y + 14 * s;
            VillageGui.Label(new Rect(chip.x + 6 * s, y, chip.width - (SetStatusW + 12) * s, 16 * s), setNames[i], VillageGui.BodySize, TextAnchor.MiddleLeft, shown);
            DrawStatus(new Rect(chip.xMax - (SetStatusW + 4) * s, y, SetStatusW * s, 16 * s), setStatus[i], setOwned[i], (int)wornSet == i, enough);
            return GUI.Button(chip, GUIContent.none, GUIStyle.none);
        }

        private static void DrawSwatch(Rect chip, Color32[] sw)
        {
            float s = VillageGui.S;
            if (Event.current.type == EventType.Repaint)
            {
                // 색 견본: 팔레트 단계(어두운 → 밝은)를 가로로 이어 그린다
                var box = new Rect(chip.x + 6 * s, chip.y + 4 * s, chip.width - 12 * s, 10 * s);
                float step = box.width / sw.Length;
                for (int k = 0; k < sw.Length; k++) Hud.Fill(new Rect(box.x + Mathf.Round(k * step), box.y, Mathf.Round((k + 1) * step) - Mathf.Round(k * step), box.height), sw[k]);
                VillageGui.Outline(box, UiSkin.Outline);
            }
        }

        private static void DrawStatus(Rect status, string statusText, bool has, bool worn, bool enough)
        {
            float s = VillageGui.S;
            if (has)
                VillageGui.Label(status, statusText, VillageGui.BodySize, TextAnchor.MiddleCenter, false, worn ? VillageGui.Good : VillageGui.Dim);
            else
            {
                // 값: 실타래 아이콘 + 숫자를 가운데에
                float tw = 14 * s + VillageGui.TextWidth(statusText);
                VillageGui.Chip(Mathf.Round(status.center.x - tw / 2), status, VillageGui.ThreadIcon, statusText, enough);
            }
        }

        private void Pick(VillageContext ctx, int p, int c)
        {
            AudioService.PlaySfx(SoundKeys.UiTab);
            if (tryOn.Pick(ctx.Save, (OutfitPart)p, c))
            {
                ctx.Commit();
                OutfitSprites.NotifyChanged();
            }
            stamp = int.MinValue;
        }

        private void PickSet(VillageContext ctx, int set)
        {
            AudioService.PlaySfx(SoundKeys.UiTab);
            if (tryOn.PickSet(ctx.Save, set))
            {
                ctx.Commit();
                OutfitSprites.NotifyChanged();
            }
            stamp = int.MinValue;
        }

        private void Buy(VillageContext ctx)
        {
            string bought = itemsText;
            int cost = tryOn.BuyAll(ctx.Save);
            if (cost == 0) return;
            AudioService.PlaySfx(SoundKeys.Coin);
            ctx.Toast(VillageText.Format("wardrobe.toast.bought", "새 옷을 입었어요: {0} (실타래 -{1})", bought, cost));
            stamp = int.MinValue;
            ctx.Commit();
            OutfitSprites.NotifyChanged();
        }

        private static void DrawPortrait(Rect box, Texture2D tex)
        {
            if (Event.current.type != EventType.Repaint) return;
            float w = tex.width / (float)OutfitTintSprites.PortraitFrames;
            float k = Mathf.Min(box.width / w, box.height / tex.height);
            var dst = new Rect(Mathf.Round(box.center.x - w * k / 2f), Mathf.Round(box.yMax - tex.height * k), Mathf.Round(w * k), Mathf.Round(tex.height * k));
            int frame = Time.unscaledTime % BlinkEvery < BlinkFor ? 1 : 0;
            GUI.DrawTextureWithTexCoords(dst, tex, new Rect(frame / (float)OutfitTintSprites.PortraitFrames, 0f, 1f / OutfitTintSprites.PortraitFrames, 1f));
        }

        private string IdleKey(int frame)
        {
            string look = ShepherdArt.Base;
            if (look != idleBase) { idleBase = look; idleKey0 = look + ".idle.0"; idleKey1 = look + ".idle.1"; }
            return frame == 0 ? idleKey0 : idleKey1;
        }
    }
}
