// 역할: 목장 작업 마당. 지어 둔 작업대를 정해진 자리(RanchYardRules)에 세우고, 위에 부품 수·진행 막대·쉬는 까닭을 작은 칸으로 띄운다.
// 붙이는 곳: VillageScreen이 시작할 때 자기 오브젝트에 붙이고 Setup을 부른다. 짓거나 맡긴 것이 바뀌면 Rebuild, OnGUI에서 DrawSigns.
// 글과 상태는 저장이 바뀌었을 때만 다시 만든다(작업 규칙 1번: 매 프레임 문자열 만들지 않기).
using System;
using System.Collections.Generic;
using BrambleSong.Logic;
using UnityEngine;

namespace BrambleSong.Village
{
    public sealed class RanchYard : MonoBehaviour
    {
        [SerializeField, Tooltip("작업대 위 표시를 다시 살피는 간격(초)")] private float checkSeconds = 0.5f;

        /// <summary>그림을 놓는 창구(VillageScreen.Place): 키, x, y, 정렬 순서, 부모.</summary>
        public delegate SpriteRenderer PlaceSprite(string key, float x, float y, int order, Transform parent);

        private const string KeyPrefix = "village.yard.";
        // 그루터기는 노래하는 라비 발밑, 흙은 모든 것 아래. 나머지는 선 물건(0)끼리 발밑 높이로 앞뒤를 정한다.
        private const int OrderSoil = -100, OrderSeat = -1, OrderStanding = 0;

        private sealed class Sign
        {
            public RanchStation Station;
            public StationRecipe Recipe;
            public YardSign Kind;
            public string Icon, Text;
            public int Count = -1;
            public float X, Top, Progress;
            public bool Below; // 앞줄은 표시를 아래에 둔다
        }

        private VillageContext ctx;
        private PlaceSprite place;
        private Transform holder;
        private readonly List<Sign> signs = new List<Sign>();
        private readonly List<RanchWorker> workers = new List<RanchWorker>();
        private int shape;
        private float wait;

        public void Setup(VillageContext context, PlaceSprite placer)
        {
            ctx = context;
            place = placer;
        }

        /// <summary>작업대를 다시 세운다. 지은 것이 그대로면 그림은 두고 표시만 고친다.</summary>
        public void Rebuild()
        {
            if (!RanchYardRules.Enabled || ctx == null) return;
            var save = ctx.Save;
            RanchWorkRules.EnsureStarters(save); // 목장을 막 지은 순간부터 처음 작업대 둘이 보이게
            workers.Clear();
            int now = Shape(save);
            if (holder == null || now != shape)
            {
                shape = now;
                if (holder != null) Destroy(holder.gameObject);
                holder = new GameObject("RanchYard").transform;
                holder.SetParent(transform, false);
                signs.Clear();
                if (save.LevelOf(BuildingId.Ranch) > 0 && save.RanchStations != null)
                    foreach (var st in save.RanchStations) Stand(st);
            }
            RefreshSigns();
        }

        private static int Shape(SaveData save)
        {
            int n = save.LevelOf(BuildingId.Ranch) > 0 ? 1 : 0;
            if (save.RanchStations != null) foreach (var st in save.RanchStations) n |= 2 << st.Kind;
            return n;
        }

        private void Stand(RanchStation st)
        {
            var kind = (StationKind)st.Kind;
            var at = RanchYardRules.Of(kind);
            SpriteRenderer main;
            if (kind == StationKind.Garden)
            {
                main = place(KeyPrefix + "soil", at.X, at.Y - 0.3f, OrderSoil, holder);
                foreach (var c in RanchYardRules.Crops) place(VillageArt.DecorKey(c.Kind), at.X + c.X, at.Y + c.Y, OrderStanding, holder);
            }
            else main = place(KeyPrefix + ArtOf(kind), at.X, at.Y, kind == StationKind.SongPerch ? OrderSeat : OrderStanding, holder);
            if (kind == StationKind.Saw) place(KeyPrefix + "logs", at.X + RanchYardRules.LogsX, at.Y + RanchYardRules.LogsY, OrderStanding, holder);
            if (kind == StationKind.SongPerch) place(KeyPrefix + "mic", at.X + RanchYardRules.MicX, at.Y + RanchYardRules.MicY, OrderStanding, holder);
            float height = main.sprite != null ? main.sprite.bounds.size.y : 1f;
            signs.Add(new Sign { Station = st, Recipe = RanchWorkRules.RecipeOf(kind), X = at.X, Below = RanchYardRules.SignBelow(kind), Top = RanchYardRules.SignBelow(kind) ? at.Y : at.Y + (kind == StationKind.SongPerch ? 1.7f : kind == StationKind.Garden ? 2.2f : height) });
        }

        private static string ArtOf(StationKind k)
        {
            switch (k)
            {
                case StationKind.Saw: return "saw";
                case StationKind.Weaver: return "weaver";
                case StationKind.StoneBench: return "stone";
                case StationKind.Spinner: return "spinner";
                case StationKind.Tuner: return "tuner";
                case StationKind.CarryPost: return "carry";
                default: return "song";
            }
        }

