// 역할: 괴물 도감 창. 왼쪽에 괴물 목록(잡은 수/전체), 오른쪽에 고른 괴물의 그림·설명·알아낸 것.
//       잡은 괴물: 그림, 이름, 설명, 좋아하는 악기, 나오는 서식지·시간·날씨, 필요한 동료·목장 구역, 능력.
//       못 잡은 괴물: 그림자와 "???", 지금까지 모은 단서만.
//       목록 줄은 아는 만큼 다르게 보인다(DexOrderRules): 테이밍함 = 제 색 그림 + 이름, 힌트 있음 = 그림자 그림 + "힌트 n개"
//       (아직 안 펼쳐 본 힌트는 "새" 딱지), 모름 = 흐린 "???". 차례는 모은 순(기본)·번호순을 바꿀 수 있고 저장에 남는다.
// 붙이는 곳: 없음 (정적 도구). 마을·지도·서식지 화면이 도감 키(기본 B)로 열고 Update/Draw를 부른다. 마을과 지도에서는 Q도 된다.
using System.Collections.Generic;
using BrambleSong.Audio;
using BrambleSong.Logic.Sound;
using BrambleSong.Logic;
using UnityEngine;
using Unity.Scripting.LifecycleManagement;

namespace BrambleSong
{
    public static class DexPanel
    {
        [NoAutoStaticsCleanup] // 빠른 Play(도메인 다시 읽기 끔): 이 클래스의 ResetStatics가 Play마다 직접 되돌린다
        public static bool IsOpen { get; private set; }
        [NoAutoStaticsCleanup] // 빠른 Play(도메인 다시 읽기 끔): 이 클래스의 ResetStatics가 Play마다 직접 되돌린다
        private static int selected;
        [NoAutoStaticsCleanup] // 빠른 Play(도메인 다시 읽기 끔): 이 클래스의 ResetStatics가 Play마다 직접 되돌린다
        private static List<string> order;
        /// <summary>order와 같은 자리의 힌트 수. 도감이 열려 있는 동안 놀이가 멈춰 바뀌지 않으므로 목록을 만들 때 한 번만 센다.</summary>
        [NoAutoStaticsCleanup] // 빠른 Play(도메인 다시 읽기 끔): 이 클래스의 ResetStatics가 Play마다 직접 되돌린다
        private static readonly List<int> hintCounts = new List<int>();
        /// <summary>단서 키를 잠깐 담는 그릇(그릴 때마다 새로 만들지 않게).</summary>
        [NoAutoStaticsCleanup] // 빠른 Play(도메인 다시 읽기 끔): 이 클래스의 ResetStatics가 Play마다 직접 되돌린다
        private static readonly List<string> hintKeys = new List<string>();
        [NoAutoStaticsCleanup] // 빠른 Play(도메인 다시 읽기 끔): 이 클래스의 ResetStatics가 Play마다 직접 되돌린다
        private static bool held;
        [NoAutoStaticsCleanup] // 빠른 Play(도메인 다시 읽기 끔): 이 클래스의 ResetStatics가 Play마다 직접 되돌린다
        private static float pokeAt = -10f;
        [NoAutoStaticsCleanup] // 빠른 Play(도메인 다시 읽기 끔): 이 클래스의 ResetStatics가 Play마다 직접 되돌린다
        private static float frontAt = -10f;
        [NoAutoStaticsCleanup] // 빠른 Play(도메인 다시 읽기 끔): 이 클래스의 ResetStatics가 Play마다 직접 되돌린다
        private static int pokeSelected = -1;
        [NoAutoStaticsCleanup] // 빠른 Play(도메인 다시 읽기 끔): 이 클래스의 ResetStatics가 Play마다 직접 되돌린다
        private static float detailScroll;
        [NoAutoStaticsCleanup] // 빠른 Play(도메인 다시 읽기 끔): 이 클래스의 ResetStatics가 Play마다 직접 되돌린다
        private static int detailScrollFor = -1;
        /// <summary>자세히 칸 아래쪽 글 줄들. 메뉴라 그릴 때 만들지만 목록 자체는 다시 쓴다.</summary>
        [NoAutoStaticsCleanup]
        private static readonly List<string> detailLines = new List<string>();

