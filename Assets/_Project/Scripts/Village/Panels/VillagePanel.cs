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

        public SaveData Save { get { return Root.Save; } }

        public void Commit(bool worldChanged = false)
        {
            Root.StoreSave();
            if (worldChanged && WorldChanged != null) WorldChanged();
        }
    }

    public abstract class VillagePanel
    {
        protected readonly VillageContext Ctx;
        protected int Tab;
        private Vector2 scroll;

        /// <summary>두 번 눌러야 하는 버튼(팔기, 하루 끝내기)의 첫 누름 표시. 다른 것을 누르면 풀린다.</summary>
        protected string PendingConfirm;

        protected VillagePanel(VillageContext ctx)
        {
            Ctx = ctx;
        }

        public abstract string Title { get; }

        /// <summary>탭 이름들. 탭이 하나면 null.</summary>
        protected virtual string[] Tabs { get { return null; } }

        public virtual void Open()
        {
            Tab = 0;
            scroll = Vector2.zero;
            PendingConfirm = null;
        }

        /// <summary>창 전체를 그린다: 제목줄, 탭, 내용(넘치면 굴려 보기), 닫기 안내.</summary>
        public void Draw(Rect area, out bool closeRequested)
        {
            closeRequested = false;
            float s = VillageGui.S;
            Hud.Box(area, 0.92f);
            VillageGui.Label(new Rect(area.x + 10 * s, area.y + 6 * s, area.width - 104 * s, 20 * s), Title, 14, TextAnchor.MiddleLeft, true);
            if (VillageGui.Button(new Rect(area.xMax - 92 * s, area.y + 6 * s, 84 * s, 18 * s), VillageText.Get("village.close", "닫기 (Esc)")))
                closeRequested = true;

            float y = area.y + 30 * s;
            var tabs = Tabs;
            if (tabs != null)
            {
                float x = area.x + 10 * s;
                for (int i = 0; i < tabs.Length; i++)
                {
                    float w = 80 * s;
                    if (VillageGui.Button(new Rect(x, y, w, 18 * s), tabs[i], true, Tab == i) && Tab != i)
                    {
                        Tab = i;
                        AudioService.PlaySfx(SoundKeys.UiTab);
                        scroll = Vector2.zero;
                        PendingConfirm = null;
                    }
                    x += w + 4 * s;
                }
                y += 24 * s;
            }

            var content = new Rect(area.x + 10 * s, y, area.width - 20 * s, area.yMax - y - 8 * s);
            float h = ContentHeight(content.width);
            if (h > content.height)
            {
                scroll = GUI.BeginScrollView(content, scroll, new Rect(0, 0, content.width - 16 * s, h));
                DrawContent(new Rect(0, 0, content.width - 16 * s, h));
                GUI.EndScrollView();
            }
            else
            {
                DrawContent(content);
            }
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
