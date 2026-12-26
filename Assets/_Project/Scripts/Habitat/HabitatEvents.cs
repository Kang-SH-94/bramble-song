// 역할: 서식지의 우연한 사건을 화면에 놓고 돌린다. 노래하는 돌(돌이 부르는 가락 토막을 따라 불기),
//       지나가는 괴물 무리(가락 토막으로 꾀어 다가오게 하기), 길 잃은 괴물(우는 가락에 대답해 둥지 덤불까지 데려다주기),
//       반딧불 합창(저녁·밤, 토막 네 가지를 모두 들려주면 반딧불이 다 켜짐),
//       나래의 언덕(밤, 별보다 크게 퀘스트, 그림과 이야기는 NaraeHill). 듣고 따라 부르기는 노래하는 돌과 같다,
//       별똥별(밤, 별 조각 줍기 + 별자리 가락을 따라 부르면 별빛 숲으로 들어감, StarGroveRules). 별똥별은 노래하는 돌과 같은 따라 부르기를 쓴다.
// 붙이는 곳: 없음. HabitatController가 Begin에서 만들고(평범한 클래스) 매 프레임 Update를, 토막을 불 때 OnPhrase를 부른다.
//            글자 화면은 HabitatScreen이 DrawGui를 부른다.
// 규칙(언제, 어디에, 무엇을 얻는지)은 Logic/HabitatEventRules가 정한다.
using System.Collections.Generic;
using BrambleSong.Audio;
using BrambleSong.Logic;
using BrambleSong.Logic.Sound;
using UnityEngine;

namespace BrambleSong
{
    public sealed class HabitatEvents
    {
        public const float ListenRange = 2.4f;
        public const float CancelRange = 5f;
        // 나래 노래는 더 멀리서 듣기 시작하므로 멀어졌다고 보는 거리도 그만큼 멀다.
        private const float NaraeCancelRange = NaraeHill.HearRange + 2f;

        public enum StoneState { Idle = 0, Singing = 1, Echo = 2, Done = 3, Silent = 4 }

        public HabitatEventPlan Plan { get; private set; }
        public StoneState Stone { get; private set; }
        /// <summary>따라 부르기 중 맞힌 토막 수.</summary>
        public int StoneIndex { get; private set; }
        /// <summary>따라 부르다 틀린 칸 번호(없으면 -1). 이 동안 칸이 빨갛게 보이고, 잠시 뒤 돌이 다시 부른다.</summary>
        public int StoneWrongIndex { get; private set; } = -1;
        /// <summary>틀린 칸에서 목동이 실제로 분 토막(빨간 칸에 그 키를 보여 준다).</summary>
        public PhraseKind StoneWrongKind { get; private set; }
        private float stoneRestartAt;
        /// <summary>돌이 지금 부르는 토막 번호(노래 중), 없으면 -1.</summary>
        public int StoneSinging { get; private set; } = -1;
        public Vector2 StonePos { get; private set; }
        /// <summary>돌 앞에서 듣거나 따라 부르는 중.</summary>
        public bool StoneBusy { get { return Stone == StoneState.Singing || Stone == StoneState.Echo; } }
        /// <summary>무리가 보이고 아직 꾀지 않았는지(연주 키 안내를 띄울 때).</summary>
        public bool HerdLurable { get { return herdSpawned && !herdGone && !herdLured && !herdStartled; } }
        /// <summary>대답을 기다리는 길 잃은 괴물이 가까이 있는지(악기 꺼내기 안내를 띄울 때).</summary>
        public bool FireflyNear(Vector2 player)
        {
            return Plan.Kind == HabitatEventKind.FireflyChoir && !FireflyDone && Vector2.Distance(player, fireflyCenter) < HabitatEventRules.FireflyRange;
        }

        /// <summary>가락에 답할 사건 주인공(반딧불·길 잃은 라비·가장 가까운 무리)의 자리. 없으면 물은 자리 그대로.</summary>
        public Vector2 ListenerPos(Vector2 player)
        {
            if (Plan.Kind == HabitatEventKind.FireflyChoir) return fireflyCenter;
            if (lostActor != null) return lostActor.transform.position;
            Vector2 best = player;
            float nearest = float.MaxValue;
            foreach (var a in herd)
            {
                float d = Vector2.Distance(player, a.transform.position);
                if (!a.gameObject.activeSelf || d >= nearest) continue;
                nearest = d;
                best = a.transform.position;
            }
            return best;
        }

        public bool LostNear(Vector2 player)
        {
            return Plan.Kind == HabitatEventKind.LostOne && Lost == LostState.Waiting && lostActor != null
                && Vector2.Distance(player, lostActor.transform.position) < HabitatEventRules.LostHearRange;
        }
        public int HerdCharm { get; private set; }

        /// <summary>노래하는 돌처럼 "듣고 따라 부르기"를 하는 사건(노래하는 돌, 별똥별, 나래의 언덕).</summary>
        public bool StoneLike { get { return Plan.Kind == HabitatEventKind.SingingStone || Plan.Kind == HabitatEventKind.StarMeteor || Plan.Kind == HabitatEventKind.NaraeHill; } }
        // 나래의 언덕일 때만 있다. 저장은 단계(만남·고슴도치)에 따라 들을 수 있는지가 달라져 들고 있는다.
        private NaraeHill narae;
        private SaveData naraeSave;

        /// <summary>귀 기울이기 안내 글([E]).</summary>
        public string StonePrompt()
        {
            if (narae != null)
                return NaraeSongRules.Stage(naraeSave) == NaraeStage.Friend ? Hud.Text("narae.friend.prompt", "나래와 함께 노래하기") : Hud.Text("narae.hill.prompt", "노랫소리에 귀 기울이기");
            return Text("event.meteor.prompt", "별똥별 곁에서 귀 기울이기", null, null, "event.stone.prompt", "돌의 노래 듣기");
        }

        /// <summary>따라 부르기 글을 사건에 맞게 고른다(별똥별 / 나래 / 노래하는 돌).</summary>
        private string Text(string meteorKey, string meteorKo, string naraeKey, string naraeKo, string stoneKey, string stoneKo)
        {
            if (Plan.Kind == HabitatEventKind.StarMeteor) return Hud.Text(meteorKey, meteorKo);
            if (Plan.Kind == HabitatEventKind.NaraeHill) return Hud.Text(naraeKey, naraeKo);
            return Hud.Text(stoneKey, stoneKo);
        }
        // 별똥별: 지금 길을 열 수 있는지(가락을 알거나 열쇠 라비가 곁에 있음), 곁에서 알림을 띄웠는지, 화면에 보여 떨어지는 모습을 보였는지.
        private bool meteorCanOpen;
        private bool meteorNoticed;
        private bool meteorSeen;
        private float meteorFallLeft;
        private SpriteRenderer meteorStreak;
        private Vector2 meteorStreakFrom;
        private float meteorEnterAt = -1;
        /// <summary>별똥별이 떨어지는 모습(빛줄기가 하늘에서 자리까지 내려오는 시간, 초).</summary>
        public const float MeteorFallSeconds = 0.9f;

        private SpriteRenderer stoneRenderer;
        private Sprite stoneIdle, stoneGlow;
        private float stoneTimer;
        private int stoneMisses;
        // 돌이 각 토막을 시작하는 시각(게임 시간). 노래가 시작될 때 한 번에 채운다(배열은 사건마다 한 번만 만든다).
        private float[] stoneAt;
        private float stoneStart;

        // 무리
        private readonly List<Actor> herd = new List<Actor>();
        private float herdProgress; // 길 위에서 앞 괴물이 간 거리(칸)
        private bool herdSpawned, herdGone, herdStartled, herdLured;
        // 무리가 화면에 처음 보여 알렸는지. 무리는 화면 밖(위)에서 나타나 걸어오므로, 나타난 순간이 아니라
        // 실제로 보일 때 알린다(안 보이는데 갑자기 설명이 뜨면 안 된다는 사용자 요청).
        private bool herdAnnounced;
        private float herdPause; // 가락을 듣고 멈춰 서서 바라보는 남은 시간
        private const float HerdWaitSeconds = 2.5f; // 토막이 끝난 뒤 다음 가락을 기다려 주는 시간
        private const float HerdDanceSeconds = 7f; // 하트가 다 차면 곁에 와서 춤추는 시간
        private readonly bool[] herdHeard = new bool[4]; // 이미 들려준 토막(키 칸을 가라앉힌다)
        private readonly HerdReaction herdReaction = new HerdReaction();
        /// <summary>무리가 이 가락을 이미 들었는지(키 칸을 회색으로).</summary>
        public bool HerdHeard(PhraseKind kind) { return (int)kind < herdHeard.Length && herdHeard[(int)kind]; }
        /// <summary>들려줘서 알아낸, 무리가 좋아하는 가락인지(키 칸에 금빛 표시).</summary>
        public bool HerdFavoriteFound(PhraseKind kind) { return kind == Plan.HerdFavorite && HerdHeard(kind); }
        /// <summary>무리에게 가락이 들리는 거리인지.</summary>
        public bool HerdListening(Vector2 player) { return LurableHerdDistance(player) <= HabitatEventRules.LureRange; }

