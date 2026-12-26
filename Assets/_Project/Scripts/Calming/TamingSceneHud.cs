// 역할: 테이밍창 새 화면의 풍경 쪽을 그린다. 서식지 그림 한가운데 큰 라비가 서고, 부를 때 움직인 몸 자리가 빛나고,
//       편안함이 오를수록 차갑던 풍경에 꽃과 햇빛이 라비 둘레부터 번진다. 맞히면 땅에 물결이 일고, 한 마디를 다 맞히면 꽃 물결이 퍼진다.
// 붙이는 곳: 없음 (보통 C# 클래스). CalmHud가 하나 들고 DrawBack(다른 HUD보다 먼저)과 Panel.Draw를 부르고, 테이밍이 끝나면 Close를 부른다.
//       TamingSceneRules.Enabled를 끄면 CalmHud가 예전 "나무 라디오 장"(CalmCabinet)으로 그린다.
// 성능: 그리기는 Repaint 때만, 날리는 조각은 정한 수만 돌려 쓴다(RhythmBits). 큰 그림은 창이 닫히면 모두 내린다.
using BrambleSong.Logic;
using BrambleSong.Settings;
using UnityEngine;

namespace BrambleSong
{
    public sealed class TamingSceneHud
    {
        private static readonly string[] BitPaths =
        {
            "RhythmFx/f_pink", "RhythmFx/f_gold", "RhythmFx/f_white", "RhythmFx/petal", "RhythmFx/f_blue", "RhythmFx/star4", "RhythmFx/leaf",
        };
        public const int BitPink = 0, BitGold = 1, BitWhite = 2, BitPetal = 3, BitBlue = 4, BitStar = 5, BitLeaf = 6;
        private const float HitSeconds = 0.7f, WaveSeconds = 1.5f;
        private const int WaveFlowers = 22;
        private static readonly Color Sun = new Color32(255, 232, 170, 255), Mist = new Color32(150, 185, 210, 255), Firefly = new Color32(255, 240, 160, 255), Rain = new Color32(190, 215, 255, 255);

        public readonly TamingArt Art = new TamingArt();
        public readonly TamingPanelHud Panel;
        public readonly RhythmBits Bits = new RhythmBits();
        public readonly Texture2D[] BitPictures = new Texture2D[BitPaths.Length];

        // 최근 맞힘 물결(정한 칸만 돌려 쓴다)
        private readonly float[] hitAt = new float[6];
        private readonly Color[] hitColor = new Color[6];
        private int hitNext;
        private float waveAt = -10;

        private CalmSession session;
        private bool open;
        private BossDuelState boss;
        private float labiX; // 라비가 선 자리(화면 픽셀)
        private float lastTime, seenJudgeAt;
        private double seenCleanAt, seenMotifAt;

        /// <summary>천천히 따라오는 편안함·경계(0~1). 풍경과 게이지가 함께 쓴다.</summary>
        public float Calm { get; private set; }
        public float Alert { get; private set; }
        /// <summary>지금 이 창을 쓰는 화면. 닫혀 있으면 null.</summary>
        public ICalmView Owner { get; private set; }
        public RhythmSkin Skin { get; private set; }
        public float U { get; private set; }
        public float Cx { get; private set; }
        public float Top { get; private set; }

        public TamingSceneHud() { Panel = new TamingPanelHud(this); }

        /// <summary>몸짓 색: 앞 넷은 공연창 길 색과 같고, 6·8키의 나머지 넷은 예전 색 그대로.</summary>
        public static Color KindColor(int kind) { return kind < RhythmSkin.LaneColors.Length ? RhythmSkin.LaneColors[kind] : CalmCabinet.LaneColors[kind]; }

        /// <summary>뒤에 깔 풍경. 서식지에서는 만난 곳, 테이밍 테스트에서는 그 라비가 사는 곳.</summary>
        public static TamingScene SceneFor(ICalmView c)
        {
            var place = c as ICalmPlace;
            return place != null ? place.CalmScene : TamingSceneRules.SceneOf(c.CalmSpec.Id);
        }

