// 역할: 지도의 "나들이 채비" 전체를 맡는다. 지도 위쪽 칸, 창 여닫기, 저장.
// 붙이는 곳: 없음(평범한 클래스). MapScreen이 하나 들고 Update와 Draw를 부른다. 지도 코드에는 부르는 줄만 남긴다.
using BrambleSong.Audio;
using BrambleSong.Logic;
using BrambleSong.Logic.Sound;
using BrambleSong.UI;
using UnityEngine;

namespace BrambleSong
{
    public sealed class OutingDesk
    {
        private readonly OutingPicker picker = new OutingPicker();
        private bool open, available, ready, ring;
        private int builtFor = int.MinValue;
        private Language builtLang;
        private string chipText;

        public bool IsOpen { get { return open; } }
        public bool CanOpen { get { return available; } }
        /// <summary>바로 챙길 것이 있는지(도움말 카드가 물어본다).</summary>
        public bool Ready { get { return available && ready; } }

        /// <summary>칸 글과 테. 챙긴 것·부품·언어가 달라질 때만 다시 만든다.</summary>
        public void Refresh(SaveData save)
        {
            var lang = BrambleSong.Localization.Loc.Current;
            int key = save.LevelOf(BuildingId.Ranch);
            foreach (int i in OutingRules.List(save)) key = key * 7 + i + 1;
            foreach (var i in OutingRules.All) key = unchecked(key * 31 + RanchWorkRules.PartCount(save, OutingRules.CostOf(i).Kind));
            if (key == builtFor && lang == builtLang) return;
            builtFor = key;
            builtLang = lang;
            available = OutingRules.Available(save);
            if (!available) return;
            ready = false;
            bool lacking = false;
            foreach (var i in OutingRules.All)
            {
                var c = OutingRules.CostOf(i);
                bool enough = RanchWorkRules.PartCount(save, c.Kind) >= c.Amount;
                if (OutingRules.Packed(save, i)) lacking |= !enough;
                else ready |= enough;
            }
            int packed = OutingRules.List(save).Count;
            // 챙긴 것을 못 쓰게 되면 칸에서 바로 알린다. 숲에 가서야 알면 헛걸음이다.
            chipText = lacking ? Hud.Text("outing.chip_short", "채비: 부품 모자람") : Hud.Format("outing.chip", "나들이 채비 {0}/{1}", packed, OutingRules.MaxPacked);
            ring = ready && packed < OutingRules.MaxPacked || lacking;
        }

        public void Open()
        {
            if (!available) return;
            picker.Open();
            open = true;
            AudioService.PlaySfx(SoundKeys.UiOpen);
        }

        /// <summary>창이 떠 있는 동안 지도 대신 부른다.</summary>
        public void Update(SaveData save)
        {
            switch (picker.Update(save))
            {
                case OutingPick.Toggle:
                    var item = picker.Current;
                    if (!OutingRules.Toggle(save, item))
                    {
                        AudioService.PlaySfx(SoundKeys.UiError); // 까닭은 창 아래에 늘 적혀 있다
                        break;
                    }
                    GameRoot.Instance.StoreSave();
                    AudioService.PlaySfx(OutingRules.Packed(save, item) ? SoundKeys.Gather : SoundKeys.UiClose);
                    PlayJournal.Write("채비", (OutingRules.Packed(save, item) ? "챙김 " : "뺌 ") + item);
                    picker.Refresh();
                    break;
                case OutingPick.Close:
                    PauseService.ConsumeEsc();
                    open = false;
                    Refresh(save);
                    AudioService.PlaySfx(SoundKeys.UiClose);
                    PictureCache.ReleaseAll(); // 도구 그림은 닫으면 메모리에서 내린다
                    break;
            }
        }

        public void Draw(SaveData save) { if (open) picker.Draw(save); }

        /// <summary>지도 안내 줄 오른쪽, 마중 자리 칸 왼쪽의 채비 칸. 칸 왼쪽 끝 x를 돌려준다.</summary>
        public float DrawChip(float right, float y, float s)
        {
            if (!available || chipText == null) return right;
            string key = PlayInput.KeyName("Party");
            float w = WelcomeDesk.ChipWidth(chipText, key, s);
            var r = new Rect(right - w, y, w, WelcomeDesk.ChipH * s);
            bool hover = r.Contains(Event.current.mousePosition);
            Hud.Box(r, 1f);
            WelcomeDesk.DrawChipBody(r, s, chipText, key, hover, hover || ring, UiIcon.Leaf);
            if (GUI.Button(r, GUIContent.none, GUIStyle.none)) PlayInput.Click(ClickAction.Party);
            return r.x;
        }

        public void Dispose()
        {
            if (open) PictureCache.ReleaseAll();
            open = false;
        }
    }
}