        /// <summary>무리 머리 위 하트 칸과 표시. HabitatScreen이 알림 말풍선보다 먼저 부른다(말풍선이 비키게).</summary>
        public void DrawHerd(HabitatController ctrl, GameRoot root, float s, BubbleAvoidRules avoid)
        {
            if (!herdSpawned || herdGone) return;
            bool meter = herdLured ? herdPause > 0 : HerdLurable && (HerdCharm > 0 || ctrl.Sound != null && ctrl.Sound.Raised) && HerdListening(ctrl.Player.transform.position);
            herdReaction.Draw(ctrl, root, herd, meter ? HerdCharm : -1, s, avoid);
        }
        // 꾄 뒤 덤불에 숨은 한 마리(무리 목록 번호). -1이면 없음. 그 괴물은 다시 걷지 않는다.
        private int stragglerIndex = -1;
        private Vector2 lastPlayer;

        // 길 잃은 괴물
        public enum LostState { Waiting = 0, Following = 1, Home = 2 }
        public LostState Lost { get; private set; }
        private Actor lostActor;
        private Vector2 lostHome;
        private float lostCryTimer = 1f;
        private bool lostNoticed;
        /// <summary>길 잃은 괴물이 마지막으로 운 시각(게임 시간). 머리 위 말풍선을 잠깐 띄운다.</summary>
        public float LostCriedAt { get; private set; } = -10;

        // 반딧불 합창
        public const int FireflyCount = 9;
        private SpriteRenderer[] fireflies;
        private Vector2[] fireflyOffsets;
        private Vector2 fireflyCenter;
        private readonly bool[] fireflyHeard = new bool[4];
        private int fireflyLit;
        private Sprite fireflyLitSprite;
        private bool fireflyNoticed;
        // 합창이 끝나면 숨은 라비 덤불로 날아가 앉는다: 무엇을 해 줬는지 눈으로 보이게(사용자 지적 12-26).
        private const float FireflyFlySeconds = 2.5f;
        private const float FireflyPulseSeconds = 2.4f;
        private readonly System.Collections.Generic.List<Vector2> fireflyGoals = new System.Collections.Generic.List<Vector2>();
        private float fireflyDoneAt;
        /// <summary>반딧불이 이 가락을 이미 들었는지(키 칸에 표시).</summary>
        public bool FireflyHeard(PhraseKind kind) { return (int)kind < fireflyHeard.Length && fireflyHeard[(int)kind]; }
        public bool FireflyDone { get { return fireflyLit >= 4; } }

        public static HabitatEvents Create(Transform parent, HabitatEventPlan plan, HabitatLayout layout, HabitatSpec habitat, SaveData save)
        {
            if (plan == null) return null;
            var ev = new HabitatEvents { Plan = plan };
            if (plan.Kind == HabitatEventKind.NaraeHill)
            {
                ev.StonePos = new Vector2(plan.At.X + 0.5f, plan.At.Y + 0.1f);
                ev.naraeSave = save;
                ev.narae = new NaraeHill(parent, ev.StonePos, save);
                ev.stoneAt = new float[plan.Phrase.Length];
                layout.BlockCell(plan.At.X, plan.At.Y); // 사람이라 지나갈 수 없다
            }
            if (plan.Kind == HabitatEventKind.FireflyChoir)
            {
                ev.fireflyCenter = new Vector2(plan.At.X + 0.5f, plan.At.Y + 0.8f);
                ev.fireflyLitSprite = SpriteRegistry.Get("fx.choirfly.lit");
                ev.fireflies = new SpriteRenderer[FireflyCount];
                ev.fireflyOffsets = new Vector2[FireflyCount];
                // 반딧불 자리는 씨앗으로 정한다(같은 사건이면 같은 모양). 무릎~머리 높이에 흩어 둔다.
                var rng = new SeededRandom(plan.At.X * 131 + plan.At.Y * 7);
                for (int i = 0; i < FireflyCount; i++)
                {
                    ev.fireflyOffsets[i] = new Vector2((float)((rng.NextDouble() - 0.5) * FireflyWidth), (float)(rng.NextDouble() * FireflyHeight + FireflyBottom));
                    var r = HabitatWorld.Place(parent, "fx.choirfly", ev.fireflyCenter + ev.fireflyOffsets[i]);
                    r.sortingOrder = 40; // 사람·괴물 위에 떠 있는 빛
                    ev.fireflies[i] = r;
                }
            }
            if (plan.Kind == HabitatEventKind.LostOne)
            {
                ev.lostActor = Actor.Create(parent, "LostOne", "monster." + plan.HerdSpecies, new Vector2(plan.At.X + 0.5f, plan.At.Y + 0.3f), "s");
                ev.lostActor.WalkFps = 8;
                var home = habitat.Spots[plan.LostHomeSpot];
                ev.lostHome = new Vector2(home.X + 0.5f, home.Y + 0.3f);
            }
            if (plan.Kind == HabitatEventKind.StarMeteor)
            {
                ev.StonePos = new Vector2(plan.At.X + 0.5f, plan.At.Y + 0.1f);
                ev.stoneIdle = SpriteRegistry.Get("event.meteor");
                ev.stoneGlow = SpriteRegistry.Get("event.meteor.glow.0");
                ev.stoneRenderer = HabitatWorld.Place(parent, "event.meteor", ev.StonePos);
                ev.stoneRenderer.enabled = false; // 화면에 보일 때 하늘에서 떨어진 뒤 나타난다
                ev.stoneAt = new float[plan.Phrase.Length];
                ev.meteorStreak = HabitatWorld.Place(parent, "fx.meteor", ev.StonePos);
                ev.meteorStreak.sortingOrder = 40; // 하늘에서 내려오는 빛: 사람·나무 위
                ev.meteorStreak.enabled = false;
                // 땅에 박힌 별 돌이라 지나갈 수 없다(보이는 모양에 맞춤).
                layout.BlockCell(plan.At.X, plan.At.Y);
            }
            if (plan.Kind == HabitatEventKind.SingingStone)
            {
                ev.StonePos = new Vector2(plan.At.X + 0.5f, plan.At.Y + 0.1f);
                ev.stoneIdle = SpriteRegistry.Get("event.stone");
                ev.stoneGlow = SpriteRegistry.Get("event.stone.glow.0");
                ev.stoneRenderer = HabitatWorld.Place(parent, "event.stone", ev.StonePos);
                ev.stoneAt = new float[plan.Phrase.Length];
                // 땅에 박힌 돌이라 지나갈 수 없다(보이는 모양에 맞춤).
                layout.BlockCell(plan.At.X, plan.At.Y);
            }
            return ev;
        }

        public bool NearStone(Vector2 player)
        {
            if (Plan.Kind == HabitatEventKind.StarMeteor && (!meteorCanOpen || !meteorSeen || meteorEnterAt >= 0)) return false;
            if (narae != null) return Stone == StoneState.Idle && narae.CanListen(naraeSave, player);
            return StoneLike && Stone == StoneState.Idle && Vector2.Distance(player, StonePos) < ListenRange;
        }

        /// <summary>돌이 가락을 부르기 시작한다(목동은 연주 자세로 듣는다). 토막마다 2박 간격.</summary>
        public void StartStone(HabitatController ctrl)
        {
            Stone = StoneState.Singing;
            StoneIndex = 0;
            StoneWrongIndex = -1;
            stoneStart = ctrl.Elapsed;
            for (int i = 0; i < Plan.Phrase.Length; i++)
            {
                // 첫 토막은 1박 쉬고. Voice는 남은 초를 돌려주니 그대로 게임 시간으로 옮겨 적는다.
                double wait = ctrl.Sound.Voice(Plan.Phrase[i], 2 + i * HabitatPhraseBook.PhraseBeats);
                stoneAt[i] = ctrl.Elapsed + (float)wait;
            }
            stoneTimer = stoneAt[Plan.Phrase.Length - 1] - ctrl.Elapsed + (float)ctrl.Sound.PhraseSeconds;
            if (Plan.Kind == HabitatEventKind.StarMeteor)
            {
                // 가락은 반딧불사슴에게 배워 이미 안다(CanOpen). 별똥별이 한 번 울려 주면 기억을 떠올려 분다.
                ctrl.SayAt(Hud.Text("event.meteor.listen", "별똥별이 별자리 가락을 들려줘요. 잘 듣고 순서대로 따라 불러 보세요."), StoneTop());
                return;
            }
            if (narae != null)
            {
                ctrl.SayAt(NaraeSongRules.Stage(naraeSave) == NaraeStage.Friend ? Hud.Text("narae.friend.listen", "나래가 먼저 불러요. 잘 듣고 이어서 불러 줘요.") : Hud.Text("narae.hill.listen", "바람결에 노래가 실려 와요. 잘 듣고 같은 가락을 돌려줘요."), StoneTop());
                return;
            }
            ctrl.SayAt(Hud.Text("event.stone.listen", "돌이 노래해요. 잘 듣고 같은 가락을 순서대로 불러 보세요."), StoneTop());
        }