        public static Color Fade(Color c, float a) { c.a = Mathf.Clamp01(a); return c; }

        /// <summary>테이밍이 끝났다: 큰 그림을 모두 내린다(탐험으로 돌아가면 쓰지 않는 메모리). 닫힌 채 불러도 된다.</summary>
        public void Close()
        {
            if (!open) return;
            open = false;
            Owner = null;
            session = null;
            Art.Release();
            Bits.Clear();
            for (int i = 0; i < BitPictures.Length; i++) BitPictures[i] = null;
            PictureCache.ReleaseAll();
        }

        /// <summary>풍경과 라비. 화면을 가득 덮으므로 다른 HUD보다 먼저 부른다.</summary>
        public void DrawBack(ICalmView c, Rect view, float s)
        {
            U = view.height / TamingSceneRules.DesignHeight;
            Cx = Mathf.Round(view.center.x);
            Top = view.y;
            var root = GameRoot.Instance;
            Skin = RhythmSkin.Of(root != null ? RhythmFrameRules.Worn(root.Save) : RhythmFrameRules.Default);
            var ses = c.Session;
            if (!open || ses != session || !ReferenceEquals(Owner, c)) Begin(c);
            if (Event.current.type != EventType.Repaint) return;
            bool fx = GameSettings.ShowConcertFx;
            var scene = SceneFor(c);
            for (int i = 0; i < BitPictures.Length; i++) BitPictures[i] = PictureCache.Get(BitPaths[i]);
            Step(c, view, fx);
            DrawScenery(view, scene, c.Elapsed, fx);
            // 우두머리전: 우두머리가 왼쪽으로 비켜서고, 오른쪽에 동료와 목동이 마주 선다(BossSceneRules).
            boss = BossSceneRules.Enabled ? BossOf(c) : null;
            labiX = boss != null ? Cx + BossSceneRules.BossX * U : Cx;
            DrawWaves(c.Elapsed, fx);
            DrawLabi(c, s);
            if (boss != null)
            {
                float foot = Top + TamingSceneRules.FootY * U;
                bool hit = c.LastJudgement == Judgement.Perfect || c.LastJudgement == Judgement.Good;
                var bossView = (IBossView)c; // boss가 있으면 늘 이 창구가 있다(BossOf)
                var run = c.Session;
                // 동료보다 반 걸음 뒤라 목동을 먼저 그린다. 판이 시작되면 끝까지 박에 맞춰 연주하고, 그 전에는 악기를 들고 기다린다.
                bool playing = run != null && !run.IsCountingDown(c.CalmNow);
                float beat = playing ? (float)((c.CalmNow - run.StartTime) / run.SecondsPerBeat) : 0f;
                BossSceneCast.DrawShepherd(bossView, Cx + BossSceneRules.ShepherdX * U, foot - BossSceneRules.ShepherdFootUp * U, U, playing, beat);
                BossSceneCast.DrawCompanion(bossView, Cx + BossSceneRules.CompanionX * U, foot, U, new Vector2(labiX, foot - 210 * U), c.CalmNow, hit ? c.Elapsed - c.LastJudgeAt : 99);
            }
            Bits.Draw(new Vector2(view.x, view.y), U, BitPictures);
            CoverOutside(view);
        }

        private void Begin(ICalmView c)
        {
            bool fresh = !open;
            open = true;
            Owner = c;
            session = c.Session;
            lastTime = c.Elapsed;
            seenJudgeAt = c.LastJudgeAt; // 지난 판의 판정으로 꽃이 터지지 않게
            seenCleanAt = session != null ? session.LastPhraseCleanAt : -99;
            seenMotifAt = session != null ? session.LastMotifAt : -99;
            for (int i = 0; i < hitAt.Length; i++) hitAt[i] = -10;
            waveAt = -10;
            Bits.Clear();
            if (!fresh) return;
            Calm = session != null ? (float)(session.Calm / 100) : 0;
            Alert = session != null ? (float)(session.Alert.Value / AlertGauge.Max) : 0;
        }

        // ---------- 시간에 따라 바뀌는 것 ----------

