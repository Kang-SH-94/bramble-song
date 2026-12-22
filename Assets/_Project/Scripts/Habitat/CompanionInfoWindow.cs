// 역할: 서식지에서 함께 다니는 동료 정보 창. 동료마다 큰 그림·이름·등급·레벨·기운·경험치·능력을 한 카드로 보여 준다.
// 붙이는 곳: 없음 (HabitatScreen이 하나 들고, HabitatController.PartyOpen일 때 그린다).
// 왜: 지금 데리고 다니는 동료가 누구고 무엇을 해 주는지 볼 곳이 없었다(사용자 테스트 12-20).
// 참고: 포켓몬·팰월드의 파티 창처럼 "한 줄 = 한 동료, 그림 + 핵심 수치 + 능력 한 줄" 차례를 따랐다.
using System.Collections.Generic;
using BrambleSong.Logic;
using UnityEngine;

namespace BrambleSong
{
    public sealed class CompanionInfoWindow
    {
        /// <summary>창 너비·카드 높이·그림 칸(설계 픽셀).</summary>
        public const float Width = 560f, CardH = 104f, PortraitBox = 88f;
        private const float TitleH = 34f, FootH = 30f, Pad = 12f;

        private sealed class Card
        {
            public string SpeciesId, Name, Tag, Hp, Exp, Ability;
            public float HpRatio, ExpRatio;
            public bool Down;
        }

        // 글은 열 때(Build) 한 번만 만든다. 그리는 동안 문자열을 새로 만들지 않는다(작업 규칙 1번).
        private readonly List<Card> cards = new List<Card>();
        private string title, empty, abilityTitle, downText, closeText;

        public void Build(IList<CompanionState> companions)
        {
            cards.Clear();
            title = Hud.Text("party.title", "함께 다니는 동료");
            empty = Hud.Text("party.empty", "아직 동료가 없어요. 라비와 친해지면 동료로 데려갈 수 있어요.");
            abilityTitle = Hud.Text("party.ability", "능력");
            downText = Hud.Text("party.down", "지쳐서 쉬는 중");
            closeText = Hud.Text("party.close", "닫기");
            for (int i = 0; i < companions.Count; i++)
            {
                var c = companions[i];
                if (c == null || c.Spec == null || c.Monster == null) continue;
                int maxHp = Mathf.Max(1, c.Monster.Hp);
                int hp = Mathf.Clamp(Mathf.CeilToInt(c.Hp), 0, maxHp);
                cards.Add(new Card
                {
                    SpeciesId = c.Spec.Id,
                    Name = Hud.Text(c.Spec.NameKey, c.Spec.Id),
                    Tag = DexPanel.GradeStars(c.Spec.Grade) + "  " + Hud.Format("party.level", "Lv {0}", c.Monster.Level),
                    Hp = Hud.Format("party.hp", "기운 {0}/{1}", hp, maxHp),
                    Exp = Hud.Format("party.exp", "경험치 {0}/{1}", c.Monster.Exp, c.Monster.ExpToNext),
                    Ability = Hud.Text(c.Spec.AbilityKey, ""),
                    HpRatio = hp / (float)maxHp,
                    ExpRatio = c.Monster.ExpToNext > 0 ? c.Monster.Exp / (float)c.Monster.ExpToNext : 0f,
                    Down = c.Down,
                });
            }
        }

        public float Height { get { return TitleH + Mathf.Max(1, cards.Count) * (CardH + 6f) + FootH + Pad; } }

