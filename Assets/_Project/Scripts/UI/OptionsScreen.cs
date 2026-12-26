// 역할: 옵션 화면. 탭 다섯(화면, 소리, 공연, 조작, 게임)에 칸을 늘어놓고, 바꾸면 바로 적용·저장한다 (GameSettings.Commit).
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
        private const int TabVideo = 0, TabAudio = 1, TabConcert = 2, TabControls = 3, TabGame = 4, TabCount = 5;
        private const int KeyRows = 16; // 조작 탭 왼쪽 열: 걷기 제목 + 5칸, 서식지 제목 + 9칸
        private static readonly string[] tabKeys = { "options.tab.video", "options.tab.audio", "options.tab.concert", "options.tab.controls", "options.tab.game" };

        private readonly List<OptionItem>[] tabs = new List<OptionItem>[TabCount];
        private readonly string[] tabLabels = new string[TabCount];
        private readonly ConfirmTwice confirm = new ConfirmTwice();
        private readonly KeyOptionsBoard keyBoard = new KeyOptionsBoard(); // 조작 탭은 그림판이 따로 그린다
        private int tab;
        private List<ScreenSize> windowSizes, fullscreenSizes, borderlessSizes;
        private string title, note, onText, offText, rebindPrompt, swapNote, pressAgain;
        private string keyNav, keyChange, keyTab, keyConfirm, keyBack, actNav, actChange, actTab, actConfirm, actBack;
        private OptionsLayout layout;
        private int layoutForW, layoutForH;
        private bool waitingForKey;

        public override bool DrawsOverPrevious { get { return false; } }
        public override int ItemCount { get { return tab == TabControls ? keyBoard.ItemCount : Items.Count; } }
        private List<OptionItem> Items { get { return tabs[tab]; } }
        private SettingsData Data { get { return GameSettings.Data; } }

        public OptionsScreen()
        {
            BuildResolutions();
            tabs[TabVideo] = BuildVideo();
            tabs[TabAudio] = BuildAudio();
            tabs[TabConcert] = BuildConcert();
            tabs[TabControls] = new List<OptionItem>(); // 칸은 keyBoard가 갖는다
            tabs[TabGame] = BuildGame();
        }

        public override void OnOpen()
        {
            if (PauseService.Has(PauseReason.Title)) UiAudio.RequestMusic(MusicCue.Options);
            base.OnOpen();
        }

        public override void OnClose()
        {
            keyBoard.Release();
            if (PauseService.Has(PauseReason.Title)) UiAudio.RequestMusic(MusicCue.Title);
        }

        // ---------------- 칸 만들기 ----------------

        private void BuildResolutions()
        {
            var reported = new List<ScreenSize>();
            foreach (var r in Screen.resolutions) reported.Add(new ScreenSize(r.width, r.height));
            // 창 모드는 제목 줄·작업 표시줄 자리를 빼야 해서 전체 화면과 목록이 다르다
            windowSizes = ResolutionRules.ChoicesFor(WindowMode.Windowed, reported, GameSettings.MonitorSize);
            borderlessSizes = ResolutionRules.ChoicesFor(WindowMode.Borderless, reported, GameSettings.MonitorSize);
            fullscreenSizes = ResolutionRules.ChoicesFor(WindowMode.Fullscreen, reported, GameSettings.MonitorSize);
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
                NoteKey = "options.resolution_note",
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

        /// <summary>공연(과 테이밍)에서만 쓰는 칸을 한 탭에 모은다. 새 공연 옵션도 여기에 넣는다.</summary>
        private List<OptionItem> BuildConcert()
        {
            var list = new List<OptionItem>();
            list.Add(new OptionItem
            {
                LabelKey = "options.backdrop",
                Value = () => Loc.Get(BackdropKey(Data.StageBackdrop)),
                Step = d => { Data.StageBackdrop = SettingsRules.StepStageBackdrop(Data.StageBackdrop, d); Commit(); },
                NoteKey = "options.backdrop.note",
            });
            list.Add(new OptionItem
            {
                LabelKey = "options.concert_fx",
                Value = () => Data.ShowConcertFx ? onText : offText,
                Step = d => { Data.ShowConcertFx = !Data.ShowConcertFx; Commit(); },
                NoteKey = "options.concert_fx.note",
            });
            list.Add(new OptionItem
            {
                LabelKey = "options.note_hit",
                Value = () => Data.NoteHitVolume > SettingsRules.VolumeMin ? Loc.Format("options.volume.value", Data.NoteHitVolume) : offText,
                Step = StepNoteHitVolume,
                NoteKey = "options.note_hit.note",
            });
            list.Add(new OptionItem
            {
                LabelKey = "options.audio_offset",
                Value = AudioOffsetPick.ValueText,
                Step = d => AudioOffsetPick.Step(d),
                NoteKey = "options.audio_offset.note",
            });
            list.Add(new OptionItem
            {
                LabelKey = "options.audio_offset.test",
                Value = () => string.Empty,
                Activate = () => { UiAudio.Play(UiSfx.Confirm); Root.Push(new CalibrationScreen()); },
            });
            list.Add(new OptionItem
            {
                LabelKey = "options.lyrics",
                Value = () => Data.ShowLyrics ? onText : offText,
                Step = d => { Data.ShowLyrics = !Data.ShowLyrics; Commit(); },
                NoteKey = "options.lyrics.note",
            });
            list.Add(new OptionItem
            {
                LabelKey = "options.lyrictrans",
                Value = () => Data.ShowLyricTranslation ? onText : offText,
                Step = d => { Data.ShowLyricTranslation = !Data.ShowLyricTranslation; Commit(); },
                NoteKey = "options.lyrictrans.note",
            });
            list.Add(new OptionItem
            {
                LabelKey = "options.lyricplace",
                Value = () => Loc.Get(LyricPlaceKey(Data.LyricPlace)),
                Step = d => { Data.LyricPlace = SettingsRules.StepLyricPlace(Data.LyricPlace, d); Commit(); },
                Enabled = () => Data.ShowLyrics,
                DisabledNoteKey = "options.lyricplace.off",
                NoteKey = "options.lyricplace.note",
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
                LabelKey = "options.lightning",
                Value = () => Data.LightningFlash ? onText : offText,
                Step = d => { Data.LightningFlash = !Data.LightningFlash; Commit(); },
                NoteKey = "options.lightning.note",
            });
            list.Add(new OptionItem
            {
                LabelKey = "options.call",
                Value = () => Loc.Get(Data.CallToggle ? "options.call.toggle" : "options.call.hold"),
                Step = d => { Data.CallToggle = !Data.CallToggle; Commit(); },
                NoteKey = "options.call.note",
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

        private static string BackdropKey(StageBackdrop b)
        {
            switch (b)
            {
                case StageBackdrop.Dark: return "options.backdrop.dark";
                case StageBackdrop.DarkWithLabi: return "options.backdrop.labi";
                case StageBackdrop.DimPicture: return "options.backdrop.dim";
                default: return "options.backdrop.picture";
            }
        }

        private static string LyricPlaceKey(LyricPlace p)
        {
            switch (p)
            {
                case LyricPlace.UnderPads: return "options.lyricplace.pads";
                case LyricPlace.Side: return "options.lyricplace.side";
                case LyricPlace.Top: return "options.lyricplace.top";
                default: return "options.lyricplace.bottom";
            }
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
            var s = GameSettings.CurrentSize(Data);
            return s.Width + "×" + s.Height + " " + ResolutionRules.AspectName(s.Width, s.Height);
        }

        private void StepResolution(int d)
        {
            var resolutions = Data.WindowMode == WindowMode.Windowed ? windowSizes : Data.WindowMode == WindowMode.Borderless ? borderlessSizes : fullscreenSizes;
            var now = GameSettings.CurrentSize(Data);
            int i = ResolutionRules.IndexOf(resolutions, now.Width, now.Height);
            if (i < 0) i = resolutions.Count - 1;
            i = (i + d + resolutions.Count) % resolutions.Count;
            Data.WindowMode = ResolutionRules.ModeFor(Data.WindowMode, resolutions[i], GameSettings.MonitorSize);
            Data.ResolutionWidth = resolutions[i].Width;
            Data.ResolutionHeight = resolutions[i].Height;
            Commit();
        }

        /// <summary>노트 치는 소리 크기를 바꾸고, 바뀐 크기로 한 번 들려준다(메뉴 소리와 겹치지 않게 끌 때만 메뉴 소리를 낸다).</summary>
        private void StepNoteHitVolume(int d)
        {
            Data.NoteHitVolume = SettingsRules.StepClamped(Data.NoteHitVolume, SettingsRules.VolumeStep, SettingsRules.VolumeMin, SettingsRules.VolumeMax, d);
            if (Data.NoteHitVolume <= SettingsRules.VolumeMin) { Commit(); return; }
            GameSettings.Commit();
            BrambleSong.Audio.AudioService.PlayNoteHitSample(GameSettings.NoteHitGain);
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
            keyBoard.Refresh();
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
            if (tab == TabControls) { note = KeyNote(); return; }
            if (Items.Count == 0) return;
            var item = Items[Mathf.Clamp(Selected, 0, Items.Count - 1)];
            if (!item.IsEnabled && item.DisabledNoteKey != null) note = Loc.Get(item.DisabledNoteKey);
            else if (item.NoteKey != null) note = Loc.Format(item.NoteKey, keyConfirm);
        }

        private string KeyNote()
        {
            if (keyBoard.IsKeyCount(Selected)) return Loc.Get("options.keys.count.note");
            if (keyBoard.IsReset(Selected)) return string.Empty;
            return Loc.Format(keyBoard.IsNote(Selected) ? "options.keys.notes.help" : "options.keys.help", keyConfirm);
        }

        protected override int NextItem(int dirX, int dirY)
        {
            if (tab != TabControls) return ListOrder;
            EnsureLayout();
            return keyBoard.Next(Selected, dirX, dirY);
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
            AudioOffsetPick.TickMouseHold();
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

        private void ActivateKey(int index)
        {
            if (keyBoard.IsKeyCount(index)) return; // 키 수는 ←→나 단추로 바꾼다
            if (!keyBoard.IsReset(index)) { BeginRebind(keyBoard.SlotOf(index)); return; }
            if (!confirm.Press(1, Time.realtimeSinceStartupAsDouble)) { UiAudio.Play(UiSfx.Arm); note = pressAgain; return; }
            UiAudio.Play(UiSfx.Confirm);
            GameInput.ResetAllBindings(); // BindingsChanged -> UiRoot가 Refresh
        }

        protected override void Activate(int index)
        {
            if (tab == TabControls) { ActivateKey(index); return; }
            var item = Items[index];
            if (!item.IsEnabled) { UiAudio.Play(UiSfx.Denied); return; }
            if (item.Activate != null) item.Activate();
            else if (item.Step != null) item.Step(+1);
        }

        protected override void Step(int index, int direction)
        {
            if (tab == TabControls)
            {
                if (keyBoard.IsKeyCount(index)) { UiAudio.Play(UiSfx.Change); keyBoard.StepKeyCount(direction); return; }
                int next = NextItem(direction, 0);
                if (next < 0) return;
                Cursor.Set(next);
                UiAudio.Play(UiSfx.Move);
                OnCursorMoved();
                return;
            }
            var item = Items[index];
            if (item.Step == null) return;
            if (!item.IsEnabled) { UiAudio.Play(UiSfx.Denied); return; }
            item.Step(direction);
        }

        protected override void OnMouseClick(int index, Vector2 logical)
        {
            if (tab == TabControls)
            {
                if (!keyBoard.IsKeyCount(index)) ActivateKey(index);
                else if (keyBoard.ClickKeyCount(logical)) UiAudio.Play(UiSfx.Change);
                return;
            }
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
            return tab == TabControls ? keyBoard.ItemRect(index) : layout.Row(index);
        }

        private void EnsureLayout()
        {
            int w = MenuDraw.LogicalWidth, h = MenuDraw.LogicalHeight;
            if (layout == null || w != layoutForW || h != layoutForH)
            {
                layoutForW = w;
                layoutForH = h;
                // 판 높이는 조작 탭(묶음 제목까지 16줄)에 맞춰 고정한다. 탭을 넘길 때 판 크기가 바뀌면 눈이 피곤하다.
                int rows = KeyRows;
                for (int t = 0; t < TabCount; t++) rows = Mathf.Max(rows, tabs[t].Count);
                layout = MenuLayout.Options(w, h, rows, 1);
            }
            keyBoard.Place(layout.Rows);
        }

        private static UiIcon TabIcon(int t)
        {
            switch (t)
            {
                case TabVideo: return UiIcon.Screen;
                case TabAudio: return UiIcon.Sound;
                case TabConcert: return UiIcon.Note;
                case TabControls: return UiIcon.Pad;
                default: return UiIcon.Flag;
            }
        }

        public override void Draw()
        {
            EnsureLayout();
            MenuDraw.Backdrop(PauseService.Has(PauseReason.Title) ? new Color(0.03f, 0.05f, 0.04f, 0.85f) : MenuDraw.BackdropColor);
            MenuDraw.Panel(layout.Panel);
            // 제목: 톱니 아이콘 + 본문보다 큰 글자 (제목과 본문 크기 차이, 사용자 요청)
            float s = MenuDraw.Scale;
            var titleStyle = MenuDraw.Style(2, TextAnchor.MiddleLeft);
            int titleW = Mathf.CeilToInt(titleStyle.CalcSize(Hud.Content(title)).x / s);
            int tx0 = layout.Title.X + (layout.Title.W - titleW - 22) / 2;
            UiSkin.Icon(MenuDraw.ToScreen(new UiRect(tx0, layout.Title.Y + 5, 16, 16)), UiIcon.Gear, UiSkin.Accent);
            MenuDraw.Text(new UiRect(tx0 + 22, layout.Title.Y, titleW + 4, layout.Title.H), title, titleStyle, MenuDraw.AccentText);

            // 탭: 폴더 탭처럼. 고른 탭은 아래 칸과 이어지고 금색 테, 나머지는 어둡게 내려앉는다.
            var rowsBox = new UiRect(layout.Rows.X - 4, layout.Rows.Y - 4, layout.Rows.W + 8, layout.Rows.H + 8);
            for (int t = 0; t < TabCount; t++)
            {
                var r = layout.Tab(t, TabCount);
                bool on = t == tab;
                var tr = on ? new UiRect(r.X, r.Y, r.W, r.H + 6) : new UiRect(r.X, r.Y + 3, r.W, r.H - 3);
                MenuDraw.Fill(tr, on ? UiSkin.SectionFill : UiSkin.NoteFill);
                var border = on ? (Color)UiSkin.Accent : (Color)UiSkin.Line;
                MenuDraw.Fill(new UiRect(tr.X, tr.Y, tr.W, 1), border);
                MenuDraw.Fill(new UiRect(tr.X, tr.Y, 1, tr.H), border);
                MenuDraw.Fill(new UiRect(tr.Right - 1, tr.Y, 1, tr.H), border);
                var tabStyle = MenuDraw.Style(1, TextAnchor.MiddleLeft);
                int lw = Mathf.CeilToInt(tabStyle.CalcSize(Hud.Content(tabLabels[t])).x / s);
                int ix = tr.X + (tr.W - lw - 14) / 2;
                var ty = on ? r.Y : r.Y + 1;
                UiSkin.Icon(MenuDraw.ToScreen(new UiRect(ix, ty + (r.H - 8) / 2, 8, 8)), TabIcon(t), on ? UiSkin.Accent : UiSkin.Dim);
                MenuDraw.Text(new UiRect(ix + 14, ty, lw + 2, r.H), tabLabels[t], tabStyle, on ? MenuDraw.AccentText : MenuDraw.DimTextColor);
            }
            // 항목 칸: 어두운 칸에 넣어 탭·안내와 나눈다
            UiSkin.Section(MenuDraw.ToScreen(rowsBox), s, null, null);
            var activeTab = layout.Tab(tab, TabCount);
            MenuDraw.Fill(new UiRect(activeTab.X + 1, rowsBox.Y, activeTab.W - 2, 1), UiSkin.SectionFill); // 고른 탭과 칸을 잇는다

            if (tab == TabControls) keyBoard.Draw(Selected, waitingForKey);
            var items = Items;
            var leftStyle = MenuDraw.Style(1, TextAnchor.MiddleLeft);
            var valueStyle = MenuDraw.Style(1, TextAnchor.MiddleCenter);
            for (int i = 0; i < items.Count; i++)
            {
                var item = items[i];
                var row = layout.Row(i);
                bool selected = i == Selected;
                bool enabled = item.IsEnabled;
                if (selected) UiSkin.SelectBar(MenuDraw.ToScreen(row), s);
                else if (i > 0) MenuDraw.Fill(new UiRect(row.X + 6, row.Y, row.W - 12, 1), UiSkin.Line); // 줄 사이 가는 선
                UiRect label, value;
                OptionsLayout.Split(row, out label, out value);
                label = new UiRect(label.X + 8, label.Y, label.W - 8, label.H);
                if (item.HasArrows || item.ValueText.Length > 0)
                {
                    // 값은 ◀ ▶가 달린 칸 안에 (무엇을 바꾸는 자리인지 보이게)
                    var pill = new UiRect(value.X, value.Y + 2, value.W - 4, value.H - 4);
                    MenuDraw.Fill(pill, UiSkin.PanelFill);
                    MenuDraw.Fill(new UiRect(pill.X, pill.Y, pill.W, 1), UiSkin.Line);
                    MenuDraw.Fill(new UiRect(pill.X, pill.Bottom - 1, pill.W, 1), UiSkin.Line);
                    MenuDraw.Fill(new UiRect(pill.X, pill.Y, 1, pill.H), UiSkin.Line);
                    MenuDraw.Fill(new UiRect(pill.Right - 1, pill.Y, 1, pill.H), UiSkin.Line);
                }
                var color = !enabled ? MenuDraw.DimTextColor : MenuDraw.TextColor; // 고른 줄은 금빛 바탕이라 글은 어두운 색 그대로
                MenuDraw.Text(label, item.LabelText, leftStyle, color);
                if (item.HasArrows)
                {
                    var arrow = !enabled ? MenuDraw.DimTextColor : selected ? MenuDraw.TextColor : MenuDraw.DimTextColor;
                    // 화살표 칸은 글자보다 넓게(14): 10이면 ▶(12)가 칸을 넘어 "칸보다 긴 글자" 경고가 났다.
                    MenuDraw.Text(new UiRect(value.X + 1, value.Y, 14, value.H), "◀", valueStyle, arrow);
                    MenuDraw.Text(new UiRect(value.Right - 18, value.Y, 14, value.H), "▶", valueStyle, arrow);
                }
                if (item.ValueText.Length > 0)
                {
                    var inner = new UiRect(value.X + 10, value.Y, value.W - 20, value.H);
                    Language? lang = item.ValueLanguage != null ? item.ValueLanguage() : null;
                    var st = lang.HasValue ? MenuDraw.StyleIn(lang.Value, 1, TextAnchor.MiddleCenter) : valueStyle;
                    MenuDraw.Text(inner, item.ValueText, st, enabled ? MenuDraw.TextColor : MenuDraw.DimTextColor);
                }
            }

            if (!string.IsNullOrEmpty(note))
            {
                // 안내는 i 아이콘이 붙은 칸에 (항목과 섞이지 않게)
                var n = new UiRect(layout.Note.X - 4, layout.Note.Y + 2, layout.Note.W + 8, layout.Note.H - 2);
                UiSkin.NoteBox(MenuDraw.ToScreen(n), s);
                MenuDraw.Wrapped(new UiRect(n.X + 20, n.Y + 2, n.W - 24, n.H - 2), note, MenuDraw.DimTextColor);
            }

            var f = layout.Footer;
            MenuDraw.Divider(f.X, f.Y - 1, f.W);
            bool keys = tab == TabControls; // 조작 탭은 ←→도 옮기기다
            string nav = keys ? "↑↓←→" : keyNav;
            int total = MenuDraw.KeyHintWidth(nav, actNav) + (keys ? 0 : MenuDraw.KeyHintWidth(keyChange, actChange)) + MenuDraw.KeyHintWidth(keyTab, actTab)
                + MenuDraw.KeyHintWidth(keyConfirm, actConfirm) + MenuDraw.KeyHintWidth(keyBack, actBack);
            int x = f.X + Mathf.Max(0, (f.W - total) / 2);
            x = MenuDraw.KeyHint(x, f.Y, nav, actNav);
            if (!keys) x = MenuDraw.KeyHint(x, f.Y, keyChange, actChange);
            x = MenuDraw.KeyHint(x, f.Y, keyTab, actTab);
            x = MenuDraw.KeyHint(x, f.Y, keyConfirm, actConfirm);
            MenuDraw.KeyHint(x, f.Y, keyBack, actBack);
        }
    }
}