        private void Step(ICalmView c, Rect view, bool fx)
        {
            float t = c.Elapsed, dt = Mathf.Clamp(t - lastTime, 0f, 0.05f), half = view.width / 2 / U;
            lastTime = t;
            var ses = c.Session;
            float calm = ses != null ? (float)(ses.Calm / 100) : 0, alert = ses != null ? (float)(ses.Alert.Value / AlertGauge.Max) : 0;
            Calm += (calm - Calm) * (1 - Mathf.Exp(-dt * 2.6f));
            Alert += (alert - Alert) * (1 - Mathf.Exp(-dt * 5f));
            if (ses != null)
            {
                if (c.LastJudgeAt != seenJudgeAt)
                {
                    seenJudgeAt = c.LastJudgeAt;
                    if ((c.LastJudgement == Judgement.Perfect || c.LastJudgement == Judgement.Good) && c.LastLane >= 0)
                    {
                        hitAt[hitNext] = t;
                        hitColor[hitNext] = KindColor(c.LastLane);
                        hitNext = (hitNext + 1) % hitAt.Length;
                        Panel.NoteHit(c, t, fx);
                    }
                }
                bool clean = ses.LastPhraseCleanAt != seenCleanAt, motif = ses.LastMotifAt != seenMotifAt;
                seenCleanAt = ses.LastPhraseCleanAt;
                seenMotifAt = ses.LastMotifAt;
                if (clean || motif)
                {
                    waveAt = t;
                    if (fx)
                        for (int i = -3; i <= 3; i++)
                            Bits.Spray(half + i * 150, TamingSceneRules.FootY + 10, 6, Pick(i), motif ? BitStar : Pick(i + 1), Color.white, 1100, 0.5f, 42, 1.9f, 700);
                }
            }
            if (fx && Calm > 0.3f && Bits.Next01() < dt * (2 + 8 * Calm)) Bits.Fall(Bits.Next01() * half * 2, Pick((int)(Bits.Next01() * 4)));
            Bits.Step(dt);
        }

        /// <summary>풍경에 어울리는 꽃을 번갈아 고른다.</summary>
        private static int Pick(int i)
        {
            switch (((i % 4) + 4) % 4)
            {
                case 0: return BitPink;
                case 1: return BitWhite;
                case 2: return BitGold;
                default: return BitPetal;
            }
        }

        // ---------- 풍경 ----------

        private static void Cover(Rect view, Texture2D tex, float zoom, Color tint)
        {
            if (tex == null || tint.a <= 0.004f) return;
            // 천천히 다가갔다 물러난다. 칸 밖으로 넘치지 않게 그림 쪽을 잘라 확대한다.
            float want = view.width / view.height, have = (float)tex.width / tex.height;
            float w = (have > want ? want / have : 1) / zoom, h = (have > want ? 1 : have / want) / zoom;
            var old = GUI.color;
            GUI.color = tint;
            GUI.DrawTextureWithTexCoords(view, tex, new Rect((1 - w) / 2, (1 - h) / 2, w, h));
            GUI.color = old;
        }

