// 역할: 지도의 "마중 자리" 전체를 맡는다. 지도 위쪽 칸, 초대 창 여닫기, 저장, 지금 와 있는 라비 알림 글.
// 붙이는 곳: 없음(평범한 클래스). MapScreen이 하나 들고 Update와 Draw를 부른다. 지도 코드에는 부르는 줄만 남긴다.
using BrambleSong.Art;
using BrambleSong.Audio;
using BrambleSong.Logic;
using BrambleSong.Logic.Sound;
using BrambleSong.UI;
using UnityEngine;

namespace BrambleSong
{
    public sealed class WelcomeDesk
    {
        public const int ChipH = 20;
        private readonly WelcomePicker picker = new WelcomePicker();
        private bool open;

        // 지도에 있는 동안 바뀌는 것(차린 자리, 시간대, 언어)이 달라질 때만 다시 센다. 초대할 라비 찾기는 모든 종을 훑는다.
        private int builtFor = int.MinValue;
        private Language builtLang;
        private string chipText, nowText;
        private bool available, ready;

        public bool IsOpen { get { return open; } }

        /// <summary>지금 가면 초대한 라비를 만나는 지역 알림. 없으면 null. 지도 안내 줄이 평소 글 대신 보여 준다(잊고 다른 곳에 가지 않게).</summary>
        public string NowText { get { return nowText; } }

        /// <summary>마중 자리를 쓸 수 있는지(지도를 열 때 튜토리얼 카드가 물어본다).</summary>
        public bool Ready { get { return available && ready; } }

        public void Refresh(GameRoot root, TimeSlot slot)
        {
            var save = root.Save;
            var lang = BrambleSong.Localization.Loc.Current;
            int key = save.Day * 31 + (int)slot;
            foreach (var w in WelcomeRules.List(save)) key = unchecked(key * 31 + w.SpeciesId.GetHashCode());
            key = unchecked(key * 31 + root.Day.FledToday.Count);
            if (key == builtFor && lang == builtLang) return;
            builtFor = key;
            builtLang = lang;
            available = WelcomeRules.Available(save);
            ready = false;
            nowText = null;
            if (!available) return;
            foreach (var o in WelcomeRules.Options(save)) if (o.Block == WelcomeBlock.None) ready = true;
            chipText = Hud.Format("welcome.chip", "마중 자리 {0}/{1}", WelcomeRules.List(save).Count, WelcomeRules.Slots(save));
            var ctx = HabitatController.MakeContext(root, slot);
            foreach (var w in WelcomeRules.List(save))
            {
                if (WelcomeRules.StateOf(w, ctx, slot) != WelcomeState.Here) continue;
                nowText = Hud.Format("welcome.map_now", "지금은 {0}. 초대한 {1}이(가) {2} {3}에 와 있어요!", HintText.TimeName(slot), WelcomeText.Name(save, w.SpeciesId),
                    HintText.HabitatName((HabitatId)w.Habitat), Hud.Text(ZoneRules.NameKey((HabitatId)w.Habitat, w.Zone), ""));
                break;
            }
        }

        public bool CanOpen { get { return available; } }

        public void Open(SaveData save)
        {
            if (!available) return;
            picker.Open(save);
            open = true;
            AudioService.PlaySfx(SoundKeys.UiOpen);
        }

        /// <summary>창이 떠 있는 동안 지도 대신 부른다.</summary>
        public void Update(SaveData save)
        {
            var o = picker.Current;
            switch (picker.Update(save))
            {
                case WelcomePick.Place:
                    if (WelcomeRules.Place(save, o.Spec.Id, picker.Lumi) == null) break;
                    GameRoot.Instance.StoreSave();
                    AudioService.PlaySfx(SoundKeys.BuildDone);
                    PlayJournal.Write("마중자리", "차림 " + o.Spec.Id + " " + o.Habitat + " " + (o.Zone + 1) + "구역" + (picker.Lumi ? " 루미" : ""));
                    picker.Reload(save, o.Spec.Id);
                    break;
                case WelcomePick.Clear:
                    if (!WelcomeRules.Clear(save, WelcomeRules.Of(save, o.Spec.Id))) break;
                    GameRoot.Instance.StoreSave();
                    AudioService.PlaySfx(SoundKeys.UiClose);
                    PlayJournal.Write("마중자리", "치움 " + o.Spec.Id);
                    picker.Reload(save, o.Spec.Id);
                    break;
                case WelcomePick.Close:
                    PauseService.ConsumeEsc();
                    open = false;
                    AudioService.PlaySfx(SoundKeys.UiClose);
                    PictureCache.ReleaseAll(); // 라비 그림은 닫으면 메모리에서 내린다
                    break;
            }
        }

        public void Draw(SaveData save) { if (open) picker.Draw(save); }

        /// <summary>지도 안내 줄 오른쪽 끝의 마중 자리 칸. 빈 자리가 있고 바로 초대할 수 있으면 테를 둘러 알린다. 칸 왼쪽 끝 x를 돌려준다.</summary>
        public float DrawChip(float right, float y, float s)
        {
            if (!available) return right;
            string key = PlayInput.KeyName("Instrument");
            float w = ChipWidth(chipText, key, s);
            var r = new Rect(right - w, y, w, ChipH * s);
            bool hover = r.Contains(Event.current.mousePosition);
            Hud.Box(r, 1f);
            DrawChipBody(r, s, chipText, key, hover, hover || ready);
            if (GUI.Button(r, GUIContent.none, GUIStyle.none)) PlayInput.Click(ClickAction.Instrument);
            return r.x;
        }

        private static float KeyW(string key, float s) { return Mathf.Max(18 * s, Hud.TextWidth(key, Hud.Style(11, TextAnchor.MiddleLeft)) + 10 * s); }

        public static float ChipWidth(string text, string key, float s)
        {
            return Mathf.Ceil(Hud.TextWidth(text, Hud.Style(11, TextAnchor.MiddleLeft))) + KeyW(key, s) + 46 * s;
        }

        /// <summary>칸 안쪽(아이콘, 글, 키). 나들이 채비 칸과 도움말 카드도 같은 모양을 쓴다.</summary>
        public static void DrawChipBody(Rect r, float s, string text, string key, bool hover, bool ring, UiIcon icon = UiIcon.Heart)
        {
            float keyW = KeyW(key, s);
            if (ring) UiSkin.RoundLine(new Rect(r.x + s, r.y + s, r.width - 2 * s, r.height - 2 * s), 4 * s, 1.5f * s, UiSkin.Accent);
            UiSkin.Icon(new Rect(r.x + 9 * s, r.y + 4 * s, 12 * s, 12 * s), icon, UiSkin.Accent);
            UiSkin.Label(new Rect(r.x + 26 * s, r.y, r.width - keyW - 38 * s, r.height), text, Hud.Style(11, TextAnchor.MiddleLeft), UiSkin.Text);
            var k = new Rect(r.xMax - keyW - 7 * s, r.y + 2 * s, keyW, 16 * s);
            UiSkin.KeyFaceRect(k, s, hover);
            UiSkin.Label(new Rect(k.x, k.y - s, k.width, k.height), key, Hud.Style(11, TextAnchor.MiddleCenter), UiSkin.Text);
        }

        public void Dispose()
        {
            if (open) PictureCache.ReleaseAll();
            open = false;
        }
    }
}
