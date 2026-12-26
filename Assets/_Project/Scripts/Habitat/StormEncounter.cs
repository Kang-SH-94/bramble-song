// 역할: 서식지에서 폭풍매 퀘스트를 진행한다. 깃털 떨어뜨리기, 폭풍이 오는 차례(바람 → 비 → 그림자 두 번 → 내려앉기), 폭풍 공연 시작과 끝.
// 붙이는 곳: HabitatController가 서식지를 열 때 자기 오브젝트에 붙이고 Setup을 부른다. 탐험 중에만 Tick을 불러 주므로 지도·테이밍 중에는 차례가 멈춘다.
// 왜 따로 두나: HabitatController가 이미 길어 사건 하나를 통째로 이 파일에 모은다. 판단은 StormQuestRules, 그림은 StormEffects가 맡는다.
using System.Collections.Generic;
using BrambleSong.Art;
using BrambleSong.Audio;
using BrambleSong.Localization;
using BrambleSong.Logic;
using BrambleSong.Logic.Sound;
using BrambleSong.Village;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace BrambleSong
{
    public sealed class StormEncounter : MonoBehaviour
    {
        // 폭풍 차례(초). 처음 만날 때는 천천히 분위기를 쌓고, 같은 날 다른 구역에서 다시 만나면 바로 온다.
        private const float WindSayAt = 2.6f, SongSayAt = 7.6f, FirstPassAt = 10.5f, WhatSayAt = 12f, SecondPassAt = 15f, LandAt = 18.5f;
        private const float LandSeconds = 1.4f, DropSeconds = 0.45f, FeatherAt = 2.5f, FeatherFallSeconds = 2.4f;
        /// <summary>말을 걸거나 깃털을 줍는 거리(타일).</summary>
        private const float ReachRange = 1.8f;

        private enum HawkState { None, Flying, Dropping, Waiting, Leaving }

        private HabitatController ctrl;
        private SaveData save;
        private HabitatLayout layout;
        private List<GridPoint> avoid;
        private StormEffects fx;
        private SeededRandom rng;

        private bool storm;
        private float clock;
        private int step;
        private HawkState hawkState;
        private float hawkTimer;
        private Actor hawk;
        private Vector2 hawkPos;

        private bool featherWanted;
        private SpriteRenderer feather;
        private Vector2 featherPos;
        private float featherTimer = -1;
        private bool featherLanded;

        private BandConcert concert;
        private StormConcertHud hud;
        private readonly List<MonsterInstance> members = new List<MonsterInstance>();
        private int need;
        private bool songsOpenedPending;

        /// <summary>폭풍을 이미 겪은 날. 같은 날 다른 구역으로 옮기면 처음부터 다시 기다리지 않는다. 구역을 옮기면 화면이 새로 생겨 static에 둔다.</summary>
        [NoAutoStaticsCleanup] // 아래 ResetStatics가 Play마다 되돌린다(빠른 Play, 작업 규칙)
        private static int seenDay = -1;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() { seenDay = -1; }

        public void Setup(HabitatController owner, SaveData saveData, HabitatLayout habitatLayout, List<GridPoint> keepAway, AmbientLightController ambient, bool stormHere)
        {
            ctrl = owner;
            save = saveData;
            layout = habitatLayout;
            avoid = keepAway;
            int seed = EncounterRules.Seed(save.Day, ctrl.Time, ctrl.Habitat.Id) * 67 + ctrl.Habitat.Zone;
            rng = new SeededRandom(seed);
            fx = gameObject.AddComponent<StormEffects>();
            fx.Setup(ctrl.Root.WorldCamera, ambient, seed);
            if (stormHere) BeginStorm();
            else featherWanted = StormQuestRules.FeatherHere(save, ctrl.Habitat.Id);
        }

        /// <summary>폭풍을 시작한다(폭풍 날 들어왔을 때, 시험 키 F9).</summary>
        public void BeginStorm()
        {
            if (storm) return;
            storm = true;
            featherWanted = false;
            bool again = seenDay == save.Day;
            seenDay = save.Day;
            fx.BeginStorm(again);
            clock = again ? SecondPassAt - 1.5f : 0;
            step = again ? 4 : 0;
            AudioService.PlayWeatherAmbience(SoundKeys.AmbStorm);
            PlayJournal.Write("폭풍매", "폭풍 시작 " + ctrl.ZoneName);
        }

        private void OnDestroy()
        {
            if (hud != null) hud.Dispose();
        }

        // ---------- 탐험 중 매 프레임 ----------

        public void Tick(float dt)
        {
            if (songsOpenedPending)
            {
                // 결과 창이 닫힌 뒤에 알린다(창 밑에 가려 못 보지 않게).
                songsOpenedPending = false;
                ctrl.Reward(Hud.Text("storm.cleared", "폭풍이 걷혔어요! 바람에 실려 온 노래 \"폭풍 추격\"을 모두 배웠어요."));
            }
            if (storm) TickStorm(dt);
            if (featherWanted) TickFeather(dt);
            TickHawk(dt);
        }

        private void TickStorm(float dt)
        {
            clock += dt;
            Vector2 p = ctrl.Player.transform.position;
            if (step == 0 && clock >= WindSayAt) { step++; SayOverPlayer(Hud.Text("storm.say.wind", "바람이 갑자기 거세져요.")); }
            else if (step == 1 && clock >= SongSayAt) { step++; SayOverPlayer(Hud.Text("storm.say.song", "폭풍이 왔어요! 바람 속에 노랫소리가 섞여 들려요.")); }
            else if (step == 2 && clock >= FirstPassAt) { step++; Pass(p + new Vector2(0, 2f)); }
            else if (step == 3 && clock >= WhatSayAt) { step++; SayOverPlayer(Hud.Text("storm.say.what", "방금 하늘에 뭐가 지나갔죠?")); }
            else if (step == 4 && clock >= SecondPassAt) { step++; Pass(p + new Vector2(0, 0.8f)); }
            else if (step == 5 && clock >= LandAt && !fx.WingFlying)
            {
                // 자리를 못 찾으면(좁은 길 등) 1초 뒤 목동이 옮겨 간 자리에서 다시 찾는다.
                if (Land(p)) step++;
                else clock = LandAt - 1f;
            }
        }

        private void SayOverPlayer(string text)
        {
            ctrl.Notify(text, NoticeTone.Plain); // 하늘을 보며 하는 혼잣말이라 걸어가도 따라간다
        }

        /// <summary>날개 그림자가 화면 오른쪽 밖에서 왼쪽 밖으로 스쳐 간다(바람 방향).</summary>
        private void Pass(Vector2 center)
        {
            fx.FlyWing(center + new Vector2(19f, 0), center - new Vector2(19f, 0), 1.7f);
        }

        // ---------- 폭풍매 ----------

        private bool Land(Vector2 player)
        {
            var cell = StormQuestRules.LandingCell(ctrl.Habitat, layout, avoid, player.x, player.y, 2.5, 5, rng);
            if (!cell.HasValue) return false;
            hawkPos = new Vector2(cell.Value.X + 0.5f, cell.Value.Y + 0.3f);
            hawkState = HawkState.Flying;
            hawkTimer = 0;
            fx.FlyWing(hawkPos + new Vector2(17f, 3f), hawkPos, LandSeconds);
            return true;
        }

        private void TickHawk(float dt)
        {
            if (hawkState == HawkState.None) return;
            hawkTimer += dt;
            switch (hawkState)
            {
                case HawkState.Flying:
                    if (hawkTimer < LandSeconds) return;
                    hawk = Actor.Create(transform, "StormHawk", "monster." + StormQuestRules.Species, hawkPos, "m");
                    FacePlayer();
                    hawk.HoldAction("attack"); // 내려앉는 동안 날개를 편 그림
                    hawkState = HawkState.Dropping;
                    hawkTimer = 0;
                    hawk.Hop(HopHeight(0));
                    return;
                case HawkState.Dropping:
                    hawk.Hop(HopHeight(hawkTimer / DropSeconds));
                    if (hawkTimer < DropSeconds) return;
                    hawk.Hop(0);
                    hawk.StopAction();
                    HabitatFx.Poof(transform, hawkPos);
                    AudioService.PlaySfx(SoundKeys.MonsterCall(StormQuestRules.Species), 0.5f);
                    ctrl.SayAt(Hud.Format("storm.say.hawk", "{0}예요! 폭풍을 쫓아 여기까지 날아왔어요. 함께 노래하고 싶어 해요.", HintText.MonsterName(StormQuestRules.Species)), HabitatController.TopOf(hawk));
                    if (ctrl.Habitat.Map != null) ZoneMemoryRules.RecordMet(save, ctrl.Habitat.Id, ctrl.Habitat.Zone, StormQuestRules.Species);
                    hawkState = HawkState.Waiting;
                    PlayJournal.Write("폭풍매", "내려앉음");
                    return;
                case HawkState.Waiting:
                    FacePlayer();
                    return;
                case HawkState.Leaving:
                    hawk.Hop(HopHeight(1f - hawkTimer / DropSeconds));
                    if (hawkTimer < DropSeconds) return;
                    RemoveHawk();
                    fx.FlyWing(hawkPos, hawkPos + new Vector2(-19f, 4f), 1.6f);
                    return;
            }
        }

        /// <summary>내려앉는 높이(픽셀). k = 0 하늘, 1 땅. 땅에 가까울수록 빨라진다.</summary>
        private static float HopHeight(float k)
        {
            k = Mathf.Clamp01(k);
            return (1f - k * k) * 75f;
        }

        private void FacePlayer()
        {
            hawk.FacingX = ctrl.Player.transform.position.x < hawkPos.x ? -1 : 1;
        }

        private void RemoveHawk()
        {
            if (hawk != null) Destroy(hawk.gameObject);
            hawk = null;
            hawkState = HawkState.None;
        }

        // ---------- 깃털 ----------

        private void TickFeather(float dt)
        {
            clock += dt;
            Vector2 p = ctrl.Player.transform.position;
            if (feather == null)
            {
                if (clock < FeatherAt) return;
                var cell = StormQuestRules.LandingCell(ctrl.Habitat, layout, avoid, p.x, p.y, 2, 5, rng);
                if (!cell.HasValue) { clock = FeatherAt - 1f; return; }
                featherPos = new Vector2(cell.Value.X + 0.5f, cell.Value.Y + 0.4f);
                feather = HabitatWorld.Place(transform, HabitatController.ClueKey(StormQuestRules.Species), featherPos);
                feather.enabled = false;
                featherTimer = 0;
                Pass(featherPos + new Vector2(0, 0.5f));
                SayOverPlayer(Hud.Text("storm.say.what", "방금 하늘에 뭐가 지나갔죠?"));
                return;
            }
            if (featherLanded) return;
            // 그림자가 머리 위를 지난 뒤 깃털이 좌우로 흔들리며 떨어진다.
            featherTimer += dt;
            float k = (featherTimer - 0.8f) / FeatherFallSeconds;
            if (k < 0) return;
            feather.enabled = true;
            if (k >= 1f)
            {
                featherLanded = true;
                feather.transform.position = featherPos;
                ctrl.SayAt(Hud.Text("storm.say.feather", "커다란 깃털이 떨어졌어요."), featherPos + new Vector2(0, 0.8f));
                return;
            }
            float x = featherPos.x + Mathf.Sin(k * 9f) * 0.6f * (1f - k), y = featherPos.y + (1f - k) * 5f;
            feather.transform.position = new Vector3(Units.SnapToRender(x), Units.SnapToRender(y), 0);
        }

        private void PickFeather()
        {
            if (!StormQuestRules.PickFeather(save, ctrl.Habitat.Id)) return;
            featherWanted = false;
            Destroy(feather.gameObject);
            feather = null;
            featherLanded = false;
            ctrl.Player.PickUp(featherPos, true);
            AudioService.PlaySfx(SoundKeys.ItemGet);
            int n = StormQuestRules.FeatherCount(save);
            ctrl.Reward(n >= StormQuestRules.FeathersNeeded
                ? Hud.Format("storm.feather_all", "폭풍매 깃털 {0}/{1}. 다 모았어요! 악기 공방에서 폭풍 방울을 만들어요.", n, StormQuestRules.FeathersNeeded)
                : Hud.Format("storm.feather_got", "폭풍매 깃털 {0}/{1}. 다른 서식지에도 떨어져 있을지 몰라요.", n, StormQuestRules.FeathersNeeded));
            ctrl.Root.StoreSave();
            PlayJournal.Write("폭풍매", "깃털 " + n + " " + ctrl.Habitat.Id);
        }

        // ---------- 말 걸기 ----------

        /// <summary>여기서 상호작용 키로 할 수 있는 일의 안내 글. 없으면 null.</summary>
        public string PromptAt(Vector2 player)
        {
            if (hawkState == HawkState.Waiting && Vector2.Distance(player, hawkPos) < ReachRange) return Hud.Text("storm.prompt.concert", "폭풍 공연 시작하기");
            if (featherLanded && Vector2.Distance(player, featherPos) < ReachRange) return Hud.Text("storm.prompt.feather", "깃털 줍기");
            return null;
        }

        /// <summary>상호작용 키를 눌렀다. 이쪽 일이면 true.</summary>
        public bool Interact(Vector2 player)
        {
            if (hawkState == HawkState.Waiting && Vector2.Distance(player, hawkPos) < ReachRange)
            {
                StartConcert();
                return true;
            }
            if (featherLanded && Vector2.Distance(player, featherPos) < ReachRange)
            {
                PickFeather();
                return true;
            }
            return false;
        }

        // ---------- 폭풍 공연 ----------

        private void StartConcert()
        {
            if (concert == null)
            {
                // 마을 공연과 같은 판정·악보·화면을 서식지 자식 오브젝트에 붙인다(우두머리 2단계와 같은 방식).
                var host = new GameObject("StormConcert");
                host.transform.SetParent(transform, false);
                concert = host.AddComponent<BandConcert>();
                concert.Setup(new VillageContext { Root = ctrl.Root, Toast = _ => { } });
                var view = host.AddComponent<BandConcertHud>();
                view.Setup(concert);
                view.Overlay = DrawOverlay;
                concert.BossFinished = OnFinished;
                concert.BossStopped = OnStopped;
                concert.BossRestart = StartConcert;
                hud = new StormConcertHud();
            }
            members.Clear();
            members.Add(new MonsterInstance { Id = -1, SpeciesId = StormQuestRules.Species, Level = 1 });
            hud.Prepare();
            var song = StormQuestRules.ConcertSong(save, Loc.Current);
            if (!concert.BeginBoss(song, StormQuestRules.ConcertDifficulty, members, StormQuestRules.ConcertKeys))
            {
                ctrl.WarnHere(Hud.Text("storm.not_ready", "바람이 너무 세요. 잠깐 뒤에 다시 불러 봐요."));
                PlayJournal.Write("폭풍매", "공연을 시작하지 못함 " + song);
                return;
            }
            need = StormQuestRules.HitsNeeded(concert.Session.Units);
            fx.ThunderMuted = true;
            AudioService.PlayWeatherAmbience(null); // 공연 동안은 그 곡만 들리게(작업 규칙)
            ctrl.Player.Moving = false;
            ctrl.BeginStormConcert();
            PlayJournal.Write("폭풍매", "공연 시작 " + song + " 노트 " + concert.Session.Units + " 필요 " + need);
        }

        private int Hits { get { return concert.Session.NetHits; } }

        private void DrawOverlay(Rect view, float s)
        {
            if (concert != null && concert.Session != null) hud.Draw(concert, view, s, Hits, need, fx.Lightning);
        }

        /// <summary>중간에 멈췄다: 폭풍매는 그 자리에서 기다린다. 잃는 것은 없다.</summary>
        private void OnStopped()
        {
            BackToHabitat();
            // 공연을 멈춘 Esc로 일시정지 메뉴까지 열리지 않게 이번 프레임 Esc를 맡아 둔다.
            BrambleSong.UI.PauseService.ConsumeEsc();
            AudioService.PlayWeatherAmbience(SoundKeys.AmbStorm);
            ctrl.SayAt(Hud.Text("storm.stopped", "폭풍매가 기다리고 있어요. 다시 말을 걸면 처음부터 공연해요."), HabitatController.TopOf(hawk));
        }

        private void OnFinished(bool failed)
        {
            int hits = Hits;
            bool won = !failed && hits >= need;
            PlayJournal.Write("폭풍매", (won ? "공연 성공 " : "공연 실패 ") + hits + "/" + need);
            int perfect = concert.Session.Perfect, good = concert.Session.Good, miss = concert.Session.Miss + concert.Session.EmptyPress, best = concert.Session.MaxCombo;
            StormQuestRules.MarkTried(save);
            BackToHabitat();
            storm = false;
            fx.Clear();
            AudioService.PlayWeatherAmbience(SoundKeys.WeatherAmbience(ctrl.Weather));
            if (!won)
            {
                AudioService.PlaySfx(SoundKeys.JingleFlee);
                hawkState = HawkState.Leaving;
                hawkTimer = 0;
                hawk.HoldAction("attack");
                ctrl.Warn(Hud.Format("storm.lost", "{0}가 폭풍을 따라 날아갔어요. 다음 폭풍 때 또 만나요.", HintText.MonsterName(StormQuestRules.Species)));
                ctrl.Root.StoreSave();
                return;
            }
            songsOpenedPending = StormQuestRules.Succeed(save, Loc.Current);
            HabitatFx.Hearts(ctrl.transform, hawkPos);
            RemoveHawk();
            ctrl.StormTamed(perfect, good, miss, best); // 저장은 이 안에서 한다
        }

        private void BackToHabitat()
        {
            fx.ThunderMuted = false;
            ctrl.EndStormConcert();
        }
    }
}