        /// <summary>매 프레임. 노래하는 돌, 지나가는 무리를 돌린다.</summary>
        public void Update(HabitatController ctrl, SaveData save, float dt)
        {
            if (Plan.Kind == HabitatEventKind.SingingStone) UpdateStone(ctrl, dt);
            else if (narae != null)
            {
                UpdateStone(ctrl, dt);
                narae.Update(ctrl, save, dt, StoneBusy);
            }
            else if (Plan.Kind == HabitatEventKind.StarMeteor) UpdateMeteor(ctrl, save, dt);
            else if (Plan.Kind == HabitatEventKind.LostOne) UpdateLost(ctrl, save, dt);
            else if (Plan.Kind == HabitatEventKind.FireflyChoir) UpdateFireflies(ctrl, dt);
            else UpdateHerd(ctrl, dt);
        }

        // ---------- 반딧불 합창 ----------

        /// <summary>반딧불 무리가 퍼지는 너비·높이와 가운데에서 아래 끝까지(칸). 그림 자리와 "다 보이는지" 판정이 같은 값을 쓴다.</summary>
        private const float FireflyWidth = 3f, FireflyHeight = 1.6f, FireflyBottom = -0.4f;

        private void UpdateFireflies(HabitatController ctrl, float dt)
        {
            // 반딧불 무리가 화면에 다 들어왔을 때만 알린다. 거리만 보면 화면 끝에 걸치거나 가려진 채 글이 먼저 떴다(사용자 지적).
            if (!fireflyNoticed && Vector2.Distance(ctrl.Player.transform.position, fireflyCenter) < 7f
                && ctrl.FullyInView(fireflyCenter + new Vector2(0, FireflyBottom), FireflyWidth, FireflyHeight))
            {
                fireflyNoticed = true;
                ctrl.SayAt(Hud.Text("event.firefly.appear", "반딧불이 모여 있어요. 네 가락을 모두 들려주면 숨은 라비가 있는 곳을 알려 줘요."), fireflyCenter + new Vector2(0, 1.2f));
            }
            // 들려준 가락 수만큼 몇 마리씩 환하게 켜져 얼마나 남았는지 보인다. 위치는 천천히 떠돈다.
            // 배경에 떠다니는 반딧불(AmbientMotes)과 다른 그림을 쓴다: 같은 그림을 흐리게 두었더니 아무것도 없는 자리로 보였다(사용자 지적).
            int lit = HabitatEventRules.FirefliesLit(fireflyLit, fireflyHeard.Length, fireflies.Length);
            float t = ctrl.Elapsed;
            for (int i = 0; i < fireflies.Length; i++)
            {
                var o = fireflyOffsets[i];
                var drift = new Vector2(Mathf.Sin(t * 0.7f + i * 1.3f) * 0.25f, Mathf.Sin(t * 0.5f + i * 2.1f) * 0.18f);
                Vector2 at = fireflyCenter + o;
                if (FireflyDone && fireflyGoals.Count > 0)
                {
                    float k = Mathf.SmoothStep(0, 1, (t - fireflyDoneAt) / FireflyFlySeconds);
                    // 덤불 위쪽에 모여 앉는다. 덤불마다 고르게 나눈다.
                    at = Vector2.Lerp(at, fireflyGoals[i % fireflyGoals.Count] + new Vector2(o.x * 0.35f, 0.9f + o.y * 0.3f), k);
                }
                fireflies[i].transform.position = at + drift;
                // 천천히 밝아졌다 어두워진다. 다 꺼지지는 않는다(깜빡임 금지, 작업 규칙 10번).
                float glow = 0.8f + 0.2f * Mathf.Sin(t * (2 * Mathf.PI / FireflyPulseSeconds) + i * 0.7f);
                fireflies[i].color = new Color(1, 1, 1, glow);
                if (i < lit && fireflies[i].sprite != fireflyLitSprite) fireflies[i].sprite = fireflyLitSprite;
            }
        }

        private bool FireflyPhrase(HabitatController ctrl, SaveData save, PhraseKind kind)
        {
            if (FireflyDone) return false;
            if (Vector2.Distance(ctrl.Player.transform.position, fireflyCenter) > HabitatEventRules.FireflyRange) return false;
            if (fireflyHeard[(int)kind])
            {
                // 실패가 아니라 남은 키를 알려 준다. 말풍선은 띄우지 않는다: 같은 말이 두 번 떠서 목동과 동료를 가렸다(사용자 지적).
                ctrl.PlayResult(PlayVerdict.Info, FireflyLeftText(), "firefly");
                return true;
            }
            fireflyHeard[(int)kind] = true;
            fireflyLit++;
            if (!FireflyDone)
            {
                ctrl.PlayResult(PlayVerdict.Success, FireflyLeftText(), "firefly");
                return true;
            }
            AudioService.PlaySfx(SoundKeys.CalmHarmony);
            var r = HabitatEventRules.FireflyReward(save);
            ctrl.ShowAllHidden();
            ctrl.HiddenSpots(fireflyGoals);
            fireflyDoneAt = ctrl.Elapsed;
            if (fireflyGoals.Count == 0) ctrl.SayAt(Hud.Text("event.firefly.done_none", "반딧불이 모두 켜졌어요! 지금 이곳에는 숨은 라비가 없어요."), fireflyCenter + new Vector2(0, 1.2f));
            else ctrl.SayAt(Hud.Text("event.firefly.done", "반딧불이 숨은 라비가 있는 덤불로 날아가요! 따라가 봐요."), fireflyCenter + new Vector2(0, 1.2f));
            ctrl.PlayResult(PlayVerdict.Success, Hud.Text("play.firefly_ok", "반딧불 합창: 성공!"), "firefly");
            ctrl.NoteEventReward(r);
            ctrl.HearSong(HabitatEventKind.FireflyChoir);
            return true;
        }

        private static readonly Color FireflyCore = new Color32(248, 255, 196, 255);
        private static readonly Color FireflyHalo = new Color32(212, 236, 108, 255);

        /// <summary>
        /// 반딧불 꽁지 빛을 HUD 층에 한 번 더 그린다. 왜: 시간대 빛은 세계 그림 전체에 색을 곱해서, 밤에는 반딧불도 잿빛으로 가라앉는다.
        /// 네모 두 개를 겹친 작은 십자라 칸 그리기 몇 번뿐이다(새 메모리 없음).
        /// </summary>
        public void DrawFireflyLights(GameRoot root, float s)
        {
            if (Plan.Kind != HabitatEventKind.FireflyChoir || Event.current.type != EventType.Repaint) return;
            var area = root.View.ScreenRect;
            int lit = HabitatEventRules.FirefliesLit(fireflyLit, fireflyHeard.Length, fireflies.Length);
            for (int i = 0; i < fireflies.Length; i++)
            {
                var c = root.View.WorldToGui(fireflies[i].transform.position);
                if (c.x < area.x + 12 * s || c.x > area.xMax - 12 * s || c.y < area.y + 12 * s || c.y > area.yMax - 40 * s) continue;
                float glow = fireflies[i].color.a;
                bool on = i < lit;
                Cross(c, on ? 12 * s : 6 * s, on ? 8 * s : 4 * s, FireflyHalo, glow * 0.4f);
                Cross(c, on ? 6 * s : 4 * s, on ? 4 * s : 2 * s, FireflyCore, glow);
            }
        }

        private static void Cross(Vector2 c, float len, float thick, Color col, float alpha)
        {
            col.a = alpha;
            UiSkin.Fill(new Rect(c.x - len / 2, c.y - thick / 2, len, thick), col);
            UiSkin.Fill(new Rect(c.x - thick / 2, c.y - len / 2, thick, (len - thick) / 2), col);
            UiSkin.Fill(new Rect(c.x - thick / 2, c.y + thick / 2, thick, (len - thick) / 2), col);
        }

        /// <summary>"반딧불 2/4 · 남은 키 J K". 토막을 불 때만 만든다(매 프레임 아님).</summary>
        private string FireflyLeftText()
        {
            string left = "";
            for (int i = 0; i < fireflyHeard.Length; i++)
                if (!fireflyHeard[i]) left += (left.Length > 0 ? " " : "") + PhraseKeyLabel((PhraseKind)i);
            return Hud.Format("play.firefly_left", "반딧불 {0}/{1} · 남은 키 {2}", fireflyLit, fireflyHeard.Length, left);
        }

        // ---------- 길 잃은 괴물 ----------

        private const float LostSpacing = 1.4f, LostFollowSpeed = 4.6f; // 목동과의 간격(타일), 따라오는 빠르기(타일/초)
        private FollowGait lostGait;

