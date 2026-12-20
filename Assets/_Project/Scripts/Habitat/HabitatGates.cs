// 역할: 서식지의 막힌 자리(흙더미, 높은 둥지, 깊은 진흙, 잠든 벌집, 무거운 바위)를 놓고, 열기를 맡는다.
//       여는 방법은 동료와 합주: 알맞은 동료가 부르는 두 토막을 같은 가락으로 대답하면 연다(HabitatController.StartDuet).
// 붙이는 곳: 없음. HabitatController가 Begin에서 만들고(평범한 클래스) 매 프레임 UpdateVisuals를 부른다.
// 규칙(누가 열 수 있는지, 무엇을 얻는지)은 Logic/GateRules가 정하고 여기서는 그림·소리·글만 붙인다.
using System.Collections.Generic;
using BrambleSong.Audio;
using BrambleSong.Logic;
using BrambleSong.Logic.Sound;
using UnityEngine;

namespace BrambleSong
{
    public sealed class HabitatGates
    {
        public const float OpenRange = 2.2f;

        public sealed class Gate
        {
            public int Index;
            /// <summary>오늘 연 자리 기록 번호(구역마다 겹치지 않게 HabitatSpec.GateOffset을 더한 값).</summary>
            public int SaveIndex;
            public GateSpot Spot;
            public Vector2 Pos;
            public SpriteRenderer Renderer;
            public bool Opened;
        }

        public readonly List<Gate> Gates = new List<Gate>();
        private Sprite[] closedSprites, openSprites;

        public static HabitatGates Create(Transform parent, HabitatSpec habitat, SaveData save)
        {
            var g = new HabitatGates();
            g.closedSprites = new Sprite[habitat.Gates.Length];
            g.openSprites = new Sprite[habitat.Gates.Length];
            for (int i = 0; i < habitat.Gates.Length; i++)
            {
                var spot = habitat.Gates[i];
                var gate = new Gate { Index = i, Spot = spot, Pos = new Vector2(spot.At.X + 0.5f, spot.At.Y + 0.1f) };
                string key = GateRules.SpriteKey(spot.Kind, spot.At.X, spot.At.Y);
                // 그림은 미리 찾아 둔다(매 프레임 찾지 않게, 작업 규칙 1번).
                g.closedSprites[i] = SpriteRegistry.Get(key);
                g.openSprites[i] = SpriteRegistry.Get(key + ".open.0");
                gate.Renderer = HabitatWorld.Place(parent, key, gate.Pos);
                gate.SaveIndex = habitat.GateOffset + i;
                gate.Opened = GateRules.OpenedToday(save, habitat.Id, gate.SaveIndex);
                gate.Renderer.sprite = gate.Opened ? g.openSprites[i] : g.closedSprites[i];
                // 흙더미·진흙 웅덩이는 바닥에 붙은 그림이라 사람·괴물 뒤에 그린다.
                if (GateRules.Footprint(spot.Kind) == 0 || spot.Kind == GateKind.DeepMud) gate.Renderer.sortingOrder = -55;
                g.Gates.Add(gate);
            }
            return g;
        }

        public Gate Nearest(Vector2 player)
        {
            Gate best = null;
            float bd = OpenRange;
            foreach (var g in Gates)
            {
                if (g.Opened) continue;
                float d = Vector2.Distance(player, g.Pos);
                if (d < bd)
                {
                    bd = d;
                    best = g;
                }
            }
            return best;
        }

        public static PartyInfo Party(List<CompanionState> companions)
        {
            var p = new PartyInfo();
            foreach (var c in companions)
            {
                if (c.Down) continue;
                p.Abilities.Add(c.Spec.Ability);
                p.Species.Add(c.Spec.Id);
                if (c.Monster.Attack > p.MaxAttack) p.MaxAttack = c.Monster.Attack;
            }
            return p;
        }

        /// <summary>[E] 안내 글: 열 수 있으면 "둥지 살피기"처럼 동작, 못 열면 "높은 둥지(필요: …)" 대신 짧은 이름.</summary>
        public static string Prompt(Gate g)
        {
            return Hud.Text("gate.prompt." + g.Spot.Kind.ToString().ToLowerInvariant(), "살피기");
        }

