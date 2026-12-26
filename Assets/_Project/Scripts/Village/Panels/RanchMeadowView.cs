// 역할: 목장 화면(화면 전체). 라비들이 풀밭에 모여 있고, 고른 라비 하나만 오른쪽 액자에 크게 설명한다. 일 맡기기·저녁 연주·목장 넓히기는 아래 단추로 연다.
// 붙이는 곳: 없음 (일반 C# 클래스). RanchPanel이 그리고, 눌린 일을 받아 처리한다. 배치·이름표 규칙은 RanchMeadowLayout·RanchMeadowRules.
// 왜: 라비마다 숫자와 단추가 붙은 줄이 이어져 글만 많았다(사용자 지적). 풀밭에는 그림과 꼭 알 것만 두고 나머지는 고른 라비 하나만 보인다.
using System.Collections.Generic;
using BrambleSong.Audio;
using BrambleSong.Logic;
using BrambleSong.Logic.Sound;
using BrambleSong.UI;
using UnityEngine;

namespace BrambleSong.Village
{
    public enum RanchAction { None = 0, Companion = 1, Sell = 2, Feed = 3, Serenade = 4, Jobs = 5, Grow = 6, Leave = 7 }

    public sealed class RanchMeadowView
    {
        private const string BackPath = "Ranch/pasture", HeartPath = "Ranch/heart";
        private const int Foods = RanchMeadowLayout.Foods, Songs = RanchMeadowLayout.Songs;
        private static readonly string[] FoodPictures = { "Ranch/food_meat", "Ranch/food_berry", "Ranch/food_honey" };
        private static readonly string[] SongPictures = { "Workshop/item_flute", "Workshop/item_harp", "Workshop/item_drum" }; // WorkshopSlotRules.Order 차례
        private static readonly string[] StatIcons = { "icon.hud.hp", "icon.hud.power", "icon.hud.speed" };
        private static readonly Color FaintPicture = new Color(0.6f, 0.58f, 0.56f, 0.75f);

        private static readonly Color FootShade = new Color(0.1f, 0.16f, 0.08f, 1f), PickGlow = new Color(1f, 0.86f, 0.42f, 1f);

        private RanchMeadowLayout layout;
        private int layoutW, layoutH, layoutCount = -1;

        public int SelectedId { get; private set; }
        public Food PickedFood { get; private set; }
        public Instrument PickedInstrument { get; private set; }
        /// <summary>저녁 연주 쪽지가 떠 있는지(Esc는 이것부터 접는다).</summary>
        public bool SongOpen { get; private set; }
        private bool sellArmed;

        // 글은 저장 값이 바뀔 때만 다시 만든다(OnGUI는 한 프레임에 여러 번 불린다).
        private sealed class Spot
        {
            public MonsterInstance Monster;
            public MonsterGrowth Growth;
            public string Species, Name, TagText, GrownText;
            public RanchTag Tag;
            public bool KnowsSong;
            public Instrument Likes;
            public float Phase;
            /// <summary>루미일 때만 있는 그림 이름(정면, 노래, 기쁨, 놀람).</summary>
            public string[] LumiKeys;
            /// <summary>새끼일 때만 있는 그림 이름(같은 차례). 읽을 때 새끼 비율로 바꾼다.</summary>
            public string[] KidKeys;

            /// <summary>수채 그림. 루미는 같은 그림을 자기 털빛으로 바꿔 쓴다.</summary>
            public Texture2D Picture(string path, int pose)
            {
                if (KidKeys != null) return PictureCache.Get(KidKeys[pose]);
                return LumiKeys != null ? PictureCache.GetLumi(LumiKeys[pose], path, Species) : PictureCache.Get(path);
            }
        }

        private readonly List<Spot> spots = new List<Spot>();
        private int selected = -1, capacityShown;
        private readonly string[] stats = new string[RanchMeadowLayout.Stats], prices = new string[Foods];
        private readonly bool[] favorite = new bool[Foods], songOwned = new bool[Songs];
        private readonly string[] songTexts = new string[Songs];
        private readonly int[] songFans = new int[Songs];
        private readonly string[] produceIcons = new string[2], produceTexts = new string[2];
        private string levelText, moodText, fedText, goText, sellText, title, coins, countText, tonightText, tonightIcon, expText, morningText;
        private string foodText, jobsText, songText, growText, leaveText, confirmText, emptyText, songHelp, songDone;
        private bool canGrow, companionOn, resting, moodGood, moodBad;
        private int shownLevel = -1, shownLeft = -1;