        private void UpdateLost(HabitatController ctrl, SaveData save, float dt)
        {
            if (Lost == LostState.Home) return;
            Vector2 player = ctrl.Player.transform.position;
            Vector2 pos = lostActor.transform.position;
            float d = Vector2.Distance(player, pos);
            if (Lost == LostState.Waiting)
            {
                lostActor.Moving = false;
                if (d > 9f || ctrl.Phase != HabitatPhase.Explore) return;
                if (!lostNoticed && ctrl.FullyInView(lostActor.Body)) // 울음은 들려도, 설명은 몸이 화면에 다 보일 때
                {
                    lostNoticed = true;
                    ctrl.SayAt(Hud.Format("event.lost.appear", "길 잃은 {0} 울고 있어요. 우는 가락과 같은 가락으로 대답해 볼까요?", HintText.J(HintText.MonsterName(Plan.HerdSpecies), "이", "가")), HabitatController.TopOf(lostActor));
                }
                // 몇 초마다 운다(같은 토막을 괴물 목소리로). 목동이 듣고 따라 할 수 있게 느긋하게.
                lostCryTimer -= dt;
                if (lostCryTimer > 0) return;
                lostCryTimer = 5f;
                Cry(ctrl);
                return;
            }
            // 따라오기: 목동 뒤 1.4칸까지 걸어온다. 막힌 칸은 피하고(땅 규칙), 너무 멀어지면 멈춰 기다린다.
            if (d > 11f)
            {
                Lost = LostState.Waiting;
                lostCryTimer = 1.5f;
                ctrl.SayAt(Hud.Text("event.lost.wait", "너무 멀어져서 멈춰 섰어요. 돌아가 다시 대답해 줘요."), HabitatController.TopOf(lostActor));
                return;
            }
            var next = pos;
            if (d > LostSpacing)
            {
                // 간격만큼만 다가선다: 한 걸음 크게 갔다가 서기를 되풀이하면 떨려 흐려 보인다
                next = Vector2.MoveTowards(pos, player, Mathf.Min(LostFollowSpeed * dt, d - LostSpacing));
                if (ctrl.Blocked(next))
                {
                    // 축마다 따로 시도해 벽을 따라 미끄러진다(목동 걷기와 같은 방식).
                    var nx = new Vector2(next.x, pos.y);
                    var ny = new Vector2(pos.x, next.y);
                    next = !ctrl.Blocked(nx) ? nx : !ctrl.Blocked(ny) ? ny : pos;
                }
                lostActor.transform.position = next;
            }
            lostGait.Step(next.x - pos.x, next.y - pos.y, dt);
            if (lostGait.Moving) lostActor.FacingX = lostGait.Left ? -1f : 1f;
            lostActor.Moving = lostGait.Moving;
            lostActor.Lead = ctrl.Player.transform; // 그림을 목동과 같은 격자에 맞춘다
            // 데려다주는 동안 둥지 덤불이 계속 흔들려 어딘지 보이게 한다(말풍선이 사라져 못 본 지적).
            ctrl.Bushes[Plan.LostHomeSpot].RustleUntil = ctrl.Elapsed + 0.5f;
            if (Vector2.Distance(lostActor.transform.position, lostHome) > HabitatEventRules.LostHomeRange) return;
            // 둥지 덤불에 닿았다: 덤불로 쏙 들어가고 고마움의 선물.
            Lost = LostState.Home;
            HabitatFx.Poof(ctrl.transform, lostActor.transform.position);
            lostActor.gameObject.SetActive(false);
            AudioService.PlaySfx(SoundKeys.CalmHarmony);
            var r = HabitatEventRules.LostReward(save, ctrl.Habitat.Id, Plan.HerdSpecies, ctrl.VisitRandom);
            var spec = MonsterCatalog.Get(Plan.HerdSpecies);
            if (r.LearnedInstrument && spec != null)
                ctrl.SayAt(Hud.Format("event.lost.home_learned", "{0} 둥지 덤불로 돌아갔어요! 덤불 속에서 {1} 소리를 좋아한다는 노래가 들려요. 도감에 적었어요.", HintText.J(HintText.MonsterName(spec.Id), "이", "가"), HintText.InstrumentName(spec.LikedInstrument)), lostHome + new Vector2(0, 1.4f));
            else
                ctrl.SayAt(Hud.Format("event.lost.home", "{0} 둥지 덤불로 돌아갔어요! 고마움의 선물을 두고 갔어요.", HintText.J(HintText.MonsterName(Plan.HerdSpecies), "이", "가")), lostHome + new Vector2(0, 1.4f));
            ctrl.NoteEventReward(r);
        }

        private void Cry(HabitatController ctrl)
        {
            ctrl.Sound.Voice(Plan.LostCall, 0);
            LostCriedAt = ctrl.Elapsed;
        }

        private bool LostPhrase(HabitatController ctrl, PhraseKind kind)
        {
            if (Lost != LostState.Waiting) return false;
            if (Vector2.Distance(ctrl.Player.transform.position, lostActor.transform.position) > HabitatEventRules.LostHearRange) return false;
            if (kind != Plan.LostCall)
            {
                ctrl.SayAt(Hud.Text("event.lost.other", "고개를 갸웃해요. 우는 가락을 잘 듣고 같은 가락으로 대답해요."), HabitatController.TopOf(lostActor));
                ctrl.PlayResult(PlayVerdict.Fail, Hud.Text("play.lost_wrong", "길 잃은 라비: 우는 가락과 달라요"));
                lostCryTimer = 2.5f;
                return true;
            }
            Lost = LostState.Following;
            AudioService.PlaySfx(SoundKeys.ProbeRight, 0.7f);
            var home = ctrl.Habitat.Spots[Plan.LostHomeSpot];
            string dir = HabitatTrail.DirectionName(TrailRules.DirectionKey(Plan.At, home));
            ctrl.PlayResult(PlayVerdict.Success, Hud.Text("play.lost_ok", "길 잃은 라비: 성공, 따라와요!"));
            ctrl.SayAt(Hud.Format("event.lost.follow", "졸졸 따라와요! 둥지 덤불은 {0} 쪽이에요. 악기를 넣고({1}) 데려다줘요.", dir, PlayInput.KeyName("Instrument")), HabitatController.TopOf(lostActor));
            ctrl.Bushes[Plan.LostHomeSpot].RustleUntil = ctrl.Elapsed + 4f;
            return true;
        }

        // ---------- 노래하는 돌 ----------

        private void UpdateStone(HabitatController ctrl, float dt)
        {
            if (stoneRenderer != null) // 나래는 돌이 아니라 사람이라 빛나는 그림이 없다
            {
                var want = StoneBusy || Stone == StoneState.Done ? stoneGlow : stoneIdle;
                if (stoneRenderer.sprite != want) stoneRenderer.sprite = want;
            }
            if (!StoneBusy) return;
            if (!ctrl.Sound.Raised || Vector2.Distance(ctrl.Player.transform.position, StonePos) > (narae != null ? NaraeCancelRange : CancelRange))
            {
                // 악기를 넣거나 멀어지면 다시 들을 수 있다(벌 없음).
                Stone = StoneState.Idle;
                StoneSinging = -1;
                return;
            }
            if (StoneWrongIndex >= 0)
            {
                // 틀린 칸을 잠깐 보여 준 뒤 돌이 처음부터 다시 불러 준다.
                if (ctrl.Elapsed >= stoneRestartAt) StartStone(ctrl);
                return;
            }
            if (Stone != StoneState.Singing) return;
            StoneSinging = -1;
            for (int i = 0; i < stoneAt.Length; i++)
                if (ctrl.Elapsed >= stoneAt[i]) StoneSinging = i;
            stoneTimer -= dt;
            if (stoneTimer > 0) return;
            Stone = StoneState.Echo;
            StoneSinging = -1;
            StoneIndex = 0; // "따라 불러요"는 위 가락 칸 제목이 알린다(말풍선까지 띄우면 같은 말이 겹친다)
        }

        /// <summary>목동이 토막을 불었을 때. 돌·무리가 받아들였으면 true(덤불 등 다른 대상에는 안 보낸다).</summary>
        public bool OnPhrase(HabitatController ctrl, SaveData save, IRandom random, PhraseKind kind)
        {
            if (StoneLike) return StonePhrase(ctrl, save, random, kind);
            if (Plan.Kind == HabitatEventKind.LostOne) return LostPhrase(ctrl, kind);
            if (Plan.Kind == HabitatEventKind.FireflyChoir) return FireflyPhrase(ctrl, save, kind);
            return HerdPhrase(ctrl, save, random, kind);
        }

        /// <summary>돌이 부르는 중이나 틀린 칸을 보여 주는 중인지(아직 따라 부를 차례가 아닌 때).</summary>
        private bool StoneNotReady { get { return Stone == StoneState.Singing || (Stone == StoneState.Echo && StoneWrongIndex >= 0); } }

