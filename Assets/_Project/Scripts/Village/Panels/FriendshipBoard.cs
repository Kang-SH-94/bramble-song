// 역할: 의뢰 게시판 안의 이웃 친밀도 그리기. "이웃 친밀도" 탭(이웃마다 하트 줄·다음 선물·다음 이야기)과
//       의뢰를 건넨 뒤 목록 위에 뜨는 감사 띠(친밀도 +1, 하트가 하나 차오름, 받은 선물)를 맡는다.
// 붙이는 곳: 없음 (일반 C# 클래스). RequestPanel이 하나 들고 부른다. 규칙은 FriendshipRules·NeighborRules(엔진 없는 코드).
// 왜: "♥2"처럼 숫자만 있으면 무엇인지, 오르면 무엇이 좋은지 알 수 없다. 이름("친밀도")과 다음 선물을 같이 보여 준다.
using BrambleSong.Logic;
using UnityEngine;

namespace BrambleSong.Village
{
    public sealed class FriendshipBoard
    {
        public const float ThanksH = 58;
        private const float CardH = 60, IntroH = 20, HeartStep = 15, GroupGap = 20;
        /// <summary>새 하트가 커졌다 자리 잡는 시간(초).</summary>
        private const float PopSeconds = 0.5f;

        // 글은 저장 값이 바뀔 때만 다시 만든다(OnGUI는 한 프레임에 여러 번 불린다).
        private readonly string[] names = new string[NeighborRules.Count], values = new string[NeighborRules.Count];
        private readonly string[] giftTexts = new string[NeighborRules.Count], storyTexts = new string[NeighborRules.Count];
        private readonly string[] giftMats = new string[NeighborRules.Count], giftMatIcons = new string[NeighborRules.Count], giftCoins = new string[NeighborRules.Count];
        private readonly bool[] storyReady = new bool[NeighborRules.Count];
        private readonly int[] hearts = new int[NeighborRules.Count];
        private static readonly string[] FaceKeys = { "neighbor.bori.idle.0", "neighbor.miru.idle.0", "neighbor.daon.idle.0", "neighbor.soso.idle.0" };
        private string introText;

        // 감사 띠
        private int thanksOf = -1;
        private bool thanksGrew;
        private float thanksAt;
        private string thanksText, thanksUp, thanksGiftText, thanksMat, thanksMatIcon, thanksCoins;

        public bool HasThanks { get { return thanksOf >= 0; } }

        /// <summary>창을 새로 열 때 지난 감사 띠를 지운다.</summary>
        public void Clear() { thanksOf = -1; }

        public void Rebuild(SaveData save)
        {
            introText = VillageText.Get("village.friend.intro", "의뢰를 끝내면 부탁한 이웃과 친밀도가 올라요. 친해지면 선물을 주고 이야기를 들려줘요");
            for (int i = 0; i < NeighborRules.Count; i++)
            {
                var id = (NeighborId)i;
                hearts[i] = FriendshipRules.Hearts(save, id);
                names[i] = NeighborText.Name(id);
                values[i] = VillageText.Format("village.friend.value", "친밀도 {0}/{1}", hearts[i], FriendshipRules.MaxHearts);
                FriendGift gift;
                int left = FriendshipRules.LeftToGift(save, id, out gift);
                giftTexts[i] = left > 0
                    ? VillageText.Format("village.friend.next_gift", "의뢰 {0}개 더 하면 선물", left)
                    : VillageText.Get("village.friend.gift_all", "선물을 모두 받았어요");
                GiftTexts(gift, out giftMats[i], out giftMatIcons[i], out giftCoins[i]);
                storyReady[i] = NeighborRules.NextStory(save, id) >= 0;
                int toStory = NeighborRules.LeftToStory(save, id);
                storyTexts[i] = storyReady[i] ? VillageText.Get("village.friend.story_ready", "새 이야기가 있어요. 말을 걸어 보세요")
                    : toStory > 0 ? VillageText.Format("village.friend.story_next", "의뢰 {0}개 더 하면 새 이야기", toStory)
                    : VillageText.Get("village.friend.story_all", "이야기를 모두 들었어요");
            }
        }

