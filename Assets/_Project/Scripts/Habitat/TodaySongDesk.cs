// 역할: 지도의 "오늘의 노래" 전체를 맡는다. 지도 위쪽 칸과 처음 안내, 고르기 창과 부르기 화면을 여닫고, 부른 노래를 저장한다.
// 붙이는 곳: 없음(평범한 클래스). MapScreen이 하나 들고 Update와 Draw를 부른다. 지도 코드에는 부르는 줄만 남긴다.
using BrambleSong.Art;
using BrambleSong.Audio;
using BrambleSong.Logic;
using BrambleSong.Logic.Sound;
using BrambleSong.UI;
using BrambleSong.Village;
using UnityEngine;

namespace BrambleSong
{
    public sealed class TodaySongDesk
    {
        public const int ChipH = 28;
        private static readonly Color GuideShade = new Color(0.04f, 0.07f, 0.05f, 0.72f), GuideEdge = new Color32(255, 211, 94, 255);

        private readonly TodaySongPicker picker = new TodaySongPicker();
        private readonly TodaySongStage stage;
        private bool picking;

        // 지도 칸 글은 노래와 언어가 바뀔 때만 다시 만든다(매 프레임 글 합치기 금지).
        private string chipText;
        private int chipSong = int.MinValue;
        private Language chipLang;

        public TodaySongDesk(Transform host)
        {
            stage = new TodaySongStage(host)
            {
                Finished = Finish,
                DemoSeen = style =>
                {
                    TodaySongRules.MarkSeen(GameRoot.Instance.Save, TodaySongRules.DemoOf(style));
                    GameRoot.Instance.StoreSave();
                },
            };
        }

        /// <summary>고르기 창이나 부르기 화면이 떠 있는지. 그동안 지도는 키를 받지 않는다.</summary>
        public bool IsOpen { get { return picking || stage.IsOpen; } }
        /// <summary>부르기 화면이 떠 있는지(지도를 아예 그리지 않는다).</summary>
        public bool StageOpen { get { return stage.IsOpen; } }

        /// <summary>처음 안내(칸 짚어 주기)가 떠 있는지. 그동안 지도의 다른 단추는 눌리지 않는다.</summary>
        public bool GuideOn(SaveData save)
        {
            return !IsOpen && TodaySongRules.Available(save) && !TodaySongRules.Current(save).HasValue && !TodaySongRules.Seen(save, TodaySongGuide.Picker)
                && BrambleSong.Settings.GameSettings.Data.ShowTutorial;
        }

        /// <summary>안내가 떠 있을 때의 키: 노래 키면 고르기 창을 열고, 다른 키면 안내만 닫는다(지도를 쓰러 온 사람을 붙잡지 않는다).</summary>
        public void UpdateGuide(SaveData save)
        {
            if (PlayInput.SwitchInstrument) { Open(save); return; }
            if (!PlayInput.Interact && !PlayInput.Confirm && !PlayInput.Back && !PlayInput.Map) return;
            if (PlayInput.Back) PauseService.ConsumeEsc();
            EndGuide(save);
        }

        private static void EndGuide(SaveData save)
        {
            if (TodaySongRules.Seen(save, TodaySongGuide.Picker)) return;
            TodaySongRules.MarkSeen(save, TodaySongGuide.Picker);
            GameRoot.Instance.StoreSave();
        }

        public void Open(SaveData save)
        {
            if (!TodaySongRules.Available(save)) return;
            EndGuide(save);
            picker.Open(save);
            picking = true;
            AudioService.PlaySfx(SoundKeys.UiOpen);
        }