        /// <summary>큰 라비 그림 칸(배율 1). 이끼양 초상(52×40)이 3배로 들어가고, 오른쪽에 이름·능력 글이 놓인다.</summary>
        private const float PortraitWidth = 176, PortraitHeight = 150;
        /// <summary>목록 한 줄의 높이와, 줄 안 작은 라비 그림 칸의 너비(배율 1).</summary>
        private const float RowHeight = 22, RowPicture = 24;

        // 빠른 Play(도메인 다시 읽기 끔)라 정적 값이 지난 Play에서 남는다. Play마다 맨 먼저(씬보다 앞) 비운다.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            IsOpen = false; // Play를 도감이 열린 채 멈추면 다음 Play에서 Esc가 막혔다
            selected = 0;
            order = null;
            hintCounts.Clear();
            hintKeys.Clear();
            held = false;
            pokeAt = -10f;
            frontAt = -10f;
            pokeSelected = -1;
            detailScroll = 0f;
            detailScrollFor = -1;
            detailLines.Clear();
        }

        public static void Open()
        {
            IsOpen = true;
            Rebuild(); // 열 때마다: 그사이 테이밍했거나 힌트를 얻은 라비가 위로 올라오게
        }

        /// <summary>목록을 저장된 차례로 다시 만든다. 보고 있던 라비는 그대로 고른 채 둔다.</summary>
        private static void Rebuild()
        {
            var save = GameRoot.Instance.Save;
            string keep = order != null && selected < order.Count ? order[selected] : null;
            if (order == null) order = new List<string>();
            DexOrderRules.Build(save, DexOrderRules.Read(save.DexSort), order);
            hintCounts.Clear();
            foreach (var id in order) hintCounts.Add(DexOrderRules.HintCount(save.DexFor(id), MonsterCatalog.Get(id), hintKeys));
            Select(keep != null ? Mathf.Max(0, order.IndexOf(keep)) : 0);
        }

        /// <summary>줄을 고른다. 오른쪽 칸에 힌트가 바로 펼쳐지므로 그 라비의 새 힌트 딱지는 뗀다.</summary>
        private static void Select(int index)
        {
            selected = index;
            DexOrderRules.MarkSeen(GameRoot.Instance.Save.DexFor(order[index]), hintCounts[index]);
        }

        private static void SetSort(DexSort sort)
        {
            var save = GameRoot.Instance.Save;
            if (DexOrderRules.Read(save.DexSort) == sort) return;
            save.DexSort = (int)sort;
            Rebuild();
            AudioService.PlaySfx(SoundKeys.UiMove);
        }

        /// <summary>지도 위 줄 오른쪽 끝(right)에 "도감" 버튼을 그린다(마을에서 연 지도·서식지 지도 공용). 버튼 왼쪽 끝 x를 돌려준다.</summary>
        public static float DrawOpenButton(float right, float y, float s)
        {
            string label = Hud.Text("map.key.dex", "도감");
            float w = Mathf.Round(BrambleSong.Village.VillageGui.TextWidth(label) + MapButtonPad * s);
            var r = new Rect(right - w, y, w, MapButtonH * s);
            if (BrambleSong.Village.VillageGui.Button(r, label)) PlayInput.Click(ClickAction.Dex);
            return r.x;
        }

        /// <summary>지도 위 줄 버튼(마을로 돌아가기·도감): 글 양옆 여백 합과 높이(배율 1).</summary>
        public const float MapButtonPad = 52, MapButtonH = 26;

        public static void Close()
        {
            IsOpen = false;
        }

        /// <summary>열려 있을 때 매 프레임 부른다. 위아래로 고르고, 뒤로(Esc)나 도감 키로 닫는다.</summary>
        public static void Update()
        {
            if (!IsOpen) return;
            var move = PlayInput.Move;
            if (Mathf.Abs(move.y) > 0.5f)
            {
                if (!held)
                {
                    Select((selected + (move.y > 0 ? -1 : 1) + order.Count) % order.Count);
                    held = true;
                }
            }
            else held = false;
            if (PlayInput.Interact) SetSort(DexOrderRules.Next(DexOrderRules.Read(GameRoot.Instance.Save.DexSort)));
            if (PlayInput.Back || PlayInput.Dex || PlayInput.SwitchInstrument) Close();
        }