        public void Open(SaveData save)
        {
            SelectedId = RanchMeadowRules.FirstPick(save, SelectedId);
            SongOpen = false;
            sellArmed = false;
        }

        /// <summary>떠 있는 쪽지나 확인을 접었으면 true.</summary>
        public bool StepBack()
        {
            if (!SongOpen && !sellArmed) return false;
            SongOpen = false;
            sellArmed = false;
            return true;
        }

        public void CloseSong() { SongOpen = false; }

        public void Rebuild(SaveData save, HashSet<RanchArea> areas, List<int> downed, List<MonsterGrowth> grown)
        {
            if (save.FindMonster(SelectedId) == null) { SelectedId = RanchMeadowRules.FirstPick(save, 0); sellArmed = false; }
            title = VillageText.BuildingName(BuildingId.Ranch);
            coins = save.Coins.ToString();
            leaveText = VillageText.Get("cabin.leave", "나가기");
            jobsText = VillageText.Get("ranch.work.tab", "일 맡기기");
            songText = VillageText.Get("village.serenade.title", "저녁 연주");
            growText = VillageText.Get("ranch.grow", "목장 넓히기");
            foodText = VillageText.Get("ranch.feed", "먹이 주기");
            morningText = VillageText.Get("ranch.every_morning", "아침마다");
            confirmText = VillageText.Get("village.ranch.sell_confirm", "한 번 더 누르면 팔아요");
            emptyText = VillageText.Get("village.ranch.empty", "아직 목장에 라비가 없어요. 서식지에서 테이밍해 데려와요");
            canGrow = save.LevelOf(BuildingId.Ranch) < BuildingRules.MaxLevel;
            capacityShown = VillageRules.RanchCapacity(save);
            countText = VillageText.Format("ranch.count", "라비 {0}/{1} · 동료 {2}/{3}", save.Ranch.Count, capacityShown, save.CompanionIds.Count, save.CompanionSlots);
            var counts = new int[CraftMaterials.Count];
            tonightText = VillageText.Format("village.ranch.produce_tonight", "내일 아침 재료 +{0}", RanchProduceRules.Tonight(save, counts));
            tonightIcon = VillageGui.MaterialIcon(RanchProduceRules.Most(counts));

            spots.Clear();
            selected = -1;
            foreach (var m in save.Ranch)
            {
                var spec = MonsterCatalog.Get(m.SpeciesId);
                MonsterGrowth growth = null;
                foreach (var g in grown) if (g.Monster == m) growth = g;
                var tag = RanchMeadowRules.TagOf(save, m.Id);
                if (m.Id == SelectedId) selected = spots.Count;
                spots.Add(new Spot
                {
                    Monster = m, Growth = growth, Species = m.SpeciesId, Tag = tag,
                    Name = VillageText.LabiName(m),
                    TagText = tag == RanchTag.Companion ? VillageText.Get("village.ranch.companion_on", "함께 가요")
                        : tag == RanchTag.Hungry ? VillageText.Get("ranch.tag.hungry", "배고파요")
                        : tag == RanchTag.Working ? VillageText.Get("ranch.tag.working", "일해요")
                        : tag == RanchTag.Growing ? VillageText.Get("village.ranch.companion_kid", "자라는 중") : null,
                    GrownText = growth == null ? null : growth.LevelUps > 0 ? VillageText.Format("village.level", "{0}레벨", m.Level) + "!"
                        : VillageText.Format("village.ranch.exp_gain", "경험치 +{0}", growth.Gained),
                    KnowsSong = spec != null, Likes = spec != null ? spec.LikedInstrument : Instrument.Flute,
                    Phase = m.Id * 1.7f,
                    LumiKeys = m.IsVariant ? new[] { "lumi.front." + m.SpeciesId, "lumi.sing." + m.SpeciesId, "lumi.happy." + m.SpeciesId, "lumi.alert." + m.SpeciesId } : null,
                    KidKeys = tag == RanchTag.Growing ? KidKeysOf(m) : null
                });
            }
            BuildSongs(save);
            if (selected >= 0) BuildPicked(save, areas, downed);
        }

