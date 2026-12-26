// 역할: 악기 공방 창의 "악보" 탭. 서식지에서 들은 가락(SongRules)을 악보로 만들고, 부는 순서를 보여 준다.
// 붙이는 곳: 없음 (일반 C# 클래스). WorkshopPanel이 만들어 악보 탭에서 그린다.
// 왜: 서식지에서 들은 가락을 마을에서 악보로 정리해야 곡으로 쓸 수 있다(하루 중간에 마을로 돌아올 이유).
//     아직 못 들은 곡도 이름과 "어디서 들을 수 있는지"를 보여 줘서 찾아갈 목표가 된다.
using BrambleSong.Audio;
using BrambleSong.Controls;
using BrambleSong.Logic.Sound;
using BrambleSong.Logic;
using UnityEngine;

namespace BrambleSong.Village
{
    public sealed class SongSection
    {
        // 카드: 이름 줄(드는 것·버튼), 효과 줄, 부는 순서(또는 들을 곳) 줄 + 이유 줄(모자랄 때만).
        // 도움말 아래 한 줄: 모은 첫 자장가 조각 수(이야기 목표, StoryRules).
        private const float CardH = 60, ReasonH = 16, HelpH = 22, FragmentH = 18;

        private readonly VillageContext ctx;
        private readonly int count = SongRules.All.Length;
        private readonly CostView[] costs;
        private readonly string[] names, effects, thirds, reasons;
        private readonly CraftSongResult[] checks;
        private string help, fragments, writeLabel, knownLabel;
        private int stamp = int.MinValue;

        public SongSection(VillageContext ctx)
        {
            this.ctx = ctx;
            costs = new CostView[count];
            for (int i = 0; i < count; i++) costs[i] = new CostView();
            names = new string[count];
            effects = new string[count];
            thirds = new string[count];
            reasons = new string[count];
            checks = new CraftSongResult[count];
        }

        /// <summary>창을 열 때 부른다: 옵션에서 키를 바꿨을 수 있어 부는 순서 글을 다시 만든다.</summary>
        public void Invalidate()
        {
            stamp = int.MinValue;
        }

        private void Rebuild(SaveData save)
        {
            int now = VillageGui.Stamp(save);
            if (now == stamp) return;
            stamp = now;
            help = VillageText.Get("village.song.help", "서식지에서 들은 가락을 악보로 만들면, 서식지에서 순서대로 불어 쓸 수 있어요");
            fragments = VillageText.Format("village.song.fragments", "첫 자장가 조각 {0} / {1}", StoryRules.FragmentCount(save), StoryRules.FragmentTotal);
            writeLabel = VillageText.Get("village.song.write", "악보로");
            knownLabel = VillageText.Get("village.song.known", "악보 있음");
            for (int i = 0; i < count; i++)
            {
                var id = SongRules.All[i];
                names[i] = VillageText.Get(SongRules.NameKey(id), id.ToString());
                bool early = SongRules.TooEarly(save, id);
                effects[i] = early
                    ? VillageText.Format("song.moon.effect_later", "사나운 라비가 졸려서 덜 알아채요. 목동 {0}레벨부터 도움이 돼요.", FierceGateRules.EarlyHabitatMinLevel)
                    : VillageText.Get(SongRules.EffectKey(id), "");
                checks[i] = SongRules.Check(save, id);
                bool heard = SongRules.Heard(save, id) || SongRules.Known(save, id);
                thirds[i] = heard
                    ? VillageText.Format("village.song.sequence", "부는 순서: {0}", SequenceLabel(id))
                    : early ? VillageText.Format("village.song.hint.trail_later", "목동 {0}레벨부터 흔적 길 끝 라비나 반딧불 합창에서 들을 수 있어요", FierceGateRules.EarlyHabitatMinLevel) : HintOf(id);
                costs[i].Set(checks[i] == CraftSongResult.AlreadyKnown || !heard ? null : SongRules.Cost(id), save);
                reasons[i] = ReasonOf(checks[i], costs[i]);
            }
        }

        /// <summary>부는 순서를 지금 설정된 리듬 키 이름으로("K J K"). 토막 번호 = 리듬 키 번호(서식지와 같은 약속).</summary>
        private static string SequenceLabel(SongId id)
        {
            var seq = SongRules.Sequence(id);
            string s = "";
            for (int i = 0; i < seq.Length; i++)
            {
                int k = (int)seq[i];
                var action = GameInput.Rhythm != null && k < GameInput.Rhythm.Length ? GameInput.Rhythm[k] : null;
                s += (i > 0 ? " " : "") + GameInput.KeyLabel(action);
            }
            return s;
        }

        /// <summary>아직 못 들은 곡: 어디서 들을 수 있는지(SongRules.HearFrom과 같은 짝).</summary>
        private static string HintOf(SongId id)
        {
            switch (id)
            {
                case SongId.Wind:
                case SongId.Echo: return VillageText.Get("village.song.hint.stone", "노래하는 돌을 따라 부르면 들을 수 있어요");
                case SongId.Plenty: return VillageText.Get("village.song.hint.herd", "지나가는 무리를 가락으로 꾀면 들을 수 있어요");
                default: return VillageText.Get("village.song.hint.trail", "흔적 길 끝 라비나 반딧불 합창에서 들을 수 있어요");
            }
        }