        public static void Draw(Rect area, float s)
        {
            if (!IsOpen || order == null) return;
            var save = GameRoot.Instance.Save;
            var r = new Rect(area.x + 12 * s, area.y + 12 * s, area.width - 24 * s, area.height - 24 * s);
            Hud.Box(r, 0.96f);
            int caught = 0;
            foreach (var id in order) if (save.DexFor(id).Caught) caught++;
            // 제목: 책 아이콘 + 금색 큰 글자. 아래로 목록 칸과 자세히 칸을 나눈다 (사용자 요청: 칸 나누기).
            UiSkin.Icon(new Rect(r.x + 12 * s, r.y + 9 * s, 16 * s, 16 * s), UiIcon.Book, UiSkin.Accent);
            UiSkin.Label(new Rect(r.x + 34 * s, r.y + 7 * s, r.width - 44 * s, 20 * s),
                Hud.Format("dex.title", "라비 도감  {0} / {1}", caught, order.Count), Hud.Style(14, TextAnchor.MiddleLeft, true), UiSkin.Accent);

            DrawSortButtons(r, s, DexOrderRules.Read(save.DexSort));

            // 목록
            float ly = r.y + 34 * s;
            float lw = 158 * s;
            // 두 칸은 아래 키 안내 줄(26) 위에서 끝낸다: 예전엔 키 안내가 칸 안에 걸쳐 "닫기"가 자세히 칸 글과 겹쳤다.
            // 키 안내(높이 20)는 나무 테(5) 안쪽 아래 줄에 둔다: 예전엔 r.yMax - 24에 놓아 키 판 아래가 테를 뚫고 나갔다(12-17 지적).
            float sectionBottom = r.yMax - 34 * s;
            UiSkin.Section(new Rect(r.x + 6 * s, ly - 4 * s, lw + 12 * s, sectionBottom - ly + 4 * s), s, null, null);
            var detailSection = new Rect(r.x + lw + 22 * s, ly - 4 * s, r.xMax - (r.x + lw + 22 * s) - 8 * s, sectionBottom - ly + 4 * s);
            UiSkin.Section(detailSection, s, null, null);
            // 라비 수가 창 높이보다 많으므로 고른 줄이 보이게 보이는 만큼만 그린다.
            int visible = Mathf.Max(1, Mathf.FloorToInt((sectionBottom - 2 * s - ly) / (RowHeight * s)));
            int first = Mathf.Clamp(selected - visible / 2, 0, Mathf.Max(0, order.Count - visible));
            int last = Mathf.Min(order.Count, first + visible);
            if (visible < order.Count)
            {
                // 목록 오른쪽 스크롤 막대(글꼴에 없는 화살표 기호 대신 칸으로 그린다).
                var track = new Rect(r.x + 8 * s + lw + 2 * s, ly, 3 * s, visible * RowHeight * s);
                Hud.Fill(track, UiSkin.BarEmpty);
                float th = track.height * visible / order.Count;
                Hud.Fill(new Rect(track.x, track.y + (track.height - th) * first / Mathf.Max(1, order.Count - visible), track.width, th), UiSkin.WoodLight);
            }
            var wheel = Event.current;
            if (wheel.type == EventType.ScrollWheel && new Rect(r.x, ly, lw + 16 * s, visible * RowHeight * s).Contains(wheel.mousePosition))
            {
                // 마우스 휠로도 목록을 넘긴다 (보이지 않는 줄은 클릭할 수 없으니).
                Select(Mathf.Clamp(selected + (wheel.delta.y > 0 ? 1 : -1), 0, order.Count - 1));
                wheel.Use();
            }
            for (int i = first; i < last; i++)
            {
                var dex = save.DexFor(order[i]);
                var row = new Rect(r.x + 8 * s, ly + (i - first) * RowHeight * s, lw, (RowHeight - 1) * s);
                // 목록 줄을 마우스로 누르면 그 괴물을 고른다.
                var ev = Event.current;
                if (ev.type == EventType.MouseDown && ev.button == 0 && row.Contains(ev.mousePosition))
                {
                    Select(i);
                    ev.Use();
                }
                else if (i != selected && ev.type == EventType.Repaint && row.Contains(ev.mousePosition))
                    Hud.Fill(row, UiSkin.Selected);
                if (i == selected) UiSkin.SelectBar(row, s);
                DrawRow(row, s, order[i], dex, hintCounts[i]);
            }

            // 고른 괴물
            var id0 = order[selected];
            var spec = MonsterCatalog.Get(id0);
            var d = save.DexFor(id0);
            float dx = r.x + lw + 30 * s, dw = r.xMax - dx - 16 * s;
            // 큰 라비 그림(초상): 숨 쉬고 깜빡이며, 누르면 톡 뛴다. 못 만난 라비는 그림자로(움직임은 그대로라 살아 있는 느낌).
            // 기능 스위치를 끄면 예전 작은 칸(64)에 게임 그림 한 장.
            bool big = PortraitMotion.Enabled;
            var portrait = big ? new Rect(dx, r.y + 36 * s, PortraitWidth * s, PortraitHeight * s) : new Rect(dx, r.y + 36 * s, 64 * s, 64 * s);
            UiSkin.ThinFrame(new Rect(portrait.x - 2 * s, portrait.y - 2 * s, portrait.width + 4 * s, portrait.height + 4 * s), s, UiSkin.NoteFill);
            if (big)
            {
                var ev = Event.current;
                if (ev.type == EventType.MouseDown && ev.button == 0 && portrait.Contains(ev.mousePosition))
                {
                    pokeAt = Time.unscaledTime;
                    frontAt = Time.unscaledTime; // 누르면 잠깐 정면을 본다(고르기만 했을 때는 아니다)
                    ev.Use();
                }
                if (selected != pokeSelected)
                {
                    // 다른 라비를 고르면 반갑게 한 번 뛴다(바뀐 것이 눈에 띄게).
                    pokeSelected = selected;
                    pokeAt = Time.unscaledTime;
                    frontAt = -10f; // 앞 라비를 누른 정면이 새 라비에 이어지지 않게
                }
                var inner = new Rect(portrait.x + 6 * s, portrait.y + 6 * s, portrait.width - 12 * s, portrait.height - 10 * s);
                // 평소엔 편안히 쉬는 자세, 누른 뒤 잠깐 정면(PortraitPoseRules). 못 만난 라비도 같은 자세를 그림자로.
                var poseKind = PortraitPoseRules.ForDex(Time.unscaledTime - frontAt);
                RabiPortrait.Draw(inner, id0, Time.unscaledTime, PortraitReaction.Poke, Time.unscaledTime - pokeAt, !d.Caught, PortraitMotion.SeedOf(id0), poseKind);
            }
            else
            {
                var sp = SpriteRegistry.Frame("monster." + id0, "idle", 0);
                var c = GUI.color;
                if (!d.Caught) GUI.color = new Color(0, 0, 0, 0.85f); // 못 잡은 괴물은 그림자로
                CalmHud.DrawSprite(portrait, sp);
                GUI.color = c;
            }

            float tx = portrait.xMax + 10 * s, tw = r.xMax - tx - 10 * s;
            Hud.Label(new Rect(tx, portrait.y, tw, 18 * s), NumberText(id0) + "  " + (d.Caught ? HintText.MonsterName(id0) : "???"), Hud.Style(12, TextAnchor.UpperLeft, true));
            // 등급 별(★1~6)과 이름. 별 수가 곧 달래기 난이도라 못 만난 라비도 미리 보여 준다(시험 소감: 등급마다 차이가 보여야 함).
            // 별빛 숲 ★6 별라비 4종(12-20)도 전설로 적는다(깊은 숲에서만 만나는 마지막 목표라).
            string kind = spec.IsLegend || (spec.GroveOnly && spec.Grade >= 6) ? Hud.Text("dex.legend", "전설의 라비") : spec.IsTrailBoss ? Hud.Text("dex.boss", "흔적 우두머리") : spec.IsFierce ? Hud.Text("dex.fierce", "사나운 라비")
                : spec.IsRare ? Hud.Text("dex.rare", "드문 라비") : GradeName(spec.Grade);
            string tag = GradeStars(spec.Grade) + "  " + kind;
            Hud.Label(new Rect(tx, portrait.y + 18 * s, tw, 16 * s), tag, Hud.Style(11));
            float abilityBottom = 0f;
            if (d.Caught)
            {
                // 능력 글은 언어마다 줄 수가 달라 높이를 재서 놓고, 아래 줄은 초상과 이 글 중 더 아래부터 시작한다.
                string ability = HintText.AbilityText(id0);
                var abilityStyle = Hud.Style(11);
                float ah = Hud.TextHeight(ability, abilityStyle, tw);
                Hud.Label(new Rect(tx, portrait.y + 34 * s, tw, ah), ability, abilityStyle);
                abilityBottom = portrait.y + 34 * s + ah;
            }

            detailLines.Clear();
            if (d.Caught)
            {
                detailLines.Add(HintText.MonsterDescription(id0));
                detailLines.Add(Hud.Format("dex.where", "나오는 곳: {0}", Habitats(spec)));
                if (spec.Habitats.Length > 0 && !spec.IsLegend)
                    detailLines.Add(Hud.Format("dex.set_progress", "서식지 모으기: {0}", SetProgress(save, spec)));
                detailLines.Add(Hud.Format("dex.when", "때: {0} · 날씨: {1}",
                    spec.Times.Length > 0 ? HintText.Times(spec.Times) : Hud.Text("dex.any", "언제나"),
                    spec.Weathers.Length > 0 ? HintText.Weathers(spec.Weathers) : Hud.Text("dex.any", "언제나")));
                if (spec.RequiredCompanionId != null)
                    detailLines.Add(Hud.Format("dex.needs_companion", "함께 가야 할 동료: {0}", HintText.MonsterName(spec.RequiredCompanionId)));
                if (spec.RequiredArea != RanchArea.None)
                    detailLines.Add(Hud.Format("dex.needs_area", "목장에 있어야 할 구역: {0}", HintText.AreaName(spec.RequiredArea)));
                // 특별 궁합 단서: 이룬 뒤에는 짝과 곡을, 그 전에는 "짝이 있다"는 것만(누구인지는 이웃·목장 합주·수수께끼로 찾는다).
                var special = BandSongUnlocks.SpecialWith(id0);
                if (special != null)
                    detailLines.Add(save.FoundSpecialCombos.Contains(special.Id)
                        ? Hud.Format("dex.band_pair", "무대 짝: {0} · {1}", HintText.MonsterName(BandSongUnlocks.PartnerOf(special, id0)), Hud.Text(BandSongBook.Get(special.Song).NameKey, ""))
                        : Hud.Text("dex.band_pair_unknown", "무대에서 함께 노래할 짝이 있는 것 같아요"));
            }
            // 못 만난 라비: 아래 줄들이 힌트라는 것을 제목으로 알린다(목록의 "힌트 n개"와 짝).
            if (!d.Caught && hintCounts[selected] > 0) detailLines.Add(Hud.Text("dex.hint_heading", "알아낸 힌트"));
            if (d.KnowsInstrument)
                detailLines.Add(Hud.Format("dex.instrument", "좋아하는 악기: {0}", HintText.InstrumentName(spec.LikedInstrument)));
            // 달래며 알아낸 취향과 좋아하는 가락(몸짓 방식). 도감 창은 메뉴라 글을 그때그때 만든다.
            if (d.CalmTastes != null && d.CalmTastes.Count > 0)
            {
                var names = new List<string>();
                foreach (int t in d.CalmTastes) if (TamingStarRules.TasteShown((TasteCue)t)) names.Add(GestureCalmHud.TasteName((TasteCue)t));
                if (names.Count > 0) detailLines.Add(Hud.Format("dex.calm_tastes", "알아낸 취향: {0}", string.Join(", ", names)));
            }
            if (d.FoundMotifs != null)
            {
                foreach (int m in d.FoundMotifs)
                {
                    var motif = new PhraseKind[3];
                    GestureRules.FavoriteMotif(id0, (Mood)m, motif);
                    detailLines.Add(HintText.MoodName((Mood)m) + " · " + GestureCalmHud.MotifLine(id0, motif));
                }
            }
            if (!d.Caught)
            {
                if (hintCounts[selected] == 0)
                    detailLines.Add(Hud.Text("dex.unknown", "아직 아무것도 몰라요. 서식지의 흔적을 살펴보세요."));
                DexOrderRules.VisibleHints(d, spec, hintKeys);
                foreach (var key in hintKeys)
                    detailLines.Add("· " + HintFromKey(spec, key));
            }

            // 아래 글 줄은 자세히 칸 안에서만 그리고, 넘치면 마우스 휠로 굴려 본다(긴 설명이 창 밖으로 뚫고 나간 버그, 12-17).
            float top = Mathf.Max(portrait.yMax, abilityBottom) + 8 * s;
            var view = new Rect(dx, top, dw, detailSection.yMax - 4 * s - top);
            DrawDetailLines(view, s);

            // 아래 줄: 다른 창(마을 건물 창)처럼 오른쪽 끝에 키 안내를 모은다. 너비를 먼저 재서 창 안에 들어오게.
            string pickKey = PlayInput.KeyName("Move"), pickText = Hud.Text("dex.key.pick", "고르기"), closeText = Hud.Text("dex.key.close", "닫기");
            string sortKey = PlayInput.KeyName("Interact"), sortText = Hud.Text("dex.key.sort", "순서 바꾸기");
            float keysW = Hud.KeyCapWidth(pickKey, pickText) + 14 * s + Hud.KeyCapWidth(sortKey, sortText) + 14 * s + Hud.KeyCapWidth("Esc", closeText);
            float ky = r.yMax - 28 * s;
            float kx = Hud.KeyCap(r.xMax - 14 * s - keysW, ky, pickKey, pickText);
            kx = Hud.KeyCap(kx, ky, sortKey, sortText, ClickAction.Interact);
            Hud.KeyCap(kx, ky, "Esc", closeText, ClickAction.Back);
        }