        /// <summary>아직 차례가 아니어도 첫 가락을 맞게 눌렀으면 바로 대답으로 받는다. 이때 부르는 쪽이 남은 부름 소리를 멈춘다.</summary>
        public bool AnswersEarly(PhraseKind kind)
        {
            return StoneLike && StoneNotReady && EchoAnswerRules.StartsAnswer(Plan.Phrase, kind);
        }

        private bool StonePhrase(HabitatController ctrl, SaveData save, IRandom random, PhraseKind kind)
        {
            if (AnswersEarly(kind))
            {
                Stone = StoneState.Echo;
                StoneSinging = -1;
                StoneIndex = 0;
                StoneWrongIndex = -1;
            }
            else if (StoneNotReady)
            {
                // 말없이 버리면 "눌러도 반응이 없다"로 느껴진다(사용자 지적). 덤불에도 안 보낸다(겹쳐 울리지 않게).
                ctrl.PlayResult(PlayVerdict.Info, Stone == StoneState.Singing ? Hud.Text("play.echo_listen", "부르는 중이에요. 첫 키부터 따라 눌러요")
                    : Hud.Text("play.echo_restart", "첫 키부터 다시 눌러요"), "stone");
                return true;
            }
            if (Stone != StoneState.Echo) return false;
            if (!HabitatEventRules.EchoMatches(Plan.Phrase, StoneIndex, kind))
            {
                stoneMisses++;
                AudioService.PlaySfx(SoundKeys.CalmMiss, 0.5f);
                if (HabitatEventRules.StoneGivesUp(stoneMisses))
                {
                    Stone = StoneState.Silent;
                    ctrl.SayAt(Hud.Text("event.stone.fail", "가락이 어긋나자 돌이 조용해졌어요."), StoneTop());
                    ctrl.PlayResult(PlayVerdict.Fail, Hud.Text("play.stone_fail", "노래하는 돌: 실패, 돌이 조용해졌어요"), "stone");
                    return true;
                }
                // 틀리면 돌이 처음부터 다시 불러 준다(쉬운 쪽: 평화로운 분위기).
                ctrl.PlayResult(PlayVerdict.Fail, Text("play.meteor_wrong", "별자리 가락: 가락이 달라요", "play.narae_wrong", "나래의 노래: 가락이 달라요", "play.stone_wrong", "노래하는 돌: 가락이 달라요"), "stone");
                // 바로 다시 부르지 않고, 틀린 칸(빨강)과 내가 분 키를 잠깐 보여 준다(맞았는지 틀렸는지 모르겠다는 지적).
                StoneWrongIndex = StoneIndex;
                StoneWrongKind = kind;
                stoneRestartAt = ctrl.Elapsed + (float)HabitatEventRules.StoneWrongPause;
                return true;
            }
            StoneIndex++;
            if (narae != null) narae.Step(StoneIndex, Plan.Phrase.Length);
            bool meteor = Plan.Kind == HabitatEventKind.StarMeteor;
            if (StoneIndex < Plan.Phrase.Length)
            {
                ctrl.PlayResult(PlayVerdict.Success, meteor ? ctrl.StepText("play.meteor_step", "별자리 가락", StoneIndex, Plan.Phrase.Length)
                    : narae != null ? ctrl.StepText("play.narae_step", "나래의 노래", StoneIndex, Plan.Phrase.Length)
                    : ctrl.StepText("play.stone_step", "노래하는 돌", StoneIndex, Plan.Phrase.Length), "stone");
                return true;
            }
            Stone = StoneState.Done;
            if (meteor)
            {
                MeteorOpened(ctrl, save);
                return true;
            }
            if (narae != null)
            {
                ctrl.PlayResult(PlayVerdict.Success, Hud.Text("play.narae_ok", "나래의 노래: 성공!"), "stone");
                if (narae.Finished(ctrl, save)) Stone = StoneState.Idle; // 고슴도치에게 한 번 더
                ctrl.LowerAfterEventDone();
                return true;
            }
            AudioService.PlaySfx(SoundKeys.CalmHarmony);
            var r = HabitatEventRules.StoneReward(save, ctrl.Habitat.Id, Plan.Phrase.Length, random);
            ctrl.SayAt(Hud.Text("event.stone.done", "돌이 기쁘게 울려요! 돌 틈에서 무언가 굴러 나왔어요."), StoneTop());
            ctrl.PlayResult(PlayVerdict.Success, Hud.Text("play.stone_ok", "노래하는 돌: 성공!"), "stone");
            ctrl.NoteEventReward(r);
            ctrl.HearSong(HabitatEventKind.SingingStone);
            // 돌 놀이가 끝났으니 성공 줄을 본 뒤 악기를 넣는다(끝났는데 연주 화면이 안 꺼진다는 지적).
            ctrl.LowerAfterEventDone();
            return true;
        }

        // ---------- 지나가는 무리 ----------

        private bool HerdPhrase(HabitatController ctrl, SaveData save, IRandom random, PhraseKind kind)
        {
            if (!HerdLurable) return false;
            Vector2 player = ctrl.Player.transform.position;
            if (NearestHerd(player) > HabitatEventRules.LureRange) return false;
            bool favorite = kind == Plan.HerdFavorite;
            int gain = HabitatEventRules.HerdGain(Plan, kind, herdHeard[(int)kind]);
            herdHeard[(int)kind] = true;
            HerdCharm = Mathf.Min(HabitatEventRules.LureNeeded, HerdCharm + gain);
            // 멈춰 서서 귀를 기울인다. 하트를 보고 다음 키를 고를 틈까지 기다려 준다.
            herdPause = (float)ctrl.Sound.PhraseSeconds + HerdWaitSeconds;
            foreach (var a in herd)
                if (a.gameObject.activeSelf) a.FacingX = Mathf.Sign(player.x - a.transform.position.x);
            if (HerdCharm < HabitatEventRules.LureNeeded)
            {
                // 하트가 몇 칸 찼는지 늘 같이 적는다. "귀를 기울여요"만 뜨니 되고 있는지, 몇 번 남았는지 몰랐다(사용자 지적 12-26).
                herdReaction.Hear(ctrl, Plan.HerdSpecies, gain == 0 ? HerdMood.Puzzled : favorite ? HerdMood.Loves : HerdMood.Listens);
                ctrl.PlayResult(gain == 0 ? PlayVerdict.Info : PlayVerdict.Success, gain == 0
                    ? Hud.Text("play.herd_again", "이미 들려준 가락이에요. 다른 키를 눌러 봐요")
                    : favorite
                    ? Hud.Format("play.herd_fav", "무리가 좋아하는 가락이에요! 하트 {0}/{1}", HerdCharm, HabitatEventRules.LureNeeded)
                    : Hud.Format("play.herd", "무리가 귀를 기울여요. 하트 {0}/{1}", HerdCharm, HabitatEventRules.LureNeeded), "herd");
                return true;
            }
            herdLured = true;
            herdPause = HerdDanceSeconds;
            herdReaction.Hear(ctrl, Plan.HerdSpecies, HerdMood.Dances);
            AudioService.PlaySfx(SoundKeys.Clue);
            var r = HabitatEventRules.HerdReward(save, Plan.HerdSpecies);
            var spec = MonsterCatalog.Get(Plan.HerdSpecies);
            // 얻은 것을 무리 머리 위에 띄운다. 예전엔 오른쪽 아래 알림 한 줄뿐이라 무엇을 얻었는지 몰랐다(사용자 질문).
            Vector2 center = HerdCenter(player);
            if (r.LearnedInstrument && spec != null)
            {
                ctrl.SayAt(Hud.Format("event.herd.learned", "{0} 무리가 다가와 가락에 맞춰 몸을 흔들어요. {1} 소리를 좋아하는 것 같아요. 도감에 적었어요.", HintText.MonsterName(spec.Id), HintText.InstrumentName(spec.LikedInstrument)), HerdTop(ctrl));
                ctrl.Gains.Add(Hud.Format("gain.herd_instrument", "도감: {0} 좋아함", HintText.InstrumentName(spec.LikedInstrument)), center.x, center.y, ctrl.Elapsed);
            }
            else
            {
                ctrl.SayAt(Hud.Format("event.herd.lured_coins", "무리가 다가와 가락에 맞춰 몸을 흔들어요. 떨어진 털 뭉치를 팔아 멜 +{0}", r.Coins), HerdTop(ctrl));
                ctrl.Gains.Add(Hud.Format("gain.mel", "멜 +{0}", r.Coins), center.x, center.y, ctrl.Elapsed);
            }
            ctrl.PlayResult(PlayVerdict.Success, Hud.Text("play.herd_ok", "무리: 성공, 가까이 왔어요!"), "herd");
            ctrl.NoteEventReward(r);
            PlayJournal.Write("무리", Plan.HerdSpecies + " 꾐: " + (r.LearnedInstrument ? "좋아하는 악기 알아냄" : "멜 +" + r.Coins));
            // 가끔 덤: 한 마리가 남아 숨기(길들일 기회), 숨은 라비 자리 알려 주기(사용자: 랜덤하게).
            var bonus = HabitatEventRules.RollHerdBonus(random);
            if (bonus.Straggler) TryStraggler(ctrl);
            if (bonus.Hint && ctrl.HintHiddenLabi())
            {
                ctrl.SayAt(Hud.Text("event.herd.hint", "무리가 한쪽 덤불을 바라봐요. 흔들리는 덤불에 라비가 숨어 있어요!"), HerdTop(ctrl));
                PlayJournal.Write("무리", "덤: 숨은 라비 자리 힌트");
            }
            ctrl.HearSong(HabitatEventKind.PassingHerd);
            return true;
        }

