// 역할: 무대 창의 "테두리·이펙트" 탭. 맨 위 단추 둘로 테두리(FrameSection)와 노트 이펙트(BurstSection)를 오간다.
// 붙이는 곳: 없음 (일반 C# 클래스). StagePanel이 그린다.
// 왜 탭 하나에 모으나: 둘 다 겉모습만 바꾸는 꾸미기다. 탭을 하나 더 늘리면 처음 보는 사람이 무엇이 먼저인지 모른다.
using BrambleSong.Audio;
using BrambleSong.Logic.Sound;
using UnityEngine;

namespace BrambleSong.Village
{
    public sealed class LookSection
    {
        private const float SwitchW = 110, SwitchH = 24, Top = 4 + SwitchH + 2;

        private readonly FrameSection frames = new FrameSection();
        private readonly BurstSection bursts = new BurstSection();
        private bool showBursts;

        public float Height { get { return Top + (showBursts ? BurstSection.Height : FrameSection.Height); } }

        public void Open()
        {
            showBursts = false;
            frames.Open();
            bursts.Open();
        }

        public void Close()
        {
            frames.Close();
            bursts.Close();
        }

        public void Draw(Rect r, VillageContext ctx)
        {
            float s = VillageGui.S;
            bool was = showBursts;
            if (VillageGui.Button(new Rect(r.x + 4 * s, r.y + 4 * s, SwitchW * s, SwitchH * s), VillageText.Get("look.frame", "테두리"), true, !showBursts)) showBursts = false;
            if (VillageGui.Button(new Rect(r.x + (4 + SwitchW + 6) * s, r.y + 4 * s, SwitchW * s, SwitchH * s), VillageText.Get("look.burst", "노트 이펙트"), true, showBursts)) showBursts = true;
            if (was != showBursts) AudioService.PlaySfx(SoundKeys.UiTab);
            var body = new Rect(r.x, r.y + Top * s, r.width, r.height - Top * s);
            // 바뀐 프레임에도 누르기 전 칸을 그린다: 한 이벤트 안에서 그리는 칸 수가 달라지지 않게.
            if (was) bursts.Draw(body, ctx);
            else frames.Draw(body, ctx);
        }
    }
}