        /// <summary>제목 줄 오른쪽 끝의 차례 고르기 단추 둘. 지금 차례가 금빛이다.</summary>
        private static void DrawSortButtons(Rect r, float s, DexSort now)
        {
            string byCollected = Hud.Text("dex.sort.collected", "모은 순"), byNumber = Hud.Text("dex.sort.number", "번호순");
            float pad = 20 * s, h = 20 * s, y = r.y + 7 * s;
            float w2 = Mathf.Round(BrambleSong.Village.VillageGui.TextWidth(byNumber) + pad);
            float w1 = Mathf.Round(BrambleSong.Village.VillageGui.TextWidth(byCollected) + pad);
            float x2 = r.xMax - 10 * s - w2, x1 = x2 - 4 * s - w1;
            if (BrambleSong.Village.VillageGui.Button(new Rect(x1, y, w1, h), byCollected, true, now == DexSort.Collected)) SetSort(DexSort.Collected);
            if (BrambleSong.Village.VillageGui.Button(new Rect(x2, y, w2, h), byNumber, true, now == DexSort.Number)) SetSort(DexSort.Number);
        }

        /// <summary>
        /// 목록 한 줄: 번호 + 아는 만큼의 모습. 힌트를 얻은 라비가 작은 점 하나로만 달라 눈에 안 띄던 것을 고쳤다(사용자 지적).
        /// 이름은 테이밍하기 전까지 숨긴다.
        /// </summary>
        private static void DrawRow(Rect row, float s, string id, DexEntry dex, int hints)
        {
            if (Event.current.type != EventType.Repaint) return;
            var knowledge = DexOrderRules.KnowledgeOf(dex, hints);
            float x = row.x + 8 * s; // 고른 줄의 왼쪽 금색 막대(6칸) 옆부터
            UiSkin.Label(new Rect(x, row.y, 24 * s, row.height), NumberText(id), Hud.Style(10, TextAnchor.MiddleLeft), UiSkin.Dim);
            x += 24 * s;
            var picture = new Rect(x, row.y + s, RowPicture * s, row.height - 2 * s);
            x += (RowPicture + 5) * s;
            float right = row.xMax - 4 * s;
            if (knowledge == DexKnowledge.Unknown)
            {
                // 모르는 라비는 그림 자리까지 비워 힌트를 얻은 줄과 한눈에 갈리게 한다.
                UiSkin.Label(new Rect(x, row.y, right - x, row.height), "???", Hud.Style(11, TextAnchor.MiddleLeft), UiSkin.Dim);
                return;
            }
            var old = GUI.color;
            if (knowledge == DexKnowledge.Hinted) GUI.color = new Color(0f, 0f, 0f, 0.8f); // 그림자
            DrawRowPicture(picture, SpriteRegistry.Frame("monster." + id, "idle", 0));
            GUI.color = old;
            if (knowledge == DexKnowledge.Caught)
            {
                Hud.Label(new Rect(x, row.y, right - x, row.height), HintText.MonsterName(id), Hud.Style(11, TextAnchor.MiddleLeft, true));
                return;
            }
            if (DexOrderRules.HasNewHint(dex, hints))
            {
                // 아직 펼쳐 보지 않은 힌트: 오른쪽 끝에 작은 딱지.
                string tag = Hud.Text("dex.hint_new", "새");
                var ts = Hud.Style(10, TextAnchor.MiddleCenter, true);
                float w = Hud.TextWidth(tag, ts) + 10 * s, h = 15 * s;
                var pill = new Rect(right - w, row.y + (row.height - h) / 2, w, h);
                UiSkin.Round(pill, h / 2, UiSkin.Accent);
                UiSkin.Label(pill, tag, ts, UiSkin.TextOnDark);
                right = pill.x - 3 * s;
            }
            UiSkin.Label(new Rect(x, row.y, right - x, row.height), Hud.Format("dex.hint_count", "힌트 {0}개", hints), Hud.Style(11, TextAnchor.MiddleLeft), UiSkin.Accent);
        }