        // ---------- 별똥별 ----------

        private void UpdateMeteor(HabitatController ctrl, SaveData save, float dt)
        {
            Vector2 player = ctrl.Player.transform.position;
            // 화면에 처음 보일 때 하늘에서 빛줄기가 내려와 박힌다(보이지 않는 곳에서 떨어지면 모른다, 작업 규칙: 보일 때 알림).
            if (!meteorSeen)
            {
                if (meteorFallLeft <= 0 && ctrl.FullyInView(StonePos, 2f, 1.5f))
                {
                    meteorFallLeft = MeteorFallSeconds;
                    meteorStreakFrom = StonePos + new Vector2(-6f, 9f);
                    meteorStreak.enabled = true;
                    if (ctrl.StarFx != null) ctrl.StarFx.MeteorFalling(meteorStreakFrom, StonePos, MeteorFallSeconds);
                    AudioService.PlaySfx(SoundKeys.Clue, 0.7f);
                }
                if (meteorFallLeft > 0)
                {
                    meteorFallLeft -= dt;
                    float t = 1f - Mathf.Clamp01(meteorFallLeft / MeteorFallSeconds);
                    meteorStreak.transform.position = Vector2.Lerp(meteorStreakFrom, StonePos, t * t);
                    if (meteorFallLeft <= 0)
                    {
                        meteorStreak.enabled = false;
                        stoneRenderer.enabled = true;
                        meteorSeen = true;
                        if (ctrl.StarFx != null) ctrl.StarFx.MeteorLanded();
                        ctrl.SayAt(Hud.Text("event.meteor.fell", "별똥별이 떨어졌어요! 떨어진 자리가 빛나요."), StoneTop());
                        PlayJournal.Write("별똥별", "떨어짐 " + Plan.At.X + "," + Plan.At.Y);
                    }
                }
                return;
            }
            meteorCanOpen = StarGroveRules.CanOpen(save);
            if (meteorEnterAt >= 0)
            {
                if (ctrl.Elapsed >= meteorEnterAt)
                {
                    meteorEnterAt = -1;
                    ctrl.EnterStarGrove();
                }
                return;
            }
            UpdateStone(ctrl, dt);
            if (meteorNoticed || Vector2.Distance(player, StonePos) > StarGroveRules.PickRange) return;
            meteorNoticed = true;
            switch (StarGroveRules.HintAt(save))
            {
                case MeteorHint.Fragment:
                    if (StarGroveRules.PickFragment(save))
                    {
                        if (ctrl.StarFx != null) ctrl.StarFx.FragmentPicked();
                        ctrl.Reward(Hud.Text("event.meteor.fragment", "따뜻한 별 조각을 주웠어요! 미루에게 보여 주면 무언가 알지도 몰라요."));
                        ctrl.Gains.Add(Hud.Format("gain.star_fragment", "별 조각 +{0}", StarGroveRules.FragmentCount), StonePos.x, StonePos.y + 1f, ctrl.Elapsed);
                        ctrl.Root.StoreSave();
                        PlayJournal.Write("별똥별", "별 조각 주움");
                    }
                    // 첫 발견 때 이미 열 수 있으면(가락을 앎) 바로 안내도 띄운다.
                    if (meteorCanOpen) ctrl.SayAt(Hud.Text("event.meteor.can_open", "별똥별 곁에서 귀 기울여 보세요."), StoneTop());
                    break;
                case MeteorHint.ShowMiru:
                    ctrl.SayAt(Hud.Text("event.meteor.show_miru", "별똥별이 조용히 빛나요. 별 조각을 미루에게 보여 주면 무언가 알지도 몰라요."), StoneTop());
                    break;
                case MeteorHint.NeedKeyLabi:
                    ctrl.SayAt(Hud.Text("event.meteor.need_key", "별똥별이 조용히 빛나요. 전설 속 작은 빛을 단 라비와 마음이 통하면 가락을 알게 될까요?"), StoneTop());
                    break;
                default:
                    ctrl.SayAt(Hud.Text("event.meteor.can_open", "별똥별 곁에서 귀 기울여 보세요."), StoneTop());
                    break;
            }
        }

        /// <summary>별자리 가락을 끝까지 따라 불렀다: 가락을 배우고(처음이면), 잠시 뒤 별빛 숲으로 들어간다.</summary>
        private void MeteorOpened(HabitatController ctrl, SaveData save)
        {
            AudioService.PlaySfx(SoundKeys.CalmHarmony);
            StarGroveRules.Opened(save);
            ctrl.Root.StoreSave();
            ctrl.PlayResult(PlayVerdict.Success, Hud.Text("play.meteor_ok", "별자리 가락: 성공!"), "stone");
            ctrl.SayAt(Hud.Text("event.meteor.open", "별빛이 길을 열어요. 별빛 숲으로 들어가요!"), StoneTop());
            if (ctrl.StarFx != null) ctrl.StarFx.Pillar(); // 빛 기둥 → 별자리 선 → 별빛 화면(시안 라)
            PlayJournal.Write("별똥별", "별빛 숲 입장");
            // 성공 줄과 말풍선을 잠깐 본 뒤 들어간다(바로 화면이 바뀌면 무슨 일인지 모른다).
            meteorEnterAt = ctrl.Elapsed + 2.2f;
        }

        /// <summary>노래하는 돌 그림 위(알림 말풍선 자리).</summary>
        private Vector2 StoneTop()
        {
            return narae != null ? narae.Top : HabitatController.TopOf(stoneRenderer, StonePos, 1.2f);
        }

        /// <summary>무리 알림 말풍선 자리: 무리 가운데 위, 얻은 것 글(떠오름 최대 2칸)보다 위.</summary>
        private Vector2 HerdTop(HabitatController ctrl)
        {
            return HerdCenter(ctrl.Player.transform.position) + new Vector2(0, 2.8f);
        }

        private const float HerdSpacing = 0.9f; // 목동 곁에 모일 때 서로 떨어지는 거리(타일)

        /// <summary>next로 가면 다른 라비에게 더 바짝 붙는지. 이미 가까운 사이라도 멀어지는 걸음은 막지 않는다.</summary>
        private bool HerdCrowds(Actor self, Vector2 next, Vector2 now)
        {
            foreach (var o in herd)
            {
                if (o == self || !o.gameObject.activeSelf) continue;
                float d = Vector2.Distance(o.transform.position, next);
                if (d < HerdSpacing && d < Vector2.Distance(o.transform.position, now)) return true;
            }
            return false;
        }

        /// <summary>보이는 무리 가운데 자리(없으면 목동 자리). 얻은 것 글을 여기 띄운다.</summary>
        private Vector2 HerdCenter(Vector2 fallback)
        {
            Vector2 sum = Vector2.zero;
            int n = 0;
            foreach (var a in herd)
                if (a.gameObject.activeSelf) { sum += (Vector2)a.transform.position; n++; }
            return n > 0 ? sum / n : fallback;
        }

        /// <summary>목동에게서 가장 먼 무리 한 마리가 가까운 덤불에 숨는다. 숨을 덤불이 없으면 그냥 넘어간다.</summary>
        private void TryStraggler(HabitatController ctrl)
        {
            int pick = -1;
            float far = -1;
            Vector2 player = ctrl.Player.transform.position;
            for (int i = 0; i < herd.Count; i++)
            {
                if (!herd[i].gameObject.activeSelf) continue;
                float d = Vector2.Distance(player, herd[i].transform.position);
                if (d > far) { far = d; pick = i; }
            }
            if (pick < 0) return;
            Vector2 from = herd[pick].transform.position;
            if (!ctrl.HideStraggler(Plan.HerdSpecies, from)) return;
            stragglerIndex = pick;
            herd[pick].gameObject.SetActive(false);
            HabitatFx.Poof(ctrl.transform, from + new Vector2(0, 0.4f));
            ctrl.SayAt(Hud.Format("event.herd.straggler", "{0} 한 마리가 뒤처져 덤불에 숨었어요! 좋아하는 악기로 불러내 달래 보세요.", HintText.MonsterName(Plan.HerdSpecies)), from + new Vector2(0, 1.4f));
            PlayJournal.Write("무리", "덤: 한 마리가 덤불에 숨음");
        }

