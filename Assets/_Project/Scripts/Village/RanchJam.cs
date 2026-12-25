// 역할: 목장 합주 이벤트. 목장 울타리에 다가가면 하루 한 번 확률로(RanchJamRules) 울타리 안 라비 몇 마리가 모여 스스로 합주한다.
//       플레이어는 듣기만 한다. 공연과 같은 편곡(BandArranger)과 같은 궁합 규칙을 쓰고, 들은 궁합은 무대 창 궁합 탭 힌트로 남는다.
// 붙이는 곳: 직접 붙이지 않는다. 마을 화면(VillageScreen)이 시작할 때 자기 오브젝트에 붙이고 Setup을 부른다.
// 합주 동안은 배경음악을 끈다(작업 규칙: 그 곡만 들리게). BandConcertPlayer가 BeginCalmFocus/EndCalmFocus를 맡는다.
using System;
using System.Collections.Generic;
using BrambleSong.Logic;
using UnityEngine;

namespace BrambleSong.Village
{
    public sealed class RanchJam : MonoBehaviour
    {
        [SerializeField, Tooltip("울타리에서 이만큼(타일) 안으로 다가오면 오늘 합주 여부를 정한다")] private float startMargin = 1.5f;
        [SerializeField, Tooltip("울타리에서 이만큼(타일) 넘게 멀어지면 합주를 멈춘다(들리지 않는 곳에서 계속 울리지 않게)")] private float stopMargin = 7f;
        [SerializeField, Tooltip("합주 자리 사이 간격(타일)")] private float spotGap = 1.3f;

        private VillageContext ctx;
        private VillageWalker walker;
        private Func<Transform> monsterRoot;
        private Func<bool> busy;
        private BandConcertPlayer player;

        private readonly RanchJamPlan plan = new RanchJamPlan();
        private readonly List<BandNote> arranged = new List<BandNote>();
        private readonly List<MonsterInstance> pen = new List<MonsterInstance>();
        private readonly List<BandCombo> newlyHeard = new List<BandCombo>();
        private readonly List<BandSpecialCombo> newlySpecial = new List<BandSpecialCombo>();
        private readonly PenMonster[] seated = new PenMonster[RanchJamRules.MaxMembers];
        private int seatedCount;

        /// <summary>합주가 울리는 중인지.</summary>
        public bool Playing { get { return player != null && player.Playing; } }

        /// <param name="monsters">목장 라비 오브젝트들의 부모(마을 화면이 다시 만들 수 있어 매번 묻는다).</param>
        /// <param name="isBusy">공연·무대 창(자기 소리를 내는 곳)이 열려 있으면 true. 울리던 합주를 멈춘다.
        /// 목장 창 같은 다른 창은 합주를 멈추지 않는다(듣는 중에 목장 창을 열어도 계속 들린다). 새로 시작은 창이 모두 닫혀 있을 때만.</param>
        public void Setup(VillageContext context, VillageWalker who, Func<Transform> monsters, Func<bool> isBusy)
        {
            ctx = context;
            walker = who;
            monsterRoot = monsters;
            busy = isBusy;
            player = gameObject.AddComponent<BandConcertPlayer>();
        }

        /// <summary>개발용: 오늘 몫과 확률을 무시하고 바로 합주를 연다.</summary>
        public void ForceStart()
        {
            if (Playing) return;
            CollectPen();
            if (pen.Count < RanchJamRules.MinMembers)
            {
                ctx.Toast(VillageText.Get("village.jam.too_few", "목장에 라비가 둘 이상 있어야 합주해요"));
                return;
            }
            ctx.Save.RanchJamDay = ctx.Save.Day;
            StartJam();
        }