        /// <summary>
        /// 열어 본다. 알맞은 동료가 있으면 보상 글들을 돌려주고, 없으면 무엇이 필요한지 알려 주는 글 하나.
        /// helper: 연 동료(동작 그림용). 못 열면 null.
        /// </summary>
        public List<string> TryOpen(Gate g, HabitatController ctrl, SaveData save, IRandom random, out CompanionState helper)
        {
            var lines = new List<string>();
            helper = null;
            var party = Party(ctrl.Companions);
            if (!GateRules.CanOpen(g.Spot.Kind, party))
            {
                lines.Add(NeedText(g.Spot.Kind));
                return lines;
            }
            helper = HelperFor(g.Spot.Kind, ctrl.Companions);
            var r = GateRules.Open(save, ctrl.Habitat.Id, g.SaveIndex, g.Spot.Kind, random);
            g.Opened = true;
            if (r == null) return lines;
            string who = helper != null ? HintText.J(HintText.MonsterName(helper.Spec.Id), "이", "가") : ""; // 한국어 조사(이/가)를 이름에 붙인다
            lines.Add(Hud.Format("gate.opened." + g.Spot.Kind.ToString().ToLowerInvariant(), "{0} 열었어요!", who));
            if (r.EggSpecies != null)
                lines.Add(DayFlow.CanHatch(save)
                    ? Hud.Format("gate.egg", "{0}의 알을 찾았어요! 오늘 밤 목장에서 깨요.", HintText.MonsterName(r.EggSpecies))
                    : Hud.Format("gate.egg_wait", "{0}의 알을 찾았어요! 부화장을 지으면 깨요.", HintText.MonsterName(r.EggSpecies)));
            if (r.Coins > 0) lines.Add(Hud.Format("gate.coins", "+{0}멜", r.Coins));
            foreach (var m in r.Materials) lines.Add(Hud.Format("habitat.gathered", "{0} +{1}", HintText.MaterialName(m.Kind), m.Amount));
            ctrl.NoteGateReward(r);
            return lines;
        }

        /// <summary>이 막힌 자리를 여는 동료(합주에서 가락을 부르는 동료). 없으면 null.</summary>
        public static CompanionState HelperFor(GateKind k, List<CompanionState> companions)
        {
            CompanionState best = null;
            var alt = GateRules.AltAbilityFor(k);
            foreach (var c in companions)
            {
                if (c.Down) continue;
                if (alt != CompanionAbility.None && c.Spec.Ability == alt) return c;
                if (k == GateKind.Boulder && GateRules.BoulderNeedsStrongSpecies)
                {
                    if (GateRules.CanPushBoulder(c.Spec.Id, c.Spec.Ability)) return c;
                }
                else if (k == GateKind.Boulder)
                {
                    if (c.Monster.Attack >= GateRules.BoulderStrength && (best == null || c.Monster.Attack > best.Monster.Attack)) best = c;
                }
                else if (c.Spec.Ability == GateRules.AbilityFor(k)) return c;
            }
            return best;
        }

        /// <summary>못 열 때: 무엇이 필요한지(그 능력을 가진 괴물 이름까지).</summary>
        public static string NeedText(GateKind k)
        {
            string kind = k.ToString().ToLowerInvariant();
            if (k == GateKind.Boulder && GateRules.BoulderNeedsStrongSpecies)
            {
                // 12-21: 힘 수치 대신 정해진 힘센 종·미는 동료만. 그 이름을 다 알려 준다.
                var strong = GateRules.BoulderPushers();
                string strongNames = "";
                for (int i = 0; i < strong.Count; i++) strongNames += (i > 0 ? ", " : "") + HintText.MonsterName(strong[i]);
                return Hud.Format("gate.need.boulder_strong", "무거운 바위예요. 힘센 동료({0})가 있으면 밀 수 있어요.", strongNames);
            }
            if (k == GateKind.Boulder)
            {
                // 힘센 동료 말고도 미는 능력(바위게)이 있으면 연다. 그 괴물 이름도 같이 알려 준다.
                var pushers = GateRules.SpeciesWith(CompanionAbility.Push);
                string who = "";
                for (int i = 0; i < pushers.Count; i++) who += (i > 0 ? ", " : "") + HintText.MonsterName(pushers[i]);
                return Hud.Format("gate.need.boulder_push", "무거운 바위예요. 힘이 {0} 이상인 동료나 미는 동료({1})가 있으면 밀 수 있어요.", GateRules.BoulderStrength, who);
                // "4 넘는"은 4로도 되는 것처럼 읽혀 힘 4 여우로 밀려다 안 됐다(사용자 지적). 실제 조건(이상) 그대로 적는다.
            }
            var names = GateRules.SpeciesWith(GateRules.AbilityFor(k));
            var alt = GateRules.AltAbilityFor(k);
            if (alt != CompanionAbility.None) names.AddRange(GateRules.SpeciesWith(alt));
            string list = "";
            for (int i = 0; i < names.Count; i++) list += (i > 0 ? ", " : "") + HintText.MonsterName(names[i]);
            return Hud.Format("gate.need." + kind, "{0} 같은 동료가 있으면 열 수 있어요.", list);
        }

        public void UpdateVisuals()
        {
            foreach (var g in Gates)
            {
                var want = g.Opened ? openSprites[g.Index] : closedSprites[g.Index];
                if (g.Renderer.sprite != want) g.Renderer.sprite = want;
            }
        }

        public static void PlayOpenSound()
        {
            AudioService.PlaySfx(SoundKeys.Gather);
        }
    }
}
