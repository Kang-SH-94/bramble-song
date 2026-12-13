// 역할: 옵션 화면. 탭 넷(화면, 소리, 조작, 게임)에 칸을 늘어놓고, 바꾸면 바로 적용·저장한다 (GameSettings.Commit).
// 붙이는 곳: 없음 (타이틀·일시정지 메뉴가 띄운다).
// 칸 글자는 값이 바뀔 때만 다시 만든다 (Refresh). Draw는 그리기만 한다.
using System.Collections.Generic;
using BrambleSong.Controls;
using BrambleSong.Localization;
using BrambleSong.Logic;
using BrambleSong.Settings;
using UnityEngine;

namespace BrambleSong.UI
{
    public sealed class OptionsScreen : MenuScreen
    {
        private const int TabVideo = 0, TabAudio = 1, TabControls = 2, TabGame = 3, TabCount = 4;
        private static readonly string[] tabKeys = { "options.tab.video", "options.tab.audio", "options.tab.controls", "options.tab.game" };

        private readonly List<OptionItem>[] tabs = new List<OptionItem>[TabCount];
        private readonly string[] tabLabels = new string[TabCount];
        private readonly ConfirmTwice confirm = new ConfirmTwice();
        private int tab;
        private List<ScreenSize> resolutions;
        private string title, note, onText, offText, rebindPrompt, swapNote, pressAgain;
        private string keyNav, keyChange, keyTab, keyConfirm, keyBack, actNav, actChange, actTab, actConfirm, actBack;
        private OptionsLayout layout;
        private int layoutForW, layoutForH, layoutForTab = -1;
        private bool waitingForKey;

        public override bool DrawsOverPrevious { get { return false; } }
        public override int ItemCount { get { return Items.Count; } }
        private List<OptionItem> Items { get { return tabs[tab]; } }
        private SettingsData Data { get { return GameSettings.Data; } }

        public OptionsScreen()
        {
            BuildResolutions();
            tabs[TabVideo] = BuildVideo();
            tabs[TabAudio] = BuildAudio();
            tabs[TabControls] = BuildControls();
            tabs[TabGame] = BuildGame();
        }

        public override void OnOpen()
        {
            if (PauseService.Has(PauseReason.Title)) UiAudio.RequestMusic(MusicCue.Options);
            base.OnOpen();
        }

        public override void OnClose()
        {
            if (PauseService.Has(PauseReason.Title)) UiAudio.RequestMusic(MusicCue.Title);
        }

        // ---------------- 칸 만들기 ----------------

        private void BuildResolutions()
        {
            var reported = new List<ScreenSize>();
            foreach (var r in Screen.resolutions) reported.Add(new ScreenSize(r.width, r.height));
            resolutions = ResolutionRules.Choices(reported, new ScreenSize(Display.main.systemWidth, Display.main.systemHeight));
        }

        private List<OptionItem> BuildVideo()
        {
            var list = new List<OptionItem>();
            list.Add(new OptionItem
            {
                LabelKey = "options.window_mode",
                Value = () => Loc.Get(WindowModeKey(Data.WindowMode)),
                Step = d => { Data.WindowMode = (WindowMode)(((int)Data.WindowMode + d + 3) % 3); Commit(); },
            });
            list.Add(new OptionItem
            {
                LabelKey = "options.resolution",
                Value = ResolutionText,
                Step = StepResolution,
                // 테두리 없는 창은 늘 모니터 크기라 해상도를 고를 수 없다.
                Enabled = () => Data.WindowMode != WindowMode.Borderless,
                DisabledNoteKey = "options.resolution_note",
            });
            list.Add(new OptionItem
            {
                LabelKey = "options.vsync",
                Value = () => Data.VSync ? onText : offText,
                Step = d => { Data.VSync = !Data.VSync; Commit(); },
            });
            list.Add(new OptionItem
            {
                LabelKey = "options.frame_limit",
                Value = () => Loc.Format("options.frame_limit.value", Data.FrameLimit),
                Step = d => { Data.FrameLimit = SettingsRules.StepOption(SettingsRules.FrameLimitOptions, Data.FrameLimit, d); Commit(); },
                Enabled = () => SettingsRules.FrameLimitApplies(Data),
                DisabledNoteKey = "options.vsync_note",
            });
            return list;
        }