        private static string[] KidKeysOf(MonsterInstance m)
        {
            string end = PictureCache.Kid + (m.IsVariant ? PictureCache.Lumi : "");
            return new[] { LabiPickerScreen.FrontPath(m.SpeciesId) + end, LabiPickerScreen.SingPath(m.SpeciesId) + end,
                LabiPickerScreen.HappyPath(m.SpeciesId) + end, LabiPickerScreen.AlertPath(m.SpeciesId) + end };
        }

        private const float KidSize = 0.68f;
        // 새끼는 같은 자리에 발을 두고 작게 선다.
        private static Rect KidRect(Rect r) { return new Rect(r.center.x - r.width * KidSize / 2, r.yMax - r.height * KidSize, r.width * KidSize, r.height * KidSize); }

        private void BuildSongs(SaveData save)
        {
            songHelp = VillageText.Format("village.serenade.help", "좋아하는 악기 소리를 들은 라비는 오늘 기분이 좋고 경험치가 {0} 올라요", SerenadeRules.ListenExp);
            songDone = SerenadeRules.PlayedToday(save)
                ? VillageText.Format("village.serenade.done", "오늘 저녁 연주: {0} · {1}마리가 들었어요",
                    VillageText.InstrumentName(save.SerenadeInstrument), SerenadeRules.ListenerCount(save, save.SerenadeInstrument))
                : null;
            for (int i = 0; i < Songs; i++)
            {
                var inst = WorkshopSlotRules.Order[i];
                songOwned[i] = save.OwnedInstruments.Contains(inst);
                songFans[i] = SerenadeRules.ListenerCount(save, inst);
                songTexts[i] = VillageText.Format("village.serenade.button", "{0} · {1}마리", VillageText.InstrumentName(inst), songFans[i]);
            }
        }

        private void BuildPicked(SaveData save, HashSet<RanchArea> areas, List<int> downed)
        {
            var spot = spots[selected];
            var m = spot.Monster;
            var spec = MonsterCatalog.Get(m.SpeciesId);
            bool happy = SerenadeRules.IsHappy(save, spec, areas);
            shownLevel = shownLeft = -1;
            stats[0] = m.Hp.ToString();
            stats[1] = m.Attack.ToString();
            stats[2] = m.Speed.ToString();
            var p = spec != null ? RanchProduceRules.Of(m, spec, happy, save.Day) : default(RanchProduce);
            produceIcons[0] = VillageGui.MaterialIcon(p.Main);
            produceTexts[0] = p.MainAmount > 0 ? p.MainAmount.ToString() : null;
            produceIcons[1] = VillageGui.MaterialIcon(p.Extra);
            produceTexts[1] = p.ExtraAmount > 0 ? p.ExtraAmount.ToString() : null;

            // 액자의 한 줄: 방금 자란 것 → 먹이가 없어 쉬는 까닭 → 기분
            moodBad = false;
            moodGood = happy;
            if (spot.Growth != null && spot.Growth.LevelUps > 0) { moodText = RanchPanel.StatUps(spot.Growth); moodGood = true; }
            else if (spot.Tag == RanchTag.Hungry) { moodText = VillageText.Get("ranch.hungry_why", "먹이밭에서 먹이를 만들어야 일해요"); moodBad = true; }
            else if (spot.Tag == RanchTag.Growing) { moodText = RanchPanel.KidText(m); moodGood = true; } // 새끼는 언제 다 크는지가 가장 궁금하다
            else moodText = RanchPanel.MoodText(save, spec, happy, areas);

            companionOn = save.CompanionIds.Contains(m.Id);
            // 오늘 쓰러진 라비는 그날은 쉰다. 이미 동료였다면 빼기만 할 수 있다.
            bool kid = spot.Tag == RanchTag.Growing; // 새끼는 다 커야 함께 간다
            resting = !companionOn && (kid || downed.Contains(m.Id));
            goText = kid ? VillageText.Get("village.ranch.companion_kid", "자라는 중") : resting ? VillageText.Get("village.ranch.resting", "오늘은 쉬어요")
                : companionOn ? VillageText.Get("ranch.stay", "목장에 두기") : VillageText.Get("ranch.go_with", "함께 가기");
            sellText = spec != null ? VillageText.Format("village.ranch.sell", "팔기 {0}멜", RanchRules.SellPrice(m, spec)) : null;

            fedText = m.LastFedDay != save.Day ? null : VillageText.Format("village.ranch.full_produce", "오늘은 배불러요 · 내일 재료 +{0}",
                RanchProduceRules.FedBonus + (m.LastFedFavorite && RanchRules.FavoriteFoodEnabled ? RanchRules.FavoriteExtra : 0));
            int pantry = save.LevelOf(BuildingId.Pantry);
            for (int f = 0; f < Foods; f++)
            {
                prices[f] = RanchRules.FoodCost((Food)f, pantry).ToString();
                favorite[f] = RanchRules.IsFavorite(m.SpeciesId, (Food)f);
            }
        }

