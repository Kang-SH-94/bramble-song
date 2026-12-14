// 역할: 서식지의 우연한 사건을 화면에 놓고 돌린다. 노래하는 돌(돌이 부르는 가락 토막을 따라 불기)과
//       지나가는 괴물 무리(가락 토막으로 꾀어 다가오게 하기).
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

        public enum StoneState { Idle = 0, Singing = 1, Echo = 2, Done = 3, Silent = 4 }

        public HabitatEventPlan Plan { get; private set; }
        public StoneState Stone { get; private set; }
        /// <summary>따라 부르기 중 맞힌 토막 수.</summary>
        public int StoneIndex { get; private set; }
        /// <summary>돌이 지금 부르는 토막 번호(노래 중), 없으면 -1.</summary>
        public int StoneSinging { get; private set; } = -1;
        public Vector2 StonePos { get; private set; }
        /// <summary>돌 앞에서 듣거나 따라 부르는 중.</summary>
        public bool StoneBusy { get { return Stone == StoneState.Singing || Stone == StoneState.Echo; } }
        /// <summary>무리가 보이고 아직 꾀지 않았는지(연주 키 안내를 띄울 때).</summary>
        public bool HerdLurable { get { return herdSpawned && !herdGone && !herdLured && !herdStartled; } }
        public int HerdCharm { get; private set; }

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
        private float herdPause; // 가락을 듣고 멈춰 서서 바라보는 남은 시간
        private Vector2 lastPlayer;

        public static HabitatEvents Create(Transform parent, HabitatEventPlan plan, HabitatLayout layout)
        {
            if (plan == null) return null;
            var ev = new HabitatEvents { Plan = plan };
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
            return Plan.Kind == HabitatEventKind.SingingStone && Stone == StoneState.Idle && Vector2.Distance(player, StonePos) < ListenRange;
        }

        /// <summary>돌이 가락을 부르기 시작한다(목동은 연주 자세로 듣는다). 토막마다 2박 간격.</summary>
        public void StartStone(HabitatController ctrl)
        {
            Stone = StoneState.Singing;
            StoneIndex = 0;
            stoneStart = ctrl.Elapsed;
            for (int i = 0; i < Plan.Phrase.Length; i++)
            {
                // 첫 토막은 1박 쉬고. Voice는 남은 초를 돌려주니 그대로 게임 시간으로 옮겨 적는다.
                double wait = ctrl.Sound.Voice(Plan.Phrase[i], 2 + i * HabitatPhraseBook.PhraseBeats);
                stoneAt[i] = ctrl.Elapsed + (float)wait;
            }
            stoneTimer = stoneAt[Plan.Phrase.Length - 1] - ctrl.Elapsed + (float)(HabitatPhraseBook.PhraseBeats * HabitatPhraseBook.SecondsPerBeat);
            ctrl.Say(Hud.Text("event.stone.listen", "돌이 노래해요. 잘 듣고 같은 가락을 순서대로 불러 보세요."));
        }

        /// <summary>매 프레임. 노래하는 돌, 지나가는 무리를 돌린다.</summary>
        public void Update(HabitatController ctrl, SaveData save, float dt)
        {
            if (Plan.Kind == HabitatEventKind.SingingStone) UpdateStone(ctrl, dt);
            else UpdateHerd(ctrl, dt);
        }

        // ---------- 노래하는 돌 ----------

        private void UpdateStone(HabitatController ctrl, float dt)
        {
            var want = StoneBusy || Stone == StoneState.Done ? stoneGlow : stoneIdle;
            if (stoneRenderer.sprite != want) stoneRenderer.sprite = want;
            if (!StoneBusy) return;
            if (!ctrl.Sound.Raised || Vector2.Distance(ctrl.Player.transform.position, StonePos) > CancelRange)
            {
                // 악기를 넣거나 멀어지면 다시 들을 수 있다(벌 없음).
                Stone = StoneState.Idle;
                StoneSinging = -1;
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
            StoneIndex = 0;
            ctrl.Say(Hud.Text("event.stone.your_turn", "이제 따라 불러요!"));
        }

        /// <summary>목동이 토막을 불었을 때. 돌·무리가 받아들였으면 true(덤불 등 다른 대상에는 안 보낸다).</summary>
        public bool OnPhrase(HabitatController ctrl, SaveData save, IRandom random, PhraseKind kind)
        {
            if (Plan.Kind == HabitatEventKind.SingingStone) return StonePhrase(ctrl, save, random, kind);
            return HerdPhrase(ctrl, save, kind);
        }

        private bool StonePhrase(HabitatController ctrl, SaveData save, IRandom random, PhraseKind kind)
        {
            if (Stone == StoneState.Singing) return true; // 듣는 중에는 덤불에도 안 보낸다(겹쳐 울리지 않게)
            if (Stone != StoneState.Echo) return false;
            if (!HabitatEventRules.EchoMatches(Plan.Phrase, StoneIndex, kind))
            {
                stoneMisses++;
                AudioService.PlaySfx(SoundKeys.CalmMiss, 0.5f);
                if (stoneMisses >= HabitatEventRules.StoneTries)
                {
                    Stone = StoneState.Silent;
                    ctrl.Say(Hud.Text("event.stone.fail", "가락이 어긋나자 돌이 조용해졌어요."));
                    return true;
                }
                // 틀리면 돌이 처음부터 다시 불러 준다(쉬운 쪽: 평화로운 분위기).
                ctrl.Say(Hud.Text("event.stone.again", "조금 달라요. 돌이 한 번 더 불러 줘요."));
                StartStone(ctrl);
                return true;
            }
            StoneIndex++;
            if (StoneIndex < Plan.Phrase.Length) return true;
            Stone = StoneState.Done;
            AudioService.PlaySfx(SoundKeys.CalmHarmony);
            var r = HabitatEventRules.StoneReward(save, ctrl.Habitat.Id, Plan.Phrase.Length, random);
            ctrl.Say(Hud.Text("event.stone.done", "돌이 기쁘게 울려요! 돌 틈에서 무언가 굴러 나왔어요."));
            ctrl.NoteEventReward(r);
            ctrl.HearSong(HabitatEventKind.SingingStone);
            return true;
        }

        // ---------- 지나가는 무리 ----------

        private bool HerdPhrase(HabitatController ctrl, SaveData save, PhraseKind kind)
        {
            if (!HerdLurable) return false;
            Vector2 player = ctrl.Player.transform.position;
            if (NearestHerd(player) > HabitatEventRules.LureRange) return false;
            HerdCharm += HabitatEventRules.LureGain(Plan, kind);
            herdPause = 2.5f; // 멈춰 서서 귀를 기울인다
            foreach (var a in herd)
                if (a.gameObject.activeSelf) a.FacingX = Mathf.Sign(player.x - a.transform.position.x);
            if (HerdCharm < HabitatEventRules.LureNeeded)
            {
                if (kind == Plan.HerdFavorite) ctrl.Say(Hud.Text("event.herd.likes", "무리가 이 가락을 좋아해요! 귀를 쫑긋 세워요."));
                return true;
            }
            herdLured = true;
            herdPause = 4f;
            AudioService.PlaySfx(SoundKeys.Clue);
            var r = HabitatEventRules.HerdReward(save, Plan.HerdSpecies);
            var spec = MonsterCatalog.Get(Plan.HerdSpecies);
            if (r.LearnedInstrument && spec != null)
                ctrl.Say(Hud.Format("event.herd.learned", "{0} 무리가 다가와 가락에 맞춰 몸을 흔들어요. {1} 소리를 좋아하는 것 같아요. 도감에 적었어요.", HintText.MonsterName(spec.Id), HintText.InstrumentName(spec.LikedInstrument)));
            else
                ctrl.Say(Hud.Text("event.herd.lured", "무리가 다가와 가락에 맞춰 몸을 흔들어요. 떨어진 털 뭉치를 팔 수 있겠어요."));
            ctrl.NoteEventReward(r);
            ctrl.HearSong(HabitatEventKind.PassingHerd);
            return true;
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
                        if (!ctrl.Blocked(next)) a.transform.position = next;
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
                nearest = Mathf.Min(nearest, Vector2.Distance(player, target));
            }
            if (allOut)
            {
                herdGone = true;
                foreach (var a in herd) a.gameObject.SetActive(false);
                if (!herdLured && !herdStartled)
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
                ctrl.Say(Hud.Text("event.herd.startled", "발소리에 무리가 놀라 달아났어요. 다음엔 살금살금(Shift) 다가가요."));
            }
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
            ctrl.Say(Hud.Format("event.herd.appear", "{0} 무리가 서식지를 가로질러 가요. 살금살금 다가가 가락으로 꾀어 볼까요?", HintText.MonsterName(Plan.HerdSpecies)));
        }

        // ---------- 글자 화면 ----------

        /// <summary>노래하는 돌 위에 부른 토막 순서(키 이름 칸)와 맞힌 수를 그린다. HabitatScreen.OnGUI가 부른다.</summary>
        public void DrawGui(HabitatController ctrl, GameRoot root, float s)
        {
            if (Plan.Kind != HabitatEventKind.SingingStone || !StoneBusy) return;
            var p = root.View.WorldToGui(new Vector3(StonePos.x, StonePos.y + 2.3f, 0));
            int n = Plan.Phrase.Length;
            float cell = 26 * s, gap = 4 * s;
            float w = cell * n + gap * (n - 1);
            var box = new Rect(p.x - w / 2 - 6 * s, p.y - cell - 12 * s, w + 12 * s, cell + 12 * s);
            Hud.Box(box, 0.75f);
            for (int i = 0; i < n; i++)
            {
                var r = new Rect(box.x + 6 * s + i * (cell + gap), box.y + 6 * s, cell, cell);
                // 돌이 부르는 동안은 지금까지 부른 토막만 보여 주고, 따라 부를 때는 모두 보여 주며 맞힌 칸을 밝힌다.
                bool shown = Stone == StoneState.Echo || i <= StoneSinging;
                Color c;
                if (Stone == StoneState.Echo) c = i < StoneIndex ? new Color(0.62f, 0.86f, 0.78f) : new Color(0.3f, 0.29f, 0.32f);
                else c = i == StoneSinging ? new Color(0.95f, 0.85f, 0.5f) : new Color(0.3f, 0.29f, 0.32f);
                Hud.Fill(r, c);
                if (shown) GUI.Label(r, PhraseKeyLabel(Plan.Phrase[i]), Hud.Style(11, TextAnchor.MiddleCenter, true));
            }
        }

        public static string PhraseKeyLabel(PhraseKind k)
        {
            return BrambleSong.Controls.GameInput.KeyLabel(BrambleSong.Controls.GameInput.Rhythm[(int)k]);
        }
    }
}
