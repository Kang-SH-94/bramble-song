// 역할: 목장 창. 괴물 목록(동료 고르기, 먹이 주기, 팔기)과 목장 레벨 올리기.
// 붙이는 곳: 없음 (일반 C# 클래스). VillageScreen이 목장 문 앞에서 E를 누르면 연다.
using System.Collections.Generic;
using BrambleSong.Audio;
using BrambleSong.Logic.Sound;
using BrambleSong.Logic;
using UnityEngine;

namespace BrambleSong.Village
{
    public sealed class RanchPanel : VillagePanel
    {
        private static readonly Food[] Foods = { Food.Meat, Food.Berry, Food.Honey };
        private static readonly Instrument[] Instruments = { Instrument.Flute, Instrument.Drum, Instrument.Harp };
        // 저녁 연주 가락(자장가처럼 내려앉는 여섯 음). 키 하나=가락 토막 원칙대로 음은 화음 안에서만 고른다.
        private static readonly int[] LullabyNotes = { 72, 76, 79, 76, 74, 72 };
        private const double LullabyStep = 0.32;

        private readonly BuildingSection building;
        // 괴물 줄 글자는 바뀔 때만 다시 만든다(OnGUI는 한 프레임에 여러 번 불린다).
        private readonly List<string> rowTexts = new List<string>();
        private readonly List<string> moodTexts = new List<string>();
        private readonly List<string> foodLabels = new List<string>();
        // 능력치 칸(아이콘 + 숫자)에 쓰는 숫자 글. 한 줄 글("체력 3 · 힘 2 …")은 칸 구분이 안 돼 아이콘 칸으로 바꿨다(12-17).
        private readonly List<string> hpTexts = new List<string>();
        private readonly List<string> attackTexts = new List<string>();
        private readonly List<string> speedTexts = new List<string>();
        // 라비마다 하루 산물 칸(첫 재료, 덤 재료). 덤이 없으면 null. 목장은 멜 대신 재료를 낸다(RanchProduceRules).
        private readonly List<string> produceIcons = new List<string>();
        private readonly List<string> produceTexts = new List<string>();
        private readonly List<string> extraIcons = new List<string>();
        private readonly List<string> extraTexts = new List<string>();
        private readonly int[] tonightCounts = new int[CraftMaterials.Count];
        private string tonightIcon = "icon.mat.wood";
        private readonly List<string> levelTexts = new List<string>();
        private readonly List<string> sellLabels = new List<string>();
        private readonly List<string> portraitKeys = new List<string>();
        private readonly List<bool> happyFlags = new List<bool>();
        private readonly List<string> sellIds = new List<string>();
        private readonly string[] serenadeLabels = new string[3];
        private readonly int[] serenadeCounts = new int[3];
        private string serenadeDone;
        private string tonight;
        private string header;
        private int builtForVersion = -1;
        private int version;

        public RanchPanel(VillageContext ctx) : base(ctx)
        {
            building = new BuildingSection(ctx, BuildingId.Ranch);
        }

        /// <summary>처음 열 때 한 번 뜨는 도움말(TutorialFlow). 아직 안 지었으면 짓기 안내(마을 첫 카드)가 대신 뜬다.</summary>
        public override TutorialSignal HelpSignal
        {
            get
            {
                int level = Ctx.Save.LevelOf(BuildingId.Ranch);
                if (level <= 0) return TutorialSignal.None;
                // 2레벨부터 구역이 늘어난다: 목장 소개 카드를 본 뒤에는 "구역이 무엇인지" 카드를 한 번 띄운다.
                // 창 안에서 2레벨로 올리면 VillageScreen이 매 프레임 알리므로 바로 뜬다(사용자 12-17 "처음 업그레이드할 때 도움말").
                if (level >= 2 && BrambleSong.Guide.Tutorial.Flow.HasSeen(TutorialOnce.RanchIntro)) return TutorialSignal.RanchZonesOpened;
                return TutorialSignal.RanchOpened;
            }
        }