        /// <summary>일 맡기기·넓히기 창 뒤에 까는 같은 풀밭(어둡게).</summary>
        public static void DrawBack(float bright)
        {
            MenuDraw.Backdrop(UiSkin.MeadowDusk); // 그림을 읽는 첫 프레임에 마을이 비쳐 번쩍이지 않게
            HudZones.NewLayer();
            PictureCache.DrawCover(MenuDraw.ToScreen(new UiRect(0, 0, MenuDraw.LogicalWidth, MenuDraw.LogicalHeight)), PictureCache.Get(BackPath), new Color(bright, bright, bright, 1f));
        }

        /// <param name="grow">저녁 연주로 자라는 막대가 찬 정도(0~1). 1이면 다 자랐다.</param>
        public RanchAction Draw(float grow)
        {
            int w = MenuDraw.LogicalWidth, h = MenuDraw.LogicalHeight;
            if (layout == null || layoutW != w || layoutH != h || layoutCount != spots.Count)
                layout = RanchMeadowLayout.For(layoutW = w, layoutH = h, layoutCount = spots.Count);
            var l = layout;
            var expand = spots.Count > 0 ? l.Grow : l.Song; // 라비가 없으면 저녁 연주 단추가 없으니 그 자리로 당긴다
            DrawBack(1f);
            DrawField(l, grow);
            GladeGui.Sign(l.SignX, l.SignY, title);
            DrawNote(l.Count, "icon.hud.ranch", countText);
            if (spots.Count > 0) DrawNote(l.Tonight, tonightIcon, tonightText);
            DrawNote(l.Coins, VillageGui.CoinIcon, coins);
            CabinRoomView.IconButton(l.Jobs, jobsText, "Ranch/icon_work", 20, UiPart.Button, 16);
            if (spots.Count > 0) CabinRoomView.IconButton(l.Song, songText, "Ranch/icon_note", 20, SongOpen ? UiPart.ButtonOn : UiPart.Button, 16);
            if (canGrow) CabinRoomView.IconButton(expand, growText, "Workshop/icon_up", 20, UiPart.Button, 16);
            if (selected >= 0) DrawPicked(l, grow);
            else GladeGui.WrappedNote(l.Empty.X, l.Empty.Y, l.Empty.W, emptyText, 0);
            bool leave = CabinRoomView.BackKey(w, h, leaveText);
            if (SongOpen) DrawSongs(l);

            if (leave) return RanchAction.Leave;
            if (SongOpen)
            {
                var done = SongInput(l);
                if (done != RanchAction.None) return done;
            }
            if (CabinRoomView.Pressed(l.Jobs)) return RanchAction.Jobs;
            if (canGrow && CabinRoomView.Pressed(expand)) return RanchAction.Grow;
            if (spots.Count > 0 && CabinRoomView.Pressed(l.Song))
            {
                SongOpen = !SongOpen;
                sellArmed = false;
                AudioService.PlaySfx(SoundKeys.UiTab);
            }
            if (selected < 0) return RanchAction.None;
            var act = PickedInput(l);
            if (act != RanchAction.None) return act;
            // 앞줄 라비가 뒷줄 라비에 조금 겹쳐 서니, 보이는 대로 앞줄부터 누른 것으로 친다
            for (int i = spots.Count - 1; i >= 0; i--)
                if (CabinRoomView.Pressed(l.Hits[i]) && i != selected)
                {
                    SelectedId = spots[i].Monster.Id;
                    sellArmed = false;
                    AudioService.PlaySfx(SoundKeys.UiTab);
                    NeedsRebuild = true;
                    break;
                }
            return RanchAction.None;
        }

        /// <summary>고른 라비가 바뀌어 액자 글을 다시 만들어야 한다(RanchPanel이 보고 끈다).</summary>
        public bool NeedsRebuild;

