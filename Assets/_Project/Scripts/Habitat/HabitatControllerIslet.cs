// 역할: 늪 작은 섬에서 E를 누르는 순간. 물가 말뚝 앞에서 판자 다리를 놓고, 건너간 섬에서 상자를 연다.
// 붙이는 곳: HabitatController의 한 부분(partial). 규칙은 IsletRules, 그림은 HabitatIslet. 이끼·갈대 줍기는 다른 재료 자리와 같다(HabitatZoneExtras).
using System.Collections.Generic;
using BrambleSong.Audio;
using BrambleSong.Logic;
using BrambleSong.Logic.Sound;
using UnityEngine;

namespace BrambleSong
{
    public sealed partial class HabitatController
    {
        private HabitatIslet islet;

        /// <summary>
        /// 지금 E가 섬 일을 하는지. 물가에는 덤불이 가까이 있을 수 있어, 말뚝이 더 가까울 때만 다리를 놓는다.
        /// </summary>
        private bool IsletHere(Vector2 p)
        {
            if (islet == null) return false;
            if (islet.NearBox(p)) return true;
            if (!islet.NearShore(p)) return false;
            var bush = NearestReachBush();
            return bush == null || Vector2.Distance(p, islet.Shore) <= Vector2.Distance(p, bush.Pos);
        }

        private string IsletPrompt(Vector2 p)
        {
            if (islet.NearBox(p)) return Hud.Text("islet.prompt.box", "상자 열기");
            return OutingRules.Ready(save, OutingItem.Bridge) ? Hud.Text(OutingRules.UseKey(OutingItem.Bridge), "판자 다리 놓기") : Hud.Text("islet.prompt.look", "작은 섬 바라보기");
        }

        private void UseIslet(Vector2 p)
        {
            if (islet.NearBox(p))
            {
                OpenIsletBox();
                return;
            }
            if (!IsletRules.Lay(save, Habitat.Zone))
            {
                AudioService.PlaySfx(SoundKeys.BushRustle, 0.6f, 0.05f);
                NotifyAt(Hud.Text("islet.need", "물 건너에 작은 섬이 있어요. 판자 다리를 놓으면 걸어서 갈 수 있어요.") + ToolHint(OutingItem.Bridge), islet.ShoreTop, NoticeTone.Warn);
                return;
            }
            islet.Lay(layout);
            if (Call != null) Call.OpenIslet(islet.Spec);
            Player.PickUp(islet.Shore, false);
            HabitatFx.Poof(transform, new Vector2(islet.Spec.Bridge.X + islet.Spec.BridgeW * 0.5f, islet.Spec.Bridge.Y + islet.Spec.BridgeH * 0.5f));
            HabitatGates.PlayOpenSound();
// 말풍선은 짧게: 길면 방금 놓은 다리와 건너는 목동을 덮는다. 쓴 판자는 오른쪽 아래 알림으로.
            NotifyAt(Hud.Text(OutingRules.UsedKey(OutingItem.Bridge), "건너가 봐요!"), islet.ShoreTop, NoticeTone.Reward);
            Say(OutingText.Spent(OutingItem.Bridge));
            PlayJournal.Write("채비", "Bridge 씀 섬 " + (Habitat.Zone + 1) + "구역");
            root.StoreSave();
        }

        private void OpenIsletBox()
        {
            int coins = IsletRules.OpenBox(save, Habitat.Zone, random);
            islet.OpenBox();
            if (coins <= 0) return;
            summary.Coins += coins;
            Player.PickUp(islet.BoxPos, false);
            HabitatGates.PlayOpenSound();
            NotifyAt(Hud.Text("islet.box", "물에 떠내려온 상자예요. 멜이 들어 있었어요!") + "\n" + Hud.Format("gate.coins", "+{0}멜", coins), islet.BoxPos + new Vector2(0, 1.1f), NoticeTone.Reward);
            root.StoreSave();
        }

        /// <summary>흔적·사건이 다리 놓는 물가를 막지 않게 비킬 칸.</summary>
        private void AvoidIslet(List<GridPoint> cells)
        {
            if (islet != null) cells.AddRange(islet.Spec.ShoreCells());
        }
    }
}