        public override string Title { get { return VillageText.BuildingName(BuildingId.Ranch); } }

        protected override string[] Tabs
        {
            get { return new[] { VillageText.Get("village.tab.monsters", "라비"), VillageText.Get("village.tab.building", "건물") }; }
        }

        public override void Open()
        {
            base.Open();
            version++;
        }

        protected override BuildingId? HeaderBuilding { get { return BuildingId.Ranch; } }

        // 괴물 카드 칸(논리 픽셀). 오른쪽 250은 버튼 두 줄(동료·팔기 / 먹이 셋), 왼쪽은 그림 칸과 글 세 줄.
        private const float CardH = 58, ButtonsW = 250;
        private float RowHeight { get { return (CardH + 4) * VillageGui.S; } }
        // 저녁 연주 칸(제목·악기 버튼 한 줄 + 설명 한 줄) 높이.
        private const float SerenadeH = 46;

        protected override float ContentHeight(float width)
        {
            if (Tab == 1) return building.Height;
            // 저녁 연주 칸은 목장에 괴물이 있을 때만 그린다(빈 목장 창에 빈 자리가 남지 않게 DrawContent와 같이 판단).
            float serenade = Ctx.Save.Ranch.Count > 0 ? (SerenadeH + 4) * VillageGui.S : 0;
            return 26 * VillageGui.S + serenade + Mathf.Max(1, Ctx.Save.Ranch.Count) * RowHeight;
        }