        public void Draw(Rect area, float s, float time)
        {
            Hud.Fill(area, new Color(0.06f, 0.08f, 0.07f, 0.72f));
            HudZones.NewLayer(); // 어두운 막 위의 새 겹: 아래 깔린 서식지 칸과 겹침을 따지지 않는다
            float w = Mathf.Min(Width * s, area.width - 16 * s);
            float h = Mathf.Min(Height * s, area.height - 16 * s);
            var r = new Rect(Mathf.Round(area.center.x - w / 2), Mathf.Round(area.center.y - h / 2), w, h);
            Hud.Box(r, 0.92f);
            Hud.Label(new Rect(r.x + Pad * s, r.y + 9 * s, r.width - 2 * Pad * s, 18 * s), title, Hud.Style(12, TextAnchor.MiddleLeft, true));
            float y = r.y + TitleH * s;
            if (cards.Count == 0)
                Hud.Label(new Rect(r.x + Pad * s, y, r.width - 2 * Pad * s, CardH * s), empty, Hud.Style(11, TextAnchor.MiddleCenter));
            for (int i = 0; i < cards.Count; i++)
            {
                DrawCard(cards[i], new Rect(r.x + Pad * s, y, r.width - 2 * Pad * s, CardH * s), s, time);
                y += (CardH + 6f) * s;
            }
            float ky = r.yMax - 26 * s;
            Hud.KeyCap(r.x + Pad * s, ky, PlayInput.KeyName("Party"), closeText, ClickAction.Party);
        }

        private void DrawCard(Card c, Rect r, float s, float time)
        {
            UiSkin.Section(r, s, null, null);
            var pic = new Rect(r.x + 8 * s, r.y + 8 * s, PortraitBox * s, PortraitBox * s);
            RabiPortrait.Draw(pic, c.SpeciesId, time, PortraitReaction.None, 0f, false, PortraitMotion.SeedOf(c.SpeciesId), c.Down ? PortraitPoseKind.Relax : PortraitPoseKind.Happy);
            float tx = pic.xMax + 12 * s, tw = r.xMax - 10 * s - tx;
            var bold = Hud.Style(12, TextAnchor.MiddleLeft, true);
            var body = Hud.Style(11, TextAnchor.MiddleLeft);
            float tagW = Hud.TextWidth(c.Tag, body) + 4 * s;
            Hud.Label(new Rect(tx, r.y + 6 * s, tw - tagW, 18 * s), c.Name, bold);
            Hud.Label(new Rect(r.xMax - 10 * s - tagW, r.y + 6 * s, tagW, 18 * s), c.Tag, Hud.Style(11, TextAnchor.MiddleRight));
            // 기운·경험치 막대 두 줄: 막대 옆에 숫자를 둔다.
            float barW = Mathf.Min(150 * s, tw * 0.45f);
            float by = r.y + 30 * s;
            Hud.Bar(new Rect(tx, by + 5 * s, barW, 6 * s), c.HpRatio, new Color(0.5f, 0.85f, 0.45f));
            Hud.Label(new Rect(tx + barW + 8 * s, by - 1 * s, tw - barW - 8 * s, 18 * s), c.Down ? downText : c.Hp, body);
            by += 18 * s;
            Hud.Bar(new Rect(tx, by + 5 * s, barW, 6 * s), c.ExpRatio, UiSkin.AccentFill);
            Hud.Label(new Rect(tx + barW + 8 * s, by - 1 * s, tw - barW - 8 * s, 18 * s), c.Exp, body);
            by += 22 * s;
            if (string.IsNullOrEmpty(c.Ability)) return;
            // 능력 한 줄(길면 두 줄): "능력" 작은 이름표 + 글. 칸 아래 끝을 넘기지 않는다.
            float lw = Hud.TextWidth(abilityTitle, body) + 10 * s;
            UiSkin.Fill(new Rect(tx, by + 1 * s, lw, 16 * s), UiSkin.Wood);
            UiSkin.Label(new Rect(tx, by, lw, 18 * s), abilityTitle, Hud.Style(11, TextAnchor.MiddleCenter), UiSkin.TextOnDark);
            Hud.Label(new Rect(tx + lw + 6 * s, by, tw - lw - 6 * s, r.yMax - 4 * s - by), c.Ability, Hud.Style(11, TextAnchor.UpperLeft));
        }
    }
}