        private List<OptionItem> BuildAudio()
        {
            var list = new List<OptionItem>();
            list.Add(Volume("options.volume.master", () => Data.MasterVolume, v => Data.MasterVolume = v));
            list.Add(Volume("options.volume.music", () => Data.MusicVolume, v => Data.MusicVolume = v));
            list.Add(Volume("options.volume.sfx", () => Data.SfxVolume, v => Data.SfxVolume = v));
            list.Add(new OptionItem
            {
                LabelKey = "options.audio_offset",
                Value = () => Loc.Format("options.audio_offset.value", Data.AudioOffsetMs > 0 ? "+" + Data.AudioOffsetMs : Data.AudioOffsetMs.ToString()),
                Step = d =>
                {
                    Data.AudioOffsetMs = SettingsRules.StepClamped(Data.AudioOffsetMs, SettingsRules.AudioOffsetStep,
                        SettingsRules.AudioOffsetMin, SettingsRules.AudioOffsetMax, d);
                    Commit();
                },
                NoteKey = "options.audio_offset.note",
            });
            list.Add(new OptionItem
            {
                LabelKey = "options.audio_offset.test",
                Value = () => string.Empty,
                Activate = () => { UiAudio.Play(UiSfx.Confirm); Root.Push(new CalibrationScreen()); },
            });
            return list;
        }

        private OptionItem Volume(string key, System.Func<int> get, System.Action<int> set)
        {
            return new OptionItem
            {
                LabelKey = key,
                Value = () => Loc.Format("options.volume.value", get()),
                Step = d => { set(SettingsRules.StepClamped(get(), SettingsRules.VolumeStep, SettingsRules.VolumeMin, SettingsRules.VolumeMax, d)); Commit(); },
            };
        }

        private List<OptionItem> BuildControls()
        {
            var list = new List<OptionItem>();
            foreach (var slot in GameInput.RebindSlots)
            {
                var s = slot;
                list.Add(new OptionItem
                {
                    LabelKey = s.LabelKey,
                    Value = () => KeyNames.Short(s.EffectivePath),
                    Activate = () => BeginRebind(s),
                    NoteKey = "options.keys.help",
                });
            }
            list.Add(new OptionItem
            {
                LabelKey = "options.keys.reset",
                Value = () => string.Empty,
                Activate = () =>
                {
                    if (!confirm.Press(1, Time.realtimeSinceStartupAsDouble)) { UiAudio.Play(UiSfx.Arm); note = pressAgain; return; }
                    UiAudio.Play(UiSfx.Confirm);
                    GameInput.ResetAllBindings(); // BindingsChanged -> UiRoot가 Refresh
                },
            });
            return list;
        }

        private List<OptionItem> BuildGame()
        {
            var list = new List<OptionItem>();
            list.Add(new OptionItem
            {
                LabelKey = "options.language",
                // 언어 이름은 그 언어 글자로 보여 준다 (다른 언어를 고른 사람도 자기 언어를 찾을 수 있게).
                Value = () => Loc.GetIn("lang.name", Loc.Current),
                ValueLanguage = () => Loc.Current,
                Step = d =>
                {
                    int n = LanguageCodes.All.Length;
                    Data.Language = (((int)Loc.Current) + d + n) % n;
                    Commit();
                },
            });
            list.Add(new OptionItem
            {
                LabelKey = "options.screen_shake",
                Value = () => Data.ScreenShake ? onText : offText,
                Step = d => { Data.ScreenShake = !Data.ScreenShake; Commit(); },
            });
            list.Add(new OptionItem
            {
                LabelKey = "options.tutorial",
                Value = () => Data.ShowTutorial ? onText : offText,
                Step = d => { Data.ShowTutorial = !Data.ShowTutorial; Commit(); },
                NoteKey = "options.tutorial.note",
            });
            list.Add(new OptionItem
            {
                LabelKey = "options.reset",
                Value = () => string.Empty,
                Activate = () =>
                {
                    if (!confirm.Press(2, Time.realtimeSinceStartupAsDouble)) { UiAudio.Play(UiSfx.Arm); note = pressAgain; return; }
                    UiAudio.Play(UiSfx.Confirm);
                    GameSettings.ResetToDefaults();
                },
                NoteKey = "options.reset.note",
            });
            return list;
        }