        private RanchAction PickedInput(RanchMeadowLayout l)
        {
            if (!resting && CabinRoomView.Pressed(l.Go)) { sellArmed = false; return RanchAction.Companion; }
            if (sellText != null && CabinRoomView.Pressed(l.Sell))
            {
                if (sellArmed) { sellArmed = false; return RanchAction.Sell; }
                sellArmed = true;
                AudioService.PlaySfx(SoundKeys.UiArm);
            }
            if (fedText != null) return RanchAction.None;
            for (int f = 0; f < Foods; f++)
                if (CabinRoomView.Pressed(l.Medals[f]))
                {
                    sellArmed = false;
                    PickedFood = (Food)f;
                    return RanchAction.Feed;
                }
            return RanchAction.None;
        }

        private RanchAction SongInput(RanchMeadowLayout l)
        {
            if (songDone == null)
                for (int i = 0; i < Songs; i++)
                    if (songOwned[i] && songFans[i] > 0 && CabinRoomView.Pressed(l.SongMedals[i]))
                    {
                        PickedInstrument = WorkshopSlotRules.Order[i];
                        return RanchAction.Serenade;
                    }
            CabinRoomView.Pressed(l.SongNote); // 쪽지를 눌러도 뒤의 라비가 골라지지 않게 삼킨다
            return RanchAction.None;
        }

        // ---------- 풀밭 ----------

        private void DrawField(RanchMeadowLayout l, float grow)
        {
            if (Event.current.type != EventType.Repaint) return;
            float s = MenuDraw.Scale;
            int hover = -1, song = HoveredSong(l);
            if (!SongOpen)
                for (int i = spots.Count - 1; i >= 0 && hover < 0; i--)
                    if (MenuDraw.ToScreen(l.Hits[i]).Contains(Event.current.mousePosition)) hover = i;
            for (int i = 0; i < spots.Count; i++)
            {
                var r = MenuDraw.ToScreen(l.Labi[i]);
                // 저녁 연주 쪽지에서 악기에 마우스를 올리면 그 소리를 좋아하는 라비가 빛난다
                bool fan = song >= 0 && spots[i].KnowsSong && spots[i].Likes == WorkshopSlotRules.Order[song];
                bool on = song >= 0 ? fan : i == selected;
                if (on || i == hover) ResultFx.Glow(new Rect(r.x - 6 * s, r.y - 8 * s, r.width + 12 * s, r.height + 16 * s), PickGlow, on ? 2f : 0.9f);
                DrawLabi(r, spots[i], fan);
            }
            // 이름표는 라비를 모두 그린 뒤에 달아야 앞줄에 가리지 않는다
            for (int i = 0; i < spots.Count; i++) DrawTag(MenuDraw.ToScreen(l.Tags[i]), spots[i], i == selected, i == hover, grow);
        }

        // 숨 쉬듯 아주 조금 오르내린다. 발은 땅에 붙어 있고 그림자는 움직이지 않는다.
        private static void DrawLabi(Rect r, Spot spot, bool sing)
        {
            // 노래하는 그림을 아직 읽는 중이면 정면 그림을 그대로 둔다(라비가 잠깐 사라져 보이지 않게)
            var singing = sing ? spot.Picture(LabiPickerScreen.SingPath(spot.Species), 1) : null;
            var tex = singing != null ? singing : spot.Picture(LabiPickerScreen.FrontPath(spot.Species), 0);
            if (tex == null) tex = spot.Picture(LabiPickerScreen.AlertPath(spot.Species), 3); // 정면 그림이 없는 라비
            if (tex == null) return;
            if (spot.KidKeys != null) r = KidRect(r);
            float k = Mathf.Min(r.width / tex.width, r.height / tex.height), w = tex.width * k;
            Shade(r, w);
            float wave = singing != null ? Mathf.Sin(Time.realtimeSinceStartup * 3.7f + spot.Phase) * 0.014f : Mathf.Sin(Time.realtimeSinceStartup * 1.5f + spot.Phase) * 0.008f;
            float h = tex.height * k * (1f + wave);
            w *= 1f - wave * 0.5f;
            GUI.DrawTexture(new Rect(r.center.x - w / 2, r.yMax - h, w, h), tex);
        }