        private static void GiftTexts(FriendGift gift, out string mat, out string matIcon, out string coins)
        {
            mat = gift.Amount > 0 ? VillageText.MaterialName(gift.Material) + " " + gift.Amount : null;
            matIcon = gift.Amount > 0 ? VillageGui.MaterialIcon(gift.Material) : null;
            coins = gift.Coins > 0 ? gift.Coins.ToString() : null;
        }

        /// <summary>의뢰를 건넨 직후 부른다. grew = 이번에 친밀도가 올랐는지, tier &gt; 0 = 선물도 받음.</summary>
        public void Thank(SaveData save, NeighborId id, bool grew, int tier, FriendGift gift)
        {
            if ((int)id < 0 || (int)id >= NeighborRules.Count) return; // 옛 저장의 모르는 의뢰인
            thanksOf = (int)id;
            thanksGrew = grew;
            thanksAt = Time.unscaledTime;
            thanksText = VillageText.Format("village.friend.thanks", "{0}: 고마워요!", NeighborText.Name(id));
            thanksUp = VillageText.Format("village.friend.up", "친밀도 +{0}", FriendshipRules.HeartsPerRequest);
            thanksGiftText = tier > 0 ? VillageText.Get("village.friend.got_gift", "선물을 받았어요") : null;
            GiftTexts(tier > 0 ? gift : default(FriendGift), out thanksMat, out thanksMatIcon, out thanksCoins);
        }

        public float Height(float width)
        {
            return (4 + IntroH + NeighborRules.Count * (CardH + 4)) * VillageGui.S;
        }

        /// <summary>친밀도 탭: 이웃마다 얼굴, 이름, 하트 줄, 다음 선물, 다음 이야기.</summary>
        public void Draw(Rect r)
        {
            float s = VillageGui.S;
            VillageGui.Label(new Rect(r.x + 10 * s, r.y + 2 * s, r.width - 20 * s, 18 * s), introText, VillageGui.BodySize, TextAnchor.MiddleLeft, false, VillageGui.Dim);
            float y = r.y + (4 + IntroH) * s;
            for (int i = 0; i < NeighborRules.Count; i++)
            {
                var card = new Rect(r.x + 6 * s, y, r.width - 12 * s, CardH * s);
                VillageGui.Card(card, storyReady[i]);
                float tx = DrawFace(card, i);
                VillageGui.Label(new Rect(tx, card.y + 4 * s, 240 * s, 16 * s), names[i], VillageGui.BodySize, TextAnchor.MiddleLeft, true, VillageGui.Gold);
                float hx = Hearts(tx, card.y + 22 * s, hearts[i], -1, 0f);
                VillageGui.Label(new Rect(hx + 4 * s, card.y + 21 * s, card.xMax - hx - 14 * s, 16 * s), values[i], VillageGui.BodySize, TextAnchor.MiddleLeft, false, VillageGui.Dim);
                var row = new Rect(tx, card.y + 40 * s, card.xMax - tx - 8 * s, 16 * s);
                GiftRow(row, giftTexts[i], giftMats[i], giftMatIcons[i], giftCoins[i]);
                // 이야기는 이름 줄 오른쪽 끝. 들을 이야기가 있으면 초록으로 눈에 띄게.
                VillageGui.Label(new Rect(tx + 240 * s, card.y + 4 * s, card.xMax - tx - 250 * s, 16 * s), storyTexts[i], VillageGui.BodySize, TextAnchor.MiddleRight, false, storyReady[i] ? VillageGui.Good : VillageGui.Dim);
                y += (CardH + 4) * s;
            }
        }