        private static string WindowModeKey(WindowMode m)
        {
            switch (m)
            {
                case WindowMode.Fullscreen: return "options.window_mode.fullscreen";
                case WindowMode.Windowed: return "options.window_mode.windowed";
                default: return "options.window_mode.borderless";
            }
        }

        private string ResolutionText()
        {
            int w = Data.ResolutionWidth, h = Data.ResolutionHeight;
            if (Data.WindowMode == WindowMode.Borderless || w <= 0) { w = Display.main.systemWidth; h = Display.main.systemHeight; }
            return w + "×" + h + " " + ResolutionRules.AspectName(w, h);
        }

        private void StepResolution(int d)
        {
            int w = Data.ResolutionWidth > 0 ? Data.ResolutionWidth : Display.main.systemWidth;
            int h = Data.ResolutionHeight > 0 ? Data.ResolutionHeight : Display.main.systemHeight;
            int i = ResolutionRules.IndexOf(resolutions, w, h);
            if (i < 0) i = resolutions.Count - 1;
            i = (i + d + resolutions.Count) % resolutions.Count;
            Data.ResolutionWidth = resolutions[i].Width;
            Data.ResolutionHeight = resolutions[i].Height;
            Commit();
        }

        private void Commit()
        {
            UiAudio.Play(UiSfx.Change);
            GameSettings.Commit(); // 적용·저장 후 Changed -> UiRoot.RefreshAll -> 이 화면 Refresh
        }

        // ---------------- 키 바꾸기 ----------------

        // 키 바꾸기가 끝난 그 프레임의 키(Esc 취소, 새로 누른 E 등)가 메뉴 입력(닫기, 탭 넘기기)으로 또 쓰이지 않게 한 프레임 더 막는다.
        private int rebindEndedFrame = -10;

        protected override bool CapturesInput { get { return waitingForKey || Time.frameCount <= rebindEndedFrame + 1; } }

        private void BeginRebind(RebindSlot slot)
        {
            UiAudio.Play(UiSfx.Confirm);
            waitingForKey = true;
            note = rebindPrompt;
            GameInput.StartRebind(slot, swapped =>
            {
                waitingForKey = false;
                rebindEndedFrame = Time.frameCount;
                Refresh();
                if (swapped != null)
                {
                    // 겹친 키는 서로 바꿨다고 알린다
                    note = Loc.Format("options.keys.in_use", KeyNames.Short(slot.EffectivePath), Loc.Get(swapped.LabelKey));
                }
            });
        }

        // ---------------- 글자 ----------------

        public override void Refresh()
        {
            title = Loc.Get("options.title");
            onText = Loc.Get("options.on");
            offText = Loc.Get("options.off");
            rebindPrompt = Loc.Get("options.keys.rebind_prompt");
            pressAgain = Loc.Get("ui.press_again");
            for (int t = 0; t < TabCount; t++)
            {
                tabLabels[t] = Loc.Get(tabKeys[t]);
                foreach (var item in tabs[t])
                {
                    item.LabelText = Loc.Get(item.LabelKey);
                    item.ValueText = item.Value != null ? item.Value() : string.Empty;
                }
            }
            keyNav = "↑↓";
            keyChange = "←→";
            keyTab = GameInput.KeyLabel(GameInput.TabPrev) + "/" + GameInput.KeyLabel(GameInput.TabNext);
            keyConfirm = GameInput.KeyLabel(GameInput.Confirm);
            keyBack = GameInput.KeyLabel(GameInput.Cancel);
            actNav = Loc.Get("action.navigate");
            actChange = Loc.Get("action.change");
            actTab = Loc.Get("action.tab");
            actConfirm = Loc.Get("action.confirm");
            actBack = Loc.Get("action.cancel");
            UpdateNote();
        }