        // 발밑의 부드러운 그늘. 공용 발 그림자는 작은 방 그림용이라 풀밭에 크게 쓰면 네모나 보인다.
        private static void Shade(Rect feet, float width)
        {
            float w = width * 0.9f, h = width * 0.2f;
            ResultFx.Glow(new Rect(feet.center.x - w / 2, feet.yMax - h * 0.62f, w, h), FootShade, 1.6f);
        }

        private static void DrawTag(Rect at, Spot spot, bool on, bool hover, float grow)
        {
            float s = MenuDraw.Scale;
            if (spot.Growth != null && grow < 1f)
            {
                int level;
                double exp;
                spot.Growth.At(grow, out level, out exp);
                DrawBar(new Rect(at.center.x - 32 * s, at.y + 5 * s, 64 * s, 10 * s), (float)(exp / MonsterInstance.ExpFor(level)));
                return;
            }
            bool grew = spot.GrownText != null && !on && !hover;
            string text = grew ? spot.GrownText : on || hover ? spot.Name : spot.TagText;
            if (text == null) return;
            bool companion = spot.Tag == RanchTag.Companion && !on && !grew;
            bool dark = grew || companion;
            float lead = !grew && !on && !hover && spot.Tag == RanchTag.Working ? 16 * s : 0;
            var st = MenuDraw.Style(1, TextAnchor.MiddleCenter);
            float tw = Mathf.Min(Hud.TextWidth(text, st), at.width - lead - 10 * s), w = tw + lead + 14 * s;
            var t = new Rect(Mathf.Round(at.center.x - w / 2), at.y, w, at.height);
            UiSkin.Round(t, 9 * s, dark ? UiSkin.SwitchOnEdge : on ? UiSkin.AccentFill : UiSkin.Line);
            UiSkin.Round(new Rect(t.x + 1.4f * s, t.y + 1.4f * s, t.width - 2.8f * s, t.height - 2.8f * s), 7.6f * s, dark ? UiSkin.SwitchOnEdge : on ? UiSkin.Selected : UiSkin.PanelFill);
            if (lead > 0) VillageGui.Icon(new Rect(t.x + 5 * s, t.y + 3 * s, 14 * s, 14 * s), "icon.work.carry", 2);
            bool hungry = text == spot.TagText && spot.Tag == RanchTag.Hungry;
            WorkshopWallView.FitScreen(new Rect(t.x + 7 * s + lead, t.y, tw + 3 * s, t.height), text, dark ? UiSkin.TextOnDark : hungry ? UiSkin.Warn : on ? UiSkin.Accent : UiSkin.Text);
        }

        private static void DrawBar(Rect r, float ratio)
        {
            float s = MenuDraw.Scale, rad = r.height / 2, t = 1.4f * s;
            UiSkin.Round(r, rad, UiSkin.WoodDark);
            var inner = new Rect(r.x + t, r.y + t, r.width - 2 * t, r.height - 2 * t);
            UiSkin.Round(inner, rad - t, UiSkin.BarEmpty);
            float w = inner.width * Mathf.Clamp01(ratio);
            if (w > inner.height) UiSkin.Round(new Rect(inner.x, inner.y, w, inner.height), rad - t, UiSkin.AccentFill);
        }

        // ---------- 고른 라비 ----------

        private static void DrawNote(UiRect r, string icon, string text)
        {
            GladeGui.Paper(r, false);
            HudZones.Mark(MenuDraw.ToScreen(r));
            VillageGui.Icon(MenuDraw.ToScreen(new UiRect(r.X + 12, r.Y + 6, 16, 16)), icon, 2);
            GladeGui.Fit(new UiRect(r.X + 32, r.Y, r.W - 42, r.H), text, UiSkin.Text, TextAnchor.MiddleLeft);
        }