        private void Rebuild()
        {
            var save = Ctx.Save;
            int stamp = VillageGui.Stamp(save) * 31 + version;
            if (builtForVersion == stamp) return;
            builtForVersion = stamp;
            header = VillageText.Format("village.ranch.header", "라비 {0}/{1}마리 · 동료 {2}/{3}",
                save.Ranch.Count, VillageRules.RanchCapacity(save), save.CompanionIds.Count, save.CompanionSlots);
            System.Array.Clear(tonightCounts, 0, tonightCounts.Length);
            tonight = VillageText.Format("village.ranch.produce_tonight", "내일 아침 재료 +{0}", RanchProduceRules.Tonight(save, tonightCounts));
            tonightIcon = VillageGui.MaterialIcon(RanchProduceRules.Most(tonightCounts));
            var areas = Ctx.Root.RanchAreas();
            rowTexts.Clear();
            hpTexts.Clear();
            attackTexts.Clear();
            speedTexts.Clear();
            produceIcons.Clear();
            produceTexts.Clear();
            extraIcons.Clear();
            extraTexts.Clear();
            moodTexts.Clear();
            happyFlags.Clear();
            levelTexts.Clear();
            sellIds.Clear();
            portraitKeys.Clear();
            foreach (var m in save.Ranch)
            {
                var spec = MonsterCatalog.Get(m.SpeciesId);
                bool happy = SerenadeRules.IsHappy(save, spec, areas);
                var produce = spec != null ? RanchProduceRules.Of(m, spec, happy, save.Day) : default(RanchProduce);
                // 기분이 좋으면 그렇다고, 아니면 좋아하는 구역과 그 구역이 열리는 목장 레벨을 알려 목장을 키울 이유를 보여 준다.
                string mood = "";
                if (happy && SerenadeRules.Heard(save, spec) && !(spec.FavoriteArea != RanchArea.None && areas.Contains(spec.FavoriteArea)))
                    mood = VillageText.Get("village.ranch.happy_song", "연주를 듣고 기분 좋음");
                else if (happy) mood = VillageText.Get("village.ranch.happy", "기분 좋음");
                else if (spec != null && spec.FavoriteArea != RanchArea.None)
                    mood = VillageText.Format("village.ranch.wants", "{0} 구역을 좋아해요(목장 {1}레벨)",
                        HintText.AreaName(spec.FavoriteArea), VillageRules.RanchLevelFor(spec.FavoriteArea));
                rowTexts.Add(VillageText.MonsterName(m.SpeciesId) + (m.IsVariant ? " ★" : ""));
                hpTexts.Add(m.Hp.ToString());
                attackTexts.Add(m.Attack.ToString());
                speedTexts.Add(m.Speed.ToString());
                produceIcons.Add(VillageGui.MaterialIcon(produce.Main));
                produceTexts.Add(VillageText.Format("village.ranch.produce_amount", "+{0}", produce.MainAmount));
                extraIcons.Add(produce.ExtraAmount > 0 ? VillageGui.MaterialIcon(produce.Extra) : null);
                extraTexts.Add(produce.ExtraAmount > 0 ? VillageText.Format("village.ranch.produce_amount", "+{0}", produce.ExtraAmount) : null);
                levelTexts.Add(VillageText.Format("village.level", "{0}레벨", m.Level));
                moodTexts.Add(mood);
                happyFlags.Add(happy);
                sellIds.Add("sell" + m.Id);
                portraitKeys.Add("monster." + m.SpeciesId + (m.IsVariant ? ".variant" : "") + ".idle.0");
            }
            for (int k = 0; k < Instruments.Length; k++)
            {
                serenadeCounts[k] = SerenadeRules.ListenerCount(save, Instruments[k]);
                serenadeLabels[k] = VillageText.Format("village.serenade.button", "{0} · {1}마리", VillageText.InstrumentName(Instruments[k]), serenadeCounts[k]);
            }
            serenadeDone = SerenadeRules.PlayedToday(save)
                ? VillageText.Format("village.serenade.done", "오늘 저녁 연주: {0} · {1}마리가 들었어요",
                    VillageText.InstrumentName(save.SerenadeInstrument), SerenadeRules.ListenerCount(save, save.SerenadeInstrument))
                : null;
            foodLabels.Clear();
            int pantry = save.LevelOf(BuildingId.Pantry);
            foreach (var f in Foods) foodLabels.Add(VillageText.FoodName(f) + " " + RanchRules.FoodCost(f, pantry));
            sellLabels.Clear();
            foreach (var m in save.Ranch)
            {
                var spec = MonsterCatalog.Get(m.SpeciesId);
                sellLabels.Add(VillageText.Format("village.ranch.sell", "팔기 {0}멜", spec != null ? RanchRules.SellPrice(m, spec) : 0));
            }
        }