        private void UpdateNote()
        {
            if (waitingForKey) { note = rebindPrompt; return; }
            note = string.Empty;
            if (Items.Count == 0) return;
            var item = Items[Mathf.Clamp(Selected, 0, Items.Count - 1)];
            if (!item.IsEnabled && item.DisabledNoteKey != null) note = Loc.Get(item.DisabledNoteKey);
            else if (item.NoteKey != null) note = Loc.Format(item.NoteKey, keyConfirm);
        }

        protected override void OnCursorMoved()
        {
            confirm.Cancel();
            UpdateNote();
        }

        // ---------------- 입력 ----------------

        public override bool Selectable(int index)
        {
            // 흐린 칸도 고를 수는 있다 (그래야 이유 글을 읽을 수 있다). 바꾸기만 막는다.
            return true;
        }

        public override void Tick()
        {
            if (!CapturesInput)
            {
                if (GameInput.TabPrev.WasPressedThisFrame()) { SwitchTab(-1); return; }
                if (GameInput.TabNext.WasPressedThisFrame()) { SwitchTab(+1); return; }
            }
            base.Tick();
        }

        private void SwitchTab(int d)
        {
            SetTab((tab + d + TabCount) % TabCount);
        }

        private void SetTab(int t)
        {
            if (t == tab) return;
            tab = t;
            UiAudio.Play(UiSfx.Move);
            Cursor.Set(0);
            confirm.Cancel();
            UpdateNote();
        }

        protected override void Activate(int index)
        {
            var item = Items[index];
            if (!item.IsEnabled) { UiAudio.Play(UiSfx.Denied); return; }
            if (item.Activate != null) item.Activate();
            else if (item.Step != null) item.Step(+1);
        }

        protected override void Step(int index, int direction)
        {
            var item = Items[index];
            if (item.Step == null) return;
            if (!item.IsEnabled) { UiAudio.Play(UiSfx.Denied); return; }
            item.Step(direction);
        }

        protected override void OnMouseClick(int index, Vector2 logical)
        {
            var item = Items[index];
            if (item.Step != null)
            {
                // 값 칸의 왼쪽 절반을 누르면 ←, 오른쪽 절반은 →
                UiRect label, value;
                OptionsLayout.Split(ItemRect(index), out label, out value);
                if (value.Contains(logical.x, logical.y)) { Step(index, logical.x < value.X + value.W / 2 ? -1 : +1); return; }
            }
            Activate(index);
        }

        protected override bool OnMouseClickOutside(Vector2 logical)
        {
            EnsureLayout();
            for (int t = 0; t < TabCount; t++)
            {
                if (layout.Tab(t, TabCount).Contains(logical.x, logical.y)) { SetTab(t); return true; }
            }
            return false;
        }

        // ---------------- 그리기 ----------------

        public override UiRect ItemRect(int index)
        {
            EnsureLayout();
            return layout.Row(index);
        }

        private void EnsureLayout()
        {
            int w = MenuDraw.LogicalWidth, h = MenuDraw.LogicalHeight;
            if (layout != null && w == layoutForW && h == layoutForH && tab == layoutForTab) return;
            layoutForW = w;
            layoutForH = h;
            layoutForTab = tab;
            // 칸 수가 가장 많은 탭(조작)에 맞춰 판 높이를 고정한다. 탭을 넘길 때 판 크기가 바뀌면 눈이 피곤하다.
            int columns = tab == TabControls ? 2 : 1;
            int maxRowsTwoCol = (tabs[TabControls].Count + 1) / 2;
            int rowsHere = columns == 2 ? Items.Count : Mathf.Max(Items.Count, maxRowsTwoCol);
            layout = MenuLayout.Options(w, h, rowsHere, columns);
        }

