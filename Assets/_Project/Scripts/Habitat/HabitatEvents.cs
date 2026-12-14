// 역할: 서식지의 우연한 사건을 화면에 놓고 돌린다. 노래하는 돌(가락 듣고 따라 부르기)과 지나가는 괴물 무리(살금살금 지켜보기).
// 붙이는 곳: 없음. HabitatController가 Begin에서 만들고(평범한 클래스) 매 프레임 Update를 부른다.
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
        public const float ListenRange = 2.2f;
        public const float CancelRange = 4.7f;
        /// <summary>돌이 음 하나를 들려주는 간격(초). 따라 부르기 쉽게 느긋하게.</summary>
        public const float NoteGap = 0.55f;

        public enum StoneState { Idle = 0, Singing = 1, Echo = 2, Done = 3, Silent = 4 }

        public HabitatEventPlan Plan { get; private set; }
        public StoneState Stone { get; private set; }
        /// <summary>돌이 지금 들려주는 음(노래 중) 또는 플레이어가 맞힌 음 수(따라 부르기 중).</summary>
        public int StoneIndex { get; private set; }
        /// <summary>마지막으로 빛난 음(0~3)과 시각. 글자 화면이 그 칸을 밝힌다.</summary>
        public int LitNote { get; private set; } = -1;
        public float LitAt { get; private set; } = -10;
        public Vector2 StonePos { get; private set; }
        /// <summary>돌 앞에 서서 듣거나 따라 부르는 중(이동을 멈춘다).</summary>
        public bool Busy { get { return Stone == StoneState.Singing || Stone == StoneState.Echo; } }

        private SpriteRenderer stoneRenderer;
        private Sprite stoneIdle, stoneGlow;
        private float timer;

        // 무리
        private readonly List<Actor> herd = new List<Actor>();
        private float herdProgress; // 길 위에서 앞 괴물이 간 거리(칸)
        private bool herdSpawned, herdGone, herdStartled, herdWatched;
        private float watchTime;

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
                // 땅에 박힌 돌이라 지나갈 수 없다(보이는 모양에 맞춤).
                layout.BlockCell(plan.At.X, plan.At.Y);
            }
            return ev;
        }

        public bool NearStone(Vector2 player)
        {
            return Plan.Kind == HabitatEventKind.SingingStone && Stone == StoneState.Idle && Vector2.Distance(player, StonePos) < ListenRange;
        }

        public void StartListening(HabitatController ctrl)
        {
            Stone = StoneState.Singing;
            StoneIndex = 0;
            timer = 0.6f; // 첫 음 전에 잠깐 쉰다
            ctrl.Player.Moving = false;
            ctrl.Player.HoldAction("act.flute");
            ctrl.Say(Hud.Text("event.stone.listen", "돌이 노래해요. 잘 듣고 리듬 키로 똑같이 따라 불러 보세요."));
        }

        /// <summary>매 프레임. 노래하는 돌, 지나가는 무리를 돌린다.</summary>
        public void Update(HabitatController ctrl, SaveData save, IRandom random, float dt)
        {
            if (Plan.Kind == HabitatEventKind.SingingStone) UpdateStone(ctrl, save, random, dt);
            else UpdateHerd(ctrl, save, dt);
        }

        // ---------- 노래하는 돌 ----------

        private void UpdateStone(HabitatController ctrl, SaveData save, IRandom random, float dt)
        {
            var want = Busy || Stone == StoneState.Done ? stoneGlow : stoneIdle;
            if (stoneRenderer.sprite != want) stoneRenderer.sprite = want;
            if (!Busy) return;
            if (PlayInput.Back || Vector2.Distance(ctrl.Player.transform.position, StonePos) > CancelRange)
            {
                // 다시 들을 수 있다(벌 없음).
                Stone = StoneState.Idle;
                ctrl.Player.StopAction();
                return;
            }
            if (Stone == StoneState.Singing)
            {
                timer -= dt;
                if (timer > 0) return;
                if (StoneIndex >= Plan.Phrase.Length)
                {
                    Stone = StoneState.Echo;
                    StoneIndex = 0;
                    ctrl.Say(Hud.Format("event.stone.your_turn", "이제 따라 불러요! ({0})", PlayInput.KeyName("Rhythm")));
                    return;
                }
                Sing(Plan.Phrase[StoneIndex], ctrl.Elapsed);
                StoneIndex++;
                timer = NoteGap;
                return;
            }
            // 따라 부르기
            int k = PlayInput.RhythmPressed;
            if (k < 0) return;
            Sing(k, ctrl.Elapsed);
            if (!HabitatEventRules.EchoMatches(Plan.Phrase, StoneIndex, k))
            {
                // 틀리면 돌이 조용해진다. 그 방문에서는 끝(실패해도 다른 벌은 없다).
                Stone = StoneState.Silent;
                ctrl.Player.StopAction();
                AudioService.PlaySfx(SoundKeys.CalmMiss);
                ctrl.Say(Hud.Text("event.stone.fail", "가락이 어긋나자 돌이 조용해졌어요."));
                return;
            }
            StoneIndex++;
            if (StoneIndex < Plan.Phrase.Length) return;
            Stone = StoneState.Done;
            ctrl.Player.StopAction();
            AudioService.PlaySfx(SoundKeys.CalmHarmony);
            var r = HabitatEventRules.StoneReward(save, ctrl.Habitat.Id, Plan.Phrase.Length, random);
            ctrl.Say(Hud.Text("event.stone.done", "돌이 기쁘게 울려요! 돌 틈에서 무언가 굴러 나왔어요."));
            ctrl.NoteEventReward(r);
        }

        private void Sing(int note, float now)
        {
            // 하프 소리로(돌이 울리는 맑은 소리). 종 Id는 소리 높이 표에 있는 아무 괴물이나 같은 것으로.
            CalmSound.Current.PlayNote(Instrument.Harp, "mouse", Mood.Curious, note, 1);
            LitNote = note;
            LitAt = now;
        }

        // ---------- 지나가는 무리 ----------

        private void UpdateHerd(HabitatController ctrl, SaveData save, float dt)
        {
            if (herdGone) return;
            if (!herdSpawned)
            {
                if (ctrl.Elapsed < Plan.HerdAt || ctrl.Phase != HabitatPhase.Explore) return;
                SpawnHerd(ctrl);
                return;
            }
            // 놀라면 두 배 빠르기로 달아난다.
            float speed = herdStartled ? 4.5f : 1.6f;
            herdProgress += speed * dt;
            var path = Plan.HerdPath;
            Vector2 player = ctrl.Player.transform.position;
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
                var pos = Vector2.Lerp(new Vector2(p0.X + 0.5f, p0.Y + 0.3f), new Vector2(p1.X + 0.5f, p1.Y + 0.3f), f);
                if (Mathf.Abs(p1.X - p0.X) > 0) a.FacingX = Mathf.Sign(p1.X - p0.X);
                a.transform.position = pos;
                a.Moving = true;
                a.WalkFps = herdStartled ? 12 : 6; // 걸음 빠르기와 애니메이션 속도를 맞춘다(작업 규칙 10번)
                nearest = Mathf.Min(nearest, Vector2.Distance(player, pos));
            }
            if (allOut)
            {
                herdGone = true;
                foreach (var a in herd) a.gameObject.SetActive(false);
                if (!herdWatched && !herdStartled)
                    ctrl.Say(Hud.Text("event.herd.passed", "무리가 서식지를 빠져나갔어요."));
                return;
            }
            if (herdWatched || herdStartled) return;
            bool running = ctrl.Player.Moving && !ctrl.Sneaking;
            if (running && nearest < HabitatEventRules.StartleRange)
            {
                herdStartled = true;
                AudioService.PlaySfx(SoundKeys.MonsterFlee);
                ctrl.Say(Hud.Text("event.herd.startled", "발소리에 무리가 놀라 달아났어요. 다음엔 살금살금(Shift) 다가가요."));
                return;
            }
            if (nearest < HabitatEventRules.WatchRange)
            {
                watchTime += dt;
                if (watchTime >= HabitatEventRules.WatchSeconds)
                {
                    herdWatched = true;
                    AudioService.PlaySfx(SoundKeys.Clue);
                    var r = HabitatEventRules.HerdReward(save, Plan.HerdSpecies);
                    var spec = MonsterCatalog.Get(Plan.HerdSpecies);
                    if (r.LearnedInstrument && spec != null)
                        ctrl.Say(Hud.Format("event.herd.learned", "가까이서 지켜보니 {0} 무리는 {1} 소리에 귀를 기울여요. 도감에 적었어요.", HintText.MonsterName(spec.Id), HintText.InstrumentName(spec.LikedInstrument)));
                    else
                        ctrl.Say(Hud.Text("event.herd.watched", "무리를 가까이서 지켜봤어요. 떨어진 털 뭉치를 팔 수 있겠어요."));
                    ctrl.NoteEventReward(r);
                }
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
            ctrl.Say(Hud.Format("event.herd.appear", "{0} 무리가 서식지를 가로질러 가요. 살금살금 다가가 지켜볼까요?", HintText.MonsterName(Plan.HerdSpecies)));
        }

        // ---------- 글자 화면 ----------

        /// <summary>노래하는 돌 위에 음 칸 4개(도 레 미 솔 + 키 이름)와 진행을 그린다. HabitatScreen.OnGUI가 부른다.</summary>
        public void DrawGui(HabitatController ctrl, GameRoot root, float s)
        {
            if (Plan.Kind != HabitatEventKind.SingingStone || !Busy) return;
            var p = root.View.WorldToGui(new Vector3(StonePos.x, StonePos.y + 2.1f, 0));
            float cell = 26 * s, gap = 4 * s;
            float w = cell * 4 + gap * 3;
            var box = new Rect(p.x - w / 2 - 6 * s, p.y - cell - 28 * s, w + 12 * s, cell + 34 * s);
            Hud.Box(box, 0.75f);
            for (int i = 0; i < 4; i++)
            {
                var r = new Rect(box.x + 6 * s + i * (cell + gap), box.y + 6 * s, cell, cell);
                bool lit = LitNote == i && ctrl.Elapsed - LitAt < 0.35f;
                Hud.Fill(r, lit ? new Color(0.62f, 0.86f, 0.78f) : new Color(0.25f, 0.24f, 0.26f));
                GUI.Label(r, BrambleSong.Controls.GameInput.KeyLabel(BrambleSong.Controls.GameInput.Rhythm[i]), Hud.Style(11, TextAnchor.MiddleCenter, true));
            }
            // 진행: 들려주는 중이면 들은 음 수, 따라 부르는 중이면 맞힌 음 수를 점으로.
            float dy = box.y + cell + 12 * s;
            for (int i = 0; i < Plan.Phrase.Length; i++)
            {
                bool done = i < StoneIndex;
                var c = Stone == StoneState.Echo ? (done ? new Color(0.62f, 0.86f, 0.78f) : new Color(0.5f, 0.5f, 0.5f)) : (done ? new Color(0.95f, 0.85f, 0.5f) : new Color(0.5f, 0.5f, 0.5f));
                Hud.Fill(new Rect(box.center.x - Plan.Phrase.Length * 5 * s + i * 10 * s, dy, 6 * s, 6 * s), c);
            }
        }
    }
}
