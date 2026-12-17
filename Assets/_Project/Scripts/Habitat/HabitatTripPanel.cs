// 역할: 서식지 왼쪽 위 정보 창 아래쪽 "이번 나들이" 칸. 지금까지 얻은 멜·재료(아이콘 칸)와 테이밍한 라비(작은 그림)를 보여 준다.
// 붙이는 곳: 없음 (HabitatScreen이 하나 들고 DrawTopLeft에서 부른다).
// 왜: 마을에 가기 전까지 무엇을 얼마나 얻었는지 몰랐다(사용자 요청). 칸 모양은 마을 위 줄과 같은 InfoChip.
using System.Collections.Generic;
using BrambleSong.Logic;
using UnityEngine;

namespace BrambleSong
{
    public sealed class HabitatTripPanel
    {
        private const int MaterialCount = (int)CraftMaterial.Fang + 1;
        /// <summary>칸 줄 높이(설계 픽셀): 칸 + 줄 간격.</summary>
        private const float RowStep = InfoChip.Height + 3f;
        /// <summary>제목 줄(구분선 + "이번 나들이") 높이(설계 픽셀).</summary>
        private const float TitleH = 17f;
        /// <summary>라비 줄 높이(설계 픽셀).</summary>
        private const float LabiRowH = 22f;
        private const int MaxLabiShown = 7;

        // 값이 바뀔 때만 글·배치를 다시 만든다 (매 프레임 새로 만들지 않게, 작업 규칙 1번)
        private int coins = -1, caught = -1, materialHash = -1;
        private Language lang = (Language)(-1);
        private float layoutWidth = -1f, layoutScale = -1f;
        private string title, none, tamed;
        private readonly List<Chip> chips = new List<Chip>();
        private readonly List<int> rowStarts = new List<int>();
        private readonly List<Sprite> labis = new List<Sprite>();
        private Sprite coinIcon;
        private readonly Sprite[] materialIcons = new Sprite[MaterialCount];

        private struct Chip
        {
            public Sprite Icon;
            public string Text;
            public Color Color;
            public float Width;
        }

        /// <summary>이 칸이 차지할 높이(설계 픽셀). width는 칸을 놓을 너비(화면 픽셀).</summary>
        public float Height(VisitSummary v, float width, float s)
        {
            Refresh(v, width, s);
            return TitleH + Mathf.Max(1, rowStarts.Count) * RowStep + (labis.Count > 0 ? LabiRowH + 2f : 0f);
        }

        /// <summary>x,y(화면 픽셀)부터 width 너비 안에 그린다. Height를 먼저 불러 둔다.</summary>
        public void Draw(VisitSummary v, float x, float y, float width, float s)
        {
            Refresh(v, width, s);
            var st = Hud.Style(11, TextAnchor.MiddleLeft);
            UiSkin.Fill(new Rect(x, y, width, s), UiSkin.Line);
            UiSkin.Label(new Rect(x, y + 2 * s, width, 14 * s), title, st, UiSkin.Dim);
            float cy = y + TitleH * s;
            if (chips.Count == 0)
            {
                UiSkin.Label(new Rect(x, cy, width, InfoChip.Height * s), none, st, UiSkin.Dim);
                cy += RowStep * s;
            }
            for (int r = 0; r < rowStarts.Count; r++)
            {
                int end = r + 1 < rowStarts.Count ? rowStarts[r + 1] : chips.Count;
                float cx = x;
                for (int i = rowStarts[r]; i < end; i++)
                    cx = InfoChip.Draw(cx, cy, s, chips[i].Icon, null, chips[i].Text, chips[i].Color, st);
                cy += RowStep * s;
            }
            if (labis.Count == 0) return;
            var lr = new Rect(x, cy, width, LabiRowH * s);
            UiSkin.Section(lr, s, null, null);
            float lx = lr.x + 3 * s;
            for (int i = 0; i < labis.Count && i < MaxLabiShown; i++)
            {
                DrawSprite(new Rect(lx, lr.y + 3 * s, 16 * s, 16 * s), labis[i]);
                lx += 19 * s;
            }
            UiSkin.Label(new Rect(lr.x, lr.y, lr.width - 6 * s, lr.height), tamed, Hud.Style(11, TextAnchor.MiddleRight), UiSkin.Good);
        }

        private void Refresh(VisitSummary v, float width, float s)
        {
            int hash = 17;
            for (int i = 0; i < MaterialCount; i++) hash = hash * 31 + v.Materials[i];
            var nowLang = BrambleSong.Localization.Loc.Current;
            if (title != null && coins == v.Coins && caught == v.CaughtIds.Count && materialHash == hash && lang == nowLang
                && layoutWidth == width && layoutScale == s) return;
            coins = v.Coins; caught = v.CaughtIds.Count; materialHash = hash; lang = nowLang; layoutWidth = width; layoutScale = s;
            if (coinIcon == null)
            {
                coinIcon = SpriteRegistry.Get("icon.coin");
                for (int i = 0; i < MaterialCount; i++) materialIcons[i] = SpriteRegistry.Get(VillageRules.MaterialHudIconKey((CraftMaterial)i));
            }
            title = Hud.Text("habitat.trip.title", "이번 나들이");
            none = Hud.Text("habitat.trip.none", "아직 얻은 것이 없어요");
            tamed = Hud.Format("habitat.trip.tamed", "테이밍 {0}", v.CaughtIds.Count);

            var st = Hud.Style(11, TextAnchor.MiddleLeft);
            chips.Clear();
            if (v.Coins > 0) Add(coinIcon, v.Coins.ToString(), UiSkin.Accent, st, s);
            for (int i = 0; i < MaterialCount; i++)
                if (v.Materials[i] > 0) Add(materialIcons[i], v.Materials[i].ToString(), UiSkin.Text, st, s);
            // 칸 흐름 배치: 한 줄에 안 들어가면 다음 줄로 (재료가 많아도 창 밖으로 안 나가게)
            rowStarts.Clear();
            float used = 0f, gap = InfoChip.Gap * s;
            for (int i = 0; i < chips.Count; i++)
            {
                if (i == 0 || used + chips[i].Width > width + 0.5f) { rowStarts.Add(i); used = 0f; }
                used += chips[i].Width + gap;
            }
            labis.Clear();
            for (int i = 0; i < v.CaughtIds.Count; i++)
                labis.Add(SpriteRegistry.Get("monster." + v.CaughtIds[i] + (v.CaughtVariant[i] ? ".variant" : "") + ".idle.0"));
        }

        private void Add(Sprite icon, string text, Color color, GUIStyle st, float s)
        {
            chips.Add(new Chip { Icon = icon, Text = text, Color = color, Width = InfoChip.Width(null, text, st, s) });
        }

        private static void DrawSprite(Rect box, Sprite sp)
        {
            if (sp == null || sp.texture == null || Event.current.type != EventType.Repaint) return;
            var tr = sp.textureRect;
            float k = Units.FitScale(sp, box.width, box.height);
            float w = tr.width * k, h = tr.height * k;
            // 발밑을 칸 바닥에 맞춘다(작은 새와 큰 곰이 같은 줄에 서게)
            var dst = new Rect(Mathf.Round(box.center.x - w / 2), Mathf.Round(box.yMax - h), w, h);
            var tex = sp.texture;
            GUI.DrawTextureWithTexCoords(dst, tex, new Rect(tr.x / tex.width, tr.y / tex.height, tr.width / tex.width, tr.height / tex.height));
        }
    }
}