        private static string ReasonOf(CraftSongResult r, CostView cost)
        {
            switch (r)
            {
                case CraftSongResult.NotEnoughCoins: return VillageText.UpgradeReason(UpgradeResult.NotEnoughCoins);
                case CraftSongResult.NotEnoughMaterials: return VillageText.UpgradeReason(UpgradeResult.NotEnoughMaterials, cost);
                case CraftSongResult.NeedsWorkshop: return VillageText.UpgradeReason(UpgradeResult.NeedsWorkshop);
                default: return null; // 다 됨, 이미 있음, 아직 못 들음(셋째 줄이 들을 곳을 알린다)
            }
        }

        private float CardHeight(int i)
        {
            return (CardH + (reasons[i] != null ? ReasonH : 0)) * VillageGui.S;
        }

        public float Height
        {
            get
            {
                Rebuild(ctx.Save);
                float h = (4 + HelpH + FragmentH) * VillageGui.S;
                for (int i = 0; i < count; i++) h += CardHeight(i) + 4 * VillageGui.S;
                return h;
            }
        }

        public void Draw(Rect r)
        {
            float s = VillageGui.S;
            var save = ctx.Save;
            Rebuild(save);
            VillageGui.Label(new Rect(r.x + 8 * s, r.y + 2 * s, r.width - 16 * s, 18 * s), help, VillageGui.BodySize, TextAnchor.MiddleLeft, false, VillageGui.Dim);
            VillageGui.Label(new Rect(r.x + 8 * s, r.y + (2 + HelpH) * s, r.width - 16 * s, 16 * s), fragments, VillageGui.BodySize, TextAnchor.MiddleLeft, false, VillageGui.Ink);
            float y = r.y + (4 + HelpH + FragmentH) * s;
            for (int i = 0; i < count; i++)
            {
                var card = new Rect(r.x + 6 * s, y, r.width - 12 * s, CardHeight(i));
                bool known = checks[i] == CraftSongResult.AlreadyKnown;
                bool heard = known || checks[i] != CraftSongResult.NotHeard;
                VillageGui.Card(card, known);
                float tx = card.x + 10 * s, textW = card.width - 20 * s;
                var btn = new Rect(card.xMax - 92 * s, card.y + 5 * s, 84 * s, 22 * s);
                // 이름: 못 들은 곡은 흐리게.
                float nameW = VillageGui.TextWidth(names[i], VillageGui.BodySize, true);
                VillageGui.Label(new Rect(tx, card.y + 4 * s, nameW + 2 * s, 18 * s), names[i], VillageGui.BodySize, TextAnchor.MiddleLeft, true, heard ? VillageGui.Ink : VillageGui.Dim);
                if (known)
                {
                    VillageGui.Label(new Rect(card.x, card.y + 4 * s, card.width - 12 * s, 18 * s), knownLabel, VillageGui.BodySize, TextAnchor.MiddleRight, false, VillageGui.Good);
                }
                else if (heard)
                {
                    float cx = tx + nameW + 12 * s;
                    var row = new Rect(cx, card.y + 4 * s, btn.x - cx - 8 * s, 18 * s);
                    for (int c = 0; c < costs[i].Count; c++) cx = VillageGui.Chip(cx, row, costs[i].Icons[c], costs[i].Texts[c], costs[i].Enough[c]);
                    if (VillageGui.Button(btn, writeLabel, checks[i] == CraftSongResult.Done)) Write(SongRules.All[i]);
                }
                VillageGui.Label(new Rect(tx, card.y + 22 * s, textW, 16 * s), effects[i], VillageGui.BodySize, TextAnchor.MiddleLeft, false, VillageGui.Dim);
                VillageGui.Label(new Rect(tx, card.y + 40 * s, textW, 16 * s), thirds[i], VillageGui.BodySize, TextAnchor.MiddleLeft, heard, heard ? VillageGui.Gold : VillageGui.Dim);
                if (reasons[i] != null)
                    VillageGui.Label(new Rect(tx, card.y + 56 * s, textW, 16 * s), reasons[i], VillageGui.BodySize, TextAnchor.MiddleLeft, false, VillageGui.Short);
                y += CardHeight(i) + 4 * s;
            }
        }

        private void Write(SongId id)
        {
            if (SongRules.Craft(ctx.Save, id) != CraftSongResult.Done)
            {
                AudioService.PlaySfx(SoundKeys.UiError);
                return;
            }
            AudioService.PlaySfx(SoundKeys.Craft);
            ctx.Toast(VillageText.Format("village.toast.song_written", "{0} 악보를 만들었어요! 서식지에서 {1} 순서로 불어요",
                VillageText.Get(SongRules.NameKey(id), id.ToString()), SequenceLabel(id)));
            stamp = int.MinValue;
            ctx.Commit();
        }
    }
}