        /// <summary>꾈 수 있는 무리 중 가장 가까운 한 마리까지 거리. 꾈 무리가 없으면 double.MaxValue("악기 꺼내기" 안내 판단용).</summary>
        public double LurableHerdDistance(Vector2 player)
        {
            if (!HerdLurable) return double.MaxValue;
            float d = NearestHerd(player);
            return d == float.MaxValue ? double.MaxValue : d;
        }

        private float NearestHerd(Vector2 player)
        {
            float nearest = float.MaxValue;
            foreach (var a in herd)
                if (a.gameObject.activeSelf) nearest = Mathf.Min(nearest, Vector2.Distance(player, a.transform.position));
            return nearest;
        }

        private void UpdateHerd(HabitatController ctrl, float dt)
        {
            if (herdGone) return;
            if (!herdSpawned)
            {
                if (ctrl.Elapsed < Plan.HerdAt || ctrl.Phase != HabitatPhase.Explore) return;
                SpawnHerd(ctrl);
                return;
            }
            Vector2 player = ctrl.Player.transform.position;
            // 가락을 들은 무리는 잠깐 멈춰 목동 쪽을 본다. 꾀인 뒤에는 목동 곁으로 조금 다가온다.
            herdReaction.Tick(ctrl, herd);
            if (herdPause > 0)
            {
                herdPause -= dt;
                foreach (var a in herd)
                {
                    if (!a.gameObject.activeSelf) continue;
                    Vector2 pos = a.transform.position;
                    bool approach = herdLured && Vector2.Distance(pos, player) > 2f;
                    if (approach)
                    {
                        var next = Vector2.MoveTowards(pos, player, 1.4f * dt);
                        // 막힌 칸으로는 들어가지 않는다(무리도 같은 땅 규칙, 작업 규칙 10번).
                        // 먼저 간 라비와 겹쳐 서지 않는다(한 덩어리로 보인다).
                        if (!ctrl.Blocked(next) && !HerdCrowds(a, next, pos)) a.transform.position = next;
                        else approach = false;
                    }
                    a.Moving = approach;
                    a.WalkFps = 6;
                }
                lastPlayer = player;
                return;
            }
            // 놀라면 두 배 빠르기로 달아난다.
            float speed = herdStartled ? 4.5f : 1.6f;
            herdProgress += speed * dt;
            var path = Plan.HerdPath;
            float nearest = float.MaxValue;
            bool allOut = true;
            for (int i = 0; i < herd.Count; i++)
            {
                // 뒤 괴물은 앞 괴물보다 1.3칸씩 뒤에서 같은 길을 따라 걷는다.
                float along = herdProgress - i * 1.3f;
                var a = herd[i];
                if (i == stragglerIndex) { a.gameObject.SetActive(false); continue; } // 덤불에 숨었다
                if (along < 0)
                {
                    a.gameObject.SetActive(false);
                    allOut = false;
                    continue;
                }
                if (along >= path.Count - 1)
                {
                    a.gameObject.SetActive(false);
                    continue;
                }
                allOut = false;
                a.gameObject.SetActive(true);
                int seg = (int)along;
                float f = along - seg;
                var p0 = path[seg];
                var p1 = path[seg + 1];
                var target = Vector2.Lerp(new Vector2(p0.X + 0.5f, p0.Y + 0.3f), new Vector2(p1.X + 0.5f, p1.Y + 0.3f), f);
                // 꾀인 뒤 곁에 와 있던 괴물은 길로 천천히 돌아간다(순간이동하지 않게).
                Vector2 pos = a.transform.position;
                if (herdLured && Vector2.Distance(pos, target) > 0.3f) target = Vector2.MoveTowards(pos, target, speed * 1.5f * dt);
                if (Mathf.Abs(target.x - pos.x) > 0.001f) a.FacingX = Mathf.Sign(target.x - pos.x);
                a.transform.position = target;
                a.Moving = true;
                a.WalkFps = herdStartled ? 12 : 6; // 걸음 빠르기와 애니메이션 속도를 맞춘다(작업 규칙 10번)
                // 몸 전체가 화면 안(HUD에 안 가린 곳)에 들어왔을 때만 알린다. 발 한 점만 보면 위 끝에 잘린 채 카드가 떴다(사용자 지적).
                if (!herdAnnounced && a.Body != null && a.Body.sprite != null)
                {
                    var size = a.Body.sprite.bounds.size; // 그림 크기(세계 단위). 매 프레임 할당 없음
                    if (ctrl.FullyInView(target, size.x, size.y)) AnnounceHerd(ctrl);
                }
                nearest = Mathf.Min(nearest, Vector2.Distance(player, target));
            }
            if (allOut)
            {
                herdGone = true;
                foreach (var a in herd) a.gameObject.SetActive(false);
                if (herdAnnounced && !herdLured && !herdStartled) // 본 적 없는 무리는 알리지 않는다
                    ctrl.Say(Hud.Text("event.herd.passed", "무리가 서식지를 빠져나갔어요."));
                return;
            }
            bool running = ctrl.Player.Moving && !ctrl.Sneaking && Vector2.Distance(player, lastPlayer) > 0.0001f;
            lastPlayer = player;
            if (herdLured || herdStartled) return;
            if (running && nearest < HabitatEventRules.StartleRange)
            {
                herdStartled = true;
                AudioService.PlaySfx(SoundKeys.MonsterFlee);
                ctrl.SayAt(Hud.Text("event.herd.startled", "발소리에 무리가 놀라 달아났어요. 다음엔 살금살금(Shift) 다가가요."), HerdTop(ctrl));
            }
        }

        /// <summary>무리가 화면에 처음 보였다: 알림 한 줄 + 처음 한 번 튜토리얼 카드(무엇인지, 어떻게 꾀는지).</summary>
        private void AnnounceHerd(HabitatController ctrl)
        {
            herdAnnounced = true;
            ctrl.SayAt(Hud.Format("event.herd.appear", "{0} 무리가 지나가요. 살금살금 다가가 가락으로 하트 네 칸을 채워 봐요", HintText.MonsterName(Plan.HerdSpecies)), HerdTop(ctrl));
            // 받는 곳: TutorialFlow.OnSignal(HerdSeen) → 한 번 카드 "tutorial.once.herd".
            BrambleSong.Guide.Tutorial.Report(TutorialSignal.HerdSeen);
        }

        private void SpawnHerd(HabitatController ctrl)
        {
            herdSpawned = true;
            for (int i = 0; i < Plan.HerdCount; i++)
            {
                var a = Actor.Create(ctrl.transform, "Herd" + i, "monster." + Plan.HerdSpecies, new Vector2(Plan.At.X + 0.5f, Plan.At.Y + 0.3f), "s");
                a.gameObject.SetActive(false);
                herd.Add(a);
            }
            AudioService.PlaySfx(SoundKeys.BushRustle, 0.8f);
            // 나타났다는 알림은 무리가 화면에 보일 때 AnnounceHerd가 한다.
        }

        // ---------- 글자 화면 ----------

