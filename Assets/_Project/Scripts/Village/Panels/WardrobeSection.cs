// 역할: 오두막 창의 "옷장" 탭. 왼쪽에 지금 내 모습(고른 색을 입혀 본 모습), 오른쪽에 모자·목도리·웃옷 색 칸, 아래에 사기 단추.
// 붙이는 곳: 없음 (일반 C# 클래스). CabinPanel이 탭 2에서 그린다.
// 왜: 수집 기록 보상(실타래)을 쓰는 곳. 색을 누르면 큰 그림에 먼저 입혀 보고(안 가진 색도), 가진 색은 바로 입는다.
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
        private const float RowH = 68;
        private const float ChipH = 48;
        private const float ButtonW = 160;
        private const float Gap = 4;
        private static readonly float[] SwatchShades = { 0.62f, 0.82f, 1f, 1.14f };
        // 옷장 큰 모습: 눈을 깜빡이는 사이와 감고 있는 시간(초)
        private const float BlinkEvery = 3.6f, BlinkFor = 0.14f;
        /// <summary>탭 내용 높이(논리 픽셀).</summary>
        public const float Height = 4 + TopH + 4 + 3 * RowH + 2 * Gap + 6 + 24 + 4;

        // 입혀 보는 색(부위별). -1이면 입은 색 그대로.
        private readonly int[] trying = { -1, -1, -1 };
        private OutfitPart? pickedPart; // 마지막으로 누른 안 가진 색의 부위(사기 단추가 살 것)

        // 글은 저장 값·고른 색이 바뀔 때만 다시 만든다(OnGUI는 한 프레임에 여러 번 불린다).
        private int stamp = int.MinValue;
        private string threadsText, hintText, buyText, messageText, captionText;
        private readonly string[] partNames = new string[WardrobeRules.PartCount];
        private readonly string[,] colorNames = new string[WardrobeRules.PartCount, WardrobeRules.ColorsPerPart];
        private readonly string[,] statusTexts = new string[WardrobeRules.PartCount, WardrobeRules.ColorsPerPart];
        private readonly bool[,] owned = new bool[WardrobeRules.PartCount, WardrobeRules.ColorsPerPart];
        private readonly Color32[,][] swatches = new Color32[WardrobeRules.PartCount, WardrobeRules.ColorsPerPart][];
        private bool canBuy;
        private string wearingText, ownedText, priceText;

        public void Open()
        {
            for (int i = 0; i < trying.Length; i++) trying[i] = -1;
            pickedPart = null;
            stamp = int.MinValue;
        }

        public void Close()
        {
            for (int i = 0; i < trying.Length; i++) trying[i] = -1;
            pickedPart = null;
            OutfitSprites.DropPreview();
            OutfitTintSprites.DropPortrait();
        }

        private int Shown(SaveData save, int part)
        {
            return trying[part] >= 0 ? trying[part] : WardrobeRules.Worn(save, (OutfitPart)part);
        }

        private void Rebuild(SaveData save)
        {
            int now;
            unchecked
            {
                now = save.Threads * 31 + save.OwnedOutfits.Count;
                for (int p = 0; p < WardrobeRules.PartCount; p++) now = (now * 31 + Shown(save, p)) * 31 + WardrobeRules.Worn(save, (OutfitPart)p);
                now = now * 31 + (pickedPart.HasValue ? (int)pickedPart.Value + 1 : 0);
            }
            if (now == stamp) return;
            stamp = now;
            threadsText = VillageText.Format("wardrobe.threads", "실타래 {0}", save.Threads);
            hintText = VillageText.Get("wardrobe.hint", "실타래는 수집 기록을 채우면 받아요");
            buyText = VillageText.Format("wardrobe.buy", "실타래 {0}개로 바꾸기", WardrobeRules.Price);
            wearingText = VillageText.Get("wardrobe.wearing", "입는 중");
            ownedText = VillageText.Get("wardrobe.owned", "가짐");
            priceText = WardrobeRules.Price.ToString();
            partNames[0] = VillageText.Get("wardrobe.part.hat", "모자");
            partNames[1] = VillageText.Get("wardrobe.part.scarf", "목도리");
            partNames[2] = VillageText.Get("wardrobe.part.shirt", "웃옷");
            for (int p = 0; p < WardrobeRules.PartCount; p++)
                for (int c = 0; c < WardrobeRules.ColorsPerPart; c++)
                {
                    var part = (OutfitPart)p;
                    colorNames[p, c] = VillageText.Get(WardrobeRules.NameKey(part, c), WardrobeRules.NameKey(part, c));
                    owned[p, c] = WardrobeRules.IsOwned(save, part, c);
                    statusTexts[p, c] = WardrobeRules.Worn(save, part) == c ? wearingText : owned[p, c] ? ownedText : priceText;
                    if (swatches[p, c] == null)
                    {
                        swatches[p, c] = Swatch(p, c);
                    }
                }
            canBuy = pickedPart.HasValue && WardrobeRules.CanBuy(save, pickedPart.Value, trying[(int)pickedPart.Value]);
            if (!pickedPart.HasValue) messageText = VillageText.Get("wardrobe.msg.pick", "색을 누르면 입혀 봐요. 가진 색은 바로 입어요");
            else if (canBuy) messageText = VillageText.Get("wardrobe.msg.try", "입혀 봤어요. 마음에 들면 바꿔요");
            else messageText = VillageText.Get("wardrobe.msg.short", "실타래가 모자라요. 수집 기록에서 받아요");
            bool previewing = false;
            for (int p = 0; p < WardrobeRules.PartCount; p++) previewing |= trying[p] >= 0 && trying[p] != WardrobeRules.Worn(save, (OutfitPart)p);
            captionText = previewing ? VillageText.Get("wardrobe.caption.try", "입혀 보는 중") : VillageText.Get("wardrobe.caption.now", "지금 내 모습");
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
            float bodyH = 3 * RowH + 2 * Gap;
            var portrait = new Rect(x0, y, PortraitW * s, bodyH * s);
            VillageGui.Card(portrait);
            var art = new Rect(portrait.x + 8 * s, portrait.y + 8 * s, portrait.width - 16 * s, portrait.height - 34 * s);
            VillageGui.Well(art);
            var figure = new Rect(art.x + 4 * s, art.y + 4 * s, art.width - 8 * s, art.height - 8 * s);
            var big = OutfitTintSprites.Portrait(ShepherdArt.Base == ShepherdLookRules.FemaleBase, Shown(save, 0), Shown(save, 1), Shown(save, 2));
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
                    if (DrawChip(chip, save, p, c)) Pick(ctx, p, c);
                }
            }
            y += (bodyH + 6) * s;

            // 아래 줄: 안내 + 사기 단추
            var btn = new Rect(x0 + w - ButtonW * s, y, ButtonW * s, 24 * s);
            VillageGui.Label(new Rect(x0 + 2 * s, y, btn.x - x0 - 10 * s, 24 * s), messageText, VillageGui.BodySize, TextAnchor.MiddleLeft, false, pickedPart.HasValue && !canBuy ? VillageGui.Short : VillageGui.Dim);
            if (pickedPart.HasValue && VillageGui.Button(btn, buyText, canBuy, false, VillageGui.ThreadIcon)) Buy(ctx);
        }

        private bool DrawChip(Rect chip, SaveData save, int p, int c)
        {
            float s = VillageGui.S;
            bool shown = Shown(save, p) == c;
            VillageGui.Card(chip, shown);
            if (Event.current.type == EventType.Repaint)
            {
                // 색 견본: 팔레트 단계(어두운 → 밝은)를 가로로 이어 그린다
                var sw = swatches[p, c];
                var box = new Rect(chip.x + 6 * s, chip.y + 4 * s, chip.width - 12 * s, 10 * s);
                float step = box.width / sw.Length;
                for (int k = 0; k < sw.Length; k++) Hud.Fill(new Rect(box.x + Mathf.Round(k * step), box.y, Mathf.Round((k + 1) * step) - Mathf.Round(k * step), box.height), sw[k]);
                VillageGui.Outline(box, UiSkin.Outline);
            }
            VillageGui.Label(new Rect(chip.x + 2 * s, chip.y + 15 * s, chip.width - 4 * s, 16 * s), colorNames[p, c], VillageGui.BodySize, TextAnchor.MiddleCenter, shown);
            var status = new Rect(chip.x + 2 * s, chip.y + 30 * s, chip.width - 4 * s, 16 * s);
            if (owned[p, c])
                VillageGui.Label(status, statusTexts[p, c], VillageGui.BodySize, TextAnchor.MiddleCenter, false, WardrobeRules.Worn(save, (OutfitPart)p) == c ? VillageGui.Good : VillageGui.Dim);
            else
            {
                // 값: 실타래 아이콘 + 숫자를 가운데에
                float tw = 14 * s + VillageGui.TextWidth(priceText);
                VillageGui.Chip(Mathf.Round(chip.center.x - tw / 2), status, VillageGui.ThreadIcon, priceText, save.Threads >= WardrobeRules.Price);
            }
            return GUI.Button(chip, GUIContent.none, GUIStyle.none);
        }

        private void Pick(VillageContext ctx, int p, int c)
        {
            var save = ctx.Save;
            var part = (OutfitPart)p;
            AudioService.PlaySfx(SoundKeys.UiTab);
            if (WardrobeRules.IsOwned(save, part, c))
            {
                // 가진 색은 바로 입는다
                trying[p] = -1;
                if (pickedPart == part) pickedPart = null;
                if (WardrobeRules.Worn(save, part) != c && WardrobeRules.Wear(save, part, c))
                {
                    ctx.Commit();
                    OutfitSprites.NotifyChanged();
                }
            }
            else
            {
                // 안 가진 색은 큰 그림에 먼저 입혀 본다. 다른 부위에서 입혀 보던 안 가진 색은 거둔다(사기 단추는 하나라 헷갈리지 않게).
                for (int i = 0; i < trying.Length; i++) if (i != p) trying[i] = -1;
                trying[p] = c;
                pickedPart = part;
            }
            stamp = int.MinValue;
        }

        private void Buy(VillageContext ctx)
        {
            if (!pickedPart.HasValue) return;
            var part = pickedPart.Value;
            int c = trying[(int)part];
            if (!WardrobeRules.Buy(ctx.Save, part, c)) return;
            AudioService.PlaySfx(SoundKeys.Coin);
            ctx.Toast(VillageText.Format("wardrobe.toast.bought", "새 색을 입었어요: {0} (실타래 -{1})", colorNames[(int)part, c], WardrobeRules.Price));
            trying[(int)part] = -1;
            pickedPart = null;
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
