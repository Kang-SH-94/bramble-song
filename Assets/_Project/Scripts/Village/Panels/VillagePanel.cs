// 역할: 마을 건물 창의 공통 틀(제목, 탭, 닫기)과 창들이 함께 쓰는 마을 상태(VillageContext).
// 붙이는 곳: 없음 (일반 C# 클래스). VillageScreen이 E를 누른 건물의 창을 열고 OnGUI에서 Draw를 부른다.
using System;
using BrambleSong.Audio;
using BrambleSong.Logic.Sound;
using BrambleSong.Logic;
using UnityEngine;

namespace BrambleSong.Village
{
    /// <summary>창들이 저장 값을 바꾼 뒤 부르는 곳. 바꾼 직후 저장해서 게임이 꺼져도 남게 한다.</summary>
    public sealed class VillageContext
    {
        public GameRoot Root;
        public Action<string> Toast;
        /// <summary>건물 레벨이나 목장 괴물이 바뀌면 마을 그림을 다시 놓는다.</summary>
        public Action WorldChanged;

        /// <summary>시험용 저장(공연 테스트). 있으면 진짜 저장 대신 이것을 쓰고, Commit은 파일에 쓰지 않는다.</summary>
        public SaveData TestSave;

        public SaveData Save { get { return TestSave ?? Root.Save; } }

        public void Commit(bool worldChanged = false)
        {
            if (TestSave != null) return; // 시험용 저장은 파일에 남기지 않는다
            Root.StoreSave();
            if (worldChanged && WorldChanged != null) WorldChanged();
        }
    }

    public abstract class VillagePanel
    {
        // 창 틀 칸 (논리 픽셀, 화면 배율 S를 곱해 쓴다). 시안: /mnt/project-files/village/ui/panel-all.png
        public const float Width = 640;
        private const float Pad = 10, HeaderHeight = 62, TabHeight = 20, FooterHeight = 26;

        protected readonly VillageContext Ctx;
        protected int Tab;
        private Vector2 scroll;

        /// <summary>두 번 눌러야 하는 버튼(팔기, 하루 끝내기)의 첫 누름 표시. 다른 것을 누르면 풀린다.</summary>
        protected string PendingConfirm;

        // 머리줄 글(가진 멜·재료, 레벨)은 저장 값이 바뀔 때만 다시 만든다(OnGUI는 한 프레임에 여러 번 불린다).
        private readonly string[] resourceTexts = new string[1 + CraftMaterials.Count];
        private string levelText, thumbKey;
        private int headerStamp = int.MinValue;

        protected VillagePanel(VillageContext ctx)
        {
            Ctx = ctx;
        }

        public abstract string Title { get; }

        /// <summary>이 창을 처음 열 때 띄울 도움말 신호. None이면 마을 첫 카드(건물마다 하는 일·짓기)를 띄운다.</summary>
        public virtual TutorialSignal HelpSignal { get { return TutorialSignal.None; } }

        /// <summary>머리줄에 레벨 칸을 보일 건물. 없으면(오두막) null.</summary>
        protected virtual BuildingId? HeaderBuilding { get { return null; } }

        /// <summary>머리줄 그림(레벨이 없는 창). 건물 창은 레벨에 맞는 건물 그림을 쓴다.</summary>
        protected virtual string HeaderThumb { get { return "building.cabin"; } }

        /// <summary>탭 이름들. 탭이 하나면 null.</summary>
        protected virtual string[] Tabs { get { return null; } }

        public virtual void Open()
        {
            Tab = 0;
            scroll = Vector2.zero;
            PendingConfirm = null;
            headerStamp = int.MinValue;
            if (Expanding != null) Expanding.Open();
        }

        /// <summary>창이 닫힐 때(Esc, E, 닫기 누름). 창 안에서 돌던 것(공연 소리 등)을 멈춘다.</summary>
        public virtual void OnClosed()
        {
            if (expandDrawn) PictureCache.ReleaseAll(); // 넓히기 화면이 읽은 큰 그림을 메모리에서 내린다
            expandDrawn = false;
        }