        /// <summary>노래하는 돌 위에 부른 토막 순서(키 이름 칸)와 맞힌 수를 그린다. HabitatScreen.OnGUI가 부른다. levelChip: 이번 프레임의 목동 레벨 칸(없으면 빈 칸). avoid: 그린 칸을 적어 알림이 비키게 한다.</summary>
        public void DrawGui(HabitatController ctrl, GameRoot root, float s, Rect levelChip, BubbleAvoidRules avoid)
        {
            if (Plan.Kind == HabitatEventKind.LostOne)
            {
                DrawLostBubble(ctrl, root, s, avoid);
                DrawHomeMarker(ctrl, root, s);
                return;
            }
            if (!StoneLike || !StoneBusy) return;
            // 돌의 가락 칸은 돌 머리 위가 아니라 화면 위 가운데에 크게 둔다(사용자 요청: 아래 말고 위로).
            // 돌 가까이 선 목동의 머리 위 박 가이드·토막 칸을 가리지 않게 화면 맨 위에 붙인다.
            var area = root.View.ScreenRect;
            int n = Plan.Phrase.Length;
            float cell = 36 * s, gap = 6 * s, pad = 6 * s, head = 18 * s;
            bool wrong = StoneWrongIndex >= 0;
            string title = wrong ? Text("event.meteor.hud_wrong", "틀렸어요! 다시 들려줘요", "narae.hud_wrong", "틀렸어요! 나래가 다시 불러요", "event.stone.hud_wrong", "틀렸어요! 돌이 다시 불러 줘요")
                : Stone == StoneState.Echo
                ? Text("event.meteor.hud_echo", "별자리 가락: 따라 불러요", "narae.hud_echo", "나래의 노래: 따라 불러요", "event.stone.hud_echo", "노래하는 돌: 따라 불러요")
                : Text("event.meteor.hud_listen", "별자리 가락: 잘 들어요", "narae.hud_listen", "나래의 노래: 잘 들어요", "event.stone.hud_listen", "노래하는 돌: 잘 들어요");
            var titleStyle = Hud.Style(11, TextAnchor.MiddleCenter, true);
            float cellsW = cell * n + gap * (n - 1);
            float w = Mathf.Max(cellsW, Hud.TextWidth(title, titleStyle) + 8 * s) + pad * 2;
            float h = pad + head + cell + pad;
            // 튜토리얼 안내(위 가운데)가 떠 있으면 그 아래로 비킨다. 안내가 돌 가락 칸을 덮었다(사용자 지적).
            float top = PlayFeedbackRules.TopGuideY(area.y + StoneGuideTopGap * s, BrambleSong.Guide.TutorialDirector.HintBottomGui, 4 * s);
            top = PlayFeedbackRules.BelowTopLeftChip(top, area.center.x - w / 2, levelChip.xMax, levelChip.yMax, 4 * s);
            var box = new Rect(Mathf.Round(area.center.x - w / 2), Mathf.Round(top), w, h);
            avoid.Reserve(box.x, box.y, box.width, box.height); // 알림 말풍선이 가락 칸을 덮지 않게
            Hud.Box(box, 0.8f);
            Hud.Label(new Rect(box.x, box.y + pad - 2 * s, box.width, head), title, titleStyle);
            float x0 = box.x + (box.width - cellsW) / 2;
            var keyStyle = Hud.Style(14, TextAnchor.MiddleCenter, true);
            var keyColor = keyStyle.normal.textColor;
            for (int i = 0; i < n; i++)
            {
                var r = new Rect(x0 + i * (cell + gap), box.y + pad + head, cell, cell);
                // 돌이 부르는 동안은 지금까지 부른 토막만 보여 주고, 따라 부를 때는 모두 보여 주며 맞힌 칸을 밝힌다.
                bool shown = Stone == StoneState.Echo || i <= StoneSinging;
                Color c;
                // 맞힌 칸은 초록, 틀린 칸은 빨강(그 칸에 내가 분 키를 보여 준다), 아직 안 친 칸은 어둡게.
                if (wrong && i == StoneWrongIndex) c = StoneCellWrong;
                else if (Stone == StoneState.Echo) c = i < StoneIndex ? StoneCellGood : StoneCellWaiting;
                else c = i == StoneSinging ? StoneCellSinging : StoneCellWaiting;
                // 다음에 불러야 할 칸은 밝은 테두리로 짚어 준다.
                if (!wrong && Stone == StoneState.Echo && i == StoneIndex) Hud.Fill(new Rect(r.x - 2 * s, r.y - 2 * s, r.width + 4 * s, r.height + 4 * s), UiSkin.Accent);
                Hud.Fill(r, c);
                // 밝은 칸(금빛·초록·빨강) 위에는 어두운 글씨, 어두운 칸 위에는 흰 글씨(노란 바탕 흰 글씨가 안 보인다는 지적).
                keyStyle.normal.textColor = c.grayscale > 0.45f ? StoneKeyDark : UiSkin.TextOnDark; // 종이 바탕 기본 글씨는 어두워서 어두운 칸에서는 안 보인다
                if (wrong && i == StoneWrongIndex) Hud.Label(r, PhraseKeyLabel(StoneWrongKind), keyStyle);
                else if (shown) Hud.Label(r, PhraseKeyLabel(Plan.Phrase[i]), keyStyle);
            }
            keyStyle.normal.textColor = keyColor; // 같은 스타일을 다른 곳도 쓰니 되돌린다
        }

        /// <summary>돌 가락 칸 위 끝과 화면 위의 간격(설계 픽셀). 왼쪽 위 서식지 이름 칸과 같은 높이에서 시작한다.</summary>
        public const float StoneGuideTopGap = 8f;
        // 따라 부르기 칸 색(돌 가락 칸과 합주 칸이 같이 쓴다): 맞힘·틀림·지금 부르는 칸·아직.
        internal static readonly Color StoneCellGood = new Color(0.48f, 0.82f, 0.5f), StoneCellWrong = new Color(0.86f, 0.36f, 0.32f),
            StoneCellSinging = new Color(0.95f, 0.85f, 0.5f), StoneCellWaiting = new Color(0.3f, 0.29f, 0.32f);
        // 밝은 칸 위 키 글씨 색(진한 밤색). 흰 글씨는 금빛·초록 칸에서 대비가 낮아 안 보였다.
        internal static readonly Color StoneKeyDark = new Color(0.16f, 0.12f, 0.1f);

        /// <summary>길 잃은 괴물이 울 때 머리 위 말풍선에 우는 가락의 키를 잠깐 띄운다(소리를 못 들어도 알 수 있게).</summary>
        private void DrawLostBubble(HabitatController ctrl, GameRoot root, float s, BubbleAvoidRules avoid)
        {
            if (Lost != LostState.Waiting || ctrl.Elapsed - LostCriedAt > 2f) return;
            var p = root.View.WorldToGui(lostActor.transform.position + new Vector3(0, 1.5f, 0));
            float cell = 24 * s;
            var box = new Rect(p.x - cell / 2 - 4 * s, p.y - cell - 8 * s, cell + 8 * s, cell + 8 * s);
            avoid.Reserve(box.x, box.y, box.width, box.height);
            Hud.Box(box, 0.75f);
            var r = new Rect(box.x + 4 * s, box.y + 4 * s, cell, cell);
            Hud.Fill(r, new Color(0.95f, 0.85f, 0.5f));
            // 금빛 칸 위에는 어두운 글씨(흰 글씨는 안 보인다).
            var st = Hud.Style(11, TextAnchor.MiddleCenter, true);
            var tc = st.normal.textColor;
            st.normal.textColor = StoneKeyDark;
            Hud.Label(r, PhraseKeyLabel(Plan.LostCall), st);
            st.normal.textColor = tc;
        }

        /// <summary>
        /// 데려다주는 동안 둥지 덤불 위에 "둥지" 표시를 늘 띄운다. 덤불이 화면 밖이면 화면 가장자리에 두고 그쪽을 화살표로 가리킨다.
        /// 왜: "둥지 덤불은 오른쪽 쪽이에요" 말풍선이 몇 초 만에 사라져 어딘지 못 봤다(사용자 지적).
        /// </summary>
        private void DrawHomeMarker(HabitatController ctrl, GameRoot root, float s)
        {
            if (Lost != LostState.Following || ctrl.Phase != HabitatPhase.Explore) return;
            var area = root.View.ScreenRect;
            var target = root.View.WorldToGui(new Vector3(lostHome.x, lostHome.y + 1.4f, 0));
            string label = Hud.Text("event.lost.home_mark", "둥지");
            var st = Hud.Style(11, TextAnchor.MiddleCenter, true);
            float bw = Hud.TextWidth(label, st) + 14 * s, bh = 18 * s, arrow = 6 * s;
            float m = 8 * s;
            float x, y;
            bool inside = EdgeArrowRules.Place(target.x, target.y, area.x + m + bw / 2 + arrow, area.y + m + bh / 2 + arrow,
                area.xMax - m - bw / 2 - arrow, area.yMax - 36 * s - bh / 2 - arrow, out x, out y);
            // 화면 안이면 덤불 위에서 살짝 오르내리고 화살표는 아래(덤불)를, 밖이면 둥지 쪽을 가리킨다.
            var dir = inside ? EdgeDir.Down : EdgeArrowRules.Direction(target.x - area.center.x, target.y - area.center.y);
            if (inside) y -= bh / 2 + arrow + Mathf.Abs(Mathf.Sin(ctrl.Elapsed * 3f)) * 3 * s;
            var r = new Rect(Mathf.Round(x - bw / 2), Mathf.Round(y - bh / 2), bw, bh);
            Hud.PlainBox(r, 0.85f);
            UiSkin.Fill(new Rect(r.x, r.y, r.width, 2 * s), UiSkin.Good);
            Hud.Label(r, label, st);
            // 화살표: 칸 바깥 한쪽에 작은 삼각형(줄을 쌓아 그린다, 새 메모리 할당 없음).
            for (int i = 0; i < 4; i++)
            {
                float len = (4 - i) * 2 * s, t = i * 1.5f * s;
                Rect line;
                if (dir == EdgeDir.Down) line = new Rect(r.center.x - len / 2, r.yMax + t, len, 1.5f * s);
                else if (dir == EdgeDir.Up) line = new Rect(r.center.x - len / 2, r.y - t - 1.5f * s, len, 1.5f * s);
                else if (dir == EdgeDir.Right) line = new Rect(r.xMax + t, r.center.y - len / 2, 1.5f * s, len);
                else line = new Rect(r.x - t - 1.5f * s, r.center.y - len / 2, 1.5f * s, len);
                UiSkin.Fill(line, UiSkin.Good);
            }
        }

        /// <summary>서식지에서 가락을 부는 키 이름(기본 1 2 3 4). 테이밍·공연의 D F J K와 다르다: 연주하다 어느 쪽으로든 걸어 나갈 수 있게.</summary>
        public static string PhraseKeyLabel(PhraseKind k)
        {
            return BrambleSong.Controls.GameInput.KeyLabel(BrambleSong.Controls.GameInput.Play[(int)k]);
        }
    }
}