        private void DrawScenery(Rect view, TamingScene scene, float t, bool fx)
        {
            float zoom = 1.02f + 0.01f * Mathf.Sin(t * 0.25f), near, far, chill = 1 - Calm, wide = view.width / U;
            TamingSceneRules.Bloom(Calm, out near, out far);
            string bright = TamingSceneRules.FileOf(scene, true);
            Hud.Fill(view, UiSkin.StageBack); // 그림을 읽는 첫 몇 프레임
            var full = PictureCache.Get(bright);
            Cover(view, PictureCache.Get(TamingSceneRules.FileOf(scene, false)), zoom, Color.white);
            var around = Art.BloomAround(bright); // 준비 화면에서 미리 만들어 연주 중에 멈칫하지 않게
            if (far < 1) Cover(view, around, zoom, Fade(Color.white, near));
            Cover(view, full, zoom, Fade(Color.white, far));
            if (TamingSceneRules.IsRainy(scene))
            {
                int drops = (int)(60 * chill);
                for (int i = 0; i < drops; i++)
                    Hud.Fill(new Rect(view.x + i * 211.7f % wide * U, view.y + (i * 137.3f + t * 1500) % 1036 * U, Mathf.Max(1, 2 * U), 44 * U), Fade(Rain, 0.34f * chill));
            }
            else
                for (int i = 0; i < 7; i++)
                    RhythmPaint.Glow(view.x + ((i * 331 + t * 26) % (wide + 700) - 350) * U, Top + (420 + i * 61 % 330) * U, 380 * U, Mist, 0.24f * chill);
            if (!fx) return;
            for (int i = 0; i < 4; i++)
                RhythmPaint.Beam(Cx + (-wide * 0.42f + i * 170) * U, Top - 80 * U, 1100 * U, 380 * U, (-0.42f + i * 0.05f + Mathf.Sin(t * 0.4f + i) * 0.04f) * Mathf.Rad2Deg, Sun, (Calm - 0.25f) * 0.7f);
            for (int i = 0; i < 24; i++)
                RhythmPaint.Glow(view.x + Mathf.Repeat(i * 173.9f + Mathf.Sin(t * 0.7f + i) * 60, wide) * U, Top + (180 + (i * 97.7f + Mathf.Cos(t * 0.5f + i * 2) * 40) % 480) * U, (12 + 6 * Mathf.Sin(t * 2 + i)) * U, Firefly, 0.8f * Calm);
        }

        private void DrawWaves(float t, bool fx)
        {
            float foot = Top + TamingSceneRules.FootY * U;
            for (int i = 0; i < hitAt.Length; i++)
            {
                float k = (t - hitAt[i]) / HitSeconds;
                if (k < 0 || k >= 1) continue;
                RhythmPaint.Ring(labiX, foot, (120 + 320 * Ease(k)) * U, hitColor[i], (1 - k) * 0.8f, 0.3f);
            }
            float w = (t - waveAt) / WaveSeconds;
            if (w < 0 || w >= 1) return;
            float r = (160 + 950 * Ease(w)) * U, a = 1 - w;
            RhythmPaint.Ring(labiX, foot, r, RhythmSkin.Gold, a, 0.3f);
            RhythmPaint.Ring(labiX, foot, r * 0.8f, new Color32(255, 160, 200, 255), a * 0.8f, 0.3f);
            if (!fx) return;
            for (int i = 0; i < WaveFlowers; i++)
            {
                float th = i * Mathf.PI * 2 / WaveFlowers;
                Stamp(Pick(i), labiX + Mathf.Cos(th) * r * 0.9f, foot + Mathf.Sin(th) * r * 0.27f, 54 * (1 - w * 0.4f), (th + w * 3) * Mathf.Rad2Deg, Mathf.Min(1, a * 1.2f));
            }
        }

        public static float Ease(float k) { return 1 - (1 - k) * (1 - k) * (1 - k); }

        /// <summary>꽃·잎 그림 한 장(가운데 자리는 화면 픽셀, 크기는 설계 픽셀).</summary>
        public void Stamp(int picture, float x, float y, float size, float angle, float alpha) { Stamp(BitPictures[picture], x, y, size, angle, alpha); }

        public void Stamp(Texture2D tex, float x, float y, float size, float angle, float alpha)
        {
            if (tex == null) return;
            var old = GUI.matrix;
            if (angle != 0) GUIUtility.RotateAroundPivot(angle, new Vector2(x, y));
            float w = size * U, h = w * tex.height / tex.width;
            RhythmPaint.Tex(new Rect(x - w / 2, y - h / 2, w, h), tex, new Color(1, 1, 1, alpha));
            GUI.matrix = old;
        }

        // ---------- 라비 ----------