        /// <summary>
        /// 줄 안의 작은 라비 그림을 칸에 꼭 맞게 그린다. 공용 CalmHud.DrawSprite는 정수·절반 배율로만 줄여서,
        /// 낮은 줄에서는 키 큰 라비(꿀곰 등)만 절반 크기로 떨어져 콩알처럼 보였다.
        /// </summary>
        private static void DrawRowPicture(Rect box, Sprite sp)
        {
            if (sp == null || sp.texture == null) return;
            var tr = sp.textureRect;
            float k = Mathf.Min(box.width / tr.width, box.height / tr.height);
            float w = Mathf.Round(tr.width * k), h = Mathf.Round(tr.height * k);
            var dst = new Rect(Mathf.Round(box.center.x - w / 2), Mathf.Round(box.center.y - h / 2), w, h);
            var tex = sp.texture;
            GUI.DrawTextureWithTexCoords(dst, tex, new Rect(tr.x / tex.width, tr.y / tex.height, tr.width / tex.width, tr.height / tex.height));
        }

        /// <summary>세 자리 도감 번호("007"). 메뉴라 그릴 때 만든다.</summary>
        private static string NumberText(string id) { return DexNumbers.Of(id).ToString("000"); }

        /// <summary>
        /// 글 줄들을 view 칸 안에만 그린다. 다 들어가지 않으면 휠로 굴리고 오른쪽에 막대를 보인다.
        /// 다른 라비를 고르면 맨 위로 돌아간다.
        /// </summary>
        private static void DrawDetailLines(Rect view, float s)
        {
            if (view.height <= 0) return;
            var st = Hud.Style(11);
            if (detailScrollFor != selected) { detailScrollFor = selected; detailScroll = 0f; }
            float textW = view.width - 8 * s; // 굴림 막대 자리
            float total = 0;
            for (int i = 0; i < detailLines.Count; i++) total += Hud.TextHeight(detailLines[i], st, textW) + 3 * s;
            float max = DexScrollRules.MaxOffset(total, view.height);
            var ev = Event.current;
            if (ev.type == EventType.ScrollWheel && view.Contains(ev.mousePosition) && max > 0)
            {
                detailScroll = DexScrollRules.Step(detailScroll, ev.delta.y, 18 * s, max);
                ev.Use();
            }
            detailScroll = Mathf.Clamp(detailScroll, 0, max);
            // GUI.BeginGroup이 칸 밖 글을 잘라 준다(그룹 안 좌표는 칸 왼쪽 위가 0).
            GUI.BeginGroup(view);
            HudZones.BeginAllowEdge(); // 칸 안 좌표 + 밖은 잘려 안 보인다
            float y = -detailScroll;
            for (int i = 0; i < detailLines.Count; i++)
            {
                float h = Hud.TextHeight(detailLines[i], st, textW);
                if (y + h > 0 && y < view.height) Hud.Label(new Rect(0, y, textW, h), detailLines[i], st);
                y += h + 3 * s;
            }
            HudZones.EndAllowEdge();
            GUI.EndGroup();
            if (max > 0)
            {
                var track = new Rect(view.xMax - 3 * s, view.y, 3 * s, view.height);
                Hud.Fill(track, UiSkin.BarEmpty);
                float th = Mathf.Max(12 * s, track.height * view.height / total);
                Hud.Fill(new Rect(track.x, track.y + (track.height - th) * detailScroll / max, track.width, th), UiSkin.WoodLight);
            }
        }