        protected override void DrawContent(Rect r)
        {
            if (Tab == 1) { building.Draw(r); return; }
            Rebuild();
            float s = VillageGui.S;
            var save = Ctx.Save;
            var top = new Rect(r.x + 8 * s, r.y + 2 * s, r.width - 16 * s, 20 * s);
            VillageGui.Label(top, header, VillageGui.BodySize);
            float tw = VillageGui.TextWidth(tonight) + 14 * s;
            VillageGui.Chip(top.xMax - tw, top, tonightIcon, tonight);
            float y = r.y + 26 * s;
            if (save.Ranch.Count > 0)
            {
                DrawSerenade(new Rect(r.x + 6 * s, y, r.width - 12 * s, SerenadeH * s));
                y += (SerenadeH + 4) * s;
            }
            if (save.Ranch.Count == 0)
            {
                VillageGui.Label(new Rect(r.x + 8 * s, y, r.width - 16 * s, 20 * s), VillageText.Get("village.ranch.empty", "아직 목장에 라비가 없어요. 서식지에서 달래 데려와요"), VillageGui.BodySize, TextAnchor.MiddleLeft, false, VillageGui.Dim);
                return;
            }
            string confirm = VillageText.Get("village.ranch.sell_confirm", "한 번 더 누르면 팔아요");
            // 목록을 도는 중에 팔기로 목록이 바뀌면 안 되므로, 누른 일은 기억했다가 다 그린 뒤 한다.
            int sellId = -1;
            for (int i = 0; i < save.Ranch.Count && i < rowTexts.Count; i++)
            {
                var m = save.Ranch[i];
                bool isCompanion = save.CompanionIds.Contains(m.Id);
                var card = new Rect(r.x + 6 * s, y, r.width - 12 * s, CardH * s);
                VillageGui.Card(card, isCompanion);
                var well = new Rect(card.x + 6 * s, card.y + 6 * s, 46 * s, 46 * s);
                VillageGui.Well(well);
                VillageGui.Icon(well, portraitKeys[i], 2);

                float bx = card.xMax - (ButtonsW + 6) * s;
                float tx = well.xMax + 8 * s, textW = bx - tx - 8 * s;
                // 이름 + 레벨, 오른쪽 끝에 하루 수입
                float nameW = VillageGui.TextWidth(rowTexts[i], VillageGui.BodySize, true);
                VillageGui.Label(new Rect(tx, card.y + 3 * s, nameW + 2 * s, 18 * s), rowTexts[i], VillageGui.BodySize, TextAnchor.MiddleLeft, true);
                VillageGui.Label(new Rect(tx + nameW + 6 * s, card.y + 3 * s, 60 * s, 18 * s), levelTexts[i], VillageGui.BodySize, TextAnchor.MiddleLeft, false, VillageGui.Gold);
                // 능력치·수입은 하나씩 테 두른 칸(아이콘 + 숫자)으로: 체력·힘·빠르기, 오른쪽 끝에 하루 수입.
                float sy = card.y + 21 * s;
                float sx = VillageGui.ChipBox(tx, sy, 16 * s, "icon.hud.hp", hpTexts[i]);
                sx = VillageGui.ChipBox(sx, sy, 16 * s, "icon.hud.power", attackTexts[i]);
                VillageGui.ChipBox(sx, sy, 16 * s, "icon.hud.speed", speedTexts[i]);
                // 오른쪽 끝: 하루 산물(첫 재료 칸, 덤 재료가 있으면 그 오른쪽에 한 칸 더)
                float ew = extraTexts[i] != null ? VillageGui.ChipBoxWidth(extraTexts[i]) + 3 * s : 0;
                float iw = VillageGui.ChipBoxWidth(produceTexts[i]) + ew;
                float px = VillageGui.ChipBox(tx + textW - iw, card.y + 3 * s, 18 * s, produceIcons[i], produceTexts[i]);
                if (extraTexts[i] != null) VillageGui.ChipBox(px, card.y + 3 * s, 18 * s, extraIcons[i], extraTexts[i]);
                VillageGui.Label(new Rect(tx, card.y + 39 * s, textW, 16 * s), moodTexts[i], VillageGui.BodySize, TextAnchor.MiddleLeft, false, happyFlags[i] ? VillageGui.Good : VillageGui.Dim);

                // 오늘 서식지에서 쓰러진 괴물은 그날은 쉰다(동료로 못 고른다). 이미 동료였다면 빼기만 할 수 있다.
                bool downed = Ctx.Root.Day.DownedToday.Contains(m.Id);
                string companionLabel = downed && !isCompanion ? VillageText.Get("village.ranch.resting", "오늘은 쉬어요")
                    : isCompanion ? VillageText.Get("village.ranch.companion_on", "함께 가요") : VillageText.Get("village.ranch.companion_off", "동료로");
                // 버튼 너비는 네 언어 중 가장 긴 글에 맞춘다 (tools/fonts/check_text_widths.py의 마을 버튼 표와 같이 고친다).
                if (VillageGui.Button(new Rect(bx, card.y + 5 * s, 96 * s, 20 * s), companionLabel, !downed || isCompanion, isCompanion))
                    ToggleCompanion(m);
                var spec = MonsterCatalog.Get(m.SpeciesId);
                if (ConfirmButton(new Rect(bx + 100 * s, card.y + 5 * s, 150 * s, 20 * s), sellIds[i], sellLabels[i], confirm, spec != null))
                    sellId = m.Id;

                float by = card.y + 31 * s;
                if (m.LastFedDay == save.Day)
                {
                    VillageGui.Label(new Rect(bx, by, ButtonsW * s, 20 * s), VillageText.Get("village.ranch.full", "오늘은 배불러요"), VillageGui.BodySize, TextAnchor.MiddleLeft, false, VillageGui.Dim);
                }
                else
                {
                    for (int f = 0; f < Foods.Length; f++)
                    {
                        if (VillageGui.Button(new Rect(bx + f * 84 * s, by, 82 * s, 20 * s), foodLabels[f], true, false, FoodIcon(Foods[f]))) Feed(m, Foods[f]);
                    }
                }
                y += RowHeight;
            }
            if (sellId >= 0) Sell(sellId);
        }

