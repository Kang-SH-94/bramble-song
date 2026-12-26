// 역할: 마을에서 "부치지 못한 편지"를 잇는다. 소소를 이야기 자리(정류장·창가·우체통)로 옮기고, 말 걸기·살피기·저절로 이어지는 장면을 띄운다.
// 붙이는 곳: 없음 (VillageScreen이 하나 만들어 매 프레임 Update에서 부른다). 무엇이 언제 열리는지는 UnsentLetterRules가 정한다.
// 왜 따로 두나: VillageScreen이 이미 길어서, 퀘스트 하나의 일은 여기 모은다(작업 규칙 2번: 스크립트 하나에 역할 하나).
using System;
using BrambleSong.Logic;
using BrambleSong.Story;
using BrambleSong.UI;
using UnityEngine;

namespace BrambleSong.Village
{
    public sealed class VillageLetterQuest
    {
        private readonly VillageContext ctx;
        private readonly Func<TimeSlot> skySlot;
        private readonly SpriteRenderer soso;
        private readonly float homeX, homeY;

        /// <summary>소소가 자리를 옮긴 뒤(막힘 목록·머리 칸을 다시 맞출 때).</summary>
        public Action SosoMoved;
        /// <summary>목동을 (x, y)에 세운다. 셋째 값은 동료가 줄 서는 바깥쪽(+1/-1).</summary>
        public Action<float, float, int> StageShepherd;
        /// <summary>이야기를 마치고 무대·선물을 받은 뒤(마을 그림을 다시 놓고 알릴 때).</summary>
        public Action<LetterReward> Rewarded;

        private string timetableText, chairText;

        public VillageLetterQuest(VillageContext ctx, Func<TimeSlot> skySlot, SpriteRenderer soso)
        {
            this.ctx = ctx;
            this.skySlot = skySlot;
            this.soso = soso;
            NeighborRules.PositionOf(NeighborId.Soso, out homeX, out homeY);
            SosoX = homeX;
            SosoY = homeY;
        }

        /// <summary>소소가 지금 서 있는 자리.</summary>
        public float SosoX { get; private set; }
        public float SosoY { get; private set; }
        public bool SosoAway { get { return SosoX != homeX || SosoY != homeY; } }

        /// <summary>대화나 마지막 장면이 떠 있는지. 그동안 마을 HUD는 쉰다(대사와 겹치지 않게).</summary>
        public static bool Showing { get { return UiRoot.Instance != null && (UiRoot.Instance.IsOpen<LetterScreen>() || UiRoot.Instance.IsOpen<LetterFilmScreen>()); } }

        /// <summary>소소를 지금 이야기의 자리에 세운다. 매 프레임 불러도 숫자 비교뿐이라 가볍다.</summary>
        public void Place()
        {
            float x, y;
            if (!UnsentLetterRules.SosoAway(ctx.Save, skySlot(), out x, out y)) { x = homeX; y = homeY; }
            if (x == SosoX && y == SosoY) return;
            SosoX = x;
            SosoY = y;
            var t = soso.transform;
            t.position = new Vector3(x, y, t.position.z);
            if (SosoMoved != null) SosoMoved();
        }

        public void RefreshTexts()
        {
            timetableText = VillageText.Get("letter.prompt.timetable", "시간표 살펴보기");
            chairText = VillageText.Get("letter.prompt.chair", "창가 의자 살펴보기");
        }

        /// <summary>지금 살펴볼 물건의 안내 글.</summary>
        public string LookPrompt { get { return UnsentLetterRules.LookScene(ctx.Save) == LetterScene.Chair ? chairText : timetableText; } }

        /// <summary>살펴볼 물건까지의 거리 제곱. 살필 것이 없으면 아주 큰 값.</summary>
        public float LookDistance(float x, float y)
        {
            var scene = UnsentLetterRules.LookScene(ctx.Save);
            if (scene == LetterScene.None) return float.MaxValue;
            float lx, ly;
            UnsentLetterRules.LookAt(scene, out lx, out ly);
            return (x - lx) * (x - lx) + (y - ly) * (y - ly);
        }

        public bool Look() { return Show(UnsentLetterRules.LookScene(ctx.Save)); }

        /// <summary>소소에게 말을 걸었을 때 이어질 이야기가 있으면 띄우고 true.</summary>
        public bool Talk() { return Show(UnsentLetterRules.TalkScene(ctx.Save, skySlot())); }

        /// <summary>시간표를 살필 차례에 소소에게 다시 말을 걸면 하는 말. 아니면 null(평소 말).</summary>
        public string Reminder { get { return UnsentLetterRules.LookScene(ctx.Save) == LetterScene.Timetable ? VillageText.Get("letter.remind", "시간표는 표지판에 붙어 있어요. 한번 봐 주실래요?") : null; } }

        /// <summary>자고 난 밤 장면은 아침 소식 창보다 먼저, 벚꽃은 창이 모두 닫힌 뒤에 띄운다.</summary>
        public bool TryAuto(bool morningOpen)
        {
            var scene = UnsentLetterRules.AutoScene(ctx.Save);
            return scene != LetterScene.None && (scene != LetterScene.Blossom || !morningOpen) && Show(scene);
        }

        private bool Show(LetterScene scene)
        {
            var ui = UiRoot.Instance;
            if (scene == LetterScene.None || ui == null || ui.Top != null) return false;
            if (scene == LetterScene.Handover) LetterFilmScreen.PreloadSong();
            LetterScreen screen = null;
            screen = new LetterScreen(scene, SosoX, SosoY, () => StageBeside(scene), () => Finish(scene, screen));
            ui.Push(screen);
            return true;
        }

        /// <summary>목동과 소소가 서로 가리지 않게 나란히 세운다(어느 쪽에서 말을 걸었든 같은 자리).</summary>
        private void StageBeside(LetterScene scene)
        {
            int side;
            if (StageShepherd != null && LetterStaging.ShepherdSide(scene, out side)) StageShepherd(SosoX + side * LetterStaging.Beside, SosoY, side);
        }

        private void Finish(LetterScene scene, LetterScreen screen)
        {
            LetterReward reward;
            if (!UnsentLetterRules.Finish(ctx.Save, scene, skySlot(), out reward)) return;
            // 장면마다 바로 저장한다: 마지막 노래를 건너뛰거나 도중에 꺼도 곡과 무대가 남는다.
            ctx.Root.StoreSave();
            PlayJournal.Write("편지", scene + " 봄");
            Place();
            if (scene != LetterScene.Handover) return;
            if (Rewarded != null) Rewarded(reward);
            UiRoot.Instance.Pop(screen);
            UiRoot.Instance.Push(new LetterFilmScreen(true));
        }

        /// <summary>받은 선물 한 줄(+60멜, 나무 +8 …).</summary>
        public static string GiftText(BuildCost gift)
        {
            var b = new System.Text.StringBuilder();
            b.Append(VillageText.Format("village.hud.coins", "{0}멜", gift.Coins));
            foreach (var m in gift.Materials) b.Append(", ").Append(HintText.MaterialName(m.Kind)).Append(" +").Append(m.Amount);
            return b.ToString();
        }
    }
}