        /// <summary>창이 떠 있는 동안 지도 대신 부른다.</summary>
        public void Update(SaveData save)
        {
            if (stage.IsOpen)
            {
                bool sung = stage.Step == SingStageStep.Result;
                if (!stage.Update()) return;
                PauseService.ConsumeEsc();
                stage.Close();
                if (sung) ClosePictures(); // 다 불렀으면 지도로
                else picking = true;       // 그만뒀으면 고르기 창으로
                return;
            }
            switch (picker.Update(save))
            {
                case TodaySongPick.Sing:
                    bool demo = !TodaySongRules.Seen(save, TodaySongRules.DemoOf(SingBook.Of(picker.Song).Style));
                    picking = false;
                    AudioService.PlaySfx(SoundKeys.UiConfirm);
                    PlayJournal.Write("오늘의 노래", (demo ? "시범 " : "부르기 ") + picker.Song);
                    stage.Open(picker.Song, demo);
                    break;
                case TodaySongPick.Orgel:
                    picking = false;
                    stage.OpenOrgel(picker.Song);
                    break;
                case TodaySongPick.Close:
                    PauseService.ConsumeEsc();
                    picking = false;
                    AudioService.PlaySfx(SoundKeys.UiClose);
                    ClosePictures();
                    break;
            }
        }

        public void ReleaseKeys() { stage.ReleaseKeys(); }

        private int Finish(SongId id, bool great)
        {
            var root = GameRoot.Instance;
            int coins = TodaySongRules.Sing(root.Save, id, great);
            root.StoreSave();
            PlayJournal.Write("오늘의 노래", id + (great ? " 고운 노래" : " 부름") + ", 멜 +" + coins);
            return coins;
        }

        private static void ClosePictures()
        {
            PictureCache.ReleaseAll(); // 배경·노래 그림은 닫으면 메모리에서 내린다
            OutfitIllust.Drop();
        }

        public void Dispose()
        {
            bool open = IsOpen;
            stage.Dispose();
            LeafTexture.Release();
            if (open) ClosePictures();
            picking = false;
        }

        // ---------- 그리기 ----------

        public void Draw(SaveData save)
        {
            if (stage.IsOpen) stage.Draw(save);
            else if (picking) picker.Draw(save);
        }

        private Rect lastChip;

        /// <summary>안내가 떠 있을 때의 마우스: 칸을 누르면 고르기 창, 다른 곳을 누르면 안내만 닫는다.</summary>
        public void ClickGuide()
        {
            if (Event.current.type != EventType.MouseDown) return;
            PlayInput.Click(lastChip.Contains(Event.current.mousePosition) ? ClickAction.SwitchInstrument : ClickAction.Back);
            Event.current.Use();
        }

        /// <summary>지도 위쪽의 오늘의 노래 칸. 왼쪽 끝 x와 오른쪽 한계(화면 픽셀) 사이에 놓는다. 누르면 고르기 창이 열린다.</summary>
        public Rect DrawChip(SaveData save, float x, float right, float y, float s)
        {
            if (!TodaySongRules.Available(save)) return new Rect(x, y, 0, 0);
            var now = TodaySongRules.Current(save);
            int key = now.HasValue ? (int)now.Value : -1;
            var lang = BrambleSong.Localization.Loc.Current;
            if (chipText == null || chipSong != key || chipLang != lang)
            {
                chipSong = key;
                chipLang = lang;
                chipText = now.HasValue ? Hud.Format("todaysong.now", "오늘의 노래: {0}", Hud.Text(SongRules.NameKey(now.Value), now.Value.ToString()))
                    : Hud.Text("todaysong.none", "오늘의 노래: 아직 안 불렀어요");
            }
            string q = PlayInput.KeyName("SwitchInstrument");
            float w = Mathf.Min(right - x, ChipWidth(chipText, q, s));
            var r = new Rect(x, y, w, ChipH * s);
            lastChip = r;
            bool hover = r.Contains(Event.current.mousePosition);
            Hud.Box(r, 1f);
            DrawChipBody(r, s, chipText, q, hover, hover || !now.HasValue);
            if (GUI.Button(r, GUIContent.none, GUIStyle.none)) PlayInput.Click(ClickAction.SwitchInstrument);
            return r;
        }

        private static float KeyW(string key, float s) { return Mathf.Max(18 * s, Hud.TextWidth(key, Hud.Style(11, TextAnchor.MiddleLeft)) + 10 * s); }