        /// <summary>저녁 연주 칸: 가진 악기마다 버튼(그 악기를 좋아해서 들을 괴물 수), 연주한 날은 결과 한 줄.</summary>
        private void DrawSerenade(Rect card)
        {
            float s = VillageGui.S;
            var save = Ctx.Save;
            VillageGui.Card(card, false);
            var line1 = new Rect(card.x + 8 * s, card.y + 3 * s, card.width - 16 * s, 20 * s);
            var line2 = new Rect(card.x + 8 * s, card.y + 24 * s, card.width - 16 * s, 18 * s);
            VillageGui.Label(line2, VillageText.Get("village.serenade.help", "좋아하는 악기 소리를 들은 라비는 오늘 기분이 좋고 조금 자라요"), VillageGui.BodySize, TextAnchor.MiddleLeft, false, VillageGui.Dim);
            if (serenadeDone != null)
            {
                VillageGui.Label(line1, serenadeDone, VillageGui.BodySize, TextAnchor.MiddleLeft, false, VillageGui.Good);
                return;
            }
            string title = VillageText.Get("village.serenade.title", "저녁 연주");
            float tw = VillageGui.TextWidth(title, VillageGui.BodySize, true);
            VillageGui.Label(new Rect(line1.x, line1.y, tw + 2 * s, line1.height), title, VillageGui.BodySize, TextAnchor.MiddleLeft, true);
            float bx = line1.x + tw + 10 * s;
            for (int k = 0; k < Instruments.Length; k++)
            {
                if (!save.OwnedInstruments.Contains(Instruments[k])) continue;
                // 버튼 너비는 네 언어 중 가장 긴 글에 맞춘다 (check_text_widths.py 마을 버튼 표와 같이 고친다).
                var b = new Rect(bx, line1.y, 134 * s, 20 * s);
                if (VillageGui.Button(b, serenadeLabels[k], serenadeCounts[k] > 0, false, InstrumentIcon(Instruments[k])))
                    Serenade(Instruments[k]);
                bx += 138 * s;
            }
        }

        private static string InstrumentIcon(Instrument i)
        {
            return i == Instrument.Flute ? "icon.flute" : i == Instrument.Drum ? "icon.drum" : "icon.harp";
        }

        private void Serenade(Instrument instrument)
        {
            PendingConfirm = null;
            var save = Ctx.Save;
            int listeners, levelUps;
            var result = SerenadeRules.Play(save, instrument, new SeededRandom(save.Day * 3371 + 13), out listeners, out levelUps);
            if (result != SerenadeResult.Played)
            {
                AudioService.PlaySfx(SoundKeys.UiError);
                return;
            }
            // 고른 악기로 짧은 자장가를 예약해 들려준다(서식지와 같은 악기 소리).
            double at = AudioSettings.dspTime + 0.05;
            for (int k = 0; k < LullabyNotes.Length; k++)
                AudioService.ScheduleNote(instrument, LullabyNotes[k], at + k * LullabyStep, 0.8f);
            Ctx.Toast(VillageText.Format("village.toast.serenade", "{0}마리가 연주를 듣고 기분이 좋아졌어요", listeners));
            if (levelUps > 0) Ctx.Toast(VillageText.Format("village.toast.serenade_level", "레벨이 오른 라비 {0}마리", levelUps));
            version++;
            Ctx.Commit(true); // 울타리 괴물 위에 음표를 띄우려고 마을을 다시 놓는다
        }