        private void Update()
        {
            if (ctx == null || walker == null) return;
            var root = GameRoot.Instance;
            if (root == null) return;
            var pos = walker.transform.position;
            var penRect = VillageLayout.Pen;

            if (Playing)
            {
                // 포커스를 잃거나 창이 열리거나 멀리 가면 멈춘다(소리 예약은 멈췄다 이어 붙일 수 없다).
                for (int i = 0; i < seatedCount; i++) if (seated[i] != null) seated[i].SetJamBeat(player.SeatLit(i));
                if (root.FocusPaused || busy() || !penRect.ContainsWithMargin(pos.x, pos.y, stopMargin) || !JamSpotInView(root, RanchJamRules.StopViewMargin))
                {
                    player.Stop();
                    EndJam(false);
                }
                return;
            }
            if (player.JustFinished)
            {
                player.JustFinished = false;
                EndJam(true);
                return;
            }

            if (root.FocusPaused || busy() || walker.InputLocked || RanchJamRules.RolledToday(ctx.Save)) return;
            if (MusicPlayer.Instance != null && MusicPlayer.Instance.Playing) return; // 듣던 노래를 저절로 끊지 않는다. 노래를 멈추고 다가가면 그때 합주한다
            if (!penRect.ContainsWithMargin(pos.x, pos.y, startMargin)) return;
            // 합주 자리가 화면에 보일 때만 시작한다(보이지 않는 곳에서 노래만 들리던 버그). 오늘 굴림도 안 쓴다.
            if (!JamSpotInView(root, RanchJamRules.StartViewMargin)) return;
            CollectPen();
            // 날짜와 목장 라비 수로 씨앗을 정한다: 같은 저장이면 같은 결과(버그 재현용, 다시 들어와도 다시 굴려지지 않는다).
            var random = new SeededRandom(ctx.Save.Day * 7919 + ctx.Save.Ranch.Count * 131 + 17);
            if (RanchJamRules.Roll(ctx.Save, pen.Count, random)) StartJam();
            else if (RanchJamRules.RolledToday(ctx.Save)) ctx.Root.StoreSave();
        }

        /// <summary>합주 자리(울타리 가운데)가 세계 카메라 화면 안(margin 비율)에 있는지.</summary>
        private static bool JamSpotInView(GameRoot root, float margin)
        {
            var cam = root.WorldCamera;
            if (cam == null) return false;
            var penRect = VillageLayout.Pen;
            var v = cam.WorldToViewportPoint(new Vector3(penRect.CenterX, penRect.Y + penRect.H * 0.5f, 0f));
            return RanchJamRules.InView(v.x, v.y, margin);
        }

        /// <summary>지금 울타리 안에 있는 라비(따라다니는 동료 빼고)를 모은다. 합주를 정할 때 한 번만 부른다.</summary>
        private void CollectPen()
        {
            pen.Clear();
            var parent = monsterRoot();
            if (parent == null) return;
            foreach (var m in ctx.Save.Ranch)
                if (parent.Find("Monster_" + m.Id) != null) pen.Add(m);
        }

        // 완성곡 목장 합주 구간(칸, 8분음표): 5~12마디(가 부분).
        private const int JamFromStep = 4 * BandSongBook.StepsPerBar, JamToStep = 12 * BandSongBook.StepsPerBar;

