// 역할: 오늘의 노래가 서식지에서 하는 일. 바람의 노래(라비가 있는지와 있는 쪽 알리기), 메아리 노래(흔적 라비 불러오기), 악보가 있으면 열리는 샛길.
// 붙이는 곳: HabitatController의 한 부분(partial). 풍요의 노래·달빛 자장가는 셈 한 줄씩이라 재료를 얻는 곳과 사나운 라비 곳에서 바로 읽는다.
// 왜 여기서 다시 부르지 않나: 노래는 지도에서 하루 한 번 부르고 온종일 이어진다(TodaySongRules). 서식지는 효과만 보여 준다.
using System.Collections.Generic;
using BrambleSong.Audio;
using BrambleSong.Logic;
using BrambleSong.Logic.Sound;
using UnityEngine;

namespace BrambleSong
{
    public sealed partial class HabitatController
    {
        private const float EchoRustleSeconds = 10f; // 불려 온 라비의 덤불이 오래 흔들려 눈에 띄는 시간
        private const float SignNoticeHeight = 2.2f; // 이정표 그림 위 끝(칸)

        /// <summary>오늘 부른 노래(없으면 null). 화면의 작은 칸과 나뭇잎이 읽는다.</summary>
        public SongId? TodaySong { get { return TodaySongRules.Current(save); } }

        /// <summary>바람의 노래가 지금 알려 주는 것. 라비가 새로 숨거나 달아나면 바뀐다.</summary>
        public WindTell Wind { get; private set; }
        /// <summary>나뭇잎이 날아갈 자리(가장 가까운 숨은 라비). WindActive일 때만 뜻이 있다.</summary>
        public Vector2 WindTarget { get; private set; }
        public bool WindActive { get { return Wind != WindTell.Quiet && TodaySongRules.Is(save, SongId.Wind); } }

        /// <summary>바람 안내 말풍선이 떠 있는 정도(1 떠 있음 → 0 사라짐). 나뭇잎이 그 뒤에 숨지 않게 비킨다.</summary>
        public float WindBubble { get { return Mathf.Clamp01((windTellUntil - Elapsed) / WindLeafRules.LiftFadeSeconds + 1f); } }

        private float windTellUntil = -99f;
        private string windSpecies;
        private bool windTold;

        /// <summary>구역에 들어선 뒤 오늘의 노래 효과를 켠다. Begin 끝에서 한 번 부른다.</summary>
        private void BeginTodaySong()
        {
            TryEcho();
        }

        /// <summary>걷는 동안 매 프레임: 바람이 가리키는 자리와 샛길.</summary>
        private void TickTodaySong()
        {
            OpenSideByScore();
            if (!TodaySongRules.Is(save, SongId.Wind)) return;
            var target = HiddenTarget();
            string species = target != null ? target.TargetId : null;
            if (target != null) WindTarget = TopOf(target.Renderer, target.Pos, 1f);
            if (windTold && species == windSpecies) return;
            // 들어섰을 때와 새 라비가 숨어들었을 때만 말풍선을 띄운다. 친해지거나 달아나 없어진 것은 그 일이 이미 알린다.
            bool tell = !windTold || species != null;
            windTold = true;
            windSpecies = species;
            Wind = WindLeafRules.TellOf(save, species);
            if (tell) windTellUntil = Elapsed + WorldNoticeLog.ShowSeconds;
            if (tell) Notify(WindText(species), Wind == WindTell.Quiet ? NoticeTone.Plain : NoticeTone.Trail);
        }

        private string WindText(string species)
        {
            switch (Wind)
            {
                case WindTell.NewLabi:
                    return Hud.Text("todaysong.wind.new", "처음 보는 라비가 있어요!") + "\n" + Hud.Text("todaysong.wind.follow", "나뭇잎이 날아가는 쪽에 숨어 있어요");
                case WindTell.KnownLabi:
                    return Hud.Format("todaysong.wind.known", "{0} 있어요", HintText.J(HintText.MonsterName(species), "이", "가")) + "\n" + Hud.Text("todaysong.wind.follow", "나뭇잎이 날아가는 쪽에 숨어 있어요");
                default:
                    return Hud.Text("todaysong.wind.quiet", "여기는 조용해요") + "\n" + Hud.Text("todaysong.wind.go", "숨은 라비가 없어요. 다른 지역으로 가 보세요");
            }
        }

        /// <summary>
        /// 메아리 노래: 이 지역에서 흔적을 읽은 라비 가운데 지금 나올 수 있는 한 마리를 빈 덤불에 숨긴다. 하루 한 번은 꼭 된다.
        /// 부를 라비나 덤불이 없으면 아무 말 없이 다음 지역으로 미룬다(하루 몫을 쓰지 않는다). 흔적을 새로 읽었을 때도 다시 본다.
        /// </summary>
        private void TryEcho()
        {
            if (Habitat.Map == null || InStarGrove || !TodaySongRules.EchoReady(save)) return;
            var hidden = new List<string>();
            var free = new List<BushSpot>();
            foreach (var b in Bushes)
            {
                if (b.TargetId == null && b != GuestBush()) free.Add(b); // 라비가 숨었던 자리는 쓰지 않는다
                else if (b.TargetId != null && !b.Done) hidden.Add(b.TargetId);
            }
            if (free.Count == 0) return;
            string pick = TraceRestRules.EchoPick(TraceRestRules.TracedIn(save, Habitat.Id, Habitat.Zone), hidden, CanAppearNow);
            if (pick == null) return;
            var bush = free[(int)(random.NextDouble() * free.Count) % free.Count];
            bush.TargetId = pick;
            bush.Done = false;
            bush.RustleUntil = Elapsed + EchoRustleSeconds;
            TodaySongRules.MarkEcho(save);
            root.StoreSave();
            AudioService.PlaySfx(SoundKeys.CalmHarmony);
            Reward(Hud.Format("song.echo.called", "메아리를 듣고 {0}가 덤불에 숨어들었어요! 흔들리는 덤불을 찾아보세요.", WelcomeText.Name(save, pick)));
            PlayJournal.Write("곡", "메아리 노래: " + pick + " 불러옴");
        }

        private bool CanAppearNow(string speciesId)
        {
            var spec = MonsterCatalog.Get(speciesId);
            var why = spec != null ? EncounterRules.Eligibility(spec, Habitat.Id, visitCtx) : null;
            return why != null && why.Count == 0;
        }

        /// <summary>악보를 하나라도 가졌으면 덤불에 덮인 샛길이 이정표에 다가갈 때 열린다(예전에는 그 앞에서 곡을 불어야 했다).</summary>
        private void OpenSideByScore()
        {
            if (Exits.SideOpened || save.KnownSongs.Count == 0) return;
            var side = Exits.SideNear(Player.transform.position, SideSongRange);
            if (side == null || !side.NeedsSong) return;
            Exits.SideOpened = true;
            AudioService.PlaySfx(SoundKeys.CalmHarmony);
            Vector2 sign = HabitatExits.SignSpot(side);
            SayAt(Hud.Text("zone.side.opened", "노래를 흥얼거리자 덤불이 갈라지며 샛길이 열렸어요!"), new Vector2(sign.x, sign.y + SignNoticeHeight));
        }
    }
}