        // ---------- 짓기·넓히기 화면(모든 건물 공통) ----------

        /// <summary>지금 짓기·넓히기 칸을 보일 차례면 그 칸. 아니면 null. 건물 창이 정한다.</summary>
        protected virtual BuildingSection Expanding { get { return null; } }
        /// <summary>넓히기 화면에서 "부품 만들러 가기"로 갈 탭. 없으면(목장이 아니면) -1.</summary>
        protected virtual int JobsTab { get { return -1; } }
        protected bool ExpandOn { get { return BuildingSection.SceneEnabled && Expanding != null; } }
        private bool expandDrawn;

        protected void DrawExpand(out bool closeRequested)
        {
            closeRequested = false;
            // 일시정지 메뉴가 위에 떠 있으면 그 메뉴의 빈 곳을 눌러도 뒤의 단추가 눌리지 않게 한다.
            var ui = BrambleSong.UI.UiRoot.Instance;
            if (ui != null && ui.Top != null && (Event.current.isMouse || Event.current.type == EventType.ScrollWheel)) return;
            expandDrawn = true;
            switch (Expanding.DrawScreen(JobsTab >= 0))
            {
                case ExpandAction.Jobs: SelectTab(JobsTab); break;
                case ExpandAction.Leave: closeRequested = !StepBack(); break;
            }
        }

        /// <summary>닫기 키를 눌렀을 때 창 안에서 한 단계만 돌아가면 true(옷장 → 오두막). false면 창을 닫는다.</summary>
        public virtual bool StepBack()
        {
            if (!ExpandOn || Expanding.NotBuilt) return false;
            SelectTab(0); // 넓히기에서 그 건물의 첫 화면으로
            return true;
        }

        /// <summary>창이 열린 동안 매 프레임(키 읽기 등). 창 위에 다른 화면(곡 고르기, 도움말 카드)이 떠 있으면 부르지 않는다.</summary>
        public virtual void Tick() { }

        /// <summary>아래 줄 왼쪽(Esc 닫기 옆 빈 자리)에 이 창의 키 안내를 그린다. left·y는 화면 픽셀.</summary>
        protected virtual void DrawFooterHints(float left, float y) { }

        /// <summary>탭 줄 오른쪽 빈자리에 이 창만의 단추를 그린다(오두막의 "옷장 열기").</summary>
        protected virtual void DrawBesideTabs(Rect row) { }

        /// <summary>화면 전체를 쓰는 창인지(마을 HUD가 쉰다).</summary>
        public virtual bool FullScreen { get { return ExpandOn; } }

        /// <summary>내용에 맞춘 창 높이(화면 픽셀). 빈 곳이 크게 남지 않게 VillageScreen이 이 높이로 창을 잡는다.</summary>
        public float PreferredHeight(float width)
        {
            float s = VillageGui.S;
            return ContentTop() * s + ContentHeight(width - 2 * Pad * s) + (8 + FooterHeight) * s;
        }

        private float ContentTop()
        {
            return Pad + HeaderHeight + (Tabs != null ? TabHeight + 4 : 4);
        }