        private void StartJam()
        {
            var save = ctx.Save;
            var random = new SeededRandom(save.Day * 104729 + 3);
            if (!RanchJamRules.Plan(save, pen, random, plan)) return;
            RanchJamRules.RememberHints(save, plan, newlyHeard);
            RanchJamRules.RememberSpecialHints(save, plan, newlySpecial);
            ctx.Root.StoreSave();

            // 언어 버전이 있는 곡이면 고른 버전으로 튼다. 아직 잠긴 곡 조각이면 게임 언어 버전을 들려주기만 한다(열지 않음).
            var playId = BandSongVersions.Ensure(save, plan.Song, BrambleSong.Localization.Loc.Current);
            var song = BandSongBook.Get(playId);
            var score = BandScoreBook.Get(playId);
            if (score != null)
            {
                // 완성곡: 모인 라비 파트의 갈래 소리만 튼다(빈 파트 0). 공연에서 듣는 바로 그 곡의 한 조각이라 궁합 힌트가 그대로 들린다.
                BandScoreBook.ToNotes(score, plan.Members, arranged);
                BandSwing.Apply(score, arranged);
                // 가 부분(5~12마디)만: 잠깐 듣는 일이라. 모든 완성곡이 도입 4마디 + 가 8마디로 시작한다.
                player.Begin(song, arranged, score, 0f, JamFromStep, JamToStep);
            }
            else
            {
                BandArranger.Arrange(song, plan.Members, arranged);
                player.Begin(song, arranged);
            }

            // 울타리 가운데에 반원으로 모인다. 자리 번호 = 편곡의 자리 번호(불빛·들썩임이 맞게).
            var penRect = VillageLayout.Pen;
            float cx = penRect.CenterX;
            float cy = penRect.Y + penRect.H * 0.5f;
            var parent = monsterRoot();
            seatedCount = plan.Members.Count;
            for (int i = 0; i < seatedCount; i++)
            {
                float off = (i - (seatedCount - 1) * 0.5f) * spotGap;
                // 가장자리 자리는 조금 위(뒤)로: 서로 가리지 않고 가운데를 둘러싼 모양.
                var spot = new Vector2(Units.SnapToRender(cx + off), Units.SnapToRender(cy + Mathf.Abs(off) * 0.35f));
                var t = parent != null ? parent.Find("Monster_" + plan.Members[i].Id) : null;
                seated[i] = t != null ? t.GetComponent<PenMonster>() : null;
                if (seated[i] != null) seated[i].JoinJam(spot, cx);
            }

            string names = MemberNames();
            ctx.Toast(VillageText.Format("village.jam.start", "목장 라비들이 모여 합주를 시작했어요 · {0}", BandSongName(plan.Song)));
            ctx.Toast(VillageText.Format("village.jam.members", "연주: {0}", names));
        }

        private void EndJam(bool finished)
        {
            for (int i = 0; i < seatedCount; i++)
            {
                if (seated[i] != null) seated[i].LeaveJam();
                seated[i] = null;
            }
            seatedCount = 0;
            if (!finished) return;
            // 끝까지 들었을 때만 궁합을 알린다. 이미 공연으로 찾은 궁합은 "잘 어울렸다"는 말만 한다.
            if (newlySpecial.Count > 0)
                ctx.Toast(VillageText.Get("village.jam.special", "처음 듣는 곡이에요! 무대 창 합주 보너스 탭에 특별 합주 보너스 단서가 남았어요"));
            else if (newlyHeard.Count > 0)
                ctx.Toast(VillageText.Format("village.jam.hint", "잘 어울렸어요! 무대 창 합주 보너스 탭에 힌트가 남았어요: {0}", ComboNames(newlyHeard)));
            else if (plan.Combos.Count > 0)
                ctx.Toast(VillageText.Format("village.jam.good", "잘 어울렸어요: {0}", ComboNames(plan.Combos)));
            else
                ctx.Toast(VillageText.Get("village.jam.plain", "합주가 끝났어요. 오늘은 어울림이 없었어요"));
        }

        private string MemberNames()
        {
            var sb = new System.Text.StringBuilder();
            foreach (var m in plan.Members)
            {
                if (sb.Length > 0) sb.Append(", ");
                sb.Append(VillageText.MonsterName(m.SpeciesId));
            }
            return sb.ToString();
        }

        private static string ComboNames(List<BandCombo> combos)
        {
            var sb = new System.Text.StringBuilder();
            foreach (var c in combos)
            {
                if (sb.Length > 0) sb.Append(", ");
                sb.Append(StagePanel.ComboName(c));
            }
            return sb.ToString();
        }

        private static string BandSongName(BandSongId id)
        {
            return StagePanel.SongName(id);
        }

        private void OnDestroy()
        {
            // 화면을 떠나면 BandConcertPlayer가 스스로 소리를 정리한다(OnDestroy). 여기서는 라비만 놓아준다.
            for (int i = 0; i < seated.Length; i++) seated[i] = null;
        }
    }
}