        /// <summary>감사 띠: 얼굴 + "고마워요!" + 친밀도 +1, 하트가 하나 차오름, 받은 선물 또는 다음 선물.</summary>
        public void DrawThanks(Rect card)
        {
            float s = VillageGui.S;
            int i = thanksOf;
            UiSkin.ThinFrame(card, s, UiSkin.Selected);
            float tx = DrawFace(card, i);
            VillageGui.Label(new Rect(tx, card.y + 4 * s, 330 * s, 16 * s), thanksText, VillageGui.BodySize, TextAnchor.MiddleLeft, true, VillageGui.Ink);
            float t = Mathf.Clamp01((Time.unscaledTime - thanksAt) / PopSeconds);
            float hx = Hearts(tx, card.y + 21 * s, hearts[i], thanksGrew ? hearts[i] - 1 : -1, t);
            VillageGui.Label(new Rect(hx + 4 * s, card.y + 20 * s, card.xMax - hx - 14 * s, 16 * s), thanksGrew ? thanksUp : values[i], VillageGui.BodySize, TextAnchor.MiddleLeft, true, thanksGrew ? UiSkin.RoleGoLo : VillageGui.Dim);
            var row = new Rect(tx, card.y + 38 * s, card.xMax - tx - 8 * s, 16 * s);
            if (thanksGiftText != null) GiftRow(row, thanksGiftText, thanksMat, thanksMatIcon, thanksCoins);
            else GiftRow(row, giftTexts[i], giftMats[i], giftMatIcons[i], giftCoins[i]);
        }

        private static float DrawFace(Rect card, int i)
        {
            float s = VillageGui.S;
            var well = new Rect(card.x + 8 * s, card.y + (card.height - 44 * s) / 2, 44 * s, 44 * s);
            VillageGui.Well(well);
            VillageGui.Icon(new Rect(well.x + 3 * s, well.y + 3 * s, well.width - 6 * s, well.height - 6 * s), FaceKeys[i], 2);
            return well.xMax + 10 * s;
        }

        /// <summary>하트 아홉 칸. 셋마다 선물 상자를 끼워 어디서 선물을 받는지 보이게 한다. pop 번째 하트는 커졌다 자리 잡는다.</summary>
        internal static float Hearts(float x, float y, int have, int pop, float t)
        {
            float s = VillageGui.S;
            for (int i = 0; i < FriendshipRules.MaxHearts; i++)
            {
                float size = 12 * s;
                if (i == pop) size += Mathf.Sin(t * Mathf.PI) * 6 * s;
                var c = new Vector2(x + 7 * s, y + 8 * s); // 하트 그림은 아래 한 줄이 비어 글보다 한 칸 내려야 나란하다
                UiSkin.Icon(new Rect(c.x - size / 2, c.y - size / 2, size, size), UiIcon.Heart, i < have ? UiSkin.RoleGo : UiSkin.BarEmpty);
                x += HeartStep * s;
                if ((i + 1) % FriendshipRules.HeartsPerGift != 0) continue;
                UiSkin.Icon(new Rect(x + s, y + 2 * s, 12 * s, 12 * s), UiIcon.Gift, i < have ? UiSkin.AccentFill : UiSkin.RoleLockEdge);
                x += GroupGap * s;
            }
            return x;
        }

        private static void GiftRow(Rect row, string text, string mat, string matIcon, string coins)
        {
            float s = VillageGui.S;
            float w = VillageGui.TextWidth(text) + 8 * s;
            VillageGui.Label(new Rect(row.x, row.y, w, row.height), text);
            float x = row.x + w;
            if (mat == null && coins == null) return;
            UiSkin.Icon(new Rect(x, row.y + 3 * s, 12 * s, 12 * s), UiIcon.Gift, UiSkin.AccentFill);
            x += 16 * s;
            if (mat != null) x = VillageGui.Chip(x, row, matIcon, mat);
            if (coins != null) VillageGui.Chip(x, row, VillageGui.CoinIcon, coins);
        }

        /// <summary>의뢰 카드 보상 줄의 "♥ 친밀도 +1" 한 덩어리.</summary>
        public static void HeartChip(float x, Rect row, string text)
        {
            float s = VillageGui.S;
            UiSkin.Icon(new Rect(x, row.y + 3 * s, 12 * s, 12 * s), UiIcon.Heart, UiSkin.RoleGo);
            VillageGui.Label(new Rect(x + 15 * s, row.y, VillageGui.TextWidth(text) + 2 * s, row.height), text, VillageGui.BodySize, TextAnchor.MiddleLeft, false, UiSkin.RoleGoLo);
        }
    }
}
