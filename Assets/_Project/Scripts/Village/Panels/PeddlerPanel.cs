// 역할: 장터 창. 떠돌이 상인이 온 날은 그날 물건 3개(재료 꾸러미 2, 알 1)를 팔고, 아닌 날은 다음에 오는 날을 알려 준다.
// 붙이는 곳: 없음 (일반 C# 클래스). VillageScreen이 장터 좌판 앞에서 E를 누르면 연다. 규칙은 PeddlerRules(엔진 없는 코드).
using BrambleSong.Audio;
using BrambleSong.Logic.Sound;
using BrambleSong.Logic;
using UnityEngine;

namespace BrambleSong.Village
{
    public sealed class PeddlerPanel : VillagePanel
    {
        private const int Count = PeddlerRules.OfferCount;
        private const float CardH = 48, ButtonW = 96;

        public PeddlerPanel(VillageContext ctx) : base(ctx) { }

        /// <summary>처음 열 때 한 번 뜨는 도움말(TutorialFlow).</summary>
        public override TutorialSignal HelpSignal { get { return TutorialSignal.PeddlerOpened; } }

        public override string Title { get { return VillageText.Get("village.peddler.name", "떠돌이 상인"); } }

        protected override string HeaderThumb { get { return here ? "village.stall.open" : "village.stall.empty"; } }

        public override void Open()
        {
            base.Open();
            stamp = int.MinValue;
            stallStamp = int.MinValue; // 언어를 바꾸고 다시 열어도 새 글이 나오게
            if (SceneEnabled) stall.Open(Ctx.Save);
            // 만난 날을 적어 장터 위 "상인이 왔어요" 이름표를 내린다(글은 창을 닫을 때 마을 화면이 다시 만든다).
            if (PeddlerRules.MarkVisited(Ctx.Save)) Ctx.Commit();
        }

        // ---------- 좌판 화면 ----------

        /// <summary>좌판 화면 스위치. 끄면 예전 글 창으로 돌아간다.</summary>
        public static readonly bool SceneEnabled = true;
        private readonly PeddlerStallView stall = new PeddlerStallView();
        private int stallStamp = int.MinValue; // 예전 창의 stamp와 따로 둔다: 창 높이를 잴 때 그쪽이 먼저 바뀐다

        public override bool FullScreen { get { return SceneEnabled; } }

        public override void OnClosed()
        {
            base.OnClosed();
            if (SceneEnabled) PictureCache.ReleaseAll(); // 큰 그림(숲, 상인)을 메모리에서 내린다
        }

        public override void Draw(Rect area, out bool closeRequested)
        {
            if (!SceneEnabled) { base.Draw(area, out closeRequested); return; }
            closeRequested = false;
            // 일시정지 메뉴가 위에 떠 있으면 그 메뉴의 빈 곳을 눌러도 뒤의 물건이 눌리지 않게 한다.
            var ui = BrambleSong.UI.UiRoot.Instance;
            if (ui != null && ui.Top != null && (Event.current.isMouse || Event.current.type == EventType.ScrollWheel)) return;
            int now = Stamp(Ctx.Save);
            if (now != stallStamp) { stallStamp = now; stall.Rebuild(Ctx.Save); }
            switch (stall.Draw())
            {
                case PeddlerAction.Buy: Buy(stall.Selected, stall.NameOf(stall.Selected)); break;
                case PeddlerAction.Leave: closeRequested = true; break;
            }
        }

        private static int Stamp(SaveData save)
        {
            unchecked { return ((VillageGui.Stamp(save) * 31 + save.PeddlerSold.Count) * 31 + save.PeddlerSoldDay) * 31 + save.Day; }
        }

        // 글은 저장 값이 바뀔 때만 다시 만든다(OnGUI는 한 프레임에 여러 번 불린다).
        private int stamp = int.MinValue;
        private bool here;
        private PeddlerOffer[] offers = new PeddlerOffer[0];
        private readonly string[] names = new string[Count], descs = new string[Count], prices = new string[Count], icons = new string[Count], reasons = new string[Count];
        private readonly bool[] sold = new bool[Count], canBuy = new bool[Count];
        private string awayText, soldText, helpText;