        public static float ChipWidth(string text, string key, float s)
        {
            return Mathf.Ceil(Hud.TextWidth(text, Hud.Style(11, TextAnchor.MiddleLeft))) + KeyW(key, s) + 48 * s;
        }

        /// <summary>칸 안쪽(음표, 글, 키). 도움말 카드도 같은 모양을 쓴다. ring이면 "아직 할 수 있음"을 알리는 테를 두른다.</summary>
        public static void DrawChipBody(Rect r, float s, string text, string key, bool hover, bool ring)
        {
            float keyW = KeyW(key, s);
            if (ring) UiSkin.RoundLine(new Rect(r.x + 1 * s, r.y + 1 * s, r.width - 2 * s, r.height - 2 * s), 4 * s, 1.5f * s, UiSkin.Accent);
            UiSkin.Icon(new Rect(r.x + 10 * s, r.y + 8 * s, 12 * s, 12 * s), UiIcon.Note, UiSkin.Accent);
            UiSkin.Label(new Rect(r.x + 27 * s, r.y, r.width - keyW - 40 * s, r.height), text, Hud.Style(11, TextAnchor.MiddleLeft), UiSkin.Text);
            var k = new Rect(r.xMax - keyW - 8 * s, r.y + 6 * s, keyW, 16 * s);
            UiSkin.KeyFaceRect(k, s, hover);
            UiSkin.Label(new Rect(k.x, k.y - s, k.width, k.height), key, Hud.Style(11, TextAnchor.MiddleCenter), UiSkin.Text);
        }

        /// <summary>처음 한 번: 화면을 어둡게 하고 오늘의 노래 칸만 밝게 남겨 짚어 준다. 지도 그리기가 끝난 뒤 부른다.</summary>
        public void DrawGuide(SaveData save, Rect chip, Rect area, float s)
        {
            if (chip.width <= 0 || !GuideOn(save)) return;
            var hole = new Rect(chip.x - 4 * s, chip.y - 4 * s, chip.width + 8 * s, chip.height + 8 * s);
            UiSkin.Fill(new Rect(0, 0, Screen.width, hole.y), GuideShade);
            UiSkin.Fill(new Rect(0, hole.yMax, Screen.width, Screen.height - hole.yMax), GuideShade);
            UiSkin.Fill(new Rect(0, hole.y, hole.x, hole.height), GuideShade);
            UiSkin.Fill(new Rect(hole.xMax, hole.y, Screen.width - hole.xMax, hole.height), GuideShade);
            UiSkin.RoundLine(hole, 5 * s, 3 * s, GuideEdge);
            HudZones.NewLayer();

            string title = Hud.Text("todaysong.guide.title", "여기서 오늘의 노래를 골라요");
            string body = Hud.Format("todaysong.guide.body", "{0}를 누르거나 여기를 눌러요", PlayInput.KeyName("SwitchInstrument"));
            var big = GladeGui.Round(title, 17, TextAnchor.MiddleCenter);
            var small = Hud.Style(12, TextAnchor.MiddleCenter);
            float w = Mathf.Max(Hud.TextWidth(title, big), Hud.TextWidth(body, small)) + 44 * s;
            float bx = Mathf.Clamp(chip.center.x - w / 2, area.x + 8 * s, area.xMax - w - 8 * s);
            var b = new Rect(bx, hole.yMax + 12 * s, w, 62 * s);
            UiSkin.NoticeBubble(b, s, GuideEdge);
            UiSkin.NoticeTail(b, chip.center.x, true, s, GuideEdge);
            UiSkin.Label(new Rect(b.x + 12 * s, b.y + 8 * s, b.width - 24 * s, 24 * s), title, big, UiSkin.Accent);
            UiSkin.Label(new Rect(b.x + 12 * s, b.y + 33 * s, b.width - 24 * s, 20 * s), body, small, UiSkin.Text);
        }
    }
}