        /// <summary>맡은 라비를 일자리에 세운다. 작업대가 없는 라비면 false(풀밭에서 논다).</summary>
        public bool Employ(MonsterInstance m, PenMonster who)
        {
            if (!RanchYardRules.Enabled) return false;
            var st = RanchWorkRules.StationOfWorker(ctx.Save, m.Id);
            if (st == null) return false;
            var w = who.gameObject.AddComponent<RanchWorker>();
            w.Setup(ctx, who, st);
            workers.Add(w);
            return true;
        }

        private void Update()
        {
            if (signs.Count == 0) return;
            wait -= Time.deltaTime;
            if (wait > 0f) return;
            wait = checkSeconds;
            RefreshSigns();
        }

        private void RefreshSigns()
        {
            var save = ctx.Save;
            foreach (var g in signs)
            {
                g.Kind = RanchYardRules.SignOf(save, g.Station);
                g.Progress = g.Station.Progress / (float)RanchWorkRules.PointsPerCraft;
                switch (g.Kind)
                {
                    case YardSign.NeedFood: g.Icon = VillageGui.PartIcon(RanchPart.LabiFood); break;
                    case YardSign.NeedInput: g.Icon = InputIcon(save, g.Recipe); break;
                    default: g.Icon = g.Recipe.Makes ? VillageGui.PartIcon(g.Recipe.Out) : g.Recipe.Kind == StationKind.CarryPost ? "icon.work.carry" : "icon.work.song"; break;
                }
                if (!g.Recipe.Makes) continue;
                int have = RanchWorkRules.PartCount(save, g.Recipe.Out) + g.Station.Stock;
                if (have == g.Count) continue;
                g.Count = have;
                g.Text = have.ToString();
            }
            foreach (var w in workers) if (w != null) w.Refresh();
        }

        // 원재료가 있으면 모자란 것은 함께 쓰는 부품이다(조율대의 공명돌).
        private static string InputIcon(SaveData save, StationRecipe r)
        {
            bool raw = save.MaterialCount(r.InMaterial) - RanchWorkRules.ReserveOf(save, r.InMaterial) >= r.InAmount;
            return raw && r.InPartAmount > 0 ? VillageGui.PartIcon(r.InPart) : VillageGui.MaterialIcon(r.InMaterial);
        }

        // ---- 작업대 위 표시(HUD 층: 밤에도 어두워지지 않는다) ----
        private const float ChipH = 20, IconW = 16, BarW = 26, Pad = 4, Lift = 4;

        public void DrawSigns(LowResView view, float s)
        {
            if (Event.current.type != EventType.Repaint || view == null) return;
            var screen = view.ScreenRect;
            var style = Hud.Style(11, TextAnchor.MiddleLeft, true);
            foreach (var g in signs)
            {
                if (g.Kind == YardSign.None) continue;
                bool idle = g.Kind != YardSign.Progress && g.Kind != YardSign.NeedEnergy && g.Kind != YardSign.Full;
                Vector2 at = view.WorldToGui(new Vector3(g.X, g.Top, 0));
                bool bar = !idle && g.Kind != YardSign.Full;
                float tw = idle ? 8 * s : Hud.TextWidth(g.Text, style);
                float w = Mathf.Ceil((Pad * 2 + IconW + 3) * s + tw + (bar ? (BarW + 4) * s : 0)), h = ChipH * s;
                var box = new Rect(Mathf.Round(at.x - w / 2), Mathf.Round(g.Below ? at.y + Lift * s : at.y - h - Lift * s), w, h);
                // 화면 끝에 걸치거나 HUD 칸에 닿으면 쉰다(끝으로 당기면 다른 작업대 것처럼 보인다).
                if (box.x < screen.x || box.y < screen.y || box.xMax > screen.xMax || box.yMax > screen.yMax) continue;
                if (HudZones.Current.Blocked(box.x, box.y, box.width, box.height)) continue;
                UiSkin.NoticeBubble(box, s, idle ? UiSkin.Warn : UiSkin.NoticeEdge);
                VillageGui.Icon(new Rect(box.x + Pad * s, box.y + 2 * s, IconW * s, IconW * s), g.Icon, 1);
                float x = box.x + (Pad + IconW + 3) * s;
                var tc = style.normal.textColor;
                style.normal.textColor = UiSkin.NoticeText;
                Hud.Label(new Rect(x, box.y, tw + 2 * s, h), idle ? (g.Kind == YardSign.NeedLabi ? "?" : "!") : g.Text, style);
                style.normal.textColor = tc;
                if (!bar) continue;
                var b = new Rect(x + tw + 4 * s, box.y + 8 * s, BarW * s, 5 * s);
                Hud.Fill(b, UiSkin.BarEmpty);
                Hud.Fill(new Rect(b.x, b.y, b.width * g.Progress, b.height), UiSkin.AccentFill);
            }
        }
    }
}