        private static string Habitats(MonsterSpec spec)
        {
            // 별빛 숲 라비(12-20)는 서식지가 아니라 별빛 숲에서만 나온다.
            if (spec.GroveOnly) return Hud.Text("region.observatory.name", "별빛 천문대 숲");
            var parts = new string[spec.Habitats.Length];
            for (int i = 0; i < parts.Length; i++) parts[i] = HintText.HabitatName(spec.Habitats[i]);
            return string.Join(", ", parts);
        }

        /// <summary>"숲속 빈터 3/9 · 샘가 8/8 ★"처럼 이 괴물이 사는 서식지마다 모은 수. 도감은 메뉴라 그릴 때 만든다.</summary>
        private static string SetProgress(SaveData save, MonsterSpec spec)
        {
            var parts = new string[spec.Habitats.Length];
            for (int i = 0; i < parts.Length; i++)
            {
                int caught, total;
                CollectionRules.Progress(save, spec.Habitats[i], out caught, out total);
                parts[i] = HintText.HabitatName(spec.Habitats[i]) + " " + caught + "/" + total + (caught >= total ? " ★" : "");
            }
            return string.Join(" · ", parts);
        }

        private static string HintFromKey(MonsterSpec spec, string key)
        {
            switch (key)
            {
                case "hint.wrong_time": return HintText.Describe(spec, AbsenceReason.WrongTime);
                case "hint.wrong_weather": return HintText.Describe(spec, AbsenceReason.WrongWeather);
                case "hint.needs_companion": return HintText.Describe(spec, AbsenceReason.NeedsCompanion);
                case "hint.needs_area": return HintText.Describe(spec, AbsenceReason.NeedsRanchArea);
                case "hint.needs_all_friends": return HintText.Describe(spec, AbsenceReason.NeedsAllFriends);
                case "hint.too_shallow": return HintText.Describe(spec, AbsenceReason.TooShallow);
                case "hint.needs_instrument": return Hud.Text("hint.needs_instrument", "가진 악기로는 반응이 없었어요. 다른 악기가 필요해요.");
                default: return Hud.Text("hint.fled_today", "오늘은 놀라서 숨어 버렸어요");
            }
        }

        private static readonly string[] StarsByGrade = { "★", "★★", "★★★", "★★★★", "★★★★★", "★★★★★★" };

        /// <summary>등급(1~6)의 별 글자. 표에서 꺼내 매번 만들지 않는다. ★6 = 주인(흔적 우두머리 등, 12-18).</summary>
        public static string GradeStars(int grade)
        {
            return StarsByGrade[Mathf.Clamp(grade, 1, StarsByGrade.Length) - 1];
        }

        private static string GradeName(int grade)
        {
            switch (grade)
            {
                case 1: return Hud.Text("dex.grade.1", "흔한 라비");
                case 2: return Hud.Text("dex.grade.2", "보통 라비");
                case 3: return Hud.Text("dex.grade.3", "귀한 라비");
                default: return Hud.Text("dex.rare", "드문 라비");
            }
        }
    }
}