        public override void Draw()
        {
            EnsureLayout();
            MenuDraw.Backdrop(PauseService.Has(PauseReason.Title) ? new Color(0.03f, 0.05f, 0.04f, 0.85f) : MenuDraw.BackdropColor);
            MenuDraw.Panel(layout.Panel);
            MenuDraw.Text(layout.Title, title, MenuDraw.Style(1, TextAnchor.MiddleCenter), MenuDraw.AccentText);

            for (int t = 0; t < TabCount; t++)
            {
                var r = layout.Tab(t, TabCount);
                bool on = t == tab;
                MenuDraw.Fill(r, on ? MenuDraw.SelectedColor : MenuDraw.HoverColor);
                if (on) MenuDraw.Fill(new UiRect(r.X, r.Bottom - 2, r.W, 2), MenuDraw.AccentText);
                MenuDraw.Text(r, tabLabels[t], MenuDraw.Style(1, TextAnchor.MiddleCenter), on ? MenuDraw.AccentText : MenuDraw.TextColor);
            }

            var items = Items;
            var leftStyle = MenuDraw.Style(1, TextAnchor.MiddleLeft);
            var valueStyle = MenuDraw.Style(1, TextAnchor.MiddleCenter);
            for (int i = 0; i < items.Count; i++)
            {
                var item = items[i];
                var row = layout.Row(i);
                bool selected = i == Selected;
                bool enabled = item.IsEnabled;
                if (selected) { MenuDraw.Fill(row, MenuDraw.SelectedColor); MenuDraw.Fill(new UiRect(row.X, row.Y, 2, row.H), MenuDraw.AccentText); }
                UiRect label, value;
                OptionsLayout.Split(row, out label, out value);
                var color = !enabled ? MenuDraw.DimTextColor : selected ? MenuDraw.AccentText : MenuDraw.TextColor;
                MenuDraw.Text(label, item.LabelText, leftStyle, color);
                if (item.HasArrows)
                {
                    MenuDraw.Text(new UiRect(value.X, value.Y, 10, value.H), "<", valueStyle, enabled ? MenuDraw.TextColor : MenuDraw.DimTextColor);
                    MenuDraw.Text(new UiRect(value.Right - 10, value.Y, 10, value.H), ">", valueStyle, enabled ? MenuDraw.TextColor : MenuDraw.DimTextColor);
                }
                if (item.ValueText.Length > 0)
                {
                    var inner = new UiRect(value.X + 10, value.Y, value.W - 20, value.H);
                    Language? lang = item.ValueLanguage != null ? item.ValueLanguage() : null;
                    var st = lang.HasValue ? MenuDraw.StyleIn(lang.Value, 1, TextAnchor.MiddleCenter) : valueStyle;
                    bool keyBox = tab == TabControls && item.Activate != null && item.Step == null;
                    if (keyBox)
                    {
                        // 키 칸은 키 그림 판처럼 그린다
                        bool waiting = waitingForKey && selected;
                        var cap = new UiRect(inner.X + inner.W / 2 - 22, inner.Y + 2, 44, inner.H - 4);
                        MenuDraw.Fill(cap, waiting ? MenuDraw.HoverColor : MenuDraw.KeyCapColor);
                        MenuDraw.Text(cap, waiting ? "…" : item.ValueText, st, waiting ? MenuDraw.AccentText : MenuDraw.KeyCapText);
                    }
                    else MenuDraw.Text(inner, item.ValueText, st, enabled ? MenuDraw.TextColor : MenuDraw.DimTextColor);
                }
            }

            if (!string.IsNullOrEmpty(note)) MenuDraw.Wrapped(layout.Note, note, MenuDraw.DimTextColor);

            var f = layout.Footer;
            int total = MenuDraw.KeyHintWidth(keyNav, actNav) + MenuDraw.KeyHintWidth(keyChange, actChange) + MenuDraw.KeyHintWidth(keyTab, actTab)
                + MenuDraw.KeyHintWidth(keyConfirm, actConfirm) + MenuDraw.KeyHintWidth(keyBack, actBack);
            int x = f.X + Mathf.Max(0, (f.W - total) / 2);
            x = MenuDraw.KeyHint(x, f.Y, keyNav, actNav);
            x = MenuDraw.KeyHint(x, f.Y, keyChange, actChange);
            x = MenuDraw.KeyHint(x, f.Y, keyTab, actTab);
            x = MenuDraw.KeyHint(x, f.Y, keyConfirm, actConfirm);
            MenuDraw.KeyHint(x, f.Y, keyBack, actBack);
        }
    }
}