        /// <summary>창 전체를 그린다: 머리줄(건물 그림·이름·레벨·가진 것), 탭, 내용(넘치면 굴려 보기), 닫기 키.</summary>
        public virtual void Draw(Rect area, out bool closeRequested)
        {
            if (ExpandOn) { DrawExpand(out closeRequested); return; }
            closeRequested = false;
            float s = VillageGui.S;
            var save = Ctx.Save;
            RebuildHeader(save);
            VillageGui.Frame(area);

            // 머리줄: 건물 그림 칸, 이름, 레벨 칸
            var thumb = new Rect(area.x + Pad * s, area.y + Pad * s, 56 * s, 48 * s);
            VillageGui.Well(thumb);
            VillageGui.IconBottom(new Rect(thumb.x + 2 * s, thumb.y + 2 * s, thumb.width - 4 * s, thumb.height - 4 * s), thumbKey, 1);
            float tx = thumb.xMax + 10 * s;

            // 가진 멜·재료 (오른쪽 위): 하나씩 테 두른 칸(아이콘 + 숫자). 먼저 너비를 재서 제목 칸이 그만큼 비켜 가게 한다.
            float stripW = VillageGui.ChipBoxWidth(resourceTexts[0]) + 3 * s;
            for (int i = 1; i < resourceTexts.Length; i++)
                if (ShowsMaterial(save, i - 1)) stripW += VillageGui.ChipBoxWidth(resourceTexts[i]) + 3 * s;
            float cx = area.xMax - Pad * s - 4 * s - stripW;
            float stripLeft = cx;
            cx = VillageGui.ChipBox(cx, area.y + 12 * s, 20 * s, VillageGui.CoinIcon, resourceTexts[0]);
            for (int i = 0; i < CraftMaterials.Count; i++)
                if (ShowsMaterial(save, i)) cx = VillageGui.ChipBox(cx, area.y + 12 * s, 20 * s, VillageGui.MaterialIcon((CraftMaterial)i), resourceTexts[i + 1]);

            // 긴 이름(영어 "Instrument Workshop")은 재료 칸과 겹치지 않게 한 단계 작은 글씨로.
            float titleW = stripLeft - tx - 8 * s;
            int titleSize = VillageGui.TextWidth(Title, VillageGui.TitleSize, true) <= titleW ? VillageGui.TitleSize : VillageGui.BodySize + 2;
            VillageGui.Label(new Rect(tx, area.y + 10 * s, titleW, 26 * s), Title, titleSize, TextAnchor.MiddleLeft, true, VillageGui.Gold);
            if (HeaderBuilding.HasValue)
            {
                float px = VillageGui.Pips(tx + 2 * s, area.y + 44 * s, save.LevelOf(HeaderBuilding.Value), BuildingRules.MaxLevel);
                VillageGui.Label(new Rect(px + 4 * s, area.y + 39 * s, area.xMax - Pad * s - px - 4 * s, 18 * s), levelText, VillageGui.BodySize, TextAnchor.MiddleLeft, false, VillageGui.Dim);
            }

            // 탭: 고른 탭은 밝은 칸 + 위 금빛 선, 나머지는 어두운 칸. 탭 줄 밑에 선을 그어 내용 칸과 나눈다.
            float y = area.y + (Pad + HeaderHeight) * s;
            var tabs = Tabs;
            if (tabs != null)
            {
                float x = area.x + (Pad + 2) * s;
                for (int i = 0; i < tabs.Length; i++)
                {
                    float w = Mathf.Max(72 * s, VillageGui.TextWidth(tabs[i]) + 24 * s);
                    var tr = new Rect(x, y, w, TabHeight * s);
                    if (Tab == i)
                    {
                        Hud.Fill(tr, UiSkin.Selected);
                        Hud.Fill(new Rect(tr.x, tr.y, tr.width, 2 * s), VillageGui.Gold);
                        VillageGui.Label(tr, tabs[i], VillageGui.BodySize, TextAnchor.MiddleCenter, true, VillageGui.Gold);
                    }
                    else
                    {
                        var tb = new Rect(tr.x, tr.y + 3 * s, tr.width, tr.height - 3 * s);
                        Hud.Fill(tb, VillageGui.Paper);
                        VillageGui.Outline(tb, UiSkin.Line);
                        VillageGui.Label(tb, tabs[i], VillageGui.BodySize, TextAnchor.MiddleCenter, false, VillageGui.Dim);
                        if (GUI.Button(tr, GUIContent.none, GUIStyle.none))
                        {
                            SelectTab(i);
                        }
                    }
                    x += w + 4 * s;
                }
                DrawBesideTabs(new Rect(x + 8 * s, y - 3 * s, area.xMax - (Pad + 2) * s - x - 8 * s, TabHeight * s));
                y += TabHeight * s;
                Hud.Fill(new Rect(area.x + Pad * s, y - s, area.width - 2 * Pad * s, s), VillageGui.Gold);
            }
            else y += 4 * s;

            // 내용 칸 (판보다 어둡게 + 둘레 선)
            var paper = new Rect(area.x + Pad * s, y, area.width - 2 * Pad * s, area.yMax - y - FooterHeight * s);
            VillageGui.PaperBox(paper);
            var content = new Rect(paper.x, paper.y + 4 * s, paper.width, paper.height - 8 * s);
            DrawScrolled(content);

            DrawFooterHints(area.x + (Pad + 4) * s, area.yMax - 21 * s);
            // 아래 줄: [Esc] 닫기 (눌러도 닫힌다)
            if (VillageGui.KeyHintRight(area.xMax - (Pad + 4) * s, area.yMax - 21 * s, "Esc", VillageText.Get("village.close_short", "닫기")))
                closeRequested = true;
        }