        private void DrawLabi(ICalmView c, float s)
        {
            var ses = c.Session;
            var spec = c.CalmSpec;
            double now = c.CalmNow;
            bool waiting = ses == null;
            float t = c.Elapsed, foot = Top + TamingSceneRules.FootY * U;
            var box = new Rect(labiX - TamingSceneRules.LabiHalf * U, foot - TamingSceneRules.LabiHeight * U, TamingSceneRules.LabiHalf * 2 * U, TamingSceneRules.LabiHeight * U);
            var reaction = PortraitReaction.None;
            double age = 0, cueAge = 99, happyAge = 99, judgeAge = t - c.LastJudgeAt;
            int cue = -1;
            bool inCall = false, mistake = !waiting && CalmPortraitRules.IsMistake(c.LastJudgement);
            if (waiting) PortraitMarks.Clear(); // 새 판 준비 화면: 지난 판 음표를 지운다
            else
            {
                cue = GestureCalmHud.LatestCue(ses, now, out cueAge);
                happyAge = now - System.Math.Max(ses.LastPhraseCleanAt, ses.LastMotifAt);
                reaction = CalmPortraitRules.Pick(cue, cueAge, happyAge, c.LastJudgement, judgeAge, out age);
                PortraitMarks.Observe(c.LastJudgement, c.LastJudgeAt, t);
                int cycle;
                inCall = !ses.IsCountingDown(now) && ses.CycleBeat(now, out cycle) < GestureRules.CallBeats;
            }
            var pose = TamingSceneRules.PoseOf(waiting, inCall, Calm, waiting ? -1 : now - ses.LastMotifAt, waiting ? -1 : now - ses.LastPhraseCleanAt, mistake ? judgeAge : 99);
            if (boss != null && pose == PortraitPoseKind.Front) pose = PortraitPoseKind.Side; // 정면을 보지 않고 동료·목동과 마주 본다
            RhythmPaint.Glow(labiX, foot - 200 * U, 430 * U, Calm > 0.4f ? Sun : Mist, 0.3f + 0.1f * Calm);
            RhythmPaint.Glow(labiX, foot - 4 * U, 190 * U, Color.black, 0.5f, 0.2f); // 발밑 그림자
            RabiPortrait.SetFacing(boss != null ? 1 : 0);
            RabiPortrait.Draw(box, spec.Id, t, reaction, (float)age, false, PortraitFacingPicker.Seed(ses, spec.Id), pose, waiting ? 0f : PortraitMarkRules.Squash(PortraitMarks.HitAge(t)));
            RabiPortrait.SetFacing(0);
            if (waiting) return;
            // 부른 몸 자리가 그 몸짓 색으로 빛난다.
            float glow = 1 - (float)(cueAge / 0.6);
            if (inCall && cue >= 0 && glow > 0)
            {
                float ax, ay, wide = box.height * 1.2f;
                TamingSceneRules.AnchorOf(GestureCalmHud.PartKey(cue), out ax, out ay);
                float x = labiX + (ax - 0.5f) * wide * (RabiPortrait.LastFacesRight ? 1 : -1), y = foot - ay * box.height * 0.95f;
                var col = KindColor(cue);
                RhythmPaint.Glow(x, y, 150 * U, col, glow * 0.85f);
                RhythmPaint.Ring(x, y, (60 + 80 * (1 - glow)) * U, col, glow);
            }
            var marks = new Rect(box.x, box.y - 60 * U, box.width, box.height + 60 * U);
            PortraitMarks.Draw(marks, s * 1.4f, t, cue, cueAge, happyAge, mistake, judgeAge);
        }

        /// <summary>흔적 우두머리와 겨루는 중이면 그 상태(안개 장막이 방울을 가릴 때 읽는다). 아니면 null.</summary>
        public static BossDuelState BossOf(ICalmView c)
        {
            var view = c as IBossView;
            return view != null ? view.Boss : null;
        }

        /// <summary>16:9가 아닌 창의 검은 여백으로 삐져나온 빛줄기와 꽃을 덮는다(여백은 원래 검은색이다).</summary>
        private static void CoverOutside(Rect view)
        {
            Hud.Fill(new Rect(0, 0, view.x, Screen.height), Color.black);
            Hud.Fill(new Rect(view.xMax, 0, Screen.width - view.xMax, Screen.height), Color.black);
            Hud.Fill(new Rect(0, 0, Screen.width, view.y), Color.black);
            Hud.Fill(new Rect(0, view.yMax, Screen.width, Screen.height - view.yMax), Color.black);
        }
    }
}