        private void DrawPicked(RanchMeadowLayout l, float grow)
        {
            var spot = spots[selected];
            GladeGui.Frame(l.Frame);
            int level = spot.Monster.Level;
            double exp = spot.Monster.Exp;
            if (spot.Growth != null && grow < 1f) spot.Growth.At(grow, out level, out exp);
            int need = MonsterInstance.ExpFor(level), left = Mathf.Max(0, need - (int)exp);
            if (level != shownLevel || left != shownLeft)
            {
                shownLevel = level;
                shownLeft = left;
                levelText = VillageText.Format("village.level", "{0}레벨", level);
                expText = VillageText.Format("level.window.to_next", "다음 레벨까지 {0}", left);
            }
            DrawName(MenuDraw.ToScreen(l.Name), spot.Name);
            if (Event.current.type == EventType.Repaint) DrawPortrait(MenuDraw.ToScreen(l.Picture), spot);
            if (Event.current.type == EventType.Repaint) DrawBar(MenuDraw.ToScreen(l.Exp), (float)(exp / need));
            GladeGui.Fit(new UiRect(l.Exp.X + 8, l.Exp.Y, l.Exp.W - 16, l.Exp.H), expText, UiSkin.Text);
            DrawIconRow(MenuDraw.ToScreen(l.StatRow), null, StatIcons, stats, 3);
            DrawIconRow(MenuDraw.ToScreen(l.Produce), morningText, produceIcons, produceTexts, 2);
            GladeGui.Fit(l.Mood, moodText, moodBad ? UiSkin.Warn : moodGood ? UiSkin.Good : UiSkin.Dim);
            DrawFood(l);
            CabinRoomView.IconButton(l.Go, goText, null, 0, resting ? UiPart.ButtonLock : companionOn ? UiPart.Button : UiPart.ButtonGo, 19);
            if (sellText != null) CabinRoomView.IconButton(l.Sell, sellText, null, 0, sellArmed ? UiPart.ButtonOn : UiPart.Button, 13);
            if (sellArmed) GladeGui.Fit(l.Hint, confirmText, UiSkin.Warn, TextAnchor.MiddleRight);
        }

        private void DrawName(Rect r, string name)
        {
            if (Event.current.type != EventType.Repaint) return;
            float s = MenuDraw.Scale;
            var tagStyle = MenuDraw.Style(1, TextAnchor.MiddleCenter);
            float tagW = Hud.TextWidth(levelText, tagStyle) + 16 * s, gap = 7 * s;
            int size = 22;
            var st = GladeGui.Round(name, size, TextAnchor.MiddleLeft);
            while (size > 12 && Hud.TextWidth(name, st) > r.width - tagW - gap) st = GladeGui.Round(name, --size, TextAnchor.MiddleLeft);
            float nw = Hud.TextWidth(name, st), x = r.center.x - (nw + gap + tagW) / 2;
            UiSkin.Label(new Rect(x, r.y, nw + 3 * s, r.height), name, st, UiSkin.Accent);
            var t = new Rect(x + nw + gap, r.center.y - 10 * s, tagW, 20 * s);
            UiSkin.Round(t, 9 * s, UiSkin.AccentFill);
            UiSkin.Round(new Rect(t.x + 1.4f * s, t.y + 1.4f * s, t.width - 2.8f * s, t.height - 2.8f * s), 7.6f * s, UiSkin.Selected);
            UiSkin.Label(t, levelText, MenuDraw.Style(1, TextAnchor.MiddleCenter), UiSkin.Text);
        }

        private static void DrawPortrait(Rect r, Spot spot)
        {
            var tex = spot.Picture(LabiPickerScreen.HappyPath(spot.Species), 2);
            if (tex == null) tex = spot.Picture(LabiPickerScreen.FrontPath(spot.Species), 0);
            if (tex == null) return;
            if (spot.KidKeys != null) r = KidRect(r);
            Shade(r, r.width);
            PictureCache.DrawFit(r, tex, Color.white);
        }

        // 그림 + 수를 가운데로 모아 한 줄에 늘어놓는다(능력치, 아침 재료).
        private static void DrawIconRow(Rect r, string lead, string[] icons, string[] texts, int count)
        {
            if (Event.current.type != EventType.Repaint) return;
            float s = MenuDraw.Scale, icon = 17 * s, gap = 14 * s;
            var st = MenuDraw.Style(1, TextAnchor.MiddleLeft);
            float leadW = lead != null ? Hud.TextWidth(lead, st) + 7 * s : 0, total = leadW - gap;
            for (int i = 0; i < count; i++) if (texts[i] != null) total += icon + 4 * s + Hud.TextWidth(texts[i], st) + gap;
            float x = r.center.x - total / 2;
            if (lead != null) UiSkin.Label(new Rect(x, r.y, leadW, r.height), lead, st, UiSkin.Dim);
            x += leadW;
            for (int i = 0; i < count; i++)
            {
                if (texts[i] == null) continue;
                float tw = Hud.TextWidth(texts[i], st);
                VillageGui.Icon(new Rect(Mathf.Round(x), Mathf.Round(r.center.y - icon / 2), icon, icon), icons[i], 2);
                UiSkin.Label(new Rect(x + icon + 4 * s, r.y, tw + 3 * s, r.height), texts[i], st, UiSkin.Text);
                x += icon + 4 * s + tw + gap;
            }
        }