        protected void SelectTab(int i)
        {
            Tab = i;
            AudioService.PlaySfx(SoundKeys.UiTab);
            scroll = Vector2.zero;
            PendingConfirm = null;
        }

        /// <summary>내용을 칸에 그린다. 넘치면 굴려 본다.</summary>
        protected void DrawScrolled(Rect content)
        {
            float s = VillageGui.S, h = ContentHeight(content.width);
            if (h <= content.height + 0.5f) { DrawContent(content); return; }
            scroll = GUI.BeginScrollView(content, scroll, new Rect(0, 0, content.width - 16 * s, h));
            HudZones.BeginAllowEdge(); // 굴리는 칸 안은 좌표가 칸 기준이고 밖은 잘려 안 보인다
            DrawContent(new Rect(0, 0, content.width - 16 * s, h));
            HudZones.EndAllowEdge();
            GUI.EndScrollView();
        }

        /// <summary>머리줄에 그 재료 칸을 그릴지: 목장에서만 나는 재료는 가진 뒤에만(제목 칸 자리를 덜 먹게, VillageTopBar와 같은 기준).</summary>
        private static bool ShowsMaterial(SaveData save, int i)
        {
            var m = (CraftMaterial)i;
            return !CraftMaterials.IsRanchOnly(m) || save.MaterialCount(m) > 0;
        }

        private void RebuildHeader(SaveData save)
        {
            int stamp = VillageGui.Stamp(save);
            if (stamp == headerStamp && thumbKey != null) return;
            headerStamp = stamp;
            resourceTexts[0] = save.Coins.ToString();
            for (int i = 0; i < CraftMaterials.Count; i++) resourceTexts[i + 1] = save.MaterialCount((CraftMaterial)i).ToString();
            if (HeaderBuilding.HasValue)
            {
                int level = save.LevelOf(HeaderBuilding.Value);
                levelText = level <= 0 ? VillageText.Get("village.not_built", "아직 짓지 않았어요") : VillageText.Format("village.level", "{0}레벨", level);
                thumbKey = VillageArt.BuildingKey(HeaderBuilding.Value, level);
            }
            else thumbKey = HeaderThumb;
        }

        /// <summary>내용 높이(굴려 보기를 켤지 정한다).</summary>
        protected abstract float ContentHeight(float width);

        protected abstract void DrawContent(Rect r);

        /// <summary>두 번 눌러야 하는 버튼. 첫 누름에는 confirmLabel로 바뀌고, 한 번 더 누르면 true.</summary>
        protected bool ConfirmButton(Rect r, string id, string label, string confirmLabel, bool enabled = true)
        {
            bool armed = PendingConfirm == id;
            if (!VillageGui.Button(r, armed ? confirmLabel : label, enabled, armed)) return false;
            if (armed) { PendingConfirm = null; return true; }
            PendingConfirm = id;
            AudioService.PlaySfx(SoundKeys.UiArm);
            return false;
        }
    }
}
