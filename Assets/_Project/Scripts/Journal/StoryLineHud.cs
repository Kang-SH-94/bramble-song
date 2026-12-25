// 역할: 화면 구석의 이야기 칸. 이야기 수첩에서 고른 이야기 하나의 제목과 지금 할 일을 작게 보여 준다. 누르면 수첩이 열린다.
// 붙이는 곳: 없음 (마을은 VillageScreen.DrawHud의 "다음 목표" 아래, 서식지는 HabitatScreen의 왼쪽 위 칸 아래에서 부른다).
// 왜: 며칠에 걸친 이야기는 지금 무엇을 하던 중인지 잊기 쉽다(사용자 12-22). 수첩에서 내릴 수 있다.
using System.Collections.Generic;
using BrambleSong.Localization;
using BrambleSong.Logic;
using UnityEngine;

namespace BrambleSong
{
    public sealed class StoryLineHud
    {
        private const float Width = 236f, Pad = 8f, IconW = 20f, RowH = 16f;
        /// <summary>진행을 다시 읽는 간격(초). 폭풍 날짜 계산이 난수를 새로 만들어서 매 프레임 읽지 않는다.</summary>
        private const float RefreshEvery = 0.5f;

        private readonly List<QuestStatus> buffer = new List<QuestStatus>();
        private float nextRefresh = -1f;
        private bool any, isNew;
        private QuestStatus shown;
        private Language lang = (Language)(-1);
        private string title, todo, newText;
        private StoryInfo info;
        private int shownSlot; // 나들이를 다녀오면 "몇 번 더"가 바뀐다
        private bool shownInHabitat;

        /// <summary>칸을 그리고 아래 끝 y를 돌려준다. 띄울 이야기가 없으면 그리지 않고 y 그대로.</summary>
        public float Draw(float x, float y, float s, SaveData save)
        {
            // 배치(Layout) 때만 다시 읽는다: 같은 프레임의 그리기 때 칸이 갑자기 생기거나 사라지지 않게.
            if (Event.current.type == EventType.Layout && (Time.unscaledTime >= nextRefresh || lang != Loc.Current || PauseClosed())) Read(save);
            if (!any) return y;

            var ts = Hud.Style(12, TextAnchor.MiddleLeft, true);
            var bs = Hud.Style(11, TextAnchor.UpperLeft);
            bool wrap = bs.wordWrap;
            bs.wordWrap = true;
            float tx = x + (Pad + IconW + 5) * s, tw = (Width - Pad * 2 - IconW - 5) * s;
            // 글 높이를 재서 칸을 늘린다: 일본어 한자처럼 키가 큰 글자도, 두 줄이 되는 긴 번역도 잘리지 않게.
            float th = Hud.TextHeight(todo, bs, tw);
            var box = new Rect(x, y, Width * s, (Pad * 2 + RowH + 2) * s + th);
            Hud.Box(box);
            UiParts.Icon(info.Icon, new Rect(x + Pad * s, y + Pad * s, IconW * s, IconW * s));
            float badge = 0f;
            if (isNew)
            {
                var ns = Hud.Style(10, TextAnchor.MiddleRight, true);
                string mark = newText;
                badge = Hud.TextWidth(mark, ns) + 4 * s;
                // 제목이 길어 "새 단서"와 한 줄에 못 들어가는 언어(영어)에서는 느낌표 하나로 줄인다(제목이 두 줄로 접혀 할 일 글을 덮지 않게).
                if (Hud.TextWidth(title, ts) > tw - badge) { mark = "!"; badge = Hud.TextWidth(mark, ns) + 4 * s; }
                UiSkin.Label(new Rect(box.xMax - Pad * s - badge, y + Pad * s, badge, RowH * s), mark, ns, UiSkin.Warn);
            }
            if (Hud.TextWidth(title, ts) > tw - badge) ts = Hud.Style(10, TextAnchor.MiddleLeft, true);
            UiSkin.Label(new Rect(tx, y + Pad * s, tw - badge, RowH * s), title, ts, UiSkin.Accent);
            UiSkin.Label(new Rect(tx, y + (Pad + RowH + 2) * s, tw, th), todo, bs, UiSkin.Text);
            bs.wordWrap = wrap; // 스타일은 여러 화면이 같이 쓴다
            Hud.ClickArea(box, ClickAction.Journal);
            return box.yMax;
        }

        // 수첩을 닫은 바로 그때 고른 것이 보이게 한다.
        private int seenCloses;
        private bool PauseClosed()
        {
            if (seenCloses == JournalScreen.CloseCount) return false;
            seenCloses = JournalScreen.CloseCount;
            return true;
        }

        private void Read(SaveData save)
        {
            nextRefresh = Time.unscaledTime + RefreshEvery;
            QuestStatus q;
            any = StoryJournalRules.Pinned(save, buffer, out q);
            if (!any) return;
            isNew = StoryJournalRules.IsNew(save, q);
            var root = GameRoot.Instance;
            int slot = root != null ? root.Day.NextSlot : 0;
            bool inHabitat = root != null && root.Current == GameScreen.Habitat;
            if (title != null && lang == Loc.Current && Same(q, shown) && slot == shownSlot && inHabitat == shownInHabitat) return;
            shown = q;
            shownSlot = slot;
            shownInHabitat = inHabitat;
            lang = Loc.Current;
            info = StoryJournalRules.Info(q.Id);
            title = Loc.Get(q.TitleKey);
            todo = QuestText.TodoWithTime(save, q, slot, inHabitat);
            newText = Loc.Get("journal.new");
        }

        private static bool Same(QuestStatus a, QuestStatus b)
        {
            return a.Id == b.Id && a.TodoKey == b.TodoKey && a.Count == b.Count && a.Habitat == b.Habitat;
        }
    }
}