        private void DrawFood(RanchMeadowLayout l)
        {
            GladeGui.Head(l.FoodHead.X, l.FoodHead.Y, l.FoodHead.W, foodText);
            if (fedText != null) { GladeGui.TwoLines(l.Fed, fedText, UiSkin.Good); return; }
            if (Event.current.type != EventType.Repaint) return;
            float s = MenuDraw.Scale;
            for (int f = 0; f < Foods; f++)
            {
                var r = MenuDraw.ToScreen(l.Medals[f]);
                DrawMedal(r, FoodPictures[f], favorite[f], true);
                // 제일 좋아하는 먹이는 하트 하나로 알린다
                if (favorite[f]) PictureCache.DrawFit(new Rect(r.xMax - 9 * s, r.y - 5 * s, 17 * s, 15 * s), PictureCache.Get(HeartPath), Color.white);
                var p = MenuDraw.ToScreen(l.Prices[f]);
                var st = MenuDraw.Style(1, TextAnchor.MiddleLeft);
                float tw = Hud.TextWidth(prices[f], st), x = p.center.x - (tw + 17 * s) / 2;
                VillageGui.Icon(new Rect(Mathf.Round(x), Mathf.Round(p.center.y - 7 * s), 14 * s, 14 * s), VillageGui.CoinIcon, 2);
                UiSkin.Label(new Rect(x + 17 * s, p.y, tw + 3 * s, p.height), prices[f], st, UiSkin.Text);
            }
        }

        private static void DrawMedal(Rect r, string picture, bool on, bool open)
        {
            float s = MenuDraw.Scale, t = (on ? 3 : 2) * s, rad = r.width / 2;
            if (on) ResultFx.Glow(new Rect(r.x - 8 * s, r.y - 8 * s, r.width + 16 * s, r.height + 16 * s), UiSkin.AccentFill, 0.9f);
            UiSkin.Round(r, rad, on ? UiSkin.AccentFill : open ? UiSkin.WoodLight : UiSkin.RoleLockEdge);
            UiSkin.Round(new Rect(r.x + t, r.y + t, r.width - 2 * t, r.height - 2 * t), rad - t,
                !open ? UiSkin.RoleLock : r.Contains(Event.current.mousePosition) ? UiSkin.KeyFaceHover : on ? UiSkin.Selected : UiSkin.PanelFill);
            float pad = r.width * 0.17f;
            PictureCache.DrawFit(new Rect(r.x + pad, r.y + pad, r.width - 2 * pad, r.height - 2 * pad), PictureCache.Get(picture), open ? Color.white : FaintPicture);
        }

        // ---------- 저녁 연주 쪽지 ----------

        private int HoveredSong(RanchMeadowLayout l)
        {
            if (!SongOpen || songDone != null) return -1;
            for (int i = 0; i < Songs; i++) if (songOwned[i] && MenuDraw.ToScreen(l.SongMedals[i]).Contains(Event.current.mousePosition)) return i;
            return -1;
        }

        private void DrawSongs(RanchMeadowLayout l)
        {
            HudZones.BeginAllowEdge(); // 풀밭 위에 잠깐 겹쳐 뜨는 쪽지다
            GladeGui.Paper(l.SongNote, false);
            GladeGui.Head(l.SongHead.X, l.SongHead.Y, l.SongHead.W, songText);
            GladeGui.TwoLines(l.SongHelp, songHelp, UiSkin.Dim);
            if (songDone != null) GladeGui.TwoLines(l.SongDone, songDone, UiSkin.Good);
            else if (Event.current.type == EventType.Repaint)
                for (int i = 0; i < Songs; i++)
                {
                    if (!songOwned[i]) continue;
                    DrawMedal(MenuDraw.ToScreen(l.SongMedals[i]), SongPictures[i], false, songFans[i] > 0);
                    GladeGui.Fit(l.SongTexts[i], songTexts[i], songFans[i] > 0 ? UiSkin.Text : UiSkin.Dim);
                }
            HudZones.EndAllowEdge();
        }
    }
}