        private void ToggleCompanion(MonsterInstance m)
        {
            PendingConfirm = null;
            if (!Ctx.Save.ToggleCompanion(m.Id))
            {
                AudioService.PlaySfx(SoundKeys.UiError);
                Ctx.Toast(VillageText.Get("village.ranch.slots_full", "동료 칸이 가득 찼어요. 오두막 상점에서 늘릴 수 있어요"));
                return;
            }
            AudioService.PlaySfx(SoundKeys.UiToggle);
            if (Ctx.Save.CompanionIds.Contains(m.Id))
                BrambleSong.Guide.Tutorial.Report(BrambleSong.Logic.TutorialSignal.CompanionPicked); // 받는 곳: 튜토리얼(동료 고르기 단계)
            version++;
            Ctx.Commit(true); // 동료가 울타리에서 나와 플레이어 뒤로 오게 마을을 다시 놓는다
        }

        private static string FoodIcon(Food f)
        {
            return f == Food.Meat ? "icon.meat" : f == Food.Berry ? "icon.berry" : "icon.honey";
        }

        private void Feed(MonsterInstance m, Food food)
        {
            PendingConfirm = null;
            var save = Ctx.Save;
            int coins = save.Coins;
            var result = RanchRules.Feed(m, food, save.Day, ref coins, save.LevelOf(BuildingId.Pantry));
            save.Coins = coins;
            if (result == FeedResult.NotEnoughCoins)
            {
                AudioService.PlaySfx(SoundKeys.UiError);
                Ctx.Toast(VillageText.UpgradeReason(UpgradeResult.NotEnoughCoins));
                return;
            }
            if (result == FeedResult.Fed)
            {
                AudioService.PlaySfx(SoundKeys.Feed);
                string stat = food == Food.Meat ? VillageText.Get("village.stat.attack", "힘")
                    : food == Food.Berry ? VillageText.Get("village.stat.hp", "체력") : VillageText.Get("village.stat.speed", "빠르기");
                int amount = food == Food.Berry ? 2 : 1;
                Ctx.Toast(VillageText.Format("village.toast.fed", "{0}의 {1} +{2}", VillageText.MonsterName(m.SpeciesId), stat, amount));
                // 오늘 처음 먹이를 줬으면 먹이 보답(다음 아침 재료 +1, RanchProduceRules)을 한 번 알려 준다(돌보기의 보답이 있다는 걸 알게).
                int fedToday = 0;
                foreach (var x in save.Ranch) if (x.LastFedDay == save.Day) fedToday++;
                if (fedToday == 1) Ctx.Toast(VillageText.Get("village.toast.produce_hint", "먹이를 먹은 라비는 다음 아침에 재료를 하나 더 만들어요"));
            }
            version++;
            Ctx.Commit();
        }

        private void Sell(int id)
        {
            var save = Ctx.Save;
            var m = save.FindMonster(id);
            if (m == null) return;
            var spec = MonsterCatalog.Get(m.SpeciesId);
            if (spec == null) return;
            int price = RanchRules.SellPrice(m, spec);
            string name = VillageText.MonsterName(m.SpeciesId);
            if (!save.RemoveMonster(id)) return;
            save.Coins += price;
            AudioService.PlaySfx(SoundKeys.Sell);
            AudioService.PlaySfx(SoundKeys.Coin);
            Ctx.Toast(VillageText.Format("village.toast.sold", "{0}을(를) 보냈어요. +{1}멜", name, price));
            version++;
            Ctx.Commit(true);
        }
    }
}