        private void Rebuild()
        {
            var save = Ctx.Save;
            int now = Stamp(save);
            if (now == stamp) return;
            stamp = now;
            here = PeddlerRules.IsHere(save.Day);
            awayText = VillageText.Format("village.peddler.away", "상인은 사흘마다 와요. 다음에는 {0}일째에 와요", PeddlerRules.NextVisit(save.Day));
            helpText = VillageText.Get("village.peddler.help", "오늘만 파는 물건이에요. 알은 다음 아침에 깨요");
            soldText = VillageText.Get("village.peddler.sold", "팔렸어요");
            if (!here) return;
            offers = PeddlerRules.Offers(save, save.Day);
            for (int i = 0; i < Count; i++)
            {
                var o = offers[i];
                if (o.Kind == PeddlerOfferKind.Egg)
                {
                    names[i] = VillageText.Format("village.peddler.egg", "{0}의 알", VillageText.MonsterName(o.SpeciesId));
                    descs[i] = VillageText.Get("village.peddler.egg_desc", "품으면 다음 아침에 깨어나 목장에서 살아요");
                    icons[i] = "monster." + o.SpeciesId + ".idle.0";
                }
                else
                {
                    names[i] = VillageText.Format("village.peddler.bundle", "{0} 꾸러미 ({1}개)", VillageText.MaterialName(o.Material), o.Amount);
                    descs[i] = VillageText.Get("village.peddler.bundle_desc", "창고에 바로 들어가요");
                    icons[i] = VillageGui.MaterialIcon(o.Material);
                }
                prices[i] = o.Price.ToString();
                sold[i] = PeddlerRules.IsSold(save, i);
                var check = PeddlerRules.Check(save, o, i);
                canBuy[i] = check == PeddlerBuyResult.Bought;
                reasons[i] = check == PeddlerBuyResult.RanchFull ? VillageText.BreedReason(BreedCheck.RanchFull)
                    : check == PeddlerBuyResult.NestsFull ? VillageText.BreedReason(BreedCheck.NestsFull)
                    : check == PeddlerBuyResult.NotEnoughCoins ? VillageText.UpgradeReason(UpgradeResult.NotEnoughCoins) : null;
            }
        }

        protected override float ContentHeight(float width)
        {
            Rebuild();
            float s = VillageGui.S;
            if (!here) return (4 + CardH + 4) * s;
            return (4 + 18 + Count * (CardH + 4)) * s;
        }

        protected override void DrawContent(Rect r)
        {
            Rebuild();
            float s = VillageGui.S;
            float y = r.y + 4 * s;
            if (!here)
            {
                var card = new Rect(r.x + 6 * s, y, r.width - 12 * s, CardH * s);
                VillageGui.Card(card);
                VillageGui.Label(new Rect(card.x + 10 * s, card.y, card.width - 20 * s, card.height), awayText, VillageGui.BodySize, TextAnchor.MiddleLeft, false, VillageGui.Dim);
                return;
            }
            VillageGui.Label(new Rect(r.x + 10 * s, y, r.width - 20 * s, 16 * s), helpText, VillageGui.BodySize, TextAnchor.MiddleLeft, false, VillageGui.Dim);
            y += 18 * s;
            for (int i = 0; i < Count; i++)
            {
                var card = new Rect(r.x + 6 * s, y, r.width - 12 * s, CardH * s);
                VillageGui.Card(card);
                var well = new Rect(card.x + 6 * s, card.y + 6 * s, 36 * s, 36 * s);
                VillageGui.Well(well);
                VillageGui.Icon(well, icons[i], 2);
                float tx = well.xMax + 10 * s;
                var btn = new Rect(card.xMax - (ButtonW + 8) * s, card.y + 13 * s, ButtonW * s, 22 * s);
                float tw = btn.x - tx - 8 * s;
                VillageGui.Label(new Rect(tx, card.y + 5 * s, tw, 18 * s), names[i], VillageGui.BodySize, TextAnchor.MiddleLeft, true);
                // 살 수 없는 이유(자리 없음, 멜 모자람)가 있으면 설명 자리에 주황 글로 보인다.
                if (reasons[i] != null && !sold[i])
                    VillageGui.Label(new Rect(tx, card.y + 25 * s, tw, 16 * s), reasons[i], VillageGui.BodySize, TextAnchor.MiddleLeft, false, VillageGui.Short);
                else
                    VillageGui.Label(new Rect(tx, card.y + 25 * s, tw, 16 * s), descs[i], VillageGui.BodySize, TextAnchor.MiddleLeft, false, VillageGui.Dim);
                if (sold[i])
                    VillageGui.Label(btn, soldText, VillageGui.BodySize, TextAnchor.MiddleCenter, false, VillageGui.Good);
                else if (VillageGui.Button(btn, prices[i], canBuy[i], false, VillageGui.CoinIcon))
                {
                    Buy(i, names[i]);
                    return;
                }
                y = card.yMax + 4 * s;
            }
        }

        private void Buy(int i, string name)
        {
            if (PeddlerRules.Buy(Ctx.Save, i) != PeddlerBuyResult.Bought) return;
            AudioService.PlaySfx(SoundKeys.Coin);
            Ctx.Toast(VillageText.Format("village.toast.bought", "{0}을(를) 샀어요", name));
            stamp = int.MinValue;
            // 알을 사면 목장 자리 수가 바뀐다(목장 창·이름표). 마을 그림은 그대로라 다시 놓지 않는다.
            Ctx.Commit();
        }
    }
}
